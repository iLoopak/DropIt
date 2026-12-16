using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using S=DropIt.CampaignSmash;

internal static class CampaignApartmentPairAudit
{
    const int SeedCount=1024;
    static readonly int[] hz={15,20,60,144};
    static readonly double[] Drift={-.145,0,.145};
    static long checks,flights,contacts,receipts,cores;
    static int plans,eligible,added,seeded,peak;
    static double minInterval=double.MaxValue;
    static readonly long[] was=new long[4],now=new long[4],paired=new long[4];
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static void Check(bool yes,string issue)
    {
        checks++;
        if(!yes)throw new InvalidOperationException(issue);
    }
    static int Mask(S s,int r)=>s.Layout.Rank==r?(s.Side(0).Broken?1:0)+(s.Side(1).Broken?2:0):
        (s.ResidentialHit(r,0).Broken?1:0)+(s.ResidentialHit(r,1).Broken?2:0);
    static int Hits(int mask)=>(mask&1)+(mask>>1);
    static void Guardrails()
    {
        var t=Tower(41);
        var f=new Fall();
        Check(f.SetStack(t),"ordinary route");
        var stock=new S(f,home:true);
        var roster=new S(f,home:true,residential:true);
        int candidate=S.PlanApartments(t,true).First().Rank;
        Check(stock.Layout.Equals(roster.Layout)&&stock.ResidentialAt(candidate).Rank==-1,
            "off flag changed the original witness");
        Check(roster.ResidentialAt(candidate).Rank==candidate,"new roster did not arm");
        Check(f.SetStack(t,true),"same stack DEV setup");roster.Begin();
        Check(roster.ResidentialAt(candidate).Rank==-1,"DEV roster armed");
        Check(f.SetStack(t),"same stack stock setup");roster.Begin();
        Check(roster.ResidentialAt(candidate).Rank==candidate,"same stack lost catalogue on return to stock");
        roster.SkipResidential(candidate);
        Check(roster.ResidentialAt(candidate).Rank==-1,"unsafe room did not fall back");
    }
    static void Flight(TowerStack tower,double aim,Dictionary<int,int> targets,bool trace=false)
    {
        var baseline=new Fall();var trial=new Fall();
        Check(baseline.SetStack(tower)&&trial.SetStack(tower),"stack rejected");
        baseline.Aim(aim);trial.Aim(aim);
        var off=new S(baseline,home:true);
        var a=new S(baseline,home:true,residential:true,compactHomes:false);
        var b=new S(trial,home:true,residential:true);
        var oldCore=new CampaignRun();var newCore=new CampaignRun();
        var pool=new UpperWindow(true);
        var previous=new Dictionary<int,(S.Strike,S.Strike)>();
        for(int run=0;run<(trace?2:1);run++)
        {
            Check(run==0?baseline.Release()&&trial.Release():baseline.Retry()&&trial.Retry(),"launch/retry");
            off.Begin();a.Begin();b.Begin();pool.Begin(tower);oldCore.Begin(baseline,false);newCore.Begin(trial,false);
            Check(targets.Keys.All(r=>Mask(b,r)==0),"retry retained an old contact");
            int ticks=0;
            while(baseline.State==Fall.Phase.Falling&&ticks<150000)
            {
                double dt=++ticks%19==0?.183:1d/hz[tower.Seed%4];
                baseline.Tick(dt);trial.Tick(dt);oldCore.Observe(baseline);newCore.Observe(trial);
                Check(baseline.State==trial.State&&baseline.X==trial.X&&baseline.X==aim&&
                    baseline.Velocity==trial.Velocity&&baseline.Bottom==trial.Bottom&&baseline.Time==trial.Time&&
                    baseline.OpenedCount==trial.OpenedCount&&baseline.Count==trial.Count&&baseline.Held==trial.Held,
                    "fall changed under passive contacts");
                if(pool.Cursor!=trial.OpenedCount)
                {
                    pool.Sync(trial);
                    Check(pool.Active<=7,"window exceeded 7 bays");
                }
            }
            Check(trial.State==Fall.Phase.Stopped&&trial.StopFloor==tower.PredictStopFloor(aim)&&
                baseline.StopFloor==trial.StopFloor&&CampaignDecor.Signature(baseline)==CampaignDecor.Signature(trial),
                "ordinary stopping depth or old contact hash changed");
            for(int i=0;i<trial.Count;i++)Check(trial.Events[i].Equals(baseline.Events[i]),"physical event changed");
            contacts+=trial.Count;
            bool found=oldCore.TakeCore(out var ac);
            Check(found==newCore.TakeCore(out var bc)&&ac.Equals(bc),"detached core evidence changed");
            if(found)cores++;
            Check(CampaignCredits.Evidence(baseline,out var l,out var costA),"missing stock receipt");
            Check(CampaignCredits.Evidence(trial,out var r,out var costB)&&l==r&&costA==costB,"receipt input changed");
            var settledA=CampaignCredits.Settle(default,1,l,costA);var settledB=CampaignCredits.Settle(default,1,r,costB);
            var repeat=CampaignCredits.Settle(settledB,2,r,costB);
            Check(settledA.Valid&&settledB.Same(settledA)&&repeat.Same(CampaignCredits.Settle(settledA,2,l,costA))&&
                repeat.Receipt.Credited==0,"payout changed");
            receipts+=2;
            for(int rank=1;rank<tower.Campaign.Ground&&rank<=trial.StopFloor;rank++)
            {
                if(tower[rank].Shell!=RoomShell.Apartment)continue;
                int old=Mask(a,rank),next=Mask(b,rank),n=Hits(next);
                Check(Hits(old)<=1&&n<=2,"a third contact or old double was manufactured");
                Check(Mask(off,rank)==(rank==a.Layout.Rank?old:0),"off toggle mounted a non-legacy apartment");
                var m=b.ResidentialAt(rank);
                if(!m.Compact)Check(old==next,"non-Quiet family or original witness changed");
                else
                {
                    paired[n]++;
                    int parts=2+3*n+(m.RearDressing?1:0);
                    Check(parts<=9,"compact pair overflowed existing fragment slots");
                    peak=Math.Max(peak,parts);
                }
                was[Hits(old)]++;now[n]++;
            }
            foreach(var (rank,want) in targets)
            {
                Check(trial.StopFloor>rank&&Mask(b,rank)==want,"wrong outcome on admitted fixed aim");
                var early=b.ResidentialHit(rank,1);var late=b.ResidentialHit(rank,0);
                double slab=trial.Events.Take(trial.Count).Single(h=>!h.IsFixture&&h.Storey==rank).Time;
                if(early.Broken)Check(early.X==aim&&early.Time<slab&&early.Y>.9,"dish contact not genuine");
                if(late.Broken)Check(late.X==aim&&late.Time<slab&&late.Y>.4&&late.Y<=1.15*S.CompactHamperHeight+1e-6,
                    "basket hit reused unscaled outline");
                if(want==3)
                {
                    Check(late.Time>early.Time+.02,"two objects did not have distinct vertical sweeps");
                    minInterval=Math.Min(minInterval,late.Time-early.Time);
                }
                var marks=(early,late);
                if(run==0)previous.Add(rank,marks);else Check(previous[rank].Equals(marks),"retry changed either hit");
                if(trace&&run==0)Console.WriteLine($"witness seed={tower.Seed} storey={rank+1} X={aim:F2} mask={want} rack={early.Time:F4} basket={late.Time:F4} slab={slab:F4} hash={CampaignDecor.Signature(trial):x16}");
            }
            flights++;
        }
    }

    static void Main()
    {
        Guardrails();
        Check(S.PlanApartments(CampaignComposer.Build(41,3839,true,true,true,true),true).Length==0,"micro mounted");
        bool showed=false;
        for(uint seed=0;seed<SeedCount;seed++)
        {
            var tower=Tower(seed);
            var gold=S.PlanApartments(tower);
            var plan=S.PlanApartments(tower,true);
            Check(plan.SequenceEqual(S.PlanApartments(tower,true))&&plan.Length>=gold.Length,"seed or old coverage drift");
            eligible+=plan.Length;
            added+=plan.Length-gold.Length;
            var samples=new SortedDictionary<int,Dictionary<int,int>>();
            foreach(var m in plan.Where(m=>m.Compact))
            {
                int rank=m.Rank;
                var floor=tower[rank];
                Check(rank!=S.ChooseHome(tower).Rank&&floor.Style==2&&floor.Shell==RoomShell.Apartment&&
                    floor.Material==FloorMaterial.Plaster&&!floor.Supported&&floor.Fixture==FloorFixture.None&&
                    !tower.Campaign.Preview(rank,tower),"unreviewed shell");
                plans++;
                void Aim(double x,int mask)
                {
                    if(double.IsNaN(x))return;
                    foreach(var d in Drift)
                    {
                        int key=(int)Math.Round((x+d)*1000);
                        if(!samples.TryGetValue(key,out var expected))samples.Add(key,expected=new());
                        expected.Add(rank,mask);
                    }
                }
                Aim(m.DoubleX,3);Aim(m.BypassX,0);Aim(m.HamperX,1);Aim(m.DishesX,2);
                if(!showed&&m.RearDressing&&(!double.IsNaN(m.HamperX)||!double.IsNaN(m.DishesX)))
                {
                    foreach(var (x,mask) in new[]{(m.DoubleX,3),(m.BypassX,0),(m.HamperX,1),(m.DishesX,2)})
                        if(!double.IsNaN(x))Flight(tower,x,new(){{rank,mask}},true);
                    showed=true;
                }
            }
            if(samples.Count>0)seeded++;
            foreach(var (x,wanted) in samples)Flight(tower,x*.001,wanted);
        }
        Check(showed&&plans>800&&seeded>350&&added>0&&paired.Take(3).All(n=>n>0)&&now[3]==0&&peak==9,
            "insufficient real compact-pair or bypass evidence");
        Console.WriteLine($"PASS {plans} quiet pairs, {seeded}/1024 seeds; {eligible} catalogue rooms + original witness; {added} newly eligible. {flights} A/B drops; {contacts} exact events, {receipts} identical receipts, {cores} unchanged core reaches. Peak per bay {peak}/12 incl rear. Soonest separated contacts {minInterval:F4}s.");
        Console.WriteLine($"  Actual reached-apartment-pass counts 0,1,2,3: port {string.Join("/",was)}; updated {string.Join("/",now)}; Quiet subset {string.Join("/",paired)}. Sampling is certified witness aims, not a population-wide probability.");
    }
}

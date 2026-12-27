using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class RootShelfAudit
{
    static int flights,newHits,core,receipts,blockedEarly,windows;
    static readonly HashSet<int> ranks=new(),sides=new();
    static void Check(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static void Fly(TowerStack stock,TowerStack now,int top,double aim,int want,int rate)
    {
        var old=new Fall();var sim=new Fall();Check(old.SetStack(stock)&&sim.SetStack(now),"set stack");
        old.Aim(aim);sim.Aim(aim);
        var a=new CampaignRun();var b=new CampaignRun();
        CampaignWalletState stateA=default,stateB=default;ulong replay=0;
        for(int run=0;run<2;run++)
        {
            Check(run==0?old.Release()&&sim.Release():old.Retry()&&sim.Retry(),"launch");a.Begin(old,false);b.Begin(sim,false);
            int i=0;
            while((old.State==Fall.Phase.Falling||sim.State==Fall.Phase.Falling)&&++i<150000)
            {
                double dt=i%67==0?.161:1d/rate;
                if(old.State==Fall.Phase.Falling){old.Tick(dt);a.Observe(old);}
                if(sim.State==Fall.Phase.Falling){sim.Tick(dt);b.Observe(sim);}
            }
            Check(sim.State==Fall.Phase.Stopped&&old.State==Fall.Phase.Stopped,"timeout");
            Check(old.StopFloor==sim.StopFloor&&sim.StopFloor==now.PredictStopFloor(aim),"stock stop changed seed="+stock.Seed+" x="+aim);
            var events=sim.Events.Take(sim.Count).ToArray();
            var hit=events.Where(e=>e.IsFixture&&e.Storey>=top&&e.Storey<=top+1).ToArray();
            Check(hit.Length==want,"wrong true hits seed="+stock.Seed+" x="+aim);
            Check(sim.Count==old.Count+want,"lost or added unrelated contacts");
            for(int j=0;j<want;j++)
            {
                var h=hit[j];var slab=events.Single(e=>!e.IsFixture&&e.Storey==h.Storey);
                Check(h.Open&&!h.Bypassed&&!h.Boosted&&h.X==aim&&h.Time<slab.Time&&h.Storey==top+j&&
                    h.Resistance==now[h.Storey].FixtureResistance&&h.Resistance==h.NominalResistance&&
                    Math.Abs(h.Left+h.Resistance-h.Energy)<1e-8,"not a real paid energy contact");
                Check(Math.Abs(Math.Min(32,h.Left+Fall.G*Fall.Desk)-slab.Energy)<1e-6,"fixture cost not carried into slab");
                newHits++;
            }
            int paired=0;
            foreach(var e in events)
            {
                if(e.IsFixture&&e.Storey>=top&&e.Storey<=top+1)continue;
                var prev=old.Events[paired++];
                Check(e.Storey==prev.Storey&&e.Floor==prev.Floor&&e.X==prev.X&&e.Open==prev.Open&&e.Resistance==prev.Resistance,"base opening changed");
                if(want==0||e.Storey<top)Check(e.Equals(prev),"clear lane or prefix changed");
            }
            var hash=CampaignDecor.Signature(sim);
            if(run==0)replay=hash;else Check(hash==replay,"retry not reproducible");
            bool endA=a.TakeCore(out var ha),endB=b.TakeCore(out var hb);
            Check(endA==endB&&ha.Equals(hb),"ending changed");if(endB)core++;
            bool validA=CampaignCredits.Evidence(old,out int openA,out ulong cabA);
            bool validB=CampaignCredits.Evidence(sim,out int openB,out ulong cabB);
            Check(validA&&validB&&openA==openB&&cabA==cabB,"bad receipts");
            stateA=CampaignCredits.Settle(stateA,run+1,openA,cabA);stateB=CampaignCredits.Settle(stateB,run+1,openB,cabB);
            Check(stateA.Valid&&stateA.Same(stateB)&&(run==0||stateB.Receipt.Credited==0),"credit drift or replay farm");
            if(stock.Seed==41&&run==0)Console.WriteLine($"seed=41 X={aim:F3} shelf floors {top+1}/{top+2}, hits {want}, final {sim.StopFloor+1}, costs [{string.Join(",",hit.Select(h=>h.Resistance))}]");
            if(sim.StopFloor<top)blockedEarly++;
            receipts++;flights++;
        }
    }
    static void Main()
    {
        var micro=CampaignComposer.Build(41,3839,true,true,true,true);
        Check(CampaignRootShelf.Install(null)==null&&ReferenceEquals(micro,CampaignRootShelf.Install(micro)),"short mode entered full campaign");
        int traceIntervals=0;
        for(uint seed=0;seed<512;seed++)
        {
            var stock=Stock(seed);var now=CampaignRootShelf.Install(stock);
            int[] changed=Enumerable.Range(0,now.FloorCount).Where(i=>!stock[i].Equals(now[i])).ToArray();
            Check(changed.Length==2&&changed[1]==changed[0]+1,"missing adjacent pair seed="+seed);
            int k=changed[0],s=Math.Sign(now[k].FixtureX-now.CertifiedX);ranks.Add(k);sides.Add(s);
            double centre=now[k].FixtureX-s*(now[k].FixtureReach-CampaignRootShelf.Lip);
            Check(Math.Abs(centre/1.2-Math.Round(centre/1.2))<1e-8,"not a real lane");
            Check(ReferenceEquals(now,CampaignRootShelf.Install(now))&&now.Fingerprint==CampaignRootShelf.Install(Stock(seed)).Fingerprint,"not idempotent/deterministic");
            var shells=new int[UpperPoolDemand.Kinds];var fixtures=new int[UpperPoolDemand.Fixtures];
            UpperPoolDemand.Read(now,shells,fixtures);UpperPoolDemand.Validate(shells,fixtures);
            Check(fixtures[(int)FloorFixture.RootShelf]==2,"streaming pool not warmed");
            for(int j=0;j<=1;j++)
            {
                var f=now[k+j];var g=stock[k+j];
                Check(f.Fixture==FloorFixture.RootShelf&&f.FixtureResistance==(j==0?CampaignRootShelf.UpperCost:CampaignRootShelf.LowerCost)&&
                    g.Fixture==FloorFixture.None&&f.Material==FloorMaterial.Plaster&&!f.Supported&&now.Campaign.PhaseAt(k+j)==CampaignPhase.Shallow&&
                    f.Shell==g.Shell&&f.Style==g.Style&&f.Weak==g.Weak&&f.Strong==g.Strong&&f.WeakMask==g.WeakMask&&f.WeakShift==g.WeakShift&&
                    Math.Abs(f.FixtureX)+FloorModule.RootHalfWidth<=5.32,"bad shelf "+seed);
            }
            // The analytic solver changes predicates only at fixture/support/seam edges.
            // Compare exact boundaries AND interval interiors, including the two new lips.
            var totals=CaveSmashRoster.RouteEdges(now,now.Campaign.Core-1);
            double past=-Fall.AimLimit;
            foreach(double bound in totals.GetViewBetween(-Fall.AimLimit,Fall.AimLimit).Append((double)Fall.AimLimit))
            {
                foreach(double x in new[]{past,(past+bound)*.5,bound})
                {Check(stock.PredictStopFloor(x)==now.PredictStopFloor(x),"unintended route retirement "+seed+" "+x);traceIntervals++;}
                past=bound;
            }
            if(seed<24||seed==41)
                foreach(bool fossil in new[]{false,true})
                    Check(CaveSmashRoster.Build(stock,fossil,true).SequenceEqual(CaveSmashRoster.Build(now,fossil,true)),"incumbent geological choice changed");
            var edges=CaveSmashRoster.RouteEdges(now,k+1);
            for(int mode=0;mode<3;mode++)
            {
                double mid=centre+s*(mode-1)*CampaignRootShelf.Witness;
                Check(CaveSmashRoster.Through(now,edges,mid-CampaignRootShelf.Margin,mid+CampaignRootShelf.Margin)>k+1,"not reachable");
                for(int n=-5;n<=5;n++)
                {
                    double x=mid+n*CampaignRootShelf.Margin/5;
                    Check(now[k].TouchesFixture(x)==(mode>=1)&&now[k+1].TouchesFixture(x)==(mode==2),"wrong open lane width");
                    Check(now.PredictStopFloor(x)==stock.PredictStopFloor(x),"different depth "+seed+" "+x);
                    windows++;
                }
                if(seed<24||seed==41)Fly(stock,now,k,mid,mode,new[]{24,60,144}[seed%3]);
            }
            for(int j=-1;j<=1;j++){var x=now.CertifiedX+j*.14;Check(!now[k].TouchesFixture(x)&&!now[k+1].TouchesFixture(x)&&now.PredictStopFloor(x)==now.Campaign.Core,"core path lost");}
            if(seed<24||seed==41)
            {
                Fly(stock,now,k,now.CertifiedX,0,60);
                double early=Enumerable.Range(0,5).Select(TowerStack.LaneX).First(x=>stock.PredictStopFloor(x)<k);
                Fly(stock,now,k,early,0,60);
            }
        }
        Check(ranks.Count>=12&&sides.Count==2&&core>0&&blockedEarly>0&&newHits>0,"not enough variation");
        Console.WriteLine($"PASS 512 seeds; {ranks.Count} rank pairs, {sides.Count} sides, {windows} root-window samples and {traceIntervals} full-domain stop comparisons; {flights} real solver flights, {newHits} physical shelf impacts; {core} Core arrivals, {blockedEarly} early stops, {receipts} receipts incl retries.");
    }
}
namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        readonly struct Mount
        {
            public readonly string Name;
            public Mount(string name,float x=0,float y=0,float z=0){Name=name;}
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;
using DropIt;
using H=DropIt.HotelSmashRoster;

internal static class CampaignHotelPairAudit
{
    const int Seeds=1024;
    static readonly int[] Hz={15,20,60,144};
    static readonly double[] Drift={-.145,0,.145};
    static long checks,flights,contacts,receipts,cores,dining,fixtures;
    static int towers,rooms,rear;
    static double minInterval=double.PositiveInfinity;
    static readonly int[] styles=new int[2];
    static readonly long[] stock=new long[4],pilot=new long[4],paired=new long[4];
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);

    static void Check(bool yes,string issue)
    {
        checks++;
        if(!yes)throw new InvalidOperationException(issue);
    }

    static void FragmentGeometry()
    {
        using var data=JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"HotelServicePair-audit.json")));
        var byName=data.RootElement.EnumerateArray().ToDictionary(row=>row.GetProperty("name").GetString());
        string[] names={"RobeRack_Shard_Frame","RobeRack_Shard_Robe","Caddy_Shard_Tub","Caddy_Shard_Linen"};
        int checks=0;
        double split=double.PositiveInfinity,pad=double.PositiveInfinity,gapSpace=double.PositiveInfinity;
        for(int p=0;p<names.Length;p++)
        {
            var row=byName["HSP_"+names[p]];
            double[] lo=row.GetProperty("min").EnumerateArray().Select(v=>v.GetDouble()).ToArray();
            double[] hi=row.GetProperty("max").EnumerateArray().Select(v=>v.GetDouble()).ToArray();
            var half=lo.Zip(hi,(l,h)=>(h-l)*.5).ToArray();
            var center=lo.Zip(hi,(l,h)=>(h+l)*.5).ToArray();
            foreach(double rail in new[]{-1.2,1.2})
            {
                int hand=Math.Sign(-rail);
                int side=p<2?hand:-hand;
                double anchor=rail+side*H.Socket;
                for(int mm=-3000;mm<=3000;mm+=2)
                {
                    double opening=mm*.001;
                    if(Math.Abs(opening-anchor)>H.HalfWidth+CampaignCoreShape.WasherHalfWidth+.002)continue;
                    for(int step=0;step<=64;step++)
                    {
                        var f=new H.Flight(side,p,rail,anchor,opening,.64*step/64,
                            (float)(anchor+center[0]),(float)center[1],(float)center[2],(float)half[0],(float)half[1]);
                        double r=f.Angle*Math.PI/180;
                        double c=Math.Abs(Math.Cos(r)),s=Math.Abs(Math.Sin(r));
                        double hx=c*half[0]+s*half[1],hy=s*half[0]+c*half[1];
                        double roomHalf=side*(f.X-rail)-hx;
                        Check(roomHalf>=.018&&f.Y-hy>=.0025&&Math.Abs(f.X)+hx<=5.552&&
                            f.Z-half[2]>=-.92&&f.Z+half[2]<=.93&&f.Y+hy<3.8,
                            "fragment crossed its partner, floor, stock furniture, or side wall");
                        split=Math.Min(split,roomHalf);checks++;
                        if(step!=64)continue;
                        double clearance=side*(f.X-opening)-hx-H.HalfGap;
                        Check(clearance>H.PadMargin-.002,"fragment parked in failed slab opening");
                        gapSpace=Math.Min(gapSpace,clearance);
                        pad=Math.Min(pad,H.BayEdge-Math.Abs(f.X)-hx);
                        Check(p%2==0?f.Z+half[2]<-.15:f.Z-half[2]>.15,"settled pieces not separated in depth");
                    }
                }
            }
        }
        Console.WriteLine($"PASS {checks:N0} actual fragment position samples; ≥{split:F3}m to split, ≥{gapSpace:F3}m beyond the hole, ≥{pad:F3}m inside the certified bay edge.");
    }

    static void Guardrails()
    {
        var t=Tower(0);
        var f=new Fall();
        Check(f.SetStack(t),"ordinary route");
        var roster=new H(f);
        int rank=H.Build(t).First(x=>x.Rank>=0).Rank;
        Check(roster.At(rank).Rank==rank,"new roster did not arm");
        Check(f.SetStack(t,true),"same stack DEV setup");roster.Begin();
        Check(roster.At(rank).Rank==-1,"DEV roster armed");
        Check(f.SetStack(t),"same stack candidate setup");roster.Begin();
        Check(roster.At(rank).Rank==rank,"same stack lost catalogue when developer mass was removed");
        roster.Disable(rank);f.Aim(0);Check(f.Release(),"fallback launch");roster.Begin();
        while(f.State==Fall.Phase.Falling)f.Tick(.12);
        Check(roster.At(rank).Rank==-1&&roster.HitAt(rank).Count==0,"unsafe frame did not stay inert");
        Check(H.Build(CampaignComposer.Build(1,3839,true,true,true,true)).Length==0&&
            H.Build(UpperTower.Compose(1,UpperProfile.Mixed24,3839,true,true,true,true)).Length==0&&
            H.Build(TowerStack.ComposeServiceShortPractice()).Length==0,"short, service, micro, or unflagged layout grew a hotel pair");
    }

    static int Mask(H.Room row,double x)
    {
        if(row.Rank<0)return 0;
        double reach=H.HalfWidth+CampaignCoreShape.WasherHalfWidth;
        return (Math.Abs(x-row.Layout.Left)<reach?1:0)+(Math.Abs(x-row.Layout.Right)<reach?2:0);
    }

    static void Flight(TowerStack tower,H.Room[] plan,double aim,int repetitions=1,int witness=-1)
    {
        var baseline=new Fall();var trial=new Fall();
        Check(baseline.SetStack(tower)&&trial.SetStack(tower),"stack rejected");
        baseline.Aim(aim);trial.Aim(aim);
        var roster=new H(trial);
        var oldCore=new CampaignRun();var newCore=new CampaignRun();
        var pool=new UpperWindow(true);
        var history=new Dictionary<int,H.Contacts>();
        for(int run=0;run<repetitions;run++)
        {
            Check(run==0?baseline.Release()&&trial.Release():baseline.Retry()&&trial.Retry(),"launch/retry");
            roster.Begin();pool.Begin(tower);oldCore.Begin(baseline,false);newCore.Begin(trial,false);
            Check(plan.Where(m=>m.Rank>=0).All(m=>roster.HitAt(m.Rank).Count==0),"retry retained an old contact");
            int ticks=0;
            while(baseline.State==Fall.Phase.Falling&&ticks<150000)
            {
                double dt=++ticks%19==0?.181:1d/Hz[tower.Seed%4];
                baseline.Tick(dt);trial.Tick(dt);oldCore.Observe(baseline);newCore.Observe(trial);
                Check(baseline.State==trial.State&&baseline.X==trial.X&&trial.X==aim&&
                    baseline.Velocity==trial.Velocity&&baseline.Bottom==trial.Bottom&&baseline.Time==trial.Time&&
                    baseline.OpenedCount==trial.OpenedCount&&baseline.Count==trial.Count&&baseline.Held==trial.Held,
                    "fall changed under passive contacts");
                if(pool.Cursor!=trial.OpenedCount)
                {
                    pool.Sync(trial);
                    Check(pool.Active<=7,"original window exceeded seven bays");
                }
            }
            Check(trial.State==Fall.Phase.Stopped&&trial.StopFloor==tower.PredictStopFloor(aim)&&
                baseline.StopFloor==trial.StopFloor&&CampaignDecor.Signature(baseline)==CampaignDecor.Signature(trial),
                "ordinary stopping depth or old contact hash changed");
            var slabTime=new double[tower.Campaign.Ground];
            for(int i=0;i<trial.Count;i++)
            {
                var e=trial.Events[i];
                Check(e.Equals(baseline.Events[i]),"physical event changed");
                if(e.Storey>=slabTime.Length)continue;
                if(!e.IsFixture)slabTime[e.Storey]=e.Time;
                else if(tower[e.Storey].Fixture==FloorFixture.Bistro)fixtures++;
            }
            contacts+=trial.Count;
            bool found=oldCore.TakeCore(out var ac);
            Check(found==newCore.TakeCore(out var bc)&&ac.Equals(bc),"detached core evidence changed");
            if(found)cores++;
            Check(CampaignCredits.Evidence(baseline,out var l,out var costA),"missing stock receipt");
            Check(CampaignCredits.Evidence(trial,out var r,out var costB)&&l==r&&costA==costB,"receipt input changed");
            var a=CampaignCredits.Settle(default,1,l,costA);var b=CampaignCredits.Settle(default,1,r,costB);
            var repeat=CampaignCredits.Settle(b,2,r,costB);
            Check(a.Valid&&b.Same(a)&&repeat.Same(CampaignCredits.Settle(a,2,l,costA))&&
                repeat.Receipt.Credited==0,"payout changed");
            receipts+=2;
            for(int rank=0;rank<plan.Length;rank++)
            {
                var shape=tower[rank].Shell;
                var hit=roster.HitAt(rank);
                if(rank>trial.StopFloor){Check(hit.Count==0,"target armed below stop");continue;}
                if(shape!=RoomShell.HotelRoom)
                {
                    Check(hit.Count==0,"sensor on stock workspace or scored dining fixture");
                    if(shape==RoomShell.Bistro||shape==RoomShell.Breakfast)dining++;
                    continue;
                }
                var row=plan[rank];int count=hit.Count;
                Check(hit.Mask==Mask(row,aim),"route did not hit exactly the modeled physical targets");
                stock[0]++;pilot[count]++;
                if(row.Rank<0)continue;
                paired[count]++;
                int parts=2+count+(CampaignDecor.Choose(tower,rank,true).Active?1:0);
                Check(parts<=5&&parts<=12,"new hotel's slots exceeded the original ceiling");
                void Verify(CampaignSmash.Strike s,double h)
                {
                    if(s.Broken)Check(s.X==aim&&Math.Abs(s.Y-h)<1e-8&&s.Time>0&&s.Time<slabTime[rank],
                        "contact not at actual crest before slab");
                }
                Verify(hit.Rack,H.RackTop);Verify(hit.Caddy,H.CaddyTop);
                if(count==2)
                {
                    double interval=hit.Caddy.Time-hit.Rack.Time;
                    Check(interval>=((H.RackTop-H.CaddyTop)/Fall.Limit)-1e-8,"two contacts did not have separate sweeps");
                    minInterval=Math.Min(minInterval,interval);
                }
                if(repetitions>1)
                {
                    if(run==0)history.Add(rank,hit);else Check(history[rank].Equals(hit),"retry altered the pair");
                    if(run==0&&rank==witness)
                        Console.WriteLine($"witness seed={tower.Seed} storey={rank+1} style={tower[rank].Style} X={aim:F2} mask={hit.Mask} rack={hit.Rack.Time:F4} caddy={hit.Caddy.Time:F4} slab={slabTime[rank]:F4} hash={CampaignDecor.Signature(trial):x16}");
                }
            }
            flights++;
        }
    }

    static void Main(string[] args)
    {
        FragmentGeometry();
        Guardrails();
        bool showed=false;
        int n=args.Length==1?int.Parse(args[0]):Seeds;
        for(uint seed=0;seed<n;seed++)
        {
            var tower=Tower(seed);
            var plan=H.Build(tower);
            Check(plan.SequenceEqual(H.Build(tower)),"seeded composition changed with no new RNG draws");
            var active=plan.Where(m=>m.Rank>=0).ToArray();
            if(active.Length>0)towers++;
            foreach(var m in active)
            {
                int k=m.Rank;
                var floor=tower[k];
                Check(floor.Shell==RoomShell.HotelRoom&&floor.Role==FloorRole.Guest&&
                    floor.Material==FloorMaterial.Plaster&&!floor.Supported&&floor.Fixture==FloorFixture.None&&
                    !tower.Campaign.Preview(k,tower),"unreviewed shell");
                styles[floor.Style]++;rooms++;
                bool decorated=CampaignDecor.Choose(tower,k,true).Active;
                if(decorated)rear++;
                foreach(var (aim,mask) in new[]{(m.Rail,3),(m.Bypass,0),(m.SoloRack,1),(m.SoloCaddy,2)})
                    if(!double.IsNaN(aim))
                        foreach(double d in Drift)
                        {
                            Check(tower.PredictStopFloor(aim+d)>k&&Mask(m,aim+d)==mask,"non-reachable claimed witness rail");
                            for(int prop=0;prop<2;prop++)
                                if((mask&(1<<prop))==0)
                                    Check(Math.Abs(aim+d-m.Layout.X(prop))-H.HalfWidth>H.VisualHalfWidth+.01,
                                        "certified miss clips the rotating stock washer");
                        }
                if(!showed&&decorated&&!double.IsNaN(m.SoloRack)&&!double.IsNaN(m.SoloCaddy))
                {
                    foreach(var x in new[]{m.Rail,m.Bypass,m.SoloRack,m.SoloCaddy})Flight(tower,plan,x,2,k);
                    showed=true;
                }
            }
            for(int lane=0;lane<TowerStack.Lanes;lane++)
                foreach(double drift in Drift)Flight(tower,plan,TowerStack.LaneX(lane)+drift);
        }
        if(n==Seeds)Check(rooms>2500&&towers>850&&rear>1000&&paired[2]>5000,"broad coverage fell sharply");
        Check(showed&&rooms>0&&towers>0&&rear>0&&styles.All(s=>s>0)&&paired.Take(3).All(k=>k>0)&&pilot[3]==0&&fixtures>0,
            "no robust double, single, and bypass coverage or one of the source shells was missing");
        Console.WriteLine($"PASS {rooms} eligible hotel guest rooms (A/B models {styles[0]}/{styles[1]}, {rear} rear-decor choices) in {towers}/{n} seeds; {flights} A/B drops, {contacts} exact events, {receipts} identical receipts, {cores} unchanged core reaches. Earliest distinct contacts {minInterval:F4}s.");
        Console.WriteLine($"Reached hotel-pass counts 0,1,2,3: stock {string.Join("/",stock)}; pilot {string.Join("/",pilot)}; eligible-only {string.Join("/",paired)}. Also {dining} dining room passes with {fixtures} untouched scored trolley impacts. This is sampled aim coverage, not player odds.");
        Console.WriteLine($"{checks} assertions checked.");
    }
}

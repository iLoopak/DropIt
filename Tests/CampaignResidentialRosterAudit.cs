using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using S=DropIt.CampaignSmash;

internal static class CampaignResidentialRosterAudit
{
    const ulong Shells=3839;
    static long checks,contacts,receipts,tries,strikes,bypasses,cores;
    static int previous,mounted,rear,mirror,seeds,peak,peakMixed,padCases;
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static void Check(bool yes,string issue)
    {
        checks++;
        if(!yes)throw new InvalidOperationException(issue);
    }
    static void Landing()
    {
        for(int middle=-1;middle<=1;middle++)
        for(int hand=-1;hand<=1;hand+=2)
        foreach(int slot in new[]{-1,1})
        {
            double c=middle*1.2,anchor=c+slot*hand*S.ResidentialSpan,mate=c-slot*hand*S.ResidentialSpan;
            for(int mm=-3000;mm<=3000;mm++)
            {
                double gap=mm*.001;
                if(Math.Abs(gap-anchor)>1.541)continue;
                padCases++;
                foreach(double half in new[]{.02,.16,.64})
                foreach(int dir in new[]{-1,1})
                {
                    bool ok=ArchiveSmashRoster.Landing(gap,anchor,mate,half,dir,.45,out float pos,S.ResidentialPadEdge);
                    Check(ok&&Math.Abs(pos-gap)>1.2499+half&&
                        Math.Abs(pos)+half<=S.ResidentialPadEdge+.0001&&Math.Abs(pos-c)>half+.0799,
                        "fragment would rest across cutout, wall, or other target");
                }
            }
        }
        Check(padCases>=26660,"no authored pad matrix");
    }

    // Before the detached Core sheet, these are every X-dependent
    // discontinuity in the actual fixed-X stock resistance curve.
    static void Approaches(TowerStack t,double x,int until)
    {
        const double margin=S.ResidentialAimMargin;
        void Boundary(double c,double half)
        {
            if(Math.Abs(x-(c-half))<=margin||Math.Abs(x-(c+half))<=margin)
                throw new InvalidOperationException($"cannot promise continuous corridor {t.Seed}/{until+1}/{x}");
        }
        for(int rank=0;rank<=until;rank++)
        {
            var f=t[rank];
            if(f.Fixture!=FloorFixture.None)
                Boundary(f.FixtureX,f.Fixture==FloorFixture.Bistro||f.Fixture==FloorFixture.Conference?1.95:Fall.Edge);
            if(f.Supported)Boundary(f.SupportX,.57);
            for(int lane=0;lane<TowerStack.Lanes;lane++)
                if(f.HasWeakLane(lane))Boundary(f.WeakX(lane),TowerStack.SeamHalfWidth);
        }
    }

    static void Flight(TowerStack t,double x,Dictionary<int,int> expected,double pace,bool retry=false)
    {
        var a=new Fall();var b=new Fall();
        var routeA=new CampaignRun();var routeB=new CampaignRun();
        Check(a.SetStack(t)&&b.SetStack(t),"stock campaign rejected");
        a.Aim(x);b.Aim(x);
        var reactive=new S(b,home:true,residential:true,compactHomes:false);
        var w=new UpperWindow(true);
        var remembered=new Dictionary<int,double>();
        for(int run=0;run<(retry?2:1);run++)
        {
            Check(run==0?a.Release()&&b.Release():a.Retry()&&b.Retry(),"launch/retry");
            routeA.Begin(a,false);routeB.Begin(b,false);reactive.Begin();w.Begin(t);
            foreach(int r in expected.Keys)
                Check(!reactive.ResidentialHit(r,0).Broken&&!reactive.ResidentialHit(r,1).Broken,
                    "retired view carried fracture onto retry");
            int ticks=0,read=0,lastBurst=-1;
            while(a.State==Fall.Phase.Falling&&ticks<150000)
            {
                double dt=++ticks%23==0?.183:pace;
                a.Tick(dt);routeA.Observe(a);b.Tick(dt);routeB.Observe(b);
                if(a.State!=b.State||a.OpenedCount!=b.OpenedCount||a.X!=b.X||a.Bottom!=b.Bottom||
                   a.Velocity!=b.Velocity||a.NextSurface!=b.NextSurface||a.Time!=b.Time||
                   a.Held!=b.Held||a.Count!=b.Count)throw new InvalidOperationException("apartment replay changed physical trace");
                while(read<a.Count)
                {
                    Check(a.Events[read].Equals(b.Events[read]),"stock slab/fixture contact changed");
                    read++;contacts++;
                }
                int rankNow=b.OpenedCount;
                int burst=(reactive.ResidentialHit(rankNow,0).Broken?1:0)+(reactive.ResidentialHit(rankNow,1).Broken?2:0);
                if(rankNow<=t.Campaign.Ground&&(w.Cursor!=rankNow||burst!=lastBurst))
                {
                    w.Sync(b);lastBurst=burst;
                    int hold=0,live=0;
                    for(int rank=w.First;rank<=w.Last;rank++)
                    {
                        var room=reactive.ResidentialAt(rank);
                        if(room.Rank==rank)
                        {
                            int count=2+(room.RearDressing?1:0)+(reactive.ResidentialHit(rank,0).Broken?3:0)+
                                (reactive.ResidentialHit(rank,1).Broken?3:0);
                            hold+=count;live+=count;
                            Check(count<=9&&w.SlotFor(rank)>=0,"home pieces exceeded one pooled bay");
                        }
                        else live+=12; // conservative occupancy of always-unchanged room kinds
                    }
                    Check(w.Active<=7&&live<=84,"mixed seven-bay pool exceeded");
                    peak=Math.Max(peak,hold);peakMixed=Math.Max(peakMixed,live);
                }
            }
            Check(a.State==Fall.Phase.Stopped&&b.State==Fall.Phase.Stopped&&
                a.StopFloor==b.StopFloor&&a.StopFloor==t.PredictStopFloor(x),"terminal or certified reach changed");
            Check(CampaignDecor.Signature(a)==CampaignDecor.Signature(b),"ordinary impact hash changed");
            bool arrived=routeA.TakeCore(out var ha);
            Check(arrived==routeB.TakeCore(out var hb)&&ha.Equals(hb)&&
                Core51Evidence.Matches(a,t,ha)==Core51Evidence.Matches(b,t,hb),"Core51 evidence changed");
            if(arrived)cores++;
            Check(CampaignCredits.Evidence(a,out int n,out ulong money),"old Cr rejected");
            Check(CampaignCredits.Evidence(b,out int m,out ulong other)&&n==m&&money==other,"payout inputs changed");
            var ac=CampaignCredits.Settle(default,1,n,money);var bc=CampaignCredits.Settle(default,1,m,other);
            Check(ac.Valid&&bc.Valid&&ac.Same(bc),"first payout changed");
            ac=CampaignCredits.Settle(ac,2,n,money);bc=CampaignCredits.Settle(bc,2,m,other);
            Check(ac.Valid&&bc.Valid&&ac.Same(bc)&&bc.Receipt.Credited==0,"retry payout changed");receipts+=2;

            for(int rank=1;rank<t.Campaign.Ground;rank++)
            {
                var h0=reactive.ResidentialHit(rank,0);var h1=reactive.ResidentialHit(rank,1);
                int seen=h0.Broken?0:h1.Broken?1:-1;
                Check(!h0.Broken||!h1.Broken,"same fixed lane broke separate mounting bands");
                if(expected.TryGetValue(rank,out int want))
                {
                    if(a.StopFloor<=rank||seen!=want)
                        throw new InvalidOperationException($"witness failed {t.Seed}/{rank+1}/{x}: {seen} vs {want}");
                    if(want<0)bypasses++;
                }
                if(seen<0)
                {
                    if(run>0)Check(!remembered.ContainsKey(rank),"lost hit on retry");
                    continue;
                }
                var found=seen==0?h0:h1;
                Check(reactive.ResidentialAt(rank).Rank==rank&&a.StopFloor>=rank&&
                    found.X==x&&found.Y>0&&found.Y<1.151&&found.Time>0,"invalid live hit");
                var slab=a.Events.Take(a.Count).Single(h=>!h.IsFixture&&h.Storey==rank);
                Check(found.Time<slab.Time,"contact after passing floor");
                if(run==0)remembered.Add(rank,found.Time);
                else Check(remembered.TryGetValue(rank,out double prior)&&prior==found.Time,"new hit timestamp shifted");
                strikes++;
            }
            tries++;
        }
    }
    static void Sample(TowerStack t,int rate)
    {
        var classic=S.ChooseHome(t);
        if(classic.Rank>=0)previous++;
        var plan=S.PlanApartments(t);var again=S.PlanApartments(Tower(t.Seed));
        if(plan.Length+((classic.Rank>=0)?1:0)>0)seeds++;
        Check(plan.SequenceEqual(again),"planning consumed another seeded stream");
        var windows=new SortedDictionary<int,Dictionary<int,int>>();
        var ids=new HashSet<ulong>();
        int last=0;
        foreach(var room in plan)
        {
            int rank=room.Rank;
            var floor=t[rank];
            Check(rank>last&&rank!=classic.Rank&&rank<t.Campaign.Ground&&!t.Campaign.Preview(rank,t)&&
                floor.Shell==RoomShell.Apartment&&floor.Style<ApartmentSockets.LayoutCount&&
                floor.Fixture==FloorFixture.None&&!floor.Supported&&floor.Material==FloorMaterial.Plaster,
                "catalogue plan touches unreviewed scene/stock pose");
            last=rank;
            bool dressed=CampaignDecor.Choose(t,rank,true).Active;
            Check(room.RearDressing==dressed&&ids.Add(room.Id(t.Seed,0))&&ids.Add(room.Id(t.Seed,1)),"roster ID or stock rear drift");
            if(dressed)rear++;
            if(room.Layout.Left>room.Layout.Right)mirror++;
            mounted++;
            for(int side=-1;side<=1;side++)
            {
                double aim=side<0?room.BypassX:side==0?room.HamperX:room.DishesX;
                Approaches(t,aim,rank);
                foreach(double drift in new[]{-.145,0,.145})
                {
                    int mm=(int)Math.Round((aim+drift)*1000);
                    if(!windows.TryGetValue(mm,out var rooms))windows[mm]=rooms=new Dictionary<int,int>();
                    rooms.Add(rank,side);
                }
            }
        }
        foreach(var input in windows)Flight(t,input.Key*.001,input.Value,1d/rate);
    }
    static void Main()
    {
        Check(S.PlanApartments(null).Length==0&&S.PlanApartments(CampaignComposer.Build(41,Shells,true,true,true,true)).Length==0,
            "nonfull profile mounted a residential row");
        Landing();
        var first=Tower(9);var starter=Tower(41);
        Check(S.ChooseHome(first).Rank==1&&S.ChooseHome(starter).Rank==7,"user's demonstration was displaced");
        var witness=S.PlanApartments(starter).First(r=>r.RearDressing);
        Console.WriteLine($"NATIVE candidate seed 41 storey={witness.Rank+1} hamper={witness.HamperX:F2}, dishes={witness.DishesX:F2}, bypass={witness.BypassX:F2} with rear." );
        Flight(starter,witness.HamperX,new Dictionary<int,int>{{witness.Rank,0}},1d/15,true);
        Flight(starter,witness.DishesX,new Dictionary<int,int>{{witness.Rank,1}},1d/60,true);
        Flight(starter,witness.BypassX,new Dictionary<int,int>{{witness.Rank,-1}},1d/144,true);
        for(uint i=0;i<1024;i++)Sample(Tower(i),new[]{15,20,60,144}[i%4]);
        Check(mounted>10600&&rear>5500&&previous==674&&mirror>5000&&seeds==1024&&cores>100&&
            strikes>=6*mounted&&bypasses==3*mounted+2&&peak>=8&&peakMixed==84,"residential coverage or coexistence regressed");
        Console.WriteLine($"PASS Apartment catalogue {mounted+previous} placed ({mounted} new, {rear} beside original rear dressing, "+
            $"{mirror} mirrored), {seeds}/1024 seeds. {tries} A/B drops incl Retry, {strikes} true impacts, {bypasses} proved bypasses, "+
            $"{contacts} old contacts, {receipts} receipts, {cores} unchanged core reaches. Whole seven bays bounded {peakMixed}/84, "+
            $"observed residential renderer peak {peak}, {padCases} cutout checks, {checks} assertions.");
    }
}

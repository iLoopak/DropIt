using System;
using System.Collections.Generic;
using DropIt;
using S=DropIt.CampaignSmash;

internal static class CampaignSmashAudit
{
    const ulong Rooms=3839;
    static int checks,flights,receipts,contacts,strikes,covered,plannedMiss;
    static readonly HashSet<(int,int)> masks=new();
    static void Check(bool yes,string issue)
    {
        checks++;
        if(!yes)throw new InvalidOperationException(issue);
    }
    static TowerStack Forge(uint seed)=>CampaignFull.Build(seed,Rooms,true,true,true,true);
    static uint Seed(int i)=>i==0?41u:i==1?73104581u:unchecked(0x129faf3du+2654435761u*(uint)i);
    static (int first,int last) Reached(TowerStack tower,int rank)
    {
        int first=-1,last=-1;
        for(int i=0;i<TowerStack.Lanes;i++)
        {
            if(tower.PredictStopFloor(TowerStack.LaneX(i))<rank)continue;
            if(first<0)first=i;
            last=i;
        }
        return(first,last);
    }
    static void Sensor()
    {
        // Both endpoints miss this narrow crest. Directional sweeps still
        // detect the first contact and report its substep time.
        var s=new S.Outline(-.15,.15,-.1,new double[]{.10,.10,1,.10,.10});
        Check(s.Cross(-.12,.55,.12,.55,out double f)&&Math.Abs(f-.095/.24)<1e-8,"missed horizontal sweep");
        Check(s.Cross(.12,.55,-.12,.55,out double b)&&Math.Abs(b-f)<1e-8,"reverse sweep");
        Check(s.Cross(0,2,0,0,out double exact)&&exact==.5,"vertical through both sides");
        Check(!s.Cross(-.1,1.1,.1,1.05,out _)&&!s.Cross(-1.16,.5,-1.16,0,out _)&&
            !s.Cross(.12,-.1,-.12,-.2,out _)&&!s.Cross(0,.3,0,.4,out _),"false positive");
    }
    static void Flight(TowerStack tower,double x,int expected,int hz=20,bool retry=false,bool witness=false,bool home=false)
    {
        var a=new Fall();var b=new Fall();
        var routeA=new CampaignRun();var routeB=new CampaignRun();
        Check(a.SetStack(tower)&&b.SetStack(Forge(tower.Seed))&&a.Stack.RouteKey==b.Stack.RouteKey,"same physical build");
        a.Aim(x);b.Aim(x);
        var deep=new S(b);var kitchen=new S(b,home:true);
        var swept=home?kitchen:deep;
        var left=home?S.Prop.Hamper:S.Prop.HollowStone;
        var right=home?S.Prop.DishRack:S.Prop.FossilJaw;
        var layout=swept.Layout;
        int rank=layout.Rank;
        double firstTime=0;
        for(int attempt=0;attempt<(retry?2:1);attempt++)
        {
            Check(attempt==0?a.Release()&&b.Release():a.Retry()&&b.Retry(),"launch");
            routeA.Begin(a,false);routeB.Begin(b,false);deep.Begin();kitchen.Begin();
            Check(swept.Count==0&&swept.Layout.Equals(layout),"retarget or stale state after retry");
            int ticks=0,seen=0;
            while(a.State==Fall.Phase.Falling&&ticks++<2000*hz)
            {
                a.Tick(1d/hz);routeA.Observe(a);b.Tick(1d/hz);routeB.Observe(b);
                Check(a.X==b.X&&a.Time==b.Time&&a.State==b.State&&a.OpenedCount==b.OpenedCount&&
                    a.Velocity==b.Velocity&&a.NextSurface==b.NextSurface&&a.StopFloor==b.StopFloor&&
                    a.Bottom==b.Bottom&&a.Depth==b.Depth&&a.Count==b.Count&&a.Charge==b.Charge&&
                    a.SideLoan==b.SideLoan&&a.Held==b.Held,"observer changed simulation");
                Check(swept.Count>=seen&&swept.Count<2,"duplicate or wrong-side trigger");
                seen=swept.Count;
            }
            Check(a.State==Fall.Phase.Stopped&&b.State==Fall.Phase.Stopped,"simulation timed out");
            int mask=(swept.At(left).Broken?1:0)|(swept.At(right).Broken?2:0);
            Check(mask==expected&&seen==(expected==0?0:1),$"seed={tower.Seed}, x={x}, storey={rank+1}, got {mask} not {expected}");
            Check((rank<0||expected==0||a.StopFloor>=rank)&&swept.Layout.Equals(layout),"moved or unreachable target");
            double slabTime=0;
            for(int i=0;i<a.Count;i++)
            {
                var old=a.Events[i];var observed=b.Events[i];
                Check(old.Equals(observed),"ledger contact changed");
                contacts++;
                if(!old.IsFixture&&old.Storey==rank)slabTime=old.Time;
            }
            Check(a.StopFloor==tower.PredictStopFloor(x),"not the fixed-lane prediction");
            if(mask!=0)
            {
                var id=mask==1?left:right;
                var hit=swept.At(id);
                Check(hit.X==a.X&&hit.Time<slabTime&&hit.Time>0&&hit.Y>0&&hit.Y<1.66,"not an actual pre-slab contact");
                Check(attempt==0||hit.Time==firstTime,"retry changed strike time");
                firstTime=hit.Time;
                strikes++;
            }
            else if(rank>=0&&a.StopFloor>=rank)plannedMiss++;
            Check(CampaignDecor.Signature(a)==CampaignDecor.Signature(b),"actual proof signature changed");
            bool arrived=routeA.TakeCore(out var ha);
            Check(arrived==routeB.TakeCore(out var hb)&&ha.Equals(hb)&&
                Core51Evidence.Matches(a,tower,ha)==Core51Evidence.Matches(b,b.Stack,hb),"Core51 evidence changed");
            Check(CampaignCredits.Evidence(a,out int n,out ulong money),"stock receipt invalid");
            Check(CampaignCredits.Evidence(b,out int m,out ulong other)&&n==m&&money==other,"receipt inputs changed");
            var oldReceipt=CampaignCredits.Settle(default,1,n,money);
            var newReceipt=CampaignCredits.Settle(default,1,m,other);
            Check(oldReceipt.Valid&&newReceipt.Valid&&oldReceipt.Same(newReceipt),"first payout changed");
            oldReceipt=CampaignCredits.Settle(oldReceipt,2,n,money);
            newReceipt=CampaignCredits.Settle(newReceipt,2,m,other);
            Check(oldReceipt.Same(newReceipt)&&newReceipt.Valid&&newReceipt.Receipt.Credited==0,"repeat payout changed");
            receipts+=2;flights++;
            if(witness&&attempt==0)Console.WriteLine($"PASS seed={tower.Seed} storey={rank+1} x={x} stop={a.StopFloor+1} mask={mask} t={firstTime:F4}/slab={slabTime:F4} contacts={CampaignDecor.Signature(a):x16}");
        }
    }
    static void Domestic()
    {
        int start=flights,hits=strikes,passed=plannedMiss,rows=0,second=0,edge=0;
        Check(S.ChooseHome(null).Rank<0,"null home");
        for(uint i=0;i<1024;i++)
        {
            var tower=Forge(i);var pair=S.ChooseHome(tower);
            var micro=CampaignComposer.Build(i,Rooms,true,true,true,true);
            Check(S.ChooseHome(micro).Rank<0&&S.Choose(micro).Rank<0,"micro exposure");
            int rank=pair.Rank;
            if(rank<0)continue;
            rows++;if(rank==1)second++;
            if(pair.Left< -3)edge++;
            var floor=tower[rank];
            Check(rank>0&&rank<24&&floor.Shell==RoomShell.Apartment&&floor.Fixture==FloorFixture.None&&
                floor.Material==FloorMaterial.Plaster&&!floor.Supported&&!CampaignDecor.Choose(tower,rank,true).Active,
                "displaced original content");
            Check(pair.Left==-pair.Right&&(pair.Left==-2.4||pair.Left==-3.64),"unsupported placement");
            // Do not fill holes between the surviving apertures. Drive the
            // actual trajectories even at both sides of the aiming window.
            bool Reach(double x)=>tower.PredictStopFloor(x)>=rank;
            double left=Reach(-2.4)?-2.4:-1.2,right=Reach(2.4)?2.4:1.2;
            double bypass=Reach(0)?0:Reach(-1.2)?-1.2:1.2;
            foreach(double drift in new[]{0.0,-.145,.145})
            {
                Check(Reach(left+drift)&&Reach(right+drift)&&Reach(bypass+drift),"blocked aperture");
                Flight(tower,left+drift,1,i%3==0?5:20,home:true);
                Flight(tower,right+drift,2,i%5==0?60:20,home:true);
                Flight(tower,bypass+drift,0,home:true);
            }
        }
        Check(rows>620&&second>80&&edge>0,"opening coverage regression");
        Console.WriteLine($"PASS opening: eligible {rows}/1024, second storey {second}, wide anchors {edge}; "+
            $"{flights-start} matched trials, {strikes-hits} strikes, {plannedMiss-passed} real bypasses.");
        var quick=Forge(9);var starter=Forge(41);
        Check(S.ChooseHome(quick).Rank==1&&S.ChooseHome(starter).Rank==7,"starter changed");
        foreach(var tower in new[]{quick,starter})
        {
            Flight(tower,tower.Seed==9?-2.4:-1.2,1,20,true,true,true);
            Flight(tower,2.4,2,20,true,true,true);
            Flight(tower,0,0,20,true,true,true);
        }
        Flight(starter,-2.4,0,20,true,true,true); // stopped before the room
        Console.WriteLine($"PASS combined: {flights} matched trials, {strikes} contacts, {contacts} identical legacy events, "+
            $"{receipts} identical receipts, {checks} checks.");
    }
    static void Main()
    {
        Sensor();
        Check(S.Choose(null).Rank<0,"null tower");
        const int size=512;
        for(int i=0;i<size;i++)
        {
            uint seed=Seed(i);
            var t=Forge(seed);var plan=S.Choose(t);
            Check(plan.Equals(S.Choose(Forge(seed))),"unstable regeneration");
            Check(S.Choose(CampaignComposer.Build(seed,Rooms,true,true,true,true)).Rank<0,"micro changed");
            Check(S.Choose(UpperTower.Compose(seed,UpperProfile.Mixed24,Rooms,true,true,true,true)).Rank<0,"24 changed");
            if(plan.Rank<0)
            {
                if(i<10)Flight(t,t.CertifiedX,0);
                continue;
            }
            covered++;
            int rank=plan.Rank;
            var floor=t[rank];
            Check(t.Campaign.At(CampaignPhase.Deep).First+2<=rank&&rank<t.Campaign.At(CampaignPhase.Deep).Last&&
                floor.Fixture==FloorFixture.None&&!floor.Supported&&floor.Material==FloorMaterial.Plaster&&
                CampaignDecor.ExistingDeepShell(t,rank)==3&&!CampaignDecor.Choose(t,rank,true).Active,
                "heavy, flank, terminal or incompatible shell overwritten");
            var (left,right)=Reached(t,rank);
            Check(left>=0&&left<right&&plan.Left>=-4.051&&plan.Right<=4.051&&plan.Right-plan.Left>=4,"no two legal rails");
            masks.Add((left,right));
            Flight(t,TowerStack.LaneX(left),1,i%3==0?5:20,i<10);
            Flight(t,TowerStack.LaneX(right),2,i%5==0?60:20,i<10);
        }
        var starter=Forge(41);var symmetric=Forge(73104581);
        Check(S.Choose(starter).Rank==306&&S.Choose(symmetric).Rank==299,"selected-room drift");
        Flight(starter,.98,1,20,true,true);Flight(starter,2.62,2,20,true,true);
        Flight(starter,2.18,0,20,true,true);Flight(starter,-2.4,0,20,true,true);
        Flight(symmetric,-2.4,1,20,true,true);Flight(symmetric,2.4,2,20,true,true);
        Check(plannedMiss>=2,"clean bypass missing");
        Check(covered==size&&masks.Count==10,"pilot seed or anchor coverage regressed");
        Console.WriteLine($"PASS deep smash: eligible {covered}/{size} seeds; max one room per campaign, distinct rail sets {masks.Count}; {flights} matched trials, {strikes} contacts, {contacts} identical legacy events, {receipts} identical receipts, {checks} checks.");
        Domestic();
    }
}

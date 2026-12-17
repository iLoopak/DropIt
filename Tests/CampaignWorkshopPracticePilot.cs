using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class CampaignWorkshopPracticePilot
{
    const ulong Shells=3839;
    static int checks,lessons;
    static void Check(bool yes,string tag){checks++;if(!yes)throw new InvalidOperationException(tag);}
    sealed class VerifyStore : ICampaignWalletStore
    {
        internal CampaignWalletState State;
        internal int Writes;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState old,in CampaignWalletState next)
        {if(!old.Same(State)||!next.Valid)return false; State=next;Writes++;return true;}
    }
    static TowerStack Practice(uint seed)=>ForkLessonProfile.ThreeFloors(
        UpperTower.Compose(seed,UpperProfile.Mixed24,Shells,true,true,true,true));
    static string Host(Fall f)=>$"{f.Stack.Fingerprint}|{f.X:R}:{f.AimX:R}:{f.Bottom:R}:{f.Time:R}:{f.State}:{f.Count}:{f.OpenedCount}:{f.StopFloor}|"+
        string.Join(';',f.Events.Take(f.Count).Select(h=>$"{h.Storey}:{h.Floor}:{h.X:R}:{h.Time:R}:{h.Energy:R}:{h.Resistance:R}:{h.Open}:{h.Boosted}:{h.Bypassed}"));
    static bool Offer(EconomyFlow w,Fall f,bool enabled=true,bool actual=true)
        =>CampaignWorkshopPracticeGate.Offer(enabled,actual&&w.IsCampaignWallet,w.CanCampaignPractice,f.State);
    static WorkshopTreeContext View(EconomyFlow w,bool trial,bool scoped=true)=>new(w?.Profile??default,w?.Available==true,w?.CanBuy==true,
        trial,WorkshopReached.None,scoped&&w?.IsCampaignWallet==true);
    static EconomyReceipt Complete(Fall f,EconomyFlow w,double x)
    {
        f.Aim(x);Check(f.Release(),"actual campaign release");w.Begin(f);
        for(int i=0;i<14000&&f.State==Fall.Phase.Falling;i++)f.Tick(1d/30);
        Check(f.State==Fall.Phase.Stopped&&w.Finish(f)==EconomyFinish.Paid,"actual campaign completion");
        return w.Profile.Receipt;
    }
    static int Node(string id)=>Enumerable.Range(0,WorkshopDagChart.Count).Single(n=>WorkshopDagChart.Node(n).Id==id);

    enum Path { Safe, Wrong, Timely, NoPress, LeaveAtCue, LeaveAtRoof }
    static void Lesson(WorkshopForkSession s,Path path,int hz,bool jitter)
    {
        Check(s.Sim.Stack.FloorCount==3&&s.Sim.Stack.Fork.IsShort&&s.Sim.Stack.Campaign==null&&s.Open()&&!s.Open(),
            "a genuine three-storey isolated session, never restarts while active");
        if(path==Path.LeaveAtRoof){Check(s.Leave(false)==ForkPracticeResult.None,"initial back never creates result");return;}
        Check(s.Choose(path==Path.Safe?1:2)&&s.Start(false)&&!s.Start(true),"correct separate rail from rest");
        double cue=double.NaN,elapsed=0;
        bool attempted=false;
        while(s.Sim.State==Fall.Phase.Falling&&elapsed<18)
        {
            double dt=jitter&&(int)Math.Round(elapsed*hz)%23==13?.183:1d/hz;
            s.Step(dt);elapsed+=dt;
            if(s.Sim.SideLoan==Fall.SideLoanPhase.Ready&&double.IsNaN(cue))cue=elapsed;
            if(path==Path.LeaveAtCue&&!double.IsNaN(cue))
            {
                Check(s.Leave(false)==ForkPracticeResult.None&&!s.Active&&s.Sim.Count==0&&s.Sim.OpenedCount==0,
                    "Esc cancels actual transient fall, no completed fallback");
                lessons++;return;
            }
            if(!attempted&&(path==Path.Wrong||path==Path.Timely)&&!double.IsNaN(cue)&&elapsed-cue>=.55)
            {
                attempted=true;int dx=path==Path.Timely?s.Sim.Stack.Fork.Direction:-s.Sim.Stack.Fork.Direction;
                Check(s.Press(dx)&&!s.Press(dx),"one real corrective press in drill only");
            }
        }
        Check(s.Sim.State==Fall.Phase.Stopped&&s.Sim.OpenedCount<=2,"only three actual floors");
        switch(path)
        {
            case Path.Safe:Check(Math.Abs(s.Sim.Depth-16.85)<1e-8,"known safe actual obstacle at 16.85");break;
            case Path.Timely:Check(s.Sim.Depth==18&&s.Sim.ForkPassed&&attempted,"genuine corrected hit at 18 m");break;
            default:Check(s.Sim.Depth==12&&s.Sim.StopFloor==s.Sim.Stack.Fork.Gate&&
                s.Outcome==(path==Path.Wrong?ForkPracticeResult.WrongSide:ForkPracticeResult.NoPress),
                $"miss / wrong hits true reinforcement: {path}/{s.Sim.Stack.Seed}/{hz}/{jitter} depth={s.Sim.Depth:R}");
                break;
        }
        var result=s.Outcome;
        s.Step(WorkshopForkSession.AutoReturnSec+.01);
        Check(s.ShouldReturn&&s.Leave(true)==result&&!s.Active&&s.Sim.Count==0&&s.Sim.State==Fall.Phase.Aiming,
            "result then exact same workshop return");
        lessons++;
    }

    static void Raz(EconomyFlow w,Fall host,VerifyStore store)
    {
        // A Ráz-only opt-in reuses offer eligibility but not the old impulse
        // toggle. No new sale, currency, writer, or passive license exists.
        var view=new WorkshopTreeContext(w.Profile,w.Available,w.CanBuy,false,WorkshopReached.None,
            campaignPractice:w.IsCampaignWallet,razTrial:Offer(w,host));
        var empty=new WorkshopTreeContext(default,true,false,false,WorkshopReached.None,
            campaignPractice:true,razTrial:true);
        Check(empty.For("strike.coupler")==WorkshopIntent.None&&view.For("strike.coupler")==WorkshopIntent.Practice&&
            view.For("steer.impulse")==WorkshopIntent.None&&view.For("read.prusvit")==WorkshopIntent.None,
            "only scoped free Ráz at zero balance after real receipt");
        foreach(var n in WorkshopSkillCatalog.All)
            Check(view.For(n.Id)==(n.Id=="strike.coupler"?WorkshopIntent.Practice:WorkshopIntent.None),
                "other fifty-map cells have no new action");
        var node=new WorkshopDagFocus();
        Check(node.Input(WorkshopCommand.None,Node("strike.coupler"),false,false,view)==WorkshopIntent.None&&node.Pinned&&
            node.Input(WorkshopCommand.Confirm,-1,false,false,view)==WorkshopIntent.Practice,
            "pin then Confirm sends only free practice");
        var snapshot=store.State;int writes=store.Writes;string before=Host(host);
        var s=new RazPracticeSession();
        Check(s.Sim.Stack.FloorCount==3&&s.Sim.Stack.Campaign==null&&s.Open()&&s.Sim.PickupVisible(0)&&
            !s.PressE()&&s.Start(),"three slabs, real uncollected weight, early E ignored");
        for(int i=0;i<1000&&s.Sim.State==Fall.Phase.Falling;i++)s.Step(1d/60);
        Check(s.Sim.Depth==12&&s.Outcome==RazPracticeOutcome.HeldAtBrace,"no-E physical stop");
        Check(s.Start(),"same aim retry");
        for(int i=0;i<1000&&!s.Ready&&s.Sim.State==Fall.Phase.Falling;i++)s.Step(1d/60);
        Check(s.PressE()&&!s.PressE(),"one real activation at the visible cue");
        for(int i=0;i<1000&&s.Sim.State==Fall.Phase.Falling;i++)s.Step(1d/60);
        Check(s.Sim.Depth==18&&s.Sim.Events[1].Boosted&&!s.Sim.Events[2].Open&&
            s.Leave(true)==RazPracticeOutcome.ThroughWithWeight,"only one eligible brace; real closed catch");
        Check(snapshot.Same(store.State)&&writes==store.Writes&&before==Host(host)&&node.Pinned&&
            node.ItemId=="strike.coupler"&&w.Finish(s.Sim)==EconomyFinish.None,
            "host receipt, zero balance, fall, and pinned focus remain exactly the same");
    }

    static void Main()
    {
        var t=CampaignFull.Build(41,Shells,true,true,true,true);
        var f=new Fall();Check(f.SetStack(t),"true long host");
        var store=new VerifyStore();
        var flow=new EconomyFlow(new CampaignWallet(store));
        var n=new WorkshopDagFocus();
        int prusvit=Node("read.prusvit"),impulse=Node("steer.impulse");

        Check(!Offer(flow,f)&&View(flow,true).For("steer.impulse")==WorkshopIntent.None,
            "actual host and view gate closed before genuine completion");
        Check(View(flow,Offer(flow,f)).For("steer.impulse")==WorkshopIntent.None&&
            !View(flow,true,false).CanTry&&!View(null,true).CanTry,"no idle/fake book capability");
        var first=Complete(f,flow,-2.4);
        Check(first.Total==8&&flow.Profile.Balance==8&&Offer(flow,f)&&!Offer(flow,f,false)&&!Offer(flow,f,true,false),
            "free lesson unlocked immediately, excludes other scopes");
        var credits=View(flow,Offer(flow,f));
        int actions=0;
        for(int i=0;i<WorkshopDagChart.Count;i++)
        {
            var intent=credits.For(WorkshopDagChart.Node(i).Id);
            if(intent!=WorkshopIntent.None)actions++;
            Check(intent==(i==prusvit?WorkshopIntent.Buy:i==impulse?WorkshopIntent.Practice:WorkshopIntent.None),
                "only paid Insight and free Impulse, no invented price or Ráz");
        }
        Check(actions==2&&n.Input(WorkshopCommand.None,impulse,false,false,credits)==WorkshopIntent.None&&n.Pinned&&
            n.Input(WorkshopCommand.Confirm,-1,false,false,credits)==WorkshopIntent.Practice&&store.Writes==1,
            "selecting/pinning never charges; one explicit confirmation opens practice");
        var loaded=store.State;var held=Host(f);
        var p41=new WorkshopForkSession(Practice(41));var p42=new WorkshopForkSession(Practice(42));
        foreach(var type in Enum.GetValues<Path>())
        foreach(int hz in new[]{15,20,60,144})
        foreach(bool jitter in new[]{false,true})
        {
            Lesson(p41,type,hz,jitter);Lesson(p42,type,hz,jitter);
            Check(loaded.Same(store.State)&&Host(f)==held&&store.Writes==1&&flow.CanBuy&&
              n.ItemId=="steer.impulse"&&n.Pinned,"preserved exact wallet/receipt/seed, motion, and pinned card");
        }
        Check(flow.BuyInsight()==EconomyPurchase.Bought&&flow.Profile.Balance==0&&Offer(flow,f),
            "practice stays free and available after real -8 with zero remaining");
        Check(Complete(f,flow,-2.4).Total==0&&Offer(flow,f)&&
            View(flow,Offer(flow,f)).For("steer.impulse")==WorkshopIntent.Practice,"zero actual retry doesn't remove lesson");
        Raz(flow,f,store);
        Check(f.Retry()&&f.State==Fall.Phase.Falling&&!Offer(flow,f),"not during a genuine paid fall");
        flow.Begin(f);flow.Cancel();
        Check(flow.BuyInsight()==EconomyPurchase.Owned,"free session not a second purchase");
        var standard=new EconomyFlow(new MemoryEconomyStore());
        Check(!Offer(standard,f)&&!View(standard,true).CanTry,"normal 12/24 never borrow this branch");
        Console.WriteLine($"PASS {checks} checks and {lessons} actual mini falls; 2 directions and 15/20/60/144Hz with 183ms stalls; pinned return, no host body/credit writes, no altered gameplay.");
    }
}

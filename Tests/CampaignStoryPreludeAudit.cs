using System;
using DropIt;

internal static class CampaignStoryPreludeAudit
{
    const ulong Shells=3839;
    static int checks;
    static void Check(bool yes,string m)
    {checks++;if(!yes)throw new InvalidOperationException(m);}

    static void ScopeAndFit()
    {
        const string flag=CampaignStoryPrelude.Flag;
        Check(CampaignStoryPrelude.Requested(new[]{flag,"-campaignSlice"},false,false),
            "explicit live narrative should mount");
        foreach(var off in new[]{"-layoutSeed","-campaignProof","-campaignMicro","-devInfiniteMass","-devBoard"})
            Check(!CampaignStoryPrelude.Requested(new[]{flag,"-campaignSlice",off},false,false),"excluded: "+off);
        Check(!CampaignStoryPrelude.Requested(new[]{flag},false,false)&&
            !CampaignStoryPrelude.Requested(new[]{"-campaignSlice"},false,false)&&
            !CampaignStoryPrelude.Requested(new[]{flag,"-campaignSlice"},true,false)&&
            !CampaignStoryPrelude.Requested(new[]{flag,"-campaignSlice"},false,true),"default, short, editor or proof");
        bool Good(StoryPreludeFrame f,int w,int h,double wall,out CampaignStoryPrelude.Box where)=>
            CampaignStoryPrelude.Fit(f,w,h,0,0,w,h,wall,out where);
        foreach(var f in new[]{StoryPreludeFrame.Pair,StoryPreludeFrame.Missing})
        {
            Check(Good(f,1440,900,326,out var wide)&&Good(f,640,480,124,out var compact),"title should fit wide and 4:3");
            Check(wide.Y+wide.Height<900*.267&&Good(f,640,480,124,out compact)&&
                compact.Y+compact.Height<480*.267&&compact.X+compact.Width<640*.45,"title doesn't compete with existing key card");
            Check(!Good(f,720,900,326,out _),"portrait title reserves different text rectangle");
        }
        Check(!Good(StoryPreludeFrame.Copy,640,480,124,out _)&&!Good(StoryPreludeFrame.RoofTag,640,480,124,out _),
            "cold small screen doesn't cover controls");
        Check(Good(StoryPreludeFrame.Copy,1440,900,318,out var copy)&&copy.Y>=459&&
            copy.X+copy.Width+16<=318&&copy.X+copy.Width<1440*.44,"authentic result print in left gutter");
        Check(Good(StoryPreludeFrame.RoofTag,1440,900,460,out var roof)&&roof.Y>163&&roof.X+roof.Width+16<460,
            "roof tag clear of the normal launch controls");
        for(int w=640;w<2600;w+=43)
        for(int h=480;h<1920;h+=71)
        foreach(var state in new[]{StoryPreludeFrame.Pair,StoryPreludeFrame.Missing,StoryPreludeFrame.RoofTag,StoryPreludeFrame.Copy})
        {
            double border=.5*w-6.84*h/14.88;
            if(!CampaignStoryPrelude.Fit(state,w,h,11,14,w-8,h-12,border,out var r))continue;
            Check(r.X>=11&&r.Y>=14&&r.X+r.Width<=w-8&&r.Y+r.Height<=h-12,
                "positioned print protrudes from viewport");
            if(state is StoryPreludeFrame.RoofTag or StoryPreludeFrame.Copy)
                Check(r.X+r.Width+16<=border,"print covers the visible shaft");
            else Check(r.X+r.Width<=.445*w&&r.Y+r.Height<=.251*h,"print intrudes into normal title prompt");
        }
    }

    static void Title()
    {
        foreach(bool quiet in new[]{false,true})
        foreach(int wait in new[]{0,12,100,200})
        foreach(int hz in new[]{24,60,144})
        {
            var timing=new StartupSplashTiming(quiet);
            var view=new CampaignStoryPrelude();
            var f=new Fall();
            double dt=1d/hz;
            bool Idle()=>timing.Phase is SplashPhase.Ready or SplashPhase.NeedNeutral;
            StoryPreludeFrame Observe(bool active=true)=>view.Read(Idle(),timing.Blocking,active,quiet, f.State,0,false,false,dt);
            timing.Advance(0,true,false,false);
            var current=Observe();
            Check(current==(quiet?StoryPreludeFrame.Missing:StoryPreludeFrame.Pair),"first poster");
            for(int i=0;i<wait;i++){timing.Advance(dt,true,false,false);current=Observe();}
            if(wait>0)Check(current==(quiet||(wait+1)*dt>=CampaignStoryPrelude.Turn?StoryPreludeFrame.Missing:StoryPreludeFrame.Pair),
                "one reveal in title only");
            Check(Observe(false)==StoryPreludeFrame.None,"off focus");
            Check(timing.Advance(0,true,true,true)&&timing.Phase==SplashPhase.Reveal,"any key still gets the existing press");
            Check(Observe()==StoryPreludeFrame.None&&f.State==Fall.Phase.Aiming&&f.Count==0&&f.Depth==0,
                "same key poked the poster or launched the washer");
            for(int i=0;i<130;i++)
                timing.Advance(dt,true,false,true);
            Check(timing.Phase==SplashPhase.Release&&timing.Blocking&&Observe()==StoryPreludeFrame.None,
                "held initial key must still wait");
            Check(timing.Advance(dt,true,false,false)&&timing.Phase==SplashPhase.Done&&
                Observe()==StoryPreludeFrame.RoofTag,"neutral handoff and a single incidental tag");
            Check(f.Release()&&Observe()==StoryPreludeFrame.None,"tag during a real fall");
        }
    }

    static void NativeFrameHitch()
    {
        var clock=new StartupSplashTiming(false);
        var prelude=new CampaignStoryPrelude();
        var body=new Fall();
        StoryPreludeFrame Frame(double dt,bool focus=true)=>prelude.Read(
            clock.Phase is SplashPhase.Ready or SplashPhase.NeedNeutral,
            clock.Blocking,focus,false,body.State,0,false,false,dt);
        clock.Advance(2.187659,true,false,false);
        Check(clock.Phase==SplashPhase.Ready&&Frame(2.187659)==StoryPreludeFrame.Pair,
              "native cold 2.19 s frame must not swallow the first print");
        Check(Frame(60,false)==StoryPreludeFrame.None&&Frame(2.08)==StoryPreludeFrame.Pair,
              "focus loss freezes the title print and resume hitch cannot swallow it either");
        for(int i=0;i<32;i++)Frame(1d/60);
        Check(Frame(0)==StoryPreludeFrame.Missing&&Frame(5,false)==StoryPreludeFrame.None&&
              Frame(0)==StoryPreludeFrame.Missing,"stable second print on returning focus");
        Check(clock.Advance(0,true,true,true)&&Frame(0)==StoryPreludeFrame.None,
              "slow first frame changes neither the existing any-key transition nor the held fence");
        for(int i=0;i<36;i++)clock.Advance(1d/60,true,false,true);
        Check(clock.Phase==SplashPhase.Release&&clock.Blocking&&body.Count==0&&Frame(.1)==StoryPreludeFrame.None,
              "0.60 s stock reveal and held release fence unchanged");
        Check(clock.Advance(0,true,false,false)&&clock.Phase==SplashPhase.Done&&
              Frame(0)==StoryPreludeFrame.RoofTag&&body.State==Fall.Phase.Aiming,
              "title done after release with no automatic fall");
        var quiet=new CampaignStoryPrelude();
        Check(quiet.Read(true,true,true,true,body.State,0,false,false,2.187659)==StoryPreludeFrame.Missing,
              "reduced motion goes straight to the still");
    }

    sealed class Memory : ICampaignWalletStore
    {
        internal CampaignWalletState State;
        internal int Writes;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState old,in CampaignWalletState next)
        {
            if(!old.Same(State)||!next.Valid||next.Revision!=old.Revision+1)return false;
            State=next;Writes++;return true;
        }
    }

    static EconomyReceipt Cast(Fall f,TowerStack t,EconomyFlow flow,double x)
    {
        Check(f.SetStack(t,allowPickup:false),"physical campaign");
        f.Aim(x);Check(f.Release(),"actual roof release");
        flow.Begin(f);
        for(int i=0;i<32000&&f.State==Fall.Phase.Falling;i++)f.Tick(1d/60);
        Check(f.State==Fall.Phase.Stopped&&flow.Finish(f)==EconomyFinish.Paid,"native algorithm genuine completed ledger result");
        return flow.Profile.Receipt;
    }

    static void Run()
    {
        var t=CampaignFull.Build(41,Shells,true,true,true,true);
        var f=new Fall();var mem=new Memory();var w=new EconomyFlow(new CampaignWallet(mem));
        var intro=Cast(f,t,w,-2.4);
        Check(intro.Warmup==8&&intro.Credited==8&&f.IsOpen(0)&&f.IsOpen(1)&&f.StopFloor<t.Campaign.Ground&&
            CampaignStoryPrelude.Warmup(f,w.LastFinish,in intro,true),"true +8 first intro receipt");
        Check(!CampaignStoryPrelude.Warmup(f,EconomyFinish.Unavailable,in intro,true)&&
            !CampaignStoryPrelude.Warmup(f,w.LastFinish,in intro,false),"can't show on failed or hidden receipt");
        var snapshot=mem.State;int writes=mem.Writes;var view=new CampaignStoryPrelude();
        StoryPreludeFrame Draw(CampaignStoryPrelude x,bool cover=false,bool deep=false,bool focused=true,double dt=0)=>
            x.Read(false,cover,focused,false,f.State,intro.Attempt,CampaignStoryPrelude.Warmup(f,w.LastFinish,in intro,true),deep,dt);
        Check(Draw(view)==StoryPreludeFrame.Copy&&Draw(view)==StoryPreludeFrame.Copy,"first genuine warm-up gets a short print");
        Check(Draw(view,true)==StoryPreludeFrame.None&&Draw(view)==StoryPreludeFrame.None,
            "workshop cover stops rather than queues a fresh animation");
        var missed=new CampaignStoryPrelude();
        Check(Draw(missed,focused:false)==StoryPreludeFrame.None&&Draw(missed)==StoryPreludeFrame.None,
             "old clue not replayed after refocus");
        var compact=new CampaignStoryPrelude();
        Check(Draw(compact)==StoryPreludeFrame.Copy,"copy is intended before rendering area is judged");
        compact.HideCopy();
        Check(Draw(compact)==StoryPreludeFrame.None,"small screen hides without backfill");
        var complete=new CampaignStoryPrelude();Check(Draw(complete)==StoryPreludeFrame.Copy,"same event in new view harness");
        for(int i=0;i<240;i++)Draw(complete,dt:1d/60);
        Check(Draw(complete)==StoryPreludeFrame.None,"docket not kept permanently in the result");
        Check(mem.State.Same(snapshot)&&writes==mem.Writes,"renderer writes neither receipt nor profile");

        var retry=Cast(f,t,w,-2.4);
        Check(retry.Attempt>intro.Attempt&&retry.Credited==0&&retry.Warmup==0&&
            !CampaignStoryPrelude.Warmup(f,w.LastFinish,in retry,true),"accepted real +0 replay has no clue");
        Check(view.Read(false,false,true,false,f.State,retry.Attempt,false,false,0)==StoryPreludeFrame.None,
            "no second clue after paid retry even without a render clock");

        var freshStore=new Memory();var fresh=new EconomyFlow(new CampaignWallet(freshStore));var direct=new Fall();
        var end=Cast(direct,t,fresh,t.CertifiedX);
        Check(direct.IsOpen(t.Campaign.Ground)&&direct.StopFloor==t.Campaign.Core&&
            CampaignStoryPrelude.Warmup(direct,fresh.LastFinish,in end,true),"valid intro can happen on a much deeper first run");
        var priority=new CampaignStoryPrelude();
        Check(priority.Read(false,false,true,false,direct.State,end.Attempt,true,true,0)==StoryPreludeFrame.None&&
            priority.Read(false,false,true,false,direct.State,end.Attempt,true,false,0)==StoryPreludeFrame.None,
            "first genuine core has priority, missed early clue never replays");
    }

    public static void Main()
    {
        ScopeAndFit();Title();NativeFrameHitch();Run();
        Console.WriteLine($"PASS story prelude {checks} assertions; exact stock title clock, real +8, +0 and direct core.");
    }
}

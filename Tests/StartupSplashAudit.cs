using System;
using DropIt;

internal static class StartupSplashAudit
{
    static int checks,pairs;
    const ulong Shells=3839;
    static void Check(bool ok,string why)
    {
        checks++;
        if(!ok)throw new InvalidOperationException(why);
    }

    static void Pose(SplashFrame p,bool reduced)
    {
        Check(p.Close>=0&&p.Close<=1&&p.Print>=0&&p.Print<=1&&p.Veil>=0&&p.Veil<=1,
            "non-finite or out-of-range splash blend");
        Check(p.Lift>-.073&&p.Lift<.245&&Math.Abs(p.Roll)<3.05&&Math.Abs(p.Yaw)<2.16,
            "render-only swing escaped short hoist bounds");
        if(reduced)
            Check(p.Lift==0&&p.Roll==0&&p.Yaw==0&&p.Close is 0 or 1,
                "reduced motion moves the real mesh or interpolates the camera");
    }

    static void Fence(StartupSplashTiming g,double dt,bool reduced,bool shortcut)
    {
        Check(g.Blocking&&g.Phase==SplashPhase.NeedNeutral,"initially accepts the key used to open the app");
        Check(g.Advance(dt,true,true,true)&&g.Phase==SplashPhase.NeedNeutral,"held startup key passed");
        for(int i=0;i<38;i++)
            Check(g.Advance(dt,true,false,true)&&g.Phase==SplashPhase.NeedNeutral,"repeat armed startup");
        Check(g.Advance(dt,true,false,false)&&g.Phase==SplashPhase.Ready,"fresh focused neutral frame not armed");

        Check(g.Advance(dt,false,true,true)&&g.Phase==SplashPhase.NeedNeutral,"stale focus retained arming");
        Check(g.Advance(dt,true,true,true)&&g.Phase==SplashPhase.NeedNeutral,"refocus key carried into startup");
        Check(g.Advance(dt,true,false,false)&&g.Phase==SplashPhase.Ready,"fresh neutral after second focus");
        for(int i=0;i<23;i++)
        {
            Check(g.Advance(dt,true,false,false)&&g.Phase==SplashPhase.Ready,"idle title stepped simulation");
            Pose(g.Frame,reduced);
        }
        Check(g.Advance(dt,true,true,true)&&g.Phase==SplashPhase.Reveal,"fresh key did not start reveal");
        double clock=0;
        for(int i=0;i<200&&g.Phase==SplashPhase.Reveal;i++)
        {
            clock+=dt;
            var p=g.Frame;
            Check(g.Advance(dt,true,i%3==0,true,shortcut&&i==1),"title press escaped to the game");
            Pose(g.Frame,reduced);
            if(!reduced)
                Check(g.Frame.Close<=p.Close+1e-10,"camera zoom back or overshoot after confirmation");
        }
        if(!shortcut)Check(Math.Abs(clock-(reduced?StartupSplashTiming.QuietSeconds:StartupSplashTiming.RevealSeconds))<=dt+1e-9,
            "reveal no longer tracks unscaled elapsed time");
        Check(g.Phase==SplashPhase.Release&&g.Frame.Close==0&&g.Frame.Lift==0&&g.Frame.Roll==0&&g.Frame.Yaw==0&&
            g.Frame.Print==0&&g.Frame.WaitingForRelease,"no canonical end while key is held");
        for(int i=0;i<20;i++)
            Check(g.Advance(dt,i%3!=0,i%5==1,true)&&g.Phase==SplashPhase.Release,"held handoff leaked auto repeat");
        Check(g.Advance(dt,true,true,false)&&g.Phase==SplashPhase.Release,"new rapid tap passed the neutral handoff");
        Check(g.Advance(dt,true,false,false)&&g.Phase==SplashPhase.Done,"keyup frame should be trapped");
        Check(!g.Advance(dt,true,true,true)&&!g.Blocking,"fresh player input was trapped after splash");
    }

    static Fall Start(uint seed,double x,bool mixed)
    {
        var result=new Fall();
        var profile=mixed?UpperProfile.Mixed24:UpperProfile.Trial12;
        Check(result.SetStack(UpperTower.Compose(seed,profile,Shells,true,true,true,true),allowPickup:true),
            "no baseline tower");
        result.Aim(x);
        return result;
    }

    static void FirstDropParity(uint seed,double x,bool mixed,int hz,bool reduced)
    {
        var control=Start(seed,x,mixed);
        var withTitle=Start(seed,x,mixed);
        var timing=new StartupSplashTiming(reduced);
        Fence(timing,1d/hz,reduced,shortcut:false);
        Check(withTitle.State==Fall.Phase.Aiming&&withTitle.Count==0&&withTitle.Time==0&&withTitle.Depth==0&&
            withTitle.AimX==x&&withTitle.X==x&&withTitle.Bottom==control.Bottom&&withTitle.Stack.Seed==control.Stack.Seed,
            "opened title changed initial simulation");
        Check(control.Release()&&withTitle.Release(),"new press after title could not drop normally");
        for(int i=0;i<56*hz&&control.State==Fall.Phase.Falling;i++)
        {
            control.Tick(1d/hz);
            withTitle.Tick(1d/hz);
        }
        Check(control.State==Fall.Phase.Stopped&&withTitle.State==control.State&&withTitle.Time==control.Time&&
            withTitle.Bottom==control.Bottom&&withTitle.StopFloor==control.StopFloor&&
            withTitle.Count==control.Count&&withTitle.OpenedCount==control.OpenedCount,
            $"normal first drop result differs seed={seed} x={x} mixed={mixed} hz={hz} control={control.State}/{control.Bottom} splash={withTitle.State}/{withTitle.Bottom}");
        for(int i=0;i<control.Count;i++)
            Check(FastStart.Same(control.Events[i],withTitle.Events[i]),"normal first drop event differs");
        pairs++;
    }

    static int Main()
    {
        foreach(bool quiet in new[]{false,true})
        foreach(int hz in new[]{30,60,144})
        {
            Fence(new StartupSplashTiming(quiet),1d/hz,quiet,false);
            Fence(new StartupSplashTiming(quiet),1d/hz,quiet,true);
            foreach(uint seed in new uint[]{4,41,42,8429})
            foreach(double x in new[]{0d,-2.75,2.40})
            foreach(bool mixed in new[]{false,true})FirstDropParity(seed,x,mixed,hz,quiet);
        }
        foreach(double aspect in new[]{double.NaN,double.NegativeInfinity,.16,.55,.72,1.15,1.33333,1.6,2.1,3.8,14})
        {
            Check(double.IsFinite(StartupSplashTiming.CloseSize(aspect)), "bad fallback aspect");
            Check(StartupSplashTiming.ViewportX(aspect) is .5 or .678, "unbounded title focal point");
            Check(StartupSplashTiming.ViewportY(aspect) is .56 or .704, "unbounded title focal height");
        }
        var stalled=new StartupSplashTiming(false);
        stalled.Advance(0,true,false,false);
        stalled.Advance(0,true,true,true);
        stalled.Advance(double.NaN,true,false,true);
        stalled.Advance(-13,true,false,true);
        Check(stalled.Frame.Close==1&&!stalled.Frame.WaitingForRelease,"invalid render clock moved the scene");
        stalled.Advance(180,true,false,true);
        Check(stalled.Phase==SplashPhase.Reveal,"resume from sleep skipped the entire title");
        Console.WriteLine($"PASS {checks} startup checks and {pairs} paired natural falls; no Unity launch or human input verification");
        return 0;
    }
}

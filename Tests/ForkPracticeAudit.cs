using DropIt;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

internal static class ForkPracticeAudit
{
    static int checks,shots;
    static void Check(bool success,string detail){checks++;if(!success)throw new InvalidOperationException(detail);}
    static TowerStack Practice(uint seed)=>ForkLessonProfile.Apply(
        UpperTower.Compose(seed,UpperProfile.Mixed24,3839,true,true,true,true));
    enum Intent { NoInput, OneEarlyHeld, MissingSocket, Wrong, AfterStop, WallTimed, TickTimed }
    sealed record Tape(Fall.Impact[] Hits,double Depth,double End,double X,double Cue,double Trigger,
        double WallTrigger,double WallResult,ForkPracticeResult Result,int Accepted);
    static Tape Cast(TowerStack tower,bool slow,int hz,Intent intent,double delay=0,bool hitPause=true,bool hitch=false)
    {
        var sim=new Fall{HitPause=hitPause};
        var fork=tower.Fork;
        var clock=new ForkPracticeClock();
        var copy=new ForkPracticeFeedback();
        Check(sim.SetStack(tower,allowPickup:true,allowSideLoan:true),"bad tower");
        sim.Aim(fork.RiskyX+(intent==Intent.MissingSocket?-fork.Direction*.175:0));
        Check(sim.Release(),"bad release");
        double wall=0,cue=-1,tickcue=-1,trigger=-1,wallTrigger=-1;
        int n=0,accepted=0;
        bool sent=false,readyNow=false;
        if(intent==Intent.OneEarlyHeld)Act(fork.Direction);
        while(sim.State==Fall.Phase.Falling&&n++<4800)
        {
            if(!sent&&readyNow&&
                (intent==Intent.Wrong||
                 intent==Intent.WallTimed&&wall-cue+1e-10>=delay||
                 intent==Intent.TickTimed&&sim.Time-tickcue+1e-10>=delay))
            {
                // Both paths: exact same stock input API; no tick-time nudges.
                int displayed=ForkPracticeFeedback.SeamArrow(sim);
                Check(displayed==fork.Direction,"false cue on visible geometry");
                Act(intent==Intent.Wrong?-displayed:displayed);
                sent=true;
                Check(!sim.TryPushSide(-displayed),"second simulated edge spent stock again");
            }
            double dt=hitch&&(n%43==31||n%31==28)?.183:1d/hz;
            if(slow&&sim.ForkRisk)clock.Tick(sim,dt);else sim.Tick(dt);
            wall+=dt;
            readyNow=sim.SideLoan==Fall.SideLoanPhase.Ready;
            if(cue<0&&readyNow)
            {
                cue=wall;
                tickcue=sim.Time;
                Check(sim.ForkStock&&sim.ForkPassed&&ForkPracticeFeedback.SeamArrow(sim)==fork.Direction,"ready cue was made up");
            }
        }
        Check(sim.State==Fall.Phase.Stopped&&sim.Count>0&&sim.Charge==Fall.ChargePhase.Off,"ended outside physical test");
        if(intent==Intent.AfterStop)Act(fork.Direction);
        shots++;
        return new Tape(sim.Events.Take(sim.Count).ToArray(),sim.Depth,sim.Time,sim.X,cue,trigger,wallTrigger,wall,
            copy.Result(sim),accepted);
        void Act(int d)
        {
            bool yes=sim.TryPushSide(d);
            copy.Press(sim,d,yes);
            if(!yes)return;
            accepted++;
            trigger=sim.Time;
            wallTrigger=wall;
        }
    }

    static void Same(Tape a,Tape b)
    {
        Check(a.Depth==b.Depth&&a.End==b.End&&a.X==b.X&&a.Trigger==b.Trigger&&a.Hits.Length==b.Hits.Length,
            "a wall clock changed the physical path or command tick");
        for(int i=0;i<a.Hits.Length;i++)Check(FastStart.Same(a.Hits[i],b.Hits[i]),"unequal contact or energy bits");
    }

    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        int trials=0,tapePairs=0;
        var delay=new[]{.30,.50,.75,.99,1.15,1.30,1.50,1.67};
        var correct=new int[2,2,delay.Length];
        var cueDuration=new List<double>();
        var usualDuration=new List<double>();
        uint state=0x5daaf43a;
        for(int i=0;i<256;i++)
        {
            state^=state<<13;state^=state>>17;state^=state<<5;
            var t=Practice(state);
            var p=t.Fork;
            bool hitPause=(i&1)==0;
            foreach(int rate in new[]{15,24,60,144})
            {
                bool hitch=(i%2==0);
                var idle1=Cast(t,false,rate,Intent.NoInput,hitPause:hitPause,hitch:hitch);
                var idle2=Cast(t,true,rate,Intent.NoInput,hitPause:hitPause,hitch:hitch);
                Same(idle1,idle2);
                cueDuration.Add(idle2.WallResult-idle2.Cue);
                usualDuration.Add(idle1.WallResult-idle1.Cue);
                Check(idle1.Result==ForkPracticeResult.NoPress&&idle2.Result==ForkPracticeResult.NoPress,"no arrow was misdiagnosed");
                var early=Cast(t,true,rate,Intent.OneEarlyHeld,hitPause:hitPause,hitch:hitch);
                Same(idle2,early);
                Check(early.Accepted==0&&early.Result==ForkPracticeResult.TooEarly,"held arrow queued/remapped");
                Check(Cast(t,true,rate,Intent.Wrong,hitPause:hitPause,hitch:hitch).Result==ForkPracticeResult.WrongSide&&
                    Cast(t,true,rate,Intent.AfterStop,hitPause:hitPause,hitch:hitch).Result==ForkPracticeResult.TooLate&&
                    Cast(t,true,rate,Intent.MissingSocket,hitPause:hitPause,hitch:hitch).Result==ForkPracticeResult.NoLoan,
                    "diagnostic copy instead inferred unobserved timing");
                for(int d=0;d<delay.Length;d++)
                for(int mode=0;mode<2;mode++)
                {
                    var r=Cast(t,mode==1,rate,Intent.WallTimed,delay[d],hitPause,hitch);
                    if(r.Result==ForkPracticeResult.Cleared)
                    {
                        Check(r.Depth==(p.TimedStop+1)*6&&r.Accepted==1,"fake rescue or more than one successful edge");
                        correct[i/128,mode,d]++;
                    }
                    else Check(r.Depth==(p.Gate+1)*6,"speed rendered around actual wall");
                }
                trials++;
            }
            // Equal 120Hz command tick, different wall playback. This proves
            // actual event/energy parity as opposed to just similar endpoints.
            foreach(bool freeze in new[]{false,true})
            {
                var a=Cast(t,false,120,Intent.TickTimed,.25,freeze);
                var b=Cast(t,true,120,Intent.TickTimed,.25,freeze);
                Check(a.Result==ForkPracticeResult.Cleared&&b.Result==ForkPracticeResult.Cleared,"matched active cast failed the real seam");
                Same(a,b);
                tapePairs++;
            }
        }
        for(int d=0;d<delay.Length;d++)
            Console.WriteLine($"{delay[d]:F2}s key/click edge after cue: baseline {correct[0,0,d]+correct[1,0,d]}/{trials}, " +
                $"practice {correct[0,1,d]+correct[1,1,d]}/{trials} ({correct[0,1,d]}/512 + {correct[1,1,d]}/512).");
        foreach(var x in new[]{usualDuration,cueDuration})
        {
            x.Sort();
            Console.WriteLine($"Actual cue→hit wall seconds P10/50/90 {x[x.Count/10]:F3}/{x[x.Count/2]:F3}/{x[9*x.Count/10]:F3}.");
        }
        Check(correct[0,0,2]+correct[1,0,2]==0&&correct[0,1,4]>=500&&correct[1,1,4]>=500&&
            correct[0,1,7]+correct[1,1,7]<trials*.6,"window too unreliable or effectively never expires");
        Console.WriteLine($"PASS {shots} falls/{checks} assertions, {trials} paired windows with held/early/wrong/late/missed, " +
            $"{tapePairs} accepted equal-fixed-tick contact tapes with identical energy. 15/24/60/144Hz: 183 ms stalls on half of layouts.");
    }
}

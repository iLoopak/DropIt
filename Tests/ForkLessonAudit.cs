using DropIt;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

internal static class ForkLessonAudit
{
    const ulong Assets=3839;
    static int checks, falls;
    static void Check(bool success,string detail)
    {
        checks++;
        if(!success)throw new InvalidOperationException(detail);
    }
    static TowerStack Base(uint seed)
        =>UpperTower.Compose(seed,UpperProfile.Mixed24,Assets,true,true,true,true);
    static (Fall fall,bool pushed,double stamp,double crossing) Cast(TowerStack tower,double aim,int sign=0,
        double response=0,bool hitPause=true,int fps=120,bool hitch=false,bool repeat=false,Fall existing=null)
    {
        var f=existing??new Fall();
        var p=tower.Fork;
        if(!repeat)
        {
            f.HitPause=hitPause;
            Check(f.SetStack(tower,allowPickup:true,allowSideLoan:true),"could not open lesson");
            f.Aim(aim);
            Check(!f.TryPushSide(1)&&f.Release(),"used early from the hanger");
        }
        else Check(f.Retry()&&f.AimX==aim&&!f.ForkPassed&&!f.ForkStock&&f.Count==0,
            "retry reset lesson stock and kept branch");
        bool pushed=false;
        double stamp=-1,socket=-1,crossing=-1;
        for(int frame=0;f.State==Fall.Phase.Falling&&frame<fps*35;frame++)
        {
            f.Tick(hitch&&frame%83==61?.183:1d/fps);
            Check(f.Charge==Fall.ChargePhase.Off,"lesson leaked existing mass stock");
            if(f.ForkPassed&&crossing<0)crossing=f.Time;
            if(f.ForkStock&&socket<0)socket=f.Time;
            if(!pushed&&socket>=0&&sign!=0&&f.Time-socket>=response)
            {
                double begin=f.Time;
                if(f.TryPushSide(sign))
                {
                    pushed=true;stamp=begin;
                    Check(!f.TryPushSide(-sign),"second press bypassed lesson stock");
                }
            }
        }
        Check(f.State==Fall.Phase.Stopped&&!f.Events[f.Count-1].Open&&f.Depth<=f.MaxDepth&&
            Math.Abs(f.X-aim)<=.25+1e-10,"not a true physical stop");
        for(int i=0;i<f.Count;i++)
        {
            var hit=f.Events[i];
            Check(!hit.Boosted&&!hit.Bypassed&&(!hit.IsFixture||tower[hit.Storey].TouchesFixture(hit.X)),
                "fake fixture, old weight or bypass in lesson");
        }
        falls++;
        return(f,pushed,stamp,crossing);
    }
    static void Same(Fall a,Fall b)
    {
        Check(a.Count==b.Count&&a.Depth==b.Depth&&a.Time==b.Time&&a.X==b.X,"same input changed route");
        for(int i=0;i<a.Count;i++)Check(a.Events[i].Equals(b.Events[i]),"same input changed physical hit");
    }
    static void FastStartIsolation()
    {
        for(int bits=0;bits<64;bits++)
        {
            bool yes=FastStartEntry.Allows((bits&1)!=0,(bits&2)!=0,(bits&4)!=0,(bits&8)!=0,
                (bits&16)!=0,forkLesson:(bits&32)!=0);
            Check(yes==(bits==9||bits==10),"clock pilot must not overlap lesson");
        }
        foreach(uint seed in new[]{41u,42u,79u,0u,uint.MaxValue})
        {
            var tower=ForkLessonProfile.Apply(Base(seed));
            foreach(bool allow in new[]{false,true})
            foreach(double x in new[]{tower.Fork.SafeX,tower.Fork.RiskyX})
            {
                var sim=new Fall();
                var quick=new FastStart();
                Check(sim.SetStack(tower,allowPickup:true,allowSideLoan:allow),"lesson start");
                for(int i=0;i<3;i++)
                {
                    sim.Aim(x);
                    Check(!FastStart.ClearCourse(sim)&&sim.Release()&&!quick.Begin(sim,i==2)&&!quick.Active,
                        "lesson attempt unexpectedly armed the clock");
                    sim.Tick(120);
                    Check(sim.State==Fall.Phase.Stopped&&!quick.Finish(sim)&&
                        quick.Progress(sim)==0&&quick.Ready(sim)==0&&quick.FastSlabs==0,
                        "lesson unexpectedly granted a fast-prefix certificate");
                }
            }
        }
        Console.WriteLine("Fast Start isolation: all 64 flag combinations; 60 lesson replays with no rental or with it, including G after two repeats.");
    }

    static void Holdout(uint key,int count,int[] rates,double generous)
    {
        // Registered after the calibration run: new seed stream and frame
        // rates. This separates guaranteed physical outcome from measured
        // timing margin. Respond to the actual emitted Ready cue.
        var delays=new[]{.25,.28,.33,.38,.43,.48,.62};
        var passed=new int[delays.Length];
        int n=0,hitchWins=0,perturbedWins=0;
        for(int i=0;i<count;i++)
        {
            key^=key<<13;key^=key>>17;key^=key<<5;
            var t=ForkLessonProfile.Apply(Base(key));
            var p=t.Fork;
            foreach(int fps in rates)
            {
                bool freeze=(i&1)==0;
                for(int d=0;d<delays.Length;d++)
                {
                    var r=Cast(t,p.RiskyX,p.Direction,delays[d],freeze,fps);
                    if(r.fall.StopFloor==p.TimedStop)passed[d]++;
                    else Check(r.fall.StopFloor==p.Gate,"miss invented an intermediate timed reward");
                }
                var stagger=Cast(t,p.RiskyX,p.Direction,.25,freeze,fps,hitch:true);
                if(stagger.fall.StopFloor==p.TimedStop)hitchWins++;
                var shifted=Cast(t,p.RiskyX+(i%2==0?-.025:.025),p.Direction,.28,freeze,fps);
                if(shifted.fall.StopFloor==p.TimedStop)perturbedWins++;
                else Check(shifted.fall.StopFloor==p.Gate,"tiny deviation invented an intermediate timed reward");
                var safe=Cast(t,p.SafeX+(i%2==0?-.035:.035),hitPause:freeze,fps:fps,hitch:true);
                Check(safe.fall.StopFloor==p.SafeStop,"moderate alternative depends on timing or exact point");
                n++;
            }
        }
        for(int d=0;d<delays.Length;d++)Console.WriteLine($"Timing set {count} routes × {rates.Length} rates, {delays[d]:F2}s from visible cue: {passed[d]}/{n} timed depths.");
        Console.WriteLine($"Holdout 183ms hitches + .25s response: {hitchWins}/{n}; 2.5cm offset + .28s response: {perturbedWins}/{n}. " +
            "Clock data describes scripted input, not human reaction or UX.");
        Check(passed[0]==n&&passed[1]==n&&passed[3]>=n*generous&&passed[^1]==0,
            "a reasonable window didn't generalize or waiting well past the barrier still worked");
    }

    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        FastStartIsolation();
        int left=0,right=0,first2=0,first3=0, cases=0, early=0, slow=0, noActions=0, missed=0, comfort=0, fixture=0;
        var diverse=new HashSet<ulong>();
        uint state=0x5d56ab3e;
        foreach(uint s in new uint[]{41,42,79,1013904242,0,uint.MaxValue}.Concat(Enumerable.Range(0,384).Select(_=>
            state=unchecked(state*1664525u+1013904223u))))
        {
            var baseline=Base(s);
            var t=ForkLessonProfile.Apply(baseline);
            var p=t.Fork;
            var same=ForkLessonProfile.Apply(Base(s));
            Check(UpperTower.IsMixed(t)&&p.Enabled&&!baseline.Fork.Enabled&&t.Fingerprint==same.Fingerprint&&
                t.SequenceKey==baseline.SequenceKey&&t.LowestAuthoredFloor==23,"unreproducible or incompatible trial");
            Check(t.PredictStopFloor(t.CertifiedX)==23&&t.PredictStopFloor(p.SafeX)==p.SafeStop&&
                t.PredictStopFloor(p.RiskyX)==p.Gate&&
                t.PredictStopFloor(p.RiskyX+p.Direction*.25)==p.TimedStop,"recipe has no strict ordered branch outcome");
            Check(p.Pick(p.RiskyX)==p.RiskyX&&p.Pick(p.SafeX)==p.SafeX&&
                Math.Abs(p.SafeX-p.RiskyX)>ForkLessonPlan.Reach+.15&&p.WorldY>Fall.SlabY(p.Gate)+Fall.Desk,
                "rails overlap or socket appears after its physical gate");
            for(int i=0;i<t.FloorCount;i++)
            {
                var a=t[i];var b=baseline[i];
                Check(a.Shell==b.Shell&&a.Role==b.Role&&a.Section==b.Section&&a.Style==b.Style&&
                    a.Fixture==b.Fixture&&a.FixtureX==b.FixtureX&&a.FixtureResistance==b.FixtureResistance,
                    "lesson replaced original geometry assets or fixture model");
                if(i<2||i>p.TimedStop)Check(a.Equals(b),"unrelated slab modified");
            }
            if(p.Direction<0)left++;else right++;
            if(p.Gate==2)first2++;else first3++;
            diverse.Add(t.SequenceKey);
            var safe=Cast(t,p.SafeX);
            var risk=Cast(t,p.RiskyX);
            Check(safe.fall.StopFloor==p.SafeStop&&!safe.fall.ForkStock&&risk.fall.StopFloor==p.Gate&&
                risk.fall.ForkStock,"real rail cannot reach its required physical fork");
            var outOfSocket=Cast(t,p.RiskyX-p.Direction*.17,p.Direction);
            Check(!outOfSocket.pushed&&outOfSocket.fall.StopFloor<=p.Gate&&!outOfSocket.fall.ForkStock,
                "a miss outside the visible socket consumed a charge");
            foreach(int rate in new[]{30,60,144})
            {
                int[] held={(int)p.Direction,-(int)p.Direction};
                foreach(bool h in new[]{false,true})
                {
                    var yes=Cast(t,p.RiskyX,held[0],.22,h,rate);
                    var other=Cast(t,p.RiskyX,held[1],.22,h,rate);
                    var late=Cast(t,p.RiskyX,held[0],.62,h,rate);
                    Check(yes.pushed&&yes.fall.StopFloor==p.TimedStop&&other.pushed&&other.fall.StopFloor==p.Gate,
                        $"physical rescue at useful reaction time failed, seed {s} rate {rate} pause {h} yes {yes.fall.StopFloor} other {other.fall.StopFloor}");
                    Check(!late.pushed||late.fall.StopFloor==p.Gate,
                        $"teaching timing not relevant, seed {s} rate {rate} pause {h}");
                    early++;slow++;cases++;
                }
            }
            if(s==42||s==41||s==79)
            {
                var a=Cast(t,p.RiskyX,p.Direction,.22);
                var b=Cast(t,p.RiskyX,p.Direction,.22);
                var rerun=Cast(t,p.RiskyX,p.Direction,.22,repeat:true,existing:b.fall);
                Check(a.stamp==rerun.stamp,"repeated command not scheduled at same sim time");
                Same(a.fall,rerun.fall);
                Console.WriteLine($"seed={s} pick={p.SafeX:0.00}/{p.RiskyX:0.00} cue={p.Direction} " +
                    $"low={(p.Gate+1)*6}m safe={(p.SafeStop+1)*6}m timed={(p.TimedStop+1)*6}m");
            }
            // Accessibility: immediately after the physical pickup cue is
            // allowed; it is a broad opportunity before a collision, not a QTE.
            var ready=Cast(t,p.RiskyX,p.Direction,0,hitPause:false,fps:30);
            Check(ready.pushed&&ready.fall.StopFloor==p.TimedStop,"prompt doesn't offer a valid immediate arrow");
            comfort++;
            if(ready.fall.Events.Take(ready.fall.Count).Any(x=>x.IsFixture))fixture++;
            noActions++;missed++;
        }
        Check(left>=150&&right>=150&&first2>=150&&first3>=150&&diverse.Count>330&&fixture>150,
            "choices don't vary enough across the held-out seeded geometry");
        Holdout(0xddaf71bu,256,new[]{24,60,165},.95);
        // Confirmation corpus kept separate from tuning the socket shoulder.
        Holdout(0xb82d9e7u,192,new[]{20,48,240},.90);
        Console.WriteLine($"PASS {checks} assertions / {falls} actual falls; {cases} correct vs late/wrong paired cases, "+
            $"{comfort} immediate valid, {missed} missing sockets stayed off; safe choices={noActions}, direction={left}/{right}, gate={first2}/{first3}, room orders={diverse.Count}.");
    }
}

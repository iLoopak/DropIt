using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class FastStartAudit
{
    const ulong Shells=3839;
    static int checks,casts,armedCases;
    static void Check(bool test,string why)
    {
        checks++;
        if(!test)throw new InvalidOperationException(why);
    }
    static TowerStack Tower(uint seed)=>UpperTower.Compose(seed,UpperProfile.Mixed24,Shells,true,true,true,true);
    sealed record Run(int Stop,double X,double Bottom,double Clock,double Elapsed,
        double ExitAt,double AirGap,int FastSlabs,Fall.Impact[] Events);
    static Run Cast(Fall s,FastStart p,int hz,bool ask=false,bool interrupt=false,bool lag=false,bool cancel=false)
    {
        Check(s.Release(),"legal release");
        bool active=p.Begin(s,ask);
        if(ask)Check(active,"qualified clear route unavailable");
        Check(s.Time==0&&s.Bottom==6&&s.Count==0&&s.OpenedCount==0&&s.Velocity==0,"started away from roof");
        int elapsed=0, events=0;
        double wall=0;
        while(s.State==Fall.Phase.Falling&&elapsed<60*hz)
        {
            double dt=1d/hz;
            if(elapsed==20&&interrupt)p.Input();
            if(elapsed==20&&lag)dt=.14;
            if(elapsed==20&&cancel)p.Cancel();
            double y=s.Bottom;
            bool quicker=p.Active;
            if(quicker)s.TickWithEarlyClock(dt,p);
            else s.Tick(dt);
            elapsed++;wall+=dt;
            // Last fixed substep may have been partly carried from a prior frame.
            Check(s.Velocity<=Fall.Limit+1e-10&&s.Bottom>=Fall.SlabY(s.LowestAuthoredFloor)&&
                s.X==s.AimX&&Math.Abs(s.X)<=3&&y>=s.Bottom-1e-8,"motion or velocity leaked outside permitted band");
            Check(y-s.Bottom<=Fall.Limit*(dt*(quicker?FastStart.Factor:1)+Fall.Step*2)+1e-7,"teleport-sized displacement");
            if(quicker&&p.Active)Check(s.OpenedCount<FastStart.Maximum&&!s.CanArm,"speed leaked into interactive contact");
            if(s.Count>events) events=s.Count;
        }
        Check(s.State==Fall.Phase.Stopped&&s.Count>0&&events==s.Count,"natural stop missing");
        bool got=p.Finish(s);
        if(ask||interrupt||lag||cancel)Check(!got,"assisted/aborted cast wrote certificates");
        if(active&&!interrupt&&!lag&&!cancel)
        {
            Check(p.FastSlabs>=2&&p.FastSlabs<=4&&p.ClearDistance>=Fall.Spacing-Fall.Desk-Fall.Limit*Fall.Step-1e-7&&
                p.ExitAt>1,"late slowdown or no safe window");
            armedCases++;
        }
        if(!active)Check(p.FastSlabs==0&&p.ExitAt==0,"unarmed flight accelerated");
        casts++;
        return new Run(s.StopFloor,s.X,s.Bottom,s.Time,wall,p.ExitAt,p.ClearDistance,p.FastSlabs,s.Events.Take(s.Count).ToArray());
    }
    static void Same(Run a,Run b)
    {
        Check(a.Stop==b.Stop&&a.X==b.X&&a.Bottom==b.Bottom&&FastStart.Bits(a.Clock)==FastStart.Bits(b.Clock)&&
              a.Events.Length==b.Events.Length,"different route or final time");
        for(int i=0;i<a.Events.Length;i++)
            Check(FastStart.Same(a.Events[i],b.Events[i]),"fixed-step canonical contact changed");
    }
    static void Main()
    {
        int guards=0, deniedPickup=0, two=0, three=0, four=0;
        double minSave=double.MaxValue,maxSave=0,minGap=double.MaxValue;
        var saves=new List<double>();
        for(int m=0;m<32;m++)
        {
            bool yes=FastStartEntry.Allows((m&1)!=0,(m&2)!=0,(m&4)!=0,(m&8)!=0,(m&16)!=0);
            Check(yes==(m==9||m==10),"pilot enabled alongside disallowed profile/flag");
        }
        for(uint seed=0;seed<128;seed++)
        {
            var tower=Tower(seed);
            var s=new Fall();
            Check(s.SetStack(tower,allowPickup:true),"24 real floors");
            double[] routes=Enumerable.Range(-6,13).Select(i=>i*.5).Concat(
                Enumerable.Range(0,s.PickupCount).Select(j=>s.PickupAt(j).X)).Distinct().ToArray();
            foreach(double x in routes)
            foreach(bool freeze in new[]{false,true})
            {
                var pilot=new FastStart();
                s.HitPause=freeze;s.Aim(x);
                Check(pilot.Ready(s)==0,"unproven route can be accelerated");
                if(!FastStart.ClearCourse(s))
                {
                    deniedPickup++;
                    Check(s.Release()&&!pilot.Begin(s,true)&&!pilot.Active,"pickup route armed");
                    s.Tick(80);
                    Check(!pilot.Finish(s)&&pilot.Ready(s)==0,"pickup qualified");
                    guards++;
                    continue;
                }
                var normal=Cast(s,pilot,30);
                Check(pilot.Progress(s)==1&&pilot.Ready(s)==0,"single completion qualified");
                s.Aim(x);
                var second=Cast(s,pilot,60);
                Same(normal,second);
                int passed=normal.Events.Count(e=>e.Open&&!e.IsFixture);
                Check(pilot.Ready(s)==Math.Min(4,passed),"qualification count/claim");
                foreach(int hz in new[]{30,60,144})
                {
                    s.Aim(x);
                    var fast=Cast(s,pilot,hz,true);
                    Same(normal,fast);
                    var save=normal.Elapsed-fast.Elapsed;
                    Check(save>1.3&&save<4.2&&fast.FastSlabs==Math.Min(4,passed),"unexpected time or opened slabs");
                    minSave=Math.Min(save,minSave);maxSave=Math.Max(save,maxSave);saves.Add(save);
                    minGap=Math.Min(minGap,fast.AirGap);
                    if(fast.FastSlabs==2)two++;
                    else if(fast.FastSlabs==3)three++;
                    else four++;
                }
                if(seed%8==0)
                {
                    s.Aim(x);
                    Same(normal,Cast(s,pilot,30,true,interrupt:true));
                    s.Aim(x);
                    Same(normal,Cast(s,pilot,60,true,lag:true));
                    s.Aim(x);
                    Same(normal,Cast(s,pilot,60,cancel:true));
                    s.Aim(Math.BitIncrement(x));
                    if(s.AimX!=x)Check(pilot.Ready(s)==0,"one ulp aim mismatch accelerated");
                    s.SetStack(Tower(seed),allowPickup:true);
                    s.Aim(x);
                    Check(pilot.Ready(s)==0,"identical seed new layout trusted");
                    s.SetStack(tower,allowPickup:true,allowSideLoan:true);
                    s.Aim(x);
                    Check(pilot.Ready(s)==0,"side loan coexisted");
                    s.SetStack(tower,true,allowPickup:true);
                    s.Aim(x);
                    Check(pilot.Ready(s)==0,"DEV prefix profile trained");
                    s.SetStack(tower,allowPickup:true);
                    s.HitPause=!freeze;s.Aim(x);
                    Check(pilot.Ready(s)==0,"changed freeze state trusted");
                    s.HitPause=freeze;s.Aim(x);

                    // If a stale shape ever slips past the route identity,
                    // the next contact must revoke both captured receipts.
                    s.Aim(x);
                    Check(s.Release()&&pilot.Begin(s,true),"spoof test did not arm");
                    var tape=normal.Events[0];
                    while(s.Count==0)s.Tick(1d/120);
                    s.Events[0]=new Fall.Impact(tape.Floor,tape.X,tape.Time,tape.Speed,tape.Resistance+.001,
                                                storey:tape.Storey);
                    Check(!pilot.AfterStep(s)&&!pilot.Active,"changed measured contact survived");
                    s.Tick(80);
                    Check(!pilot.Finish(s)&&pilot.Ready(s)==0,"changed contact did not revoke earlier certificates");
                    guards+=9;
                }
            }
        }
        saves.Sort();
        Check(two>0&&three>0&&four>0&&deniedPickup>0&&guards>800,"lack of distinct timing/guard cases");
        Console.WriteLine($"PASS FastStart runs={casts} checks={checks} accelerated={armedCases} two={two} three={three} four={four} protectedPickup={deniedPickup} guards={guards} min-gap={minGap:F4}m wall-saving={minSave:F3}/{saves[saves.Count/2]:F3}/{maxSave:F3}s @30/60/144");
    }
}

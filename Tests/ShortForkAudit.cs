using DropIt;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

internal static class ShortForkAudit
{
    static int checks,shots;
    static void Check(bool success,string detail){checks++;if(!success)throw new InvalidOperationException(detail);}
    sealed class Memory : IEconomyStore
    {
        public int Writes;
        public bool TryLoad(out EconomyProfile profile){profile=default;return true;}
        public bool TryCommit(EconomyProfile expected,EconomyProfile next){Writes++;return false;}
    }
    static TowerStack Practice(uint seed)=>ForkLessonProfile.ThreeFloors(
        UpperTower.Compose(seed,UpperProfile.Mixed24,3839,true,true,true,true));
    enum Path { Straight, Missed, Wrong, Timely, NoCue, SameTick, Boundary }
    sealed record Tape(Fall.Impact[] Hits,double Depth,double End,double X,double Press,double Wall,double Cue,
        ForkPracticeResult Hint);
    static Tape Cast(TowerStack tower,Path path,int fps,bool slower=true,bool freeze=true,bool hitch=false,bool repeat=false,
        Fall f=null,double deviation=0,double delay=1.15)
    {
        f??=new Fall{HitPause=freeze};
        var fork=tower.Fork;
        var clock=new ForkPracticeClock();
        var feedback=new ForkPracticeFeedback();
        double aim=(path==Path.Straight?fork.SafeX:fork.RiskyX)+deviation;
        if(!repeat)
        {
            Check(f.SetStack(tower,allowPickup:true,allowSideLoan:true),"bad authored rig");
            f.Aim(aim);
            Check(f.Release(),"ready was not from rest");
        }
        else Check(f.Retry()&&f.AimX==aim,"same physical replay not available");
        Check(f.OpenedCount==0&&f.Velocity==0&&f.Depth==0&&f.Time==0&&f.Bottom==Fall.Start&&
            !f.ForkStock&&f.Count==0&&f.LowestAuthoredFloor==2,"pre-opened or hidden fourth floor");
        var store=new Memory();
        var ledger=new EconomyFlow(store,EconomyPricing.Mixed24BandsV3);
        ledger.Begin(f); // malicious/miswired caller still cannot write.
        double wall=0,cue=-1,tickcue=-1,press=-1,sentAt=0;
        int n=0;
        while(f.State==Fall.Phase.Falling&&n++<2000)
        {
            if(cue>=0&&press<0&&f.SideLoan==Fall.SideLoanPhase.Ready&&
                (path==Path.Wrong||path is (Path.Timely or Path.Boundary)&&wall-cue+1e-10>=delay||
                 path==Path.SameTick&&f.Time-tickcue+1e-10>=.29))
            {
                int a=ForkPracticeFeedback.SeamArrow(f);
                Check(a==fork.Direction,"a cue does not point toward the real open strip");
                int key=path==Path.Wrong?-a:a;
                bool ok=f.TryPushSide(key);
                Check(ok&&!f.TryPushSide(-key),"more than one use or nonfunctional charge");
                feedback.Press(f,key,true);press=f.Time;sentAt=wall;
            }
            double dt=hitch&&(n%37==29||n%43==37)?.183:1d/fps;
            if(slower&&f.ForkRisk)clock.Tick(f,dt);else f.Tick(dt);
            wall+=dt;
            Check(f.PickupCount==0&&f.Charge==Fall.ChargePhase.Off&&f.OpenedCount<=2&&
                f.Depth<=18&&f.Velocity<=Fall.Limit+1e-10,"campaign pickup, speed, or depth leaked");
            if(cue<0&&f.SideLoan==Fall.SideLoanPhase.Ready)
            {
                cue=wall;tickcue=f.Time;
                Check(f.ForkPassed&&f.ForkStock&&f.OpenedCount==1&&f.IsOpen(0)&&!f.IsOpen(1),
                    "queued stock or hidden warm-up");
            }
        }
        Check(f.State==Fall.Phase.Stopped&&f.Count>=2&&f.Count<=3&&store.Writes==0&&
            ledger.Finish(f)==EconomyFinish.None&&!ledger.CanBuy,"physical stop or true account isolation missing");
        var hits=f.Events.Take(f.Count).ToArray();
        Check(hits.All(x=>x.Storey<=2&&!x.Boosted&&!x.Bypassed)&&!hits[^1].Open,"fake contact or nonphysical rest");
        var result=feedback.Result(f);
        double expected=path==Path.Straight?16.85:path is Path.Timely or Path.SameTick||path==Path.Boundary&&result==ForkPracticeResult.Cleared?18:12;
        Check(Math.Abs(f.Depth-expected)<1e-8&&hits[^1].IsFixture==(path==Path.Straight),
            $"Not three distinct physical contacts. Seed {tower.Seed}, {path} at {fps}Hz, depth {f.Depth}, cue={cue}, pressed={press}/{sentAt}, end wall={wall}");
        Check((cue>=0)==(path is not (Path.Straight or Path.NoCue))&&
            (path==Path.Boundary||(press>=0)==(path is Path.Wrong or Path.Timely or Path.SameTick)),"missing/synthetic cue action");
        Check(result==(path switch
        {
            Path.Straight=>ForkPracticeResult.Straight,
            Path.Wrong=>ForkPracticeResult.WrongSide,
            Path.Timely or Path.SameTick=>ForkPracticeResult.Cleared,
            Path.NoCue=>ForkPracticeResult.NoLoan,
            Path.Boundary=>expected==18?ForkPracticeResult.Cleared:press>=0?ForkPracticeResult.TooLate:ForkPracticeResult.NoPress,
            _=>ForkPracticeResult.NoPress
        }),"misreported lesson outcome");
        shots++;
        return new Tape(hits,f.Depth,f.Time,f.X,press,wall,cue,result);
    }
    static void Same(Tape a,Tape b)
    {
        Check(a.Depth==b.Depth&&a.End==b.End&&a.X==b.X&&a.Press==b.Press&&
            a.Hits.Length==b.Hits.Length,"changed real time/contact on matched tick");
        for(int i=0;i<a.Hits.Length;i++)Check(FastStart.Same(a.Hits[i],b.Hits[i]),"energy or authored contact changed");
    }
    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        int pairs=0,left=0,right=0,rails=0;
        var walls=new List<double>();
        var ready=new List<double>();
        var delays=new[]{1.3,1.5,1.65};
        var passed=new int[delays.Length];
        uint rng=0x8e28537f;
        for(int i=0;i<384;i++)
        {
            rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
            uint seed=i==0?41u:i==1?42u:i==2?0u:i==3?uint.MaxValue:rng;
            var t=Practice(seed);
            var p=t.Fork;
            Check(t.FloorCount==3&&p.IsShort&&!UpperTower.IsMixed(t)&&!FastStart.ClearCourse(new Fall())&&
                p.Gate==1&&p.SafeStop==2&&p.TimedStop==2&&t[2].Material==FloorMaterial.Terminal,"invalid sandbox profile");
            var shellStock=new int[UpperPoolDemand.Kinds];
            var fixtureStock=new int[UpperPoolDemand.Fixtures];
            UpperPoolDemand.Read(t,shellStock,fixtureStock);
            UpperPoolDemand.Validate(shellStock,fixtureStock);
            var view=new UpperWindow(true);
            view.Begin(t);
            Check(shellStock.Sum()==3&&fixtureStock.Sum()==1&&fixtureStock[(int)FloorFixture.Conference]==1&&
                view.Active==3&&view.First==0&&view.Last==2,"three-floor renderer refused the valid practice or overfilled");
            if(p.Direction<0)left++;else right++;
            if(p.SafeX<0)rails++;
            bool freeze=(i%2)==0, hitch=(i%4)>=2;
            foreach(int rate in new[]{15,20,60,144})
            {
                Cast(t,Path.Straight,rate,freeze:freeze,hitch:hitch,deviation:(i%2==0?.02:-.02));
                var missed=Cast(t,Path.Missed,rate,freeze:freeze,hitch:hitch);
                var normal=Cast(t,Path.Missed,rate,slower:false,freeze:freeze,hitch:hitch);
                Same(missed,normal);
                ready.Add(missed.Wall-missed.Cue);
                Cast(t,Path.Wrong,rate,freeze:freeze,hitch:hitch);
                walls.Add(Cast(t,Path.Timely,rate,freeze:freeze,hitch:hitch,delay:1.15).Wall);
                Cast(t,Path.NoCue,rate,freeze:freeze,hitch:hitch,deviation:-p.Direction*.175);
                for(int d=0;d<delays.Length;d++)
                    if(Cast(t,Path.Boundary,rate,freeze:freeze,hitch:hitch,delay:delays[d]).Hint==ForkPracticeResult.Cleared)
                        passed[d]++;
            }
            var old=Cast(t,Path.SameTick,120,slower:false,freeze:freeze);
            var neo=Cast(t,Path.SameTick,120,slower:true,freeze:freeze);
            Same(old,neo);pairs++;
            if(i%24==0)
            {
                var sim=new Fall{HitPause=freeze};
                var a=Cast(t,Path.Missed,120,freeze:freeze,f:sim);
                var b=Cast(t,Path.Missed,120,freeze:freeze,f:sim,repeat:true);
                Same(a,b);
            }
            if(i<2)
                Console.WriteLine($"seed={seed} sign={p.Direction} rails={p.SafeX:F2}/{p.RiskyX:F2} stops=12/16.85/18 actualFixture=true");
        }
        Check(rails>=140&&rails<=244&&left>=140&&right>=140,"no meaningful opposite cue/rail coverage");
        for(int d=0;d<delays.Length;d++)
            Console.WriteLine($"Three-floor edge {delays[d]:F2}s after cue: {passed[d]}/{ready.Count} clear.");
        Check(passed[0]>=ready.Count*.96&&passed[2]<ready.Count*.45,"lost reachable allowance or made the choice indefinite");
        walls.Sort();ready.Sort();
        Console.WriteLine($"PASS {shots} three-floor falls/{checks} checks, {pairs} active exact-tick maps, both directions {left}/{right}. "+
            $"Actual 120Hz contacts 12/16.85/18m; at an edge 1.15s after cue, wall to stop {walls[0]:F3}..{walls[^1]:F3}s. "+
            $"Idle cue→contact P10/P50/P90 {ready[ready.Count/10]:F3}/{ready[ready.Count/2]:F3}/{ready[9*ready.Count/10]:F3}s. 15/20/60/144Hz including 183ms hitches.");
    }
}

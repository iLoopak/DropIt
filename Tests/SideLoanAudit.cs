using DropIt;
using System;
using System.Globalization;
using System.Linq;

internal static class SideLoanAudit
{
    const ulong Shells=3839;
    const double Distance=.25, Duration=.28;
    static int checks, runs, contactChecks, changedFootprints, changedSeams;
    static void Check(bool value,string error)
    {
        checks++;
        if(!value)throw new InvalidOperationException(error);
    }
    static TowerStack Make(uint seed)=>UpperTower.Compose(seed,UpperProfile.Mixed24,Shells,true,true,true,true);
    static double Xat(double x,double end,double from,double absolute)
    {
        double u=Math.Clamp((absolute-from)/Duration,0,1);
        return (1-u-u*u+u*u*u)*x+(u+u*u-u*u*u)*end;
    }
    // Independent numerical root on the swept vertical interval. It does not
    // use Fall.TimeToFall, the final frame's lateral X, or cached bay fixtures.
    static double VerticalDuration(double distance,double speed)
    {
        double travelled(double t)
        {
            double a=Math.Min(t,(8-speed)/3);
            return a*speed+1.5*a*a+(t-a)*8;
        }
        double lo=0,hi=4;
        for(int i=0;i<65;i++)
        {
            double m=(hi+lo)/2;
            if(travelled(m)<distance)lo=m;else hi=m;
        }
        return hi;
    }
    static double Press(Fall f,int sign,double delay)
    {
        int n=0;
        while(f.State==Fall.Phase.Falling&&f.SideLoan!=Fall.SideLoanPhase.Ready&&n++<1000)
        {
            Check(!f.TryPushSide(sign),"an unearned push moved the washer");
            f.Tick(Fall.Step);
        }
        Check(f.OpenedCount>=2&&f.SideLoan==Fall.SideLoanPhase.Ready,"loan never became ready after both slabs");
        double ready=f.Time;
        while(f.State==Fall.Phase.Falling&&f.Time<ready+delay&&n++<1500)f.Tick(Fall.Step);
        Check(f.State==Fall.Phase.Falling,"demonstration was unavailable before contact");
        double start=f.Time;
        bool legal=f.AimX!=sign*Fall.AimLimit;
        Check(f.TryPushSide(sign)==legal&&(!legal||!f.TryPushSide(-sign)),"clamp or duplicate accepted press");
        return legal?start:double.PositiveInfinity;
    }
    static void HitOracle(Fall f,double start,double target)
    {
        double y=Fall.Start,v=0,t=0;
        int idx=0;
        double ExpectedX(double at)=>double.IsFinite(start)?Xat(f.AimX,target,start,at):f.AimX;
        for(int bay=0;bay<=f.StopFloor;bay++)
        {
            var room=f.Stack[bay];
            double d=-6*bay;
            if(room.Fixture!=FloorFixture.None)
            {
                double table=d+1.15;
                double time=t+VerticalDuration(y-table,v);
                double x=ExpectedX(time);
                bool hit=room.TouchesFixture(x);
                if(hit!=room.TouchesFixture(f.AimX))changedFootprints++;
                if(hit)
                {
                    Check(idx<f.Count,"expected fixture contact missing");
                    var e=f.Events[idx++];
                    Check(e.Storey==bay&&e.IsFixture&&Math.Abs(e.Time-time)<8e-9&&
                        Math.Abs(e.X-x)<8e-9&&e.NominalResistance==room.FixtureResistance,
                        $"fixture contact not sampled at its own plane, seed {f.Stack.Seed} bay {bay}");
                    contactChecks++;
                    if(!e.Open)break;
                    y=table;t=e.Time;v=Math.Sqrt(2*e.Left);
                }
                else Check(idx>=f.Count||!f.Events[idx].IsFixture||f.Events[idx].Storey!=bay,
                    "clipped a fixture not under the washer at its plane");
            }
            Check(idx<f.Count,"structural hit missing");
            var hitSlab=f.Events[idx++];
            double at=t+VerticalDuration(y-d,v);
            double cross=ExpectedX(at);
            double nom=room.Resistance(cross);
            Check(!hitSlab.IsFixture&&hitSlab.Storey==bay&&Math.Abs(hitSlab.Time-at)<8e-9&&
                Math.Abs(hitSlab.X-cross)<8e-9&&hitSlab.NominalResistance==nom,
                $"slab response not sampled at its own plane, seed {f.Stack.Seed} bay {bay}");
            contactChecks++;
            if(nom!=room.Resistance(f.AimX))changedSeams++;
            if(!hitSlab.Open)break;
            y=d;t=hitSlab.Time;v=Math.Sqrt(2*hitSlab.Left);
        }
        Check(idx==f.Count,"extra physical contacts");
    }

    static void Finish(Fall f,double start,double target,int rate,bool fire=false,bool hitch=false,bool oracle=true)
    {
        for(int i=0;i<rate*56&&f.State==Fall.Phase.Falling;i++)
        {
            double before=f.Time, x=f.X;
            // Each schedule receives the command at exactly the same simulated
            // instant, then deliberately uses different host frame sizes.
            f.Tick(hitch&&i%27==13?.391:1d/rate);
            double dt=f.Time-before;
            Check(Math.Abs(f.X)<=Fall.AimLimit&&Math.Abs(f.X-f.AimX)<=Distance+1e-12&&
                Math.Abs(f.X-x)<=1.25*dt+1e-10,"travel left the rail or exceeded the plausible arc");
            Check(!double.IsFinite(start)||Math.Abs(f.X-Xat(f.AimX,target,start,f.Time))<1e-12,
                "position not on the continuous path");
            if(fire&&f.CanArm)f.ArmCharge();
        }
        Check(f.State==Fall.Phase.Stopped&&f.Depth<=144&&f.Count>0&&!f.Events[f.Count-1].Open,
            "escape from the real catch or no physical stop");
        if(oracle)HitOracle(f,start,target);
        runs++;
    }
    static Fall Cast(TowerStack tower,double x,int dir=0,double delay=.16,bool fire=false,bool loan=true)
    {
        var f=new Fall();
        Check(f.SetStack(tower,allowPickup:true,allowSideLoan:loan),"authored setstack");
        f.Aim(x);Check(!f.TryPushSide(1)&&f.Release(),"used while aiming");
        double start=dir==0?double.PositiveInfinity:Press(f,dir,delay);
        double target=Math.Clamp(x+dir*Distance,-3,3);
        Finish(f,start,target,120,fire);
        return f;
    }
    static void Same(Fall a,Fall b)
    {
        Check(a.Depth==b.Depth&&a.Time==b.Time&&a.Count==b.Count&&a.X==b.X&&a.Charge==b.Charge,
            "same fixed-timestamp input got a different outcome");
        for(int i=0;i<a.Count;i++)Check(a.Events[i].Equals(b.Events[i]),"same input changed an exact contact");
    }

    static void ReadyAndRetry()
    {
        var tower=Make(42);
        const double x=-2;
        var safe=Cast(tower,x,-1,.33);
        var risk=Cast(tower,x,1,.33);
        var boosted=Cast(tower,x,1,.33,fire:true);
        Check(safe.Depth==144&&risk.Depth==24&&risk.Charge==Fall.ChargePhase.Ready&&boosted.Depth==54&&
            boosted.Events.Take(boosted.Count).Count(i=>i.Boosted)==1,"start witness lost actual safe vs E option");
        double at=0;
        var proof=new Fall();
        proof.SetStack(tower,allowPickup:true,allowSideLoan:true);
        proof.Aim(x);proof.Release();
        at=Press(proof,-1,.33);
        Finish(proof,at,x-.25,30,hitch:true);
        Same(proof,safe);
        foreach(int hz in new[]{60,144,240})
        {
            Check(proof.Retry()&&proof.SideLoan==Fall.SideLoanPhase.Ahead&&proof.AimX==x&&proof.X==x&&
                proof.Count==0&&proof.Time==0,"retry kept the old side charge/position/contact");
            Check(Press(proof,-1,.33)==at,"repeat couldn't schedule the same timestamp");
            Finish(proof,at,x-.25,hz,hitch:true);
            Same(proof,safe);
        }
        var capped=Cast(Make(41),2.95,1);
        Check(capped.X==3&&capped.SideLoan==Fall.SideLoanPhase.Spent,"partial move failed to saturate");
        var rail=Cast(Make(41),-3,-1);
        Check(rail.X==-3&&rail.SideLoan==Fall.SideLoanPhase.Ahead,"outward rail spent free loan");
        var f=new Fall();
        Check(f.SetStack(tower,developerMass:true,allowPickup:true,allowSideLoan:true)&&
            f.SideLoan==Fall.SideLoanPhase.Off,"DEV acquired side authority");
        Check(f.SetStack(UpperTower.Compose(42,UpperProfile.Trial12,Shells,true,true,true,true),allowSideLoan:true)&&
            f.SideLoan==Fall.SideLoanPhase.Off,"short tower silently acquired side authority");
        Check(f.SetLayout(default)&&f.SideLoan==Fall.SideLoanPhase.Off,"legacy board silently acquired the pilot");
    }

    static void SocketCrossings()
    {
        var tower=Make(41);
        var p=tower.Support.First;
        Check(p.Enabled&&p.Storey==2,"no early physical socket to test");
        int exactAccepted=0, falseEndAccepted=0, falseEndRejected=0;
        foreach(int sign in new[]{-1,1})
        foreach(double boundary in new[]{p.X-p.HalfWidth,p.X+p.HalfWidth})
        for(int n=-380;n<=380;n++)
        {
            double x=boundary+n*.00025+sign*-.09;
            var f=new Fall{HitPause=false};
            f.SetStack(tower,allowPickup:true,allowSideLoan:true);f.Aim(x);f.Release();
            double at=Press(f,sign,.19);
            double target=x+sign*.25;
            for(int i=0;i<130&&f.State==Fall.Phase.Falling;i++)
            {
                double y=f.Bottom,t=f.Time,v=f.Velocity;
                f.Tick(Fall.Step);
                if(y<p.SweepY||f.Bottom>p.SweepY)continue;
                double cross=t+VerticalDuration(y-p.SweepY,v);
                bool actualPlane=p.LinesUp(Xat(x,target,at,cross));
                bool endOfStep=p.LinesUp(f.X);
                Check((f.Charge==Fall.ChargePhase.Ready)==actualPlane,"wrong socket eligibility at the real swept crossing");
                if(actualPlane)exactAccepted++;
                if(actualPlane&&!endOfStep)falseEndRejected++;
                if(!actualPlane&&endOfStep)falseEndAccepted++;
                break;
            }
        }
        Console.WriteLine($"Socket proof: exact accepted {exactAccepted}; frame-end would wrongly credit {falseEndAccepted} and wrongly miss {falseEndRejected}.");
        Check(exactAccepted>0&&falseEndRejected>0&&falseEndAccepted>0,
            "no witness distinguishes true plane X from the tempting frame-end X");
    }

    static void Sweep()
    {
        uint state=742637;
        var more=0;var less=0;
        for(int a=0;a<80;a++)
        {
            state=unchecked(state*1664525u+1013904223u);
            var t=Make(state);
            for(int x=-12;x<=12;x++)
            {
                var before=Cast(t,x*.235,loan:false);
                var plain=Cast(t,x*.235);
                Same(plain,before);
                var left=Cast(t,x*.235,-1);
                var right=Cast(t,x*.235,1);
                if(Math.Max(left.Depth,right.Depth)>plain.Depth)more++;
                if(Math.Min(left.Depth,right.Depth)<plain.Depth)less++;
            }
        }
        Check(more>250&&less>300&&changedFootprints>100&&changedSeams>100,
            "two choices never mattered or physical fixture classification was not exercised");
        Console.WriteLine($"Sample actual routes: {more} could go deeper, {less} could go shallower; physical footprint changes={changedFootprints}, slab resistance changes={changedSeams}.");
    }
    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        ReadyAndRetry();SocketCrossings();Sweep();
        Console.WriteLine($"PASS {checks} assertions / {runs} full trajectories / {contactChecks} independent exact-plane impacts.");
    }
}

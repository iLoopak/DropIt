using System;
using DropIt;

static class WasherSpinPilotProof
{
    static int checks, paired;
    const double Tol=1e-5;
    static void Check(bool ok,string reason){checks++;if(!ok)throw new InvalidOperationException(reason);}
    static bool Near(double a,double b)=>Math.Abs(a-b)<Tol;
    static ulong Hash(ulong a,ulong b)=>unchecked((a^b)*1099511628211ul);
    static ulong Bits(double n)=>unchecked((ulong)BitConverter.DoubleToInt64Bits(n));
    static uint Mix(uint z)
    {
        z=unchecked((z^(z>>16))*0x21f0aaadu);
        z=unchecked((z^(z>>15))*0x735a2d97u);
        return z^(z>>15);
    }
    static void Choreography()
    {
        var c=new WasherSpinTiming();
        Check(!c.Read(0,false,false,6).Visible,"opt-in state idle");
        Check(!c.Release(0),"no motor means no coasting");
        Check(c.Start(1)&&!c.Start(1),"start once");
        c.AdvanceAim(.63);c.AdvanceAim(double.NaN);c.AdvanceAim(-1);c.AdvanceAim(double.PositiveInfinity);
        var spin=c.Read(0,false,false,6);
        Check(spin.Visible&&spin.Drive==WasherSpinTiming.Mode.Powered&&spin.Drum!=0&&spin.Roll==0&&spin.Pitch==0,
            "powered rotates under actual door without tugging cord");
        Check(c.Release(0)&&!c.Release(0),"only unplug starts coasting");
        Check(Near(c.Read(0,false,false,6).Drum,spin.Drum),"angle jumps when power is cut");
        var a=c.Read(.24,false,false,6);
        var b=c.Read(.58,false,false,6);
        var z=c.Read(.58,true,false,6);
        Check(Near(Math.Abs(a.Roll),12)&&Near(Math.Abs(b.Roll),9)&&Math.Sign(a.Roll)!=Math.Sign(b.Roll),
            "expected dominant lobe, rebound and direction");
        Check(a.Drum!=spin.Drum&&b.Drum!=a.Drum,"rotor stalls");
        Check(z.Visible&&z.Drum==0&&z.Pitch==0&&z.Roll==0,"reduced motion loses state/introduces motion");
        Check(c.Read(.24,false,false,0).Roll==0 && c.Read(.24,false,false,0).Pitch==0,"cosmetic rotation near floor");
        Check(!c.Read(.20,false,true,0).Visible&&!c.Read(.24,false,false,6).Visible,"landing can restart freewheel");
        Check(c.Start(1),"failed rearm on new aimed run");
        c.AdvanceAim(.63);Check(c.Release(0),"new release");
        Check(!c.Read(.920001,false,false,6).Visible,"plug drives motor in midair indefinitely");
        Check(!c.Read(.95,true,false,6).Visible,"motion setting overrules duration");
        c.Start(1);c.AdvanceAim(.63);c.Stop();Check(!c.Read(0,false,false,6).Visible,"manual stop reset");
        var replay=new WasherSpinTiming();
        for(uint k=0;k<64;k++)
        {
            uint seed=Mix(k+7);
            foreach(int fps in new[]{24,30,60,120,240})
            {
                c.Stop();replay.Stop();
                Check(c.Start(seed)&&replay.Start(seed),"setup");
                c.AdvanceAim(2);
                for(int f=0;f<fps*2;f++)replay.AdvanceAim(1d/fps);
                Check(c.Release(.00)&&replay.Release(.00),"release of both clocks");
                for(int t=0;t<92;t++)
                {
                    var x=c.Read(t/100d,false,false,6);
                    var y=replay.Read(t/100d,false,false,6);
                    Check(x.Drive==y.Drive&&Near(x.Drum,y.Drum)&&Near(x.Pitch,y.Pitch)&&Near(x.Roll,y.Roll)&&
                        Near(x.Openness,y.Openness),"same elapsed, different render partitions");
                    Check(Math.Abs(x.Roll)<=12+Tol&&Math.Abs(x.Pitch)<=2.2+Tol&&x.Openness>=0&&x.Openness<=1,"visual limits");
                }
            }
        }
        Check(WasherDrumProfile.CenterY==-.127f&&WasherDrumProfile.CenterZ==-.762f,"drum center source contract");
        Check(WasherDrumProfile.Outer<.481f&&Near(WasherDrumProfile.Front(.059f),-.275)&&Near(WasherDrumProfile.Front(.39f),-.236),
            "inlay exits authored glass");
        for(int i=1;i<427;i++)
            Check(WasherDrumProfile.Front((i+1)*.001f)>=WasherDrumProfile.Front(i*.001f),"glass profile edge discontinuity");
    }

    static ulong Run(TowerStack tower,double x,EconomyPricing pricing,double[] dt,bool render,bool reduced)
    {
        var motor=new WasherSpinTiming();
        var sim=new Fall();
        var e=new EconomyFlow(new MemoryEconomyStore(),pricing);
        Check(sim.SetStack(tower,developerMass:false,allowPickup:true),"seed");
        sim.Aim(x);
        if(render){motor.Start(tower.Seed);motor.AdvanceAim(.352);}
        Check(sim.Release(),"release");e.Begin(sim);
        if(render)motor.Release(sim.Time);
        sim.Contact+=i=>e.Contact(sim,i);
        int frame=0;int samples=0;
        while(sim.State==Fall.Phase.Falling&&frame<10000)
        {
            if(sim.CanArm)sim.ArmCharge(); // the independent existing Ráz still functions.
            sim.Tick(dt[frame++%dt.Length]);
            if(render&&motor.Read(sim.Time,reduced,sim.State==Fall.Phase.Stopped,sim.Bottom-sim.NextSurface).Visible)
                samples++;
        }
        if(render&&dt.Length>1)Check(samples>0,"partition never sampled render");
        Check(sim.State==Fall.Phase.Stopped&&e.Finish(sim)==EconomyFinish.Paid,"actual receipt close");
        var r=e.Profile;
        var q=r.Receipt;
        ulong h=17;
        h=Hash(h,Bits(sim.X));h=Hash(h,Bits(sim.Bottom));h=Hash(h,Bits(sim.Time));
        h=Hash(h,(ulong)sim.StopFloor);h=Hash(h,(ulong)sim.OpenedCount);h=Hash(h,(ulong)sim.Count);
        h=Hash(h,(ulong)sim.Charge);
        for(int i=0;i<sim.Count;i++)
        {
            var hit=sim.Events[i];
            h=Hash(h,unchecked((ulong)hit.Floor));h=Hash(h,(ulong)hit.Storey);
            h=Hash(h,Bits(hit.X));h=Hash(h,Bits(hit.Time));h=Hash(h,Bits(hit.Speed));h=Hash(h,Bits(hit.Resistance));
            h=Hash(h,(hit.Open?1ul:0)|(hit.Bypassed?2ul:0)|(hit.Boosted?4ul:0));
        }
        h=Hash(h,(ulong)r.Balance);h=Hash(h,(ulong)r.Revision);
        h=Hash(h,(ulong)q.Slabs);h=Hash(h,(ulong)q.Fixtures);h=Hash(h,(ulong)q.Warmup);
        h=Hash(h,(ulong)q.Risk);h=Hash(h,(ulong)q.Catch);h=Hash(h,(ulong)q.Credited);
        return h;
    }

    public static void Main()
    {
        Choreography();
        ulong evidence=7117;
        foreach(var profile in new[]{UpperProfile.Trial12,UpperProfile.Mixed24})
        {
            var pricing=profile==UpperProfile.Mixed24?EconomyPricing.Mixed24BandsV3:EconomyPricing.Trial12BandsV2;
            ulong mask=profile==UpperProfile.Mixed24?3839ul:1791ul;
            for(uint k=0;k<64;k++)
            {
                var layout=UpperTower.Compose(Mix(k+330329u),profile,mask,true,true,true,true);
                foreach(double x in new[]{-3,-2.75,-1.90,-.40,0,.33,1.90,2.50,3,layout.CertifiedX})
                foreach(var clock in new[]{new[]{1d/30,.33,1d/60},new[]{1d/60},new[]{.009,.61,.006,.02,.27,.112}})
                {
                    ulong a=Run(layout,x,pricing,clock,false,false);
                    ulong b=Run(layout,x,pricing,clock,true,false);
                    ulong c=Run(layout,x,pricing,clock,true,true);
                    Check(a==b&&b==c,"simulation or credited receipt changed");
                    evidence=Hash(evidence,a);paired++;
                }
            }
        }
        Console.WriteLine($"PASS {checks} checks; {paired} same-seed physical+receipt signatures OFF/ON/REDUCED ({3*paired} actual falls; Trial12 and Mixed24) = {evidence:X16}.");
        Console.WriteLine("Pose/projection checks are pure. Native materials, render frame, F input and cable not tested here.");
    }
}

using System;
using DropIt;
using Phase=DropIt.Fall.ChargePhase;

internal static class MassProof
{
    static int checks;
    const ulong Assets=TowerStack.AllShells&~(1UL<<(int)RoomShell.HotelTwin);
    static void Check(bool success,string error)
    {
        checks++;
        if(!success)throw new InvalidOperationException(error);
    }
    static void Near(double a,double b) => Check(Math.Abs(a-b)<1e-8,$"{a} != {b}");

    static Fall Run(TowerStack tower,double x,int hz,bool pickup,int spend=-1,bool force=false,bool dev=false,
        bool retry=false,Fall reuse=null)
    {
        var fall=reuse??new Fall();
        if(retry)Check(fall.Retry(),"cannot retry weight");
        else
        {
            Check(fall.SetStack(tower,dev,pickup),"load upgrade tower");
            fall.Aim(x);
            Check(!fall.ArmCharge(),"pre-arming not allowed");
            if(force)Check(fall.ForcePickupForProof(x),"proof socket");
            Check(fall.Release(),"release");
        }
        Check(fall.Charge==(fall.Pickup.Enabled?Phase.Ahead:Phase.Off),"dirty reward after restart");
        int arms=0, guard=0;
        var random=new Random(hz+(int)tower.Seed);
        while(fall.State==Fall.Phase.Falling&&guard++<3000)
        {
            if(fall.Charge!=Phase.Ready)Check(!fall.ArmCharge(),"armed without a fresh pickup");
            else if(spend>=0&&fall.OpenedCount>=spend&&!dev&&fall.CanArm)
            {
                Check(fall.ArmCharge(),"cannot activate owned weight");
                Check(!fall.ArmCharge(),"double activation from repeated key");
                arms++;
            }
            double prior=fall.Bottom;
            fall.Tick(hz>0?1d/hz:.003+random.NextDouble()*.22);
            Check(fall.Bottom<=prior+1e-8&&fall.Bottom>=-tower.LowestAuthoredFloor*Fall.Spacing&&
                double.IsFinite(fall.Velocity)&&fall.Velocity<=Fall.Limit&&fall.X==x&&fall.AimX==x,
                "weight changed geometry, cap, direction, or movement bounds");
            if(fall.OpenedCount<2)Check(fall.Charge==Phase.Ahead||fall.Charge==Phase.Off,"pickup before warmup");
        }
        Check(fall.State==Fall.Phase.Stopped&&!fall.ArmCharge(),"didn't stop or activated after stop");
        int changes=0, used=-1;
        var final=fall.Events[fall.Count-1];
        for(int i=0;i<fall.Count;i++)
        {
            var hit=fall.Events[i];
            if(hit.Boosted)
            {
                used=i;changes++;
                Check(!hit.IsFixture&&hit.Storey>=2&&hit.Storey<tower.LowestAuthoredFloor,"used at wrong surface");
                Near(hit.Resistance,hit.NominalResistance/1.30);
            }
            else Check(hit.Resistance==hit.NominalResistance,"charge affected another resistance");
        }
        Check(changes<=1&&arms<=1&&(!dev||fall.Charge==Phase.Off),"charge stack or DEV state");
        Check(changes==arms&&final.Storey==fall.StopFloor&&!final.Open&&!final.Bypassed&&
            (!final.Boosted||final.Storey<tower.LowestAuthoredFloor),
            "armed but not used correctly at final applicable contact");
        if(changes!=0)
        {
            Check(fall.Charge==Phase.Spent,"missing spent state");
            for(int i=0;i<used;i++)
                Check(fall.Events[i].Storey<fall.Events[used].Storey||fall.Events[i].IsFixture,
                    "skipped an eligible slab before use");
        }
        return fall;
    }
    static void Same(Fall a,Fall b)
    {
        Check(a.Count==b.Count&&a.StopFloor==b.StopFloor&&a.Bottom==b.Bottom&&a.Time==b.Time,
            "unarmed or missed charge changed sweep");
        for(int i=0;i<a.Count;i++)
        {
            var x=a.Events[i];var y=b.Events[i];
            Check(x.X==y.X&&x.Time==y.Time&&x.Speed==y.Speed&&x.Energy==y.Energy&&
                x.Resistance==y.Resistance&&x.Open==y.Open&&x.Storey==y.Storey&&x.IsFixture==y.IsFixture,
                "unarmed contact changed");
        }
    }

    internal static void Verify()
    {
        int seeds=0, placements=0, misses=0, useful=0, cases=0, forced=0;
        var sample=new Random(670311);
        foreach(uint seed in new uint[]{0,1,2,3})
            Check(TowerStack.FromSeed(seed,Assets).FloorCount==6,"shipping recipe size changed unexpectedly");
        Check(TowerStack.FromSeed(0,Assets).Pickup.Enabled&&TowerStack.FromSeed(1,Assets).Pickup.Enabled,
            "first playtest seeds must expose the weight");
        for(int k=0;k<256;k++)
        {
            uint seed=k<128?(uint)k:(uint)sample.NextInt64(0,1L<<32);
            var tower=TowerStack.FromSeed(seed,Assets);
            var pickup=tower.Pickup;
            var duplicate=TowerStack.FromSeed(seed,Assets);
            Check(pickup.Enabled==duplicate.Pickup.Enabled&&pickup.X==duplicate.Pickup.X&&
                pickup.UsefulSlab==duplicate.Pickup.UsefulSlab&&tower.Fingerprint==duplicate.Fingerprint,
                "pickup socket nondeterministic");
            seeds++;
            double miss=pickup.Enabled&&pickup.X<0?3:-3;
            foreach(int rate in new[]{15,30,60,144,-1})
            {
                var untouched=Run(tower,miss,rate,false);
                var missed=Run(tower,miss,rate,true,2);
                Same(untouched,missed);
                Check(missed.Charge==(pickup.Enabled?Phase.Missed:Phase.Off),"miss acquired pickup");
                misses++;cases+=2;
            }
            if(!pickup.Enabled)continue;
            placements++;
            foreach(double x in new[]{pickup.X,pickup.X-.199,pickup.X+.199})
            foreach(int rate in new[]{15,30,60,144,-1})
            {
                var original=Run(tower,x,rate,false);
                var noUse=Run(tower,x,rate,true);
                Same(original,noUse);
                Check(noUse.Charge==Phase.Ready,"gated pickup not physically crossed");
                var active=Run(tower,x,rate,true,pickup.UsefulSlab);
                Check(active.StopFloor>original.StopFloor,"misleading spawn placement");
                int stop=active.StopFloor;
                Check(Run(tower,x,rate,true,pickup.UsefulSlab,retry:true,reuse:active).StopFloor==stop,
                    "repeating activation changed route");
                var retry=Run(tower,x,rate,true,retry:true,reuse:active);
                Same(retry,original);
                useful++;cases+=5;
            }
        }
        var baseline=TowerStack.FromSeed(0,Assets);
        double weak=baseline.CertifiedX;
        foreach(int hz in new[]{1,30,60,144})
        {
            var ordinary=Run(baseline,weak,hz,false);
            var active=Run(baseline,weak,hz,true,2,force:true);
            Check(baseline[2].AtSeam(weak)&&active.Charge==Phase.Spent&&active.StopFloor==ordinary.StopFloor,
                "weak slab must still consume");
            var terminal=Run(baseline,weak,hz,true,baseline.LowestAuthoredFloor,force:true);
            Same(ordinary,terminal);
            Check(terminal.Charge==Phase.Ready,"terminal spent or armed an unused pickup");
            var dev=Run(baseline,weak,hz,true,2,dev:true);
            Check(dev.StopFloor==baseline.LowestAuthoredFloor&&dev.Charge==Phase.Off&&!dev.Pickup.Enabled,
                "DEV got a weight");
            double band=baseline[2].SupportX;
            Check(baseline[2].AtSupport(band)&&!baseline[2].AtSeam(band),"reinforced fixture setup");
            var beam=Run(baseline,band,hz,true,2,force:true);
            var last=beam.Events[beam.Count-1];
            Check(last.Boosted&&beam.StopFloor==2&&!last.Open&&last.Resistance>32,
                "bearing should consume but remain closed");
            forced+=4;
        }
        Console.WriteLine($"DROPIT MASS PHYSICS PASS seeds={seeds} placed={placements} useful={useful} miss={misses} traces={cases+forced} assertions={checks}");
    }
}

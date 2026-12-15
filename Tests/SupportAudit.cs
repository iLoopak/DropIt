using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DropIt;

internal static class SupportAudit
{
    const ulong Shells=1791|(1UL<<(int)RoomShell.Apartment);
    static int checks, seedCount, second, pairs, gainedCatch, lateMoves, minGain=24,maxGain, earliestFixture;
    static int gridMinimum=int.MaxValue,gridMaximum;
    static uint key;
    static uint? deepExample;
    static readonly int[] offered=new int[24], baseDrop=new int[24], usedDrop=new int[24], timely=new int[4], tried=new int[4];
    static readonly double[] delays={0,.25,.33,.50};
    static readonly HashSet<int> visibleFixtures=new();
    static void Check(bool success,string note)
    {
        checks++;
        if(!success)throw new InvalidOperationException($"{key}: {note}");
    }
    static TowerStack Build(uint seed,UpperProfile profile=UpperProfile.Mixed24)=>
        UpperTower.Compose(seed,profile,Shells,true,true,true,true);
    static Fall Run(TowerStack tower,double x,bool tokens,double delay,int hz=120)
    {
        var f=new Fall();
        Check(f.SetStack(tower,false,tokens),"new fall");
        f.Aim(x);Check(f.Release(),"release");
        double ready=-1;
        int n=0, contacts=0, collected=0;
        f.Contact+=h=>contacts++;
        while(f.State==Fall.Phase.Falling&&n++<hz*70)
        {
            f.Tick(1d/hz);
            if(f.Charge==Fall.ChargePhase.Ready&&ready<0){ready=f.Time;collected++;}
            if(delay>=0&&ready>=0&&f.Time+1e-9>=ready+delay&&f.CanArm)Check(f.ArmCharge(),"arm");
        }
        Check(contacts==f.Count&&f.State==Fall.Phase.Stopped&&f.X==x&&collected<=1&&
            !f.Events[f.Count-1].Open&&!f.Events[f.Count-1].IsFixture&&f.StopFloor>=2,"unexpected physical result or hidden contact");
        return f;
    }
    static void TestSocket(TowerStack tower,int index,bool timing)
    {
        var p=tower.Support.At(index);
        var floor=tower[p.Storey];
        offered[p.Storey]++;
        var repeat=Build(key).Support.At(index);
        Check(p.Enabled&&p.Equals(repeat)&&p.Storey==p.UsefulSlab&&p.Storey>=2&&p.Storey<tower.LowestAuthoredFloor&&
            floor.Material==FloorMaterial.Braced&&Math.Abs(p.X)+p.HalfWidth<Fall.AimLimit,"geometry or determinism");
        double y=Fall.SlabY(p.Storey);
        // Entire shell, loop and guide are below the cutaway ceiling and well
        // above the top of the one authored breakaway furnishing contact.
        Check(p.SweepY>y+Fall.Desk&&p.WorldY+.34<y+5.35&&p.WorldY-.50>y+Fall.Desk+.50,
            "token/fixture overlap");
        if(floor.Fixture!=FloorFixture.None&&floor.TouchesFixture(p.X))
        {
            earliestFixture++;
            visibleFixtures.Add((int)floor.Fixture);
        }

        foreach(double x in new[]{p.X-p.HalfWidth+1e-6,p.X,p.X+p.HalfWidth-1e-6})
        {
            var without=Run(tower,x,false,-1);
            var unused=Run(tower,x,true,-1);
            Check(without.StopFloor==p.Storey&&unused.StopFloor==without.StopFloor&&unused.Charge==Fall.ChargePhase.Ready&&
                without.Count==unused.Count,"every admissible cross-section should get a usable charged choice on an actual blocked line");
            for(int j=0;j<without.Count;j++)Check(without.Events[j].Equals(unused.Events[j]),"unspent changed contact trace");

            var used=Run(tower,x,true,0);
            int destination=used.StopFloor;
            int gain=destination-without.StopFloor;
            Check(gain>0&&gain<=8&&used.StopFloor<23&&used.Charge==Fall.ChargePhase.Spent,
                "no real gain or free finish");
            int eventAt=Array.FindIndex(used.Events,0,used.Count,h=>h.Boosted);
            Check(eventAt>=0&&used.Events[eventAt].Storey==p.Storey&&!used.Events[eventAt].IsFixture&&
                used.Events.Take(used.Count).Count(h=>h.Boosted)==1,"stale slab or consuming against furniture");
            for(int j=0;j<eventAt;j++)Check(without.Events[j].Equals(used.Events[j]),"moved warmup");
            var hit=used.Events[eventAt];
            Check(hit.Time==without.Events[eventAt].Time&&hit.Energy==without.Events[eventAt].Energy&&
                hit.NominalResistance==without.Events[eventAt].Resistance&&
                Math.Abs(hit.Resistance-hit.NominalResistance/1.30)<1e-8,"changed gravity or effective multiplier");
            Check(used.Retry()&&used.PickupCount==tower.Support.Count&&used.Count==0&&used.Charge==Fall.ChargePhase.Ahead&&
                used.PickupVisible(0)&&used.PickupVisible(index),"retry retained an old token or stock");
            used.Tick(80);
            Check(used.StopFloor==without.StopFloor&&used.Charge==Fall.ChargePhase.Ready,"huge hitch or empty automatic charge");
            baseDrop[without.StopFloor]++;usedDrop[destination]++;
            minGain=Math.Min(minGain,gain);maxGain=Math.Max(maxGain,gain);
            pairs++;
            if(index==1)lateMoves++;
            if(destination==23)gainedCatch++;
            if(timing && x==p.X)
                for(int d=0;d<delays.Length;d++)
                {
                    var delayed=Run(tower,x,true,delays[d],d%2==0?60:144);
                    tried[d]++;
                    if(delayed.StopFloor>without.StopFloor)timely[d]++;
                    Check(delayed.StopFloor==without.StopFloor||delayed.StopFloor==destination,"wrong delayed floor");
                }
        }
        var outside=Run(tower,p.X-p.HalfWidth-1e-4,true,0);
        Check(outside.Events.Take(outside.Count).All(e=>!e.Boosted),"out-of-band charge");
    }
    static void Inspect(uint seed,bool timing)
    {
        key=seed;
        seedCount++;
        var tower=Build(seed);
        var s=tower.Support;
        Check(s.Count is 1 or 2 && s.First.Enabled,"first support missing");
        if(s.Second.Enabled)
        {
            second++;
            deepExample??=seed;
            Check(s.Count==2&&s.Second.Storey>s.First.Storey&&
                Math.Abs(s.Second.X-s.First.X)>s.Second.HalfWidth+s.First.HalfWidth,
                "supports stack along the same constant-X route");
            TestSocket(tower,1,timing);
        }
        TestSocket(tower,0,timing);
        int covered=0;
        for(int i=0;i<=120;i++)
        {
            double x=-3+i*.05;
            for(int j=0;j<s.Count;j++)
            {
                var socket=s.At(j);
                if(!socket.LinesUp(x))continue;
                Check(tower.PredictStopFloor(x)==socket.Storey&&
                    MassPickup.Forecast(tower,x,socket.UsefulSlab)>socket.Storey,"visible facing only a fake path");
                covered++;
            }
        }
        Check(covered is >=10 and <=22,"not a usable alignment band");
        gridMinimum=Math.Min(gridMinimum,covered);
        gridMaximum=Math.Max(gridMaximum,covered);
        foreach(var x in new[]{-3d,3d,tower.CertifiedX})
        {
            var old=Run(tower,x,false,-1);
            var active=Run(tower,x,true,-1);
            Check(old.Count==active.Count&&old.StopFloor==active.StopFloor&&old.Events.Take(old.Count).SequenceEqual(
                active.Events.Take(active.Count)),"untouched path changed");
        }
        var ideal=Run(tower,tower.CertifiedX,false,-1);
        Check(ideal.Depth==144,"old full-depth path disappeared");
        var legacy=new Fall();
        Check(legacy.SetStack(tower,false,true,allowExtendedSupport:false)&&!legacy.ExtendedSupport&&
            legacy.PickupCount<=1&&legacy.Pickup.Equals(MassPickup.Choose(tower))&&
            !legacy.PickupAt(1).Enabled,"strict Mixed24 A/B cannot preserve original Ráz");
        var dev=new Fall();
        Check(dev.SetStack(tower,true,true)&&dev.PickupCount==0&&!dev.PickupVisible(0)&&!dev.PickupVisible(1)&&
            dev.Charge==Fall.ChargePhase.Off,"DEV resource injection");
    }
    static string Hist(int[] h)=>string.Join(" ",h.Select((n,i)=>(n,i)).Where(a=>a.n>0).Select(a=>$"{a.i+1}:{a.n}"));
    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Check(SupportCatalog.CanBind(SupportKind.Counterweight,SupportCatalog.Implemented)&&
            !SupportCatalog.CanBind(SupportKind.ActiveBattery,SupportCatalog.Implemented)&&
            SupportCatalog.Effect(SupportKind.ActiveBattery)==SupportEffects.RefillActiveStock,
            "battery in the candidate pool without an actual stock consumer");
        for(uint i=0;i<384;i++)Inspect(unchecked(i*0x9e3779b9u),i<160);
        foreach(uint edge in new[]{41u,42u,79u,uint.MaxValue,0x80000000u})Inspect(edge,true);
        Check(second>seedCount*.16&&second<seedCount*.5&&gainedCatch==0&&visibleFixtures.Count>=2,"scarcity or optional payoff out of bounds");
        for(uint i=0;i<128;i++)
        {
            key=i;
            var old=Build(i,UpperProfile.Trial12);
            Check(old.Support.Count<=1&&old.Pickup.Equals(MassPickup.Choose(old))&&old.Pickup.Storey==2&&
                old.Pickup.WorldY==MassPickup.ViewY&&old.Pickup.HalfWidth==MassPickup.Radius,"changed Trial12 supply");
        }
        Console.WriteLine($"PASS support: {seedCount} seeds; {second} optional deep ({second/(double)seedCount:P1}), {pairs} same-X casts with/without, gains {minGain}..{maxGain} floors, deep routes {lateMoves}, new catches {gainedCatch}.");
        Console.WriteLine($"Real blocked floor -> floor after use (1-indexed): {Hist(baseDrop)} -> {Hist(usedDrop)}; placement floor counts {Hist(offered)}.");
        Console.WriteLine($"All fixtures retain unchanged contact type when intersecting the route: {earliestFixture} sockets across {visibleFixtures.Count} fixture types.");
        for(int i=0;i<delays.Length;i++) Console.WriteLine($"Physical delay {delays[i]:F2}s since first Ready poll: useful {timely[i]}/{tried[i]} (not human success rates).");
        Console.WriteLine($"Aim coverage: {gridMinimum}..{gridMaximum}/121 sampled release points per seed (5 cm).");
        foreach(uint watch in new[]{41u,42u,79u,deepExample!.Value})
        {
            var s=Build(watch).Support;
            Console.WriteLine($"Example seed {watch}: {string.Join(" ; ",Enumerable.Range(0,s.Count).Select(i=>$"floor {s.At(i).Storey+1}, X={s.At(i).X:F2} m"))}");
        }
        Console.WriteLine($"support checks={checks}");
    }
}

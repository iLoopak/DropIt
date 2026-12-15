using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DropIt;

internal static class MixedTowerAudit
{
    const ulong BaseRooms=1791, FullRooms=BaseRooms|(1UL<<(int)RoomShell.Apartment);
    static int checks, seed, routes, casts, picks, minGain=int.MaxValue,maxGain;
    static readonly HashSet<ulong> catalogOrders=new(), laneStops=new();
    static readonly int[] highShelves=new int[UpperPoolDemand.Kinds],highFixtures=new int[UpperPoolDemand.Fixtures];
    static void Check(bool ok,string issue)
    {
        checks++;
        if(!ok)throw new InvalidOperationException($"{issue} [seed={seed}]");
    }
    static TowerStack Build(uint key)=>UpperTower.Compose(key,UpperProfile.Mixed24,FullRooms,true,true,true,true);
    static void Audit(uint key,int passes)
    {
        var t=Build(key);
        var r=Build(key);
        Check(UpperTower.IsMixed(t)&&r.Fingerprint==t.Fingerprint&&r.SequenceKey==t.SequenceKey,"recipe not deterministic");
        catalogOrders.Add(t.SequenceKey);laneStops.Add(t.RouteKey);
        int[] shells=new int[UpperPoolDemand.Kinds],fixtures=new int[UpperPoolDemand.Fixtures];
        UpperPoolDemand.Read(t,shells,fixtures);
        for(int i=0;i<shells.Length;i++)highShelves[i]=Math.Max(highShelves[i],shells[i]);
        for(int i=0;i<fixtures.Length;i++)highFixtures[i]=Math.Max(highFixtures[i],fixtures[i]);
        UpperPoolDemand.Validate(highShelves,highFixtures);

        int startHotels=0,apt=0,adjoining=0,aptSeen=0;
        var section=new int[7];
        var boundaries=new HashSet<FloorSection>();
        for(int i=0;i<t.FloorCount;i++)
        {
            var f=t[i];
            Check(f.Equals(r[i])&&t.Dressing(i).Equals(r.Dressing(i))&&TowerStack.Has(FullRooms,f.Shell),"bad asset/seed");
            section[(int)f.Section]++;
            if(i==0||t[i-1].Section!=f.Section)Check(boundaries.Add(f.Section),"a section is not contiguous");
            if(f.Shell==RoomShell.Apartment)
            {
                apt++;aptSeen|=1<<f.Style;
                Check(f.Role==FloorRole.Residential&&f.Section==FloorSection.Homes&&
                    f.Style<ApartmentSockets.LayoutCount&&f.Fixture==FloorFixture.None,"apartment overlaps contacts or invalid kit");
            }
            if(f.Shell==RoomShell.HotelRoom)
            {
                startHotels++;
                Check(f.Role==FloorRole.Guest&&f.Section==FloorSection.Hospitality&&f.Style<=1&&f.Fixture==FloorFixture.None,
                    "hotel room style invalid");
            }
            if(i>0&&t[i-1].Shell==f.Shell)
            {
                adjoining++;
                Check((f.Shell is RoomShell.Apartment or RoomShell.HotelRoom)&&t[i-1].Style!=f.Style,
                    "repeating adjacent instances");
            }
            if(i<2)Check(f.Material==FloorMaterial.Plaster&&f.WeakMask==0&&f.Strong+f.FixtureResistance<18&&
                !f.Supported,"warmup can trap a release");
            if(i<t.LowestAuthoredFloor)
                Check((f.Material==FloorMaterial.Braced?f.Weak:f.Strong)+f.FixtureResistance<18,
                    "passing corridor could lose kinetic energy");
            else Check(f.Material==FloorMaterial.Terminal&&f.Strong>32*1.3&&f.Fixture==FloorFixture.None&&
                f.WeakMask==0,"no robust terminal");
        }
        Check(apt==section[(int)FloorSection.Homes]-1&&apt is >=3 and <=4&&aptSeen==7&&
            startHotels is >=2 and <=3&&section.Sum()==24&&section.Skip(1).All(n=>n>0)&&adjoining>=1,"bad zoning budget");
        int guide=Enumerable.Range(0,24).Count(i=>i<2||t[i].Material!=FloorMaterial.Plaster||t[i].Section!=t[i-1].Section);
        Check(guide<=12,"guide would hide a gate");

        var outcomes=new HashSet<int>();
        var fSim=new Fall();
        Check(fSim.SetStack(t),"cannot use release solver");
        void Cast(double x)
        {
            fSim.Aim(x);Check(fSim.Release(),"no launch");
            fSim.Tick(80);
            Check(fSim.X==x&&fSim.State==Fall.Phase.Stopped&&fSim.StopFloor==t.PredictStopFloor(x)&&
                fSim.Depth==Fall.DepthAt(Fall.SlabY(fSim.StopFloor)),"unassisted solver mismatch");
            Check(!fSim.Events[fSim.Count-1].Open&&!fSim.Events[fSim.Count-1].IsFixture&&
                fSim.OpenedCount==fSim.StopFloor&&fSim.StopFloor>=2,"unexpected warmup/catch");
            casts++;
        }
        for(int i=0;i<TowerStack.Lanes;i++)
        {
            Cast(TowerStack.LaneX(i));
            outcomes.Add(fSim.StopFloor);routes++;
        }
        Check(outcomes.Count==5&&outcomes.Max()==23,"no fixed X certificate");
        if(passes<=0)return;
        for(int i=0;i<=120;i++)Cast(-3+.05*i);
        foreach(double x in new[]{t.CertifiedX-.429999,t.CertifiedX+.429999})
        {
            Cast(x);Check(fSim.StopFloor==23,"real alignment too narrow");
        }
        var pick=t.Pickup;
        Check(pick.Enabled&&fSim.SetStack(t,false,true),"first gate charge missing");
        fSim.Aim(pick.X);fSim.Release();
        for(int tick=0;fSim.State==Fall.Phase.Falling&&tick<4000;tick++)
        {
            if(fSim.CanArm&&fSim.OpenedCount==pick.UsefulSlab)fSim.ArmCharge();
            fSim.Tick(1d/60);
        }
        int gain=fSim.StopFloor-t.PredictStopFloor(pick.X);
        Check(fSim.State==Fall.Phase.Stopped&&gain>0&&fSim.StopFloor<23&&
            fSim.Events.Take(fSim.Count).Count(h=>h.Boosted)==1,"mass charge is not a real bounded choice");
        minGain=Math.Min(minGain,gain);maxGain=Math.Max(maxGain,gain);picks++;

        var w=new UpperWindow(true);
        var slots=new UpperWindow.Binding[7];
        int swaps=0,checksThis=0;
        var cast=new Fall();
        Check(cast.SetStack(t),"window set");
        cast.Aim(t.CertifiedX);
        w.Begin(t);
        void Sync()
        {
            w.Sync(cast);
            Check(w.Active<=7,"pool unbounded");
            for(int i=0;i<slots.Length;i++)
                if(!w.Current(slots[i])&&w.TryRead(i,out var bind))
                {
                    Check(bind.SlabY==Fall.SlabY(bind.Storey)&&bind.DepthMm==Fall.DepthAt(bind.SlabY)*1000,
                        "wrong pooled depth");
                    slots[i]=bind;swaps++;
                }
        }
        cast.Contact+=h=>
        {
            Sync();
            Check(w.TryRead(w.SlotFor(h.Storey),out var slot)&&slot.Storey==h.Storey&&w.Current(slot),
                "contact after slot eviction or stale callback");
            checksThis++;
        };
        Sync();cast.Release();cast.Tick(80);
        Check(cast.Depth==144&&swaps==24&&checksThis==cast.Count,"missed contacts in high-hitch case");
        Check(cast.Retry(),"cannot retry");
        w.Begin(t);Sync();
        Check(w.Active==3&&cast.Depth==0,"stream retry did not discard old anchors");
    }

    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Check(!UpperTower.CanBuild(BaseRooms,true,true,true,true,UpperProfile.Mixed24)&&
            UpperTower.CanBuild(BaseRooms,true,true,true,true),"missing apartment pack did not preserve 12 option");
        for(seed=0;seed<4096;seed++)Audit(unchecked(0x9e3779b9u*(uint)seed),seed<256?1:0);
        foreach(uint edge in new[]{0x80000000u,uint.MaxValue,0x7fffffffu})Audit(edge,1);
        for(uint k=0;k<32;k++)
        {
            var deck=new UpperDeck(k,UpperProfile.Mixed24,FullRooms,true,true,true,true);
            var prior=new Queue<ulong>();
            for(int i=0;i<24;i++)
            {
                var t=deck.Next();
                Check(!prior.Contains(t.RouteKey),"deck repeated a recent lane outcome");
                prior.Enqueue(t.RouteKey);if(prior.Count>4)prior.Dequeue();
            }
        }
        Console.WriteLine($"PASS Mixed24: 4099 seeds, {catalogOrders.Count} shell orders, {laneStops.Count} real lane profiles, " +
            $"{routes} lane casts, {casts} all casts, {picks} real pickups with +{minGain}..{maxGain} floors, {checks} checks.");
        Console.WriteLine($"Peak across layouts: dynamic structural slots=7; shell stock {highShelves.Sum()} " +
            $"({string.Join(",",highShelves)}) / fixture stock {highFixtures.Sum()} ({string.Join(",",highFixtures)}).");
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DropIt;

// Run with .NET 8. Uses the real Wave 0.7 Fall, TowerStack and DepthRecord.
// No guessed travel model, no renderer, no save file.
internal static class UpperTowerAudit
{
    static ulong available;
    static long checks;
    static int probes, retries, devRuns, contacts, swaps, peakSlots, files;
    static string context="assets";
    static double minMargin=double.PositiveInfinity;
    static readonly HashSet<ulong> mediumRoutes=new(), sequences=new();
    static readonly HashSet<string> geometryProfiles=new();
    static readonly SortedDictionary<int,int> stops=new();
    static void Check(bool ok,string issue)
    {
        checks++;
        if(!ok)throw new InvalidOperationException($"{issue} [{context}]");
    }
    static void Reject(Action attempt)
    {
        try{attempt();}catch(InvalidOperationException){return;}
        throw new InvalidOperationException($"invalid request accepted [{context}]");
    }
    static TowerStack Build(uint seed,UpperProfile profile)=>
        UpperTower.Compose(seed,profile,available,true,true,true,true);

    static void Assets(string art)
    {
        // Shelf inventory, not a Unity import or clearance proof.
        void CheckFile(string path,params string[] sockets)
        {
            string f=Path.Combine(art,path+".fbx");
            Check(File.Exists(f)&&File.Exists(f+".meta"),"missing "+f);
            string body=Encoding.Latin1.GetString(File.ReadAllBytes(f));
            Check(body.StartsWith("Kaydara FBX Binary",StringComparison.Ordinal)
                &&sockets.All(s=>body.Contains(s,StringComparison.Ordinal)), "bad FBX inventory "+path);
            files++;
        }
        void Add(RoomShell id,string pack,params string[] sockets)
        {
            CheckFile($"{pack}/{id}",sockets);
            available|=TowerStack.ShellBit(id);
        }
        foreach(var pair in new[]{(RoomShell.Executive,"Wave06"),(RoomShell.ExecutiveKit,"Wave07Executive"),
            (RoomShell.Office,"Wave0"),(RoomShell.Workbench,"Wave07Office"),(RoomShell.Dispatch,"Wave07Office"),
            (RoomShell.CopyRoom,"Wave07Office"),(RoomShell.Meeting,"Wave07Office")})
            Add(pair.Item1,pair.Item2,"Office_Back","Office_Chair","Office_Plant","Office_Cabinet");
        Add(RoomShell.HotelRoom,"Wave07Executive","Hotel_Bed","Hotel_Luggage","Hotel_Lamp");
        Add(RoomShell.Bistro,"Wave07Bistro","Bistro_Pendants");
        Add(RoomShell.Breakfast,"Wave07Bistro","Bistro_Pendants");
        CheckFile("Wave0/Desk","Desk_Left","Desk_Right");
        CheckFile("Wave06/ExecutiveDesk","Desk_Left","Desk_Right");
        CheckFile("Wave07Office/ConferenceFixture","Fixture_Top","Fixture_Base");
        CheckFile("Wave07Bistro/BistroFixture","Fixture_Top","Fixture_Base");
        CheckFile("Wave0/Slab","Slab_Intact","Slab_Seam");
        CheckFile("Wave0/Washer","Washer_Body","Washer_Door");
        Check(available==1791,"expected ten real shells, not the unbound HotelTwin");
        foreach(RoomShell shell in Enum.GetValues<RoomShell>())
            if(TowerStack.Has(available,shell))
            {
                ulong missing=available&~TowerStack.ShellBit(shell);
                Reject(()=>UpperTower.Compose(1,UpperProfile.Trial12,missing,true,true,true,true));
            }
        for(int i=0;i<4;i++)Reject(()=>UpperTower.Compose(1,UpperProfile.Trial12,available,i!=0,i!=1,i!=2,i!=3));
        Console.WriteLine($"FBX files with expected socket labels + meta: {files}; real shell mask: {available}");
    }

    static void Inspect(TowerStack plan,UpperProfile profile)
    {
        context=$"{profile} {plan.Seed}";
        var replay=Build(plan.Seed,profile);
        Check(replay.Fingerprint==plan.Fingerprint && replay.SequenceKey==plan.SequenceKey
            && replay.RouteKey==plan.RouteKey && replay.CertifiedX==plan.CertifiedX,"seed replay");
        Check(plan.FloorCount==(profile==UpperProfile.Trial12?12:108),"wrong size");
        int survivors=(1<<TowerStack.Lanes)-1;
        int gates=0;
        ulong shells=0;
        for(int i=0;i<plan.FloorCount;i++)
        {
            var f=plan[i];shells|=TowerStack.ShellBit(f.Shell);
            Check(i==0||plan[i-1].Shell!=f.Shell,"adjacent duplicate shell");
            Check(f.Equals(replay[i])&&plan.Dressing(i).Equals(replay.Dressing(i)),"nondeterministic dressing");
            var d=plan.Dressing(i);
            Check(d.SlotA is >=0 and <5 && d.SlotB is >=0 and <5,"dressing socket range");
            Check((f.Fixture==FloorFixture.None)==(f.FixtureResistance==0) && f.FixtureResistance<=3.5
                && Math.Abs(f.FixtureX)<=(f.Fixture==FloorFixture.ExecutiveDesk?.52:1.2),"bad fixture");
            if(f.Role==FloorRole.Guest)
                Check(f.Shell==RoomShell.HotelRoom&&f.Fixture==FloorFixture.None&&
                    plan[i-1].Role==FloorRole.Lounge&&plan[i+1].Shell==RoomShell.Breakfast,"hotel cluster");
            if(f.Role==FloorRole.Dining)Check(f.Fixture==FloorFixture.Bistro,"dining room without actual cart");
            if(f.Role==FloorRole.Workplace)Check(f.Shell is RoomShell.Workbench or RoomShell.Office,"wrong workspace");
            if(f.Role==FloorRole.Service)Check(f.Shell is RoomShell.CopyRoom or RoomShell.Dispatch,"wrong support");
            if(i==plan.LowestAuthoredFloor)
            {
                Check(f.Role==FloorRole.Arrival&&f.Material==FloorMaterial.Terminal&&f.WeakMask==0
                   &&f.Strong>.5*Fall.Limit*Fall.Limit*1.3&&!f.Supported&&f.Fixture==FloorFixture.None,
                   "terminal not secure");
                continue;
            }
            Check(f.Material!=FloorMaterial.Terminal,"premature terminal");
            if(i<2)Check(f.Material==FloorMaterial.Plaster&&!f.Supported&&f.WeakMask==0,"warm-up not uniform");
            if(f.Material==FloorMaterial.Braced)
            {
                int removed=survivors ^ f.WeakMask;
                Check(f.Strong>.5*Fall.Limit*Fall.Limit&&removed!=0&&(removed&(removed-1))==0
                    &&(f.WeakMask&survivors)==f.WeakMask,"gate retired zero/multiple lanes or recovered a lane");
                gates++;
                survivors=f.WeakMask;
            }
            Check(!f.Supported||(!f.HasWeakLane(f.SupportLane)&&(survivors&(1<<f.SupportLane))==0),
                "seam/support conflict or unsupported route");
            // Sufficient all-X bound: from rest at the previous slab, reach a
            // fixture with at least 14.55 energy and the slab with >=18-cost.
            // Every non-gated lane and every gate seam keeps a positive margin.
            double margin=Fall.G*Fall.Spacing-f.FixtureResistance-
                (f.Material==FloorMaterial.Braced?f.Weak:f.Strong);
            Check(Fall.G*(Fall.Spacing-Fall.Desk)>f.FixtureResistance && margin>0,
                "no margin on protected passage");
            minMargin=Math.Min(minMargin,margin);
            if(f.WeakMask!=0)Check(f.Weak>0&&f.Weak<f.Strong,"fake weak indicator");
        }
        Check(shells==available&&gates==4,"shell coverage or gate count");
        var endings=new HashSet<int>();
        for(int i=0;i<TowerStack.Lanes;i++)endings.Add(plan.PredictStopFloor(TowerStack.LaneX(i)));
        Check(endings.Count==5&&endings.Min()>=2&&endings.Max()==plan.LowestAuthoredFloor,"five real outcomes");
        if(profile==UpperProfile.Trial12){sequences.Add(plan.SequenceKey);mediumRoutes.Add(plan.RouteKey);}
    }

    static int Trace(Fall fall,double dt,UpperWindow window=null,DepthRecord record=null)
    {
        int n=0;
        while(fall.State==Fall.Phase.Falling&&n++<30000)
        {
            fall.Tick(dt);
            window?.Sync(fall);
            record?.Sample(Fall.Start-fall.Bottom,fall.State==Fall.Phase.Stopped,dt);
        }
        Check(fall.State==Fall.Phase.Stopped&&fall.Count>0&&fall.Count<=2*fall.Stack.FloorCount,"no valid stop");
        int stop=fall.StopFloor;
        Check(fall.Velocity==0&&fall.Bottom==-Fall.Spacing*stop&&fall.OpenedCount==stop&&stop>=2,
            "false end, skipped warm-up or no physical contact");
        for(int i=0;i<fall.Stack.FloorCount;i++)Check(fall.IsOpen(i)==(i<stop),"bad opened bitmap");
        int storey=0;
        for(int i=0;i<fall.Count;i++)
        {
            var h=fall.Events[i];
            Check(h.Storey==storey&&h.Speed<=Fall.Limit&&h.X==fall.AimX&&h.Open==(i<fall.Count-1)
                &&h.Bypassed==(fall.DeveloperMass&&h.Open),"unexpected contact");
            var f=fall.Stack[storey];
            Check(h.Resistance==(h.IsFixture?f.FixtureResistance:f.Resistance(h.X)),"bad contact cost");
            if(!h.IsFixture)storey++;
        }
        Check(storey==stop+1,"missing or duplicate slab");
        return stop;
    }

    static void Routes(TowerStack tower)
    {
        var fall=new Fall();
        Check(fall.SetStack(tower),"setup");
        var signature=new StringBuilder();
        void Probe(double x,bool grid=false)
        {
            fall.Aim(x);Check(fall.Release(),"release");
            int stop=Trace(fall,6);
            Check(stop==tower.PredictStopFloor(x),"unassisted cast disagrees with public forecast");
            if(Math.Abs(tower.CertifiedX-x)<TowerStack.SeamHalfWidth-1e-8)
                Check(stop==tower.LowestAuthoredFloor,"narrowed corridor");
            if(grid && tower.FloorCount==12)
            {
                signature.Append(stop).Append(',');
                stops[stop]=stops.GetValueOrDefault(stop)+1;
            }
            probes++;
        }
        int gridSteps=tower.FloorCount==12?120:24;
        for(int i=0;i<=gridSteps;i++)Probe(2*Fall.AimLimit*i/(double)gridSteps-Fall.AimLimit,true);
        // All discontinuities of the actual predicates and interval midpoints.
        var cuts=new SortedSet<double>{-Fall.AimLimit,Fall.AimLimit};
        void Edge(double x){if(Math.Abs(x)<=Fall.AimLimit)cuts.Add(x);}
        for(int i=0;i<tower.FloorCount;i++)
        {
            var f=tower[i];
            if(f.Supported){Edge(f.SupportX-.57);Edge(f.SupportX+.57);}
            if(f.Fixture!=FloorFixture.None)
            {
                double w=f.Fixture==FloorFixture.Bistro||f.Fixture==FloorFixture.Conference?1.95:Fall.Edge;
                Edge(f.FixtureX-w);Edge(f.FixtureX+w);
            }
            for(int lane=0;lane<TowerStack.Lanes;lane++)if(f.HasWeakLane(lane))
            {
                double x=TowerStack.LaneX(lane);
                Edge(x-TowerStack.SeamHalfWidth);Edge(x+TowerStack.SeamHalfWidth);
            }
        }
        double prev=double.NaN;
        foreach(double x in cuts)
        {
            Probe(x);
            if(double.IsFinite(prev))Probe((prev+x)*.5);
            prev=x;
        }
        foreach(var off in new[]{-.429999,0,.429999})
        {
            Probe(tower.CertifiedX+off);
            Check(fall.StopFloor==tower.LowestAuthoredFloor,"certificate with tolerance");
        }
        if(tower.FloorCount==12)geometryProfiles.Add(signature.ToString());
    }

    static void Streaming(TowerStack plan)
    {
        var fall=new Fall();
        var window=new UpperWindow();
        var cached=new UpperWindow.Binding[UpperWindow.Slots];
        int total=0;
        void Observe()
        {
            window.Sync(fall);
            Check(window.Active<=7,"active view escaped pool");
            peakSlots=Math.Max(peakSlots,window.Active);
            Check(window.SlotFor(window.First-1)<0&&window.SlotFor(window.Last+1)<0
                &&!window.TryRead(-1,out _)&&!window.TryRead(7,out _),"bad inactive slot");
            int active=0;
            for(int slot=0;slot<UpperWindow.Slots;slot++)
            {
                if(!window.TryRead(slot,out var row))
                {
                    Check(!window.Current(cached[slot]),"stale binding offscreen");continue;
                }
                active++;
                Check(row.Storey>=window.First&&row.Storey<=window.Last&&window.Current(row)
                    &&window.SlotFor(row.Storey)==slot&&row.Slot==slot,"slot mapping");
                if(!window.Current(cached[slot]))
                {
                    swaps++;total++;
                    cached[slot]=row;
                }
                Check(row.SlabY==-row.Storey*Fall.Spacing&&row.DepthMm==(Fall.Start-row.SlabY)*1000,
                    "slot replaced physical depth");
            }
            Check(active==window.Active,"lost a live room");
        }
        fall.Contact+=h=>
        {
            Observe();
            int slot=window.SlotFor(h.Storey);
            Check(slot>=0&&window.TryRead(slot,out var row)&&row.Storey==h.Storey,"missed visible impact");
            contacts++;
        };
        Check(fall.SetStack(plan),"bad stack");
        fall.Aim(plan.CertifiedX);
        window.Begin(plan);
        Observe();
        var first=cached[0];
        var adjacent=new UpperWindow();
        adjacent.Begin(plan);
        Check(!adjacent.Current(first),"sibling tower accepted the wrong slot");
        Check(fall.Release(),"start");
        Check(Trace(fall,1d/144,window)==plan.LowestAuthoredFloor&&total==plan.FloorCount,"bad continuous stream");
        Check(!window.Current(first),"recycled first room not stale");
        var reference=(Fall.Impact[])fall.Events.Clone();
        int count=fall.Count;
        var last=cached[plan.LowestAuthoredFloor%UpperWindow.Slots];
        foreach(double dt in new[]{1d/30,.72,200})
        {
            Check(fall.Retry()&&fall.AimX==plan.CertifiedX&&fall.OpenedCount==0,"retry drift");
            Reject(()=>window.Sync(fall));
            window.Begin(plan);
            Check(!window.Current(first)&&!window.Current(last),"stale binding after retry");
            total=0;Observe();
            Check(Trace(fall,dt,window)==plan.LowestAuthoredFloor&&fall.Count==count&&total==plan.FloorCount,
                "hitch changed route/pool");
            for(int i=0;i<count;i++)Check(reference[i].Equals(fall.Events[i]),"hitch changed trace");
            retries++;
        }
        int reads=0,writes=0;
        var record=new DepthRecord(true,()=>++reads,_=>writes++);
        Check(fall.SetStack(plan,true),"DEV mode");
        fall.Aim(-plan.CertifiedX+.08);window.Begin(plan);Observe();
        Check(fall.Release(),"DEV launch");
        record.Begin();
        Check(Trace(fall,5,window,record)==plan.LowestAuthoredFloor&&reads==0&&writes==0,"DEV record pollution");
        devRuns++;
    }

    static void Records()
    {
        int saved=0,writes=0;
        var pb=new DepthRecord(false,()=>saved,d=>{saved=d;writes++;});
        var sim=new Fall();
        void Run(UpperProfile p)
        {
            var t=Build(41,p);
            Check(sim.SetStack(t),"setup PB");
            sim.Aim(t.CertifiedX);pb.Begin();
            Check(sim.Release(),"launch PB");
            Trace(sim,.5,null,pb);
            Check(sim.StopFloor==t.LowestAuthoredFloor,"no arrival for PB");
        }
        Run(UpperProfile.Trial12);Check(saved==72000&&writes==1,"wrong 12-floor datum");
        Run(UpperProfile.Capacity108);Check(saved==648000&&writes==2&&pb.PreviousMm==72000,"PB across ring wrap");
        Run(UpperProfile.Trial12);Check(saved==648000&&writes==2&&!pb.Breaking&&!sim.IsOpen(100),"short replay erased PB");
    }

    static void Rerolls()
    {
        foreach(var profile in new[]{UpperProfile.Trial12,UpperProfile.Capacity108})
        for(uint i=0;i<16;i++)
        {
            var a=new UpperDeck(i,profile,available,true,true,true,true);
            var b=new UpperDeck(i,profile,available,true,true,true,true);
            var first=a.First(i);b.First(i);
            var recent=new Queue<ulong>();recent.Enqueue(first.RouteKey);
            ulong previous=first.SequenceKey;
            for(int n=0;n<16;n++)
            {
                var t=a.Next();
                Check(t.Fingerprint==b.Next().Fingerprint&&!recent.Contains(t.RouteKey)
                    &&t.SequenceKey!=previous,"repeated depth or shell order");
                recent.Enqueue(t.RouteKey);if(recent.Count>4)recent.Dequeue();
                previous=t.SequenceKey;
            }
        }
    }

    static void Benchmark(UpperProfile profile)
    {
        const int rounds=1000;
        var window=new UpperWindow();
        var fall=new Fall();
        var t=Build(19,profile);
        fall.SetStack(t);window.Begin(t);
        for(int i=0;i<1000;i++)
        {
            window.Sync(fall);
            window.TryRead(i%7,out _);
        }
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        int observed=0;
        for(int frame=0;frame<100000;frame++)
        {
            window.Sync(fall);
            for(int j=0;j<7;j++)if(window.TryRead(j,out var row))observed+=row.Storey;
        }
        long windowBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        Check(observed>0&&windowBytes==0,"view arithmetic allocated");
        var watch=new Stopwatch();
        bytes=GC.GetAllocatedBytesForCurrentThread();
        watch.Start();
        for(uint seed=0;seed<rounds;seed++)t=Build(seed,profile);
        watch.Stop();
        long result=GC.GetAllocatedBytesForCurrentThread()-bytes;
        Console.WriteLine($"{profile}: {rounds} data plans {watch.Elapsed.TotalMilliseconds/rounds*1000:F1} µs/plan, {result/rounds} B/plan; 100k view queries {windowBytes} B (no Unity views).");
        GC.KeepAlive(t);
    }

#if WAVE08_PICKUP
    static void CheckPickup()
    {
        int placed=0,actual=0,shortest=int.MaxValue,longest=0;
        var sim=new Fall();
        for(uint i=0;i<256;i++)
        {
            var tower=Build(unchecked(0x9e3779b9u*i),UpperProfile.Trial12);
            var pick=tower.Pickup;
            if(!pick.Enabled)continue;
            placed++;
            foreach(double x in new[]{pick.X-.199999,pick.X,pick.X+.199999})
            {
                Check(sim.SetStack(tower,false,true),"pickup bind");
                sim.Aim(x);Check(sim.Release(),"pickup release");
                bool armed=false;
                int n=0;
                while(sim.State==Fall.Phase.Falling&&n++<2000)
                {
                    if(!armed&&sim.OpenedCount==pick.UsefulSlab&&sim.CanArm)armed=sim.ArmCharge();
                    sim.Tick(1d/60);
                }
                int delta=sim.StopFloor-tower.PredictStopFloor(x);
                Check(sim.State==Fall.Phase.Stopped&&armed&&delta>0&&sim.StopFloor<tower.FloorCount,"pickup did not help");
                Check(sim.Events.Take(sim.Count).Count(h=>h.Boosted)==1&&sim.Events.Take(sim.Count).Any(
                    h=>h.Boosted&&!h.IsFixture&&h.Storey==pick.UsefulSlab&&h.Storey<tower.LowestAuthoredFloor),
                    "wrong pickup consumption");
                shortest=Math.Min(shortest,delta);longest=Math.Max(longest,delta);
                actual++;
            }
        }
        Check(placed==256&&actual==768&&shortest>=1&&longest<=3,"missing or oversized pickup gain");
        Console.WriteLine($"Wave08 optional pickup offered {placed}/256, {actual} beneficial casts, gains {shortest}..{longest} floors.");
    }
#endif

    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Assets(args.Length==0?"Game/Assets/DropIt/Art":args[0]);
        Rerolls();Records();
        var example=Build(41,UpperProfile.Trial12);
        Console.WriteLine("Trial12 seed 41: "+string.Join(" / ",Enumerable.Range(0,12).Select(i=>example[i].Shell)));
        Console.WriteLine("Stops from hanger (m), left to right: "+string.Join(", ",Enumerable.Range(0,5).Select(
            i=>Fall.Start+Fall.Spacing*example.PredictStopFloor(TowerStack.LaneX(i)))));
#if WAVE08_PICKUP
        CheckPickup();
#endif
        foreach(var profile in new[]{UpperProfile.Trial12,UpperProfile.Capacity108})
        {
            int before=probes;
            int samples=profile==UpperProfile.Trial12?256:32;
            for(int i=0;i<samples;i++)
            {
                uint key=i<4?new[]{0u,uint.MaxValue,0x80000000u,0x7fffffffu}[i]:
                    unchecked((uint)i*0x9e3779b9u);
                var plan=Build(key,profile);
                Inspect(plan,profile);
                Routes(plan);
                Streaming(plan);
            }
            Console.WriteLine($"{profile}: {samples} seeds, {probes-before} actual unassisted casts, exactly five stop depths per seed.");
            Benchmark(profile);
        }
        Check(sequences.Count>=40&&mediumRoutes.Count>150&&geometryProfiles.Count>150,"poor diversity");
        Console.WriteLine($"Trial12: {sequences.Count} shell orders, {mediumRoutes.Count} route keys, {geometryProfiles.Count} 5 cm depth profiles; grid stops (zero-indexed): {string.Join(" ",stops.Select(s=>$"{s.Key}:{s.Value}"))}");
        Console.WriteLine($"Protected corridor ±.429999 m, min energy margin {minMargin:F2}; 512 rerolls; {retries} retries; {devRuns} DEV runs; {contacts} contacts, {swaps} binds, peak {peakSlots} live; {checks} checks.");
    }
}

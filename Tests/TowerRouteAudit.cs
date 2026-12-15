using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DropIt;

// A headless audit against the actual generator and swept solver. Grid
// fingerprints encode where the player ends up, never seed IDs or decor.
internal static class TowerRouteAudit
{
    const int Grid=120; // 5 cm in the current -3..3 m range
    const double RobustWidth=.20;
    static int checks, sweeps, replays, devRuns, earlyBoundaries, longDryRuns;
    static double earlyMinimumMargin=double.PositiveInfinity;
    static int shortestDepth=int.MaxValue, longestDepth, minLength=int.MaxValue, maxLength;
    static TowerStack shortestTower,longestTower;
    static double tightestPass=double.PositiveInfinity;
    static uint tightestSeed;
    static string context="";
    static readonly HashSet<string> mapFingerprints=new();
    static readonly HashSet<string> mechanismFingerprints=new();
    static readonly HashSet<string> orderedShells=new();
    static readonly SortedDictionary<string,int> recipeHist=new();
    static readonly SortedDictionary<int,int> lengthHist=new();
    static readonly SortedDictionary<int,HashSet<string>> slabPatternsByFloor=new();
    static readonly SortedDictionary<int,HashSet<string>> fixturesByFloor=new();
    static readonly SortedDictionary<RoomShell,HashSet<string>> dressingByShell=new();
    static readonly SortedDictionary<int,int> finishHist=new();
    static readonly SortedDictionary<int,int> spreadHist=new();
    sealed record Sweep(string Fingerprint,string Mechanics,double DeepAim,double ShortAim);
    static void Inc<TKey>(SortedDictionary<TKey,int> dict,TKey key)
    {
        dict.TryGetValue(key,out int n);
        dict[key]=n+1;
    }
    static string Report<TKey>(SortedDictionary<TKey,int> dict)=>string.Join(" ",dict.Select(p=>$"{p.Key}:{p.Value}"));
    static void Put<TKey>(SortedDictionary<TKey,HashSet<string>> dict,TKey key,string value)
    {
        if(!dict.TryGetValue(key,out var set))dict[key]=set=new();
        set.Add(value);
    }

    static void Check(bool success,string error)
    {
        checks++;
        if(!success)throw new InvalidOperationException($"{error} [{context}]");
    }
    static void Near(double a,double b,string what)
        =>Check(double.IsFinite(a)&&double.IsFinite(b)&&Math.Abs(a-b)<1e-8,what);
    static double GridX(int i) => (2d*i/Grid-1)*Fall.AimLimit;

    static int Lowest(TowerStack layout)=>layout.FloorCount-1;
    static double Bottom(TowerStack layout)=>-Fall.Spacing*Lowest(layout);
    static uint Key(TowerStack layout)=>layout.Seed;

    static int Finish(Fall fall,double dt,DepthRecord record=null)
    {
        int count=0;
        while(fall.State==Fall.Phase.Falling&&count++<3000)
        {
            double before=fall.Bottom;
            fall.Tick(dt);
            Check(double.IsFinite(fall.Velocity)&&fall.Velocity>=0&&fall.Velocity<=Fall.Limit
                && fall.Bottom<=before+1e-8 && fall.Bottom>=Bottom(fall.Stack)-1e-8&&fall.X==fall.AimX,
                "unexpected motion, left authored tower or never stopped");
            record?.Sample(Fall.Start-fall.Bottom,fall.State==Fall.Phase.Stopped,dt);
        }
        Check(fall.State==Fall.Phase.Stopped&&fall.Count>0&&fall.Count<=fall.Events.Length,
            "no valid terminal state");
        var stop=fall.Events[fall.Count-1];
        Check(!stop.Open&&stop.Storey==fall.StopFloor,"terminal contact invalid");
        Check(!stop.IsFixture,"fixture unexpectedly stopped a drop");
        Near(fall.Bottom,-Fall.Spacing*fall.StopFloor,"wrong depth datum");
        return fall.StopFloor;
    }

    static void Launch(Fall fall,double x,bool retry=false)
    {
        if(!retry)fall.Aim(x);
        Check((retry?fall.Retry():fall.Release())&&fall.Count==0&&fall.OpenMask==0&&
            fall.AimX==x&&fall.X==x&&fall.Board==Fall.BoardPlacement.Off&&!fall.Bounced,
            "bad launch/dirty restart");
        Near(fall.Bottom,Fall.Start,"launch datum moved");
    }

    static Sweep Inspect(TowerStack plan,ulong available)
    {
        context=$"seed={Key(plan)}, asset mask={available}";
        int lowest=Lowest(plan);
        Check(lowest>=3,"expected a longer above-ground tower");
        var fall=new Fall();
        Check(fall.SetStack(plan),"can't set generated tower");
        Check(!fall.DeveloperMass&&fall.LowestAuthoredFloor==lowest,
            "wrong solver bounds or normal route contaminated by developer mode");
        CheckOpeners(plan,fall);
        Check(!fall.PlaceBoard(Fall.BoardPlacement.Left)&&!fall.PlaceBoard(Fall.BoardPlacement.Right),
            "prototype board unlocked in default");
        var stops=new int[Grid+1];
        var mechanics=new string[stops.Length];
        int longest=0, run=0, bestEnd=0, shallow=0;
        for(int i=0;i<stops.Length;i++)
        {
            Launch(fall,GridX(i));
            int terminal=Finish(fall,20);
            Check(terminal>=2&&terminal<=lowest,
                $"normal x={GridX(i):F4} didn't pass both opening slabs");
            Check(terminal==plan.PredictStopFloor(GridX(i)), "aim forecast and actual terminal floor differ");
            stops[i]=terminal;
            VerifySlabs(fall,terminal);
            mechanics[i]=PhysicsTrace(fall,plan);
            if(terminal<stops[shallow])shallow=i;
            if(terminal==lowest)
            {
                if(++run>longest){longest=run;bestEnd=i;}
            }
            else run=0;
            Inc(finishHist,terminal);
        }
        var result=stops.Distinct().Order().ToArray();
        Check(result.Length>=3,"fewer than three distinct normal endpoints");
        Check(result[^1]==lowest,"no normal aim reaches the final authored floor");
        double width=longest>0?GridX(bestEnd)-GridX(bestEnd-longest+1):0;
        Check(width+1e-8>=RobustWidth,
            $"deep route narrower than {RobustWidth:F2} m (only {width:F2} m sampled)");
        double witness=(GridX(bestEnd)+GridX(bestEnd-longest+1))/2;
        Check(Math.Abs(plan.CertifiedX)<=Fall.AimLimit,"certified aim unreachable");
        Launch(fall,plan.CertifiedX);
        Check(Finish(fall,20)==lowest,"certified aim doesn't reach the last slab");
        Check(Bottom(plan)==fall.Bottom,"certificate falls beyond the authored bottom");
        string fingerprint=string.Join(",",stops);
        string trace=string.Join(";",mechanics);
        string shellOrder=string.Join(",",Enumerable.Range(0,plan.FloorCount).Select(i=>plan[i].Shell));
        orderedShells.Add(shellOrder);
        Inc(recipeHist,plan.Recipe.ToString());
        Inc(lengthHist,plan.FloorCount);
        if(plan.FloorCount<minLength){minLength=plan.FloorCount; shortestTower=plan;}
        if(plan.FloorCount>maxLength){maxLength=plan.FloorCount; longestTower=plan;}
        InspectSeams(plan,available);
        mechanismFingerprints.Add(trace);
        mapFingerprints.Add(fingerprint);
        shortestDepth=Math.Min(shortestDepth,result[0]);
        longestDepth=Math.Max(longestDepth,result[^1]);
        if(width<tightestPass){tightestPass=width;tightestSeed=Key(plan);}
        Inc(spreadHist,result.Length);
        sweeps++;
        return new Sweep(fingerprint,trace,witness,GridX(shallow));
    }

    static void VerifySlabs(Fall fall,int stop)
    {
        Check(fall.OpenedCount==stop,"skipped, repeated or prematurely opened a slab");
        for(int i=0;i<fall.Stack.FloorCount;i++)
            Check(fall.IsOpen(i)==(i<stop),$"slab {i} has wrong aperture state");
        Check(!fall.IsOpen(-1)&&!fall.IsOpen(fall.Stack.FloorCount),"floor outside authored bounds");
    }

    // Independent contact-based signature: even when two drops stop at the
    // same floor, did they actually encounter a fixture, hit a reinforced
    // patch or break a weak segment? Asset names/IDs are excluded.
    static string PhysicsTrace(Fall sim,TowerStack plan)
    {
        int nextFloor=0;
        var trace=new System.Text.StringBuilder(4*sim.Count);
        for(int i=0;i<sim.Count;i++)
        {
            var hit=sim.Events[i];
            Check(!hit.Bypassed&&hit.Storey==nextFloor&&hit.Open==(i<sim.Count-1),
                "normal route contact order, a fictitious bypass or a duplicate floor");
            if(hit.IsFixture)trace.Append("f");
            else
            {
                Near(hit.Resistance,plan[nextFloor].Resistance(hit.X),"solver doesn't reflect tile plan");
                trace.Append(plan[nextFloor].AtSeam(hit.X)?'s':'b');
                nextFloor++;
            }
        }
        Check(nextFloor==sim.StopFloor+1,"not exactly one contact per visited slab");
        return trace.ToString();
    }

    // Rigorous lower bound independent of x. Even a hypothetical train of
    // maximum resistances (all fixtures hit, thickest possible slabs) must
    // break both opening slabs without a bypass. Then drive the actual
    // solver at every fixture/structure boundary and interval midpoint.
    static void CheckOpeners(TowerStack plan,Fall sim)
    {
        double energy=0,y=Fall.Start;
        var edges=new SortedSet<double>{-Fall.AimLimit,Fall.AimLimit};
        void Include(double x)
        {
            foreach(var dx in new[]{-1e-6,0d,1e-6})
                if(Math.Abs(x+dx)<=Fall.AimLimit)edges.Add(x+dx);
        }
        for(int i=0;i<2;i++)
        {
            var f=plan[i];
            double slabY=-Fall.Spacing*i;
            if(f.Fixture!=FloorFixture.None)
            {
                double fixtureY=slabY+Fall.Desk;
                energy=Math.Min(.5*Fall.Limit*Fall.Limit,energy+Fall.G*(y-fixtureY));
                Check(energy>=f.FixtureResistance,$"fixture blocks the opening at storey {i}");
                energy-=f.FixtureResistance;
                y=fixtureY;
                double reach=f.Fixture==FloorFixture.Conference||f.Fixture==FloorFixture.Bistro?1.95:Fall.Edge;
                Include(f.FixtureX-reach);
                Include(f.FixtureX+reach);
            }
            energy=Math.Min(.5*Fall.Limit*Fall.Limit,energy+Fall.G*(y-slabY));
            double thickest=Math.Max(f.Strong+(f.Supported?12:0),f.WeakMask!=0?f.Weak:0);
            energy-=thickest;
            earlyMinimumMargin=Math.Min(earlyMinimumMargin,energy);
            Check(energy>=0,$"opening slab {i+1} may block normal play (worst-case margin {energy:F2})");
            y=slabY;
            if(f.Supported){Include(f.SupportX-.57);Include(f.SupportX+.57);}
            for(int lane=0;lane<TowerStack.Lanes;lane++)
                if(f.HasWeakLane(lane))
                {
                    Include(TowerStack.LaneX(lane)-TowerStack.SeamHalfWidth);
                    Include(TowerStack.LaneX(lane)+TowerStack.SeamHalfWidth);
                }
        }
        double? prior=null;
        foreach(double x in edges)
        {
            Probe(x);
            if(prior.HasValue)Probe((prior.Value+x)/2);
            prior=x;
        }
        void Probe(double x)
        {
            Launch(sim,x);
            Finish(sim,20);
            int found=0;
            for(int i=0;i<sim.Count;i++)
            {
                var hit=sim.Events[i];
                if(hit.Storey>1)break;
                if(hit.IsFixture)continue;
                Check(hit.Open&&!hit.Bypassed&&hit.Energy+1e-8>=hit.Resistance,
                    $"opening slab {hit.Storey+1} is not a real break at x={x:R}");
                found++;
            }
            Check(found==2,"opening path skipped a slab");
            earlyBoundaries++;
        }
    }

    static void InspectSeams(TowerStack plan,ulong available)
    {
        for(int floor=0;floor<plan.FloorCount;floor++)
        {
            var module=plan[floor];
            var style=plan.Dressing(floor);
            Put(dressingByShell,module.Shell,$"{style.SlotA}/{style.SlotB}");
            Check(TowerStack.Has(available,module.Shell),$"uses missing shell {module.Shell}");
            Check(module.WeakMask==0||module.Weak<module.Strong,
                $"false weak marker at storey {floor}: weak {module.Weak} vs strong {module.Strong}");
            if(floor==Lowest(plan))Check(module.Material==FloorMaterial.Terminal&&
                module.WeakMask==0&&module.Strong>.5*Fall.Limit*Fall.Limit,"unsafe terminal floor");
            string signature="";
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                double x=TowerStack.LaneX(lane);
                bool marked=(module.WeakMask&(1<<lane))!=0;
                Check(Math.Abs(x)<=Fall.AimLimit&&marked==module.AtSeam(x)&&(!marked||module.Resistance(x)<module.Strong),
                    $"floor {floor} badge lane {lane} mismatches real seam");
                foreach(double off in new[]{-RobustWidth/2,RobustWidth/2})
                    Check(!marked||Math.Abs(x+off)<=Fall.AimLimit&&module.AtSeam(x+off),
                        $"floor {floor} badge lane {lane} cannot be aimed at");
                signature+=module.Resistance(x).ToString("R")+" ";
            }
            Put(slabPatternsByFloor,floor,signature);
            Put(fixturesByFloor,floor,module.Fixture.ToString());
        }
    }

    static void CheckReplays(TowerStack layout,Sweep route,ulong available)
    {
        foreach(double x in new[]{route.ShortAim,route.DeepAim})
        foreach(bool freeze in new[]{true,false})
        {
            context=$"seed={Key(layout)}, x={x:F4}, pause={freeze}";
            var fall=new Fall{HitPause=freeze};
            var reference=new Fall{HitPause=freeze};
            var fromKey=TowerStack.FromSeed(Key(layout),available);
            Check(fall.SetStack(layout)&&reference.SetStack(fromKey),
                "restore layout by key");
            for(int i=0;i<layout.FloorCount;i++)
            {
                var a=layout.Dressing(i);
                var b=fromKey.Dressing(i);
                Check(a.SlotA==b.SlotA&&a.SlotB==b.SlotB,"same key didn't restore dressing slots");
            }
            Launch(fall,x);
            int floor=Finish(fall,1d/30);
            int n=fall.Count;
            var trace=(Fall.Impact[])fall.Events.Clone();
            Launch(reference,x);
            Compare(reference,1d/144);
            Launch(fall,x,retry:true);
            Check(!fall.SetStack(TowerStack.FromSeed(unchecked(Key(layout)+1),available),true),"in-flight layout/DEV change");
            Compare(fall,1.4);
            replays+=3;
            void Compare(Fall sim,double step)
            {
                Check(Finish(sim,step)==floor&&sim.Count==n,
                    "same key/aim stopped differently");
                VerifySlabs(sim,floor);
                for(int i=0;i<n;i++)
                {
                    var a=trace[i];
                    var b=sim.Events[i];
                    Check(a.Floor==b.Floor&&a.Storey==b.Storey&&a.IsFixture==b.IsFixture&&a.Open==b.Open&&a.Bypassed==b.Bypassed,
                        "same key/aim changed contact order");
                    Near(a.X,b.X,"impact x changed");
                    Near(a.Time,b.Time,"impact time changed");
                    Near(a.Speed,b.Speed,"impact speed changed");
                    Near(a.Resistance,b.Resistance,"resistance changed");
                }
            }
        }
    }

    static void CheckDevAndRecord(TowerStack layout,Sweep route,ulong available)
    {
        context=$"seed={Key(layout)}, depth and DEV";
        int store=0, reads=0, writes=0, notices=0;
        int Read(){reads++;return store;}
        void Save(int d){writes++;store=d;}
        var fall=new Fall();
        var record=new DepthRecord(false,Read,Save);
        Check(fall.SetStack(layout),"can't arm normal tower");
        Launch(fall,route.ShortAim);
        record.Begin();
        int shortFloor=Finish(fall,1d/60,record);
        int shortMm=store;
        Check(writes==1 && shortMm>0 && !record.Breaking,"first finished run not recorded exactly once");
        var dev=new DepthRecord(true,Read,Save);
        Check(fall.SetStack(layout,true),"can't arm dev tower");
        foreach(double x in new[]{-Fall.AimLimit,route.ShortAim,route.DeepAim,Fall.AimLimit})
        {
            dev.Begin();
            Launch(fall,x);
            Check(Finish(fall,1d/60,dev)==Lowest(layout) && fall.StopFloor>shortFloor &&
                fall.Velocity==0 && !fall.Events[fall.Count-1].Bypassed,
                "DEV stopped early/overshot the authored level");
            VerifySlabs(fall,Lowest(layout));
            for(int i=0;i<fall.Count-1;i++)
            {
                var hit=fall.Events[i];
                Check(hit.Open&&hit.Bypassed&&hit.Left==hit.Energy&&hit.Speed<=Fall.Limit,
                    "DEV resistance injected speed or closed a required route");
            }
            Check(dev.BestMm==0 && !dev.Breaking && dev.ToastAlpha==0 && dev.LineAlpha==0 &&
                store==shortMm && reads==1 && writes==1,"DEV touched normal record");
            devRuns++;
        }
        record.Cancel();
        Check(fall.SetStack(TowerStack.FromSeed(Key(layout),available)),"can't reroll/reset");
        Launch(fall,route.DeepAim);
        record.Begin();
        for(int i=0;i<3600&&fall.State==Fall.Phase.Falling;i++)
        {
            fall.Tick(1d/144);
            bool falling=fall.State==Fall.Phase.Falling;
            if(falling)Check(store==shortMm,"premature record write");
            bool breaking=record.Breaking;
            record.Sample(Fall.Start-fall.Bottom,!falling,1d/144);
            if(!breaking&&record.Breaking)notices++;
        }
        Check(fall.State==Fall.Phase.Stopped && record.PreviousMm==shortMm && notices==1 &&
            record.BestMm>shortMm && writes==2 && store==record.BestMm,"deep normal run didn't finalize once");
        record.Cancel();
        Check(fall.SetStack(layout),"can't reset for equal-depth trial");
        var reload=new DepthRecord(false,Read,Save);
        reload.Begin();
        Launch(fall,route.DeepAim);
        Finish(fall,20,reload);
        Check(!reload.Breaking && writes==2 && reads==2, "faux record on equal-depth trial");
    }

    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        // Independent random generator edge keys, which don't rely on
        // TowerDeck to select a convenient subset of authored templates.
        var keys=new HashSet<uint>(Enumerable.Range(0,128).Select(x=>(uint)x));
        var entropy=new Random(489730);
        for(int i=0;i<128;i++)keys.Add((uint)entropy.NextInt64(0,1L+uint.MaxValue));
        keys.UnionWith(new[]{uint.MaxValue,uint.MaxValue-1,0x80000000u,0x7fffffffu});
        int decks=0, repeated=0,duplicateDepth=0;
        ulong basic=TowerStack.ShellBit(RoomShell.Executive)|TowerStack.ShellBit(RoomShell.Office);
        ulong missingTwin=TowerStack.AllShells&~TowerStack.ShellBit(RoomShell.HotelTwin);
        foreach (ulong available in new[]{TowerStack.AllShells,basic,missingTwin})
        {
            foreach(uint key in available==TowerStack.AllShells?keys:keys.Take(64))
            {
                context=$"seed={key}, asset mask={available}";
                var layout=TowerStack.FromSeed(key,available);
                var view=Inspect(layout,available);
                CheckReplays(layout,view,available);
                CheckDevAndRecord(layout,view,available);
            }
            int rerolls=available==TowerStack.AllShells?32:8;
            for(uint i=0;i<rerolls;i++)
            {
                var seed=unchecked(0x9E3779B9u*i);
                var first=new StackDeck(seed,available);
                var replay=new StackDeck(seed,available);
                string priorMechanics=null;
                var recentDepth=new Queue<string>();
                for(int attempt=0;attempt<12;attempt++)
                {
                    context=$"entropy={seed}, reroll={attempt}, asset mask={available}";
                    var a=first.Next();
                    var b=replay.Next();
                    uint key=Key(a);
                    Check(key==Key(b)&&a.Fingerprint==b.Fingerprint,"same entropy not deterministic");
                    var explicitKey=new StackDeck(seed,available).First(key);
                    Check(a.Fingerprint==explicitKey.Fingerprint && a.SequenceKey==explicitKey.SequenceKey,
                        "reroll key cannot replay");
                    var watch=Inspect(a,available);
                    if(watch.Mechanics==priorMechanics)
                    {
                        repeated++;
                        if(repeated<=5)
                            Console.WriteLine($"DUPLICATE PLAY PROFILE entropy={seed} reroll={attempt} key={key}");
                    }
                    if(recentDepth.Contains(watch.Fingerprint))duplicateDepth++;
                    recentDepth.Enqueue(watch.Fingerprint);
                    if(recentDepth.Count>4)recentDepth.Dequeue();
                    priorMechanics=watch.Mechanics;
                    decks++;
                }
            }
        }
        CheckAcrossLength();
        CheckLongStorage();
        Console.WriteLine($"DROPIT ROUTE AUDIT towers={sweeps} aims={sweeps*(Grid+2)} replay={replays} dev={devRuns} profiles={mapFingerprints.Count} mechanics={mechanismFingerprints.Count} rerolls={decks} adjacentRepeat={repeated} recentDepthRepeat={duplicateDepth} checks={checks}");
        Console.WriteLine($"Terminal floor hit counts: {Report(finishHist)}");
        Console.WriteLine($"Distinct depths per tower: {Report(spreadHist)}");
        Console.WriteLine($"Opening slabs clear without DEV: {earlyBoundaries} boundary/interval probes, worst-case margin {earlyMinimumMargin:F2}");
        Console.WriteLine($"Tower lengths: {Report(lengthHist)}; recipes: {Report(recipeHist)}; shell stacks: {orderedShells.Count}");
        Console.WriteLine($"Dressing slot pairs per shell: {string.Join(" ",dressingByShell.Select(p=>$"{p.Key}:{p.Value.Count}"))}");
        Console.WriteLine($"Long-stack dry run: {longDryRuns} fall/retry traces at 104/121 test floors (data/physics, no extra playable rooms)");
        Console.WriteLine($"Slab contact patterns: {string.Join(" ",slabPatternsByFloor.Select(p=>$"{p.Key}:{p.Value.Count}"))}");
        Console.WriteLine($"Fixture types per floor: {string.Join(" ",fixturesByFloor.Select(p=>$"{p.Key}:{p.Value.Count}"))}");
        Console.WriteLine($"Span floors={shortestDepth}..{longestDepth}; narrowest full-depth corridor >= {tightestPass:F2} m (key {tightestSeed})");
        context="across all audited layouts";
        Check(repeated==0&&duplicateDepth==0,"reroll repeats a recent depth profile despite changing seed");
        Check(orderedShells.Count>=2&&recipeHist.Count>=2,"coherent stacks not distinguishable across seeds");
        Check(mapFingerprints.Count>5,"not more genuine depth profiles than Wave 0.6");
        Check(slabPatternsByFloor.Count(p=>p.Key>=2&&p.Value.Count>1)>1,"not enough floors with real choices");
        Check(dressingByShell.Count(p=>p.Value.Count>=3)>1,"no independent dressing variety within shells");
    }

    // Scale contract only: assemble synthetic descriptions, not renderable
    // art or a default bespoke campaign. Gates are placed across old 32-bit
    // and 64-bit boundaries, then floor 100+. Check pointwise state on both
    // sides and clear reuse, not a truncated legacy mask.
    static void CheckLongStorage()
    {
        foreach(int length in new[]{104,121})
        {
            context=$"dry-run {length} slab descriptions";
            var plan=TowerStack.FromSeed((uint)length);
            var floors=new FloorModule[length];
            floors[0]=plan[0];
            floors[1]=plan[1];
            for(int f=2;f<length;f++)
            {
                var shell=plan[2+(f-2)%(plan.FloorCount-2)].Shell;
                bool last=f==length-1;
                int weak=f==3?0b01110:f==34?0b01100:f==65?0b01000:0;
                var material=last?FloorMaterial.Terminal:weak==0?FloorMaterial.Plaster:FloorMaterial.Braced;
                floors[f]=new FloorModule(shell,FloorRole.Workplace,material,FloorFixture.None,
                    0,0,last?38:weak==0?12:35,10,weak,-1);
            }
            var tower=TowerStack.ComposeForDryRun((uint)length,TowerRecipe.OfficeLed,floors,TowerStack.LaneX(3));
            floors[34]=default; // inputs may be reused without changing the stack
            var fall=new Fall();
            Check(fall.SetStack(tower),"large stack rejected");
            foreach(bool dev in new[]{false,true})
            foreach(var route in new[]{(lane:0,finish:3),(lane:1,finish:34),(lane:2,finish:65),(lane:3,finish:length-1)})
            {
                int stop=dev?length-1:route.finish;
                double x=TowerStack.LaneX(route.lane);
                Check(fall.SetStack(tower,dev),"large stack missing");
                Launch(fall,x);
                Check(Finish(fall,6)==stop,"large stack produced aliased floor labels");
                VerifySlabs(fall,stop);
                Launch(fall,x,retry:true);
                Check(Finish(fall,1d/15)==stop,"large stack retry can't reach same floor");
                VerifySlabs(fall,stop);
                longDryRuns+=2;
            }
            Check(fall.SetStack(plan)&&fall.OpenedCount==0&&!fall.IsOpen(32)&&!fall.IsOpen(100),
                "reusing a short tower retained old opened slabs");
            Launch(fall,plan.CertifiedX);
            Check(Finish(fall,20)==Lowest(plan),"restoring short tower damaged valid routes");
            VerifySlabs(fall,Lowest(plan));
            longDryRuns++;
        }
    }

    static void CheckAcrossLength()
    {
        if(minLength==maxLength)return;
        var fall=new Fall();
        var record=new DepthRecord();
        context=$"PB tower change {longestTower.FloorCount} → {shortestTower.FloorCount}";
        Check(fall.SetStack(longestTower),"can't load long run");
        Launch(fall,longestTower.CertifiedX);
        record.Begin();
        Check(Finish(fall,20,record)==Lowest(longestTower),"full depth long run");
        int best=record.BestMm;
        record.Cancel();
        Check(fall.SetStack(shortestTower),"can't load short run");
        Launch(fall,shortestTower.CertifiedX);
        record.Begin();
        Check(Finish(fall,20,record)==Lowest(shortestTower),"full depth short run");
        Check(record.BestMm==best&&record.PreviousMm==best&&!record.Breaking&&record.ToastAlpha==0,
            "reroll to short tower overwrote or falsely announced record");
    }
}

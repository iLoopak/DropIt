using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class CampaignSpineAudit
{
    const ulong Rooms=3839;
    static int checks,casts,terminations;
    static void Check(bool yes,string issue)
    {checks++;if(!yes)throw new InvalidOperationException(issue);}
    static TowerStack Forge(uint seed)=>CampaignComposer.Build(seed,Rooms,true,true,true,true);
    static ulong Result(Fall f)
    {
        ulong h=0x5eed64666c34dbb7UL;
        for(int i=0;i<f.Count;i++)
        {
            var a=f.Events[i];
            h=unchecked((h^(ulong)BitConverter.DoubleToInt64Bits(a.Time))*1099511628211);
            h=unchecked((h^(ulong)BitConverter.DoubleToInt64Bits(a.X))*1099511628211);
            h=unchecked((h^(ulong)BitConverter.DoubleToInt64Bits(a.Energy))*1099511628211);
            h=unchecked((h^(ulong)BitConverter.DoubleToInt64Bits(a.Resistance))*1099511628211);
            h=unchecked((h^(uint)(a.Storey*16+(a.Open?1:0)+(a.IsFixture?2:0)+(a.Bypassed?4:0)+(a.IsCoreTarget?8:0)))*1099511628211);
        }
        return h;
    }
    static (double depth,ulong trace,int progress,int rooms,double elapsed) Cast(TowerStack tower,double aim,int hz=120,
        bool dev=false,bool proof=false,bool retry=false,Fall f=null,CampaignRun ledger=null)
    {
        f??=new Fall();
        ledger??=new CampaignRun();
        if(retry)Check(f.Retry()&&f.AimX==aim,"retry changed seed or X");
        else
        {
            Check(f.SetStack(tower,developerMass:dev,allowPickup:false),"new map refused");
            f.Aim(aim);
            Check(f.Release(),"valid release from rooftop");
        }
        var plan=tower.Campaign;
        var stream=new UpperWindow(true);
        var wallet=new EconomyFlow(new MemoryEconomyStore(),EconomyPricing.Mixed24BandsV3);
        wallet.Begin(f);
        Check(f.Depth==0&&f.Velocity==0&&f.OpenedCount==0&&f.Count==0&&f.Charge==Fall.ChargePhase.Off,
              "launch/retry teleported or kept previous state");
        bool alreadyCompleted=ledger.Milestones.Completed;
        ledger.Begin(f,proof);
        stream.Begin(tower);
        int stock=0,frames=0,phases=0,clearFrames=0;
        bool prematureCore=false;
        double dt=1d/hz;
        int budget=(int)Math.Ceiling((40+f.MaxDepth*.35)*hz);
        while(f.State==Fall.Phase.Falling&&frames++<budget)
        {
            f.Tick(dt);
            ledger.Observe(f);
            if(plan.DetachedCore&&f.IsOpen(plan.CoreCeiling)&&f.State==Fall.Phase.Falling)
            {
                clearFrames++;
                prematureCore|=ledger.AtCore||ledger.Milestones.Completed&&!alreadyCompleted||f.Bottom>Fall.SlabY(plan.CoreCeiling)||
                    f.Bottom<plan.SurfaceY(plan.Core,aim);
            }
            stream.Sync(f);
            var (low,high)=UpperWindow.StreamRange(stream.Cursor,plan.Count);
            Check(low==stream.First&&high==stream.Last&&stream.Active<=7,"nonconstant physical window");
            Check(f.X==aim&&f.Velocity>=0&&f.Velocity<=Fall.Limit&&!f.Bounced,"helped or exceeded legal motion");
            stock=Math.Max(stock,stream.Active);
            Check(!ledger.AtCore||f.State==Fall.Phase.Stopped&&f.StopFloor==plan.Core,"claimed before real contact");
        }
        Check(f.State==Fall.Phase.Stopped&&f.StopFloor>=2&&f.Count>0,"invalid missing physical end");
        var end=f.Events[f.Count-1];
        bool atCore=f.StopFloor==plan.Core;
        bool have=ledger.TakeCore(out var hit);
        Check(ledger.AtCore==atCore&&have==atCore&&!ledger.TakeCore(out _),
              "core outcome ignored actual stop or replayed");
        ledger.Observe(f);
        Check(!ledger.TakeCore(out _)&&!end.Open&&!end.Bypassed&&f.StopFloor==end.Storey,
              "duplicate, fake or skipped terminal");
        if(atCore)
        {
            terminations++;
            Check(hit.Storey==plan.Core&&hit.Seed==tower.Seed&&hit.X==aim&&
                hit.DepthMetres==Fall.DepthAt(plan.SurfaceY(plan.Core,aim))&&hit.DepthMetres<=f.MaxDepth&&
                hit.DebugOrProof==(dev||proof)&&!end.IsFixture&&f.OpenedCount==plan.Count-1&&!f.IsOpen(plan.Core)&&
                f.Bottom==plan.SurfaceY(plan.Core,aim)&&end.IsCoreTarget==plan.DetachedCore,
                "core was ordinary depth flag rather than an actual closed swept contact");
            if(plan.DetachedCore)
            {
                var cap=f.Events[f.Count-2];
                Check(!prematureCore&&clearFrames>=hz*.43&&cap.Open&&cap.Storey==plan.CoreCeiling&&
                    f.IsOpen(plan.CoreCeiling)&&!cap.IsCoreTarget&&!cap.IsFixture&&end.Time-cap.Time>=.46&&
                    end.Time-cap.Time<=1.20&&Fall.SlabY(plan.CoreCeiling)-f.Bottom>3.9,
                    "no visible real fall between breaking the last slab and touching the round core");
            }
            for(int i=0;i<plan.Core;i++)Check(f.IsOpen(i),"hole in achieved physical course");
        }
        for(int i=0;i<=(int)CampaignPhase.Core;i++)
            if(ledger.Milestones.HasReached((CampaignPhase)i))phases++;
        if(!retry)
        {
            Check(ledger.Milestones.Completed==(!proof&&!dev&&atCore)&&
                ledger.Milestones.HasReached(CampaignPhase.Ground)==(!proof&&!dev&&f.IsOpen(plan.Ground))&&
                ledger.Milestones.PreCore==(!proof&&!dev&&f.IsOpen(plan.PreCore)),
                "ground/precore/completion was inferred from visual or debug depth");
            Check((dev||proof||!atCore)||phases==10,"organic endpoint did not visit every major phase");
        }
        if(dev||proof)Check(phases==0,"debug/proof awarded milestone");
        Check(wallet.Finish(f)==EconomyFinish.None&&wallet.Profile.Balance==0&&wallet.Profile.Receipt.Attempt==0,
              "campaign fell into a paid pilot");
        casts++;
        return(f.Depth,Result(f),phases,stock,frames*dt);
    }
    static TowerStack Whole(uint seed)=>CampaignFull.Build(seed,Rooms,true,true,true,true);
    static void FullAudit()
    {
        var full=Whole(CampaignComposer.StarterSeed);
        var plan=full.Campaign;
        Check(full.FloorCount==382&&plan.Ground==150&&plan.CoreCeiling==380&&plan.Core==381&&
            plan.SurfaceY(plan.Core,3)<plan.SurfaceY(plan.Core,0)&&
            plan.At(CampaignPhase.Plant).Last==222,"whole 381-slab course plus one round core changed");
        // Ground has its own real index after the tower. Nonfinite space
        // can't be treated as one of the ten actual bands.
        for(int i=0;i<plan.Count;i++)
        {
            var a=plan.Sample(Fall.SlabY(i)+3);
            Check(a.Active==plan.PhaseAt(i)&&a.Next==a.Active,"full-length physical phase offset");
        }
        var warm=new int[UpperPoolDemand.Kinds];
        var warmFixtures=new int[UpperPoolDemand.Fixtures];
        var accumulated=new int[UpperPoolDemand.Kinds];
        var accumulatedFixtures=new int[UpperPoolDemand.Fixtures];
        var keyboard=new CampaignDeck(40365521,Whole);
        keyboard.First(full.Seed);
        var seen=new HashSet<ulong>{full.Fingerprint};
        var routes=new Queue<ulong>();
        routes.Enqueue(full.RouteKey);
        for(int i=0;i<384;i++)
        {
            var item=keyboard.Next();
            Check(seen.Add(item.Fingerprint)&&!routes.Contains(item.RouteKey),"duplicate physical production layout");
            if(routes.Count>=4)routes.Dequeue();
            routes.Enqueue(item.RouteKey);
            UpperPoolDemand.Read(item,warm,warmFixtures);
            for(int j=0;j<warm.Length;j++)accumulated[j]=Math.Max(accumulated[j],warm[j]);
            for(int j=0;j<warmFixtures.Length;j++)accumulatedFixtures[j]=Math.Max(accumulatedFixtures[j],warmFixtures[j]);
            UpperPoolDemand.Validate(accumulated,accumulatedFixtures);
        }
        int castsAtStart=casts, h0=checks, peak=0, fullCores=0,stops=0;
        var regular=(depth:0d,seconds:0d);
        for(uint i=0;i<32;i++)
        {
            var t=i==0?full:Whole(unchecked(0x129faf3du+2654435761u*i));
            var map=t.Campaign;
            var ends=new HashSet<int>();
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                double x=TowerStack.LaneX(lane);
                int expect=t.PredictStopFloor(x);
                var actual=Cast(t,x,hz:20);
                Check(actual.depth==Fall.DepthAt(t.SurfaceY(expect,x))||Math.Abs(actual.depth-
                    Fall.DepthAt(Fall.SlabY(expect)+Fall.Desk))<1e-8,"whole route differs from real contact");
                if(expect==map.Core)fullCores++;
                else stops++;
                peak=Math.Max(peak,actual.rooms);
                ends.Add(expect);
            }
            Check(ends.Count>=5&&ends.Count(n=>n<map.Ground)==2&&ends.Contains(map.Core),
                "full template accidentally collapsed its actual routes");
            var settled=new Fall();var memory=new CampaignRun();
            var a=Cast(t,t.CertifiedX,30,f:settled,ledger:memory);
            var b=Cast(t,t.CertifiedX,60,retry:true,f:settled,ledger:memory);
            Check(a.depth==Fall.DepthAt(t.SurfaceY(map.Core,t.CertifiedX))&&a.trace==b.trace&&a.progress==10&&peak==7,
                "whole normal and Retry do not finish actual complete route");
            Cast(t,t.CertifiedX-.20,hz:20);Cast(t,t.CertifiedX+.20,hz:20);
            Check(Cast(t,0,20,dev:true).depth==Fall.DepthAt(t.SurfaceY(map.Core,0))&&
                Cast(t,t.CertifiedX,20,dev:true).depth==a.depth,"debug did not contact the same core surface at the same X");
            if(i==0)
            {
                var actualproof=Cast(t,t.CertifiedX,60,proof:true);
                Check(actualproof.trace==a.trace&&actualproof.progress==0,"whole proof awarded progression");
                var noHold=new Fall { HitPause=false };
                var withoutPause=Cast(t,t.CertifiedX,60,f:noHold);
                Check(withoutPause.trace==a.trace&&withoutPause.depth==a.depth&&withoutPause.elapsed<a.elapsed,
                    "turning off a presentation hold changed the physical target/path");
                regular=(a.depth,a.elapsed);
                var cap=settled.Events[settled.Count-2];var sphere=settled.Events[settled.Count-1];
                Console.WriteLine($"Starter two real contacts: cap {cap.Storey} opened, target {sphere.Storey} stopped; "+
                    $"space {Fall.SlabY(cap.Storey)-settled.Bottom:F3}m, physical air {sphere.Time-cap.Time:F3}s, +{CampaignCoreShape.CapHold:F2}s visible pause if enabled.");
            }
        }
        Console.WriteLine($"PASS full {plan.Core} breakable slabs + curved target (ground {plan.Ground}, cap {plan.CoreCeiling}, target {plan.Core}); "+
            $"32 whole seeds, {casts-castsAtStart} actual swept falls, {checks-h0} checks, {fullCores} normal lane core vs {stops} genuine other stops; "+
            $"384 additional deck rerolls; live cap {peak}/7; cumulative warm stock {accumulated.Sum()} upper rooms/{accumulatedFixtures.Sum()} fixtures.");
        Console.WriteLine($"Natural starter seed {full.Seed} X={full.CertifiedX:F2}, {regular.depth:F0}m from roof in {regular.seconds:F2}s modeled physics + stock hold "+
            "(not total playing time, no new prices). Real Ground/Catch separation and immutable debug/Retry.");
    }
    static void Main()
    {
        var starter=Forge(CampaignComposer.StarterSeed);
        var first=starter.Campaign;
        Check(first.Ground==23&&first.Core==starter.LowestAuthoredFloor&&first.Count>24,"not an end-to-end course");
        Check(first.Sample(Fall.SlabY(first.Ground)).Active==CampaignPhase.Ground&&
              first.Sample(Fall.SlabY(first.Ground)).Next==CampaignPhase.Garage&&
              first.Sample(Fall.SlabY(first.Ground)).Blend==.5f,"world ground is not an art boundary");
        Check(first.Sample(double.PositiveInfinity).Active==CampaignPhase.Tower,"nonfinite invalid camera");
        for(int i=0;i<first.Count;i++)
        {
            var sample=first.Sample(Fall.SlabY(i)+3);
            Check(sample.Active==first.PhaseAt(i)&&sample.Next==sample.Active,"physical band and art differ");
        }
        var deck=new CampaignDeck(8233551,Forge);deck.First(starter.Seed);
        var last4=new Queue<ulong>();last4.Enqueue(starter.RouteKey);
        for(int i=0;i<512;i++)
        {
            var cur=deck.Next();
            Check(!last4.Contains(cur.RouteKey),"visually rerolled the same contacts");
            if(last4.Count>=4)last4.Dequeue();last4.Enqueue(cur.RouteKey);
        }

        // Cold baseline follows original tier order, calendar apps and saves
        // never involved. Same fixed world after ordinary vs debug entry.
        var old24=UpperTower.Compose(41,UpperProfile.Mixed24,Rooms,true,true,true,true);
        Check(old24.Campaign==null&&old24.FloorCount==24&&old24.LowestAuthoredFloor==23&&
              old24.PredictStopFloor(0)==2&&UpperTower.IsMixed(old24)&&!UpperTower.IsMixed(starter),
              "overlaid current flagship pilot with campaign");
        int above=0,garage=0,deep=0,normal=0,maxActive=0;
        double normalSeconds=0,devSeconds=0;
        for(uint i=0;i<384;i++)
        {
            uint seed=i==0?starter.Seed:unchecked(0xaa2bb13fu+i*2654435761u);
            var t=Forge(seed);var plan=t.Campaign;
            var another=Forge(seed);
            Check(t.Fingerprint==another.Fingerprint&&t.RouteKey==another.RouteKey,
                  "mix is not repeatable under the same seed");
            var purposes=new HashSet<int>();
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                double x=TowerStack.LaneX(lane);
                int expect=t.PredictStopFloor(x);
                var actual=Cast(t,x);
                Check(actual.depth==Fall.DepthAt(Fall.SlabY(expect))||Math.Abs(actual.depth-
                    Fall.DepthAt(Fall.SlabY(expect)+Fall.Desk))<1e-8,"math and physical sweep differ");
                purposes.Add(expect);
                if(expect<plan.Ground)above++;
                else if(expect<=plan.At(CampaignPhase.Plant).Last)garage++;
                else if(expect<plan.Core)deep++;
                else normal++;
                maxActive=Math.Max(maxActive,actual.rooms);
            }
            Check(purposes.Count>=5&&purposes.Count(n=>n<plan.Ground)==2&&purposes.Contains(plan.Core),
                "course has no real routing decisions above and below ground");
            double through=t.CertifiedX;
            var f=new Fall();var m=new CampaignRun();
            var a=Cast(t,through,60,f:f,ledger:m);
            var b=Cast(t,through,144,retry:true,f:f,ledger:m);
            Check(a.trace==b.trace&&a.depth==b.depth&&b.progress==10,"retry lost course or reached history");
            Cast(t,through+.18,30);
            Cast(t,through-.18,20);
            var debug=Cast(t,0,20,dev:true);
            Check(debug.depth==a.depth&&debug.progress==0,"debug ended in a false lower room");
            if(i==0)
            {
                var provisional=Cast(t,through,120,proof:true);
                Check(provisional.trace==a.trace&&provisional.progress==0,"isolated proof created game progression");
                normalSeconds=a.elapsed;devSeconds=debug.elapsed;
            }
        }
        Console.WriteLine($"PASS 384 true campaign seeds; {casts} complete actual falls, {checks} assertions, "+
            $"lane outcomes upper={above} plant={garage} deep={deep} core={normal}, actual terminal stops={terminations}, live={maxActive}/7.");
        Console.WriteLine($"Starter seed={starter.Seed} fixed natural X={starter.CertifiedX:F2}, {first.Count} real slabs, "+
           $"Ground rank {first.Ground} / {Fall.DepthAt(Fall.SlabY(first.Ground)):F0}m, Core rank {first.Core} / "+
           $"{Fall.DepthAt(Fall.SlabY(first.Core)):F0}m, normal {normalSeconds:F2}s debug {devSeconds:F2}s, physical replay 20/30/60/144Hz.");
        Console.WriteLine("Game namespace boundaries: 24 pilot unchanged, no currency, real organic/core, retry original, DEV/proof unauthenticated.");
        FullAudit();
    }
}

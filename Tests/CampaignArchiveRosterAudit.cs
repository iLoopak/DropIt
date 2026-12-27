using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using R=DropIt.ArchiveSmashRoster;

internal static class CampaignArchiveRosterAudit
{
    const ulong Shells=3839;
    static long checks,legacy,receipts,physicalHits,clearMiss,flights,archiveStops,seal;
    static int loadedRooms,coveredSeeds,largestRoster,dispatch,intake,mirror;
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static void Check(bool yes,string issue)
    {
        checks++;
        if(!yes)throw new InvalidOperationException(issue);
    }
    static void VerifyLanding()
    {
        int count=0;
        for(int middle=-1;middle<=1;middle++)
        for(int mirrored=-1;mirrored<=1;mirrored+=2)
        {
            double mid=1.2*middle;
            foreach(int slot in new[]{0,1})
            {
                double x=mid+mirrored*(slot==0?-2.15:1.95),other=mid+mirrored*(slot==0?1.95:-2.15);
                for(int mm=-3000;mm<=3000;mm++)
                {
                    double gap=mm*.001;
                    if(Math.Abs(gap-x)>(slot==0?1.544:1.385)+.001)continue;
                    foreach(int towards in new[]{-1,1})
                    foreach(double half in new[]{.02,.16,.60})
                    {
                        Check(R.Landing(gap,x,other,half,towards,.45,out float position),"shard cannot clear gap");
                        Check(position-half>=-5.50001&&position+half<=5.50001&&
                            Math.Abs(position-gap)>1.2499+half&&
                            (x<other?position+half<.5*(x+other)-.0799:position-half>.5*(x+other)+.0799),
                            "new fragment clips neighbor, wall or opening");
                    }
                    count++;
                }
            }
        }
        Check(count>=26250&&count<=26264,"changed fixed pad domain "+count);
        Console.WriteLine($"PASS {count} legal cutout positions, 6 fragment width/direction controls each.");
    }
    static void VerifyFlight(TowerStack tower,double x,Dictionary<int,int> targets,bool replay,double pace,bool witness=false)
    {
        var stock=new Fall();var shown=new Fall();var ar=new CampaignRun();var br=new CampaignRun();
        Check(stock.SetStack(tower)&&shown.SetStack(tower),"preflight could not launch");
        stock.Aim(x);shown.Aim(x);
        var sensor=new R(shown);
        var band=tower.Campaign.At(CampaignPhase.Archive);
        var old=new Dictionary<int,double>();
        for(int iter=0;iter<(replay?2:1);iter++)
        {
            Check(iter==0?stock.Release()&&shown.Release():stock.Retry()&&shown.Retry(),"launch or retry");
            ar.Begin(stock,false);br.Begin(shown,false);
            sensor.Begin();
            foreach(int k in targets.Keys)Check(!sensor.HitAt(k).Strike.Broken,"stale hit on Reset");
            int ticks=0,seen=0;
            while(stock.State==Fall.Phase.Falling&&ticks<150000)
            {
                double dt=++ticks%19==0?.183:pace;
                stock.Tick(dt);ar.Observe(stock);
                shown.Tick(dt);br.Observe(shown);
                if(stock.State!=shown.State||stock.OpenedCount!=shown.OpenedCount||stock.X!=shown.X||
                    stock.Bottom!=shown.Bottom||stock.Time!=shown.Time||stock.Velocity!=shown.Velocity||
                    stock.NextSurface!=shown.NextSurface||stock.Held!=shown.Held||stock.Count!=shown.Count)
                    throw new InvalidOperationException("archive changed the actual fixed-step physics");
                while(seen<stock.Count)
                {
                    Check(stock.Events[seen].Equals(shown.Events[seen]),"actual old impact changed");
                    seen++;legacy++;
                }
            }
            Check(stock.State==Fall.Phase.Stopped&&shown.State==Fall.Phase.Stopped&&
                 stock.StopFloor==tower.PredictStopFloor(x)&&shown.StopFloor==stock.StopFloor,"terminal changed");
            Check(CampaignDecor.Signature(stock)==CampaignDecor.Signature(shown),"signature changed");
            bool arrived=ar.TakeCore(out var ha);
            Check(arrived==br.TakeCore(out var hb)&&ha.Equals(hb)&&
                Core51Evidence.Matches(stock,tower,ha)==Core51Evidence.Matches(shown,tower,hb),"Core51 evidence changed");
            if(arrived)seal++;
            Check(CampaignCredits.Evidence(stock,out int n,out ulong money),"stock receipt invalid");
            Check(CampaignCredits.Evidence(shown,out int m,out ulong other)&&n==m&&money==other,"receipt inputs changed");
            var a=CampaignCredits.Settle(default,1,n,money);
            var b=CampaignCredits.Settle(default,1,m,other);
            Check(a.Valid&&b.Valid&&a.Same(b),"first payout changed");
            a=CampaignCredits.Settle(a,2,n,money);b=CampaignCredits.Settle(b,2,m,other);
            Check(a.Same(b)&&b.Valid&&b.Receipt.Credited==0,"repeat payout changed");
            receipts+=2;
            if(stock.StopFloor<band.First)archiveStops++;

            var keys=new HashSet<ulong>();
            for(int rank=band.First;rank<=band.Last;rank++)
            {
                var room=sensor.At(rank);
                var contact=sensor.HitAt(rank);
                if(targets.TryGetValue(rank,out int want))
                {
                    Check(stock.StopFloor>rank,"certified witness never reached target");
                    if((want>=0)!=contact.Strike.Broken||(want>=0&&contact.Slot!=want))
                        throw new InvalidOperationException($"wrong sweep seed={tower.Seed} storey={rank+1} x={x} expected={want} actual={contact.Slot}/{contact.Strike.Broken}");
                    if(want<0)clearMiss++;
                }
                if(!contact.Strike.Broken)
                {
                    if(iter>0)Check(!old.ContainsKey(rank),"lost hit on retry");
                    continue;
                }
                Check(room.Rank==rank&&stock.StopFloor>=rank&&contact.Id==room.Id(tower.Seed,contact.Slot)&&
                    keys.Add(contact.Id),"invisible, duplicate or wrong layout ID");
                var h=contact.Strike;
                Check(h.X==x&&h.Y>0&&h.Y<1.151&&h.Time>0,"not a real swept contact");
                var slab=stock.Events.Take(stock.Count).Single(v=>v.Storey==rank&&!v.IsFixture);
                Check(slab.Time>h.Time,"prop struck after real slab");
                if(iter==0)old.Add(rank,h.Time);
                else Check(old.TryGetValue(rank,out double prior)&&prior==h.Time,"Retry shifted hit time");
                physicalHits++;
            }
            if(witness&&iter==0)
            {
                var item=targets.Single();
                var hit=sensor.HitAt(item.Key).Strike;
                Console.WriteLine($"PASS witness seed={tower.Seed} floor={item.Key+1} X={x:F2} slot={item.Value} hit={hit.Broken} t={hit.Time:F4} hash={CampaignDecor.Signature(stock):x16}");
            }
            flights++;
        }
    }
    static void Sample(TowerStack t,int rate)
    {
        var plan=R.Build(t);var again=R.Build(Tower(t.Seed));
        var range=t.Campaign.At(CampaignPhase.Archive);
        Check(plan.Length==range.Last-range.First+1&&plan.Length==22,"archive rank palette changed");
        var windows=new SortedDictionary<int,Dictionary<int,int>>();
        var ids=new HashSet<ulong>();
        int rooms=0;
        for(int i=0;i<plan.Length;i++)
        {
            var room=plan[i];int rank=i+range.First;
            Check(room.Equals(again[i]),"placement or stable ID changed");
            if(room.Rank<0)continue;
            var floor=t[rank];
            var card=BelowDeckCatalog.Compose(t.Seed,true,i,plan.Length);
            Check(room.Rank==rank&&i>0&&i<plan.Length-1&&!t.Campaign.Preview(rank,t)&&
                floor.Fixture==FloorFixture.None&&!floor.Supported&&floor.Material==FloorMaterial.Plaster&&
                card.Name==room.Template&&card.Mirror==room.Mirror&&
                card.Mounts.Length==7&&card.Mounts.All(m=>m.Role!="rareAmbient"),
                "overwrites guarded or occupied artwork");
            Check(card.Name=="dispatch"||card.Name=="intake","unproved template");
            Check(7+5==12&&room.Id(t.Seed,0)!=room.Id(t.Seed,1)&&ids.Add(room.Id(t.Seed,0))&&
                ids.Add(room.Id(t.Seed,1))&&Math.Abs(room.Layout.Left-room.Layout.Right)>4,
                "ID collided or per-bay fragment budget violated");
            var hi=t.Campaign.At(CampaignPhase.Plant);
            Check(rank<hi.First&&rank<t.Campaign.CoreCeiling,"archive overlays a later phase");
            rooms++;if(card.Name=="dispatch")dispatch++;else intake++;
            if(room.Mirror)mirror++;
            for(int slot=-1;slot<=1;slot++)
            {
                double aim=slot<0?room.MissAim:slot==0?room.CaseAim:room.RackAim;
                // Independent launches from both sides of each allotted
                // aim window. Group only exact coincident aim settings.
                foreach(double drift in new[]{-.145,0,.145})
                {
                    int mm=(int)Math.Round((aim+drift)*1000);
                    if(!windows.TryGetValue(mm,out var targets))windows[mm]=targets=new Dictionary<int,int>();
                    targets.Add(rank,slot);
                }
            }
        }
        if(rooms>0)coveredSeeds++;
        largestRoster=Math.Max(largestRoster,rooms);loadedRooms+=rooms;
        foreach(var kv in windows)VerifyFlight(t,kv.Key*.001,kv.Value,false,1d/rate);
    }
    static void Main()
    {
        var micro=CampaignComposer.Build(42,Shells,true,true,true,true);
        Check(R.Build(null).Length==0&&R.Build(micro).Length==0,"short or missing layout entered archive roster");
        var disabled=new Fall();Check(disabled.SetStack(Tower(42),developerMass:true),"developer profile");
        var r=new R(disabled);
        Check(r.At(181).Rank<0,"developer path armed optional roster");
        VerifyLanding();
        var sample=Tower(42);
        var first=R.Build(sample).First(p=>p.Template=="dispatch");
        Check(first.Rank==181&&first.CaseAim==0&&Math.Abs(first.RackAim-2.4)<1e-8&&Math.Abs(first.MissAim-1.2)<1e-8,
            "seed 42 practical demonstration changed");
        VerifyFlight(sample,first.CaseAim,new Dictionary<int,int>{{first.Rank,0}},true,1d/15,true);
        VerifyFlight(sample,first.RackAim,new Dictionary<int,int>{{first.Rank,1}},true,1d/60,true);
        VerifyFlight(sample,first.MissAim,new Dictionary<int,int>{{first.Rank,-1}},true,1d/144,true);
        VerifyFlight(sample,-2.4,new Dictionary<int,int>(),true,1d/20);
        for(uint seed=0;seed<1024;seed++)Sample(Tower(seed),new[]{15,20,60,144}[seed%4]);
        Check(loadedRooms>6900&&coveredSeeds>795&&largestRoster<=11&&intake>3000&&dispatch>3000&&mirror>3000&&
            physicalHits>41500&&clearMiss==3*loadedRooms+2&&archiveStops>=2&&seal>100,
            "declared coverage, deterministic repeat or evidence gate was not exercised");
        Console.WriteLine($"PASS archive roster: {loadedRooms}/22528 covered rooms (dispatch {dispatch}, intake {intake}, mirrored {mirror}), "+
            $"{coveredSeeds}/1024 seeds, max {largestRoster}/22 per seed. {flights} A/B launches, {physicalHits} real strikes, "+
            $"{clearMiss} proved misses, {archiveStops} stopped above, {legacy} identical prior contacts, {receipts} identical receipts, "+
            $"{seal} unchanged Core runs, {checks} assertions. No Unity or account writes.");
    }
}

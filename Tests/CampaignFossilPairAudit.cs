using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using R=DropIt.CaveSmashRoster;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        readonly struct Mount
        {
            public readonly string Name;
            public Mount(string name,float x=0,float y=0,float z=0){Name=name;}
        }
    }
}

internal static class CampaignFossilPairAudit
{
    const ulong Shells=3839;
    static readonly int[] Rates={15,24,60,144};
    static readonly SortedDictionary<CampaignPhase,int[]> census=new();
    static readonly HashSet<CampaignPhase> artTested=new();
    static readonly HashSet<(int left,int right,bool a,bool b)> mounted=new();
    static long checks,flightPoses,windows,hitA,hitB,misses,ticks,impacts,receipts,core,flights,earlyStops;
    static int offered,total,structural,seeds,baselineGarage,baselineClerical,baselineCave,oldFossil,nativeCoverage,max;
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static void Check(bool ok,string issue){checks++;if(!ok)throw new InvalidOperationException(issue);}

    static R.Room[] Rooms(TowerStack tower)=>R.Build(tower,true).Where(p=>p.Rank>=0).ToArray();

    static void Inventory(TowerStack tower,R.Room[] rooms)
    {
        var map=tower.Campaign;int start=map.At(CampaignPhase.Shallow).First,end=map.At(CampaignPhase.Deep).Last;
        var old=CampaignSmash.Choose(tower);
        baselineGarage+=GarageSmashRoster.Build(tower).Count(r=>r.Rank>=0);
        baselineClerical+=ClericalSmashRoster.Build(tower).Count(r=>r.Rank>=0);
        baselineCave+=CaveSmashRoster.Build(tower).Count(r=>r.Rank>=0);
        var at=rooms.ToDictionary(r=>r.Rank);
        var edges=R.RouteEdges(tower,end);
        for(int i=start;i<=end;i++)
        {
            if(CampaignDecor.ExistingDeepShell(tower,i)!=3)continue;
            var phase=map.At(map.PhaseAt(i));
            if(!census.TryGetValue(phase.Phase,out var count))census[phase.Phase]=count=new int[4];
            var floor=tower[i];
            count[0]++;total++;
            if(old.Rank==i){count[1]++;oldFossil++;}
            bool eligible=i>phase.First&&i<phase.Last&&!map.Preview(i,tower)&&
                floor.Material==FloorMaterial.Plaster&&!floor.Supported&&floor.Fixture==FloorFixture.None;
            Check(R.Eligible(tower,i,true)==eligible,"bad structural guard");
            eligible &= old.Rank!=i;
            if(eligible){count[2]++;structural++;}
            if(at.ContainsKey(i)){Check(eligible,"admitted stock transition/support");count[3]++;}
        }
        Check(rooms.SequenceEqual(Rooms(Tower(tower.Seed))),"determinism");
        offered+=rooms.Length;if(rooms.Length>0)seeds++;
        max=Math.Max(max,rooms.Length);
        var ids=new HashSet<ulong>();
        foreach(var room in rooms)
        {
            Check(room.Fossil&&room.Rank!=old.Rank&&ids.Add(room.Id(tower.Seed,0))&&ids.Add(room.Id(tower.Seed,1))&&
                room.RightAim-room.LeftAim>=.92&&R.MaximumParts<=12,"overlap with incumbent or identity/slot/approach collision");
            Check(Math.Abs(room.ClearAim-(room.SplitLeft?room.LeftAim:room.RightAim))-2*R.SplitMargin>.096,
                "clear window overlaps a strike window on the split route");
            mounted.Add(((int)Math.Round((room.LeftAim+(room.SplitLeft?R.Offset:0))*10),
                (int)Math.Round((room.RightAim-(room.SplitLeft?0:R.Offset))*10),room.Mirror,room.SplitLeft));
            if(new[]{-1,0,1}.All(p=>tower.PredictStopFloor(room.Aim(p))>room.Rank+4))nativeCoverage++;
            for(int p=-1;p<=1;p++)
            {
                double x=room.Aim(p),m=room.Margin(p);
                Check(R.Through(tower,edges,x-m,x+m)>room.Rank,"broken whole route window");
                for(int i=-5;i<=5;i++)
                {
                    double y=x+i*m/5;
                    Check(tower.PredictStopFloor(y)>room.Rank,"actual route did not reach new prop");
                    for(int k=0;k<2;k++)
                    {
                        double h=R.ArtContactHeight(k,y-room.Layout.X(k),true);
                        Check(p==k?h>.035:h==0,"independent art silhouette did not stay distinct");
                    }
                    windows++;
                }
            }
        }
    }

    static void ShowWitness(TowerStack t,R.Room room,double x,int prop,double time,double slab,int stop,string hash)
    {
        Console.WriteLine($"witness seed={t.Seed} storey={room.Rank+1} {t.Campaign.PhaseAt(room.Rank)} mirror={room.Mirror} X={x:F2} "+
            $"object={(prop<0?"clean":prop==0?"egg":"ammonite")} hit={time:F5} slab={slab:F5} stop={stop+1} contacts={hash}");
    }

    static void Fly(TowerStack tower,double aim,SortedDictionary<int,int> targets,bool replay=false,bool display=false,bool accent=false)
    {
        var a=new Fall();var b=new Fall();
        Check(a.SetStack(tower)&&b.SetStack(tower),"stack setup");
        a.Aim(aim);b.Aim(aim);
        var baseRoute=new CampaignRun();var newRoute=new CampaignRun();
        var swarm=new R(b,true,accent);
        var caveA=new R(a);var caveB=new R(b);
        var existingA=new GarageSmashRoster(a);var existingB=new GarageSmashRoster(b);
        var deepA=new CampaignSmash(a);var deepB=new CampaignSmash(b);
        var clericalA=new ClericalSmashRoster(a);var clericalB=new ClericalSmashRoster(b);
        var old=new Dictionary<int,double>();
        var garage=tower.Campaign.At(CampaignPhase.Garage);
        var previousClerical=ClericalSmashRoster.Build(tower).Where(p=>p.Rank>=0).Select(p=>p.Rank).ToArray();
        for(int run=0;run<(replay?2:1);run++)
        {
            Check(run==0?a.Release()&&b.Release():a.Retry()&&b.Retry(),"launch or retry");
            swarm.Begin();caveA.Begin();caveB.Begin();existingA.Begin();existingB.Begin();deepA.Begin();deepB.Begin();clericalA.Begin();clericalB.Begin();
            baseRoute.Begin(a,false);newRoute.Begin(b,false);
            foreach(var pair in targets)
                Check(swarm.At(pair.Key).Rank==pair.Key&&!swarm.HitAt(pair.Key).Strike.Broken,"reset leaked the previous mark");
            int localTicks=0;
            while(a.State==Fall.Phase.Falling&&++localTicks<100000)
            {
                double dt=localTicks%83==0?.183:1d/Rates[tower.Seed%Rates.Length];
                a.Tick(dt);baseRoute.Observe(a);b.Tick(dt);newRoute.Observe(b);
                ticks++;
                if(a.State!=b.State||a.OpenedCount!=b.OpenedCount||a.Depth!=b.Depth||a.Time!=b.Time||
                    a.X!=b.X||a.Bottom!=b.Bottom||a.Velocity!=b.Velocity||a.Count!=b.Count||a.Held!=b.Held||
                    a.NextSurface!=b.NextSurface||a.Charge!=b.Charge||a.SideLoan!=b.SideLoan||a.StopFloor!=b.StopFloor)
                    throw new InvalidOperationException("Fossil observer changed inherited physical substeps");
            }
            Check(a.State==Fall.Phase.Stopped&&b.StopFloor==a.StopFloor&&a.StopFloor==tower.PredictStopFloor(aim),
                "terminal signature drift");
            Check(CampaignDecor.Signature(a)==CampaignDecor.Signature(b),"actual impact signature drift");
            var deck=new Dictionary<int,Fall.Impact>();
            for(int i=0;i<a.Count;i++)
            {
                var eventA=a.Events[i];
                Check(eventA.Equals(b.Events[i]),"ledger contact changed");
                if(!eventA.IsFixture)deck.Add(eventA.Storey,eventA);
                impacts++;
            }
            for(int r=garage.First;r<=garage.Last;r++)
                Check(existingA.HitAt(r).Equals(existingB.HitAt(r)),"existing Garage observer was perturbed");
            Check(deepA.Count==deepB.Count&&deepA.Side(0).Equals(deepB.Side(0))&&
                deepA.Side(1).Equals(deepB.Side(1)),"old Deep witness changed");
            foreach(int r in previousClerical)
                Check(clericalA.HitAt(r).Equals(clericalB.HitAt(r)),"existing Clerical observer changed");
            for(int r=tower.Campaign.At(CampaignPhase.Shallow).First;r<=tower.Campaign.At(CampaignPhase.Deep).Last;r++)
            {
                Check(caveA.HitAt(r).Equals(caveB.HitAt(r)),"existing Cave observer changed");
                Check(caveB.At(r).Rank<0||swarm.At(r).Rank<0,"old cave and fossil layers occupy the same drawn slots");
            }
            Check(CampaignCredits.Evidence(a,out int n,out ulong money),"stock receipt invalid");
            Check(CampaignCredits.Evidence(b,out int m,out ulong other)&&n==m&&money==other,"receipt inputs changed");
            var ra=CampaignCredits.Settle(default,1,n,money);var rb=CampaignCredits.Settle(default,1,m,other);
            Check(ra.Valid&&ra.Same(rb),"initial payout changed");
            var repeat=CampaignCredits.Settle(rb,2,m,other);
            Check(repeat.Valid&&repeat.Same(CampaignCredits.Settle(ra,2,n,money))&&repeat.Receipt.Credited==0,"repeat payout changed");
            receipts+=2;
            bool ending=baseRoute.TakeCore(out var ha);
            Check(ending==newRoute.TakeCore(out var hb)&&ha.Equals(hb)&&
                Core51Evidence.Matches(a,tower,ha)==Core51Evidence.Matches(b,tower,hb),"core evidence changed");
            if(ending)core++;
            foreach(var (rank,want) in targets)
            {
                var room=swarm.At(rank);var found=swarm.HitAt(rank);
                if(!deck.TryGetValue(rank,out var slab)||a.StopFloor<=rank||found.Strike.Broken!=(want>=0)||want>=0&&found.Prop!=want)
                    throw new InvalidOperationException($"wrong fossil case seed={tower.Seed} rank={rank} X={aim:F3} expected={want} actual={found.Prop}/{found.Strike.Broken}");
                if(want<0)misses++;
                else
                {
                    var h=found.Strike;
                    Check(found.Id==room.Id(tower.Seed,want)&&h.X==aim&&h.Time>0&&h.Time<slab.Time&&
                        Math.Abs(h.Y-R.ArtContactHeight(want,aim-room.Layout.X(want),true))<1e-8,"not a real pre-slab contact at art height");
                    if(run==0)old.Add(rank,h.Time);
                    else Check(old.TryGetValue(rank,out double prior)&&prior==h.Time,"retry changed true contact time");
                    if(want==0)hitA++;else hitB++;
                }
                artTested.Add(tower.Campaign.PhaseAt(rank));
                if(display&&run==0)ShowWitness(tower,room,aim,want,found.Strike.Time,slab.Time,a.StopFloor,CampaignDecor.Signature(b).ToString("x16"));
            }
            if(targets.Count==0&&a.StopFloor<tower.Campaign.At(CampaignPhase.Shallow).First)earlyStops++;
            flights++;
        }
    }

    static void VerifyFlights(TowerStack t,R.Room[] plan)
    {
        var traces=new SortedDictionary<int,SortedDictionary<int,int>>();
        foreach(var row in plan)
        for(int i=-1;i<=1;i++)
        foreach(double k in new[]{-1d,0d,1d})
        {
            int mm=(int)Math.Round((row.Aim(i)+k*row.Margin(i))*1000);
            if(!traces.TryGetValue(mm,out var targets))traces.Add(mm,targets=new SortedDictionary<int,int>());
            targets.Add(row.Rank,i);
        }
        foreach(var (mm,targets) in traces)Fly(t,mm*.001,targets);
    }

    static void BoundsProof()
    {
        foreach(var (a,b,mirror,split) in mounted)
        {
            double ca=a*.1,cb=b*.1;int lp=mirror?1:0,rp=1-lp;
            var bounds=R.KitBounds(true);
            double lo=ca+(split?0:.40)-1-bounds[3*lp,3],hi=cb-(split?.40:0)+1-bounds[3*rp,0];
            for(int p=0;p<2;p++)
            {
                double anchor=p==lp?lo:hi,other=p==lp?hi:lo;
                for(int mm=-3000;mm<=3000;mm+=15)
                {
                    double hit=mm*.001;
                    if(R.ArtContactHeight(p,hit-anchor,true)<=0)continue;
                    for(int part=0;part<2;part++)
                    {
                        int n=p*3+part+1;
                        float x=(float)(anchor+(bounds[n,0]+bounds[n,3])*.5),y=(float)((bounds[n,1]+bounds[n,4])*.5);
                        float z=(float)(R.Z+(bounds[n,2]+bounds[n,5])*.5);
                        float hx=(float)((bounds[n,3]-bounds[n,0])*.5),hy=(float)((bounds[n,4]-bounds[n,1])*.5);
                        float hz=(float)((bounds[n,5]-bounds[n,2])*.5);
                        for(int i=0;i<35;i++)
                        {
                            double age=i*.024;
                            var f=new R.Flight(p,part,anchor,other,hit,age,x,y,z,hx,hy,true);
                            double angle=f.Roll*Math.PI/180;
                            double ax=hx*Math.Abs(Math.Cos(angle))+hy*Math.Abs(Math.Sin(angle));
                            double ay=hy*Math.Abs(Math.Cos(angle))+hx*Math.Abs(Math.Sin(angle));
                            Check(f.X-ax>=-R.Edge-.00001&&f.X+ax<=R.Edge+.00001&&
                                f.Y-ay>=.01398&&f.Y+ay<3.8&&f.Z-hz>=-1.34&&f.Z+hz<=1.10,
                                "shard broke the room foreground budget");
                            Check(anchor<other?f.X+ax<other+bounds[(1-p)*3,0]-.034:
                                f.X-ax>other+bounds[(1-p)*3,3]+.034,"shard clipped the other intact prop");
                            if(age>.73)
                            {
                                bool landed=Math.Abs(f.X-hit)>R.HalfHole+ax+.015&&Math.Abs(f.Y-ay-.014)<.00025;
                                if(!landed)throw new InvalidOperationException($"unseated: X={hit} anchor={anchor} part={p}/{part} fragmentX={f.X} Y={f.Y} extent={ax},{ay}");
                                checks++;
                                Check(part==0?f.Z+hz<-.43:f.Z-hz>.39,"separate halves did not move to distinct depth layers");
                            }
                            flightPoses++;
                        }
                    }
                }
            }
        }
    }

    static void Fallback(TowerStack t,R.Room r)
    {
        var body=new Fall();Check(body.SetStack(t,true),"developer setup");
        var s=new R(body,true);Check(s.At(r.Rank).Rank<0,"developer armed fossil");
        Check(body.SetStack(t),"return to player entry");
        s.Begin();Check(s.At(r.Rank).Rank==r.Rank,"stock roster was not restored");
        s.Disable(r.Rank);body.Aim(r.Aim(0));
        Check(body.Release(),"release");s.Begin();
        while(body.State==Fall.Phase.Falling)body.Tick(.15);
        Check(body.StopFloor>r.Rank&&!s.HitAt(r.Rank).Strike.Broken&&s.At(r.Rank).Rank<0,"renderer fallback left a phantom target");
    }

    static void NativeFrameTiming(TowerStack tower,R.Room room,int slot,bool enabled)
    {
        var fall=new Fall();Check(fall.SetStack(tower),"timing setup");
        var roster=enabled?new R(fall,true):null;
        fall.Aim(room.Aim(slot));Check(fall.Release(),"timing launch");roster?.Begin();
        var bed=Fall.SlabY(room.Rank);
        bool hit=enabled&&slot>=0,before=false,impact=false,rest=false;
        for(int i=0;i<21000&&fall.State==Fall.Phase.Falling;i++)
        {
            double y=fall.Bottom-bed;fall.Tick(y<4.2&&y>-6.3?1d/60:.05);y=fall.Bottom-bed;
            if(y>3.25||y<-6.15)continue;
            var found=roster?.HitAt(room.Rank)??default;
            if(!before){Check(y>2.70&&!found.Strike.Broken,"missing modeled intact photo window");before=true;}
            if(!impact&&(hit?found.Strike.Broken&&fall.Time-found.Strike.Time>=.17:y<.2))impact=true;
            if(!rest&&y<-5.0&&(!hit||fall.Time-found.Strike.Time>=.725))
            {Check(found.Strike.Broken==hit,"missing modeled settled view");rest=true;}
        }
        Check(before&&impact&&rest&&fall.StopFloor>room.Rank+4,"native guard frame schedule fails stock model");
    }

    static void AccentProof()
    {
        var ranks=new HashSet<int>();
        var styles=new HashSet<(bool,bool)>();
        int coverage=0,passed=0;
        for(uint i=0;i<512;i++)
        {
            var tower=Tower(i);
            var active=R.Build(tower,true,true).Where(x=>x.Rank>=0).ToArray();
            Check(active.Length<=1&&R.Build(tower,true,true).Where(x=>x.Rank>=0)
                .SequenceEqual(active),"seeded geology is bounded and deterministic");
            if(active.Length==0)continue;
            var room=active[0];
            Check(tower.Campaign.PhaseAt(room.Rank)==CampaignPhase.Deep&&
                R.Build(tower,true).Any(x=>x.Equals(room)),"ordinary geology retains only a certified authored kit");
            coverage++;ranks.Add(room.Rank);styles.Add((room.Mirror,room.SplitLeft));
            if(i%11==0)
            {
                foreach(int choice in new[]{-1,0,1})
                    Fly(tower,room.Aim(choice),new SortedDictionary<int,int>{{room.Rank,choice}},replay:true,accent:true);
                passed++;
            }
        }
        Check(coverage>=400&&ranks.Count>=16&&styles.Count==4&&passed>=32&&core>0,"insufficient coverage or lost Core access");
        Console.WriteLine($"PASS Deep accent: {coverage}/512, {ranks.Count} real ranks, {styles.Count} layouts, "+
            $"{passed*6} paired stock/observer launches, {impacts} identical impacts, {receipts} receipts, {core} Core contacts.");
    }

    static void Main(string[] args)
    {
        if(args.Contains("--accents")){AccentProof();return;}
        bool only=args.Contains("--inventory");
        R.Room demonstration=default;TowerStack sample=null;
        Check(R.Build(null,true).Length==0&&R.Build(CampaignComposer.Build(42,Shells,true,true,true,true),true).Length==0,"short or missing layout entered roster");
        for(uint i=0;i<1024;i++)
        {
            var t=Tower(i);var rooms=Rooms(t);Inventory(t,rooms);
            var usable=rooms.FirstOrDefault(r=>new[]{-1,0,1}.All(p=>t.PredictStopFloor(r.Aim(p))>r.Rank+4));
            if(usable.Rank>=0&&(sample==null||usable.Rank<demonstration.Rank)){sample=t;demonstration=usable;}
            if(!only&&(i%23==0||i==9||i==41||i==42||i==197||i==733))VerifyFlights(t,rooms);
        }
        Console.WriteLine($"Fossil: {offered}/{total} pairs in {seeds}/1024 seeded towers; {structural} structural offers, {oldFossil} prior protected pairs, {structural-offered} unsafe window exclusions; {nativeCoverage} replay/camera-safe, max {max} per tower.");
        foreach(var pair in census)Console.WriteLine($" {pair.Key}: positions/old/structural/admitted = {string.Join('/',pair.Value)}");
        Console.WriteLine($"{windows} exact geometry/aperture checks; {mounted.Count} independent sockets. Prior garage={baselineGarage}, clerical={baselineClerical}, cave={baselineCave}, new additive total={baselineGarage+baselineClerical+baselineCave+offered}.");
        Check(sample!=null&&census.Count==2&&seeds==1024&&total==47403&&oldFossil==1024&&structural==37505&&offered>35000&&
            baselineGarage==14076&&baselineClerical==18770&&baselineCave==45050,"unexpected denied reach, baseline drift or insufficient coverage");
        Console.WriteLine($"native candidate: seed={sample.Seed} storey={demonstration.Rank+1} egg={demonstration.Aim(0):F2} ammonite={demonstration.Aim(1):F2} clean={demonstration.Aim(-1):F2}");
        if(only)return;
        BoundsProof();Fallback(sample,demonstration);
        foreach(int slot in new[]{-1,0,1})
        {
            Fly(sample,demonstration.Aim(slot),new SortedDictionary<int,int>{{demonstration.Rank,slot}},true,true);
            NativeFrameTiming(sample,demonstration,slot,false);NativeFrameTiming(sample,demonstration,slot,true);
        }
        for(int mm=-3000;mm<=3000;mm+=100)
        {
            double x=mm*.001;
            if(sample.PredictStopFloor(x)>=sample.Campaign.At(CampaignPhase.Shallow).First)continue;
            Fly(sample,x,new SortedDictionary<int,int>(),true);break;
        }
        Check(hitA>1000&&hitB>1000&&misses>1000&&core>0&&earlyStops==2&&artTested.Count==2,"insufficient representative real sweeps");
        Console.WriteLine($"PASS fossil pair: {flights} A/B real stock launches; {hitA} egg hits, {hitB} ammonite hits, {misses} clean approaches; "+
            $"{ticks} identical time slices, {impacts} identical impacts, {receipts} identical first/Retry receipts, {core} Core contacts; "+
            $"{flightPoses} certified fragment poses; {checks} assertions. No Unity or account writes.");
    }
}

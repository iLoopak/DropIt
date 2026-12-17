using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using R=DropIt.ClericalSmashRoster;

namespace DropIt
{
    // Same production plant catalogue, omitting only Unity's Vector3 rendering payload.
    internal sealed partial class CampaignArt
    {
        readonly struct Mount
        {
            public readonly string Name;
            public Mount(string name,float x=0,float y=0,float z=0){Name=name;}
        }
    }
}

internal static class CampaignClericalPairAudit
{
    const ulong Shells=3839;
    static readonly double[] Drift={-.145,0,.145};
    static readonly int[] Rates={15,24,60,144};
    static readonly int[] Existing=new int[6], StockOne=new int[2];
    static readonly HashSet<string> artTested=new(StringComparer.Ordinal);
    static readonly SortedDictionary<string,int> coverage=new(StringComparer.Ordinal);
    static long checks,flightPoses,windows,hitA,hitB,misses,ticks,impacts,receipts,core,flights,alternateStops;
    static int seeds,covered,eligible,totalOffices,largest,total,TierExcluded,SweepExcluded,baselineGarage,wideOffsets;
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static void Check(bool ok,string issue){checks++;if(!ok)throw new InvalidOperationException(issue);}

    static R.Room[] Rooms(TowerStack tower)=>R.Build(tower).Where(p=>p.Rank>=0).ToArray();

    static void Inventory(TowerStack t,R.Room[] rooms)
    {
        var b=t.Campaign.At(CampaignPhase.Tower);int n=b.Last-b.First+1;
        Check(n==150&&t.Campaign.Count==382,"changed upper/target volume");
        total+=t.Campaign.CoreCeiling+1;
        var garages=GarageSmashRoster.Build(t);
        baselineGarage+=garages.Count(p=>p.Rank>=0);
        for(int i=0;i<=t.Campaign.CoreCeiling;i++)
            if(t[i].Fixture!=FloorFixture.None)StockOne[i<t.Campaign.Ground?0:1]++;
        if(CampaignSmash.ChooseHome(t).Rank>=0)Existing[0]++;
        Existing[1]+=CampaignSmash.PlanApartments(t,true).Length;
        if(CampaignSmash.Choose(t).Rank>=0)Existing[2]++;
        Existing[3]+=ArchiveSmashRoster.Build(t).Count(p=>p.Rank>=0);
        Existing[4]+=PlantSmashRoster.Build(t).Count(p=>p.Rank>=0);
        Existing[5]+=HotelSmashRoster.Build(t).Count(p=>p.Rank>=0);

        for(int i=0;i<n;i++)
        {
            int rank=b.First+i;var floor=t[rank];
            if(floor.Shell!=RoomShell.CopyRoom&&floor.Shell!=RoomShell.Dispatch)continue;
            totalOffices++;
            if(i==0||i==n-1||t.Campaign.Preview(rank,t)||floor.Material!=FloorMaterial.Plaster||
                floor.Supported||floor.Fixture!=FloorFixture.None){TierExcluded++;continue;}
            eligible++;
            if(!rooms.Any(p=>p.Rank==rank))SweepExcluded++;
        }
        Check(rooms.SequenceEqual(Rooms(Tower(t.Seed))),"mount choice changed after deterministic regeneration");
        covered+=rooms.Length;if(rooms.Length>0)seeds++;
        largest=Math.Max(largest,rooms.Length);
        var ids=new HashSet<ulong>();
        foreach(var p in rooms)
        {
            var stock=t[p.Rank];
            Check(stock.Shell==(p.Template=="copy"?RoomShell.CopyRoom:RoomShell.Dispatch)&&
                !CampaignDecor.Choose(t,p.Rank,true).Active&&stock.Section==FloorSection.Business&&
                stock.Role==FloorRole.Service&&stock.Fixture==FloorFixture.None,
                "accepted a stock opt-in incumbent, table, or unrelated shell");
            Check(p.Rank<t.Campaign.Ground&&p.StockParts==0&&R.MaximumLiveParts<=R.BayBudget&&
                ids.Add(p.Id(t.Seed,0))&&ids.Add(p.Id(t.Seed,1)), "budget/ID collision");
            Check(Math.Abs(p.Layout.Left-p.Layout.Right)>4.1&&p.ShredderAim!=p.ScaleAim&&
                p.ShredderAim!=p.ClearAim&&p.ScaleAim!=p.ClearAim,"not two separate approaches and a clean bypass");
            if(Math.Abs(p.Layout.Left-p.ClearAim)>2.2||Math.Abs(p.Layout.Right-p.ClearAim)>2.2)wideOffsets++;
            string label=p.Template+(p.Mirror?" mirror":"");
            coverage[label]=coverage.TryGetValue(label,out var count)?count+1:1;
            for(int j=0;j<=10;j++)
            for(int shot=-1;shot<=1;shot++)
            {
                double d=R.AimMargin*(j*.2-1),x=Aim(p,shot)+d;
                Check(t.PredictStopFloor(x)>p.Rank,"a reachable window closed");
                for(int prop=0;prop<2;prop++)
                    Check((R.ArtContactHeight(prop,x-p.Layout.X(prop))>0)==(shot==prop),"exact profile did not certify the full window");
                windows++;
            }
        }
    }
    static double Aim(R.Room r,int shot)=>shot<0?r.ClearAim:shot==0?r.ShredderAim:r.ScaleAim;

    static void ShowWitness(TowerStack t,R.Room room,double x,int prop,double time,double slab,int stop,string hash)
    {
        Console.WriteLine($"witness seed={t.Seed} storey={room.Rank+1} {room.Template} mirror={room.Mirror} X={x:F2} "+
            $"object={(prop<0?"clean":prop==0?"shredder":"scale")} hit={time:F5} slab={slab:F5} parts={room.StockParts} stop={stop+1} contacts={hash}");
    }

    static void Fly(TowerStack tower,double aim,SortedDictionary<int,int> targets,bool replay=false,bool display=false)
    {
        var a=new Fall();var b=new Fall();
        Check(a.SetStack(tower)&&b.SetStack(tower),"stack setup");
        a.Aim(aim);b.Aim(aim);
        var baseRoute=new CampaignRun();var newRoute=new CampaignRun();
        var swarm=new R(b);
        var existingA=new GarageSmashRoster(a);var existingB=new GarageSmashRoster(b);
        var old=new Dictionary<int,double>();
        var garage=tower.Campaign.At(CampaignPhase.Garage);
        for(int run=0;run<(replay?2:1);run++)
        {
            Check(run==0?a.Release()&&b.Release():a.Retry()&&b.Retry(),"launch or retry");
            swarm.Begin();existingA.Begin();existingB.Begin();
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
                    throw new InvalidOperationException("Clerical observer changed inherited physical substeps");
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
                    throw new InvalidOperationException($"wrong observed case seed={tower.Seed} rank={rank} X={aim:F3} expected={want} actual={found.Prop}/{found.Strike.Broken}");
                if(want<0)misses++;
                else
                {
                    var h=found.Strike;
                    Check(found.Id==room.Id(tower.Seed,want)&&h.X==aim&&h.Time>0&&h.Time<slab.Time&&
                        Math.Abs(h.Y-R.ArtContactHeight(want,aim-room.Layout.X(want)))<1e-8,"not a real pre-slab contact at art height");
                    if(run==0)old.Add(rank,h.Time);
                    else Check(old.TryGetValue(rank,out double prior)&&prior==h.Time,"retry changed true contact time");
                    if(want==0)hitA++;else hitB++;
                }
                artTested.Add(room.Template);
                if(display&&run==0)ShowWitness(tower,room,aim,want,found.Strike.Time,slab.Time,a.StopFloor,CampaignDecor.Signature(b).ToString("x16"));
            }
            if(targets.Count==0&&a.StopFloor<tower.Campaign.Ground)alternateStops++;
            flights++;
        }
    }

    static void VerifyFlights(TowerStack t,R.Room[] plan)
    {
        var traces=new SortedDictionary<int,SortedDictionary<int,int>>();
        foreach(var row in plan)
        for(int i=-1;i<=1;i++)
        foreach(double d in Drift)
        {
            int mm=(int)Math.Round((Aim(row,i)+d)*1000);
            if(!traces.TryGetValue(mm,out var targets))traces.Add(mm,targets=new SortedDictionary<int,int>());
            targets.Add(row.Rank,i);
        }
        foreach(var (mm,targets) in traces)Fly(t,mm*.001,targets);
    }
    static void BoundsProof()
    {
        for(int mid=-1;mid<=1;mid++)
        for(int side=-1;side<=1;side+=2)
        foreach(double spanA in new[]{2.14,2.43})
        foreach(double spanB in new[]{2.14,2.43})
        for(int p=0;p<2;p++)
        {
            double c=mid*1.2,aa=c-side*spanA,bb=c+side*spanB;
            var box=R.AssetBounds;
            if(aa+box[0,0]<-R.BayEdge+.095||aa+box[0,3]>R.BayEdge-.095||
                bb+box[3,0]<-R.BayEdge+.095||bb+box[3,3]>R.BayEdge-.095)continue;
            double a=p==0?aa:bb,b=p==0?bb:aa;
            for(int x=-3000;x<=3000;x+=16)
            {
                double gap=x*.001;
                if(R.ArtContactHeight(p,gap-a)<=0)continue;
                for(int frame=0;frame<=30;frame++)
                foreach(var k in new[]{0,1})
                {
                    int n=p*3+1+k;
                    float cx=(float)(a+(box[n,0]+box[n,3])*.5),cy=(float)((box[n,1]+box[n,4])*.5);
                    float cz=.03f+(float)((box[n,2]+box[n,5])*.5);
                    float rx=(float)((box[n,3]-box[n,0])*.5),ry=(float)((box[n,4]-box[n,1])*.5);
                    float rz=(float)((box[n,5]-box[n,2])*.5);
                    var f=new R.Flight(p,k,a,b,gap,frame/30d,cx,cy,cz,rx,ry);
                    double r=f.Roll*Math.PI/180,cc=Math.Abs(Math.Cos(r)),ss=Math.Abs(Math.Sin(r));
                    double wx=rx*cc+ry*ss,wy=rx*ss+ry*cc;
                    double nearOther=b+box[(1-p)*3,a<b?0:3];
                    Check(Math.Abs(f.X)+wx<R.BayEdge+.0001&&f.Y-wy>.006&&f.Y+wy<3.8&&f.Z-rz>-1.35&&
                        f.Z+rz<R.BackEdge&&(a<b?f.X+wx<nearOther-.0619:f.X-wx>nearOther+.0619),
                        "escaped moving-stock pocket or crossed intact property");
                    if(frame>=22)
                    {
                        Check(Math.Abs(f.X-gap)>1.2619+wx&&Math.Abs(f.Y-wy-.014)<.00025,"settled in the real gap");
                        Check(k==0?f.Z+rz<-.44:f.Z-rz>.35,"fragments did not separate in depth");
                    }
                    flightPoses++;
                }
            }
        }
    }

    static void Fallback(TowerStack sample,R.Room row)
    {
        var f=new Fall();Check(f.SetStack(sample,true),"developer setup");
        var sensor=new R(f);
        Check(sensor.At(row.Rank).Rank<0,"developer armed the gallery");
        Check(f.SetStack(sample),"restore stock");
        sensor.Begin();Check(sensor.At(row.Rank).Rank==row.Rank,"stock roster was not restored");
        sensor.Disable(row.Rank);f.Aim(row.ShredderAim);
        Check(f.Release(),"fallback launch");sensor.Begin();
        while(f.State==Fall.Phase.Falling)f.Tick(.15);
        Check(f.StopFloor>row.Rank&&!sensor.HitAt(row.Rank).Strike.Broken&&sensor.At(row.Rank).Rank<0,"disabled renderer still emitted a break");
    }

    static void Main(string[] args)
    {
        bool only=args.Contains("--inventory");
        R.Room demonstration=default;TowerStack sample=null;
        Check(R.Build(null).Length==0&&R.Build(CampaignComposer.Build(42,Shells,true,true,true,true)).Length==0,"short or missing layout entered roster");
        for(uint i=0;i<1024;i++)
        {
            var t=Tower(i);var rooms=Rooms(t);
            Inventory(t,rooms);
            if(rooms.Length>0)
            {
                var playable=rooms.FirstOrDefault(r=>new[]{r.ShredderAim,r.ScaleAim,r.ClearAim}.All(x=>t.PredictStopFloor(x)>r.Rank+4));
                if(playable.Rank>=0&&(sample==null||playable.Rank<demonstration.Rank))
                {sample=t;demonstration=playable;}
            }
            if(!only&&(i%16==0||i==9||i==41||i==42||i==197||i==733))VerifyFlights(t,rooms);
        }
        Console.WriteLine($"f9 inventory (opt-in plans, 1024 seeds): all {total} playable slab positions; old scored fixture upper={StockOne[0]} below={StockOne[1]}; "+
            $"early home={Existing[0]} residential add-on={Existing[1]} deep single-room={Existing[2]} archive={Existing[3]} plant={Existing[4]} hotel={Existing[5]}");
        Console.WriteLine($"Clerical: {covered}/{totalOffices} pairs across {seeds}/1024 seeds, max {largest} per tower; "+
            $"foreground guard eligible {eligible}, excluded structural/band {TierExcluded}, excluded no safe pair/miss {SweepExcluded}; {windows} aperture samples; {wideOffsets} wider alternate mount admissions");
        Console.WriteLine($"Previous Garage {baselineGarage}; these disjoint optional cohorts now offer {baselineGarage+covered} pairs, independent of the earlier pilots.");
        foreach(var kv in coverage)Console.WriteLine($"  {kv.Key}: {kv.Value}");
        Check(sample!=null&&seeds>890&&covered>15000&&coverage.Count==4&&baselineGarage==14076&&covered+TierExcluded+SweepExcluded==totalOffices,
            "high-coverage or per-template admission minimum was not met");
        Console.WriteLine($"native candidate: seed={sample.Seed} storey={demonstration.Rank+1} {demonstration.Template} "+
            $"shredder={demonstration.ShredderAim} scale={demonstration.ScaleAim} clear={demonstration.ClearAim}");
        if(only)return;
        BoundsProof();Fallback(sample,demonstration);
        foreach(int slot in new[]{-1,0,1})
            Fly(sample,Aim(demonstration,slot),new SortedDictionary<int,int>{{demonstration.Rank,slot}},true,true);
        for(int i=0;i<=60;i++)
        {
            double x=i*.1-3;
            if(sample.PredictStopFloor(x)>=demonstration.Rank)continue;
            Fly(sample,x,new SortedDictionary<int,int>(),true);break;
        }
        Check(hitA>1000&&hitB>1000&&misses>1000&&core>0&&artTested.Count==2,"insufficient representative real sweeps");
        Console.WriteLine($"PASS clerical pair: {flights} A/B real stock launches; {hitA} shredder hits, {hitB} scale hits, {misses} clean approaches; "+
            $"{ticks} identical time slices, {impacts} identical impacts, {receipts} identical first/Retry receipts, {core} Core contacts; "+
            $"{flightPoses} certified fragment poses; {checks} assertions. No Unity or account writes.");
    }
}

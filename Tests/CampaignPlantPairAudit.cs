// Real production planner + sensor + Fall + wallet. Only Unity's mesh position type is omitted.
using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using Mount=DropIt.PlantSmashRoster.Room;

namespace DropIt
{
    // Actual template choice and metadata are linked from the Runtime files.
    internal sealed partial class CampaignArt
    {
        readonly struct Mount
        {
            public readonly string Name;
            public Mount(string name,float x=0,float y=0,float z=0){Name=name;}
        }
    }
}

internal static class CampaignPlantPairAudit
{
    static readonly double[] Drift={-.145,0,.145};
    static readonly int[] Rates={15,20,60,144};
    static int covered,withSingle,both,single,miss,flights,receipts,contacts,complete,seeds,mirrored;
    static double minInterval=double.MaxValue;
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}

    static List<Mount> Plan(TowerStack tower)=>PlantSmashRoster.Build(tower).Where(r=>r.Rank>=0).ToList();

    static void CheckFlight()
    {
        // Measured FBX bounds in metres. Include the rear pin in the Z range.
        float[] lo={2.892f,2.3165f,0,.492f},hi={3.35f,2.892f,.491f,1.15f};
        float[] radius={.45f,.392f,.526f,.544f};
        float[] front={-.453413f,-.392f,-.38f,-.3785f},back={1.195f,.392f,.354f,.3655f};
        foreach(int side in new[]{-1,1})
        for(int p=0;p<4;p++)
        for(int tick=0;tick<=240;tick++)
        {
            double elapsed=tick/240d;
            float w=radius[p],h=(hi[p]-lo[p])/2,d=(back[p]-front[p])/2;
            var shot=new PlantSmashRoster.Flight(side,p,elapsed,side*(p<2?2.2f:3.5f),
                (lo[p]+hi[p])/2,(front[p]+back[p])/2,w,h);
            double a=shot.Roll*Math.PI/180;
            double x=w*Math.Abs(Math.Cos(a))+h*Math.Abs(Math.Sin(a));
            double y=w*Math.Abs(Math.Sin(a))+h*Math.Abs(Math.Cos(a));
            Check(Math.Abs(shot.X)+x<4.6&&shot.Y-y>.005&&shot.Y+y<3.8&&shot.Z-d> -1.35&&
                shot.Z+d<1.22,"escaped approved flight volume");
            if(p<2)Check(side*shot.X+x<3.5-.544,"cup crossed surviving cases");
            if(elapsed>=.58)
                Check(Math.Abs(shot.Y-y-.02)<1e-5&&Math.Abs(shot.X-PlantSmashRoster.Pad(side,p))<1e-5,
                    "fragment did not settle on pad");
        }
    }

    static void Fallback()
    {
        var t=CampaignFull.Build(0,3839,true,true,true,true);
        const int rank=197;
        var body=new Fall();
        Check(body.SetStack(t,true),"dev setup");
        var sensor=new PlantSmashRoster(body);
        Check(sensor.At(rank).Rank==-1,"developer route armed");
        Check(body.SetStack(t),"stock setup");
        sensor.Begin();
        Check(sensor.At(rank).Rank==rank&&sensor.At(rank+1).Rank==rank+1,"stock unarmed");
        sensor.Disable(rank);
        body.Aim(2.4);Check(body.Release(),"fallback release");sensor.Begin();
        var window=new UpperWindow(true);window.Begin(t);
        bool inFlight=false,recycled=false;UpperWindow.Binding hold=default;
        for(int step=0;step<20000&&body.State==Fall.Phase.Falling;step++)
        {
            body.Tick(.05);window.Sync(body);
            if(!inFlight&&sensor.HitAt(rank+1).Count==2)
            {
                Check(window.TryRead(window.SlotFor(rank+1),out hold)&&hold.Storey==rank+1,
                    "both pieces not inside the real stream");
                inFlight=true;
            }
            if(inFlight&&!recycled&&window.TryRead(hold.Slot,out var next)&&next.Storey!=hold.Storey)
            {
                Check(!window.Current(hold)&&window.SlotFor(rank+1)<0&&window.Current(next),"window lease leaked");
                recycled=true;
            }
        }
        Check(recycled,"did not exercise a real stream handoff");
        Check(sensor.At(rank).Rank==-1&&sensor.HitAt(rank).Count==0&&sensor.HitAt(rank+1).Count==2,"per-room fallback");
        Check(body.Retry(),"fallback retry");sensor.Begin();
        Check(sensor.HitAt(rank+1).Count==0&&sensor.HitAt(-1).Count==0,"retry kept stale contact");
        foreach(int side in new[]{-1,1})
        for(int n=0;n<4;n++)
        {
            double pad=PlantSmashRoster.Pad(side,n);
            double nearest=side*(n<2?.75:1.956);
            Check(Math.Abs(pad)+.65<4.6&&Math.Abs(pad-nearest)>1.25+.65,"arm/gap pad");
            if(n!=0)Check(Math.Abs(pad-PlantSmashRoster.Pad(side,n-1))>1.29,"adjacent pads");
        }
    }

    static void Fly(TowerStack tower,double aim,Dictionary<int,(Mount Room,int Expected)> targets,bool replay=false)
    {
        var baseRun=new Fall();var trial=new Fall();
        Check(baseRun.SetStack(tower)&&trial.SetStack(tower),"set stack");
        baseRun.Aim(aim);trial.Aim(aim);
        var baselineArchive=new ArchiveSmashRoster(baseRun);var observedArchive=new ArchiveSmashRoster(trial);
        var sensor=new PlantSmashRoster(trial);
        var firstTimes=new Dictionary<int,(double,double)>();
        for(int n=0;n<(replay?2:1);n++)
        {
            Check(n==0?baseRun.Release()&&trial.Release():baseRun.Retry()&&trial.Retry(),"launch");
            baselineArchive.Begin();observedArchive.Begin();
            sensor.Begin();
            foreach(var r in targets)Check(sensor.At(r.Key).Equals(r.Value.Room)&&sensor.HitAt(r.Key).Count==0,"bad roster");
            var a=new CampaignRun();var b=new CampaignRun();a.Begin(baseRun,false);b.Begin(trial,false);
            int steps=0;
            while(baseRun.State==Fall.Phase.Falling&&++steps<150000)
            {
                double dt=steps%19==0?.183:1d/Rates[tower.Seed%4];
                baseRun.Tick(dt);trial.Tick(dt);a.Observe(baseRun);b.Observe(trial);
                Check(trial.X==aim&&baseRun.Time==trial.Time&&baseRun.Bottom==trial.Bottom&&baseRun.State==trial.State&&
                      baseRun.Velocity==trial.Velocity&&baseRun.OpenedCount==trial.OpenedCount,"stock trajectory changed");
            }
            Check(trial.State==Fall.Phase.Stopped&&trial.StopFloor==tower.PredictStopFloor(aim)&&
                  trial.Count==baseRun.Count&&CampaignDecor.Signature(baseRun)==CampaignDecor.Signature(trial),"route drift");
            for(int i=0;i<trial.Count;i++)Check(baseRun.Events[i].Equals(trial.Events[i]),"changed contact");
            contacts+=trial.Count;
            bool arrived=a.TakeCore(out var ha);
            Check(arrived==b.TakeCore(out var hb)&&ha.Equals(hb),"core evidence changed");
            if(arrived)complete++;
            Check(CampaignCredits.Evidence(baseRun,out var nr,out var money),"stock receipt");
            Check(CampaignCredits.Evidence(trial,out var nt,out var org)&&nr==nt&&money==org,"trial receipt");
            var ra=CampaignCredits.Settle(default,1,nr,money);var rb=CampaignCredits.Settle(default,1,nt,org);
            var repeat=CampaignCredits.Settle(rb,2,nt,org);
            Check(ra.Valid&&ra.Same(rb)&&repeat.Valid&&repeat.Same(CampaignCredits.Settle(ra,2,nr,money))&&
                  repeat.Receipt.Credited==0,"payout drift");
            receipts+=2;
            foreach(var (i,(room,want)) in targets)
            {
                var hit=sensor.HitAt(i);var h=hit.Filter;var l=hit.Case;
                Check(trial.StopFloor>i&&h.Broken==(want>0)&&l.Broken==(want==2),"wrong witness");
                var slab=trial.Events.Take(trial.Count).Single(e=>e.Storey==i&&!e.IsFixture);
                if(h.Broken)Check(h.Time>0&&h.Time<slab.Time&&Math.Abs(h.Y-PlantSmashRoster.FilterTop)<1e-6&&h.X==aim,"filter miss");
                if(l.Broken)
                {
                    Check(l.Time>h.Time+.274&&l.Time<slab.Time&&Math.Abs(l.Y-1.15)<1e-6&&l.X==aim,"case miss");
                    minInterval=Math.Min(minInterval,l.Time-h.Time);both++;
                }
                else if(h.Broken)single++;else miss++;
                if(n==0)firstTimes.Add(i,(h.Time,l.Time));else Check(firstTimes[i]==(h.Time,l.Time),"stale retry");
                if(replay&&n==0)Console.WriteLine($"witness seed={tower.Seed} storey={i+1} {room.Template} X={aim:F2} filter={h.Time:F4} case={l.Time:F4} slab={slab.Time:F4} hash={CampaignDecor.Signature(trial):x16}");
            }
            flights++;
        }
    }

    public static void Main()
    {
        Fallback();CheckFlight();
        const ulong shells=3839;
        Check(Plan(null).Count==0&&Plan(CampaignComposer.Build(42,shells,true,true,true,true)).Count==0,"short layout");
        var samples=new HashSet<string>();
        for(uint seed=0;seed<1024;seed++)
        {
            var tower=CampaignFull.Build(seed,shells,true,true,true,true);
            var rooms=Plan(tower);
            Check(rooms.SequenceEqual(Plan(tower)),"layout not deterministic");
            if(rooms.Count==0)continue;
            seeds++;
            var launches=new Dictionary<double,Dictionary<int,(Mount,int)>>();
            foreach(var m in rooms)
            {
                covered++;if(m.Side<0)mirrored++;if(m.Single)withSingle++;
                void Test(double aim,int expected)
                {
                    foreach(double d in Drift)
                    {
                        if(!launches.TryGetValue(aim+d,out var set))launches.Add(aim+d,set=new());
                        set.Add(m.Rank,(m,expected));
                    }
                }
                Test(m.Clear,0);Test(2.4*m.Side,2);
                if(m.Single)
                {
                    Test(1.2*m.Side,1);
                    if(samples.Add(m.Template))
                        foreach(var p in new[]{(m.Clear,0),(1.2*m.Side,1),(2.4*m.Side,2)})
                            Fly(tower,p.Item1,new(){{m.Rank,(m,p.Item2)}},true);
                }
            }
            foreach(var (x,set) in launches)Fly(tower,x,set);
        }
        Check(samples.Count==2&&covered>=5000&&seeds>=900&&withSingle>=2800&&mirrored>0&&mirrored<covered&&complete>0&&
              both==covered*3+4&&single==withSingle*3+4&&miss==covered*3+4,"incomplete evidence");
        Console.WriteLine($"PASS Plant planner + sensor: {covered}/28672 eligible pairs, {seeds}/1024 seeds, {mirrored} left, {withSingle} with intermediate option. {flights} A/B flights; {both} double, {single} filter-only, {miss} bypass; min separation {minInterval:F4}s. {contacts} identical contacts, {receipts} receipts, {complete} Core runs. No native bindings.");
    }
}

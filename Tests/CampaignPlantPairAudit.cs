// Offline placement gate. No production code, Unity bindings, game state or pricing changes.
using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

namespace DropIt
{
    // Use the exact shipped case profile, not a second approximate collider.
    internal sealed partial class ArchiveSmashRoster
    {
        internal static CampaignSmash.Outline CaseProfile => Shapes[0];
    }

    // Compile CampaignArt.PlantData.cs directly. Profile names and the selector
    // are cross-checked against the shipping planner by PlantServicePair/check.py.
    internal sealed partial class CampaignArt
    {
        readonly struct Mount
        {
            public readonly string Name;
            public Mount(string name,float x=0,float y=0,float z=0){Name=name;}
        }
        internal static (string Template,int Sign) Plant(uint seed,int ordinal)
        {
            uint x=seed^unchecked((uint)ordinal*0xa61ed439u);
            unchecked {x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;x^=x>>16;}
            var variants=PlantPlacements[ordinal%PlantPlacements.Length];
            var mounts=variants[x%variants.Length];
            // Keep every piece of the original room. Support + 2 + 2 broken
            // meshes in one bay, not Archive's single-contact budget.
            if(mounts.Length+5>12)return default;
            string template=mounts[0].Name switch
            {
                "PT_PlantShell" when x%4==0=>"pressure",
                "PT_ServerShell" when x%4==3=>"console",
                _=>null
            };
            return (template,(x&8)!=0?-1:1);
        }
    }
}

internal static class CampaignPlantPairAudit
{
    const double FilterX=2.20,CaseX=3.50,FilterTop=3.35,FilterRadius=.45;
    static readonly CampaignSmash.Outline Filter=new(-FilterRadius,FilterRadius,0,new[]{FilterTop,FilterTop});
    static readonly double[] Drift={-.145,0,.145};
    static readonly int[] Rates={15,20,60,144};
    static int covered,withSingle,both,single,miss,flights,receipts,contacts,complete,seeds,mirrored;
    static double minInterval=double.MaxValue;
    record Mount(int Rank,string Room,int Side,double Clear,bool Single);
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}

    // Geometry is immutable before launch; no prop follows a chosen aim.
    static List<Mount> Plan(TowerStack tower)
    {
        var rooms=new List<Mount>();
        if(tower?.Campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice)return rooms;
        var band=tower.Campaign.At(CampaignPhase.Plant);
        var limits=new int[TowerStack.Lanes];
        for(int l=0;l<limits.Length;l++)
            limits[l]=Drift.Min(d=>tower.PredictStopFloor(TowerStack.LaneX(l)+d));
        for(int i=band.First+1;i<band.Last;i++)
        {
            var floor=tower[i];
            if(floor.Material!=FloorMaterial.Plaster||floor.Supported||floor.Fixture!=FloorFixture.None||
               tower.Campaign.Preview(i,tower)||CampaignDecor.Choose(tower,i,true).Active)continue;
            var (room,hand)=CampaignArt.Plant(tower.Seed,i-band.First);
            if(room==null)continue;
            // Demand a known neutral route, plus the outer lane. Some seeds
            // admit an intermediate canister-only path too. No interpolating
            // across failed structural gates.
            foreach(int s in new[]{hand,-hand})
            {
                if(limits[2+2*s]<=i)continue;
                int clear=Array.FindIndex(new[]{2,2-s,2-2*s},l=>limits[l]>i);
                if(clear<0)continue;
                rooms.Add(new Mount(i,room,s,TowerStack.LaneX(2-clear*s),limits[2+s]>i));
                break;
            }
        }
        return rooms;
    }

    static void Fly(TowerStack tower,double aim,Dictionary<int,(Mount Room,int Expected)> targets,bool replay=false)
    {
        var baseRun=new Fall();var trial=new Fall();
        Check(baseRun.SetStack(tower)&&trial.SetStack(tower),"set stack");
        baseRun.Aim(aim);trial.Aim(aim);
        var baselineArchive=new ArchiveSmashRoster(baseRun);var observedArchive=new ArchiveSmashRoster(trial);
        var upper=new CampaignSmash.Strike[tower.Campaign.Count];
        var lower=new CampaignSmash.Strike[upper.Length];
        double t0=0,y0=0;
        trial.Position+=(time,bottom)=>
        {
            int rank=trial.OpenedCount;
            if(targets.TryGetValue(rank,out var pair))
            {
                double bed=Fall.SlabY(rank);
                void Probe(CampaignSmash.Outline shape,double x,ref CampaignSmash.Strike hit)
                {
                    if(hit.Broken||!shape.Cross(aim-x,y0-bed,trial.X-x,bottom-bed,out var u))return;
                    hit=new CampaignSmash.Strike(t0+u*(time-t0),trial.X,y0-bed+u*(bottom-y0));
                }
                Probe(Filter,pair.Room.Side*FilterX,ref upper[rank]);
                Probe(ArchiveSmashRoster.CaseProfile,pair.Room.Side*CaseX,ref lower[rank]);
            }
            t0=time;y0=bottom;
        };
        var firstTimes=new Dictionary<int,(double,double)>();
        for(int n=0;n<(replay?2:1);n++)
        {
            Check(n==0?baseRun.Release()&&trial.Release():baseRun.Retry()&&trial.Retry(),"launch");
            baselineArchive.Begin();observedArchive.Begin();
            Array.Clear(upper);Array.Clear(lower);t0=trial.Time;y0=trial.Bottom;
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
                var h=upper[i];var l=lower[i];
                Check(trial.StopFloor>i&&h.Broken==(want>0)&&l.Broken==(want==2),"wrong witness");
                var slab=trial.Events.Take(trial.Count).Single(e=>e.Storey==i&&!e.IsFixture);
                if(h.Broken)Check(h.Time>0&&h.Time<slab.Time&&Math.Abs(h.Y-FilterTop)<1e-6&&h.X==aim,"filter miss");
                if(l.Broken)
                {
                    Check(l.Time>h.Time+.274&&l.Time<slab.Time&&Math.Abs(l.Y-1.15)<1e-6&&l.X==aim,"case miss");
                    minInterval=Math.Min(minInterval,l.Time-h.Time);both++;
                }
                else if(h.Broken)single++;else miss++;
                if(n==0)firstTimes.Add(i,(h.Time,l.Time));else Check(firstTimes[i]==(h.Time,l.Time),"stale retry");
                if(replay&&n==0)Console.WriteLine($"witness seed={tower.Seed} storey={i+1} {room.Room} X={aim:F2} filter={h.Time:F4} case={l.Time:F4} slab={slab.Time:F4} hash={CampaignDecor.Signature(trial):x16}");
            }
            flights++;
        }
    }

    public static void Main()
    {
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
                    if(samples.Add(m.Room))
                        foreach(var p in new[]{(m.Clear,0),(1.2*m.Side,1),(2.4*m.Side,2)})
                            Fly(tower,p.Item1,new(){{m.Rank,(m,p.Item2)}},true);
                }
            }
            foreach(var (x,set) in launches)Fly(tower,x,set);
        }
        Check(samples.Count==2&&covered>=5000&&seeds>=900&&withSingle>=2800&&mirrored>0&&mirrored<covered&&complete>0&&
              both==covered*3+4&&single==withSingle*3+4&&miss==covered*3+4,"incomplete evidence");
        Console.WriteLine($"PASS offline Plant: {covered}/28672 proposed pairs, {seeds}/1024 seeds, {mirrored} left, {withSingle} with intermediate option. {flights} A/B flights; {both} double, {single} filter-only, {miss} bypass; min separation {minInterval:F4}s. {contacts} identical contacts, {receipts} receipts, {complete} Core runs. No native bindings.");
    }
}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using DropIt;
using RC=DropIt.RubbleCourse;
using Pose=DropIt.ImpactChoreography.Pose;

internal static class RubbleProof
{
    sealed class Mesh
    {
        public string name {get;set;}
        public float[] pivot {get;set;}
        public float[] min {get;set;}
        public float[] max {get;set;}
    }
    readonly struct Track
    {
        public readonly int Floor, Part;
        public readonly float Gap;
        public readonly double Hit, Start;
        public readonly RC.Plan Plan;
        public readonly RC.Mark Mark;
        public Track(Fall.Impact i,int part,RC.Plan plan, RC.Mark mark)
        { Floor=i.Storey;Part=part;Gap=(float)i.X;Hit=i.Time;Start=i.Time+RC.Handoff;Plan=plan;Mark=mark; }
    }
    static Mesh[] art;
    static long samples;
    static int followers,crossings,afterStop, solver;
    static void Check(bool v,string reason){if(!v)throw new InvalidOperationException(reason);}
    static (Vector3 min,Vector3 max) Bounds(Mesh b,Pose p,float x=0,float y=0)
    {
        const float k=(float)(Math.PI/180);
        var r=Matrix4x4.CreateRotationZ(p.Roll*k)*Matrix4x4.CreateRotationX(p.Pitch*k)*Matrix4x4.CreateRotationY(p.Yaw*k);
        var home=new Vector3(b.pivot[0],b.pivot[1],b.pivot[2]);
        var delta=home+new Vector3(x+p.X,y+p.Y,p.Z);
        Vector3 lo=new Vector3(float.MaxValue),hi=new Vector3(float.MinValue);
        for(int i=0;i<8;i++)
        {
            var c=new Vector3((i&1)==0?b.min[0]:b.max[0],(i&2)==0?b.min[1]:b.max[1],(i&4)==0?b.min[2]:b.max[2]);
            c=delta+Vector3.Transform((c-home)*p.Scale,r);
            lo=Vector3.Min(lo,c);hi=Vector3.Max(hi,c);
        }
        return (lo,hi);
    }
    static RC.Mark Handoff(Fall.Impact i,ImpactChoreography.Pattern p,int part)
    {
        var b=art[part];float floor=RC.FloorY(i.Storey);
        var clip=p.Shard(part,b.pivot[0],RC.Handoff);
        var ext=Bounds(b,clip,(float)i.X,floor-.058f*MathF.Exp(-20*(RC.Handoff-.032f)));
        var fix=ImpactChoreography.ContainShard(ext.min.X,ext.max.X,ext.min.Y-floor,ext.max.Z,ext.max.Y-floor,(float)i.X);
        var c=(ext.min+ext.max)*.5f;
        return new RC.Mark(c.X+fix.X,ext.min.Y+fix.Y,c.Z+fix.Z,clip.Scale,
            (ext.max-ext.min).Length()/(2*clip.Scale),clip.Pitch,clip.Yaw,clip.Roll);
    }
    static void Attach(Fall f,uint attempt, RC.Surfaces s,List<Track> tracks)
    {
        f.Contact+=hit=>
        {
            if(hit.IsFixture||!f.IsOpen(hit.Storey))return;
            s.Open(hit.Storey,(float)hit.X,hit.Time+ImpactChoreography.OpenAt);
            uint take=unchecked(attempt+(uint)(hit.Storey*23));
            var p=ImpactChoreography.Make(take,hit);
            int count=0;
            for(int j=0;j<3;j++)
            {
                var plan=RC.Choose(p.DebrisSeed,hit.Storey,j,s.Parity);
                if(!plan.Active)continue;
                count++;tracks.Add(new Track(hit,j,plan,Handoff(hit,p,j)));
            }
            Check(count>=1&&count<=3,"fragment budget");
        };
    }
    static Fall Run(TowerStack tower,float x,bool freeze,int fps, RC.Surfaces effect=null,List<Track> tracks=null,uint attempt=0)
    {
        var f=new Fall {HitPause=freeze};
        Check(f.SetStack(tower),"stack rejected");
        if(effect!=null)Attach(f,attempt,effect,tracks);
        f.Aim(x);f.Release();
        for(int i=0;i<30*fps&&f.State==Fall.Phase.Falling;i++)f.Tick(1d/fps);
        Check(f.State==Fall.Phase.Stopped,"did not stop");
        return f;
    }
    static object[] Identity(Fall f)=>f.Events.Take(f.Count).Select(h=>(object)
        (h.Floor,h.Storey,h.Time,h.X,h.Speed,h.Open,h.Left,h.Resistance)).ToArray();
    static (Vector3 lo,Vector3 hi) Placed(Track tr,RC.Frame f)
    {
        var (lo,hi)=Bounds(art[tr.Part],new Pose(0,0,0,f.Pitch,f.Yaw,f.Roll,f.Scale));
        Vector3 ext=(hi-lo)*.5f;
        float x=RC.ClampX(f.X,ext.X,f.Y+2*ext.Y,RC.FloorY(tr.Floor),tr.Gap);
        float z=Math.Clamp(f.Z,RC.Front+ext.Z,RC.Rear-ext.Z);
        return (new Vector3(x-ext.X,f.Y,z-ext.Z),new Vector3(x+ext.X,f.Y+2*ext.Y,z+ext.Z));
    }
    static void Verify(SurfacesAt t,Track tr,double now,RC.Frame sample)
    {
        var (lo,hi)=Placed(tr,sample);
        var world=t.Ledger;
        Check(float.IsFinite(lo.X+lo.Y+lo.Z+hi.X+hi.Y+hi.Z),"non-finite sample");
        Check(hi.X<=RC.Side+.003f&&lo.X>=-RC.Side-.003f&&hi.Z<=RC.Rear+.003f&&lo.Z>=RC.Front-.003f,"outside room");
        Check(sample.Floor>=tr.Floor+1&&sample.Floor<=Math.Min(world.Count-1,tr.Floor+2),"went farther than two floors");
        Check(lo.Y>=RC.FloorY(sample.Floor)+.014f,"buried in landing floor");
        for(int below=tr.Floor;below<=sample.Floor;below++)
        {
            float y=RC.FloorY(below);
            if(lo.Y>y-.0001f||hi.Y<y-RC.Lip+.0001f)continue;
            Check(world.HasGap(below,now,out var x)&&lo.X>=x-RC.HalfHole-.004f&&hi.X<=x+RC.HalfHole+.004f,
                $"piece intersects slab at f{below} (from {tr.Floor}, shard {tr.Part}, thread {tr.Plan.Thread}, t={now-tr.Start:F3}, x={lo.X:F3}..{hi.X:F3}, y={lo.Y:F3}..{hi.Y:F3}, hole centre {x:F3})");
        }
        if(sample.Resting)
        {
            Check(Math.Abs(lo.Y-RC.FloorY(sample.Floor)-RC.Clearance)<.002f,"rubble hovers at rest");
            Check(lo.X>=tr.Gap+RC.HalfHole-.002f||hi.X<=tr.Gap-RC.HalfHole+.002f,"resting over aperture");
        }
        samples++;
    }
    readonly struct SurfacesAt
    {
        public readonly RC.Surfaces Ledger;
        public SurfacesAt(RC.Surfaces ledger){Ledger=ledger;}
    }
    static bool Same(RC.Frame a,RC.Frame b) => a.X==b.X&&a.Y==b.Y&&a.Z==b.Z&&a.Scale==b.Scale&&
        a.Pitch==b.Pitch&&a.Yaw==b.Yaw&&a.Roll==b.Roll&&a.Floor==b.Floor&&a.Passed==b.Passed&&a.Resting==b.Resting;
    static void Main(string[] args)
    {
        var root=args.ElementAtOrDefault(0)??".";
        var source=Path.Combine(root,"ArtSource","Wave0","Slab-audit.json");
        art=JsonSerializer.Deserialize<Mesh[]>(File.ReadAllText(source)).Where(m=>m.name.StartsWith("Slab_Shard_")).OrderBy(m=>m.name).ToArray();
        var lastSketch=new List<object>();
        var high=new RC.Surfaces();
        high.Reset(108);high.Open(101,2.4f,1);
        Check(high.Count==108&&high.HasGap(101,2,out float deep)&&deep==2.4f,"rubble index above 31 clipped or aliased");
        high.Reset(6);
        Check(!high.HasGap(101,2,out _)&&high.Clean,"long to short retained a surface");
        for(uint seed=0;seed<96;seed++)
        {
            const ulong shipped=TowerStack.AllShells&~(1UL<<(int)RoomShell.HotelTwin);
            // Retain the original 64 six-floor seeds; add actual long runtime recipes.
            var tower=seed<64?TowerStack.FromSeed(seed):
                UpperTower.Compose(seed,UpperProfile.Trial12,shipped,true,true,true,true);
            foreach(float x in new[]{-3f,-2.4f,0f,2.4f,3f,(float)tower.CertifiedX})
            foreach(int rate in new[]{30,60,144,240})
            {
                bool freeze=(seed&1)==0;
                var baseline=Run(tower,x,freeze,rate);
                var a=new RC.Surfaces();a.Reset(tower.FloorCount);a.Start(unchecked(seed+(uint)rate));
                uint attempt=(uint)(seed+rate);var tracks=new List<Track>();
                var drawn=Run(tower,x,freeze,rate,a,tracks,attempt);
                Check(Identity(baseline).SequenceEqual(Identity(drawn))&&baseline.StopFloor==drawn.StopFloor,
                    "decorative observer changed contacts");
                solver++;
                Check(tracks.Count>=drawn.OpenedCount&&tracks.Count<=3*drawn.OpenedCount,"fixed pool exceeded");
                var flow=tracks.Where(p=>p.Plan.Thread).ToArray();
                for(int j=1;j<flow.Length;j++)Check(flow[j].Floor>=flow[j-1].Floor+2,"consecutive followers");
                var partial=new RC.Surfaces();
                foreach(var track in tracks)
                {
                    if(track.Plan.Thread)followers++;
                    for(int i=0;i<=305;i++)
                    {
                        double now=track.Start+i/120d;
                        var sample=RC.Sample(a,track.Plan,track.Mark,track.Floor,track.Gap,track.Start,now);
                        Verify(new SurfacesAt(a),track,now,sample);
                        if(i%18==0)
                        {
                            partial.Reset(a.Count);
                            foreach(var h in drawn.Events.Take(drawn.Count).Where(h=>!h.IsFixture&&drawn.IsOpen(h.Storey)))
                            {
                                if(h.Time+ImpactChoreography.OpenAt>now)continue;
                                partial.Open(h.Storey,(float)h.X,h.Time+ImpactChoreography.OpenAt);
                            }
                            var live=RC.Sample(partial,track.Plan,track.Mark,track.Floor,track.Gap,track.Start,now);
                            Check(Same(live,sample),"animation used a future contact");
                        }
                    }
                    var end=RC.Sample(a,track.Plan,track.Mark,track.Floor,track.Gap,track.Start,track.Start+5);
                    Check(end.Resting,"still airborne after 5 s");
                    if(end.Passed>0)
                    {
                        crossings++;
                        if(rubblePreview==null||track.Floor<rubblePreview.Lead.Floor)
                            rubblePreview=new PreviewSource(drawn,a,tracks.ToArray(),track);
                    }
                    afterStop++;
                }
                a.Reset(tower.FloorCount);
                Check(a.Clean&&!Enumerable.Range(0,a.Count).Any(f=>a.HasGap(f,double.MaxValue,out _)),"Retry didn't clear ledger");
            }
        }
        Check(crossings>0&&followers>0&&afterStop>0,"not enough live traversals");
        if(args.Length>1&&rubblePreview!=null)WriteProof(rubblePreview,args[1]);
        Console.WriteLine($"PASS rubble: {samples:N0} geometrically bounded samples, {solver:N0} unchanged exact solvers, {followers:N0} seeded followers ({crossings:N0} traversed another open gap), {afterStop:N0} persistent landings.");
    }
    static PreviewSource rubblePreview;
    sealed record PreviewSource(Fall Solver,RC.Surfaces Ledger,Track[] Trails,Track Lead);
    static void WriteProof(PreviewSource demo,string path)
    {
        var fall=demo.Solver;
        var stop=fall.Events.Take(fall.Count).Where(h=>!h.IsFixture).ToArray();
        var frames=new List<object>();
        var lead=demo.Lead;
        var show=new[]{lead.Hit+.93,stop[lead.Floor+1].Time+.42,stop[lead.Floor+2].Time+.75};
        foreach(double now in show)
        {
            var sim=new Fall{HitPause=false};
            sim.SetStack(fall.Stack);
            sim.Aim(fall.AimX);
            sim.Release();sim.Tick(now);
            var active=demo.Trails.Where(t=>t.Start<=now&&t.Floor>=lead.Floor-1&&t.Floor<=lead.Floor+2).Select(t=>
            {
                var pose=RC.Sample(demo.Ledger,t.Plan,t.Mark,t.Floor,t.Gap,t.Start,now);
                var (lo,hi)=Placed(t,pose);var c=(lo+hi)*.5f;
                return new {part=t.Part,source=t.Floor,destination=pose.Floor,X=c.X,Y=lo.Y,Z=c.Z,pose.Scale,pose.Roll,pose.Yaw,pose.Pitch,t.Plan.Thread,pose.Resting};
            });
            frames.Add(new {Time=now, X=sim.X, Bottom=sim.Bottom, Holes=Enumerable.Range(0,fall.Stack.FloorCount).Select(n=>sim.IsOpen(n)).ToArray(), Pieces=active, Floor=lead.Floor, Stopped=sim.State==Fall.Phase.Stopped});
        }
        File.WriteAllText(path,JsonSerializer.Serialize(frames,new JsonSerializerOptions{WriteIndented=true}));
    }
}

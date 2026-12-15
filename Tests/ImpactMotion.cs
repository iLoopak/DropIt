using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Collections.Generic;
using DropIt;
using Pose=DropIt.ImpactChoreography.Pose;

internal static class ImpactMotion
{
    internal sealed class Bounds
    {
        public string name {get;set;}
        public float[] pivot {get;set;}
        public float[] min {get;set;}
        public float[] max {get;set;}
    }
    static void Check(bool success,string error) { if(!success)throw new InvalidOperationException(error); }
    static (Vector3 min,Vector3 max) Rotate(Bounds b,Pose p,float x=0)
    {
        const float rad=(float)(Math.PI/180);
        // Unity's Euler applies Z, X, Y, in that order. Use the same signed rotations.
        var r=Matrix4x4.CreateRotationZ(p.Roll*rad)*Matrix4x4.CreateRotationX(p.Pitch*rad)*Matrix4x4.CreateRotationY(p.Yaw*rad);
        var home=new Vector3(b.pivot[0],b.pivot[1],b.pivot[2]);
        var delta=home+new Vector3(x+p.X,p.Y,p.Z);
        Vector3 lo=new Vector3(float.MaxValue),hi=new Vector3(float.MinValue);
        for(int i=0;i<8;i++)
        {
            var c=new Vector3((i&1)==0?b.min[0]:b.max[0], (i&2)==0?b.min[1]:b.max[1], (i&4)==0?b.min[2]:b.max[2]);
            c=delta+Vector3.Transform((c-home)*p.Scale,r);
            lo=Vector3.Min(lo,c);hi=Vector3.Max(hi,c);
        }
        return (lo,hi);
    }
    static void Finite(Pose p) => Check(float.IsFinite(p.X+p.Y+p.Z+p.Pitch+p.Yaw+p.Roll+p.Scale),"non-finite sample");
    static bool Same(Pose a,Pose b) => a.X==b.X&&a.Y==b.Y&&a.Z==b.Z&&a.Pitch==b.Pitch&&a.Yaw==b.Yaw&&a.Roll==b.Roll&&a.Scale==b.Scale;
    static (int floor,bool open,double x,double t,double speed,double remaining)[] Contacts(double x,double step,uint? attach)
    {
        var f=new Fall();
        if(attach.HasValue)
        {
            f.Contact+=hit=>
            {
                var clip=ImpactChoreography.Make(attach.Value,hit);
                for(int i=0;i<7;i++)
                {
                    var p=clip.Shard(i,(i%2==0?1:-1)*.43f,.18f);
                    Finite(p);
                }
            };
        }
        f.Aim(x);f.Release();
        for(int frame=0;f.State==Fall.Phase.Falling&&frame<6000;frame++)f.Tick(step);
        Check(f.State==Fall.Phase.Stopped,"fall did not finish");
        return f.Events.Take(f.Count).Select(h=>(h.Floor,h.Open,h.X,h.Time,h.Speed,h.Left)).ToArray();
    }
    static void Main(string[] args)
    {
        string art=Path.Combine(args.ElementAtOrDefault(0)??".","ArtSource","Wave0");
        var shards=Read("Slab").Where(b=>b.name.StartsWith("Slab_Shard_")).OrderBy(b=>b.name).ToArray();
        var props=Read("Desk").Where(b=>b.name=="Desk_Lamp"||b.name=="Desk_Mug"||b.name=="Desk_Papers").OrderBy(b=>b.name).ToArray();
        Bounds[] Read(string n)=>JsonSerializer.Deserialize<Bounds[]>(File.ReadAllText(Path.Combine(art,n+"-audit.json")));
        Check(shards.Length==7&&props.Length==3,"wrong fixture assets");
        var aims=new[]{-3,-2.4,-2.24,-1.62,-.87,-.22,0,.24,.92,1.61,2.24,2.4,3};
        // The bounce can finish beyond the pointer's ±3 m aiming allowance.
        var contacts=aims.Concat(new[]{-4.42,-3.94,-3.60,3.60,3.94,4.42});
        int samples=0;var styles=new HashSet<ImpactChoreography.Style>();
        for(uint attempt=0;attempt<36;attempt++)
        {
            foreach(var x in contacts)
            {
                for(int floor=0;floor<2;floor++)
                {
                    var hit=new Fall.Impact(floor,x,0,7.8,12);
                    var plan=ImpactChoreography.Make(attempt,hit);
                    var clone=ImpactChoreography.Make(attempt,hit);
                    styles.Add(plan.Shape);
                    var next=ImpactChoreography.Make(attempt+1,hit);
                    Check(plan.Shape!=next.Shape,"adjacent retry reuses motion family");
                    for(int i=0;i<shards.Length;i++)
                    {
                        var b=shards[i];
                        Check(plan.Shard(i,b.pivot[0],ImpactChoreography.OpenAt-.001f).Scale==0,"premature fracture");
                        Check(plan.Shard(i,b.pivot[0],1f).Scale==0,"stale fragment after wind-down");
                        Check(Same(plan.Shard(i,b.pivot[0],.218f),clone.Shard(i,b.pivot[0],.218f)),"order-dependent sample");
                        for(int n=3;n<96;n++)
                        {
                            float t=n/120f;
                            var p=plan.Shard(i,b.pivot[0],t);
                            Finite(p);samples++;
                            Check(p.Scale>=0&&p.Scale<=1,"bad shard scale");
                            if(p.Scale<=0)continue;
                            var (lo,hi)=Rotate(b,p,(float)x);
                            var fix=ImpactChoreography.ContainShard(lo.X,hi.X,lo.Y,hi.Z,hi.Y,(float)x);
                            Check(lo.X+fix.X>=-5.6101f&&hi.X+fix.X<=5.6101f,"side wall");
                            Check(lo.Y+fix.Y>=-5.4501f&&hi.Z+fix.Z<=2.4901f,"rear wall or lower storey");
                            if(hi.Y>-.653f)
                                Check(lo.X+fix.X>=x-1.2001f&&hi.X+fix.X<=x+1.2001f,
                                    $"intact lip clipped by {b.name}, {plan.Shape}, {t:F3}, {hi.Y:F3}");
                        }
                    }
                    var mirrored=ImpactChoreography.Make(attempt,new Fall.Impact(floor,-x,0,7.8,12));
                    if(x>=2.4)
                    {
                        float Bias(ImpactChoreography.Pattern p) => p.Shard(1,shards[1].pivot[0],.208f).X+p.Shard(2,shards[2].pivot[0],.208f).X;
                        Check(Bias(plan)-Bias(mirrored)>.32f,"weak outward bias");
                    }
                    Check(plan.Shard(0,0,.125f).Y<-0.35f,"knockout must open promptly");
                    Check(plan.Shard(4,shards[4].pivot[0],.073f).Y>
                        plan.Shard(0,0,.073f).Y+.11f,"back pieces must lag the plug");
                }
                var desk=ImpactChoreography.Make(attempt,new Fall.Impact(-1,x,0,5.4,2));
                foreach(int side in new[]{-1,1})
                {
                    var start=desk.DeskSide(side,0);
                    var stop=desk.DeskSide(side,2f);
                    Check(start.LeafRoll==0 && start.Slide==0,"table starts in motion");
                    Check(Math.Abs(stop.LeafRoll)>77&&Math.Abs(stop.LeafRoll)<79 && stop.Slide*side>.34f,"table never completed");
                }
                for(int i=0;i<props.Length;i++)
                {
                    var b=props[i];
                    Check(Same(desk.DeskProp(i,b.pivot[0],0),new Pose(0,0,0,0,0,0)),"props move before impact");
                    for(int n=0;n<150;n++)
                    {
                        var p=desk.DeskProp(i,b.pivot[0],n/120f);
                        Finite(p);samples++;
                        var (lo,hi)=Rotate(b,p);
                        Check(lo.X>=-5.6f&&hi.X<=5.6f&&hi.Z<=2.49f,"table prop crosses wall");
                        Check(lo.Z>-.85f,"props fly in front of the washer door");
                    }
                }
            }
        }
        Check(styles.Count==3,"not all styles playable");
        int identicalRuns=0;
        foreach(float rate in new[]{30,60,144,240})
        foreach(float x in aims)
        {
            var baseline=Contacts(x,1/rate,null);
            for(uint attempt=1;attempt<=20;attempt++)
            {
                Check(baseline.SequenceEqual(Contacts(x,1/rate,attempt)),"visual observer changed real solver");
                identicalRuns++;
            }
        }
        var preview=new List<object>();
        // Fixed comparison ages, using the shipped previous math, not mock generic fragments.
        float[] ages={.054f,.135f,.19f,.32f,.48f};
        for(uint i=0;i<3;i++)
        {
            float x=0;
            var hit=new Fall.Impact(0,x,0,5.65,12);
            var p=ImpactChoreography.Make(i,hit);
            preview.Add(new{shape=p.Shape.ToString(),x,frames=ages.Select(t=>new {age=t,poses=shards.Select((b,j)=>Serial(j,p.Shard(j,b.pivot[0],t))).ToArray()}).ToArray()});
        }
        preview.Add(new{shape="Wave 0",x=0f,frames=ages.Select(t=>new {age=t,poses=shards.Select((b,j)=>Serial(j,Old(j,b.pivot[0],t))).ToArray()}).ToArray()});
        if(args.Length>1)File.WriteAllText(args[1],JsonSerializer.Serialize(preview,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"PASS destruction: {styles.Count} families, {samples:N0} bounded deterministic pose samples; {identicalRuns:N0} identical Fall event sequences.");
    }
    static object Serial(int i,Pose p)=>new{i,p.X,p.Y,p.Z,p.Roll,p.Pitch,p.Yaw,p.Scale};
    static Pose Old(int i,float pivotX,float t)
    {
        float duration=.69f+.035f*(i%4);
        float u=t-.025f;
        if(t<.025f||u>=duration)return default;
        float d=Math.Abs(pivotX)<.11f ? i%2==0?1:-1:Math.Sign(pivotX);
        float a=1.6f+.24f*(i%3);
        float k=1-(float)Math.Exp(-u*6);
        float g=Math.Clamp((u-duration+.18f)/.18f,0,1);
        return new Pose(d*(a*k+.7f*u),u*(.62f*(i%3)-8*u),u*(.25f+1.6f*(i%2)),
            (i%3-1)*110*u,41*d*u*(i%3),d*(135+23*i)*u,1-g*g*(3-2*g));
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static partial class StrataAudit
{
    static string G(double value)=>value.ToString("R",CultureInfo.InvariantCulture);
    static void ExportSea(string dir,PetrifiedSeaPlan p)
    {
        Directory.CreateDirectory(dir);
        using var chart=new StreamWriter(Path.Combine(dir,"floors.tsv"));
        chart.WriteLine("floor\tbed_d\tceiling_d\tmaterial\tweak_mask\tshift\tsupport\tgate\tstock");
        var map=new StrataMap(p.Tower);
        for(int r=p.First;r<=p.Last;r++)
        {
            var f=p.Tower[r];
            chart.WriteLine(string.Join("\t",r+1,G(p.OriginY-p.Tower.BedY(r)),G(p.OriginY-p.Tower.BedY(r-1)),
                f.Material,f.WeakMask,G(f.WeakShift),f.SupportLane,map.IdAt(r),CampaignDecor.ExistingDeepShell(p.Tower,r)));
        }
        using(var cards=new StreamWriter(Path.Combine(dir,"bed-keys.tsv")))
        {
            cards.WriteLine("floor\tA\tB\tC\tD\tE");
            for(int rank=p.First;rank<=p.Last;rank++)cards.WriteLine((rank+1)+"\t"+string.Join("\t",Enumerable.Range(0,5).Select(t=>SeaBedCut.Key(p.Seed,p.First,p.Last,rank,t))));
        }
        for(int key=0;key<SeaBedCut.Kinds*SeaBedCut.Patterns;key++)
        for(int pce=-1;pce<SeaBedCut.Pieces;pce++)
        {
            string tag=pce<0?"whole":pce.ToString();
            using var w=new StreamWriter(Path.Combine(dir,$"bed-{key}-{tag}.tsv"));
            foreach(var t in SeaBedCut.Build(key,pce))
                w.WriteLine(string.Join("\t",new[]{(float)t.Mat,t.A.x,t.A.y,t.A.z,t.B.x,t.B.y,t.B.z,t.C.x,t.C.y,t.C.z}.Select(x=>G(x))));
        }
        for(int c=0;c<p.Count;c++)
        {
            var m=PetrifiedSeaMesh.Build(p,c);using var w=new StreamWriter(Path.Combine(dir,"mesh-"+c.ToString("00")+".tsv"));
            string V(V3 v)=>G(v.x)+"\t"+G(v.y)+"\t"+G(v.z);
            using var normals=new StreamWriter(Path.Combine(dir,"normals-"+c.ToString("00")+".tsv"));
            foreach(var t in m.Faces)
            {
                w.WriteLine(t.Part+"\t"+t.Mat+"\t"+V(t.A)+"\t"+V(t.B)+"\t"+V(t.C));
                var flat=PetrifiedSeaMesh.FaceNormal(t);
                normals.WriteLine(V(m.Normal(t,t.A,flat))+"\t"+V(m.Normal(t,t.B,flat))+"\t"+V(m.Normal(t,t.C,flat)));
            }
        }
    }
    static void CheckSeaJourney(TowerStack tower,PetrifiedSeaPlan p,string dir,ref long pairs,ref long events,ref long sampled)
    {
        var w=new UpperWindow(true);double previous=double.MaxValue;
        var seen=new bool[p.Count];var floorSeen=new bool[p.Last-p.First+1];
        var frames=dir!=null?new List<string>():null;bool saved=false;long ticks=0;
        void Observe(Fall f)
        {
            if(f.Time<previous){w.Begin(tower);if(!saved)frames?.Clear();}
            previous=f.Time;w.Sync(f);
            if(p.Range(w.First,w.Last,out int a,out int b))
            {
                Check(b-a<PetrifiedSeaPlan.VisibleSlots,"ordinary fall exceeded terrain pool");
                for(int c=a;c<=b;c++)seen[c]=true;
                if(w.Cursor>=p.First&&w.Cursor<=p.Last)floorSeen[w.Cursor-p.First]=true;
                if(frames!=null&&!saved)frames.Add(string.Join("\t",G(f.Time),G(f.X),G(p.OriginY-f.Bottom),
                    G(p.OriginY-f.Bottom-Fall.BodyHalfHeight),w.Cursor+1,f.State.ToString()));
                ticks++;
            }
            if(frames!=null&&!saved&&f.State==Fall.Phase.Stopped&&f.StopFloor==tower.Campaign.Core)
            {
                frames.Insert(0,"time_s\tx\twasher_bottom_d\twasher_center_d\tcursor_floor\tstate");
                File.WriteAllLines(Path.Combine(dir,"flight.tsv"),frames);
                using var outp=new StreamWriter(Path.Combine(dir,"hits.tsv"));
                outp.WriteLine("floor\ttime_s\timpact_x\topen\tfixture\tstrata_bit\tcore_target");
                for(int i=0;i<f.Count;i++){var h=f.Events[i];if(h.Storey<p.First-4||h.Storey>p.Last+4)continue;
                    outp.WriteLine(string.Join("\t",h.Storey+1,G(h.Time),G(h.X),h.Open,h.IsFixture,h.StrataBit,h.IsCoreTarget));}
                saved=true;
            }
        }
        var breakables=new int[3];var once=new int[3];
        PlayLandmarks(tower,ref pairs,ref events,breakables,once,Observe);
        Check(seen.All(x=>x)&&floorSeen.All(x=>x),"campaign camera skipped part of the continuous band");
        if(dir!=null)Check(saved,"no genuine winning flight to export");
        sampled+=ticks;
    }
    sealed class SeaReport
    {
        public long Triangles,Rays,Joins,Normals;public int Min=int.MaxValue,Max;public float MaxJoin;
        public readonly HashSet<ulong> Designs=new();
    }
    static void InspectSea(PetrifiedSeaPlan p,int index,SeaReport report)
    {
        List<(V3 a,V3 b)> old=null;ulong design=14695981039346656037ul;
        for(int c=0;c<p.Count;c++)
        {
            var mesh=PetrifiedSeaMesh.Build(p,c);float top=p.Top(c),bottom=p.Bottom(c);
            var front=new List<(V3 a,V3 b)>();var back=new List<(V3 a,V3 b)>();
            var (lo,hi)=(float.MaxValue,float.MinValue);
            void Stamp(float f){design=unchecked((design^(uint)BitConverter.SingleToInt32Bits(f))*1099511628211ul);}
            void CheckPoint(V3 v)
            {
                if(Math.Abs(v.x)<=4.03f)Check(v.z>=1.545f,"backdrop intruded into washer surface");
            }
            void Edge(V3 u,V3 v)
            {
                if(u.y==v.y){if(u.y==-top)front.Add((u,v));if(u.y==-bottom)back.Add((u,v));}
                if(Math.Abs(v.x-u.x)<1e-8f)return;
                for(int s=-1;s<=1;s+=2){float k=(s*4.03f-u.x)/(v.x-u.x);if(k>0&&k<1)
                    Check((u+(v-u)*k).z>=1.545f,"a side face crossed the playable corridor");}
            }
            for(int j=0;j<mesh.Faces.Count;j++)
            {
                var t=mesh.Faces[j];
                var norm=V3.Cross(t.B-t.A,t.C-t.A);
                Check(norm.Dot(norm)>1e-22f&&t.Mat>=0&&t.Mat<PetrifiedSeaPlan.Palette,"invalid sea geometry");
                foreach(var v in new[]{t.A,t.B,t.C})
                {
                    if(-v.y<lo)lo=-v.y;if(-v.y>hi)hi=-v.y;
                    CheckPoint(v);
                    if(index<3&&t.Part!=0){var n=mesh.Normal(t,v,PetrifiedSeaMesh.FaceNormal(t));
                        Check(Math.Abs(n.Dot(n)-1)<.0001f&&n.z<-.4f,"back normal faces away from ordinary camera");report.Normals++;}
                }
                Edge(t.A,t.B);Edge(t.B,t.C);Edge(t.C,t.A);
                Stamp(t.A.x);Stamp(t.A.z);Stamp(t.B.x);Stamp(t.C.z);
            }
            Check(lo>=top-.0002&&hi<=bottom+.0002,"isolated art emerged outside its active chunk");
            int count=mesh.Faces.Count;Check(count>1600&&count<=4500,"chunk geometry budget "+p.Seed+" #"+c+" "+count);
            report.Min=Math.Min(report.Min,count);report.Max=Math.Max(report.Max,count);report.Triangles+=count;
            if(old!=null)
            {
                // Clipped material lines can add collinear vertices on one side of a join.
                // Compare surface segments themselves in both directions, not graph vertices.
                float distance(List<(V3 a,V3 b)> one,List<(V3 a,V3 b)> other)
                {
                    float max=0;
                    foreach(var line in one)for(int k=0;k<3;k++)
                    {
                        var v=k==0?line.a:k==2?line.b:(line.a+line.b)*.5f;float d=float.MaxValue;
                        foreach(var e in other)
                        {
                            var delta=e.b-e.a;float t=Math.Max(0,Math.Min(1,(v-e.a).Dot(delta)/Math.Max(1e-14f,delta.Dot(delta))));
                            var diff=v-(e.a+delta*t);d=Math.Min(d,diff.Dot(diff));
                        }
                        max=Math.Max(max,d);
                    }
                    return (float)Math.Sqrt(max);
                }
                float seam=Math.Max(distance(old,front),distance(front,old));report.MaxJoin=Math.Max(report.MaxJoin,seam);
                Check(front.Count>20&&old.Count>20&&seam<.00015f,"visible gap between adjacent terrain chunks on "+p.Seed+"/"+c+": "+seam);
                report.Joins++;
            }
            if(index<8)
            {
                // Shoot through the real triangle soup behind every visible bed:
                // a new room without a slab still has a solid background.
                bool Covered(float x,float d)
                {
                    foreach(var t in mesh.Faces)
                    {
                        if(t.Part==0)continue;var a=t.A;var ab=t.B-a;var ac=t.C-a;
                        if(x<Math.Min(a.x,Math.Min(t.B.x,t.C.x))||x>Math.Max(a.x,Math.Max(t.B.x,t.C.x)))continue;
                        float den=ab.x*ac.y-ab.y*ac.x;if(Math.Abs(den)<1e-8f)continue;
                        float dx=x-a.x,dy=-d-a.y;float u=(dx*ac.y-dy*ac.x)/den,v=(ab.x*dy-ab.y*dx)/den;
                        if(u>=-.00001f&&v>=-.00001f&&u+v<=1.00001f&&a.z+u*ab.z+v*ac.z>3f)return true;
                    }
                    return false;
                }
                for(float d=top+.13f;d<bottom;d+=1.13f)
                    for(float x=-6.93f;x<7;x+=1.18f){Check(Covered(x,d),"hole through solid geology "+p.Seed+"/"+x+"/"+d);report.Rays++;}
            }
            old=back;
        }
        Check(report.Designs.Add(design),"two seeds produced the same geological model");
    }
    static void Beds()
    {
        int count=0;double worst=0,nearLip=100;var unique=new HashSet<long>();int triangles=0;
        for(int key=0;key<SeaBedCut.Kinds*SeaBedCut.Patterns;key++)
        {
            double whole=0,shards=0;int wholeCaps=0,shardCaps=0;long stamp=27;
            for(int p=-1;p<SeaBedCut.Pieces;p++)
            {
                var faces=SeaBedCut.Build(key,p);double volume=0;int caps=0;
                var edges=new Dictionary<((int,int,int),(int,int,int)),(int balance,int count)>();
                (int,int,int) Point(V3 v)=>((int)Math.Round(v.x*10000),(int)Math.Round(v.y*10000),(int)Math.Round(v.z*10000));
                void Edge(V3 u,V3 v)
                {
                    var a=Point(u);var b=Point(v);int sign=a.CompareTo(b)<0?1:-1;var id=sign>0?(a,b):(b,a);
                    edges.TryGetValue(id,out var prior);edges[id]=(prior.balance+sign,prior.count+1);
                }
                foreach(var t in faces)
                {
                    var n=V3.Cross(t.B-t.A,t.C-t.A);
                    Check(n.Dot(n)>1e-14f&&t.Mat>=0&&t.Mat<6,"degenerate cutting face");
                    volume+=t.A.Dot(V3.Cross(t.B,t.C))/6d;Edge(t.A,t.B);Edge(t.B,t.C);Edge(t.C,t.A);
                    if(t.A.y==0&&t.B.y==0&&t.C.y==0){Check(n.y>0,"upside-down real contact face");caps++;}
                    foreach(var v in new[]{t.A,t.B,t.C})
                    {
                        Check(v.y<=.00001f&&v.y>=-.65001f&&Math.Abs(v.x)<=1.20001f&&v.z>=-1.35001f&&v.z<=2.85001f,"stone escaped structural envelope");
                        if(v.z<-.8f)nearLip=Math.Min(nearLip,v.z+1.355f);
                        if(p<0)stamp=unchecked(stamp*31+BitConverter.SingleToInt32Bits(v.z));
                    }
                }
                Check(volume>.11&&caps>0&&edges.Values.All(e=>e.balance==0&&e.count==2),$"open, reversed or nonmanifold bed {key}/{p}");
                if(p<0){whole=volume;wholeCaps=caps;}else{shards+=volume;shardCaps+=caps;count++;}
                triangles+=faces.Count;
            }
            Check(whole>5.45&&whole<6.56&&Math.Abs(whole-shards)<.00001&&wholeCaps==shardCaps,$"real slab {key}: intact={whole:F8}, pieces={shards:F8}, cap tris {wholeCaps}/{shardCaps}");
            worst=Math.Max(worst,Math.Abs(whole-shards));Check(unique.Add(stamp),"duplicate fracture facing");
        }
        Check(nearLip>.005&&nearLip<.08,"new face would cover a real weak seam");
        Console.WriteLine($"Bed cuts: {unique.Count} separate slab shapes, {count} matched closed fragments; whole/shards volume delta <= {worst:F8} m³, minimum front-seam clearance {nearLip:F4} m ({triangles} triangles over complete cache).");
    }
    static void Sea(string[] args)
    {
        int seeds=args.Length>1?int.Parse(args[1]):48;string dir=args.Length>2?args[2]:null;
        Beds();uint seed=41;long pairs=0,events=0,sampled=0;var report=new SeaReport();
        for(int n=0;n<seeds;n++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var p=PetrifiedSeaPlan.For(t,true);
            Check(p!=null&&PetrifiedSeaPlan.For(t,false)==null&&p.Count>0,"sea leaked out of ordinary campaign");
            Check(!p.Range(0,p.First-1,out _,out _)&&!p.Range(p.Last+1,t.FloorCount-1,out _,out _),"outside band");
            for(int i=p.First;i<=p.Last;i++)
            {
                int k=p.At(i);Check(k>=0&&i>=p.FloorAtChunk(k)&&i<p.FloorAtChunk(k+1),"incorrect chunk assignment");
                var w=UpperWindow.StreamRange(i,t.FloorCount,t);
                Check(p.Range(w.first,w.last,out int a,out int b)&&b-a<PetrifiedSeaPlan.VisibleSlots,"unbounded residency");
                var occupied=new HashSet<int>();for(int s=0;s<PetrifiedSeaPlan.VisibleSlots;s++){int c=PetrifiedSeaPlan.Resident(a,b,s);if(c>=0)Check(occupied.Add(c),"duplicate streamed mesh");}
                for(int c=a;c<=b;c++)Check(occupied.Contains(c),"missing visible chunk");
            }
            InspectSea(p,n,report);
            if(n==0&&dir!=null)ExportSea(dir,p);
            CheckSeaJourney(t,p,n==0?dir:null,ref pairs,ref events,ref sampled);
        }
        Console.WriteLine($"Sea course {seeds} campaigns / {pairs} paired falls / {events} identical contacts and receipts; {sampled} ordinary samples through the real window. {report.Joins} stitched edges, worst {report.MaxJoin:F7} m; {report.Rays} back-coverage rays; {report.Normals} continuous-wall lighting checks. Triangle range {report.Min}..{report.Max}/chunk; {report.Designs.Count} distinct models. Core replay +0.");
    }
}

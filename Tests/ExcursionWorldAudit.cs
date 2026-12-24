using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DropIt;
using UnityEngine;
internal static partial class StrataAudit
{
    internal static void ExportScene(string[] args)
    {
        string path=args.Length>0?args[0]:"excursion-scenes";Directory.CreateDirectory(path);
        var t=Tower(41);var p=TravelFunds(t);
        foreach(int direction in new[]{-1,1})
        {
            var a=TravelBody(t,p);var view=new ExcursionView(new Material(null));
            bool launched=false,saved=false;
            Drop(a.f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
            {
                if(z.State!=Fall.Phase.Falling)return;
                if(!launched&&z.CanExcursion(direction)){Check(a.b.UseExcursion(z,direction,true),"door");launched=true;}
                if(!z.InExcursion||saved)return;
                var f=z.OutsideFlight;double age=z.Time-f.Start;
                if(age<f.Duration*(direction<0?.67:.47))return;
                view.Present(z,0); saved=true;
                var world=GameObject.All.Where(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null).Select(g=>
                {
                    var mesh=g.GetComponent<MeshFilter>().sharedMesh;var mat=g.GetComponent<MeshRenderer>().sharedMaterial;
                    Check(mesh.Vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z))&&mesh.Triangles.All(i=>i>=0&&i<mesh.Vertices.Count),"mesh data");
                    return new {name=g.name,vertices=mesh.Vertices.Select(v=>(v+g.transform.World).Array).ToArray(),
                        triangles=mesh.Triangles.ToArray(),rgba=mat.color.Array.Select(b=>(int)b).ToArray()};
                }).ToArray();
                var aspect=16f/9;Vector3 focus=new(0,(float)z.Bottom,0);float size=8;
                view.Frame(z,0,aspect,false,ref focus,ref size);
                foreach(var ar in new[]{.50f,1f,aspect,2.4f})
                {
                    Vector3 centre=new(0,(float)z.Bottom,0);float sz=8;
                    view.Frame(z,0,ar,false,ref centre,ref sz);
                    Check(Math.Abs(centre.x)+6<=sz*ar&&Math.Abs(centre.x-(float)f.Offset)+6<=sz*ar&&
                        Math.Abs(centre.y-(float)f.Course.DoorY)+4<sz&&Math.Abs(centre.y-(float)f.EndY)+4<sz,"full wide composition clipped route");
                    double pitch=18*Math.PI/180,yaw=-12*Math.PI/180;
                    for(int i=0;i<=120;i++)
                    {
                        var test=f.At(f.Duration*i/120);
                        double dx=test.X-centre.x,dy=test.Y-centre.y;
                        double sx=Math.Cos(yaw)*dx,sy=Math.Cos(pitch)*dy+Math.Sin(pitch)*Math.Sin(yaw)*dx;
                        Check(Math.Abs(sx)+1.2<ar*sz&&Math.Abs(sy)+2.2<sz,"physical flight left the pitched panorama");
                    }
                }
                var pose=f.At(age);
                var trajectory=Enumerable.Range(0,121).Select(i=>f.At(f.Duration*i/120))
                    .Select(v=>new[]{v.X,v.Y}).ToArray();
                var snapshot=new {name=direction<0?"Svah":"Druha-vez",camera=focus.Array,size,aspect,
                    washer=new[]{pose.X,pose.Y,pose.VX,pose.VY},launchY=f.Course.DoorY,
                    roofY=f.EndY,offset=f.Offset,door=f.Course.Door,landing=f.Rank,trajectory,world};
                File.WriteAllText(Path.Combine(path,(direction<0?"svah":"vez")+".json"),JsonSerializer.Serialize(snapshot));
                Console.WriteLine($"Actual geometry {snapshot.name}: {world.Length} batches, {world.Sum(m=>m.vertices.Length)} vertices, {world.Sum(m=>m.triangles.Length/3)} triangles; source/target inside camera at 0.5/1/1.78/2.4 aspects. Shared solver X={pose.X:F2}, bottom={pose.Y:F2}.");
            });
            Check(saved,"live flight snapshot");view.Dispose();
        }
    }
}
internal static class SceneExportProgram
{
    public static void Main(string[] args)
    {
        StrataAudit.ExportScene(args);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DropIt;
using UnityEngine;
internal static partial class StrataAudit
{
    static object SurfaceExport(Mesh mesh,Material mat)
    {
        if(mesh.Uvs==null||mat.BaseMap?.Pixels==null)return null;
        var pixels=mat.BaseMap.Pixels;var rgb=new byte[3*pixels.Length];
        for(int i=0;i<pixels.Length;i++){rgb[i*3]=pixels[i].r;rgb[i*3+1]=pixels[i].g;rgb[i*3+2]=pixels[i].b;}
        return new{width=mat.BaseMap.width,height=mat.BaseMap.height,rgb=Convert.ToBase64String(rgb),uv=mesh.Uvs.Select(v=>v.Array).ToArray()};
    }
    static readonly float[] ExteriorAspects={.50f,1f,16f/9,2.4f};
    static int CameraFrames,WideFrames,Reduced,LandingFrames,Rebases,Restorations,CardFrames,CardBlocked;
    static float MinMargin=100,MaxDistance,MaxJump,MaxRebase;
    static void CardFit(Fall z,double rest,ExcursionView.Shot shot,float aspect)
    {
        var cue=ExcursionPilot.Read(z,rest);var momentum=ExcursionPilot.ReadMomentum(z,rest);if(!cue.Visible&&!momentum.Visible)return;
        bool low=cue.Visible?cue.Low:true;
        // Same reference resolution, anchor, size and match-width-height as
        // SideLoanView. Conservative 2.3 m washer bounds in all three axes.
        float px=(float)(z.InExcursion?z.WorldX:z.X),py=(float)(z.Bottom+Fall.BodyHalfHeight);
        float l=100,r=-100,b=100,t=-100;
        foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})foreach(int sz in new[]{-1,1})
        {
            var p=shot.Project(new Vector3(px+sx*1.15f,py+sy*1.15f,sz*1.15f),aspect);
            l=Math.Min(l,p.x);r=Math.Max(r,p.x);b=Math.Min(b,p.y);t=Math.Max(t,p.y);
        }
        double height=900,width=height*aspect,scale=Math.Pow(width/1440,.6)*Math.Pow(height/900,.4),h=ExcursionPilot.CardHeight(cue,momentum);
        double x0=low?-286*scale/width:1-2*(36+286)*scale/width,x1=low?286*scale/width:1-2*36*scale/width;
        double y0=low?-1+2*28*scale/height:1-2*(121+h)*scale/height,y1=low?-1+2*(28+h)*scale/height:1-2*121*scale/height;
        CardFrames++;if(l<x1&&r>x0&&b<y1&&t>y0)CardBlocked++;
    }
    static void CheckFrames(Fall z,double rest)
    {
        if(z.OutsideFlight==null)return;
        var f=z.OutsideFlight;float x=z.InExcursion?(float)z.WorldX:(float)z.X;
        foreach(float ar in ExteriorAspects)
        {
            var baseFocus=new Vector3(0,(float)z.Bottom-.70f,0); // stock follow calculation in flight
            var shot=CameraAt(z,rest,ar,false,baseFocus);
            var position=new Vector3(x,(float)z.Bottom+1.05f,0);
            var p=shot.Project(position,ar);CardFit(z,rest,shot,ar);
            if(shot.Blend>0)
            {
                Check(float.IsFinite(shot.Distance)&&shot.Distance>0&&shot.Distance<2200&&p.depth>0&&
                    Math.Abs(p.x)<.98f&&Math.Abs(p.y)<.98f,"washer clipped at animated camera phase");
                MinMargin=Math.Min(MinMargin,1-Math.Max(Math.Abs(p.x),Math.Abs(p.y)));MaxDistance=Math.Max(MaxDistance,shot.Distance);
                CameraFrames++;
                if(!z.InExcursion)LandingFrames++;
                if(shot.Blend>.9999f)
                {
                    float shift=z.ExcursionGap>0?(float)-f.Offset:0;
                    var A=shot.Project(new Vector3(shift,(float)f.Course.DoorY+3,0),ar);
                    var B=shot.Project(new Vector3(shift+(float)f.Offset,(float)f.EndY,0),ar);
                    Check(Math.Abs(A.x)<.98f&&Math.Abs(A.y)<.98f&&Math.Abs(B.x)<.98f&&Math.Abs(B.y)<.98f&&A.depth>0&&B.depth>0,"source/receiver absent in full vista");
                    foreach(int i in new[]{0,6,12,18,24})
                    {
                        var v=f.At(f.Duration*i/24.0);
                        var P=shot.Project(new Vector3((float)v.X+shift,(float)v.Y+1.05f,0),ar);
                        Check(Math.Abs(P.x)<.99f&&Math.Abs(P.y)<.99f&&P.depth>0,"physical path clipped in full perspective");
                    }
                    WideFrames++;
                }
            }
            var quiet=CameraAt(z,rest,ar,true,baseFocus);
            Check(!quiet.Perspective,"reduced-motion shot introduced perspective orbit");CardFit(z,rest,quiet,ar);
            if(z.InExcursion)
            {
                var q=quiet.Project(position,ar);Check(Math.Abs(q.x)<.99&&Math.Abs(q.y)<.99,"quiet shot clipped");
                Reduced++;
            }
        }
    }
    static ExcursionView activeView;
    static ExcursionView.Shot CameraAt(Fall f,double rest,float aspect,bool quiet,Vector3 centre)=>
        activeView.Camera(f,rest,aspect,quiet,centre,8);
    static void BudgetScenes(int count)
    {
        uint seed=41;var west=new List<int>();var east=new List<int>();int batches=0,vertices=0;
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var tower=Tower(seed);var funds=TravelFunds(tower);
            foreach(int direction in new[]{-1,1})
            {
                var a=TravelBody(tower,funds);var view=new ExcursionView(new Material(null));
                bool sent=false,done=false;
                Drop(a.f,a.b,a.s,tower.CertifiedX,false,60,false,sample:z=>
                {
                    if(z.State!=Fall.Phase.Falling||done)return;
                    if(!sent&&z.CanExcursion(direction)){Check(a.b.UseExcursion(z,direction,true),"budget launch");sent=true;}
                    if(!z.InExcursion||z.Time-z.OutsideFlight.Start<z.OutsideFlight.Duration*.5)return;
                    view.Present(z,0);var active=GameObject.All.Where(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null).ToArray();
                    int v=active.Sum(g=>g.GetComponent<MeshFilter>().sharedMesh.Vertices.Count),
                        tris=active.Sum(g=>g.GetComponent<MeshFilter>().sharedMesh.Triangles.Count/3);
                    Check(tris<145000&&active.Length<66,"native scenery soft budget exceeded on seed "+seed);
                    (direction<0?west:east).Add(tris);batches=Math.Max(batches,active.Length);vertices=Math.Max(vertices,v);done=true;
                });
                Check(done,"real panorama missing");view.Dispose();GameObject.All.Clear();
            }
            if(k%12==11)GC.Collect();
        }
        west.Sort();east.Sort();
        Console.WriteLine($"BUDGET: {count} K seeds, {2*count} actual mid-flight panoramas. West triangles min/median/max {west[0]}/{west[(count-1)/2]}/{west[^1]}, east {east[0]}/{east[(count-1)/2]}/{east[^1]}; max {batches} active material batches, {vertices} exported vertices. Strict checked ceiling 145,000 triangles, 66 batches (not a GPU FPS claim).");
    }
    internal static void ExportScene(string[] args)
    {
        string path=args.Length>0?args[0]:"excursion-scenes";Directory.CreateDirectory(path);
        int n=args.Length>1?int.Parse(args[1]):1;
        if(args.Contains("--budget")){BudgetScenes(n);return;}
        if(args.Contains("--cues")){CueAudit(path,n);return;}
        if(args.Contains("--transition")){TransitionAudit(path,n,args.Contains("--momentum"));return;}
        if(args.Contains("--momentum-ui")){MomentumUiAudit(path,n);return;}
        if(args.Contains("--turnout-ui"))
        {
            string seedArg=args.FirstOrDefault(x=>x.StartsWith("--seed=",StringComparison.Ordinal));
            TurnoutUiAudit(path,n,seedArg==null?41u:uint.Parse(seedArg.Substring(7)));return;
        }
        uint seed=41;
        for(int k=0;k<n;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var p=TravelFunds(t);
            foreach(int direction in new[]{-1,1})
            {
                var a=TravelBody(t,p);var view=new ExcursionView(new Material(null));activeView=view;
                bool launched=false,saved=false;
                var cameraPath=new List<string>{"time\tcameraX\tcameraY\tcameraZ\tbodyX\tbodyY\tbodyZ"};int frameIndex=0;
                ExcursionView.Shot prior=default;bool sawPrior=false,priorAir=false;
                Drop(a.f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
                {
                    if(z.State!=Fall.Phase.Falling)return;
                    if(!launched&&z.CanExcursion(direction)){Check(a.b.UseExcursion(z,direction,true),"door");launched=true;}
                    if(z.OutsideFlight==null)return;
                    CheckFrames(z,0);
                    var s=CameraAt(z,0,16f/9,false,new Vector3(0,(float)z.Bottom-.70f,0));
                    float X=z.InExcursion?(float)z.WorldX:(float)z.X;
                    var screen=s.Project(new Vector3(X,(float)z.Bottom+1.05f,0),16f/9);
                    // Bound changes of the displayed actual washer centre,
                    // not the telephoto's physical dolly travel. Rebase is
                    // tested at the exact true landing by the same projection.
                    if(sawPrior&&prior.Blend>0&&s.Blend>0)
                    {
                        var q=prior.Project(new Vector3(X+(z.InExcursion?0:(float)z.OutsideFlight.Offset),(float)z.Bottom+1.05f,0),16f/9);
                        // Only compare against old coordinate system while crossing rebase.
                        if(z.InExcursion)MaxJump=Math.Max(MaxJump,Math.Max(Math.Abs(q.x-screen.x),Math.Abs(q.y-screen.y)));
                        if(priorAir&&!z.InExcursion)
                        {
                            float jump=Math.Max(Math.Abs(q.x-screen.x),Math.Abs(q.y-screen.y));
                            Check(jump<.12f,"camera origin rebase jumped");MaxRebase=Math.Max(MaxRebase,jump);Rebases++;
                        }
                    }
                    sawPrior=true;prior=s;priorAir=z.InExcursion;
                    if(z.InExcursion&&s.Blend>.99f&&++frameIndex%7==0&&k<4)
                    {
                        var flight=z.OutsideFlight;var body=ExcursionView.PositionOf(flight,z.Time-flight.Start,false);
                        cameraPath.Add(FormattableString.Invariant($"{z.Time:R}\t{s.Position.x:R}\t{s.Position.y:R}\t{s.Position.z:R}\t{body.X:R}\t{body.Y:R}\t{body.Z:R}"));
                    }
                    if(!z.InExcursion||saved||k>=4)return;
                    var f=z.OutsideFlight;double age=z.Time-f.Start;
                    if(age<f.Duration*(direction<0?.67:.47))return;
                    view.Present(z,0);saved=true;
                    var world=GameObject.All.Where(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null).Select(g=>
                    {
                        var mesh=g.GetComponent<MeshFilter>().sharedMesh;var mat=g.GetComponent<MeshRenderer>().sharedMaterial;
                        Check(mesh.Vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z))&&mesh.Triangles.All(i=>i>=0&&i<mesh.Vertices.Count),"mesh data");
                        return new {name=g.name,group=g.transform.parent?.gameObject.name??"",vertices=mesh.Vertices.Select(v=>(v+g.transform.World).Array).ToArray(),
                            triangles=mesh.Triangles.ToArray(),rgba=mat.color.Array.Select(b=>(int)b).ToArray(),surface=SurfaceExport(mesh,mat)};
                    }).ToArray();
                    var aspect=16f/9;var shot=CameraAt(z,0,aspect,false,new Vector3(0,(float)z.Bottom-.70f,0));
                    var pose=f.At(age);var visual=ExcursionView.PositionOf(f,age,false);
                    var trajectory=Enumerable.Range(0,181).Select(i=>f.At(f.Duration*i/180.0))
                        .Select(v=>new[]{v.X,v.Y,v.VX,v.VY}).ToArray();
                    var bodyposes=Enumerable.Range(0,181).Select(i=>ExcursionView.PositionOf(f,f.Duration*i/180.0,false))
                        .Select(v=>new[]{v.X,v.Y,v.Z,v.Roll,v.Yaw}).ToArray();
                    var rb=ExcursionView.TrailOf(f,age);var ribbon=new{outer=rb.Outer,inner=rb.Inner,points=Enumerable.Range(0,14).Select(i=>f.At(rb.From+(rb.To-rb.From)*i/13)).Select(q=>new[]{q.X,q.Y+Fall.BodyHalfHeight}).ToArray()};
                    int vertices=world.Sum(m=>m.vertices.Length),triangles=world.Sum(m=>m.triangles.Length/3);
                    Check(triangles<145000&&world.Length<66,"exterior render budget exceeded");
                    var sourceRooms=Enumerable.Range(Math.Max(0,f.Course.Door-3),7).Where(r=>r!=f.Course.Door)
                        .Select(r=>new {rank=r,bed=t.BedY(r),shell=t[r].Shell.ToString()}).ToArray();
                    var snapshot=new {seed,name=direction<0?"Svah":"Druha-vez",camera=shot.Focus.Array,position=shot.Position.Array,
                        size=shot.Size,aspect,fov=shot.Fov,perspective=shot.Perspective,pitch=shot.Pitch,yaw=shot.Yaw,
                        washer=new[]{pose.X,pose.Y,pose.VX,pose.VY},body=new[]{visual.X,visual.Y,visual.Z,visual.Roll,visual.Yaw},
                        launchY=f.Course.DoorY,roofY=f.EndY,offset=f.Offset,door=f.Course.Door,landing=f.Rank,trajectory,bodyposes,sourceRooms,ribbon,world};
                    File.WriteAllText(Path.Combine(path,(direction<0?"svah":"vez")+(k==0?"":"-"+seed)+".json"),JsonSerializer.Serialize(snapshot));
                    Console.WriteLine($"Actual geometry {snapshot.name}: {world.Length} batches, {vertices} vertices, {triangles} triangles; matched trajectory X={pose.X:F2}, bottom={pose.Y:F2}. Perspective fov={shot.Fov:F2}, distance={shot.Distance:F2}, pitch={shot.Pitch:F2}, yaw={shot.Yaw:F2}.");
                });
                Check(launched&&(k>=4||saved),"live flight snapshot");
                if(k<4)File.WriteAllLines(Path.Combine(path,(direction<0?"svah":"vez")+(k==0?"":"-"+seed)+".camera.tsv"),cameraPath);
                if(a.f.OutsideFlight!=null)
                {
                    for(int j=0;j<90;j++)CheckFrames(a.f,j/60.0);
                    var baseFocus=new Vector3(0,(float)a.f.Bottom-.7f,0);
                    var restored=CameraAt(a.f,2,16f/9,false,baseFocus);
                    Check(!restored.Perspective&&restored.Distance==34&&restored.Size==8&&restored.Pitch==4&&restored.Yaw==-9&&restored.Blend==0,
                        "normal lens did not restore");Restorations++;
                }
                view.Dispose();
            }
        }
        Console.WriteLine($"PILOT CARD: {CardFrames} projected normal/reduced-motion screen bounds; {CardBlocked} conservative washer-card overlaps across tested aspects.");
        Console.WriteLine($"CAMERA: {2*n} real flights, {CameraFrames} moving projected frames, {WideFrames} full vistas, {Reduced} quiet frames, {LandingFrames} receiving frames across 0.50/1/1.78/2.40; minimum normalized margin {MinMargin:F3}, max telephoto distance {MaxDistance:F2}, observed maximum frame reframing {MaxJump:F3}; {Rebases} true origin rebase comparisons max {MaxRebase:F3}, {Restorations} exact stock lens restores.");
    }
}
internal static class SceneExportProgram
{
    public static void Main(string[] args)
    {
        StrataAudit.ExportScene(args);
    }
}

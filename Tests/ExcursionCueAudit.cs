using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DropIt;
using UnityEngine;

internal static partial class StrataAudit
{
    static object Reading(ExcursionPilot.Reading x)=>new{x.Visible,phase=x.Phase.ToString(),x.Title,x.Stock,x.Note,x.Low,x.Choices,x.Left,x.Right,x.LeftKey,x.RightKey,x.LeftCue,x.RightCue,x.Meter,x.Remaining};
    static object CameraData(ExcursionView.Shot s)=>new{focus=s.Focus.Array,position=s.Position.Array,s.Size,s.Fov,s.Perspective,s.Pitch,s.Yaw};
    static void CueSnapshot(string path,string name,Fall z,ExcursionView view,List<ExcursionCueGeometry.Stroke> marks)
    {
        double age=z.OutsideFlight==null?0:z.Time-z.OutsideFlight.Start;
        var c=z.Excursion;var f=z.OutsideFlight;float origin=f!=null&&z.ExcursionGap>0?(float)-f.Offset:0;
        view.Present(z,0);var geometry=GameObject.All.Where(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null).Select(g=>
        {
            var mesh=g.GetComponent<MeshFilter>().sharedMesh;var mat=g.GetComponent<MeshRenderer>().sharedMaterial;
            return new{name=g.name,group=g.transform.parent?.gameObject.name??"",vertices=mesh.Vertices.Select(v=>(v+g.transform.World).Array).ToArray(),triangles=mesh.Triangles.ToArray(),rgba=mat.color.Array.Select(b=>(int)b).ToArray(),surface=SurfaceExport(mesh,mat)};
        }).ToArray();
        var focus=new Vector3(0,(float)z.Bottom-.70f,0);float aspect=16f/9;
        var shot=view.Camera(z,0,aspect,false,focus,8);var before=view.Camera(z,0,aspect,false,focus,8,false);
        var v=f==null?new ExcursionCourse.Pose(z.X,z.Bottom,0,z.Velocity):f.At(age);
        var render=z.InExcursion?ExcursionView.PositionOf(f,age,false):new ExcursionView.BodyArt((float)z.X,(float)z.Bottom+Fall.BodyHalfHeight,0,0,17);
        var body=new[]{render.X,render.Y,render.Z,render.Roll,render.Yaw};
        int room=z.ExcursionGap>0?f.Rank:c.Door;
        float roomX=z.ExcursionGap>0?0:origin;
        var range=UpperWindow.StreamRange(z.SurveyRank,z.Stack.LowestAuthoredFloor+1,z.Stack);
        var allRanks=Enumerable.Range(range.first,range.last-range.first+1).ToArray();
        var sourceRooms04=allRanks.Where(rank=>f!=null&&z.ExcursionGap>0||rank!=c.Door)
            .Select(rank=>new {rank,bed=z.Stack.BedY(rank),shell=z.Stack[rank].Shell.ToString()}).ToArray();
        var sourceRooms=sourceRooms04.Where(m=>ExcursionPilot.RoomVisible(z,m.rank)).ToArray();
        var deckBeds04=allRanks.Select(rank=>new {rank,bed=z.Stack.BedY(rank),open=z.IsOpen(rank),hitX=z.Events.Take(z.Count).LastOrDefault(k=>!k.IsFixture&&k.Storey==rank).X}).ToArray();
        var deckBeds=deckBeds04.Where(m=>ExcursionPilot.BayVisible(z,m.rank)).ToArray();
        var trajectory=f==null?Array.Empty<double[]>():Enumerable.Range(0,181).Select(i=>f.At(f.Duration*i/180.0)).Select(a=>new[]{a.X+origin,a.Y,a.VX,a.VY}).ToArray();
        var cue=Reading(ExcursionPilot.Read(z));var m=ExcursionPilot.ReadMomentum(z);var momentum=new{m.Visible,phase=m.Phase.ToString(),m.Actionable,m.Meter,m.Label,m.Detail,m.Progress,m.PerfectFrom,m.PerfectTo,m.Quality};
        object ribbon=null;if(z.InExcursion){var rb=ExcursionView.TrailOf(f,age);ribbon=new{outer=rb.Outer,inner=rb.Inner,points=Enumerable.Range(0,14).Select(i=>f.At(rb.From+(rb.To-rb.From)*i/13)).Select(q=>new[]{q.X+origin,q.Y+Fall.BodyHalfHeight}).ToArray()};}
        var snapshot=new {name,seed=z.Stack.Seed,time=z.Time,age,launchY=c.DoorY,roofY=f?.EndY??c.EastRoof,offset=f?.Offset??0,
            door=c.Door,landing=f?.Rank??c.East,aspect,body,washer=new[]{v.X+origin,v.Y,v.VX,v.VY},trajectory,
            sourceRooms,sourceRooms04,deckBeds,deckBeds04,ribbon,roomX,roomY=z.Stack.BedY(room),camera=CameraData(shot),camera04=CameraData(before),cue,momentum,
            strokes=marks.Select(m=>new{kind=m.Kind.ToString(),m.Hot,m.Dark,m.Width,a=m.A.Array,b=m.B.Array}).ToArray(),world=geometry};
        File.WriteAllText(Path.Combine(path,name+".json"),JsonSerializer.Serialize(snapshot));
    }
    static void CueAudit(string path,int count)
    {
        uint seed=41;int maskedRooms=0,realRoofs=0,samples=0,opportunities=0,choices=0,declines=0,launches=0,trimChoices=0,trims=0,untrimmed=0,commitFrames=0,better=0,slopeFrames=0,roofFrames=0,quietFrames=0,readableResults=0,maxMarks=0;
        double fovMin=120,fovMax=0;var stages=new HashSet<ExcursionPilot.Stage>();
        var marks=new List<ExcursionCueGeometry.Stroke>();var reduced=new List<ExcursionCueGeometry.Stroke>();
        var witnesses=new List<string>{"seed	route	start-floor	arrival-floor	trim	contact-x	contact-speed	opened	resistance	receipt	stop"};
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var funds=TravelFunds(t);
            foreach(int dir in (k<8?new[]{0,-1,1,2}:new[]{0,-1,1}))
            {
                var a=TravelBody(t,funds);var f=a.f;var c=a.b.OutsideCourse;
                int launchDirection=dir==2?1:dir;
                var view=k==0&&dir!=0&&dir!=2?new ExcursionView(new Material(null)):null;
                bool launch=false,trimmed=false,sawOffer=false,sawMeter=false,arrival=false,initialDenied=false;
                float previous=1;double plannedX=0;var captured=new HashSet<string>();
                void Save(string key,Fall z){if(view!=null&&captured.Add(key))CueSnapshot(path,key,z,view,marks);}
                var result=Drop(f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
                {
                    var d=ExcursionPilot.Read(z);var m=ExcursionPilot.ReadMomentum(z);stages.Add(d.Phase);samples++;
                    Check(m.Actionable==z.CanExcursionMomentum,"momentum button differs from solver");
                    Check(!m.Actionable||m.Visible&&m.Meter,"hidden or unmetered actual lock");
                    Check(d.Left==z.CanExcursion(-1)&&d.Right==z.CanExcursion(1),"UI permits a different action than solver");
                    Check(!d.Meter||d.Choices,"meter with no choices");
                    if(!d.Visible)Check(!d.Left&&!d.Right,"hidden actionable click");
                    if(!initialDenied&&z.State==Fall.Phase.Falling&&z.OutsideFlight==null&&!d.Left&&!d.Right)
                    {Check(!a.b.UseExcursion(z,-1,true)&&!a.b.UseExcursion(z,1,true),"disabled pre-window input changed simulation");initialDenied=true;}
                    ExcursionCueGeometry.Read(z,0,false,marks);ExcursionCueGeometry.Read(z,0,true,reduced);
                    maxMarks=Math.Max(maxMarks,marks.Count);Check(marks.Count<=32,"cue draw budget");
                    foreach(var line in marks)Check(line.Width>0&&line.Width<=.30f&&new[]{line.A.x,line.A.y,line.A.z,line.B.x,line.B.y,line.B.z}.All(float.IsFinite),"invalid cue geometry");
                    Check(reduced.All(m=>m.Kind is ExcursionCueGeometry.Mark.Portal or ExcursionCueGeometry.Mark.Destination),"reduced motion displayed moving effects");quietFrames++;
                    if(z.InExcursion&&z.OutsideFlight.Direction<0)Check(!d.Left&&!d.Right,"slope incorrectly advertises steering");
                    if(z.OutsideFlight==null&&d.Phase==ExcursionPilot.Stage.Approach)
                    {Check(d.Choices&&!d.Left&&!d.Right&&d.LeftCue==(c.West+1)+". patro"&&d.RightCue==(c.East+1)+". patro","approach wrong routes");if(c.Door-z.SurveyRank<=1&&marks.Count>0)Save((dir<0?"west":"east")+"-approach",z);}
                    if(z.OutsideFlight==null&&d.Phase==ExcursionPilot.Stage.Choose)
                    {
                        sawOffer=true;choices++;Check(d.Meter&&Math.Abs(d.Remaining-z.Held/1.35)<1e-5&&d.Remaining<=previous+1e-5,"not actual hold time");
                        sawMeter|=d.Remaining<.80;previous=d.Remaining;
                        if(dir!=0&&z.Held<.92&&z.CanExcursion(launchDirection))
                        {
                            Save((dir<0?"west":"east")+"-choice",z);
                            double tx=z.WorldX,y=z.Bottom,v=z.Velocity,tm=z.Time;int hits=z.Count;
                            Check(!a.b.UseExcursion(z,launchDirection,false)&&a.b.UseExcursion(z,launchDirection,true)&&z.InExcursion,"focused choice rejected");
                            Check(z.Time==tm&&z.WorldX==tx&&z.Bottom==y&&z.Velocity==v&&z.Count==hits,"presentation/input teleported on launch");launch=true;
                        }
                    }
                    if(z.InExcursion)
                    {
                        var v=z.OutsideFlight;double age=z.Time-v.Start;
                        if(view!=null)
                        {
                            var sh=view.Camera(z,0,16f/9,false,new Vector3(0,(float)z.Bottom-.7f,0),8);
                            if(sh.Blend>.99){fovMin=Math.Min(fovMin,sh.Fov);fovMax=Math.Max(fovMax,sh.Fov);}
                        }
                        if(age>.17&&age<.27)Save((dir<0?"west":"east")+"-depart",z);
                        if(dir<0&&age>=v.Duration-.45)Save("west-nearRoof",z);
                        if(marks.Any(m=>m.Kind==ExcursionCueGeometry.Mark.SlopeContact))
                        {
                            slopeFrames++;Check(dir<0&&age>=v.AirSeconds&&age-v.AirSeconds<.42,"slope contact prior to real touch");
                            if(age-v.AirSeconds>.13)Save("west-slope",z);
                        }
                        if(d.Phase==ExcursionPilot.Stage.Commit){commitFrames++;Check(!d.Left&&!d.Right&&!d.Choices,"post-window trim remains actionable");}
                        if(d.Phase==ExcursionPilot.Stage.Aim)
                        {
                            trimChoices++;Check(dir>0&&v.TrimDirection==0&&d.Choices&&d.Meter&&d.LeftCue==ExcursionPilot.RoofCue(v,ExcursionPilot.TrimX(v,-1))&&d.RightCue==ExcursionPilot.RoofCue(v,ExcursionPilot.TrimX(v,1)),"preview not actual possible contact");
                            if(dir==1&&!trimmed&&age>v.Duration*.45&&d.Left&&d.Right)
                            {
                                Save("east-aim",z);
                                var slab=t[v.Rank];double L=slab.Resistance(ExcursionPilot.TrimX(v,-1)),R=slab.Resistance(ExcursionPilot.TrimX(v,1));
                                int key=L<R?-1:R<L?1:k%2==0?1:-1;
                                if(L!=R)better++;
                                plannedX=ExcursionPilot.TrimX(v,key);
                                Check(a.b.UseExcursion(z,key,true)&&!a.b.UseExcursion(z,-key,true)&&v.LocalArrival==plannedX,"trim differs from readout");trimmed=true;
                            }
                        }
                    }
                    if(marks.Any(m=>m.Kind==ExcursionCueGeometry.Mark.RoofContact))
                    {
                        roofFrames++;Check(!z.InExcursion&&z.ExcursionGap>0&&ExcursionPilot.Arrival(z,0,out _,out _),"fabricated roof effect");
                    }
                    if(z.ExcursionGap>0&&z.Time-z.OutsideFlight.Start-z.OutsideFlight.Duration<1.45)
                    {
                        int roof=z.ExcursionArrival;
                        var range=UpperWindow.StreamRange(z.SurveyRank,z.Stack.LowestAuthoredFloor+1,z.Stack);
                        for(int rank=range.first;rank<=range.last;rank++)
                        {
                            bool bay=ExcursionPilot.BayVisible(z,rank),room=ExcursionPilot.RoomVisible(z,rank);
                            Check(bay==(rank>=roof)&&room==(rank>roof),"phantom floors or lost receiving slab");
                            if(!room)maskedRooms++;if(rank==roof&&bay&&!room)realRoofs++;
                        }
                    }
                    if(dir<0&&z.ExcursionGap>0)
                    {
                        double after=z.Time-z.OutsideFlight.Start-z.OutsideFlight.Duration;
                        if(after>=.70)Save("west-return",z);
                        if(z.SurveyRank>=z.ExcursionArrival+3)Save("west-third",z);
                    }
                    if(d.Phase==ExcursionPilot.Stage.Land)
                    {
                        Check(ExcursionPilot.Arrival(z,0,out var hit,out double elapsed)&&hit.Storey==z.ExcursionArrival&&
                            d.Title==(hit.Open?"PRŮRAZ STŘECHY":"DOPAD NA STŘECHU"),"landing message differs from real contact");
                        if(!arrival){arrival=true;readableResults++;}
                        if(elapsed>=.28||z.State==Fall.Phase.Stopped)Save((dir<0?"west":"east")+"-land",z);
                    }
                });
                Check(sawOffer&&sawMeter,"missed real hold/choice window on seed "+seed);opportunities++;
                if(dir==0)
                {Check(!launch&&f.OutsideFlight==null&&f.ExcursionGap==0&&f.ProvesExcursion(),"decline was not ordinary fall");declines++;}
                else
                {
                    Check(launch&&arrival&&f.ProvesExcursion()&&f.OutsideFlight.Direction==launchDirection&&trimmed==(dir==1),"route not completed");launches++;if(trimmed)trims++;else if(dir==2){untrimmed++;Check(f.OutsideFlight.TrimDirection==0,"ordinary east untrimmed flight was altered");}
                    var hit=f.Events.Take(f.Count).First(h=>!h.IsFixture&&h.Storey==f.ExcursionArrival);
                    Check(!trimmed||hit.X==plannedX,"actual roof missed previewed X");
                    var hidden=ExcursionPilot.Read(f,2);Check(!hidden.Visible,"readout retained stale landing");
                    witnesses.Add(FormattableString.Invariant($"{seed}\t{dir}\t{c.Door+1}\t{f.ExcursionArrival+1}\t{f.OutsideFlight.TrimDirection}\t{hit.X:R}\t{hit.Speed:R}\t{hit.Open}\t{hit.Resistance:R}\t{result.Credits}\t{f.StopFloor+1}"));
                }
                if(view!=null){view.Dispose();GameObject.All.Clear();}
            }
        }
        File.WriteAllLines(Path.Combine(path,"choices.tsv"),witnesses);
        Console.WriteLine($"PILOT: {count} ordinary K seeds, {opportunities} real hold windows, {choices} actionable choice frames, {declines} declined straight falls, {launches} completed real launches, {trimChoices} legal trim frames, {trims} exact steered roof contacts ({better} selected physically lower resistance), {untrimmed} untrimmed east arrivals with {commitFrames} expired-control frames, {readableResults} actual landing outcomes. {samples} UI/solver checks, {quietFrames} reduced-motion checks, {slopeFrames} true slope-contact frames, {roofFrames} true roof-contact frames; max {maxMarks}/32 pooled strokes. {maskedRooms} hidden former source room states above receiver; {realRoofs} real roof-deck-only states. Visible stages: {string.Join(", ",stages)}. Perspective FOV full-frame sample {fovMin:F2}–{fovMax:F2} degrees.");
    }
}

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
    static void CueSnapshot(string path,string name,Fall z,ExcursionView view,List<ExcursionCueGeometry.Stroke> marks,bool turnoutProof=false)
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
        var v=f==null||turnoutProof&&!z.InExcursion?new ExcursionCourse.Pose(z.X-origin,z.Bottom,0,z.Velocity):f.At(age);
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
        // For the 10 proof save the actual rendered, rotated body path and
        // actual receiving Contact event. Legacy snapshots stay compatible.
        object turnout=null;float[][] bodyposes=null;
        if(turnoutProof&&f!=null)
        {
            bodyposes=Enumerable.Range(0,181).Select(i=>ExcursionView.PositionOf(f,f.Duration*i/180.0,false)).Select(p=>new[]{p.X+origin,p.Y,p.Z,p.Roll,p.Yaw}).ToArray();
            // Include the lip exactly and at 1/120s proximity, independent of fixed normalized sample spacing.
            if(f.TurnoutSelected)bodyposes=bodyposes.Concat(new[]{f.TurnoutLipAge-1.0/120,f.TurnoutLipAge,f.TurnoutLipAge+1.0/120}.Select(a=>ExcursionView.PositionOf(f,a,false)).Select(p=>new[]{p.X+origin,p.Y,p.Z,p.Roll,p.Yaw})).ToArray();
            var h=z.Events.Take(z.Count).FirstOrDefault(h=>!h.IsFixture&&h.Storey==f.Rank);bool hasRoof=z.Events.Take(z.Count).Any(h=>!h.IsFixture&&h.Storey==f.Rank);
            turnout=new{f.TurnoutAvailable,f.TurnoutSelected,f.TurnoutAt,f.TurnoutWindowStart,f.TurnoutWindowEnd,f.TurnoutLipAge,f.TurnoutLipX,f.TurnoutLandingX,f.LocalArrival,f.TurnoutImpactSpeed,airborne=f.TurnoutAirborne(age),hasRoof,roof=hasRoof?new{h.X,h.Speed,h.Open,h.Resistance,h.Time}:null};
        }
        var snapshot=new {name,seed=z.Stack.Seed,time=z.Time,age,launchY=c.DoorY,roofY=f?.EndY??c.EastRoof,offset=f?.Offset??0,
            door=c.Door,landing=f?.Rank??c.East,aspect,body,washer=new[]{v.X+origin,v.Y,v.VX,v.VY},trajectory,
            sourceRooms,sourceRooms04,deckBeds,deckBeds04,ribbon,roomX,roomY=z.Stack.BedY(room),camera=CameraData(shot),camera04=CameraData(before),cue,momentum,
            strokes=marks.Select(m=>new{kind=m.Kind.ToString(),m.Hot,m.Dark,m.Width,a=m.A.Array,b=m.B.Array}).ToArray(),world=geometry};
        string json;
        if(turnoutProof)
        {
            var node=JsonSerializer.SerializeToNode(snapshot).AsObject();node["turnout"]=JsonSerializer.SerializeToNode(turnout);node["bodyposes"]=JsonSerializer.SerializeToNode(bodyposes);json=node.ToJsonString();
        }
        else json=JsonSerializer.Serialize(snapshot);
        File.WriteAllText(Path.Combine(path,name+".json"),json);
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
                    if(z.InExcursion&&z.OutsideFlight.Direction<0)
                    {
                        Check(d.Left==z.CanExcursionTurnout&&!d.Right,"slope incorrectly advertises free steering");
                        Check(!d.Left||d.Phase==ExcursionPilot.Stage.TurnoutReady&&d.Choices&&d.Meter,"west input shown outside real turnout choice");
                    }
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
    // Witness the new route as a real paid ordinary K excursion, not a
    // synthetic launch. Paired stock/hop runs begin from identical saved
    // campaign funds, sightline and held offer; choice frames are solver ages.
    static void TurnoutUiAudit(string path,int count,uint seed)
    {
        var marks=new List<ExcursionCueGeometry.Stroke>();var quietMarks=new List<ExcursionCueGeometry.Stroke>();
        int checks=0,optionFrames=0,noticeFrames=0,committedFrames=0,hopFrames=0,touchFrames=0,landingFrames=0,maxMarks=0,verified=0;
        float maxArmScreenDelta=0,maxArmPositionDelta=0,maxArmLensDelta=0,maxLipRigStep=0;int armChecks=0;
        int rayFrames=0,blockedAtStart=CardBlocked,cardAtStart=CardFrames,airAtStart=CameraFrames,quietAtStart=Reduced;
        var result=new List<string>{"seed\troute\troof\tcontact-x\tcontact-speed\topened\tresistance\tstop\tcredits"};
        var paired=new List<string>{"seed\troute\tstage\tlaunch-relative-age\tworld-x\tbottom\tvelocity\tcontact-lane"};
        var capture=Path.Combine(path,"captures");Directory.CreateDirectory(capture);
        var rays=Path.Combine(path,"rays");Directory.CreateDirectory(rays);
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var funds=TravelFunds(t);double launchAt=-1;
            foreach(bool hop in new[]{false,true})
            {
                var a=TravelBody(t,funds);var view=new ExcursionView(new Material(null));activeView=view;
                string route=hop?"hop":"stock",key=seed+"-"+route+"-west";
                bool launch=false,accepted=false,sawReady=false,sawAhead=false,sawHop=false,sawArrival=false,exported=false;
                var saved=new HashSet<string>();
                // The ray check adapter consumes the exact existing transition
                // schema. Global coordinates on both sides of the actual rebase.
                var frames=new List<string>{"t\tage\tpost\trank\taspect\tquiet\tactive\tpx\tpy\tpz\tcx\tcy\tcz\tfx\tfy\tfz\tperspective\tblend\tmargin\tfov\tyaw\tpitch\tstock"};
                void Save(string stage,Fall z)
                {
                    if(k!=0||!saved.Add(stage))return;
                    ExcursionCueGeometry.Read(z,0,false,marks);
                    CueSnapshot(capture,seed+"-"+route+"-"+stage,z,view,marks,true);
                    var v=z.OutsideFlight;paired.Add(FormattableString.Invariant($"{seed}\t{route}\t{stage}\t{z.Time-v.Start:R}\t{z.WorldX:R}\t{z.Bottom:R}\t{z.Velocity:R}\t{v.LocalArrival:R}"));
                }
                void RecordRays(Fall z,double rest=0)
                {
                    if(k>=2)return;var v=z.OutsideFlight;double age=z.Time-v.Start,after=z.InExcursion?0:z.Time+rest-v.Start-v.Duration;
                    if(after>1.55)return;
                    if(!exported&&z.InExcursion&&age>.14)
                    {
                        view.Present(z,rest);
                        var world=GameObject.All.Where(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null).Select(g=>
                        {var m=g.GetComponent<MeshFilter>().sharedMesh;return new {name=g.name,group=g.transform.parent?.gameObject.name??"",vertices=m.Vertices.Select(p=>(p+g.transform.World).Array).ToArray(),triangles=m.Triangles.ToArray()};}).ToArray();
                        File.WriteAllText(Path.Combine(rays,key+".world.json"),JsonSerializer.Serialize(world));exported=true;
                    }
                    float shift=z.ExcursionGap>0?(float)v.Offset:0;
                    foreach(float ar in ExteriorAspects)
                    foreach(bool quiet in new[]{false,true})
                    {
                        float stockSize=Math.Clamp(Math.Max(7.44f,7.4f/Math.Max(.85f,ar)),6.5f,10.72f);
                        if(z.State==Fall.Phase.Stopped)stockSize-=.79f*(float)Math.Clamp(rest/.46,0,1);
                        var sh=view.Camera(z,rest,ar,quiet,new Vector3(0,(float)z.Bottom-.70f,0),stockSize);
                        var body=z.InExcursion?ExcursionView.PositionOf(v,age,quiet):new ExcursionView.BodyArt((float)z.X,(float)z.Bottom+Fall.BodyHalfHeight,0,0,17);
                        var pr=sh.Project(new Vector3(body.X,body.Y,body.Z),ar);float margin=1-Math.Max(Math.Abs(pr.x),Math.Abs(pr.y));
                        view.Present(z,rest,quiet);bool active=GameObject.All.Any(g=>g.activeInHierarchy&&g.GetComponent<MeshFilter>()!=null);
                        if(active)Check(margin>0&&pr.depth>0,"new turnout centre clipped during real transition");
                        var cam=sh.Position+new Vector3(shift,0,0);
                        frames.Add(FormattableString.Invariant($"{z.Time+rest:R}\t{age:R}\t{after:R}\t{z.SurveyRank}\t{ar:R}\t{(quiet?1:0)}\t{(active?1:0)}\t{body.X+shift:R}\t{body.Y:R}\t{body.Z:R}\t{cam.x:R}\t{cam.y:R}\t{cam.z:R}\t{sh.Forward.x:R}\t{sh.Forward.y:R}\t{sh.Forward.z:R}\t{(sh.Perspective?1:0)}\t{sh.Blend:R}\t{margin:R}\t{sh.Fov:R}\t{sh.Yaw:R}\t{sh.Pitch:R}\t{(active?0:1)}"));rayFrames++;
                    }
                }
                var run=Drop(a.f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
                {
                    if(!launch&&z.CanExcursion(-1))
                    {
                        if(hop)Check(z.Time==launchAt,"paired launches differ");else launchAt=z.Time;
                        Check(a.b.UseExcursion(z,-1,true),"real west launch");launch=true;
                    }
                    if(z.OutsideFlight==null)return;var v=z.OutsideFlight;double age=z.Time-v.Start;
                    if(!z.InExcursion&&age>v.Duration+1.55)return;
                    CheckFrames(z,0);RecordRays(z);
                    var d=ExcursionPilot.Read(z);var m=ExcursionPilot.ReadMomentum(z);checks++;
                    Check(d.Left==z.CanExcursionTurnout&&!d.Right&&m.Actionable==z.CanExcursionMomentum,"turnout HUD not solver-authoritative");
                    Check(!v.TurnoutSelected||!m.Visible&&!m.Actionable,"selected hop still advertises energy lock");
                    ExcursionCueGeometry.Read(z,0,false,marks);ExcursionCueGeometry.Read(z,0,true,quietMarks);
                    maxMarks=Math.Max(maxMarks,marks.Count);Check(marks.Count<=32&&quietMarks.All(x=>x.Kind is ExcursionCueGeometry.Mark.Portal or ExcursionCueGeometry.Mark.Destination),"turnout exceeded line/quiet budget");
                    var points=marks.Where(x=>!x.Dark&&x.Kind==ExcursionCueGeometry.Mark.Destination&&Math.Abs(x.B.y-(v.EndY+.84))<1e-4).Select(x=>x.B.x-v.Offset).ToArray();
                    if(z.InExcursion)
                    {
                        var enamel=marks.Where(x=>!x.Dark&&x.Kind==ExcursionCueGeometry.Mark.Destination&&Math.Abs(x.A.z+2.53)<1e-4).ToArray();
                        bool armed=v.TurnoutSelected&&age<v.TurnoutLipAge,visible=z.CanExcursionTurnout||armed;
                        Check(enamel.Length==(visible?4:0)&&enamel.All(x=>x.Hot==armed&&Math.Abs(x.B.x-v.TurnoutLipX)<1.1),"lip signal shown at an invalid position, time or state");
                        Check(quietMarks.Count(x=>!x.Dark&&x.Kind==ExcursionCueGeometry.Mark.Destination&&Math.Abs(x.A.z+2.53)<1e-4)==enamel.Length,"reduced motion removed actual static waypoint");
                    }
                    if(z.CanExcursionTurnout)
                    {
                        sawReady=true;optionFrames++;var scan=ExcursionPilot.ReadTurnoutSurvey(v);
                        Check(d.Phase==ExcursionPilot.Stage.TurnoutReady&&d.Choices&&d.Meter&&d.LeftCue==scan.Hop&&d.RightCue==scan.Stay&&
                            Math.Abs(d.Remaining-(v.TurnoutWindowEnd-age)/(v.TurnoutWindowEnd-v.TurnoutWindowStart))<1e-4,"choice labels or deadline not actual");
                        Check(points.Length==2&&points.Any(x=>Math.Abs(x-v.TurnoutLandingX)<1e-4)&&points.Any(x=>Math.Abs(x-ExcursionCourse.RoofLane)<1e-4),"roof alternatives not anchored to both exact contact lanes");
                        if(!accepted&&age>=v.TurnoutWindowStart+.15)
                        {
                            Save("choice",z);
                            if(hop)
                            {
                                var preBody=ExcursionView.PositionOf(v,age,false);
                                var pre=ExteriorAspects.SelectMany(ar=>new[]{false,true}.Select(quiet=>view.Camera(z,0,ar,quiet,new Vector3(0,(float)z.Bottom-.70f,0),8))).ToArray();
                                Check(a.b.UseExcursion(z,-1,true)&&v.TurnoutSelected&&!z.CanExcursionMomentum&&!z.CanExcursionTurnout,"focused turnout action/lock exclusivity");accepted=true;
                                var afterBody=ExcursionView.PositionOf(v,age,false);
                                Check(Math.Abs(afterBody.X-preBody.X)<1e-5&&Math.Abs(afterBody.Y-preBody.Y)<1e-5&&Math.Abs(afterBody.Z-preBody.Z)<1e-5&&Math.Abs(afterBody.Roll-preBody.Roll)<1e-5&&Math.Abs(afterBody.Yaw-preBody.Yaw)<1e-5,"arming moved rendered cabinet");
                                int arm=0;
                                foreach(float ar in ExteriorAspects)foreach(bool quiet in new[]{false,true})
                                {
                                    var shot=view.Camera(z,0,ar,quiet,new Vector3(0,(float)z.Bottom-.70f,0),8);var prior=pre[arm++];
                                    var q=shot.Project(new Vector3(afterBody.X,afterBody.Y,afterBody.Z),ar);var old=prior.Project(new Vector3(preBody.X,preBody.Y,preBody.Z),ar);
                                    float delta=Math.Max(Math.Abs(q.x-old.x),Math.Abs(q.y-old.y));maxArmScreenDelta=Math.Max(maxArmScreenDelta,delta);armChecks++;
                                    float dxArm=shot.Position.x-prior.Position.x,dyArm=shot.Position.y-prior.Position.y,dzArm=shot.Position.z-prior.Position.z;float pos=(float)Math.Sqrt(dxArm*dxArm+dyArm*dyArm+dzArm*dzArm), lens=Math.Max(Math.Abs(shot.Fov-prior.Fov),Math.Abs(shot.Size-prior.Size));
                                    maxArmPositionDelta=Math.Max(maxArmPositionDelta,pos);maxArmLensDelta=Math.Max(maxArmLensDelta,lens);
                                    Check(delta<1e-4f&&pos<1e-3f&&lens<1e-4f&&shot.Perspective==prior.Perspective,"same-time arming jerked camera/body position or lens");
                                }
                                foreach(bool quiet in new[]{false,true})
                                {
                                    var previous=ExcursionView.PositionOf(v,v.TurnoutLipAge-.05,quiet);
                                    for(int j=1;j<=12;j++)
                                    {
                                        var next=ExcursionView.PositionOf(v,v.TurnoutLipAge-.05+j/120d,quiet);
                                        double dx=next.X-previous.X,dy=next.Y-previous.Y,dz=next.Z-previous.Z;
                                        float step=(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                                        maxLipRigStep=Math.Max(maxLipRigStep,step);Check(step<.24f&&Math.Abs(next.Roll-previous.Roll)<4,"rig discontinuity at lip (120Hz)");previous=next;
                                    }
                                }
                                ExcursionCueGeometry.Read(z,0,false,marks);
                                Check(marks.Count(x=>!x.Dark&&x.Kind==ExcursionCueGeometry.Mark.Destination&&Math.Abs(x.A.z+2.53)<1e-4&&x.Hot)==4,"actual arm did not turn signal amber");
                                Save("committed",z);
                            }
                        }
                    }
                    if(d.Phase==ExcursionPilot.Stage.TurnoutAhead){noticeFrames++;sawAhead=true;Check(!d.Meter&&!d.Left&&!d.Right,"advance warning looked actionable");}
                    if(d.Phase==ExcursionPilot.Stage.TurnoutCommitted){committedFrames++;Check(v.TurnoutSelected&&!v.TurnoutAirborne(age)&&!d.Choices,"false commitment");}
                    if(d.Phase==ExcursionPilot.Stage.TurnoutHop){hopFrames++;sawHop=true;Check(v.TurnoutAirborne(age)&&!d.Choices,"false airborne cue");}
                    if(v.TurnoutSelected&&z.InExcursion)
                    {
                        var tip=marks.Where(x=>!x.Dark&&x.Kind==ExcursionCueGeometry.Mark.Destination&&Math.Abs(x.B.y-(v.EndY+.72))<1e-4).ToArray();
                        Check(tip.Length==1&&Math.Abs(tip[0].B.x-v.Offset-v.TurnoutLandingX)<1e-4,"committed lane not shown at true roof position");
                    }
                    if(marks.Any(x=>x.Kind==ExcursionCueGeometry.Mark.TurnoutHop))
                    {
                        touchFrames++;Check(v.TurnoutAirborne(age)&&age-v.TurnoutLipAge<.32&&marks.Where(x=>x.Kind==ExcursionCueGeometry.Mark.TurnoutHop).All(x=>Math.Abs(x.A.x-v.TurnoutLipX)<1.2),"premature or displaced lip accent");
                    }
                    if(z.InExcursion&&age>=v.TurnoutLipAge+.5)Save("elapsed",z);
                    if(!z.InExcursion&&d.Phase==ExcursionPilot.Stage.Land)
                    {
                        Check(ExcursionPilot.Arrival(z,0,out var hit,out _)&&hit.Storey==v.Rank&&Math.Abs(hit.X-v.LocalArrival)<1e-8,"landing cue differs from true roof event");
                        landingFrames++;sawArrival=true;Save("landed",z);
                        if(age>=v.Duration+.22)Save("recovery",z);
                    }
                });
                var f=a.f;var flight=f.OutsideFlight;
                Check(launch&&flight!=null&&f.ProvesExcursion()&&sawArrival&&(!hop||accepted==flight.TurnoutSelected),"turnout flight did not complete/prove");
                if(flight.TurnoutAvailable)Check(sawReady&&sawAhead&&(!hop||accepted&&sawHop),"valid turnout not represented through full decision sequence");
                else Check(!accepted&&!sawReady&&!sawHop,"illegal turnout rendered as usable");
                var roof=f.Events.Take(f.Count).First(h=>!h.IsFixture&&h.Storey==flight.Rank);
                result.Add(FormattableString.Invariant($"{seed}\t{route}\t{flight.Rank+1}\t{roof.X:R}\t{roof.Speed:R}\t{roof.Open}\t{roof.Resistance:R}\t{run.Rank+1}\t{run.Credits}"));
                for(int j=1;k<2&&j<=96&&f.Time+ j/60d-flight.Start-flight.Duration<1.55;j++)RecordRays(f,j/60d);
                if(k<2)File.WriteAllLines(Path.Combine(rays,key+".frames.tsv"),frames);
                if(hop&&accepted)verified++;
                view.Dispose();GameObject.All.Clear();
            }
        }
        File.WriteAllLines(Path.Combine(path,"route-outcomes.tsv"),result);File.WriteAllLines(Path.Combine(path,"proof-frames.tsv"),paired);
        Check(verified>0&&optionFrames>0&&noticeFrames>0&&committedFrames>0&&hopFrames>0&&touchFrames>0&&landingFrames>0,"missing full new choice evidence");
        Console.WriteLine($"TURNOUT UI: {count} paired ordinary K seeds, {verified} accepted alternate trajectories, {checks} solver/UI checks; {noticeFrames} advance notice, {optionFrames} true choices, {committedFrames} committed frames, {hopFrames} actual airborne frames, {touchFrames} physically anchored take-off frames, {landingFrames} real receiving outcomes. {CameraFrames-airAtStart} moving/camera projections, {Reduced-quietAtStart} reduced, {CardFrames-cardAtStart} card/body projections / {CardBlocked-blockedAtStart} overlap, four aspect ratios. {rayFrames} exported ray frames. Max {maxMarks}/32 lines. {armChecks} same-tick arming camera comparisons, max normalized delta {maxArmScreenDelta:F5}, camera position Δ {maxArmPositionDelta:F5} m, FOV/size Δ {maxArmLensDelta:F5}, max 120Hz lip rig step {maxLipRigStep:F4} m. No Player pixels claimed.");
        Check(CardBlocked==blockedAtStart,"turnout card overlaps the actual washer");
    }

}

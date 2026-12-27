using System;
using System.IO;
using System.Text.Json;
using System.Globalization;
using DropIt;
using UnityEngine;
internal static partial class StrataAudit
{
    static void RunTryoutUi(string[] a){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;string folder=a.Length>1?a[1]:Path.GetTempPath();Directory.CreateDirectory(folder);
        using var telemetry=new StreamWriter(Path.Combine(folder,"ui-trace.jsonl"));int starts=0,ended=0,esc=0,snaps=0;
        foreach(var size in new[]{(640,480),(1280,720),(1440,900)}){
            var game=Body(Tower(41));var w=new Funds();var e=new Equipment();var beds=new Pieces();var b=Ordinary(game,w,e,beds);var survey=new CampaignSurvey();survey.Layout(game.Stack);var flow=new EconomyFlow(b);
            var ui=new WorkshopView(b,size.Item1,size.Item2);ui.EnableTryout(true);var zero=Vector2.zero;
            Check(!ui.IsShortcut(flow,WorkshopCommand.ShowTimed)&&ui.Pin(flow,BenchPart.Timed)&&!ui.Entry&&!ui.Open(flow,WorkshopCommand.TryTool,zero,false),"offered before first genuine receipt");
            var fired=Drop(game,b,survey,0,false,30,false);Check(fired.Credits==42&&!b.HasSlot,"host starts without buying");
            Check(ui.IsShortcut(flow,WorkshopCommand.ShowPad)&&ui.IsShortcut(flow,WorkshopCommand.ShowTimed)&&!ui.IsShortcut(flow,WorkshopCommand.ShowRam),"first paid receipt grants only sample shortcut");
            var baseline=w.Value;var bit=beds.Bits;var n=game.Count;var clock=game.Time;
            ui.EnableTryout(false);ui.Pin(flow,BenchPart.Timed);Check(!ui.Entry&&!ui.Open(flow,WorkshopCommand.TryTool,zero,false),"legacy/developer leak");ui.EnableTryout(true);
            ui.Pin(flow,BenchPart.Scanner);Check(!ui.Entry&&!ui.Open(flow,WorkshopCommand.TryTool,zero,false),"wrong item");
            Check(ui.Open(flow,WorkshopCommand.None,ui.Button("picktimed"),true)&&!ui.InTryout&&ui.Card==CampaignBench.TimedId&&ui.Entry&&b.Profile.Balance==42&&!b.HasSlot,"title signpost must ONLY inspect the card, not start or buy");
            ui.Pin(flow,BenchPart.Scanner);Check(ui.Open(flow,WorkshopCommand.None,ui.Button("pickpad"),true)&&!ui.InTryout&&ui.Card==CampaignBench.PadId&&ui.Entry,"second signpost");
            void Drive(WorkshopCommand cmd=WorkshopCommand.None,string click=null,bool space=false,bool retry=false,bool F=false,bool speed=false,int arrow=0,bool focus=true,double dt=1d/60){
                ui.DriveTryout(flow,click==null?zero:ui.Button(click),click!=null,cmd,space,retry,F,speed,arrow,dt,focus);}
            foreach(var pick in new[]{(BenchPart.Timed,false),(BenchPart.Pad,false),(BenchPart.Pad,true)}){
                bool timed=pick.Item1==BenchPart.Timed,lane=pick.Item2;string name=timed?"timed":lane?"edge":"centre";
                string pinned=timed?CampaignBench.TimedId:CampaignBench.PadId;
                ui.Pin(flow,pick.Item1);Check(ui.Card==pinned&&ui.Entry&&!ui.Open(flow,WorkshopCommand.None,zero,true),"pinned card or off-target click");
                Application.isFocused=false;Check(ui.Open(flow,WorkshopCommand.TryTool,zero,false)&&!ui.InTryout,"opened on blur");Application.isFocused=true;
                Check(ui.Open(flow,WorkshopCommand.None,ui.Button("open"),true)&&ui.Trial.State==SkillTryout.Stage.Ready,"click never opened card" );starts++;
                Drive(space:true);Drive(cmd:WorkshopCommand.Back);Check(!ui.InTryout&&ui.Card==pinned&&ui.Entry,"abort leaked from workshop or unpinned card");esc++;
                Check(ui.Open(flow,WorkshopCommand.TryTool,zero,false)&&ui.Trial.State==SkillTryout.Stage.Ready,"T not console input");starts++;
                var s=ui.Trial;Check(s.Slow,"default half speed");
                Drive(click:"start");Drive(retry:true);Check(s.State==SkillTryout.Stage.Ready&&s.Body.TimedKeys==0,"R didn't reset before key");
                if(lane)Drive(click:"lane");Check(s.LeftLane==lane,"wrong reference lane");Drive(click:"speed");Check(!s.Slow,"speed toggle");
                if(size.Item1==1280&&timed)File.WriteAllText(Path.Combine(folder,"washer-triangles.json"),JsonSerializer.Serialize(ui.WasherTriangles()));
                void Record(double wall,string flag){if(size.Item1!=1280)return;telemetry.WriteLine(JsonSerializer.Serialize(new{run=name,wall,flag,ui=ui.Dump()}));snaps++;}
                Record(-.4,"ready");Drive(click:"start");Check(s.State==SkillTryout.Stage.Running,"track didn't start");
                double clockStart=s.Body.Time;Drive(F:true,arrow:-1,focus:false,dt:.18);Check(s.Body.Time==clockStart&&s.Body.TimedKeys==0&&s.Body.PadArmedSide==0,"unfocused key or time leakage");
                int k=0;bool tool=false;double wall=0;
                while(s.State==SkillTryout.Stage.Running){var f=s.Body;var g=PressureDial.For(f);var before=f.TimedKeys;
                    if(timed&&f.TimedSight==SkillTryout.Pump&&f.TimedKeys==0){Drive(click:"a");Check(f.TimedKeys==1,"click/bank");}
                    else if(timed&&!tool&&g.Useful&&g.Full){Record(wall,"full");Drive(F:true);tool=true;Check(f.TimedKeys==2,"F/discharge");}
                    else if(!timed&&!tool&&f.CanPad(-1)){Drive(arrow:-1);tool=true;Check(f.PadArmedSide==-1,"direction pad choice");}
                    else Drive();
                    if(k++%2==0||before!=f.TimedKeys||s.State==SkillTryout.Stage.Result)Record(wall,s.State.ToString());wall+=1d/60;Check(wall<15,"UI timing stalled");
                }
                Check(tool&&s.Body.StopFloor==(timed?84:lane?2:171),"UI input not tied to reported actual floor");ended++;
                Drive(click:"start");Check(s.State==SkillTryout.Stage.Ready&&s.Body.Count>0&&s.Body.TimedKeys==0,"click to repeat");
                Drive(click:"back");Check(!ui.InTryout&&ui.Card==pinned&&ui.Entry,"exit must return to the exact card");esc++;
                Check(w.Value.Same(baseline)&&beds.Bits==bit&&e.Value==0&&game.Count==n&&game.Time==clock&&game.State==Fall.Phase.Stopped,"host was modified by UI exercise");
            }
        }
        Console.WriteLine($"PASS actual WorkshopTryoutView: {starts} independent opens, {esc} returns to original pinned card, {ended} full physical input sequences; keyboard and pointer bounds 640x480, 1280x720, 1440x900; {snaps} layout samples. No Unity Player/OS event injection.");
    }
}

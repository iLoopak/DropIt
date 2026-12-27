// Test fixture only. The staging tool copies this file into an isolated QA build.
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    public sealed partial class DropGame
    {
        internal void ProbeK()=>SelectPlayerMode(DropItModeMenu.Mode.Campaign); // same handler as the menu and K
        internal CampaignBench ProbeBench=>bench;
    }
    internal sealed partial class WorkshopView
    {
        internal SkillTryout ProbeRun=>run;
        internal string ProbeLabel=>tryStep.text;
        internal string ProbeHint=>tryStamp.text;
        internal string ProbeBeat=>tryBeat.text;
        internal bool ProbeTrack=>tryTrack.gameObject.activeInHierarchy;
        internal Vector2 ProbeButton(string button)=>Pixels(button switch {"open"=>tryEntry,"start"=>tryGo,"a"=>tryA,"lane"=>tryLane,_=>tryBack}).center;
        internal void ProbePinInsight(EconomyFlow flow){if(!fullTree.Inspect("read.prusvit"))throw new Exception("Průsvit missing");Refresh(flow);}
    }
    internal sealed class WorkshopNativeProbe : MonoBehaviour
    {
        internal static string DataRoot=>Environment.GetEnvironmentVariable("DROPIT_PROBE_DATA");
        const string Mark="DROPIT NATIVE BENCH ";
        static void Check(bool yes,string msg){if(!yes)throw new Exception(msg);}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init(){if(!Application.isBatchMode||!Application.identifier.StartsWith("cz.dropit.skillcheck.qa",StringComparison.Ordinal)||string.IsNullOrEmpty(DataRoot))return;
            var go=new GameObject("Workshop isolated QA");DontDestroyOnLoad(go);go.AddComponent<WorkshopNativeProbe>();}
        static void Report(string msg)=>Debug.Log(Mark+msg);
        static void Capture(Camera camera,string name)
        {
            var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var prior=camera.targetTexture;var active=RenderTexture.active;var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
            try{camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(DataRoot,name+".png"),tex.EncodeToPNG());}
            finally{camera.targetTexture=prior;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);}
        }
        IEnumerator Start(){var test=Run();while(true){object item=null;bool more;
            try{more=test.MoveNext();if(more)item=test.Current;}catch(Exception e){Debug.LogError(Mark+"FAIL "+e);Application.Quit(1);yield break;}
            if(!more)break;yield return item;}Report("PASS");Application.Quit(0);}
        IEnumerator Run(){
            yield return null;
            Report($"boot unity={Application.unityVersion} platform={Application.platform} graphics={SystemInfo.graphicsDeviceType} osFocus={Application.isFocused}");
            Check(Directory.Exists(DataRoot)&&Directory.GetFileSystemEntries(DataRoot).Length==0,"fresh isolated data required");
            var lobby=Object.FindFirstObjectByType<DropGame>();Check(lobby!=null&&lobby.Journey==null,"short mode");lobby.ProbeK();
            DropGame game=null;for(int n=0;n<9600;n++){yield return null;game=Object.FindFirstObjectByType<DropGame>();if(game!=null&&game.Journey!=null)break;}
            Check(game!=null&&game.Journey!=null&&game.Workshop!=null&&game.Sim.Stack.Seed==41,"K did not enter ordinary seed 41");
            // Single driver of the fixed input sequences, never a second Update racing game input.
            game.enabled=false;var sim=game.Sim;var workshop=game.Workshop;var money=game.Economy;var bench=game.ProbeBench;var zero=Vector2.zero;
            void Cmd(WorkshopCommand c)=>game.InputStep(zero,workshop:c);
            void D(WorkshopCommand c=WorkshopCommand.None,string click=null,bool space=false,bool f=false,bool speed=false,int arrow=0,bool focus=true)=>workshop.DriveTryout(money,click==null?zero:workshop.ProbeButton(click),click!=null,c,space,false,f,speed,arrow,1d/60,focus);
            void OpenWorkshop(){Cmd(WorkshopCommand.Toggle);Check(workshop.Visible,"P did not open");if(workshop.Entering)Cmd(WorkshopCommand.Back);}
            void CloseWorkshop(){Cmd(WorkshopCommand.Toggle);Check(!workshop.Visible,"P did not close");}
            void Drop(bool fitted){game.InputStep(zero,space:sim.State==Fall.Phase.Aiming,retry:sim.State==Fall.Phase.Stopped);Check(sim.State==Fall.Phase.Falling,"normal fall never started");
                // Coarse outside the two cues, 120Hz in the ordinary timing section. Input still uses the normal F handler.
                for(int n=0;n<12000&&sim.State==Fall.Phase.Falling;n++){
                    if(fitted&&sim.TimedKeys==0&&sim.TimedSight==SkillTryout.Pump)game.InputStep(zero,impulse:1);
                    if(fitted&&sim.TimedKeys==1&&sim.TimedSight==SkillTryout.Strike&&PressureDial.For(sim).Full)game.InputStep(zero,impulse:1);
                    game.Step(fitted&&sim.OpenedCount>=70&&sim.OpenedCount<=79?1d/120:.10);}
                Check(sim.State==Fall.Phase.Stopped&&money.LastFinish==EconomyFinish.Paid,"ordinary fall not settled");}
            Drop(false);Check(sim.StopFloor==77&&money.Profile.Balance==42,"initial fall/receipt");Report("ordinary K floor=78 cash=42");
            var initial=money.Profile;var contacts=game.Contacts;var time=sim.Time;var inventory=bench.Equipped;
            OpenWorkshop();
            void Return(string id){D(WorkshopCommand.Back);Check(!workshop.InTryout&&workshop.SelectedPartId==id&&workshop.Visible,"Esc leaked or unpinned");
                Check(money.Profile.Balance==42&&money.Profile.Revision==initial.Revision&&money.Profile.Receipt.Attempt==initial.Receipt.Attempt&&bench.Equipped==inventory&&game.Contacts==contacts&&sim.Time==time,"trial altered account, equipped part or parent fall");}
            void Try(string kind,bool slow,bool left){bool timed=kind!="pad";var card=timed?CampaignBench.TimedId:CampaignBench.PadId;
                Cmd(timed?WorkshopCommand.ShowTimed:WorkshopCommand.ShowPad);Check(workshop.SelectedPartId==card&&!workshop.InTryout,"signpost started a run");
                if(kind=="full")game.InputStep(workshop.ProbeButton("open"),press:true);else Cmd(WorkshopCommand.TryTool);
                var trial=workshop.ProbeRun;Check(trial!=null&&trial.State==SkillTryout.Stage.Ready&&trial.Slow,"T did not prepare a half-speed trial");
                if(!slow)D(speed:true);if(left)D(click:"lane");D(click:"start");Check(trial.State==SkillTryout.Stage.Running,"start button");
                var t0=trial.Body.Time;D(f:true,arrow:-1,focus:false);Check(trial.Body.Time==t0&&trial.Body.TimedKeys==0&&trial.Body.PadArmedSide==0,"blur accepted input");
                int shown=0;bool chosen=false;for(int n=0;n<5000&&trial.State==SkillTryout.Stage.Running;n++){
                    var body=trial.Body;var dial=PressureDial.For(body);
                    if(timed&&dial.Useful&&dial.Full&&workshop.ProbeBeat.Contains("TEĎ")){
                        if(shown==0&&kind=="full"&&slow)Capture(game.lens,"DropIt-14-cue");shown++;}
                    if(kind=="abort"){Return(card);Report("abort returns to pinned card / unchanged parent");return;}
                    if(timed&&body.TimedKeys==0&&body.TimedSight==SkillTryout.Pump)D(f:true);
                    else if(!chosen&&timed&&dial.Useful&&(kind=="early"||kind=="full"&&dial.Full||kind=="late"&&dial.Lead<.12)){D(f:true);chosen=true;}
                    else if(!timed&&!chosen&&body.CanPad(-1)){D(arrow:-1);chosen=true;}else D();}
                Check(trial.State==SkillTryout.Stage.Result,"trial never settled");int stop=trial.Body.StopFloor+1;
                Check(stop==(timed?(kind=="full"||kind=="late"?85:78):left?3:172),"wrong "+kind+" stop="+stop);
                if(kind=="full")Check(shown>0,"TEĎ missing from real Unity text");
                bool expectTrack=timed&&chosen;Check(workshop.ProbeTrack==expectTrack,"missing/stale second-stroke trace");
                if(kind=="early"||kind=="full"&&slow||kind=="pad"&&left)Capture(game.lens,"DropIt-14-"+kind);
                Report($"{kind} speed={(slow?"0.5x":"1x")} lane={(left?"left":"center")} stock={trial.StockStop+1} played={stop} lead={trial.ChosenLead:F3} resultTrack={workshop.ProbeTrack} title={workshop.ProbeLabel} hint={workshop.ProbeHint}");Return(card);}
            // Separate from the scripted fixed-delta assertions: let the REAL Player clock/frame loop
            // advance one withheld strike at each speed. Do not render screenshots in these runs.
            IEnumerator MeasureCue(bool half){
                Cmd(WorkshopCommand.ShowTimed);Cmd(WorkshopCommand.TryTool);var trial=workshop.ProbeRun;
                if(!half)D(speed:true);D(space:true);double began=Time.realtimeSinceStartupAsDouble,warning=-1,open=-1,close=-1,maxGap=0,prior=-1;int observed=0;
                while(trial.State==SkillTryout.Stage.Running){yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;var dial=PressureDial.For(trial.Body);
                    if(dial.Useful){if(warning<0)warning=now;if(prior>=0)maxGap=Math.Max(maxGap,now-prior);prior=now;
                        if(dial.Full&&workshop.ProbeBeat.Contains("TEĎ")){if(open<0)open=now;observed++;}else if(open>=0&&close<0)close=now;}
                    bool bank=trial.Body.TimedKeys==0&&trial.Body.TimedSight==SkillTryout.Pump;
                    workshop.DriveTryout(money,zero,false,WorkshopCommand.None,false,false,bank,false,0,Time.unscaledDeltaTime,Application.isFocused);
                    Check(now-began<20,"realtime input did not resolve");}
                Check(warning>=0&&close>open&&open>warning&&observed>=2,"no measurable full interval");
                double seconds=(half?.48:.24);Check(Math.Abs((close-open)-seconds)<=Math.Max(.065,2*maxGap),"rendered cue inconsistent with actual tick cadence");
                Report($"clock speed={(half?"0.5x":"1x")} tell_to_full_ms={1000*(open-warning):F0} full_wall_ms={1000*(close-open):F0} visible_frames={observed} max_frame_gap_ms={1000*maxGap:F0} no_synthetic_delta_or_strike");Return(CampaignBench.TimedId);
            }
            QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            foreach(bool half in new[]{true,false}){var clock=MeasureCue(half);while(clock.MoveNext())yield return clock.Current;}
            Try("abort",true,false);Try("early",false,false);Try("hold",true,false);Try("full",true,false);Try("full",false,false);Try("late",false,false);Try("pad",true,false);Try("pad",false,true);
            // Manually selecting this node is the only shortcut. Actual confirm handlers debit, then equip.
            workshop.ProbePinInsight(money);Cmd(WorkshopCommand.Confirm);Check(money.Profile.Insight&&money.Profile.Balance==34,"Průsvit 8 Cr");
            Cmd(WorkshopCommand.ShowRam);Cmd(WorkshopCommand.Confirm);Check(money.Profile.Balance==18,"Rázová spojka 16 Cr");
            Cmd(WorkshopCommand.ShowTimed);Cmd(WorkshopCommand.Confirm);Cmd(WorkshopCommand.Confirm);Check(money.Profile.Balance==0&&bench.Equipped==BenchPart.Timed,"Na čas purchase / equip");CloseWorkshop();
            Drop(true);Report($"skilled live floor={sim.StopFloor+1} fitted={sim.TimedFitted} keys={sim.TimedKeys} paid={money.Profile.Receipt.Credited} cash={money.Profile.Balance}");Check(sim.StopFloor==84&&money.Profile.Receipt.Credited==3&&money.Profile.Balance==3,"first skilled payout");
            Drop(true);Check(sim.StopFloor==84&&money.Profile.Receipt.Credited==0&&money.Profile.Balance==3,"repeat payout");Report("ordinary purchases 42→0; two live F inputs 78→85; paid +3, repeat +0; final cash 3");
        }
    }
}

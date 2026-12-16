using System;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    public sealed partial class DropGame
    {
        internal DropGameStorySpeech StorySpeech {get;set;}
        internal bool StoryVoiceModal=>startup?.Blocking==true||Workshop?.Visible==true;
        internal bool StoryVoiceGuide=>Workshop?.Visible==true;
        internal bool StoryVoiceAction=>ServicePending||Sim.State==Fall.Phase.Falling&&
            (Sim.CanArm||Sim.Charge==Fall.ChargePhase.Armed||Sim.SideLoan is Fall.SideLoanPhase.Ready or Fall.SideLoanPhase.Moving);
        internal bool StoryCoreCommitted=>core51?.Available==true&&core51.Won&&Wallet?.Core51Public==true;
        internal long StoryCoreAttempt=>StoryCoreCommitted?core51.Profile.Receipt.Attempt:0;
        internal bool StoryCoreSettled=>StoryCoreCommitted&&Economy?.LastFinish==EconomyFinish.Paid&&
            LastCore.HasValue&&Core51Evidence.Matches(Sim,Sim.Stack,LastCore.Value)&&Ending?.Visible==true;
    }

    // Runs only after stock Update has handed off its inputs. Before normal
    // LateUpdate, silence any old line before the Workshop guide can speak.
    // The playing window is still checked by its actual painter every frame.
    [DefaultExecutionOrder(-75)]
    internal sealed class DropGameStorySpeech : MonoBehaviour
    {
        const double HellVoiceSeconds=4.02;
        DropGame game;
        StoryVoicePolicy policy;
        AudioSource bus;
        Subtitle subtitle;
        StoryVoiceSurface audible,printed;
        long serial,hallEpoch,copyEpoch,copyAttempt,winEpoch,winAttempt;
        bool voiceOptIn,finalCaption,ended,guideChanging,wasGuide;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args=Environment.GetCommandLineArgs();
            if(Application.isEditor||Application.isBatchMode||!Has(args,"-campaignSlice")||
                (!Has(args,StoryVoicePolicy.Flag)&&!Has(args,CampaignStoryPrelude.Flag)))return;
            var game=UnityEngine.Object.FindFirstObjectByType<DropGame>();
            if(!game||!game.PreludeReady||!game.isActiveAndEnabled||!game.lens||game.StorySpeech)return;
            var speaker=game.gameObject.AddComponent<DropGameStorySpeech>();
            speaker.game=game;
            speaker.voiceOptIn=StoryVoicePolicy.OptIn(args,game.PreludeReady,false,false);
            speaker.policy=new StoryVoicePolicy(game.StoryCoreCommitted);
            speaker.ended=game.StoryCoreCommitted;
            speaker.finalCaption=Has(args,CampaignStoryPrelude.Flag)&&Has(args,"-campaignCore51Pilot");
            game.StorySpeech=speaker;
        }
        static bool Has(string[] args,string flag)=>Array.IndexOf(args,flag)>=0;
        long Next()=>++serial;
        static double Now=>Time.unscaledTimeAsDouble;

        StoryVoiceBlock Block()
        {
            var b=StoryVoiceBlock.None;
            if(!game||!game.isActiveAndEnabled||!game.PreludeReady)b|=StoryVoiceBlock.NotLive;
            if(!voiceOptIn)b|=StoryVoiceBlock.VoiceOff;
            if(AudioListener.pause||AudioListener.volume<=0)b|=StoryVoiceBlock.Mute;
            if(!Application.isFocused)b|=StoryVoiceBlock.Unfocused;
            if(game)
            {
                if(game.StoryVoiceGuide||guideChanging)b|=StoryVoiceBlock.Guide;
                if(game.StoryVoiceAction)b|=StoryVoiceBlock.InputPriority;
                if(game.StoryVoiceModal)b|=StoryVoiceBlock.Covered;
            }
            return b;
        }

        // Longer only for a possible complete, audible line. No extension
        // of a pause or the play sequence; the source and card still cut at
        // any result, meaningful action, or obstruction.
        internal double HallCaptionSeconds=>Block()==StoryVoiceBlock.None?HellVoiceSeconds:CampaignDispatcherCue.Seconds;
        internal void Hall(bool entering,double seconds)
        {
            if(entering)hallEpoch=Next();
            if(hallEpoch==0||(!entering&&audible!=StoryVoiceSurface.Hell))return;
            var window=Window(StoryVoiceSurface.Hell,hallEpoch,0,seconds,true);
            Play(policy.Present(window,entering?StoryVoiceBeat.DispatcherEntry:StoryVoiceBeat.None,entering),window.Surface);
        }

        internal void Warmup(long attempt,double seconds,in CampaignStoryPrelude.Box copy,Camera camera)
        {
            if(attempt<=0||game.StoryVoiceModal||game.Sim.State!=Fall.Phase.Stopped)
            {Leave(StoryVoiceSurface.Warmup);return;}
            bool newOne=copyAttempt!=attempt;
            if(newOne){copyAttempt=attempt;copyEpoch=Next();}
            bool fit=PaintCaption(StoryVoiceSurface.Warmup,camera,copy,StoryVoiceBeat.InspectorFirstReceipt);
            var window=Window(StoryVoiceSurface.Warmup,copyEpoch,attempt,seconds,fit);
            Play(policy.Present(window,newOne?StoryVoiceBeat.InspectorFirstReceipt:StoryVoiceBeat.None,newOne),window.Surface);
        }

        internal void Leave(StoryVoiceSurface owner)
        {
            if(printed==owner){subtitle?.Hide();printed=StoryVoiceSurface.None;}
            if(audible==owner)Cancel();
        }

        StoryVoiceWindow Window(StoryVoiceSurface surface,long epoch,long attempt,double seconds,bool caption,
            StoryVoiceBlock more=StoryVoiceBlock.None)
            =>new(surface,epoch,attempt,Block()|more,Now,seconds,caption,reduced:game.PreludeQuiet);

        void LateUpdate()
        {
            if(!game||!game.isActiveAndEnabled){Kill();return;}
            bool guide=game.StoryVoiceGuide;
            guideChanging=guide||wasGuide;
            wasGuide=guide;
            var ending=game.Ending;
            var phase=ending?.Phase??EndingPhase.Idle;
            if(audible!=StoryVoiceSurface.None&&
                (Block()!=StoryVoiceBlock.None||
                 audible==StoryVoiceSurface.Hell&&game.Sim.State!=Fall.Phase.Falling||
                 audible==StoryVoiceSurface.Warmup&&game.Sim.State!=Fall.Phase.Stopped||
                 audible==StoryVoiceSurface.EndingWin&&phase!=EndingPhase.Victory))
                Cancel();
            if(!finalCaption)return;
            if(game.StoryCoreCommitted&&!ended)
            {
                ended=true; // Already-won sessions and unqualified claims cannot replay.
                long attempt=game.StoryCoreAttempt;
                if(game.StoryCoreSettled&&phase==EndingPhase.Approach&&attempt>0&&!ending.WasSkipped)
                {
                    winEpoch=Next();winAttempt=attempt;
                    policy.ObserveWin(true,true,Window(StoryVoiceSurface.EndingApproach,winEpoch,winAttempt,0,false));
                }
                else policy.ObserveWin(true,false,default);
            }
            if(winEpoch==0)return;
            if(!game.StoryCoreSettled||game.StoryCoreAttempt!=winAttempt||ending.WasSkipped||
                phase is not (EndingPhase.Approach or EndingPhase.Victory))
            {
                KillEnding();
                return;
            }
            if(phase==EndingPhase.Approach)
            {
                var ready=Window(StoryVoiceSurface.EndingApproach,winEpoch,winAttempt,0,false);
                Play(policy.Present(ready),ready.Surface);
                return;
            }
            // Natural first victory is a new presentation, not a delayed
            // attempt to start a missed line from the approach.
            bool fit=PaintCaption(StoryVoiceSurface.EndingWin,game.lens,default,StoryVoiceBeat.InspectorWin);
            var won=Window(StoryVoiceSurface.EndingWin,winEpoch,winAttempt,double.PositiveInfinity,fit);
            Play(policy.Present(won),won.Surface);
        }

        bool PaintCaption(StoryVoiceSurface kind,Camera camera,in CampaignStoryPrelude.Box copy,StoryVoiceBeat line)
        {
            if(!camera||camera.rect!=new Rect(0,0,1,1)||!Application.isFocused||game.StoryVoiceModal||game.StoryVoiceAction)
            {if(printed==kind){subtitle?.Hide();printed=StoryVoiceSurface.None;}return false;}
            var rt=camera.targetTexture;
            int w=rt?rt.width:camera.pixelWidth,h=rt?rt.height:camera.pixelHeight;
            var safe=rt?new Rect(0,0,w,h):Screen.safeArea;
            // The ending frame keeps its input area, summary and heading.
            // Warmup uses the actual validated left-print rectangle as anchor.
            if(!StorySubtitleFit.Try(kind,w,h,safe.xMin,safe.yMin,safe.xMax,safe.yMax,
                copy.X,copy.Y,copy.Width,copy.Height,out var fit))
            {if(printed==kind){subtitle?.Hide();printed=StoryVoiceSurface.None;}return false;}
            subtitle??=new Subtitle(camera,transform);
            bool shown=subtitle.Show(in fit,kind==StoryVoiceSurface.EndingWin,line);
            printed=shown?kind:StoryVoiceSurface.None;
            return shown;
        }

        void Play(StoryVoiceCommand cmd,StoryVoiceSurface surface)
        {
            if(cmd.Stop)Silence();
            if(cmd.Play==StoryVoiceBeat.None)return;
            if(Block()!=StoryVoiceBlock.None){Cancel();return;}
            var asset=StoryVoiceClip.For(cmd.Play);
            var voice=Resources.Load<AudioClip>(asset.Resource);
            if(!voice||voice.samples!=asset.Frames||voice.channels!=1||voice.frequency!=48000)
            {Cancel();return;}
            if(!bus)
            {
                var channel=new GameObject("DROP IT! · Jeden hlas příběhu");
                channel.transform.SetParent(transform,false);
                bus=channel.AddComponent<AudioSource>();bus.playOnAwake=false;bus.loop=false;
                bus.spatialBlend=0;bus.ignoreListenerPause=false;bus.volume=.68f;
            }
            audible=surface;
            bus.clip=voice;
            bus.Play();
        }

        void KillEnding(){winEpoch=winAttempt=0;Leave(StoryVoiceSurface.EndingWin);Cancel();}
        void Cancel(){policy?.Interrupt();Silence();}
        void Silence(){audible=StoryVoiceSurface.None;if(bus){bus.Stop();bus.clip=null;}}
        void Kill(){Cancel();subtitle?.Hide();printed=StoryVoiceSurface.None;}
        void OnApplicationFocus(bool focused){if(!focused)Kill();}
        void OnApplicationPause(bool paused){if(paused)Kill();}
        void OnDisable()=>Kill();
        void OnDestroy(){Kill();subtitle?.Dispose();if(bus)UnityEngine.Object.Destroy(bus.gameObject);}

        sealed class Subtitle:IDisposable
        {
            readonly Canvas canvas;
            readonly RectTransform box;
            readonly Text words,role;
            static readonly Color32 Ink=new(42,25,46,255),Paper=new(255,235,199,255);
            static readonly string Intro=Line(StoryVoiceBeat.InspectorFirstReceipt), Final=Line(StoryVoiceBeat.InspectorWin);
            static string Line(StoryVoiceBeat cue)=>StoryVoiceClip.For(cue).Caption.Replace(". ",".\n");

            public Subtitle(Camera lens,Transform owner)
            {
                var go=new GameObject("DROP IT! · Revizorův titulek",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));
                go.transform.SetParent(owner,false);
                canvas=go.GetComponent<Canvas>();canvas.worldCamera=lens;canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.planeDistance=1.02f;canvas.pixelPerfect=true;
                var group=go.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
                box=ReceiptUi.Box((RectTransform)go.transform,Vector2.zero,0,0,200,54,"Jedna věta, ne součást dokladu");
                var slab=box.gameObject.AddComponent<InkHudGraphic>();
                slab.style=InkShapeKind.Plate;slab.color=Paper;slab.Ink=Ink;slab.raycastTarget=false;
                role=ReceiptUi.Text(box,12,3,155,17,ReceiptTypography.Bold(),11,"REVIZOR",new Color32(109,46,61,255));
                role.raycastTarget=false;
                words=ReceiptUi.Text(box,12,20,180,47,ReceiptTypography.Bold(),15,"",Ink);
                words.raycastTarget=false;
                Hide();
            }

            public bool Show(in StorySubtitleFit.Box where,bool win,StoryVoiceBeat line)
            {
                if(line is not (StoryVoiceBeat.InspectorFirstReceipt or StoryVoiceBeat.InspectorWin)){Hide();return false;}
                canvas.sortingOrder=win?19:8;
                box.anchoredPosition=new Vector2(where.X,where.Y);box.sizeDelta=new Vector2(where.Width,StorySubtitleFit.Height);
                words.rectTransform.sizeDelta=new Vector2(where.Width-23,47);
                words.text=line==StoryVoiceBeat.InspectorWin?Final:Intro;
                bool fits=words.font&&words.preferredWidth<=words.rectTransform.rect.width+.65f&&
                    words.preferredHeight<=words.rectTransform.rect.height+.65f;
                canvas.enabled=fits;
                return fits;
            }
            public void Hide(){if(canvas)canvas.enabled=false;}
            public void Dispose(){if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);}
        }
    }
}

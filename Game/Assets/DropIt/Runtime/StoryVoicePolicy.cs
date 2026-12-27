using System;

namespace DropIt
{
    internal enum StoryVoiceBeat { None,DispatcherEntry,InspectorFirstReceipt,InspectorWin }
    internal enum StoryVoiceSurface { None,Hell,Warmup,EndingApproach,EndingWin }
    [Flags]
    internal enum StoryVoiceBlock
    {
        None=0,NotLive=1,VoiceOff=2,Mute=4,Unfocused=8,Paused=16,Guide=32,
        InputPriority=64,Covered=128,Skipped=256
    }

    internal readonly struct StoryVoiceClip
    {
        internal readonly string Resource,Caption,Sha256;
        internal readonly int Frames;
        internal double Seconds=>Frames/48000d;
        internal StoryVoiceClip(string stem,string caption,int frames,string hash)
        {Resource="DropIt/StoryVoice/Infinity/"+stem;Caption=caption;Frames=frames;Sha256=hash;}
        internal static StoryVoiceClip For(StoryVoiceBeat beat)=>beat switch
        {
            StoryVoiceBeat.DispatcherEntry=>new("dispecer_prichod","Reklamace věčnosti. Váš pád evidujeme.",184320,
                "aa50dc773dc7947cad501255c5f38eda34de9c983c63e29f70f16ad5e3416868"),
            StoryVoiceBeat.InspectorFirstReceipt=>new("revizor_prvni_uctenka","Ponožku vám neuznám. Kancelář ano.",149760,
                "d74f1b7d17d3188f035d57ec5adbba6c75e27638872f1a9c04ee4692d3725244"),
            StoryVoiceBeat.InspectorWin=>new("revizor_konec","Zboží v pořádku. Obal na odpis.",142080,
                "374ce9d97a038f8b50a3c9d453d34d9a14884778dc97b3281519ff6ee093fb75"),
            _=>default
        };
    }

    // Presentation epoch is local to the renderer/cut (no account ids). A
    // paid receipt and ending additionally carry the current authentic attempt.
    internal readonly struct StoryVoiceWindow
    {
        internal readonly StoryVoiceSurface Surface;
        internal readonly long Epoch,Attempt;
        internal readonly StoryVoiceBlock Block;
        internal readonly double Now,Remaining;
        internal readonly bool Caption,ClipOk,ReducedMotion;
        internal StoryVoiceWindow(StoryVoiceSurface surface,long epoch,long attempt,StoryVoiceBlock block,double now,
            double remaining,bool caption=true,bool clip=true,bool reduced=false)
        {Surface=surface;Epoch=epoch;Attempt=attempt;Block=block;Now=now;Remaining=remaining;Caption=caption;
         ClipOk=clip;ReducedMotion=reduced;}
        internal bool Key=>Epoch>0&&double.IsFinite(Now)&&Now>=0;
        internal bool Clear=>Key&&Block==StoryVoiceBlock.None;
    }


    internal static class StorySubtitleFit
    {
        internal readonly struct Box
        {
            internal readonly int X,Y,Width;
            internal Box(int x,int y,int width){X=x;Y=y;Width=width;}
        }
        internal const int Height=70;
        internal static bool Try(StoryVoiceSurface kind,int width,int height,double left,double bottom,double right,double top,
            int copyX,int copyY,int copyWidth,int copyHeight,out Box output)
        {
            output=default;
            if(width<=0||height<=0||left<0||bottom<0||right>width||top>height||
                !double.IsFinite(left)||!double.IsFinite(bottom)||!double.IsFinite(right)||!double.IsFinite(top)||
                right<=left||top<=bottom)return false;
            int x,y,span;
            if(kind==StoryVoiceSurface.Warmup)
            {
                if(copyX<0||copyY<0||copyWidth<198||copyHeight<1||copyHeight>height||
                   copyWidth>width||copyX>width-copyWidth||copyY>height-copyHeight)return false;
                x=copyX;y=copyY+copyHeight+7;span=copyWidth-3;
            }
            else if(kind==StoryVoiceSurface.EndingWin)
            {
                if(width<640||height<450||width/(double)height<1.28)return false;
                x=(int)Math.Ceiling(Math.Max(.075*width,left+12));y=(int)(.702*height);
                span=(int)Math.Min(276,Math.Min(.37*width,right-x-8));
            }
            else return false;
            if(span<198||x<left+6||y<bottom||x+span+4>right||y+Height+6>top)return false;
            output=new Box(x,y,span);
            return true;
        }
    }

    internal readonly struct StoryVoiceCommand
    {
        internal readonly StoryVoiceBeat Play;
        internal readonly bool Stop;
        internal StoryVoiceCommand(bool stop,StoryVoiceBeat play=StoryVoiceBeat.None){Play=play;Stop=stop;}
    }

    // Only the authored UI supplies authenticated beats. An in-flight
    // portrait, a paid release, or completed event is not a request queue.
    internal sealed class StoryVoicePolicy
    {
        internal const string Flag="-campaignStoryVoice";
        const double HandoffGuard=.08;
        bool hallSpent,warmupSpent,winObserved;
        long winEpoch,winAttempt,playingEpoch,playingAttempt;
        double lastClock=-1,ends;
        StoryVoiceBeat current;

        internal StoryVoicePolicy(bool coreAlreadyWon=false){winObserved=coreAlreadyWon;}
        internal static bool OptIn(string[] args,bool liveFull,bool editor,bool batch)
        {
            bool Has(string f)=>args!=null&&Array.IndexOf(args,f)>=0;
            return liveFull&&!editor&&!batch&&Has("-campaignSlice")&&Has(Flag)&&
                !Has("-campaignMicro")&&!Has("-layoutSeed")&&!Has("-devBoard")&&!Has("-devInfiniteMass")&&!Has("-campaignProof");
        }

        // Cold baseline from already-open ledger. Read its committed Won
        // bit before any play, not a CoreHit/config, camera or victory icon.
        // sticky observed even if focusing, muted, skipping or missing audio.
        internal void ObserveWin(bool committed,bool authentic,StoryVoiceWindow view)
        {
            if(!committed||winObserved)return;
            winObserved=true;
            if(authentic&&view.Clear&&view.Attempt>0&&view.Surface==StoryVoiceSurface.EndingApproach)
            {winEpoch=view.Epoch;winAttempt=view.Attempt;}
        }

        internal StoryVoiceCommand Present(StoryVoiceWindow view,StoryVoiceBeat edge=StoryVoiceBeat.None,bool authenticated=false)
        {
            bool clockOk=view.Key&&view.Now>=lastClock;
            if(!clockOk)return Interrupt();
            lastClock=view.Now;
            bool moving=current!=StoryVoiceBeat.None;
            bool stop=moving&&(!view.Clear||!view.Caption||!view.ClipOk||view.Now>=ends||
                view.Epoch!=playingEpoch||view.Attempt!=playingAttempt||view.Surface!=Target(current));
            if(stop)current=StoryVoiceBeat.None;
            StoryVoiceBeat eligible=StoryVoiceBeat.None;

            // Win authorization can only enter as a natural Approach, in the
            // same presentation when its final still is FIRST visible. Any
            // intervening cover/focus loss/skip/receipt ambiguity discards it.
            if(winEpoch!=0)
            {
                bool exact=view.Epoch==winEpoch&&view.Attempt==winAttempt;
                if(!view.Clear||!exact||view.Surface is not (StoryVoiceSurface.EndingApproach or StoryVoiceSurface.EndingWin))
                    DiscardWin();
                else if(view.Surface==StoryVoiceSurface.EndingWin)
                {DiscardWin();eligible=StoryVoiceBeat.InspectorWin;}
            }

            // InspectorWin is not writable by any ordinary painter or generic
            // ending. The two fewer-priority edges can only be offered now.
            if(authenticated&&edge==StoryVoiceBeat.DispatcherEntry&&!hallSpent&&view.Surface==StoryVoiceSurface.Hell)
            {hallSpent=true;if(eligible==StoryVoiceBeat.None)eligible=edge;}
            if(authenticated&&edge==StoryVoiceBeat.InspectorFirstReceipt&&!warmupSpent&&
                view.Surface==StoryVoiceSurface.Warmup&&view.Attempt>0)
            {warmupSpent=true;if(eligible==StoryVoiceBeat.None)eligible=edge;}

            if(eligible==StoryVoiceBeat.None||moving||!view.Clear||!view.Caption||!view.ClipOk||
                view.Surface!=Target(eligible))return new StoryVoiceCommand(stop);
            // Do not knowingly chop a spoken word to fit a short panel. An
            // indefinite *existing* result hold is allowed; it is not extended.
            double duration=StoryVoiceClip.For(eligible).Seconds;
            if((!double.IsFinite(view.Remaining)&&!(eligible==StoryVoiceBeat.InspectorWin&&double.IsPositiveInfinity(view.Remaining)))||
                view.Remaining<duration+HandoffGuard)
                return new StoryVoiceCommand(stop);
            current=eligible;playingEpoch=view.Epoch;playingAttempt=view.Attempt;ends=view.Now+duration;
            return new StoryVoiceCommand(stop,eligible);
        }

        internal StoryVoiceCommand Interrupt()
        {
            bool stop=current!=StoryVoiceBeat.None;
            current=StoryVoiceBeat.None;DiscardWin();
            return new StoryVoiceCommand(stop);
        }

        void DiscardWin(){winEpoch=winAttempt=0;}
        static StoryVoiceSurface Target(StoryVoiceBeat kind)=>kind switch
        {
            StoryVoiceBeat.DispatcherEntry=>StoryVoiceSurface.Hell,
            StoryVoiceBeat.InspectorFirstReceipt=>StoryVoiceSurface.Warmup,
            StoryVoiceBeat.InspectorWin=>StoryVoiceSurface.EndingWin,
            _=>StoryVoiceSurface.None
        };
    }
}

using System;
using System.Globalization;

namespace DropIt
{
    internal static class FirstMilestoneLaunch
    {
        internal const string Flag="-campaignFirstMilestonePreview";
        internal const uint Seed=162;
        internal enum Intent { Off, Open, Refuse }
        internal static Intent Select(string[] args,bool releaseDesktop)
        {
            if(args==null)return Intent.Off;
            bool requested=false;
            for(int i=1;i<args.Length;i++)
                requested|=args[i]==Flag||args[i]?.StartsWith(Flag+"=",StringComparison.Ordinal)==true;
            if(!requested)return Intent.Off;
            if(!releaseDesktop)return Intent.Refuse;
            int requestCount=0;
            for(int i=1;i<args.Length;i++)
            {
                string a=args[i];
                if(a==Flag){requestCount++;continue;}
                // macOS may add the numeric LaunchServices process token.
                if(a?.StartsWith("-psn_",StringComparison.Ordinal)==true)
                {
                    var p=a.Split('_');
                    if(p.Length==3&&uint.TryParse(p[1],NumberStyles.None,CultureInfo.InvariantCulture,out _)&&
                        uint.TryParse(p[2],NumberStyles.None,CultureInfo.InvariantCulture,out _))continue;
                    return Intent.Refuse;
                }
                switch(a)
                {
                    case "-reducedMotion":
                    case "-noShake":
                    case "-force-metal":
                    case "-popupwindow":
                        break;
                    case "-screen-width":
                    case "-screen-height":
                    case "-screen-fullscreen":
                        if(++i>=args.Length||!int.TryParse(args[i],NumberStyles.None,CultureInfo.InvariantCulture,out int n)||
                            (a=="-screen-fullscreen"?n>1:n<64||n>8192))return Intent.Refuse;
                        break;
                    case "-logFile":
                        if(++i>=args.Length||string.IsNullOrEmpty(args[i])||
                            (args[i]!="-"&&args[i][0]=='-'))return Intent.Refuse;
                        break;
                    default:
                        return Intent.Refuse;
                }
            }
            return requestCount==1?Intent.Open:Intent.Refuse;
        }
    }

    internal readonly struct FirstMilestoneKeys
    {
        internal readonly bool Align,Drop,Retry,Exit,Held;
        internal readonly int AimAxis,Arrow;
        internal FirstMilestoneKeys(bool align=false,bool drop=false,bool retry=false,bool exit=false,bool held=false,
            int aimAxis=0,int arrow=0)
        {Align=align;Drop=drop;Retry=retry;Exit=exit;Held=held;AimAxis=aimAxis;Arrow=arrow;}
    }

    internal readonly struct FirstMilestoneProofReadout
    {
        internal readonly uint Seed;
        internal readonly ulong RouteFingerprint;
        internal readonly bool StarterDone,Cue,Collected,Handoff;
        internal readonly int Opened,Stop,Contacts,Used;
        internal readonly double Depth,ModelSeconds,ReactionSeconds,LeftEdge,RightEdge,CueModelSeconds,AcceptedDelay;
        internal FirstMilestoneProofReadout(FirstMilestone course,FirstMilestone.Session s)
        {
            Seed=course.Deck.Seed;RouteFingerprint=course.Deck.Fingerprint;
            StarterDone=s.StarterCompleted;Cue=s.Pending;Collected=s.Collected;Handoff=s.CurrentHandoff;
            Opened=s.Body.OpenedCount;Stop=s.Body.StopFloor;Contacts=s.Body.Count;Used=s.DirectionTaken;
            Depth=s.Body.Depth;ModelSeconds=s.Body.Time;ReactionSeconds=s.Remaining;
            LeftEdge=course.Approach-FirstMilestone.Tolerance;RightEdge=course.Approach+FirstMilestone.Tolerance;
            CueModelSeconds=s.CueModelSeconds;AcceptedDelay=s.AcceptedDelay;
        }
    }

    // Keyboard/media-independent controller shared by the standalone Unity
    // player and the .NET input proof, not another simulation or tutorial.
    internal sealed class FirstMilestonePreviewInput
    {
        internal enum Change { None, Aim, Drop, Exit }
        internal readonly FirstMilestone.Session Session;
        readonly FirstMilestone course;
        internal FirstMilestoneProofReadout Readout=>new(course,Session);
        bool needNeutral=true;
        internal FirstMilestonePreviewInput(FirstMilestone course){this.course=course;Session=course.NewSession();}

        internal Change Step(double dt,bool focused,bool intro,in FirstMilestoneKeys keys)
        {
            if(!focused)
            {
                needNeutral=true;Session.Frame(0,0,false);
                return Change.None;
            }
            if(keys.Exit){Session.Abort();return Change.Exit;}
            if(intro){needNeutral=true;return Change.None;}
            if(!double.IsFinite(dt)||dt<=0)return Change.None;
            dt=Math.Min(.25,dt);
            // After focus loss, an in-flight clock can resume; the model
            // separately rejects a held arrow until released and pressed again.
            if(Session.Body.State==Fall.Phase.Falling)
            {
                if(!keys.Held&&!keys.Drop&&!keys.Retry&&!keys.Align)needNeutral=false;
                Session.Frame(dt,keys.Arrow is -1 or 1 or 2?keys.Arrow:0); // 2 = both held, never an action
                return Change.None;
            }
            if(needNeutral)
            {
                if(!keys.Held&&!keys.Drop&&!keys.Retry&&!keys.Align)needNeutral=false;
                return Change.None;
            }
            if(keys.Align&&Session.Align())return Change.Aim; // never a trigger or queued drop
            if(keys.Retry&&Session.Retry())return Change.Drop;
            if(keys.AimAxis is -1 or 1)
            {
                Session.Aim(Session.Body.AimX+keys.AimAxis*4.3*dt);
                return Change.Aim;
            }
            if(!keys.Drop)return Change.None;
            if(Session.Body.State==Fall.Phase.Stopped)
            {
                Session.Aim(Session.Body.AimX);
                return Change.Aim;
            }
            return Session.Release()?Change.Drop:Change.None;
        }
    }
}

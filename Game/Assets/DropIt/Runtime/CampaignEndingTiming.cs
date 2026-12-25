using System;

namespace DropIt
{
    internal enum EndingPhase { Idle, Approach, Victory, Release, Done }
    internal enum EndingBeat { Contact, Eject, OrbitHold, Detonation, Win }

    internal readonly struct EndingFrame
    {
        public readonly double Focus, Curtain, Impact, Planet, Flight, Pullback, Blast, Copy;
        public readonly EndingBeat Beat;
        public EndingFrame(EndingBeat beat,double focus,double curtain,double impact,double planet,
            double flight,double pullback,double blast,double copy)
        {
            Beat=beat;Focus=focus;Curtain=curtain;Impact=impact;Planet=planet;
            Flight=flight;Pullback=pullback;Blast=blast;Copy=copy;
        }
    }

    // Positions are normalized separately, sizes and distances in screen heights.
    // Shared by the painter and RawImage so the washer follows the actual drawn
    // route rather than sliding sideways against a changing radius.
    internal readonly struct EndingLayout
    {
        public readonly double PlanetX, PlanetY, Radius, WasherX, WasherY, WasherSize, Spin, ExitAngle;
        public EndingLayout(double x,double y,double rad,double wx,double wy,double size,double spin,double angle)
        { PlanetX=x;PlanetY=y;Radius=rad;WasherX=wx;WasherY=wy;WasherSize=size;Spin=spin;ExitAngle=angle; }
    }

    // Presentation, not campaign state. No campaign RNG, score, attempt, time,
    // persistence or reward state is referenced from here.
    internal sealed class CampaignEndingTiming
    {
        internal const double Seconds=3.12, QuietSeconds=1.62, HeldFrom=1.53, BlastAt=2.09;
        internal const double QuietOrbitAt=.60;
        readonly bool quiet;
        double age;
        bool neutral;
        public EndingPhase Phase {get; private set;}
        public bool Blocking=>Phase is EndingPhase.Approach or EndingPhase.Victory or EndingPhase.Release;
        public bool Quiet=>quiet;
        public bool WasSkipped {get; private set;}
        public bool Ready=>neutral&&Phase==EndingPhase.Victory;
        public CampaignEndingTiming(bool reducedMotion)=>quiet=reducedMotion;

        public bool Begin()
        {
            if(Phase!=EndingPhase.Idle)return false;
            age=0;neutral=false;WasSkipped=false;Phase=EndingPhase.Approach;
            return true;
        }
        public void Reset(){age=0;neutral=false;WasSkipped=false;Phase=EndingPhase.Idle;}
        public void LoseFocus()=>neutral=false;

        public bool Advance(double seconds,bool focused,bool held,bool confirm=false,bool skip=false)
        {
            if(!Blocking)return false;
            if(!focused){LoseFocus();return true;}
            bool edge=confirm||skip;
            if(Phase==EndingPhase.Release)
            {
                // The neutral hand-back frame still belongs to the ending.
                if(!held&&!edge)Phase=EndingPhase.Done;
                return true;
            }
            bool armed=neutral;
            if(!held&&!edge)neutral=true;
            if(Phase==EndingPhase.Approach)
            {
                bool cut=armed&&skip;
                if(cut)WasSkipped=true; // Read-only fact for a post-finale caption/voice; no timing change.
                var dt=double.IsFinite(seconds)?Math.Clamp(seconds,0,.14):0;
                double cap=quiet?QuietSeconds:Seconds;
                age=cut?cap:Math.Min(cap,age+dt);
                if(age+1e-10>=cap)
                {
                    Phase=EndingPhase.Victory;
                    // A skip click/keypress also requires a fresh release before Continue.
                    if(held||edge)neutral=false;
                }
            }
            else if(armed&&(confirm||skip))Phase=EndingPhase.Release;
            return true;
        }

        public EndingFrame Frame
        {
            get
            {
                if(Phase is EndingPhase.Victory or EndingPhase.Release)
                    return new EndingFrame(EndingBeat.Win,quiet?0:1,1,0,1,1,1,1,1);
                if(Phase!=EndingPhase.Approach)return default;
                if(quiet)
                    // Exactly two calm, held frames and then the winner still.
                    // No animation, reframe, bright pulse, changing background, or jitter.
                    return age<QuietOrbitAt
                        ?new EndingFrame(EndingBeat.Contact,0,0,0,0,0,0,0,0)
                        :new EndingFrame(EndingBeat.OrbitHold,0,1,0,1,1,1,0,0);
                var beat=age<.60?EndingBeat.Contact:age<HeldFrom?EndingBeat.Eject:
                    age<BlastAt?EndingBeat.OrbitHold:age<2.66?EndingBeat.Detonation:EndingBeat.Win;
                return new EndingFrame(beat,Ease(age,0,.38),Ease(age,.405,.578),
                    Ease(age,.23,.39)*(1-Ease(age,.433,.562)),Ease(age,.578,.70),
                    Ease(age,.592,1.42),Ease(age,.62,HeldFrom-.01),Ease(age,BlastAt,2.64),Ease(age,2.65,3.10));
            }
        }
        internal static EndingLayout Compose(in EndingFrame f,double aspect)
        {
            double a=SafeAspect(aspect);
            bool wide=a>=1.28;
            // Globe projection and graphic washer share a. All offsets are
            // relative to the same vanishing point in the illustrated shaft.
            double full=Math.Min(.294,.332*a), radius=Lerp(full+.335,full,f.Pullback);
            double end= f.Copy;
            double x=Lerp(wide?.438:.439,wide?.744:.520,end);
            double y=Lerp(wide?.456:.435,wide?.553:.684,end);
            radius=Lerp(radius,Math.Min(wide?.228:.171,.32*a),end);
            double finalSize=Math.Min(.184,.223*a), size=Lerp(.335,finalSize,f.Pullback);
            double angle=Lerp(1.05,.815,Math.Clamp((a-.55)/.76,0,1));
            // At hold, even the conservative spun square is entirely clear.
            double distance=radius*f.Flight+(.065+finalSize*.86)*f.Flight*f.Flight*f.Flight;
            double wx=x+Math.Cos(angle)*distance/a, wy=y+Math.Sin(angle)*distance;
            // Winner card moves the already-cut shards, not the live actor. Park
            // its silhouette clear of the header and of the nearest fragments.
            wx=Lerp(wx,wide?.880:.752,end); wy=Lerp(wy,wide?.821:.842,end);
            size=Lerp(size,finalSize*.83,end);
            // Wind-down makes the hold still and lets the artwork read. No roll
            // is applied in the reduced contact or orbital holds by the caller.
            double spin=-10-38*Math.Sin(f.Flight*Math.PI)*(1-.32*f.Pullback)+23*f.Flight;
            return new EndingLayout(x,y,radius,wx,wy,size,spin,angle);
        }
        internal static double SafeAspect(double a)=>double.IsFinite(a)?Math.Clamp(a,.55,4):1.6;
        internal static double CloseSize(double aspect)=>Math.Max(2.12,2.95/SafeAspect(aspect));
        internal static double FocusX(double aspect)=>SafeAspect(aspect)>=1.28?.680:.525;
        internal static double FocusY(double aspect)=>SafeAspect(aspect)>=1.28?.57:.64;
        static double Lerp(double a,double b,double t)=>a+(b-a)*t;
        static double Ease(double value,double lo,double hi)
        {
            double t=Math.Clamp((value-lo)/(hi-lo),0,1);
            return t*t*(3-2*t);
        }
    }
}

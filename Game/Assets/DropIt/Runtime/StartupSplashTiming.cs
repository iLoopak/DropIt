using System;

namespace DropIt
{
    // Presentation clock and input barrier. It never writes to the game, camera or economy.
    internal enum SplashPhase { NeedNeutral, Ready, Reveal, Release, Done }

    internal readonly struct SplashFrame
    {
        public readonly double Close, Lift, Roll, Yaw, Print, Veil;
        public readonly bool WaitingForRelease;
        public SplashFrame(double close,double lift,double roll,double yaw,double print,double veil=0,bool release=false)
        {
            Close=close;Lift=lift;Roll=roll;Yaw=yaw;Print=print;Veil=veil;
            WaitingForRelease=release;
        }
    }

    internal sealed class StartupSplashTiming
    {
        internal const double RevealSeconds=.60, QuietSeconds=.14;
        readonly bool quiet;
        double ambient, elapsed;
        SplashFrame takeoff;
        public SplashPhase Phase {get; private set;}=SplashPhase.NeedNeutral;
        public bool Blocking=>Phase!=SplashPhase.Done;

        public StartupSplashTiming(bool reducedMotion)=>quiet=reducedMotion;

        // true includes the handing-back frame, so neither the keyup nor one
        // queued keydown can reach DropGame on transition.
        public bool Advance(double dt,bool focused,bool pressed,bool held,bool skip=false)
        {
            if(!Blocking)return false;
            if(!focused)
            {
                if(Phase==SplashPhase.Ready)Phase=SplashPhase.NeedNeutral;
                return true;
            }
            double step=double.IsFinite(dt)?Math.Clamp(dt,0,.14):0;
            switch(Phase)
            {
                case SplashPhase.NeedNeutral:
                    ambient+=step;
                    if(!pressed&&!held)Phase=SplashPhase.Ready;
                    break;
                case SplashPhase.Ready:
                    ambient+=step;
                    if(pressed){takeoff=Title;elapsed=0;Phase=SplashPhase.Reveal;}
                    break;
                case SplashPhase.Reveal:
                    elapsed=skip?(quiet?QuietSeconds:RevealSeconds):elapsed+step;
                    if(elapsed+1e-10>=(quiet?QuietSeconds:RevealSeconds))Phase=SplashPhase.Release;
                    break;
                case SplashPhase.Release:
                    if(!pressed&&!held)Phase=SplashPhase.Done;
                    break;
            }
            return true;
        }

        SplashFrame Title=>quiet?new SplashFrame(1,0,0,0,1):
            new SplashFrame(1,.137+.053*Math.Sin(ambient*2.7),1.85*Math.Sin(ambient*2.1),
                2.15*Math.Sin(ambient*1.89+.44),1);
        public SplashFrame Frame
        {
            get
            {
                if(Phase is SplashPhase.Ready or SplashPhase.NeedNeutral)return Title;
                if(Phase==SplashPhase.Release)return new SplashFrame(0,0,0,0,0,0,true);
                if(Phase==SplashPhase.Done)return default;
                double t=Math.Clamp(elapsed/(quiet?QuietSeconds:RevealSeconds),0,1);
                if(quiet)
                {
                    // One ink dip masks the stationary camera cut, never moving a camera in reduced motion.
                    double veil=1-Math.Abs(t*2-1);
                    return new SplashFrame(t<.5?1:0,0,0,0,t<.5?1:0,veil);
                }
                double settle=1-Smooth(t);
                double overshoot=Math.Sin(t*Math.PI)*Math.Sin(t*Math.PI)*Math.Sin(t*Math.PI*2);
                return new SplashFrame(
                    1-Smooth(t),takeoff.Lift*settle+.115*overshoot,
                    takeoff.Roll*settle-.96*overshoot,takeoff.Yaw*settle,
                    1-Smooth(Math.Clamp((t-.05)/.67,0,1)));
            }
        }

        internal static double CloseSize(double aspect)=>Math.Max(2.42,3.55/SafeAspect(aspect));
        internal static double ViewportX(double aspect)=>SafeAspect(aspect)>=1.18?.678:.5;
        internal static double ViewportY(double aspect)=>SafeAspect(aspect)>=1.18?.56:.704;
        static double SafeAspect(double a)=>double.IsFinite(a)?Math.Clamp(a,.55,4):1.6;
        static double Smooth(double t)=>t*t*(3-2*t);
    }
}

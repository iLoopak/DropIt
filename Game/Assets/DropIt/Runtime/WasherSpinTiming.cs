using System;

namespace DropIt
{
    // Cosmetic only: no Fall reference, time scale, random state, input resources or rewards.
    internal sealed class WasherSpinTiming
    {
        internal enum Mode { Off, Powered, Coasting }
        internal readonly struct Pose
        {
            public readonly Mode Drive;
            public readonly float Drum, Roll, Pitch, Openness;
            public bool Visible=>Drive!=Mode.Off;
            public Pose(Mode drive,double drum,double roll,double pitch,double openness)
            { Drive=drive;Drum=(float)drum;Roll=(float)roll;Pitch=(float)pitch;Openness=(float)openness; }
        }

        public const double CoastSeconds=.92, SpinUpSeconds=.22;
        const double MotorSpeed=510;
        double aimClock,coastAt,releaseAngle,releaseSpeed;
        int direction;
        public Mode State {get; private set;}
        public bool Start(uint seed)
        {
            if(State!=Mode.Off)return false;
            uint h=seed; // the tested phase hash for rank -1 (still on the roof)
            h=unchecked((h^(h>>16))*0x21f0aaadu);
            h=unchecked((h^(h>>15))*0x735a2d97u);
            direction=((h^(h>>15))&1u)==0?-1:1;
            aimClock=0;State=Mode.Powered;
            return true;
        }

        public void Stop()
        {
            State=Mode.Off;aimClock=coastAt=releaseAngle=releaseSpeed=0;
            direction=0;
        }

        public void AdvanceAim(double dt)
        {
            if(State!=Mode.Powered||!double.IsFinite(dt)||dt<=0)return;
            // Keep arguments to trigonometric/render math well behaved even in long aim holds.
            aimClock+=dt;
            if(aimClock>120)aimClock-=Math.Floor((aimClock-60)*MotorSpeed/360)*360/MotorSpeed;
        }

        public bool Release(double simulatedTime)
        {
            if(State!=Mode.Powered||!double.IsFinite(simulatedTime)||simulatedTime<0)return false;
            releaseAngle=PoweredAngle();
            releaseSpeed=MotorSpeed*Smooth(aimClock/SpinUpSeconds);
            coastAt=simulatedTime;
            if(releaseSpeed<1){Stop();return false;}
            State=Mode.Coasting;
            return true;
        }

        public Pose Read(double simTime,bool reducedMotion,bool landed,double clearance)
        {
            if(landed){Stop();return default;}
            if(State==Mode.Off)return default;
            if(State==Mode.Powered)
                return new Pose(State,reducedMotion?0:direction*PoweredAngle(),0,0,
                    reducedMotion?1:Smooth(aimClock/.14));
            if(!double.IsFinite(simTime)||simTime<coastAt)return default;
            double t=simTime-coastAt;
            if(t>=CoastSeconds){Stop();return default;}

            // Analytical friction curve. The clock stops with physics hit pause,
            // not with a render frame count or an artificially slowed fall.
            double u=t/CoastSeconds;
            double room=double.IsFinite(clearance)?Smooth(clearance/.52):0;
            double damp=Math.Min(1,releaseSpeed/MotorSpeed);
            double roll=t<.24?12*Smooth(t/.24):t<.58?12-21*Smooth((t-.24)/.34):-9+9*Smooth((t-.58)/.34);
            double pitch=2.2*Math.Sin(2*Math.PI*u)*Math.Sin(Math.PI*u);
            double angle=releaseAngle+releaseSpeed*CoastSeconds*(u-u*u+u*u*u/3);
            return new Pose(State,reducedMotion?0:direction*Wrap(angle),
                reducedMotion?0:direction*damp*room*roll,reducedMotion?0:room*damp*pitch,
                reducedMotion?1:1-Smooth((t-.78)/.14));
        }

        double PoweredAngle()
        {
            double u=Math.Min(1,aimClock/SpinUpSeconds);
            // Integral of smoothstep(omega) through the spin-up: angle/speed
            // meet the coasting pose exactly at unplug.
            double turns=MotorSpeed*(SpinUpSeconds*(u*u*u-.5*u*u*u*u)+Math.Max(0,aimClock-SpinUpSeconds));
            return Wrap(turns);
        }

        static double Smooth(double t)
        {
            t=Math.Clamp(t,0,1);
            return t*t*(3-2*t);
        }
        static double Wrap(double angle)=>angle%360;
    }

    // Measurements from ArtSource/Wave0/build_wave0.py, expressed in the
    // prefab metre frame. The actual glass is opaque; this preserves it
    // and places a very shallow rotating optical inlay within its bounds.
    internal static class WasherDrumProfile
    {
        internal const float CenterY=-.127f, CenterZ=-.762f, ProjectionDepth=.0035f;
        internal const float Outer=.427f;
        static readonly float[] radius={.059f,.17f,.29f,.39f,.452f,.481f};
        static readonly float[] projection={.275f,.271f,.259f,.236f,.211f,.182f};
        internal static float Front(float r)
        {
            for(int i=1;i<radius.Length;i++)
                if(r<=radius[i])
                {
                    float d=Math.Clamp((r-radius[i-1])/(radius[i]-radius[i-1]),0,1);
                    return -(projection[i-1]+d*(projection[i]-projection[i-1]));
                }
            return -projection[projection.Length-1];
        }
    }
}

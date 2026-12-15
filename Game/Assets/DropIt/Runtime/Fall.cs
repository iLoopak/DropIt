using System;

namespace DropIt
{
    // One deterministic swept body. Distances are in metres, vertical velocity is signed down.
    public sealed class Fall
    {
        public enum Phase { Aiming, Falling, Stopped }
        public enum BoardPlacement { Left = -1, Off = 0, Right = 1 }
        public readonly struct Bounce
        {
            public readonly double X, Time;
            public readonly BoardPlacement Board;
            public Bounce(double x, double time, BoardPlacement board)
            {
                X=x; Time=time; Board=board;
            }
        }
        public readonly struct Impact
        {
            public readonly int Floor; // -1 is the folding tabletop, 0..2 are slabs
            public readonly double X, Time, Speed, Energy, Resistance;
            public readonly bool Open, Bypassed;
            public double Left => Open ? Bypassed?Energy:Math.Max(0,Energy-Resistance) : 0;
            public Impact(int floor,double x,double time,double speed,double resistance,bool bypass=false)
            {
                Floor=floor; X=x; Time=time; Speed=speed; Energy=.5*speed*speed;
                Resistance=resistance; Bypassed=bypass; Open=bypass||Energy+1e-8>=resistance;
            }
        }

        public const int LowestFloor=2;
        public const double G=3, Limit=8, Step=1d/120, Start=6, Spacing=6, Desk=1.15;
        public const float AimLimit=3.0f, Edge=2.25f, Side=2.4f, BodyHalfHeight=1.05f;
        public const double BoardPlane=-3.42, BoardKick=1.57, BoardTravel=3.60;
        public const double BoardReach=.80, OuterSeamHalf=.34, OuterSeamResistance=8.30;
        public static readonly double ReboundTime=TimeToFall(BoardPlane+Spacing,-BoardKick);
        public static double BoardCentre(BoardPlacement board)=>(int)board*.16;
        public static bool WouldRebound(BoardPlacement board,double x)
            => board!=BoardPlacement.Off && Math.Abs(x-BoardCentre(board))<=BoardReach;
        public static double BoardPreviewX(BoardPlacement board,double x)=>x+(int)board*BoardTravel;
        public static bool IsOuterSeam(double x)=>Math.Abs(Math.Abs(x)-BoardTravel)<=OuterSeamHalf;

        public TowerLayout Layout { get; private set; }
        public bool DeveloperMass { get; private set; }
        public Phase State { get; private set; }
        public BoardPlacement Board { get; private set; }
        public bool Bounced { get; private set; }
        public double AimX { get; private set; }
        public double X { get; private set; }
        public double Bottom { get; private set; }
        public double Velocity { get; private set; }
        public double Time { get; private set; }
        public double Held { get; private set; }
        public int Count { get; private set; }
        public int OpenMask { get; private set; }
        public int StopFloor { get; private set; }
        public bool TouchesDesk => Layout.TouchesDesk(X);
        public bool HitPause=true;
        public readonly Impact[] Events=new Impact[4];
        public event Action<Impact> Contact;
        public event Action<Bounce> Rebounded;
        public event Action<double,double> Position; // time, bottom; spacing <= 8 / 120 m
        int next;
        double remainder, lateral;

        public Fall() { Aim(0); }
        public bool SetLayout(TowerLayout layout, bool developerMass=false)
        {
            if(State==Phase.Falling)return false;
            Layout=layout;DeveloperMass=developerMass;
            Board=BoardPlacement.Off;
            Aim(0);
            return true;
        }
        public void Aim(double x)
        {
            if (State==Phase.Falling) return; // no steering and no in-air reset
            State=Phase.Aiming;
            X=AimX=Math.Max(-AimLimit,Math.Min(AimLimit,x));
            Time=Velocity=remainder=Held=lateral=0; Bottom=Start;
            Bounced=false;
            StopFloor=-1; next=TouchesDesk ? -1 : 0;
            Count=OpenMask=0;
        }
        public bool PlaceBoard(BoardPlacement board)
        {
            if(State!=Phase.Aiming||Layout.Procedural||DeveloperMass||(int)board < -1||(int)board > 1)return false;
            Board=board;
            return true;
        }
        public bool Release()
        {
            if(State!=Phase.Aiming) return false;
            State=Phase.Falling;
            return true;
        }
        public bool Retry()
        {
            if(State!=Phase.Stopped) return false;
            Aim(AimX); return Release();
        }

        // A hold consumes wall time only. Splitting at a contact keeps old and new velocity
        // in their own intervals; a stall cannot skip even a thin obstruction.
        public void Tick(double elapsed)
        {
            if(State!=Phase.Falling || elapsed<=0 || double.IsNaN(elapsed)||double.IsInfinity(elapsed))return;
            remainder+=elapsed;
            while(State==Phase.Falling)
            {
                if(Held>0)
                {
                    double use=Math.Min(remainder,Held);
                    remainder-=use; Held-=use;
                }
                if(remainder+1e-12<Step) break;
                remainder=Math.Max(0,remainder-Step);
                Advance(Step);
            }
        }
        static double TimeToFall(double d,double v)
        {
            double toCap=Math.Max(0,(Limit-v)/G);
            double coast=v*toCap+.5*G*toCap*toCap;
            return d<=coast ? (Math.Sqrt(v*v+2*G*d)-v)/G : toCap+(d-coast)/Limit;
        }

        double SecondSlabResistance(double x)
        {
            if(Layout.Procedural)return Layout.AtSeam(x)?TowerLayout.WeakResistance:TowerLayout.RegularResistance;
            if(IsOuterSeam(x))return OuterSeamResistance;
            double offset=Math.Abs(x);
            return offset>=Edge&&offset<=AimLimit?18:24;
        }

        void Advance(double t)
        {
            while (t>1e-12 && State==Phase.Falling)
            {
                // The board is a swept contact only if the vertical path crosses it.
                // A miss never even subdivides the fixed step, so Wave 0 is unchanged.
                bool paddle=next==1&&!Bounced&&WouldRebound(Board,X);
                double target=paddle?BoardPlane:next<0?Desk:-Spacing*next;
                double before=Velocity;
                double toCap=Math.Max(0,(Limit-before)/G);
                double until=TimeToFall(Math.Max(0,Bottom-target),before);
                double used=Math.Min(until,t);
                double accel=Math.Min(toCap,used);
                Bottom-=before*accel+.5*G*accel*accel+Limit*(used-accel);
                if(lateral!=0)X+=lateral*used;
                Velocity=Math.Min(Limit,before+G*accel);
                Time+=used; t-=used;
                bool reached=until<=used+1e-12;
                if(reached)Bottom=target;
                Position?.Invoke(Time,Bottom);
                if(!reached) continue;
                if(paddle)
                {
                    Bounced=true;
                    Velocity=-BoardKick;
                    // Identical impulse for every contact on this side: no snapping
                    // or steering. Off-centre aim shifts the entire exit arc.
                    lateral=(int)Board*BoardTravel/ReboundTime;
                    Rebounded?.Invoke(new Bounce(X,Time,Board));
                    continue;
                }
                if(next==1)lateral=0;
                double resistance=next<0?2:next==0?12:next==1?SecondSlabResistance(X):34;
                // Even in the debug run, stop at the lowest authored surface.
                // Bypassing the intermediate obstacle conserves finite kinetic energy.
                var hit=new Impact(next,X,Time,Velocity,resistance,DeveloperMass&&next<LowestFloor);
                Events[Count++]=hit;
                if(hit.Open)
                {
                    Velocity=Math.Sqrt(2*hit.Left);
                    if(next>=0) OpenMask|=1<<next;
                    if(next>=0&&HitPause)Held=.022;
                    next++;
                }
                else
                {
                    StopFloor=next; State=Phase.Stopped; Velocity=0;
                }
                Contact?.Invoke(hit);
            }
        }
    }
}

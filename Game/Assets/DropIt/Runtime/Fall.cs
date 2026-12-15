using System;

namespace DropIt
{
    // One deterministic swept body. All distances in metres, all speeds positive downwards.
    public sealed class Fall
    {
        public enum Phase { Aiming, Falling, Stopped }
        public readonly struct Impact
        {
            public readonly int Floor; // -1 is the folding tabletop, 0..2 are slabs
            public readonly double X, Time, Speed, Energy, Resistance;
            public readonly bool Open;
            public double Left => Open ? Math.Max(0, Energy - Resistance) : 0;
            public Impact(int floor,double x,double time,double speed,double resistance)
            {
                Floor=floor; X=x; Time=time; Speed=speed; Energy=.5*speed*speed;
                Resistance=resistance; Open=Energy+1e-8 >= resistance;
            }
        }

        public const double G=3, Limit=8, Step=1d/120, Start=6, Spacing=6, Desk=1.15;
        public const float AimLimit=3.0f, Edge=2.25f, Side=2.4f, BodyHalfHeight=1.05f;
        public Phase State { get; private set; }
        public double X { get; private set; }
        public double Bottom { get; private set; }
        public double Velocity { get; private set; }
        public double Time { get; private set; }
        public double Held { get; private set; }
        public int Count { get; private set; }
        public int OpenMask { get; private set; }
        public int StopFloor { get; private set; }
        public bool TouchesDesk => Math.Abs(X) < Edge;
        public bool HitPause=true;
        public readonly Impact[] Events=new Impact[4];
        public event Action<Impact> Contact;
        public event Action<double,double> Position; // time, bottom; spacing <= 8 / 120 m
        int next;
        double remainder;

        public Fall() { Aim(0); }
        public void Aim(double x)
        {
            if (State==Phase.Falling) return; // no steering and no in-air reset
            State=Phase.Aiming; X=Math.Max(-AimLimit,Math.Min(AimLimit,x));
            Time=Velocity=remainder=Held=0; Bottom=Start;
            StopFloor=-1; next=TouchesDesk ? -1 : 0;
            Count=OpenMask=0;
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
            Aim(X); return Release();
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
        void Advance(double t)
        {
            while (t>1e-12 && State==Phase.Falling)
            {
                double target=next<0 ? Desk : -Spacing*next;
                double before=Velocity;
                double toCap=Math.Max(0,(Limit-before)/G);
                double coast=before*toCap+.5*G*toCap*toCap;
                double d=Math.Max(0,Bottom-target);
                double until=d<=coast ? (Math.Sqrt(before*before+2*G*d)-before)/G : toCap+(d-coast)/Limit;
                double used=Math.Min(until,t);
                double accel=Math.Min(toCap,used);
                Bottom-=before*accel+.5*G*accel*accel+Limit*(used-accel);
                Velocity=Math.Min(Limit,before+G*accel);
                Time+=used; t-=used;
                bool reached=until<=used+1e-12;
                if(reached)Bottom=target;
                Position?.Invoke(Time,Bottom);
                if(!reached) continue;
                double resistance=next<0?2 : next==0?12 : next==1?(TouchesDesk?24:18):34;
                var hit=new Impact(next,X,Time,Velocity,resistance);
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

using System;

namespace DropIt
{
    // One deterministic swept body. Distances are in metres, vertical velocity is signed down.
    public sealed class Fall
    {
        public enum Phase { Aiming, Falling, Stopped }
        public enum ChargePhase { Off, Ahead, Missed, Ready, Armed, Spent }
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
            public readonly int Floor, Storey; // Floor=-1 for a fixture; Storey always identifies its bay.
            public bool IsFixture=>Floor<0;
            public readonly double X, Time, Speed, Energy, Resistance, NominalResistance;
            public readonly bool Open, Bypassed, Boosted;
            public double Left => Open ? Bypassed?Energy:Math.Max(0,Energy-Resistance) : 0;
            public Impact(int floor,double x,double time,double speed,double resistance,bool bypass=false,int storey=-1,bool boost=false)
            {
                Floor=floor; Storey=storey>=0?storey:Math.Max(0,floor); X=x; Time=time; Speed=speed; Energy=.5*speed*speed;
                NominalResistance=resistance;
                Boosted=boost;
                Resistance=boost?MassPickup.EffectiveResistance(resistance):resistance;
                Bypassed=bypass; Open=bypass||Energy+1e-8>=Resistance;
            }
        }

        public const int LowestFloor=2;
        public const double G=3, Limit=8, Step=1d/120, Start=6, Spacing=6, Desk=1.15;
        public static double SlabY(int storey)=>-Spacing*storey;
        public static double DepthAt(double bottom)=>Start-bottom;
        public static double BottomAt(double depth)=>Start-depth;
        public double Depth=>DepthAt(Bottom);
        public double MaxDepth=>DepthAt(SlabY(LowestAuthoredFloor));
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
        public TowerStack Stack { get; private set; }
        public int LowestAuthoredFloor=>Stack?.LowestAuthoredFloor??LowestFloor;
        public double NextSurface=>State==Phase.Stopped?Bottom:SlabY(stackFloor)+(stackFixture?Desk:0);
        public bool DeveloperMass { get; private set; }
        SupportSockets sockets;
        int seenSockets;
        internal bool ExtendedSupport {get; private set;}
        public MassPickup Pickup=>sockets.First;
        internal int PickupCount=>sockets.Count;
        internal MassPickup PickupAt(int i)=>sockets.At(i);
        internal bool PickupVisible(int i)=>sockets.At(i).Enabled&&Charge==ChargePhase.Ahead
            &&State!=Phase.Stopped&&(seenSockets&(1<<i))==0;
        public ChargePhase Charge { get; private set; }
        public bool CanArm=>State==Phase.Falling&&Charge==ChargePhase.Ready&&stackFloor<LowestAuthoredFloor;
        public bool ArmCharge()
        {
            if(!CanArm)return false;
            Charge=ChargePhase.Armed;
            return true;
        }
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
        // Old three-floor proof API, not the storage format of the tower.
        public int OpenMask
        {
            get
            {
                int bits=0;
                for(int i=0;i<Math.Min(31,LowestAuthoredFloor+1);i++)if(opened[i])bits|=1<<i;
                return bits;
            }
        }
        public bool IsOpen(int floor)=>floor>=0&&floor<=LowestAuthoredFloor&&opened[floor];
        public int OpenedCount {get; private set;}
        bool[] opened=new bool[LowestFloor+1];
        public int StopFloor { get; private set; }
        public bool TouchesDesk => Stack!=null?Stack[0].TouchesFixture(X):Layout.TouchesDesk(X);
        public bool HitPause=true;
        public Impact[] Events {get; private set;}=new Impact[4];
        public event Action<Impact> Contact;
        public event Action<Bounce> Rebounded;
        public event Action<double,double> Position; // time, bottom; spacing <= 8 / 120 m
        int next, stackFloor;
        bool stackFixture;
        double remainder, lateral;

        public Fall() { Aim(0); }
        public bool SetLayout(TowerLayout layout, bool developerMass=false)
        {
            if(State==Phase.Falling)return false;
            Layout=layout;Stack=null;DeveloperMass=developerMass;sockets=default;
            ExtendedSupport=false;
            Board=BoardPlacement.Off;
            Aim(0);
            return true;
        }
        public bool SetStack(TowerStack stack,bool developerMass=false,bool allowPickup=false,bool allowExtendedSupport=true)
        {
            if(stack==null||State==Phase.Falling)return false;
            Stack=stack;Layout=default;DeveloperMass=developerMass;
            ExtendedSupport=allowExtendedSupport&&stack.Recipe==TowerRecipe.MixedResidential;
            sockets=!developerMass&&allowPickup?(ExtendedSupport?stack.Support:stack.LegacySupport):default;
            Board=BoardPlacement.Off;
            if(Events.Length<stack.FloorCount*2)Events=new Impact[stack.FloorCount*2];
            if(opened.Length<stack.FloorCount)opened=new bool[stack.FloorCount];
            Aim(0);
            return true;
        }
        internal bool ForcePickupForProof(double x)
        {
            if(State!=Phase.Aiming||DeveloperMass||Stack==null||!double.IsFinite(x)||Math.Abs(x)>AimLimit)return false;
            sockets=new SupportSockets(MassPickup.AtProofSocket(x),default);
            seenSockets=0;
            Charge=ChargePhase.Ahead;
            return true;
        }

        public void Aim(double x)
        {
            if (State==Phase.Falling) return; // no steering and no in-air reset
            State=Phase.Aiming;
            X=AimX=Math.Max(-AimLimit,Math.Min(AimLimit,x));
            Time=Velocity=remainder=Held=lateral=0; Bottom=Start;
            Bounced=false;
            Charge=Pickup.Enabled?ChargePhase.Ahead:ChargePhase.Off;
            seenSockets=0;
            StopFloor=-1; next=TouchesDesk ? -1 : 0;
            stackFloor=0; stackFixture=Stack!=null&&Stack[0].TouchesFixture(X);
            Count=OpenedCount=0;Array.Clear(opened,0,opened.Length);
        }
        public bool PlaceBoard(BoardPlacement board)
        {
            if(State!=Phase.Aiming||Stack!=null||Layout.Procedural||DeveloperMass||(int)board < -1||(int)board > 1)return false;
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

        // A single continuous sweep is shared with the three-floor fixture.
        bool AdvanceTo(double target,ref double t)
        {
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
            return reached;
        }

        void VisitSupport(int storey,double before)
        {
            // No fake collision or extra fixed-step split. One stock unit per
            // fall, even if a future lateral ability moves between routes.
            for(int i=0;i<sockets.Count;i++)
            {
                var socket=sockets.At(i);
                int bit=1<<i;
                if((seenSockets&bit)!=0||socket.Storey!=storey||
                    before<socket.SweepY||Bottom>socket.SweepY)continue;
                seenSockets|=bit;
                if(!socket.LinesUp(X))continue;
                Charge=ChargePhase.Ready;
                return;
            }
            if(seenSockets==(1<<sockets.Count)-1)Charge=ChargePhase.Missed;
        }

        void AdvanceStack(double t)
        {
            while(t>1e-12&&State==Phase.Falling)
            {
                int bay=stackFloor;
                bool fixture=stackFixture;
                var module=Stack[bay];
                double before=Bottom;
                bool reached=AdvanceTo(SlabY(bay)+(fixture?Desk:0),ref t);
                // Observe the actual swept segment. No extra physics step, no
                // rounding change, and no contact inserted for passing the pickup.
                if(Charge==ChargePhase.Ahead&&OpenedCount>=MassPickup.WarmupSlabs)
                {
                    if(ExtendedSupport)VisitSupport(bay,before);
                    else if(before>=MassPickup.BottomPlane&&Bottom<=MassPickup.BottomPlane)
                        Charge=Pickup.LinesUp(X)?ChargePhase.Ready:ChargePhase.Missed;
                }
                if(!reached)continue;
                bool charge=!fixture&&bay<LowestAuthoredFloor&&Charge==ChargePhase.Armed;
                if(charge)Charge=ChargePhase.Spent;
                double resistance=fixture?module.FixtureResistance:module.Resistance(X);
                var contact=new Impact(fixture?-1:bay,X,Time,Velocity,resistance,
                    DeveloperMass&&bay<Stack.LowestAuthoredFloor,bay,charge);
                Events[Count++]=contact;
                if(contact.Open&&bay<Stack.LowestAuthoredFloor)
                {
                    Velocity=Math.Sqrt(2*contact.Left);
                    if(fixture)stackFixture=false;
                    else
                    {
                        opened[bay]=true;OpenedCount++;
                        stackFloor++;
                        stackFixture=Stack[stackFloor].TouchesFixture(X);
                        if(HitPause)Held=.022;
                    }
                }
                else
                {
                    StopFloor=bay; State=Phase.Stopped; Velocity=0;
                }
                Contact?.Invoke(contact);
            }
        }

        void Advance(double t)
        {
            if(Stack!=null){AdvanceStack(t);return;}
            while (t>1e-12 && State==Phase.Falling)
            {
                // A miss never even subdivides the fixed step, so Wave 0 is unchanged.
                bool paddle=next==1&&!Bounced&&WouldRebound(Board,X);
                double target=paddle?BoardPlane:next<0?Desk:-Spacing*next;
                if(!AdvanceTo(target,ref t))continue;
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
                    if(next>=0){opened[next]=true;OpenedCount++;}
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

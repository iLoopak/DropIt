using System;

namespace DropIt
{
    // Only the normal campaign may attach its settled, immutable map of
    // destructible formations. The mover owns changes made during this fall.
    internal interface IStrataCourse
    {
        int Initial {get;}
        bool Lip(int rank,double x,int bits,out int bit,out double resistance);
        bool NeedsPulse(int rank,int bits,int bit);
        double Slab(int rank,int bits,double original);
    }

    // One deterministic swept body. Distances are in metres, vertical velocity is signed down.
    public sealed partial class Fall
    {
        public enum Phase { Aiming, Falling, Stopped }
        public enum ChargePhase { Off, Ahead, Missed, Ready, Armed, Spent }
        internal enum SideLoanPhase { Off, Ahead, Ready, Moving, Spent }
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
            public readonly bool Open, Bypassed, Boosted, IsCoreTarget;
            public readonly int StrataBit;
            public double Left => Open ? Bypassed?Energy:Math.Max(0,Energy-Resistance) : 0;
            public Impact(int floor,double x,double time,double speed,double resistance,bool bypass=false,int storey=-1,bool boost=false,bool coreTarget=false,int strataBit=0)
            {
                StrataBit=strataBit;
                Floor=floor; Storey=storey>=0?storey:Math.Max(0,floor); X=x; Time=time; Speed=speed; Energy=.5*speed*speed;
                NominalResistance=resistance;
                Boosted=boost;IsCoreTarget=coreTarget;
                Resistance=boost?MassPickup.EffectiveResistance(resistance):resistance;
                Bypassed=bypass; Open=bypass||Energy+1e-8>=Resistance;
            }
        }

        // A garage start is a new fall, not a restored roof trajectory. No
        // skipped slab is marked open and no hit is inserted into Events.
        internal const double HoistHeight=2.90,HoistSpeed=2.35;
        internal int LaunchRank {get;private set;}
        internal int SurveyRank=>LaunchRank+OpenedCount;
        internal IStrataCourse Strata {get;private set;}
        internal int NewStrata {get;private set;}
        int pulsed;
        double[] pulseTimes;
        int PulseCandidate()
        {
            if(Strata==null||State!=Phase.Falling)return 0;int bits=Strata.Initial|NewStrata;
            for(int i=stackFloor;i<=Math.Min(stackFloor+2,LowestAuthoredFloor);i++)
                if(Strata.Lip(i,X,bits,out int bit,out _)&&Strata.NeedsPulse(i,bits,bit)&&(pulsed&bit)==0&&
                    (i>stackFloor||Bottom>Stack.SurfaceY(i,X)+Desk+.02))return bit;
            return 0;
        }
        internal bool CanPulseStrata=>PulseCandidate()!=0;
        internal bool PendingStrata=>State==Phase.Falling&&(pulsed&~NewStrata)!=0;
        internal bool PulseStrata()
        {
            int b=PulseCandidate();if(b==0)return false;
            pulsed|=b;pulseTimes??=new double[30];pulseTimes[BitIndex(b)]=Time;return true;
        }
        static int BitIndex(int bit){int i=0;while(bit>1){bit>>=1;i++;}return i;}
        internal bool ProvesPulse(int bit,double contact)=>bit>0&&(pulsed&bit)!=0&&pulseTimes!=null&&
            pulseTimes[BitIndex(bit)]>=0&&pulseTimes[BitIndex(bit)]<contact;
        bool StructuralLip(int rank,out int bit,out double cost)=>StructuralLip(rank,X,out bit,out cost);
        bool StructuralLip(int rank,double x,out int bit,out double cost)
        {
            bit=0;cost=0;if(Strata==null)return false;
            int bits=Strata.Initial|NewStrata;
            return Strata.Lip(rank,x,bits,out bit,out cost)&&(!Strata.NeedsPulse(rank,bits,bit)||(pulsed&bit)!=0);
        }
        internal bool BindStrata(IStrataCourse course)
        {
            if(State==Phase.Stopped||Time!=0||Count!=0||OpenedCount!=0||DeveloperMass||
                Stack?.Recipe!=TowerRecipe.CampaignSlice||Stack.Campaign?.DetachedCore!=true)return false;
            Strata=course;NewStrata=pulsed=0;return true;
        }
        internal double LaunchBottom=>LaunchRank==0?Start:Stack.BedY(LaunchRank)+HoistHeight;
        internal static int GarageBerth(TowerStack tower)
        {
            if(tower?.Recipe!=TowerRecipe.CampaignSlice||tower.Campaign?.DetachedCore!=true||
                tower.FloorCount!=382)return 0;
            var garage=tower.Campaign.At(CampaignPhase.Garage);
            // Three actual multi-lane structural braces in the garage band.
            // Picking the berth never chooses an exit or the winning lane.
            int rank=garage.First+4+7*(int)((unchecked(tower.Seed*2654435761u)>>16)%3);
            if(rank>garage.Last)return 0;var floor=tower[rank];
            return floor.Material==FloorMaterial.Braced&&floor.WeakMask!=0&&floor.Fixture==FloorFixture.None&&
                tower.BayHeight(rank)>=HoistHeight+2*BodyHalfHeight+.75?rank:0;
        }
        internal bool SetGarageLaunch(int rank)
        {
            if(State==Phase.Falling||DeveloperMass||Stack==null||GarageBerth(Stack)==0||
                rank!=0&&rank!=GarageBerth(Stack))return false;
            LaunchRank=rank;sockets=default;campaignRaz=default;CampaignRazPreview=BenchStrike=ExtendedSupport=false;
            Aim(AimX);return true;
        }

        public const int LowestFloor=2;
        public const double G=3, Limit=8, Step=1d/120, Start=6, Spacing=6, Desk=1.15;
        public static double SlabY(int storey)=>-Spacing*storey;
        public static double DepthAt(double bottom)=>Start-bottom;
        public static double BottomAt(double depth)=>Start-depth;
        public double Depth=>DepthAt(Bottom);
        public double MaxDepth=>DepthAt(Stack?.SurfaceY(LowestAuthoredFloor,AimLimit)??SlabY(LowestAuthoredFloor));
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
        public double NextSurface=>State==Phase.Stopped?Bottom:(Stack?.SurfaceY(stackFloor,X)??SlabY(stackFloor))+
            ((Stack!=null&&NextFixture(Stack[stackFloor],stackFloor))?Desk:0);
        // Borrow one quick displacement in the isolated Mixed24 pilot.
        // This records a command, not a held-key input or a new lateral force
        // added to the tower. Sampling this curve never advances vertical time.
        internal const double SideTravel=.25, SideDuration=.28;
        internal bool ForkStock {get; private set;}
        internal bool ForkPassed {get; private set;}
        internal bool ForkRisk=>Stack?.Fork.Enabled==true&&Stack.Fork.Pick(AimX)==Stack.Fork.RiskyX;
        internal SideLoanPhase SideLoan=>!sideLoan||(!ForkRisk&&Stack?.Fork.Enabled==true)?SideLoanPhase.Off:sideMoved?
            (State==Phase.Falling&&Time<sideStart+SideDuration?SideLoanPhase.Moving:SideLoanPhase.Spent):
            (State==Phase.Falling&&OpenedCount>=(Stack?.Fork.WarmupSlabs??2)&&stackFloor<LowestAuthoredFloor&&
                (Stack?.Fork.Enabled!=true||ForkStock)?SideLoanPhase.Ready:SideLoanPhase.Ahead);
        internal double SideDestination(int direction)=>Math.Max(-AimLimit,Math.Min(AimLimit,X+direction*SideTravel));
        internal bool CanPushSide(int direction)=>(direction==-1||direction==1)&&SideLoan==SideLoanPhase.Ready&&
            Math.Abs(SideDestination(direction)-X)>1e-8;
        internal bool TryPushSide(int direction)
        {
            if(!CanPushSide(direction))return false;
            sideStart=Time;sideOrigin=X;sideEnd=SideDestination(direction);sideMoved=true;
            return true;
        }
        double SideX(double at)
        {
            return SideCurve(sideOrigin,sideEnd,(at-sideStart)/SideDuration);
        }
        static double SideCurve(double start,double end,double u)
        {
            // Fast off the mark, monotone, then eases to a stop. Its
            // peak horizontal speed is 4/3 times distance / duration.
            return u<=0?start:u>=1?end:start+(end-start)*(u*(1+u*(1-u)));
        }
        // The rotor is a fitted campaign attachment, never a permanent
        // assist. Its stroke borrows the same continuous horizontal curve as
        // the short lesson; it cannot change altitude, impact energy or time.
        internal const int RotorMax=3,RotorPlain=12,RotorCombo=3;
        internal const int AnchorLaunches=2,AnchorSpan=4;
        internal const double RotorLane=1.20;
        internal bool RotorFitted {get;private set;}
        internal bool AnchorFitted {get;private set;}
        internal int RotorSpent {get;private set;}
        internal int RotorCapacity=>AnchorFitted?AnchorLaunches:RotorMax;
        internal int AnchorReturns {get;private set;}
        int rotorSince,commandCount;bool rotorFixture,anchored;
        double anchorX;
        // A bounded ordered trace: an outward stroke and at most one recall
        // per launch. No allocation in the fixed physics loop.
        (double time,int direction,bool recall)[] rotorLog;
        internal bool RotorComboHit=>rotorFixture;
        internal int RotorNeed=>Math.Max(0,(RotorSpent==0?2:rotorFixture?RotorCombo:RotorPlain)-(OpenedCount-rotorSince));
        internal double RotorLastTime=>commandCount==0?-1:rotorLog[commandCount-1].time;
        internal int RotorLastSide=>commandCount==0?0:rotorLog[commandCount-1].direction;
        internal bool RotorMoving=>commandCount>0&&Time<sideStart+SideDuration;
        internal double RotorDestination(int direction)=>Math.Max(-AimLimit,Math.Min(AimLimit,X+direction*RotorLane));
        internal int AnchorLeft=>anchored&&State==Phase.Falling&&stackFloor<Stack.Campaign.CoreCeiling-1?
            Math.Max(0,AnchorSpan-(OpenedCount-rotorSince)):0;
        internal double AnchorX=>anchorX;
        internal bool AnchorMarkVisible=>AnchorFitted&&State==Phase.Falling&&
            (AnchorLeft>0||commandCount>0&&rotorLog[commandCount-1].recall&&RotorMoving);
        internal bool CanRecall(int direction)=>AnchorFitted&&State==Phase.Falling&&
            (direction==1||direction==-1)&&AnchorLeft>0&&!RotorMoving&&
            stackFloor<Stack.Campaign.CoreCeiling-1&&(anchorX-X)*direction>.012;
        internal bool CanManoeuvre(int direction)=>CanRecall(direction)||CanRotor(direction);
        internal enum RotorSight { Edge, Lane, Furniture, Seam, Solid, Pin, Latch }
        internal RotorSight RotorPreview(int direction)
        {
            bool recall=CanRecall(direction);
            if(!recall&&!CanRotor(direction))return RotorSight.Edge;
            var bay=Stack[stackFloor];
            double end=recall?anchorX:RotorDestination(direction),baseY=Stack.BedY(stackFloor),top=baseY+Desk;
            double At(double y)=>SideCurve(X,end,TimeToFall(Math.Max(0,Bottom-y),Velocity)/SideDuration);
            if(!sweptFixture&&Bottom>=top)
            {
                double x=At(top);
                if(Strata!=null&&Strata.Lip(stackFloor,x,Strata.Initial|NewStrata,out int bit,out _))
                    return Strata.NeedsPulse(stackFloor,Strata.Initial|NewStrata,bit)&&(pulsed&bit)==0?RotorSight.Latch:RotorSight.Pin;
                if(bay.TouchesFixture(x))return RotorSight.Furniture;
            }
            return bay.Material!=FloorMaterial.Braced?RotorSight.Lane:bay.AtSeam(At(baseY))?RotorSight.Seam:RotorSight.Solid;
        }
        internal bool CanRotor(int direction)=>RotorFitted&&State==Phase.Falling&&
            (direction==1||direction==-1)&&RotorSpent<RotorCapacity&&RotorNeed==0&&!RotorMoving&&!CanRecall(direction)&&
            stackFloor<Stack.Campaign.CoreCeiling-1&&Math.Abs(RotorDestination(direction)-X)>.012;
        internal bool BindRotor(bool fitted,bool withAnchor=false)
        {
            if(State==Phase.Stopped||Time!=0||Count!=0||OpenedCount!=0)return false;
            RotorFitted=fitted&&Stack?.Recipe==TowerRecipe.CampaignSlice&&Stack.Campaign?.DetachedCore==true&&
                !DeveloperMass&&Board==BoardPlacement.Off&&!HasCampaignRaz&&PickupCount==0&&!sideLoan;
            AnchorFitted=RotorFitted&&withAnchor;
            return RotorFitted;
        }
        void Stroke(int direction,bool recall,double destination)
        {
            rotorLog??=new (double,int,bool)[2*AnchorLaunches];
            rotorLog[commandCount++]=(Time,direction,recall);
            sideEnd=destination;sideOrigin=X;sideStart=Time;sideMoved=true;
        }
        internal bool FireRotor(int direction)
        {
            if(!CanRotor(direction))return false;
            anchorX=X;anchored=AnchorFitted;
            rotorSince=OpenedCount;rotorFixture=false;RotorSpent++;
            Stroke(direction,false,RotorDestination(direction));return true;
        }
        internal bool RecallAnchor(int direction)
        {
            if(!CanRecall(direction))return false;
            // Keep the work done since the outward stroke: no free charge,
            // no rewinding altitude, lost kinetic energy, furniture or coins.
            anchored=false;AnchorReturns++;
            Stroke(direction,true,anchorX);return true;
        }
        // Re-run the exact command boundaries on fresh physics. Only a
        // purchased, equipped bench's wallet calls this path at a settled
        // stop. Rendering, repeat speed and hit-pause never grant stock.
        internal bool ProvesRotor()
        {
            if(!RotorFitted||State!=Phase.Stopped||RotorSpent<0||RotorSpent>RotorCapacity||AnchorReturns<0||AnchorReturns>RotorSpent||
                commandCount!=RotorSpent+AnchorReturns||commandCount>2*AnchorLaunches||!AnchorFitted&&AnchorReturns!=0||
                HasCampaignRaz||DeveloperMass||Stack?.Recipe!=TowerRecipe.CampaignSlice)return false;
            if(RotorSpent==0)return !sideMoved&&X==AimX;
            var replay=new Fall{HitPause=false};
            if(!replay.SetStack(Stack)||LaunchRank!=0&&!replay.SetGarageLaunch(LaunchRank))return false;
            replay.Aim(AimX);
            if(Strata!=null&&!replay.BindStrata(Strata)||!replay.BindRotor(true,AnchorFitted)||!replay.Release())return false;
            int moved=0,commands=pulsed;
            while(moved<commandCount||commands!=0)
            {
                double stroke=moved<commandCount?rotorLog[moved].time:double.PositiveInfinity;
                double pulse=double.PositiveInfinity;int pin=0;
                if(commands!=0)for(int j=0;j<30;j++)if((commands&(1<<j))!=0&&pulseTimes[j]<pulse){pulse=pulseTimes[j];pin=1<<j;}
                double at=Math.Min(stroke,pulse);
                if(!double.IsFinite(at)||at<replay.Time||at>Time)return false;
                if(at>replay.Time)replay.Tick(at-replay.Time+Step*.00001);
                if(replay.Time!=at||replay.State!=Phase.Falling)return false;
                if(pulse<=stroke)
                {
                    if(replay.PulseCandidate()!=pin||!replay.PulseStrata())return false;
                    commands&=~pin;
                }
                else
                {
                    var c=rotorLog[moved++];
                    // Keyboard and pointer give recall priority on the marked side.
                    if(c.recall!=replay.CanRecall(c.direction)||
                        !(c.recall?replay.RecallAnchor(c.direction):replay.FireRotor(c.direction)))return false;
                }
            }
            replay.Tick(600);
            if(replay.RotorSpent!=RotorSpent||replay.AnchorReturns!=AnchorReturns||replay.State!=State||replay.StopFloor!=StopFloor||replay.Count!=Count||replay.Bottom!=Bottom||
                replay.Time!=Time||replay.X!=X||replay.NewStrata!=NewStrata||replay.OpenedCount!=OpenedCount)return false;
            for(int i=0;i<Count;i++)
            {
                var a=Events[i];var b=replay.Events[i];
                if(a.Floor!=b.Floor||a.Storey!=b.Storey||a.X!=b.X||a.Time!=b.Time||a.Speed!=b.Speed||
                    a.Open!=b.Open||a.Bypassed!=b.Bypassed||a.Boosted!=b.Boosted||a.StrataBit!=b.StrataBit||
                    a.NominalResistance!=b.NominalResistance||a.IsCoreTarget!=b.IsCoreTarget)return false;
            }
            return true;
        }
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
        MassPickup campaignRaz;
        internal bool BenchStrike {get;private set;}
        internal bool QueuedBenchStrike {get;private set;}
        internal bool CanQueueBenchStrike=>BenchStrike&&!QueuedBenchStrike&&State==Phase.Falling&&Charge==ChargePhase.Ahead&&
            campaignRaz.LinesUp(X)&&stackFloor>=campaignRaz.Storey-2&&stackFloor<=campaignRaz.Storey;
        double razCrossed=-1,razArmed=-1;
        int razSpentAt=-1;
        Impact razImpact;
        internal bool HasCampaignRaz=>campaignRaz.Enabled;
        internal bool CampaignRazPreview { get; private set; }
        internal bool SpentCampaignRaz=>razSpentAt>=0;
        public bool CanArm=>State==Phase.Falling&&Charge==ChargePhase.Ready&&stackFloor<LowestAuthoredFloor&&
            (!HasCampaignRaz||(razCrossed>=0&&stackFloor==campaignRaz.Storey));
        // Called only by the optional campaign wallet route, after a saved
        // introduction. No forced proof socket can masquerade as this stock.
        internal bool BindCampaignRaz(bool enabled)=>BindRaz(enabled,enabled&&Stack!=null?Stack.CampaignRaz:default,false);
        internal bool BindBenchStrike(MassPickup pickup)=>BindRaz(pickup.Enabled,pickup,true);
        bool BindRaz(bool enabled,MassPickup pickup,bool personal)
        {
            if(!MassPickup.CampaignGeometry(Stack)||DeveloperMass||Board!=BoardPlacement.Off||
                State==Phase.Stopped||Count!=0||OpenedCount!=0||Time!=0||Depth!=0)return false;
            CampaignRazPreview=enabled;campaignRaz=enabled?pickup:default;BenchStrike=enabled&&personal;
            ExtendedSupport=campaignRaz.Enabled;
            sockets=new SupportSockets(campaignRaz,default);seenSockets=0;
            Charge=HasCampaignRaz?ChargePhase.Ahead:ChargePhase.Off;
            ResetRazEvidence();
            return HasCampaignRaz;
        }
        void ResetRazEvidence()
        {razCrossed=razArmed=-1;razSpentAt=-1;razImpact=default;QueuedBenchStrike=false;}
        internal bool ProvesCampaignRaz(int index)
        {
            if(index<0||index>=Count||index!=razSpentAt||!HasCampaignRaz||
                Charge!=ChargePhase.Spent||!ExtendedSupport||PickupCount!=1||
                razCrossed<=0||razArmed<razCrossed)return false;
            var h=Events[index];var a=razImpact;
            return !h.IsFixture&&h.Boosted&&!h.Bypassed&&!h.IsCoreTarget&&
                h.Floor==campaignRaz.Storey&&h.Storey==campaignRaz.Storey&&campaignRaz.LinesUp(h.X)&&
                razArmed<h.Time&&a.Time==h.Time&&a.X==h.X&&a.Open==h.Open&&a.Speed==h.Speed&&a.Energy==h.Energy&&
                a.NominalResistance==h.NominalResistance&&h.NominalResistance==Stack[h.Storey].Resistance(h.X)&&
                a.Resistance==h.Resistance&&h.Resistance==MassPickup.EffectiveResistance(h.NominalResistance);
        }
        internal void CancelBenchInput()
        {
            pulsed&=NewStrata; // lose only an unspent latch command
            if(!BenchStrike)return;
            QueuedBenchStrike=false;
            if(Charge==ChargePhase.Armed){Charge=ChargePhase.Ready;razArmed=-1;}
        }
        public bool ArmCharge()
        {
            if(CanQueueBenchStrike){QueuedBenchStrike=true;return true;}
            if(!CanArm)return false;
            Charge=ChargePhase.Armed;
            if(HasCampaignRaz)razArmed=Time;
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
        bool stackFixture, sweptFixture, sideLoan, sideMoved;
        double remainder, lateral, sideStart, sideOrigin, sideEnd;

        public Fall() { Aim(0); }
        public bool SetLayout(TowerLayout layout, bool developerMass=false)
        {
            if(State==Phase.Falling)return false;
            Layout=layout;Stack=null;Strata=null;LaunchRank=0;DeveloperMass=developerMass;sockets=default;campaignRaz=default;CampaignRazPreview=BenchStrike=false;
            ExtendedSupport=sideLoan=false;
            Board=BoardPlacement.Off;
            Aim(0);
            return true;
        }
        public bool SetStack(TowerStack stack,bool developerMass=false,bool allowPickup=false,bool allowExtendedSupport=true,
            bool allowSideLoan=false)=>SetStackCore(stack,developerMass,allowPickup,allowExtendedSupport,allowSideLoan,false);
        bool SetStackCore(TowerStack stack,bool developerMass,bool allowPickup,bool allowExtendedSupport,
            bool allowSideLoan,bool servicePractice)
        {
            if(stack==null||stack.IsRazShortPractice||stack.IsServiceShortPractice!=servicePractice||State==Phase.Falling)
                return false;
            Stack=stack;Layout=default;Strata=null;LaunchRank=0;DeveloperMass=developerMass;campaignRaz=default;CampaignRazPreview=BenchStrike=false;
            ExtendedSupport=allowExtendedSupport&&stack.Recipe==TowerRecipe.MixedResidential;
            sideLoan=allowSideLoan&&!developerMass&&stack.Recipe==TowerRecipe.MixedResidential&&
                (stack.FloorCount==24||stack.FloorCount==3&&stack.Fork.IsShort);
            sockets=!developerMass&&allowPickup&&!stack.Fork.Enabled?(ExtendedSupport?stack.Support:stack.LegacySupport):default;
            Board=BoardPlacement.Off;
            if(Events.Length<stack.FloorCount*2)Events=new Impact[stack.FloorCount*2];
            if(opened.Length<stack.FloorCount)opened=new bool[stack.FloorCount];
            Aim(0);
            return true;
        }
        internal bool SetRazShortPractice(TowerStack practice)
        {
            if(practice?.IsRazShortPractice!=true||State==Phase.Falling)return false;
            Stack=practice;Layout=default;Strata=null;LaunchRank=0;DeveloperMass=false;ExtendedSupport=true;sideLoan=false;
            campaignRaz=default;CampaignRazPreview=BenchStrike=false;
            sockets=new SupportSockets(MassPickup.ForRazShortPractice(),default);
            Board=BoardPlacement.Off;
            if(Events.Length<practice.FloorCount*2)Events=new Impact[practice.FloorCount*2];
            if(opened.Length<practice.FloorCount)opened=new bool[practice.FloorCount];
            Aim(0);
            return true;
        }
        internal bool ResetRazShortPractice()
        {
            if(Stack?.IsRazShortPractice!=true||DeveloperMass)return false;
            State=Phase.Aiming;
            Aim(0);
            return true;
        }
        internal bool ForcePickupForProof(double x)
        {
            if(State!=Phase.Aiming||DeveloperMass||Stack==null||Stack.IsRazShortPractice||Stack.IsServiceShortPractice||
                HasCampaignRaz||!double.IsFinite(x)||Math.Abs(x)>AimLimit)return false;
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
            Time=Velocity=remainder=Held=lateral=0; Bottom=LaunchBottom;
            Bounced=false;
            Charge=Pickup.Enabled?ChargePhase.Ahead:ChargePhase.Off;
            seenSockets=0;NewStrata=pulsed=0;ResetRazEvidence();
            RotorFitted=AnchorFitted=anchored=false;RotorSpent=rotorSince=commandCount=AnchorReturns=0;rotorFixture=false;anchorX=0;
            StopFloor=-1; next=TouchesDesk ? -1 : 0;
            sideMoved=sweptFixture=ForkStock=ForkPassed=false;
            stackFloor=LaunchRank; stackFixture=Stack!=null&&Stack[stackFloor].TouchesFixture(X);
            Count=OpenedCount=0;Array.Clear(opened,0,opened.Length);
        }
        internal bool ResetWorkshopFork()
        {
            if(DeveloperMass||Stack?.Fork.IsShort!=true||Stack.FloorCount!=3)return false;
            State=Phase.Aiming;
            Aim(Stack.Fork.SafeX);
            return true;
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
            if(LaunchRank!=0)Velocity=HoistSpeed; // payout speed of the local hoist, before gravity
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
        internal interface IEarlyClock
        {
            double RateAtFrameStart(Fall s,double wall);
            bool ContinueAfterStep(Fall s);
            void InvalidElapsed();
        }

        // Read-only clock boundary for the lesson presentation. The
        // existing solver still consumes this budget through TickCore.
        internal double BudgetToStep=>Held+Math.Max(0,Step-remainder);
        public void Tick(double elapsed)=>TickCore(elapsed,null);
        internal void TickWithEarlyClock(double wall,IEarlyClock pilot)=>TickCore(wall,pilot);
        // Campaign alone can request the wider, voluntary known-route playback budget.
        internal void TickSurveyed(double wall,IEarlyClock pilot)=>TickCore(wall,pilot,4);
        void TickCore(double elapsed,IEarlyClock pilot,double maximum=2)
        {
            if(State!=Phase.Falling)return;
            if(!double.IsFinite(elapsed)){pilot?.InvalidElapsed();return;}
            if(elapsed<=0)return;
            double rate=pilot?.RateAtFrameStart(this,elapsed)??1;
            // Presentation budget only. The solver below still advances
            // exactly one original fixed step per iteration.
            if(!(rate>1&&rate<=maximum))rate=1;
            remainder+=rate==1?elapsed:elapsed*rate;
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
                if(rate>1&&!pilot.ContinueAfterStep(this))
                {
                    // A fixed step (and any hold before it) consumed the old
                    // carry before this switch. Only the unused fraction of
                    // *this* elapsed frame still carries the old multiplier.
                    remainder/=rate;
                    rate=1;
                }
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
            if(sideMoved)X=SideX(Time);
            bool reached=until<=used+1e-12;
            if(reached)Bottom=target;
            Position?.Invoke(Time,Bottom);
            return reached;
        }

        // A moved washer may enter or leave the footprint after the bay
        // starts. Look ahead to the exact fixture-plane crossing; don't split
        // the sweep at an empty footprint or pay twice for the same contact.
        bool NextFixture(FloorModule room,int storey)
        {
            // A lateral command can enter OR leave a formation. Test its
            // actual footprint at the crossing, never at the start of the
            // frame. Don't hit an upper lip retroactively after passing it.
            if(RotorFitted&&sideMoved)
            {
                if(sweptFixture)return false;
                double crossY=Stack.BedY(storey)+Desk;if(Bottom<crossY)return false;
                double incoming=SideX(Time+TimeToFall(Bottom-crossY,Velocity));
                return StructuralLip(storey,incoming,out _,out _)||room.TouchesFixture(incoming);
            }
            if(!sweptFixture&&Strata!=null&&StructuralLip(storey,out _,out _))return true;
            if(!sideMoved)return stackFixture;
            double y=Stack.BedY(storey)+Desk;
            return !sweptFixture&&room.Fixture!=FloorFixture.None&&Bottom>=y&&
                room.TouchesFixture(SideX(Time+TimeToFall(Bottom-y,Velocity)));
        }

        double CrossingX(double y,double from,double speed,double time)
            =>sideMoved?SideX(Math.Min(Time,time+TimeToFall(Math.Max(0,from-y),speed))):X;

        void VisitSupport(int storey,double before,double speed,double time)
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
                if(!socket.LinesUp(CrossingX(socket.SweepY,before,speed,time)))continue;
                Charge=ChargePhase.Ready;
                if(HasCampaignRaz)
                {
                    razCrossed=Math.Min(Time,time+TimeToFall(before-socket.SweepY,speed));
                    if(BenchStrike&&QueuedBenchStrike){Charge=ChargePhase.Armed;razArmed=razCrossed;QueuedBenchStrike=false;}
                }
                return;
            }
            if(seenSockets==(1<<sockets.Count)-1)Charge=ChargePhase.Missed;
        }

        void AdvanceStack(double t)
        {
            while(t>1e-12&&State==Phase.Falling)
            {
                int bay=stackFloor;
                var module=Stack[bay];
                bool fixture=NextFixture(module,bay);
                double before=Bottom, speed=Velocity, time=Time;
                bool core=Stack.Campaign?.IsCoreTarget(bay)==true;
                double surface=Stack.SurfaceY(bay,X)+(fixture?Desk:0);
                bool reached=AdvanceTo(surface,ref t);
                // Observe the actual swept segment. No extra physics step, no
                // rounding change, and no contact inserted for passing the pickup.
                var fork=Stack.Fork;
                if(sideLoan&&fork.Enabled&&!ForkPassed&&bay==fork.Gate&&
                    before>=fork.SweepY&&Bottom<=fork.SweepY)
                {
                    ForkPassed=true;
                    ForkStock=fork.InSocket(CrossingX(fork.SweepY,before,speed,time));
                }
                if(Charge==ChargePhase.Ahead&&OpenedCount>=(Stack.IsRazShortPractice?1:MassPickup.WarmupSlabs))
                {
                    if(ExtendedSupport)VisitSupport(bay,before,speed,time);
                    else if(before>=MassPickup.BottomPlane&&Bottom<=MassPickup.BottomPlane)
                        Charge=Pickup.LinesUp(CrossingX(MassPickup.BottomPlane,before,speed,time))?
                            ChargePhase.Ready:ChargePhase.Missed;
                }
                if(!reached)continue;
                bool charge=!fixture&&bay<LowestAuthoredFloor&&Charge==ChargePhase.Armed;
                if(charge)Charge=ChargePhase.Spent;
                double resistance=fixture?module.FixtureResistance:module.Resistance(X);int structuralBit=0;
                if(Strata!=null)
                {
                    if(fixture&&StructuralLip(bay,out structuralBit,out var lipCost))resistance=lipCost;
                    if(!fixture)resistance=Strata.Slab(bay,Strata.Initial|NewStrata,resistance);
                }
                var contact=new Impact(fixture?-1:bay,X,Time,Velocity,resistance,
                    DeveloperMass&&bay<Stack.LowestAuthoredFloor,bay,charge,core,structuralBit);
                if(charge&&HasCampaignRaz){razSpentAt=Count;razImpact=contact;}
                Events[Count++]=contact;
                if(contact.Open&&bay<Stack.LowestAuthoredFloor)
                {
                    Velocity=Math.Sqrt(2*contact.Left);
                    if(fixture)
                    {
                        stackFixture=false;sweptFixture=true;NewStrata|=structuralBit;
                        if(RotorFitted&&RotorSpent>0&&structuralBit==0&&module.Fixture!=FloorFixture.None)rotorFixture=true;
                    }
                    else
                    {
                        opened[bay]=true;OpenedCount++;
                        stackFloor++;
                        sweptFixture=false;
                        stackFixture=Stack[stackFloor].TouchesFixture(X);
                        if(HitPause)Held=Stack.Campaign?.CoreCeiling==bay?CampaignCoreShape.CapHold:.022;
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

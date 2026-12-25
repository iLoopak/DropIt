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

    // Actual exterior geometry shared by the swept body, the panoramic
    // scene and the audit. Room heights are not derived from a clock.
    internal sealed class ExcursionCourse
    {
        internal const double Right=94,Left=-100,RoofLane=1.2,WallClear=7.10,
            RampStart=-12,RampBend=-46,AirCap=11.6,SlideCap=16,OfferHeight=3.45;
        internal readonly TowerStack Tower;
        internal readonly int Door,West,East;
        internal double DoorY=>Tower.BedY(Door);
        internal double RampTop=>DoorY-1.6;
        internal double RampJoint=>DoorY-4.5;
        internal double RampEnd=>Left+RoofLane;
        internal double WestRoof=>Tower.BedY(West);
        internal double EastRoof=>Tower.BedY(East);
        internal int Covered=>Math.Max(West,East);
        internal double ExitPlane=>DoorY+OfferHeight;
        ExcursionCourse(TowerStack tower,int door,int west,int east)
        {Tower=tower;Door=door;West=west;East=east;}
        internal static ExcursionCourse Find(TowerStack t)
        {
            if(t?.Recipe!=TowerRecipe.CampaignSlice||t.Campaign?.DetachedCore!=true)return null;
            bool Bare(int i)=>t[i].Fixture==FloorFixture.None&&Math.Abs(t.BayHeight(i)-6)<.01;
            for(int d=4;d<=19;d++)
            {
                if(!Bare(d))continue;
                int e=-1,w=-1;
                // Roofs must have no intervening prop plane. Prefer the
                // nearest real bare deck, never manufacture its resistance.
                for(int i=d+4;i<=d+7;i++)if(Bare(i)){e=i;break;}
                for(int i=d+8;i<=d+12;i++)if(Bare(i)){w=i;break;}
                if(e>=0&&w>=0)return new ExcursionCourse(t,d,w,e);
            }
            return null;
        }
        internal double RampY(double x)=>x>=RampBend?
            RampTop+(RampJoint-RampTop)*(x-RampStart)/(RampBend-RampStart):
            RampJoint+(WestRoof-RampJoint)*(x-RampBend)/(RampEnd-RampBend);

        internal readonly struct Pose
        {
            internal readonly double X,Y,VX,VY;
            internal Pose(double x,double y,double vx,double vy){X=x;Y=y;VX=vx;VY=vy;}
        }
        internal sealed class Flight
        {
            internal readonly ExcursionCourse Course;
            internal readonly int Direction,Rank;
            internal readonly double Start,X0,Y0,V0,VX,AirSeconds,TouchX,SlideFirst,SlideLast;
            readonly double stockDuration,turnoutTime,turnoutVX,turnoutVY;
            internal double Duration=>TurnoutSelected?TurnoutLipAge+turnoutTime:stockDuration;
            internal double StockDuration=>stockDuration;
            // A previously earned west exit has an optional, pre-armed edge
            // deflector. At a fixed real location it redirects only some of
            // the sliding body's kinetic energy; gravity then takes over.
            // Neutral is the original trajectory and its original roof lane.
            internal double TurnoutLipX=>-88;
            internal double TurnoutLandingX=>-RoofLane;
            internal double TurnoutLipAge {get;}
            internal bool TurnoutAvailable {get;}
            internal bool TurnoutSelected=>turnoutAt>=0;
            internal double TurnoutAt=>turnoutAt;
            internal double TurnoutWindowStart=>Math.Max(AirSeconds+SlideFirst+.24,TurnoutLipAge-1.6);
            internal double TurnoutWindowEnd=>TurnoutLipAge-.22;
            internal double TurnoutImpactSpeed=>TurnoutAvailable?turnoutVY+Fall.G*turnoutTime:0;
            internal bool TurnoutAirborne(double age)=>TurnoutSelected&&age>=TurnoutLipAge&&age<=Duration;
            internal bool CanTurnout(double age)=>TurnoutAvailable&&!TurnoutSelected&&!MomentumLocked&&
                double.IsFinite(age)&&age>=TurnoutWindowStart&&age<=TurnoutWindowEnd;
            internal bool SelectTurnout(double age)
            {
                if(!CanTurnout(age))return false;
                turnoutAt=age;return true;
            }
            internal bool ValidTurnoutWitness=>turnoutAt==-1||TurnoutAvailable&&!MomentumLocked&&trimAt<0&&
                double.IsFinite(turnoutAt)&&turnoutAt>=TurnoutWindowStart&&turnoutAt<=TurnoutWindowEnd;
            readonly double slopeSpeed,secondSpeed,firstDx,firstDy,secondDx,secondDy;
            double trimAt=-1,trimDelta,momentumAt=-1,turnoutAt=-1;
            internal int TrimDirection=>trimDelta==0?0:Math.Sign(trimDelta);
            internal double TrimAt=>trimAt;
            // One spring lock, paid by the real tangential motion which the
            // roof or air brake otherwise loses. It never changes air path,
            // duration, rebase or contact lane. All times are simulation ages.
            internal bool MomentumLocked=>momentumAt>=0;
            internal double MomentumAt=>momentumAt;
            internal double MomentumWindowStart=>Direction<0?Math.Max(AirSeconds+SlideFirst,Duration-1.10):Duration*.72;
            internal double MomentumWindowEnd=>Direction<0?Duration-.16:Math.Min(Duration*.72+.55,Duration-.17);
            internal double MomentumPerfectStart=>Direction<0?Math.Max(MomentumWindowStart,Duration-.58):MomentumWindowStart+.08;
            internal double MomentumPerfectEnd=>Direction<0?Math.Min(MomentumWindowEnd,Duration-.35):Math.Min(MomentumWindowEnd,MomentumWindowStart+.20);
            internal bool CanMomentum(double age)=>!MomentumLocked&&!TurnoutSelected&&trimAt<0&&double.IsFinite(age)&&
                age>=MomentumWindowStart&&age<=MomentumWindowEnd;
            internal bool LockMomentum(double age)
            {
                if(!CanMomentum(age))return false;
                momentumAt=age;return true;
            }
            internal double MomentumQualityAt(double age)
            {
                double a=MomentumWindowStart,b=MomentumWindowEnd,p=MomentumPerfectStart,q=MomentumPerfectEnd;
                if(!double.IsFinite(age)||b<=a||age<a||age>b)return 0;
                if(age>=p&&age<=q)return 1;
                return Math.Clamp(age<p?(age-a)/Math.Max(1e-9,p-a):(b-age)/Math.Max(1e-9,b-q),0,1);
            }
            internal double MomentumQuality=>MomentumLocked?MomentumQualityAt(momentumAt):0;
            // East cannot trim AND lock, so the captured speed is the real
            // incoming braking velocity, not speculative or manufactured VX.
            internal double MomentumCapturedHorizontalSpeed=>!MomentumLocked?0:
                Math.Abs(Direction<0?At(Duration).VX:At(momentumAt).VX);
            internal double MomentumImpactSpeed
            {
                get
                {
                    var end=At(Duration);double q=MomentumQuality;if(q<=0)return end.VY;
                    double cap=Direction<0?SlideCap:13.6,efficiency=Direction<0?.82:.20;
                    double h=MomentumCapturedHorizontalSpeed,available=Math.Min(efficiency*h*h,Math.Max(0,cap*cap-end.VY*end.VY));
                    return Math.Min(cap,Math.Sqrt(end.VY*end.VY+q*available));
                }
            }
            // On the east approach, the real horizontal air brake can coil
            // a spring. The vertical roof redirect already debits part of
            // that captured kinetic energy; only its unused remainder can
            // be released once at a genuinely resisting braced slab.
            internal double MomentumCapturedEnergy=>.5*MomentumQuality*(Direction<0?.82:.20)*MomentumCapturedHorizontalSpeed*MomentumCapturedHorizontalSpeed;
            internal double MomentumReserveEnergy
            {
                get
                {
                    if(Direction<0||!MomentumLocked||MomentumQuality<=0)return 0;
                    var end=At(Duration);double hit=MomentumImpactSpeed,q=MomentumQuality;
                    // A glancing lock can redirect some velocity but it
                    // cannot seat the reserve latch. Precision controls how
                    // much of the unused captured energy is actually kept.
                    double retain=q>=1?1:Math.Clamp((q-.55)/.45,0,1);
                    return retain*Math.Min(.5*(13.6*13.6-Fall.Limit*Fall.Limit),Math.Max(0,MomentumCapturedEnergy-.5*(hit*hit-end.VY*end.VY)));
                }
            }
            internal bool ValidMomentumWitness=>momentumAt==-1||double.IsFinite(momentumAt)&&trimAt<0&&
                momentumAt>=MomentumWindowStart&&momentumAt<=MomentumWindowEnd;
            internal double Offset=>Direction<0?Left:Right;
            internal double EndY=>Direction<0?Course.WestRoof:Course.EastRoof;
            double EastX=>Right-RoofLane;
            internal double LocalArrival=>Direction<0?(TurnoutSelected?TurnoutLandingX:RoofLane):EastX+trimDelta-Right;
            static (double h,double v) Air(double t,double v)
            {
                double acc=Math.Min(t,Math.Max(0,(AirCap-v)/Fall.G));
                return (v*acc+.5*Fall.G*acc*acc+AirCap*(t-acc),Math.Min(AirCap,v+Fall.G*acc));
            }
            static double FallTime(double dy,double v)
            {
                double until=Math.Max(0,(AirCap-v)/Fall.G),distance=v*until+.5*Fall.G*until*until;
                return dy<=distance?(Math.Sqrt(v*v+2*Fall.G*dy)-v)/Fall.G:until+(dy-distance)/AirCap;
            }
            static double SpeedAfter(double v,double a,double t)=>Math.Min(SlideCap,v+a*t);
            static double SlideDistance(double v,double a,double t)
            {
                double accel=Math.Min(t,Math.Max(0,(SlideCap-v)/a));
                return v*accel+.5*a*accel*accel+SlideCap*(t-accel);
            }
            static double SlideTime(double v,double a,double distance)
            {
                double hi=distance/Math.Max(.1,v)+1,lo=0;
                for(int j=0;j<52;j++){double m=(lo+hi)*.5;if(SlideDistance(v,a,m)<distance)lo=m;else hi=m;}
                return (lo+hi)*.5;
            }
            Flight(ExcursionCourse c,int dir,double time,double x,double y,double v)
            {
                Course=c;Direction=dir;Start=time;X0=x;Y0=y;V0=v;Rank=dir<0?c.West:c.East;
                if(dir>0)
                {
                    stockDuration=AirSeconds=FallTime(y-c.EastRoof,v);
                    VX=(EastX-x)/(stockDuration*.86);return; // air brake dissipates the last 28% of horizontal motion
                }
                // The spring is a real lateral impulse. Landing on a shallow
                // berm dissipates the normal component, then gravity accelerates
                // along the two connected incline faces. Their seam also loses
                // the normal component; neither stage adds arbitrary falling energy.
                VX=-32;
                double from=(x-RampStart)/-VX,to=(x-RampBend)/-VX;
                if(y-Air(from,v).h<=c.RampTop||y-Air(to,v).h>=c.RampJoint){stockDuration=0;return;}
                for(int j=0;j<54;j++)
                {
                    double m=(from+to)*.5;
                    if(y-Air(m,v).h>c.RampY(x+VX*m))from=m;else to=m;
                }
                AirSeconds=(from+to)*.5;TouchX=x+VX*AirSeconds;
                double yTouch=c.RampY(TouchX);
                double l1=Math.Sqrt(Math.Pow(RampBend-TouchX,2)+Math.Pow(c.RampJoint-yTouch,2));
                firstDx=(RampBend-TouchX)/l1;firstDy=(c.RampJoint-yTouch)/l1;
                slopeSpeed=Math.Min(SlideCap,VX*firstDx-Air(AirSeconds,v).v*firstDy);
                SlideFirst=SlideTime(slopeSpeed,-Fall.G*firstDy,l1);
                double l2=Math.Sqrt(Math.Pow(c.RampEnd-RampBend,2)+Math.Pow(c.WestRoof-c.RampJoint,2));
                secondDx=(c.RampEnd-RampBend)/l2;secondDy=(c.WestRoof-c.RampJoint)/l2;
                secondSpeed=SpeedAfter(slopeSpeed,-Fall.G*firstDy,SlideFirst)*(firstDx*secondDx+firstDy*secondDy);
                SlideLast=SlideTime(secondSpeed,-Fall.G*secondDy,l2);stockDuration=AirSeconds+SlideFirst+SlideLast;
                // The lip is on the existing final incline. Choose a lower
                // horizontal speed than we actually have there. For the
                // known far lane, solve the vertical component using real
                // gravity. A convexity bound on clearance along the stock
                // slope (the gap is a concave parabola) proves the hop does
                // not pass through the channel at any intermediate point.
                double alongLip=(TurnoutLipX-RampBend)/secondDx;
                double toLip=SlideTime(secondSpeed,-Fall.G*secondDy,alongLip);
                TurnoutLipAge=AirSeconds+SlideFirst+toLip;
                double speed=SpeedAfter(secondSpeed,-Fall.G*secondDy,toLip);
                turnoutVX=.78*secondDx*speed;
                double yLip=c.RampY(TurnoutLipX);
                turnoutTime=(Left-RoofLane-TurnoutLipX)/turnoutVX;
                turnoutVY=(yLip-c.WestRoof)/turnoutTime-.5*Fall.G*turnoutTime;
                double stockCross=(c.RampEnd-TurnoutLipX)/turnoutVX;
                double gap=yLip-turnoutVY*stockCross-.5*Fall.G*stockCross*stockCross-c.WestRoof;
                double impact=turnoutVY+Fall.G*turnoutTime;
                // Do not offer a deflector that could not work for this
                // tower's actual available heights or approach speed.
                TurnoutAvailable=TurnoutWindowEnd-TurnoutWindowStart>=.55&&
                    double.IsFinite(turnoutTime)&&turnoutTime>.1&&TurnoutLipAge<stockDuration&&
                    turnoutVY>=0&&turnoutVX*turnoutVX+turnoutVY*turnoutVY<=speed*speed&&
                    impact<=SlideCap&&stockCross>0&&stockCross<turnoutTime&&gap>.15;
            }
            internal static Flight Launch(ExcursionCourse c,int dir,double time,double x,double y,double v)
            {
                if(c==null||(dir!=-1&&dir!=1)||Math.Abs(x)>Fall.AimLimit||v<0||v>Fall.Limit||y<=c.DoorY||y>c.ExitPlane+.00001)return null;
                var f=new Flight(c,dir,time,x,y,v);
                if(f.Duration<=0||!double.IsFinite(f.Duration)||f.Duration>12)return null;
                double clear=(dir*WallClear-x)/f.VX;
                if(clear<0||clear>=f.AirSeconds||f.At(clear).Y<c.DoorY+.20)return null;
                return f;
            }
            internal bool CanTrim(double age,int direction)=>Direction>0&&trimAt<0&&!MomentumLocked&&(direction==1||direction==-1)&&age>=Math.Max(.30,(WallClear-X0)/VX+.03)&&age<=Duration-.65;
            internal bool Trim(double age,int direction)
            {
                if(!CanTrim(age,direction))return false;
                trimAt=age;trimDelta=direction*1.2;return true;
            }
            internal Pose At(double age)
            {
                double t=Math.Max(0,Math.Min(Duration,age));
                if(TurnoutAirborne(t))
                {
                    double hop=t-TurnoutLipAge;
                    // At the endpoint return the same surface and world X
                    // used for origin rebasing, eliminating roundoff seams.
                    return t==Duration?new Pose(Left+TurnoutLandingX,EndY,turnoutVX,TurnoutImpactSpeed):
                        new Pose(TurnoutLipX+turnoutVX*hop,Course.RampY(TurnoutLipX)-turnoutVY*hop-.5*Fall.G*hop*hop,
                            turnoutVX,turnoutVY+Fall.G*hop);
                }
                return StockAtClamped(t);
            }
            // Same physical legacy trajectory, for a camera that eases toward
            // the new framing instead of jumping on an input-only frame.
            internal Pose StockAt(double age)=>StockAtClamped(Math.Max(0,Math.Min(stockDuration,age)));
            Pose StockAtClamped(double t)
            {
                if(t<=AirSeconds)
                {
                    var (h,speed)=Air(t,V0);double u=trimAt<0?0:Math.Clamp((t-trimAt)/.60,0,1);
                    double curve=u*u*(3-2*u),dx=u>0&&u<1?trimDelta*6*u*(1-u)/.60:0;
                    double x=X0+VX*t,vx=VX;
                    if(Direction>0&&t>Duration*.72)
                    {
                        double tail=t-Duration*.72,brake=Duration*.28;
                        x-=.5*VX*tail*tail/brake;vx=VX*Math.Max(0,1-tail/brake);
                    }
                    return new Pose(x+trimDelta*curve,Y0-h,vx+dx,speed);
                }
                double slide=t-AirSeconds;
                if(slide<=SlideFirst)
                {
                    double d=SlideDistance(slopeSpeed,-Fall.G*firstDy,slide),v=SpeedAfter(slopeSpeed,-Fall.G*firstDy,slide);
                    return new Pose(TouchX+firstDx*d,Course.RampY(TouchX)+firstDy*d,firstDx*v,-firstDy*v);
                }
                slide-=SlideFirst;
                double path=SlideDistance(secondSpeed,-Fall.G*secondDy,slide),vel=SpeedAfter(secondSpeed,-Fall.G*secondDy,slide);
                return new Pose(RampBend+secondDx*path,Course.RampJoint+secondDy*path,secondDx*vel,-secondDy*vel);
            }
        }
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
        internal int SurveyRank=>LaunchRank+OpenedCount+ExcursionGap;
        internal IStrataCourse Strata {get;private set;}
        internal int NewStrata {get;private set;}
        int pulsed;
        double[] pulseTimes;
        int PulseCandidate()
        {
            if(Strata==null||State!=Phase.Falling||InExcursion)return 0;int bits=Strata.Initial|NewStrata;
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
        public double NextSurface=>InExcursion||State==Phase.Stopped?Bottom:(Stack?.SurfaceY(stackFloor,X)??SlabY(stackFloor))+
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
                !DeveloperMass&&Board==BoardPlacement.Off&&!HasCampaignRaz&&PickupCount==0&&!sideLoan&&!PadFitted&&!TimedFitted;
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

        // Cílený odraz: bolt a two-position sprung shoe to the washer. A button
        // selects the foot *before* contact; it never shifts the body in air.
        // On a bare braced deck the shoe, not the case, takes the first hit.
        // It returns part of the incoming kinetic energy as a ballistic arc.
        // The case must then really strike and break the SAME intact deck.
        internal const int PadLimit=2, PadReload=9;
        internal const double PadPitch=1.20, PadEfficiency=.78, PadCeilingClearance=.14;
        internal readonly struct PadHop
        {
            internal readonly int Rank,Dir,Opened;
            internal readonly double Selected,Time,StartX,EndX,Y,Incoming,Up;
            internal double Duration=>2*Up/G;
            internal double Run=>(EndX-StartX)/Duration;
            internal double Apex=>Y+Up*Up/(2*G);
            internal PadHop(int rank,int dir,int opened,double selected,double time,double x,double end,double y,double incoming,double up)
            {Rank=rank;Dir=dir;Opened=opened;Selected=selected;Time=time;StartX=x;EndX=end;Y=y;Incoming=incoming;Up=up;}
            internal double XAt(double age)=>StartX+(EndX-StartX)*Math.Max(0,Math.Min(1,age/Duration));
            internal double YAt(double age)=>Y+age*(Up-.5*G*age);
        }
        internal bool PadFitted {get;private set;}
        internal int PadSpent {get;private set;}
        internal int PadArmedSide {get;private set;}
        internal bool InPadArc {get;private set;}
        internal int PadNeed=>Math.Max(0,(PadSpent==0?2:PadReload)-(OpenedCount-padLastOpen));
        int padLastOpen,padArmRank=-1;double padSelected;
        PadHop[] padLog;
        internal PadHop PadAt(int index)=>padLog[index];
        internal double PadTarget(int direction)=>Math.Max(-AimLimit,Math.Min(AimLimit,X+direction*PadPitch));
        bool PadDeck(int rank)
        {
            if(rank<2||rank>=Stack.Campaign.CoreCeiling||Stack.BayHeight(rank)<5.96)return false;
            var m=Stack[rank];return m.Material==FloorMaterial.Braced&&m.WeakMask!=0&&m.Fixture==FloorFixture.None&&
                (Strata==null||Strata.Slab(rank,Strata.Initial|NewStrata,m.Strong)==m.Strong);
        }
        // Never announce an unearned use at a faraway deck. One room of
        // lead is enough to read the two ground marks even at terminal speed.
        internal int PadSight
        {
            get
            {
                if(!PadFitted||State!=Phase.Falling||InPadArc||PadSpent>=PadLimit||PadNeed>0)return -1;
                if(PadDeck(stackFloor))return stackFloor;
                return PadDeck(stackFloor+1)?stackFloor+1:-1;
            }
        }
        internal bool CanPad(int dir)
        {
            if((dir!=1&&dir!=-1)||PadArmedSide!=0||PadSight<0||InPadArc)return false;
            return Math.Abs(PadTarget(dir)-X)>.09;
        }
        internal enum PadGround { Edge, Seam, Support, Slab }
        internal PadGround PadPreview(int dir)
        {
            if(!CanPad(dir))return PadGround.Edge;
            var m=Stack[PadSight];double end=PadTarget(dir);
            return m.AtSeam(end)?PadGround.Seam:m.AtSupport(end)?PadGround.Support:PadGround.Slab;
        }
        internal bool BindPad(bool fit)
        {
            if(State==Phase.Stopped||Time!=0||Count!=0||OpenedCount!=0)return false;
            PadFitted=fit&&Stack?.Recipe==TowerRecipe.CampaignSlice&&Stack.Campaign?.DetachedCore==true&&
                !DeveloperMass&&Board==BoardPlacement.Off&&!HasCampaignRaz&&PickupCount==0&&!sideLoan&&!RotorFitted&&!ExcursionFitted&&!TimedFitted;
            return PadFitted;
        }
        internal bool ArmPad(int dir)
        {
            if(!CanPad(dir))return false;
            padArmRank=PadSight;PadArmedSide=dir;padSelected=Time;return true;
        }
        bool CatchPad(int rank)
        {
            if(!PadFitted||PadArmedSide==0||padArmRank!=rank||!PadDeck(rank)||PadSpent>=PadLimit)return false;
            double end=PadTarget(PadArmedSide),dx=Math.Abs(end-X),speed=Velocity;
            // Allocate a strictly bounded fraction of the incoming E between
            // vertical bounce and horizontal speed. For flight t=2*u/g,
            // v_horizontal=dx*g/(2*u), hence the quadratic in u².
            double e2=speed*speed*PadEfficiency,discriminant=e2*e2-G*G*dx*dx;
            double headroom=Stack.BayHeight(rank)-2*BodyHalfHeight-PadCeilingClearance;
            double up=discriminant>0&&headroom>0?Math.Min(Math.Sqrt((e2+Math.Sqrt(discriminant))*.5),Math.Sqrt(2*G*headroom)):0;
            if(up<=0||up*up+Math.Pow(dx*G/(2*up),2)>e2+1e-8)
            {PadArmedSide=0;padArmRank=-1;return false;} // no viable arc, no gain
            padLog??=new PadHop[PadLimit];
            padLog[PadSpent++]=new PadHop(rank,PadArmedSide,OpenedCount,padSelected,Time,X,end,Bottom,speed,up);
            padLastOpen=OpenedCount;PadArmedSide=0;padArmRank=-1;InPadArc=true;Velocity=-up;
            return true;
        }
        void AdvancePad(ref double t)
        {
            var a=padLog[PadSpent-1];double finish=a.Time+a.Duration;
            double dt=Math.Min(t,Math.Max(0,finish-Time));Time+=dt;t-=dt;
            double age=Math.Min(a.Duration,Time-a.Time);
            X=a.XAt(age);Bottom=a.YAt(age);Velocity=G*age-a.Up;
            if(Time>=finish-1e-12)
            {
                Time=finish;X=a.EndX;Bottom=a.Y;Velocity=a.Up;InPadArc=false;
                stackFixture=false;sweptFixture=false; // eligible bay is provably empty
            }
            Position?.Invoke(Time,Bottom);
        }
        internal bool ProvesPad()
        {
            if(!PadFitted||State!=Phase.Stopped||InPadArc||PadSpent<0||PadSpent>PadLimit||
               RotorFitted||ExcursionFitted||HasCampaignRaz||DeveloperMass||Stack?.Recipe!=TowerRecipe.CampaignSlice)return false;
            if(PadSpent==0&&PadArmedSide==0)return X==AimX&&!sideMoved;
            var r=new Fall{HitPause=false};
            if(!r.SetStack(Stack)||LaunchRank!=0&&!r.SetGarageLaunch(LaunchRank))return false;r.Aim(AimX);
            if(Strata!=null&&!r.BindStrata(Strata)||!r.BindPad(true)||!r.Release())return false;
            // A correctly selected future spring can be pre-empted by a stop
            // in the previous bay. Keep that real unspent input in the replay.
            int k=0,pins=pulsed,n=PadSpent+(PadArmedSide!=0?1:0);
            while(k<n||pins!=0)
            {
                double key=k<n?(k<PadSpent?padLog[k].Selected:padSelected):double.PositiveInfinity;
                double pulse=double.PositiveInfinity;int pin=0;
                for(int j=0;j<30&&pins!=0;j++)if((pins&(1<<j))!=0&&pulseTimes[j]<pulse){pulse=pulseTimes[j];pin=1<<j;}
                double at=Math.Min(key,pulse);
                if(!double.IsFinite(at)||at<r.Time||at>Time)return false;
                if(at>r.Time)r.Tick(at-r.Time+Step*.00001);
                if(r.Time!=at||r.State!=Phase.Falling)return false;
                if(pulse<=key){if(r.PulseCandidate()!=pin||!r.PulseStrata())return false;pins&=~pin;}
                else {if(!r.ArmPad(k<PadSpent?padLog[k].Dir:PadArmedSide))return false;k++;}
            }
            r.Tick(600);
            if(r.State!=State||r.Count!=Count||r.PadSpent!=PadSpent||r.PadArmedSide!=PadArmedSide||r.X!=X||r.Bottom!=Bottom||
                r.Time!=Time||r.StopFloor!=StopFloor||r.OpenedCount!=OpenedCount||r.NewStrata!=NewStrata)return false;
            for(int j=0;j<PadSpent;j++){var a=padLog[j];var b=r.padLog[j];if(a.Rank!=b.Rank||a.Time!=b.Time||a.StartX!=b.StartX||
                a.EndX!=b.EndX||a.Y!=b.Y||a.Up!=b.Up||a.Incoming!=b.Incoming||a.Opened!=b.Opened)return false;}
            for(int j=0;j<Count;j++)
            {var a=Events[j];var b=r.Events[j];if(a.Floor!=b.Floor||a.Storey!=b.Storey||a.Time!=b.Time||a.X!=b.X||a.Speed!=b.Speed||
                a.NominalResistance!=b.NominalResistance||a.StrataBit!=b.StrataBit||a.Open!=b.Open||a.Boosted!=b.Boosted||
                a.Bypassed!=b.Bypassed||a.IsCoreTarget!=b.IsCoreTarget)return false;}
            return true;
        }

        // A single resettable mechanical accumulator. The first commanded
        // contact displaces a spring out of this case's own post-fracture
        // velocity. The second inputs the clutch lead on one real brace.
        // No lateral work, free impulse, new collision or nominal bed change.
        internal const double TimedCapacity=19,TimedCapture=.78,TimedEfficiency=.87,TimedTether=3.0,TimedDrag=1.95;
        internal const int TimedHold=6;
        internal bool TimedFitted {get;private set;}
        internal double TimedStored {get;private set;}
        internal double TimedDraw {get;private set;}
        internal double TimedReturn {get;private set;}
        internal double TimedWork {get;private set;}
        internal double TimedHookY {get;private set;}
        internal bool TimedPulling=>timedHook&&Bottom>TimedHookY-TimedTether+1e-10;
        bool timedHook;
        internal double TimedContactV {get;private set;}
        internal int TimedPump {get;private set;}=-1;
        internal int TimedStrike {get;private set;}=-1;
        internal int TimedKeys {get;private set;}
        internal int TimedMark {get;private set;}=-1; // only an observed last stop on THIS paid, unaided track
        internal enum SpringRead { None, AlreadyOpen, InRange, TooHard }
        internal int TimedPending {get;private set;}=-1;
        internal int TimedLeft=>TimedStored>0?Math.Max(0,TimedHold-(OpenedCount-timedBankOpen)):0;
        internal double TimedGain {get;private set;}
        double timedFirst,timedSecond;int timedBankOpen;
        internal bool BindTimed(bool fit,int knownStop=-1)
        {
            if(State!=Phase.Aiming||Time!=0||Count!=0)return false;
            TimedFitted=fit&&Stack?.Recipe==TowerRecipe.CampaignSlice&&Stack.Campaign?.DetachedCore==true&&
                !DeveloperMass&&Board==BoardPlacement.Off&&!HasCampaignRaz&&PickupCount==0&&!sideLoan&&!RotorFitted&&!ExcursionFitted&&!PadFitted;
            TimedMark=TimedFitted&&knownStop>=LaunchRank&&knownStop<LowestAuthoredFloor?knownStop:-1;
            return TimedFitted;
        }
        internal int TimedSight
        {
            get {
                if(!TimedFitted||State!=Phase.Falling||TimedPending>=0||TimedKeys>=2||
                    TimedKeys==0&&OpenedCount<1||TimedKeys==1&&TimedStored<=0)return -1;
                // Don't preview through an intervening object: lead is the
                // actual ballistic time remaining to this plate, not a guess
                // based on an unseen collision in the previous bay.
                int i=stackFloor;
                if(i>=LowestAuthoredFloor||NextFixture(Stack[i],i)||
                    (Stack[i].Material==FloorMaterial.Braced)!=(TimedKeys==1)||
                    Strata!=null&&Strata.Slab(i,Strata.Initial|NewStrata,Stack[i].Resistance(X))!=Stack[i].Resistance(X))return -1;
                return Bottom>Stack.SurfaceY(i,X)+.015?i:-1;
            }
        }
        internal double TimedLead
        {
            get {
                if(TimedSight<0)return -1;double d=Math.Max(0,Bottom-Stack.SurfaceY(stackFloor,X));
                if(!TimedPulling)return TimeToFall(d,Velocity);
                double l=Math.Min(d,Bottom-(TimedHookY-TimedTether)),g=G-TimedDrag;
                return TimeUnder(l,Velocity,g,Limit)+TimeToFall(Math.Max(0,d-l),Math.Min(Limit,Math.Sqrt(Velocity*Velocity+2*g*l)));
            }
        }
        // Only a currently exposed plate, at the exact X of the case.
        // No unseen furniture, future depth or payout enters this gauge.
        // Potential energy on the exposed part of the tether is accounted
        // separately so even a short/raised bay reads the actual residual.
        internal SpringRead TimedRead(out double kinetic,out double potential,out double resistance)
        {
            kinetic=potential=resistance=0;int i=TimedSight;
            if(i<0||TimedKeys!=1)return SpringRead.None;
            double d=Math.Max(0,Bottom-Stack.SurfaceY(i,X));
            double l=TimedPulling?Math.Min(d,Bottom-(TimedHookY-TimedTether)):0;
            double limit=.5*Limit*Limit;
            kinetic=Math.Min(limit,Math.Min(limit,.5*Velocity*Velocity+(G-TimedDrag)*l)+G*(d-l));
            potential=Math.Min(TimedCapacity*TimedEfficiency,TimedStored+TimedDrag*l*TimedEfficiency);
            resistance=Stack[i].Resistance(X);
            return kinetic+1e-8>=resistance?SpringRead.AlreadyOpen:kinetic+potential+1e-8>=resistance?SpringRead.InRange:SpringRead.TooHard;
        }
        // A broad clutch engagement around 0.30s, with weaker early/late
        // bites. The HUD uses the exact same cam profile as the solver.
        internal static double TimedBite(double lead)=>Math.Max(.12,1-Math.Max(0,Math.Abs(lead-.30)-.12)/.40);
        internal bool KeyTimed()
        {
            int rank=TimedSight;if(rank<0)return false;
            if(TimedKeys==0)timedFirst=Time;
            else {timedSecond=Time;TimedGain=TimedBite(TimedLead);}
            TimedKeys++;TimedPending=rank;return true;
        }
        void TimedBefore(int rank)
        {
            if(TimedKeys!=2||TimedPending!=rank||TimedStored<=0)return;
            TimedStrike=Count;TimedContactV=Velocity;
            TimedReturn=TimedStored*TimedGain;TimedStored=0;TimedPending=-1;timedHook=false;
            Velocity=Math.Sqrt(Velocity*Velocity+2*TimedReturn);
        }
        void TimedAfter(Impact h)
        {
            if(timedHook&&Count-1!=TimedPump)timedHook=false; // a fresh physical contact dislodges the shoe
            if(h.IsFixture||TimedKeys==0)return;
            if(TimedKeys==1&&TimedPending==h.Storey)
            {
                TimedPump=Count-1;TimedPending=-1;
                if(h.Open) {
                    TimedDraw=Math.Min(TimedCapacity,h.Left*TimedCapture);
                    TimedStored=TimedDraw*TimedEfficiency;timedBankOpen=OpenedCount+1;
                    timedHook=true;TimedHookY=Bottom;
                    Velocity=Math.Sqrt(2*Math.Max(0,h.Left-TimedDraw));
                }
            }
            else if(TimedStored>0&&OpenedCount+1-timedBankOpen>=TimedHold)TimedStored=0;
        }
        internal bool ProvesTimed()
        {
            if(!TimedFitted||State!=Phase.Stopped||TimedKeys<0||TimedKeys>2||X!=AimX||sideMoved||
                PadFitted||RotorFitted||ExcursionFitted||HasCampaignRaz||DeveloperMass)return false;
            var r=new Fall{HitPause=false};
            if(!r.SetStack(Stack)||LaunchRank!=0&&!r.SetGarageLaunch(LaunchRank))return false;r.Aim(AimX);
            if(Strata!=null&&!r.BindStrata(Strata)||!r.BindTimed(true)||!r.Release())return false;
            int k=0,pins=pulsed;
            while(k<TimedKeys||pins!=0)
            {
                double key=k<TimedKeys?(k==0?timedFirst:timedSecond):double.PositiveInfinity;
                double pulse=double.PositiveInfinity;int pin=0;
                for(int j=0;j<30&&pins!=0;j++)if((pins&(1<<j))!=0&&pulseTimes[j]<pulse){pulse=pulseTimes[j];pin=1<<j;}
                double at=Math.Min(key,pulse);
                if(!double.IsFinite(at)||at<r.Time||at>Time)return false;
                if(at>r.Time)r.Tick(at-r.Time+Step*.00001);
                if(r.Time!=at||r.State!=Phase.Falling)return false;
                if(pulse<=key){if(r.PulseCandidate()!=pin||!r.PulseStrata())return false;pins&=~pin;}
                else {if(!r.KeyTimed())return false;k++;}
            }
            r.Tick(600);
            if(r.State!=State||r.Count!=Count||r.TimedPump!=TimedPump||r.TimedStrike!=TimedStrike||r.TimedKeys!=TimedKeys||
                r.TimedStored!=TimedStored||r.TimedWork!=TimedWork||r.TimedDraw!=TimedDraw||r.TimedGain!=TimedGain||r.TimedReturn!=TimedReturn||
                r.TimedContactV!=TimedContactV||r.Time!=Time||r.Bottom!=Bottom||r.StopFloor!=StopFloor||r.OpenedCount!=OpenedCount||r.NewStrata!=NewStrata)return false;
            for(int j=0;j<Count;j++)
            {var a=Events[j];var b=r.Events[j];if(a.Floor!=b.Floor||a.Storey!=b.Storey||a.Time!=b.Time||a.X!=b.X||a.Speed!=b.Speed||
                a.NominalResistance!=b.NominalResistance||a.StrataBit!=b.StrataBit||a.Open!=b.Open||a.Boosted!=b.Boosted||
                a.Bypassed!=b.Bypassed||a.IsCoreTarget!=b.IsCoreTarget)return false;}
            return true;
        }

        internal ExcursionCourse Excursion {get;private set;}
        internal ExcursionCourse.Flight OutsideFlight {get;private set;}
        internal bool ExcursionFitted=>Excursion!=null;
        internal bool InExcursion=>OutsideFlight!=null&&ExcursionGap==0&&State==Phase.Falling;
        internal int ExcursionGap {get;private set;}
        internal int ExcursionArrival=>OutsideFlight?.Rank??-1;
        internal double WorldX=>InExcursion?OutsideFlight.At(Time-OutsideFlight.Start).X:
            X+(ExcursionGap>0?OutsideFlight.Offset:0);
        internal bool ExcursionWindow=>ExcursionFitted&&State==Phase.Falling&&OutsideFlight==null&&
            stackFloor==Excursion.Door&&offered&&Bottom>Excursion.DoorY+2.6;
        bool offered,arrivalImpulse;
        internal const int MomentumMaxCarryContacts=8,MomentumMaxReserveContacts=12;
        internal const double MomentumMaxReserveDrop=60;
        double excursionReserveEnergy;
        internal double MomentumReserveStored {get;private set;}
        internal double MomentumReserveUsedEnergy {get;private set;}
        internal double MomentumReserveBaseSpeed {get;private set;}
        internal int MomentumReserveContact {get;private set;}=-1;
        internal int MomentumReserveContacts {get;private set;}
        internal bool MomentumReserveUsed=>MomentumReserveContact>=0;
        internal double MomentumReserveRemainingEnergy=>State==Phase.Falling&&OutsideFlight!=null&&
            OutsideFlight.EndY-Bottom<=MomentumMaxReserveDrop?excursionReserveEnergy:0;
        internal int MomentumReserveRemainingContacts=>MomentumReserveRemainingEnergy>0?MomentumMaxReserveContacts-MomentumReserveContacts:0;
        double excursionCarryCap;
        internal double MomentumCarryLaunchSpeed {get;private set;}
        internal int MomentumCarryContact {get;private set;}=-1; // first contiguous post-roof contact
        internal int MomentumCarryContacts {get;private set;}
        internal double MomentumCarrySpeed=>excursionCarryCap;
        internal int MomentumCarryRemaining=>MomentumCarryPending?MomentumMaxCarryContacts-MomentumCarryContacts:0;
        internal bool MomentumCarryPending=>excursionCarryCap>Limit;
        internal bool MomentumCarryUsed=>MomentumCarryContact>=0;
        internal bool CanExcursionMomentum=>InExcursion&&OutsideFlight.CanMomentum(Time-OutsideFlight.Start);
        internal bool TryExcursionMomentum()=>CanExcursionMomentum&&OutsideFlight.LockMomentum(Time-OutsideFlight.Start);
        internal bool CanExcursionTurnout=>InExcursion&&OutsideFlight.CanTurnout(Time-OutsideFlight.Start);
        internal bool TryExcursionTurnout()=>CanExcursionTurnout&&OutsideFlight.SelectTurnout(Time-OutsideFlight.Start);
        internal bool BindExcursion(ExcursionCourse plan)
        {
            if(State==Phase.Stopped||Time!=0||Count!=0||OpenedCount!=0)return false;
            Excursion=plan!=null&&ReferenceEquals(plan.Tower,Stack)&&LaunchRank==0&&!DeveloperMass&&!RotorFitted&&!PadFitted&&!TimedFitted&&
                !HasCampaignRaz&&PickupCount==0&&!sideLoan?plan:null;
            return Excursion!=null;
        }
        internal bool CanExcursion(int direction)
        {
            if(InExcursion)return direction==-1&&CanExcursionTurnout||OutsideFlight.CanTrim(Time-OutsideFlight.Start,direction);
            return ExcursionWindow&&ExcursionCourse.Flight.Launch(Excursion,direction,Time,X,Bottom,Velocity)!=null;
        }
        internal bool FlyOutside(int direction)
        {
            if(!CanExcursion(direction))return false;
            if(InExcursion)return direction==-1&&TryExcursionTurnout()||OutsideFlight.Trim(Time-OutsideFlight.Start,direction);
            OutsideFlight=ExcursionCourse.Flight.Launch(Excursion,direction,Time,X,Bottom,Velocity);
            Held=0;return OutsideFlight!=null;
        }
        void AdvanceOutside(ref double t)
        {
            var f=OutsideFlight;double end=f.Start+f.Duration;
            double used=Math.Min(t,Math.Max(0,end-Time));
            Time+=used;t-=used;var pose=f.At(Time-f.Start);
            Bottom=pose.Y;Velocity=pose.VY;
            if(end-Time<=1e-10)
            {
                // Both paths meet a fixture-free, physical roof deck. Local
                // coordinates change origin, not physical world position.
                Time=end;Bottom=f.EndY;X=f.LocalArrival;stackFloor=f.Rank;
                // Rotation of a bounded fraction of the existing lateral KE
                // occurs exactly at contact. No-lock stays bit-identical.
                if(f.MomentumQuality>0)Velocity=f.MomentumImpactSpeed;
                ExcursionGap=f.Rank-Excursion.Door;arrivalImpulse=true;
                sweptFixture=false;stackFixture=false;
            }
            Position?.Invoke(Time,Bottom);
        }
        internal bool ProvesExcursion()
        {
            if(!ExcursionFitted||State!=Phase.Stopped||RotorFitted||HasCampaignRaz||DeveloperMass)return false;
            if(OutsideFlight==null)return ExcursionGap==0&&X==AimX&&!sideMoved;
            var flight=OutsideFlight;
            if(ExcursionGap!=flight.Rank-Excursion.Door||ExcursionGap<=0||!flight.ValidMomentumWitness||!flight.ValidTurnoutWitness)return false;
            var check=new Fall{HitPause=false};
            if(!check.SetStack(Stack))return false;
            check.Aim(AimX);
            if(Strata!=null&&!check.BindStrata(Strata)||!check.BindExcursion(Excursion)||!check.Release())return false;
            int commands=pulsed;bool departed=false,trimmed=flight.TrimDirection==0,locked=!flight.MomentumLocked,turned=!flight.TurnoutSelected;
            while(!departed||!trimmed||!locked||!turned||commands!=0)
            {
                double departure=departed?double.PositiveInfinity:flight.Start;
                double trim=trimmed?double.PositiveInfinity:flight.Start+flight.TrimAt;
                double lockTime=locked?double.PositiveInfinity:flight.Start+flight.MomentumAt;
                double turnTime=turned?double.PositiveInfinity:flight.Start+flight.TurnoutAt;
                double pulse=double.PositiveInfinity;int pin=0;
                if(commands!=0)for(int j=0;j<30;j++)if((commands&(1<<j))!=0&&pulseTimes[j]<pulse){pulse=pulseTimes[j];pin=1<<j;}
                double at=Math.Min(Math.Min(departure,trim),Math.Min(turnTime,Math.Min(lockTime,pulse)));
                if(!double.IsFinite(at)||at<check.Time||at>Time)return false;
                // Offer pause is wall-only; the fresh proof skips it by adding
                // its elapsed budget without advancing simulated contact time.
                if(at>check.Time)check.TickIgnoringOffer(at-check.Time+Step*.00001);
                if(Math.Abs(check.Time-at)>1e-9||check.State!=Phase.Falling)return false;
                if(pulse<=Math.Min(turnTime,Math.Min(lockTime,Math.Min(departure,trim)))){if(check.PulseCandidate()!=pin||!check.PulseStrata())return false;commands&=~pin;}
                else if(departure<=Math.Min(turnTime,Math.Min(trim,lockTime))){if(!check.FlyOutside(flight.Direction))return false;departed=true;}
                else if(trim<=Math.Min(turnTime,lockTime)){if(!check.FlyOutside(flight.TrimDirection))return false;trimmed=true;}
                else if(lockTime<=turnTime){if(!check.TryExcursionMomentum())return false;locked=true;}
                else{if(!check.TryExcursionTurnout())return false;turned=true;}
            }
            check.TickIgnoringOffer(600);
            if(check.State!=State||check.ExcursionGap!=ExcursionGap||check.StopFloor!=StopFloor||check.Count!=Count||
                check.Time!=Time||check.Bottom!=Bottom||check.X!=X||check.NewStrata!=NewStrata||check.OpenedCount!=OpenedCount||
                check.OutsideFlight==null||check.OutsideFlight.MomentumAt!=flight.MomentumAt||
                check.OutsideFlight.TurnoutAt!=flight.TurnoutAt||check.OutsideFlight.Duration!=flight.Duration||
                check.OutsideFlight.LocalArrival!=flight.LocalArrival||
                check.MomentumCarryContact!=MomentumCarryContact||check.MomentumCarryContacts!=MomentumCarryContacts||check.MomentumCarryLaunchSpeed!=MomentumCarryLaunchSpeed||check.excursionCarryCap!=excursionCarryCap||
                check.MomentumReserveStored!=MomentumReserveStored||check.MomentumReserveUsedEnergy!=MomentumReserveUsedEnergy||check.MomentumReserveBaseSpeed!=MomentumReserveBaseSpeed||
                check.MomentumReserveContact!=MomentumReserveContact||check.MomentumReserveContacts!=MomentumReserveContacts||check.excursionReserveEnergy!=excursionReserveEnergy)return false;
            for(int i=0;i<Count;i++)
            {
                var a=Events[i];var b=check.Events[i];
                if(a.Storey!=b.Storey||a.Floor!=b.Floor||a.Time!=b.Time||a.X!=b.X||a.Speed!=b.Speed||
                    a.NominalResistance!=b.NominalResistance||a.Open!=b.Open||a.StrataBit!=b.StrataBit||
                    a.Bypassed!=b.Bypassed||a.Boosted!=b.Boosted||a.IsCoreTarget!=b.IsCoreTarget)return false;
            }
            return true;
        }
        bool ignoreOffer;
        void TickIgnoringOffer(double dt){ignoreOffer=true;Tick(dt);ignoreOffer=false;}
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
            if(!MassPickup.CampaignGeometry(Stack)||DeveloperMass||enabled&&TimedFitted||Board!=BoardPlacement.Off||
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
            Excursion=null;OutsideFlight=null;ExcursionGap=0;offered=arrivalImpulse=false;
            excursionCarryCap=MomentumCarryLaunchSpeed=0;MomentumCarryContact=-1;MomentumCarryContacts=0;
            excursionReserveEnergy=MomentumReserveStored=MomentumReserveUsedEnergy=MomentumReserveBaseSpeed=0;MomentumReserveContact=-1;MomentumReserveContacts=0;
            TimedFitted=false;TimedKeys=timedBankOpen=0;TimedMark=TimedPump=TimedStrike=TimedPending=-1;
            timedHook=false;TimedHookY=TimedWork=TimedDraw=TimedReturn=TimedGain=TimedStored=TimedContactV=timedFirst=timedSecond=0;
            PadFitted=InPadArc=false;PadSpent=padLastOpen=PadArmedSide=0;padArmRank=-1;padSelected=0;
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
        static double TimeToFall(double d,double v,double cap=Limit)
        {
            double toCap=Math.Max(0,(cap-v)/G);
            double coast=v*toCap+.5*G*toCap*toCap;
            return d<=coast ? (Math.Sqrt(v*v+2*G*d)-v)/G : toCap+(d-coast)/cap;
        }

        static double TimeUnder(double d,double v,double g,double cap)
        {
            double at=Math.Max(0,(cap-v)/g),dx=v*at+.5*g*at*at;
            return d<=dx?(Math.Sqrt(v*v+2*g*d)-v)/g:at+(d-dx)/cap;
        }

        // A shoe hooked into the just-fractured bed reels out one short
        // mechanical tape. The measured resisting work is F*dy, not a
        // multiplier on a later impact. Excess above capacity becomes heat.
        bool PullTimed(double target,ref double t)
        {
            double original=Bottom,limit=TimedHookY-TimedTether,plane=Math.Max(target,limit),d=Math.Max(0,Bottom-plane);
            double a=G-TimedDrag,until=TimeUnder(d,Velocity,a,Limit),used=Math.Min(until,t);
            double accelerating=Math.Min(used,Math.Max(0,(Limit-Velocity)/a));
            bool reached=until<=used+1e-12;
            Bottom=reached?plane:Bottom-(Velocity*accelerating+.5*a*accelerating*accelerating+Limit*(used-accelerating));
            double work=TimedDrag*Math.Max(0,original-Bottom);
            TimedWork+=work;TimedStored=Math.Min(TimedCapacity*TimedEfficiency,TimedStored+work*TimedEfficiency);
            Velocity=Math.Min(Limit,Velocity+a*accelerating);Time+=used;t-=used;
            if(reached&&plane==limit)timedHook=false;
            Position?.Invoke(Time,Bottom);return reached&&plane==target;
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
            if(TimedPulling)return PullTimed(target,ref t);
            double before=Velocity,cap=arrivalImpulse?Math.Max(16,before):MomentumCarryPending?excursionCarryCap:Limit;
            double toCap=Math.Max(0,(cap-before)/G);
            double until=TimeToFall(Math.Max(0,Bottom-target),before,cap);
            double used=Math.Min(until,t);
            double accel=Math.Min(toCap,used);
            Bottom-=before*accel+.5*G*accel*accel+cap*(used-accel);
            if(lateral!=0)X+=lateral*used;
            Velocity=Math.Min(cap,before+G*accel);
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
                if(InExcursion){AdvanceOutside(ref t);continue;}
                if(InPadArc){AdvancePad(ref t);continue;}
                int bay=stackFloor;
                // Offer on the real aperture plane after the whole washer
                // has cleared the previous deck. The brief wall-only hold
                // leaves a human-sized choice without changing the route.
                if(ExcursionFitted&&OutsideFlight==null&&!offered&&bay==Excursion.Door&&Bottom>=Excursion.ExitPlane)
                {
                    if(!AdvanceTo(Excursion.ExitPlane,ref t))continue;
                    offered=true;if(!ignoreOffer)Held=Math.Max(Held,1.35);
                    continue;
                }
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
                if(!fixture&&PadArmedSide!=0&&CatchPad(bay))continue;
                bool charge=!fixture&&bay<LowestAuthoredFloor&&Charge==ChargePhase.Armed;
                if(charge)Charge=ChargePhase.Spent;
                double resistance=fixture?module.FixtureResistance:module.Resistance(X);int structuralBit=0;
                if(Strata!=null)
                {
                    if(fixture&&StructuralLip(bay,out structuralBit,out var lipCost))resistance=lipCost;
                    if(!fixture)resistance=Strata.Slab(bay,Strata.Initial|NewStrata,resistance);
                }
                bool reserveImpact=false;
                if(!arrivalImpulse&&excursionReserveEnergy>0)
                {
                    MomentumReserveContacts++;
                    if(MomentumReserveContacts>MomentumMaxReserveContacts||OutsideFlight.EndY-Bottom>MomentumMaxReserveDrop)excursionReserveEnergy=0;
                    else if(!fixture&&module.Material==FloorMaterial.Braced&&resistance>.5*Velocity*Velocity+1e-8)
                    {
                        // Actual hard deck has just been reached. Release
                        // the bounded, already-captured spring energy only now;
                        // never insert a contact or change the arrival time.
                        double beforeReserve=Velocity,extra=Math.Min(excursionReserveEnergy,Math.Max(0,.5*(13.6*13.6-Velocity*Velocity)));
                        if(extra>0)
                        {
                            Velocity=Math.Min(13.6,Math.Sqrt(Velocity*Velocity+2*extra));
                            reserveImpact=true;MomentumReserveBaseSpeed=beforeReserve;MomentumReserveUsedEnergy=.5*(Velocity*Velocity-beforeReserve*beforeReserve);MomentumReserveContact=Count;
                        }
                        excursionReserveEnergy=0; // one discharge, remainder dissipates
                    }
                    if(MomentumReserveContacts>=MomentumMaxReserveContacts)excursionReserveEnergy=0;
                }
                if(TimedFitted&&!fixture)TimedBefore(bay);
                var contact=new Impact(fixture?-1:bay,X,Time,Velocity,resistance,
                    DeveloperMass&&bay<Stack.LowestAuthoredFloor,bay,charge,core,structuralBit);
                if(charge&&HasCampaignRaz){razSpentAt=Count;razImpact=contact;}
                Events[Count++]=contact;
                bool roofImpact=arrivalImpulse,carryImpact=MomentumCarryPending;arrivalImpulse=false;
                if(carryImpact){if(MomentumCarryContact<0)MomentumCarryContact=Count-1;MomentumCarryContacts++;excursionCarryCap=0;}
                if(contact.Open&&bay<Stack.LowestAuthoredFloor)
                {
                    Velocity=Math.Sqrt(2*contact.Left);
                    if(roofImpact)
                    {
                        // One caught spring retains only a graded fraction of
                        // the real post-fracture residual above stock cap.
                        // Every subsequent real contact spends that energy;
                        // coast at the current residual cap without additive
                        // gravity above it, up to 8 actual contacts total.
                        double q=OutsideFlight?.MomentumQuality??0;
                        if(q>0&&OutsideFlight.Direction>0)excursionReserveEnergy=MomentumReserveStored=OutsideFlight.MomentumReserveEnergy;
                        if(q>0&&Velocity>Limit)
                        {
                            Velocity=Math.Min(Velocity,Limit+q*(Velocity-Limit));
                            if(Velocity>Limit)excursionCarryCap=MomentumCarryLaunchSpeed=Velocity;
                        }
                        else Velocity=Math.Min(Limit,Velocity); // exact stock/no-lock dissipation
                    }
                    else if(carryImpact)
                    {
                        // Velocity has already been reduced by this actual
                        // contact's resistance. No re-arming, multiplier, or
                        // stored energy is added; the next cap is exactly
                        // that residual, and naturally ends at stock speed.
                        if(MomentumCarryContacts<MomentumMaxCarryContacts&&Velocity>Limit)excursionCarryCap=Velocity;
                        else Velocity=Math.Min(Limit,Velocity);
                    }
                    else if(reserveImpact)Velocity=Math.Min(Limit,Velocity); // stored spring is not a second carry
                    if(TimedFitted){TimedAfter(contact);if(TimedStrike==Count-1)Velocity=Math.Min(Limit,Velocity);}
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
                    if(TimedFitted){TimedAfter(contact);TimedStored=0;}
                    StopFloor=bay; State=Phase.Stopped; Velocity=0;excursionReserveEnergy=0;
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

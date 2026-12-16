using System;

namespace DropIt
{
    // The audited experiment, never a campaign constructor or a save source.
    // Rendering, UI, and both .NET route audits all read this same authority.
    internal sealed class UpperMilestoneRoutes
    {
        internal const int Split=TowerStack.UpperRouteSplit,Cart=9,Merge=TowerStack.UpperRouteMerge,
            Receiving=TowerStack.UpperRouteReceiving;
        internal const double Reach=FirstMilestone.Tolerance,Window=FirstMilestone.Window,AuthoredSplitMarker=.62;
        static readonly double[] Planes={Fall.BottomAt(FirstMilestone.MarkerDepth),
            Fall.SlabY(FirstMilestone.Transition)-.30,Fall.SlabY(Cart)-2.40};
        static readonly int[] Previous={FirstMilestone.Entry,FirstMilestone.Transition,Cart};
        internal static readonly Tune Verified=new Tune(36,AuthoredSplitMarker,.34);
        internal readonly TowerStack Deck, Stock;
        internal readonly FirstMilestone Original;
        internal readonly double Centre;
        internal readonly Tune Knobs;
        internal readonly bool Onward,Spring,Rehearsal;
        internal int CueCount=>Onward?4:3;
        internal int Direction=>Original.Direction;
        internal double Approach=>Original.Approach;
        internal int CartSide=>Direction;
        internal static double HorizontalPeak(double travel)=>travel*4/(3*Fall.SideDuration);
        internal readonly struct Tune
        {
            public readonly double Brace,SplitTravel,MergeTravel,Mass,V0;
            internal Tune(double brace,double split,double merge,double mass=1,double v0=0)
            {Brace=brace;SplitTravel=split;MergeTravel=merge;Mass=mass;V0=v0;}
            internal double TravelAt(int i)=>i==0?Fall.SideTravel:i==1?SplitTravel:MergeTravel;
            internal bool Valid=>Brace is 34 or 36&&SplitTravel>=.40&&SplitTravel<=.75&&MergeTravel>=.22&&MergeTravel<=.42&&
                Mass>=1&&Mass<=1.0625&&V0>=0&&V0<=1.167;
        }
        static FloorModule Gate(FloorModule f,double strong,double weak,int mask,double shift)=>new FloorModule(f.Shell,f.Role,
            FloorMaterial.Braced,f.Fixture,f.FixtureX,f.FixtureResistance,strong,weak,mask,-1,f.Section,f.Style,shift);
        internal static UpperMilestoneRoutes Open(bool preview,TowerStack stock)=>Study(preview,stock,Verified,false);
        internal static UpperMilestoneRoutes OpenOnward(bool preview,TowerStack stock)=>Study(preview,stock,Verified,true);
        internal static UpperMilestoneRoutes OpenSpring(bool preview,TowerStack stock)=>Study(preview,stock,Verified,true,true);
        internal static UpperMilestoneRoutes OpenRehearsal(bool preview,TowerStack stock)=>Study(preview,stock,Verified,true,true,true);
        // Offline variants remain confined to the existing, shorter course.
        internal static UpperMilestoneRoutes Study(bool preview,TowerStack stock,in Tune tune)=>Study(preview,stock,tune,false);
        static UpperMilestoneRoutes Study(bool preview,TowerStack stock,in Tune tune,bool onward,bool spring=false,bool rehearsal=false)
        {
            if(!preview||!tune.Valid||stock?.Recipe!=TowerRecipe.CampaignSlice||stock.FloorCount!=CampaignFull.FloorCount||
                stock.Campaign?.DetachedCore!=true||
                !stock.Campaign.IsUpper(spring?UpperSpringLeg.Stop:onward?UpperTransferLeg.Stop:Receiving))return null;
            var first=FirstMilestone.Open(true,stock);
            if(first==null)return null;
            return new UpperMilestoneRoutes(stock,first,tune,onward,spring,rehearsal);
        }
        UpperMilestoneRoutes(TowerStack stock,FirstMilestone first,in Tune tune,bool onward,bool spring,bool rehearsal)
        {
            Knobs=tune;Stock=stock;Original=first;Onward=onward;Spring=spring;Rehearsal=rehearsal;
            Centre=Approach+Direction*Fall.SideTravel;
            var all=new FloorModule[stock.FloorCount];
            for(int i=0;i<all.Length;i++)all[i]=i<FirstMilestone.Receiving?first.Deck[i]:stock[i];
            int a=Direction>0?1:2,b=a+1;
            all[Split]=Gate(all[Split],tune.Brace,10,(1<<a)|(1<<b),Centre-(TowerStack.LaneX(a)+TowerStack.LaneX(b))*.5);
            all[Merge]=Gate(all[Merge],tune.Brace,10,1<<2,Centre);
            all[Receiving]=Gate(all[Receiving],44,0,0,0);
            var f=all[Cart];
            // Exactly the audited floor-9 sweep. One render prop reacts to
            // this fixture impact, not to the deck, a timer, or a button.
            all[Cart]=new FloorModule(f.Shell,f.Role,f.Material,FloorFixture.Desk,Centre+CartSide*Fall.Edge,3,
                f.Strong,f.Weak,f.WeakMask,f.SupportLane,f.Section,f.Style,f.WeakShift);
            for(int i=0;i<=Receiving;i++)
            {
                var m=all[i];
                if(m.Supported)throw new InvalidOperationException("The upper trial cannot scale a fixed support brace.");
                if(tune.Mass!=1)
                    all[i]=new FloorModule(m.Shell,m.Role,m.Material,m.Fixture,m.FixtureX,m.FixtureResistance/tune.Mass,
                        m.Strong/tune.Mass,m.Weak/tune.Mass,m.WeakMask,m.SupportLane,m.Section,m.Style,m.WeakShift);
            }
            if(Onward)UpperTransferLeg.Author(all,Centre);
            if(Spring)UpperSpringLeg.Author(all,Centre,Direction);
            Deck=TowerStack.ComposeUpperRoutes(stock,all,Approach);
        }
        internal bool IsCart(int rank)=>rank==Cart&&Deck[rank].Fixture==FloorFixture.Desk;
        internal double GateCentre(int rank,int lane)=>Deck[rank].WeakX(lane);
        internal bool WeakLane(int rank,int lane)=>Deck[rank].HasWeakLane(lane);
        internal double MarkerBottom(int index)=>index==UpperTransferLeg.Cue?UpperTransferLeg.MarkerY:Planes[index];
        internal double MarkerX(int index,int side)=>index switch
        {
            0=>Approach,1=>Centre,2=>Centre+side*AuthoredSplitMarker,
            UpperTransferLeg.Cue=>Centre+side*(Knobs.SplitTravel-Knobs.MergeTravel),
            _=>throw new ArgumentOutOfRangeException(nameof(index))
        };
        static int PreviousSlab(int index)=>index==UpperTransferLeg.Cue?Receiving:Previous[index];
        static double WindowAt(int index)=>index==UpperTransferLeg.Cue?UpperTransferLeg.Window:Window;
        double TravelAt(int index)=>index==UpperTransferLeg.Cue?UpperTransferLeg.Travel:Knobs.TravelAt(index);
        internal Session NewSession()=>new Session(this);

        internal sealed class Session
        {
            readonly UpperMilestoneRoutes course;
            readonly bool[] seen;
            readonly double[] cueTime,cueX,accepted;
            readonly int[] used;
            int offers;
            double previous,age;
            int offer=-1;
            bool held,armed,settled;
            internal Fall Body {get;}=new Fall();
            internal readonly UpperSpringLeg.Attempt Spring;
            internal readonly UpperRouteMemory Memory;
            internal bool SpringFinish=>CurrentFinish&&course.Spring&&Body.StopFloor==UpperSpringLeg.Stop;
            internal bool CoastFinish=>CurrentFinish&&course.Spring&&Body.StopFloor==UpperSpringLeg.Shelf;
            internal bool StarterDone {get; private set;}
            internal bool CurrentFinish {get; private set;}
            internal bool CartHit {get; private set;}
            internal double CartHitTime {get; private set;}=-1;
            internal double CartContactX {get; private set;}
            internal int CueCount=>course.CueCount;
            internal double OfferWindow=>offer<0?Window:WindowAt(offer);
            internal int CurrentOffer=>Body.State==Fall.Phase.Falling&&offer>=0&&age<OfferWindow-1e-10&&used[offer]==0?offer:-1;
            internal double Remaining=>CurrentOffer>=0?Math.Max(0,OfferWindow-age):0;
            internal int Offers=>offers;
            internal bool Collected(int i)=>cueTime[i]>=0;
            internal double CueTime(int i)=>cueTime[i];
            internal double CueX(int i)=>cueX[i];
            internal double Accepted(int i)=>accepted[i];
            internal int Used(int i)=>used[i];
            internal int Route=>used[1];
            internal int OutboundDirection=>course.Onward&&Route!=0&&used[2]==-Route?Route:0;
            internal int UpcomingMarker
            {
                get
                {
                    if(!StarterDone||Body.State==Fall.Phase.Stopped)return -1;
                    for(int i=0;i<CueCount;i++)
                        if(!seen[i]&&(i==0||Body.OpenedCount>=PreviousSlab(i))&&
                            (i!=UpperTransferLeg.Cue||OutboundDirection!=0))return i;
                    return -1;
                }
            }
            internal int ReturnDirection=>-Math.Sign((cueTime[2]>=0?cueX[2]:Body.X)-course.Centre);
            internal double LeadAt(int i,int rank)
            {
                if(cueTime[i]<0)return -1;
                for(int n=0;n<Body.Count;n++)if(Body.Events[n].Floor==rank)return Body.Events[n].Time-cueTime[i];
                return -1;
            }
            internal Session(UpperMilestoneRoutes course)
            {
                this.course=course;
                if(course.Spring)Spring=new UpperSpringLeg.Attempt();
                if(course.Rehearsal)Memory=new UpperRouteMemory();
                seen=new bool[CueCount];cueTime=new double[CueCount];cueX=new double[CueCount];
                accepted=new double[CueCount];used=new int[CueCount];
                if(!Body.SetStack(course.Deck))throw new InvalidOperationException("Upper route could not bind.");
                Body.Position+=Position;Body.Contact+=Contact;
                Clear();
            }
            internal bool Aim(double x)
            {
                if(Body.State==Fall.Phase.Falling||!double.IsFinite(x))return false;
                Body.Aim(x);Clear();return true;
            }
            internal bool Align()=>Aim(course.Approach);
            internal bool Release()
            {
                if(Body.State!=Fall.Phase.Aiming)return false;
                armed=StarterDone;
                if(!Body.StartUpperTrial(course.Deck,course.Knobs.V0,armed))return false;
                Clear(keepArmed:true);return true;
            }
            internal bool Retry()=>Body.State==Fall.Phase.Stopped&&Aim(Body.AimX)&&Release();
            internal bool ReplayLearned()
            {
                if(Body.State!=Fall.Phase.Stopped||Memory==null||Memory.Learned==0||!Aim(Memory.AimX)||!Release())return false;
                Memory.Begin();
                return true;
            }
            internal void FreezeInput(){held=true;Spring?.Freeze();}
            internal void Frame(double wall,int key,bool focused=true,bool springKey=false)
            {
                if(!focused){FreezeInput();return;}
                if(!double.IsFinite(wall)||wall<=0||Body.State!=Fall.Phase.Falling)return;
                wall=Math.Min(.25,wall);
                int p=offer,current=CurrentOffer;
                bool edge=key!=0&&!held;held=key!=0;
                int automatic=Memory?.Step(current,age,key)??0;
                int action=automatic!=0?automatic:edge&&(key==-1||key==1)?key:0;
                if(current==p&&p>=0&&action!=0&&Body.PushUpperTrial(course.Deck,action,course.TravelAt(p)))
                {
                    used[p]=action;accepted[p]=age;
                    if(automatic!=0)Memory.Borrowed(p);
                }
                if(Spring!=null)
                {
                    var requested=Spring.Sample(wall,springKey);
                    if(requested!=UpperSpringLeg.Power.None)
                        Spring.Resolve(requested,Body.PushUpperSpring(course.Deck,-Route,requested));
                }
                Body.Tick(wall);
                if(offer==p&&offer>=0)age+=wall;
                if(Body.State==Fall.Phase.Stopped)Settle();
            }
            void Position(double time,double y)
            {
                for(int i=0;i<seen.Length;i++)
                {
                    double plane=course.MarkerBottom(i);
                    if(seen[i]||previous<plane||y>plane)continue;
                    seen[i]=true;
                    if(!armed||!Body.IsOpen(PreviousSlab(i)))continue;
                    double x=Body.X;
                    int side=Math.Sign(x-course.Centre);
                    if(i==UpperTransferLeg.Cue&&(side==0||side!=OutboundDirection))continue;
                    if(Math.Abs(course.MarkerX(i,side)-x)>Reach+1e-10)continue;
                    cueTime[i]=time;cueX[i]=x;offer=i;age=0;offers++;
                }
                if(Spring!=null&&!Spring.Granted&&previous>=UpperSpringLeg.SweepY&&y<=UpperSpringLeg.SweepY&&
                    armed&&Body.IsOpen(UpperSpringLeg.Entry)&&Offers==4&&Route!=0&&used[2]==-Route&&used[3]==Route&&
                    Math.Abs(Body.X-(course.Centre+Route*(course.Knobs.SplitTravel-course.Knobs.MergeTravel+UpperTransferLeg.Travel)))<=Reach+1e-10)
                {
                    Spring.Open(time,Body.X);
                    Memory?.HandOff(); // the spring never belongs to the replay
                }
                previous=y;
            }
            void Contact(Fall.Impact hit)
            {
                if(!CartHit&&hit.IsFixture&&course.IsCart(hit.Storey)&&hit.Open&&!hit.Boosted&&!hit.Bypassed)
                {CartHit=true;CartHitTime=hit.Time;CartContactX=hit.X;}
            }
            void Settle()
            {
                if(settled||Body.Count<1||Body.Stack!=course.Deck||Body.DeveloperMass)return;
                settled=true;
                var stop=Body.Events[Body.Count-1];
                if(stop.Open||stop.Boosted||stop.Bypassed||!Body.IsOpen(0)||!Body.IsOpen(1)||stop.Storey!=Body.StopFloor)return;
                StarterDone=true;
                Memory?.Observe(Body,course.Deck,used,course.Direction);
                bool reaches=course.Onward?Body.IsOpen(Receiving)&&Body.IsOpen(UpperTransferLeg.Gate)&&
                    Body.IsOpen(UpperTransferLeg.Lip)&&used[3]==Route&&
                    (course.Spring?SpringResult():Body.StopFloor==UpperTransferLeg.Stop):Body.StopFloor==Receiving;
                CurrentFinish=armed&&Body.IsOpen(Split)&&Body.IsOpen(Merge)&&reaches&&
                    !stop.IsFixture&&used[0]==course.Direction&&used[1]!=0&&used[2]==-used[1]&&Offers==CueCount;
            }
            bool SpringResult()
            {
                if(Spring?.Granted!=true||!Body.IsOpen(UpperSpringLeg.Entry)||!Body.IsOpen(UpperSpringLeg.Fork))return false;
                return Spring.Spent==UpperSpringLeg.Power.None&&Body.StopFloor==UpperSpringLeg.Shelf||
                    Spring.Spent==UpperSpringLeg.Power.Full&&Body.IsOpen(UpperSpringLeg.Shelf)&&Body.IsOpen(UpperSpringLeg.Rail)&&
                    Body.StopFloor==UpperSpringLeg.Stop;
            }
            internal void Abort()
            {
                Body.AbortUpperTrial(course.Deck);Clear();
            }
            void Clear(bool keepArmed=false)
            {
                if(!keepArmed)armed=false;
                Array.Clear(seen,0,seen.Length);Array.Clear(used,0,used.Length);Array.Clear(cueX,0,cueX.Length);
                for(int i=0;i<CueCount;i++)cueTime[i]=accepted[i]=-1;
                previous=Fall.Start;offer=-1;age=0;offers=0;held=settled=CartHit=CurrentFinish=false;
                CartHitTime=-1;CartContactX=0;Spring?.Reset();Memory?.ClearAttempt();
            }
        }
    }

    // Additive continuation only. Lanes 1 and 3 are 2.40m apart. A washer
    // exiting on its original side is one move away from its own opening,
    // but deliberately cannot reach the opposite opening with one move.
    internal static class UpperTransferLeg
    {
        internal const int Cue=3, Gate=17, Lip=19, Stop=20;
        internal const double Window=1.95, Travel=.74;
        internal static double MarkerY=>Fall.SlabY(UpperMilestoneRoutes.Receiving)-.30;
        internal const int Outboard=(1<<1)|(1<<3);
        internal static FloorModule Brace(FloorModule room,double strong,int mask,double x)=>new(
            room.Shell,room.Role,FloorMaterial.Braced,room.Fixture,room.FixtureX,room.FixtureResistance,
            strong,mask==0?0:10,mask,-1,room.Section,room.Style,x);
        internal static void Author(FloorModule[] floors,double centre)
        {
            // The former 90m cap becomes a real receiving seam only here.
            // The new route has two full approach bays after that contact.
            int receiving=UpperMilestoneRoutes.Receiving;
            floors[receiving]=Brace(floors[receiving],44,1<<2,centre);
            floors[Gate]=Brace(floors[Gate],36,Outboard,centre);
            floors[Lip]=Brace(floors[Lip],36,Outboard,centre);
            floors[Stop]=Brace(floors[Stop],44,0,0);
        }
    }

    public sealed partial class Fall
    {
        bool IsUpperTrial(TowerStack deck)=>Stack==deck&&deck?.Recipe==TowerRecipe.UpperRoutesTrial&&
            deck.Campaign?.DetachedCore==true&&deck.FloorCount==CampaignFull.FloorCount&&!DeveloperMass&&
            PickupCount==0&&Board==BoardPlacement.Off&&!deck.Fork.Enabled;
        internal bool StartUpperTrial(TowerStack deck,double initialSpeed,bool earned)
        {
            if(State!=Phase.Aiming||!IsUpperTrial(deck)||!double.IsFinite(initialSpeed)||initialSpeed<0||initialSpeed>1.167)return false;
            sideLoan=earned;
            if(!Release())return false;
            Velocity=initialSpeed;return true;
        }
        internal bool PushUpperTrial(TowerStack deck,int direction,double travel)=>
            double.IsFinite(travel)&&travel>=.22&&travel<=.75&&PushUpperCourse(deck,direction,travel);
        // The extra range is only reachable by the E release in the spring
        // course after the legitimate receiving slab. The stock push keeps
        // its original range, contract, curve and vertical energy.
        internal bool PushUpperSpring(TowerStack deck,int direction,UpperSpringLeg.Power power)=>
            (power is UpperSpringLeg.Power.Short or UpperSpringLeg.Power.Full)&&
            Stack==deck&&deck?.Recipe==TowerRecipe.UpperRoutesTrial&&IsOpen(UpperSpringLeg.Entry)&&
            deck[UpperSpringLeg.Shelf].WeakMask==UpperSpringLeg.Central&&deck[UpperSpringLeg.Shelf].Weak==24&&
            !IsOpen(UpperSpringLeg.Fork)&&
            PushUpperCourse(deck,direction,power==UpperSpringLeg.Power.Full?UpperSpringLeg.Full:UpperSpringLeg.Short);
        bool PushUpperCourse(TowerStack deck,int direction,double travel)
        {
            if(!IsUpperTrial(deck)||State!=Phase.Falling||!sideLoan||OpenedCount<2||(direction!=1&&direction!=-1)||
                sideMoved&&Time<sideStart+SideDuration)return false;
            double displacement=UpperMilestoneRoutes.HorizontalPeak(travel)*Fall.SideDuration*.75;
            double destination=Math.Clamp(X+direction*displacement,-AimLimit,AimLimit);
            if(Math.Abs(destination-X)<=1e-8)return false;
            // Re-arm the same stock displacement curve after the previous
            // one settled. Only the endpoint changes, never Y or velocity.
            sideMoved=false;
            if(!TryPushSide(direction))return false;
            sideEnd=destination;return true;
        }
        internal void AbortUpperTrial(TowerStack deck)
        {
            if(!IsUpperTrial(deck))return;
            if(State==Phase.Falling)State=Phase.Aiming;
            Aim(AimX);sideLoan=false;
        }
    }
}

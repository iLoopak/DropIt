using System;

namespace DropIt
{
    // Private authoring preview only. Nothing in DropGame opens it by
    // default. No campaign plan, loot, unlock store or wallet is bridged.
    internal sealed class FirstMilestone
    {
        internal const int Decks=TowerStack.MilestoneDecks, Entry=TowerStack.MilestoneEntry,
            Collect=Entry+1, Transition=TowerStack.MilestoneTransition, Receiving=TowerStack.MilestoneReceiving;
        internal const double Tolerance=.105, Window=1.44;
        static readonly double Pad=Fall.SlabY(Collect)+5-Fall.BodyHalfHeight;
        internal static double MarkerDepth=>Fall.DepthAt(Pad);
        internal readonly TowerStack Deck;
        internal readonly int Direction;
        internal double Approach=>-.710*Direction;
        internal readonly struct Barrier
        {
            public readonly int Rank;
            public readonly double SeamFrom, SeamTo;
            public readonly RoomShell Shell;
            internal Barrier(TowerStack deck,int rank)
            {
                Rank=rank;var f=deck[rank];Shell=f.Shell;
                int lane=0;while(!f.HasWeakLane(lane))lane++;
                double x=f.WeakX(lane);SeamFrom=x-TowerStack.SeamHalfWidth;SeamTo=x+TowerStack.SeamHalfWidth;
            }
        }
        internal Barrier EntryBarrier=>new(Deck,Entry);
        internal Barrier TransitionBarrier=>new(Deck,Transition);
        internal Barrier ReceivingBarrier=>new(Deck,Receiving);
        static FloorModule Brace(FloorModule f,int lane,double shift)=>new(
            f.Shell,f.Role,FloorMaterial.Braced,f.Fixture,f.FixtureX,f.FixtureResistance,
            34,10,1<<lane,-1,f.Section,f.Style,shift);

        internal static FirstMilestone Open(bool explicitPreview,TowerStack stock)
        {
            var campaign=stock?.Campaign;
            if(!explicitPreview||stock?.Recipe!=TowerRecipe.CampaignSlice||campaign?.DetachedCore!=true||
                campaign.FirstBraced!=Entry||!campaign.IsUpper(Decks-1))return null;
            // Keep each authored room, fixture and the two physical warmups.
            // One mirrored, disjoint upper crossing; a visible receiving lintel
            // separates it from the next chapter, not an altitude catch.
            int dir=(stock.Seed&1u)==0?1:-1;
            var f=new FloorModule[Decks];
            for(int i=0;i<Decks;i++)f[i]=stock[i];
            f[Entry]=Brace(f[Entry],dir==1?1:3,dir*.18);
            f[Transition]=Brace(f[Transition],2,-dir*.15);
            f[Receiving]=Brace(f[Receiving],dir==1?4:0,0);
            var end=f[Decks-1];
            f[Decks-1]=new FloorModule(end.Shell,end.Role,FloorMaterial.Terminal,
                end.Fixture,end.FixtureX,end.FixtureResistance,48,0,0,-1,end.Section,end.Style);
            var t=TowerStack.ComposeFirstMilestone(stock.Seed,f,-dir*.710);
            var result=new FirstMilestone(t,dir);
            var a=result.EntryBarrier;var b=result.TransitionBarrier;
            if(a.SeamTo>=b.SeamFrom&&b.SeamTo>=a.SeamFrom)
                throw new InvalidOperationException("Cold static seams may not overlap.");
            return result;
        }
        FirstMilestone(TowerStack deck,int direction){Deck=deck;Direction=direction;}
        internal Session NewSession()=>new(this);

        internal enum Caption { Learn, Earned, Aligned, Fly, Cue, Wrong, Rest, Handoff }
        internal sealed class Session
        {
            readonly FirstMilestone course;
            bool flown,collectPassed,held,settled,aligned,armed;
            double waited;
            internal Fall Body {get;}
            internal bool StarterCompleted {get; private set;}
            internal bool MilestoneReached {get; private set;}
            internal bool CurrentHandoff {get; private set;}
            internal int DirectionTaken {get; private set;}
            internal int FirstCueEvent {get; private set;}
            internal double CueModelSeconds {get; private set;}=-1;
            internal double AcceptedDelay {get; private set;}=-1;
            internal bool Collected {get; private set;}
            internal bool Pending=>Collected&&DirectionTaken==0&&waited+1e-10<Window&&
                Body.State==Fall.Phase.Falling&&Body.OpenedCount<=Transition;
            internal double Remaining=>Pending?Math.Max(0,Window-waited):0;
            internal Caption View=>Body.State switch
            {
                Fall.Phase.Falling=>Pending?Caption.Cue:Caption.Fly,
                Fall.Phase.Stopped=>CurrentHandoff?Caption.Handoff:
                    DirectionTaken!=0&&DirectionTaken!=course.Direction?Caption.Wrong:
                    StarterCompleted?Caption.Earned:Caption.Rest,
                _=>aligned?Caption.Aligned:StarterCompleted?Caption.Earned:Caption.Learn
            };
            internal Session(FirstMilestone c)
            {
                course=c;Body=new Fall();
                if(!Body.SetStack(c.Deck))throw new InvalidOperationException("Bad isolated starter course.");
            }
            internal bool Aim(double x)
            {
                if(Body.State==Fall.Phase.Falling||!double.IsFinite(x))return false;
                bool reset=Body.State==Fall.Phase.Stopped;
                Body.Aim(x);
                if(reset){armed=false;ClearAttempt(false);}
                aligned=Math.Abs(Body.X-course.Approach)<=Tolerance+1e-10;
                return true;
            }
            internal bool Align()=>Aim(course.Approach);
            internal bool Release()
            {
                if(Body.State!=Fall.Phase.Aiming)return false;
                armed=StarterCompleted;
                Body.SetMilestoneSideFlag(course.Deck,armed);
                if(!Body.Release())return false;
                ClearAttempt(true);
                return true;
            }
            internal bool Retry()=>Body.State==Fall.Phase.Stopped&&Aim(Body.AimX)&&Release();
            internal void Frame(double wall,int key,bool focused=true)
            {
                if(!focused){held=true;return;}
                if(!double.IsFinite(wall)||wall<=0||Body.State!=Fall.Phase.Falling)return;
                bool edge=key!=0&&!held;
                held=key!=0;
                if(Pending&&edge&&(key==-1||key==1)&&Body.TryPushSide(key)){DirectionTaken=key;AcceptedDelay=waited;}
                if(Pending)waited+=wall;
                double before=Body.Bottom;
                Body.Tick(wall);
                if(armed&&!collectPassed&&before>=Pad&&Body.Bottom<=Pad)
                {
                    collectPassed=true;
                    Collected=Body.State==Fall.Phase.Falling&&Body.OpenedCount==Collect&&Body.IsOpen(0)&&
                        Body.IsOpen(1)&&Body.IsOpen(Entry)&&Math.Abs(Body.X-course.Approach)<=Tolerance+1e-10;
                    if(Collected){FirstCueEvent=Body.Count;CueModelSeconds=Body.Time;}
                }
                if(Body.State==Fall.Phase.Stopped)Settle();
            }
            internal void Abort()
            {
                if(Body.State==Fall.Phase.Falling)Body.AbortMilestoneMotion(course.Deck);
                armed=false;ClearAttempt(false);
            }
            void ClearAttempt(bool active)
            {
                flown=active;settled=collectPassed=held=Collected=CurrentHandoff=false;
                DirectionTaken=FirstCueEvent=0;waited=0;CueModelSeconds=AcceptedDelay=-1;
            }
            void Settle()
            {
                if(!flown||settled||!ReferenceEquals(Body.Stack,course.Deck)||Body.Count<=0||Body.DeveloperMass)return;
                settled=true;
                var stop=Body.Events[Body.Count-1];
                if(stop.Open||stop.Bypassed||stop.Boosted||stop.Storey!=Body.StopFloor||
                    !Body.IsOpen(0)||!Body.IsOpen(1))return;
                StarterCompleted=true;
                if(!armed||!Collected||DirectionTaken!=course.Direction||Body.OpenedCount!=Receiving||
                    Body.StopFloor!=Receiving||stop.IsFixture||stop.NominalResistance!=34||!Body.IsOpen(Transition))return;
                // This ceremony is only a local handoff preview, never a core
                // flag, ending, progress receipt, teleport or save update.
                MilestoneReached=CurrentHandoff=true;
            }
        }
    }

    public sealed partial class Fall
    {
        internal void SetMilestoneSideFlag(TowerStack exact,bool allowed)
        {
            if(Stack!=exact||Stack?.Recipe!=TowerRecipe.FirstMilestoneTrial||State!=Phase.Aiming||
                DeveloperMass||PickupCount!=0||Board!=BoardPlacement.Off)
                throw new InvalidOperationException("No starter ability outside the explicit practice.");
            sideLoan=allowed;
        }
        internal void AbortMilestoneMotion(TowerStack exact)
        {
            if(Stack!=exact||Stack?.Recipe!=TowerRecipe.FirstMilestoneTrial||State!=Phase.Falling)
                throw new InvalidOperationException("No cancellation of a public fall.");
            State=Phase.Aiming;
            Aim(AimX);
            sideLoan=false;
        }
    }
}

using System;

namespace DropIt
{
    // Memorise only the part physically traversed *on this tower*. The
    // account owns capacity across rerolls; an input sequence does not.
    internal sealed class CampaignRelayNotes
    {
        internal readonly CampaignRelayCourse Course;
        internal int Learned {get; private set;}
        internal double Aim {get; private set;}
        internal double EndOfProof {get; private set;}
        readonly (double Time,int Key)[] keys;
        internal (double Time,int Key) Stroke(int index)=>keys[index];
        internal CampaignRelayNotes(CampaignRelayCourse course)
        {
            Course=course??throw new ArgumentNullException(nameof(course));
            keys=new (double,int)[course.Count];Aim=course.Approach;
        }
        // Only a proved, settled receipt can commit an input prefix.
        internal void Remember(Fall.RelayFlight flight)
        {
            if(flight?.Course!=Course||!flight.Proved)return;
            // The final approach always asks the player, even on a return
            // trip with the secret part equipped. No automatic win.
            int n=Math.Min(Course.Count-1,Course.Proven(flight.Body.OpenedCount));
            if(n<=Learned)return;
            for(int i=0;i<n;i++)keys[i]=flight.Stroke(i);
            Learned=n;Aim=flight.Body.AimX;
            // Do not fast-forward below the shallower of the settled stop
            // and the next still-manual pickup, even on a long empty bay.
            EndOfProof=Math.Max(flight.Body.Bottom,Course[n].Plane);
        }
    }

    public sealed partial class Fall
    {
        // Nest the actuator in the swept body. Neither a HUD command nor
        // TryPushSide alone can create an extra relay movement.
        internal sealed class RelayFlight : IDisposable
        {
            internal readonly CampaignRelayCourse Course;
            internal readonly Fall Body;
            internal readonly int Capacity;
            internal int Available=>Math.Min(Course.Count,Capacity+(Refilled?1:0));
            internal bool Refilled {get; private set;}
            internal bool WaitingForRefill=>Live&&!Refilled&&spent>0&&spent==Capacity&&spent<Course.Count&&
                Course[spent-1].BonusSide==Turn(spent-1)&&Body.OpenedCount<=Course[spent-1].BonusRank;
            internal bool Repeating {get; private set;}
            const double MaxFrame=.20;
            // Keep one full cue window of unaccelerated approach before the
            // first unlearned pickup, even at the speed limit with a stalled
            // frame and the maximum fractional fixed-step carry.
            const double HandoffGuard=(CampaignRelayCourse.Window+2*MaxFrame+Step)*Limit;
            internal bool HandoffSoon=>Live&&Repeating&&Body.Bottom-notes.EndOfProof<=HandoffGuard;
            bool MayHurry=>Live&&Repeating&&!HandoffSoon&&Body.IsOpen(1);
            internal bool Fast {get; private set;}
            // Read only: a heading during the previous lateral stroke
            // could predict the wrong side of a divided next passage.
            internal bool SettledDirection=>!Body.sideMoved||Body.Time>=Body.sideStart+SideDuration;
            internal bool Proved {get; private set;}
            internal bool Live=>!disposed&&Body.State==Phase.Falling&&Body.Stack==Course.Deck;
            internal int Offer=>Live&&active>=0&&(age<CampaignRelayCourse.Window-1e-10||
                Repeating&&active<notes.Learned)?active:-1;
            internal double Remaining=>Offer>=0?Math.Max(0,CampaignRelayCourse.Window-age):0;
            internal int Upcoming=>Live&&next<Available&&next==spent?next:-1;
            internal int Spent=>spent;
            internal (double Time,int Key) Stroke(int index)=>moves[index];
            internal int Turn(int index)=>index>=0&&index<spent?moves[index].Key:0;
            internal double LastCue {get; private set;}=-1;
            internal double LastPress {get; private set;}=-1;
            internal int AutoMoves {get; private set;}
            internal bool Borrowing=>Offer>=0&&Repeating&&Offer<notes.Learned;
            readonly (double Time,int Key)[] moves;
            readonly CampaignRelayNotes notes;
            readonly double aim;
            readonly int prior;
            int next,spent,active=-1;
            double previous=Start,age;
            bool held=true,disposed,releaseTempo;

            internal static bool Eligible(Fall sim,CampaignRelayCourse course)=>
                course!=null&&sim?.Stack==course.Deck&&course.Deck.Recipe==TowerRecipe.CampaignRelay&&
                !sim.DeveloperMass&&sim.Board==BoardPlacement.Off&&!sim.Bounced&&sim.PickupCount==0&&
                !sim.sideLoan&&!sim.HasCampaignRaz&&sim.State==Phase.Falling&&sim.Time==0&&sim.Depth==0&&
                sim.Count==0&&sim.OpenedCount==0&&double.IsFinite(sim.X)&&sim.X==sim.AimX;
            internal RelayFlight(Fall sim,CampaignRelayCourse course,int provedOpen,CampaignRelayNotes memory=null)
            {
                if(!Eligible(sim,course)||provedOpen<0||provedOpen>course.Deck.Campaign.CoreCeiling||
                    memory!=null&&(memory.Course!=course||memory.Learned<=0||memory.Aim!=sim.X||
                    memory.Learned>course.Proven(provedOpen)))
                    throw new ArgumentException("Expected a fresh, aligned release on this exact course.");
                Body=sim;Course=course;aim=sim.AimX;prior=provedOpen;
                Capacity=course.Capacity(provedOpen);notes=memory;Repeating=memory!=null;
                moves=new (double,int)[course.Count];
                Body.Position+=Position;Body.Contact+=Contact;
            }
            public void Dispose()
            {
                if(disposed)return;
                Body.Position-=Position;Body.Contact-=Contact;disposed=true;
            }
            internal void Freeze(){held=releaseTempo=true;Fast=false;}
            internal void Frame(double wall,int key,bool focused=true,bool holdT=false)
            {
                Fast=false;
                if(!focused){Freeze();return;}
                if(!holdT)releaseTempo=false;
                if(!Live||!double.IsFinite(wall)||wall<=0)return;
                // dt is charged only after the cue has actually appeared.
                // At the speed limit a pickup has >=2.2125 physical seconds
                // until the brace: .20 frame + 1.55 choice + .28 movement.
                double dt=Math.Min(MaxFrame,wall);
                bool edge=key!=0&&!held;held=key!=0;
                if(key!=0)Repeating=false;
                if(Offer>=0&&edge&&Move(key))LastPress=age;
                bool hurry=holdT&&!releaseTempo&&MayHurry;
                TickFrame(dt);
                // Only spend a second ordinary frame if *both* frames still
                // start on the proven prefix. No increased physics step,
                // forced move, skip or speed change for a manual choice.
                if(hurry&&MayHurry){Fast=true;TickFrame(dt);}
            }
            void TickFrame(double dt)
            {
                int old=active;
                if(Repeating&&spent<notes.Learned)Replay(dt);
                else Body.Tick(dt);
                if(active==old&&active>=0)age+=dt;
            }

            // Replaying the same keys after a flat delay was enough to route
            // through the right holes but could strike a different cabinet.
            // Reuse the original solver boundary, even when the frame rate
            // or impact-pause setting changed since the paid breakthrough.
            void Replay(double dt)
            {
                while(Live&&Repeating&&spent<notes.Learned)
                {
                    var nextMove=notes.Stroke(spent);
                    if(Body.Time>=nextMove.Time)
                    {
                        if(Body.Time!=nextMove.Time||!Move(nextMove.Key)){Repeating=false;break;}
                        AutoMoves++;
                        continue;
                    }
                    if(dt<=1e-12)return;
                    // Do not advance past the recorded fixed step, or skip
                    // the real hit hold which may precede that step.
                    double budget=Body.BudgetToStep+Math.Max(0,nextMove.Time-Body.Time-Step);
                    double slice=Math.Min(dt,budget);
                    if(slice<=0){Repeating=false;break;}
                    Body.Tick(slice);dt-=slice;
                }
                if(dt>1e-12)Body.Tick(dt);
            }
            void Position(double time,double y)
            {
                if(next>=Course.Count||next!=spent)return;
                var t=Course[next];
                bool crosses=previous>t.Plane&&y<=t.Plane;
                previous=y;
                if(!crosses)return;
                if(Body.IsOpen(t.Before)&&t.LinesUp(Body.X)&&next<Available)
                {
                    active=next;LastCue=time;age=0;
                    if(Repeating&&next>=notes.Learned)Repeating=false;
                }
                next++;
            }
            bool Move(int direction)
            {
                int i=Offer;
                if(i!=spent||i<0||(direction!=1&&direction!=-1)||Body.sideLoan||Body.DeveloperMass||
                    Body.PickupCount!=0||Body.sideMoved&&Body.Time<Body.sideStart+SideDuration||
                    !Course[i].LinesUp(Body.X)||Body.IsOpen(Course[i].Rank))return false;
                var t=Course[i];
                double travel=t.Travel(Body.X,direction);
                double end=Math.Clamp(Body.X+direction*travel,-AimLimit,AimLimit);
                if(Math.Abs(end-Body.X)<1e-8)return false;
                // Exactly the stock SideX curve; never touch Y, vertical
                // velocity, event count, energy, or the open-slab bitset.
                Body.sideMoved=true;Body.sideStart=Body.Time;
                Body.sideOrigin=Body.X;Body.sideEnd=end;
                moves[spent++]=(Body.Time,direction);active=-1;
                return true;
            }

            // Fired by the swept body, not the prop, timer or input. Only
            // the last available choice of this fall can recharge one slot.
            void Contact(Impact hit)
            {
                if(!hit.IsFixture||!hit.Open||hit.Bypassed||hit.Boosted||Refilled||
                    Capacity==0||spent!=Capacity||spent>=Course.Count)return;
                var t=Course[spent-1];
                if(t.BonusRank==hit.Storey&&t.BonusSide==Turn(spent-1)&&
                    Course.Deck[hit.Storey].TouchesFixture(hit.X))Refilled=true;
            }

            // A moved washer can't use the stock ledger's constant-X test.
            // Instead replay accepted impulses on a fresh, unboosted body.
            // No contacts or transfers come from the UI; compare the entire
            // history, not just the final depth or the highlighted crossing.
            internal bool Prove(Fall sim,int paidOpen)
            {
                Proved=false;
                if(disposed||sim!=Body||sim.Stack!=Course.Deck||sim.State!=Phase.Stopped||sim.DeveloperMass||
                    aim!=sim.AimX||prior!=paidOpen||sim.PickupCount!=0||sim.Count<1||sim.Count>sim.Events.Length||
                    sim.OpenedCount!=sim.StopFloor||Course.Proven(sim.OpenedCount)>spent||spent>Available)return false;
                var check=new Fall{HitPause=false};
                if(!check.SetStack(Course.Deck))return false;
                check.Aim(aim);
                if(!check.Release())return false;
                using var replay=new RelayFlight(check,Course,paidOpen);
                for(int i=0;i<spent;i++)
                {
                    var m=moves[i];
                    // Command boundaries lie on real fixed steps. A tiny
                    // fractional carry prevents 1/120 subtraction roundoff;
                    // over a full route it never reaches one extra step.
                    check.Tick(m.Time-check.Time+Step*.00001);
                    if(check.Time!=m.Time||replay.Offer!=i||!replay.Move(m.Key))return false;
                }
                check.Tick(600);
                if(check.State!=Phase.Stopped||check.StopFloor!=sim.StopFloor||check.Count!=sim.Count||
                    check.OpenedCount!=sim.OpenedCount||check.X!=sim.X||check.Bottom!=sim.Bottom||
                    check.Time!=sim.Time||replay.Refilled!=Refilled)return false;
                for(int i=0;i<sim.Count;i++)
                {
                    var a=sim.Events[i];var b=check.Events[i];
                    if(a.Floor!=b.Floor||a.Storey!=b.Storey||a.X!=b.X||a.Time!=b.Time||
                        a.Speed!=b.Speed||a.Energy!=b.Energy||a.Resistance!=b.Resistance||
                        a.NominalResistance!=b.NominalResistance||a.IsCoreTarget!=b.IsCoreTarget||
                        a.Open!=b.Open||a.Bypassed||a.Boosted)return false;
                }
                return Proved=true;
            }
        }
    }
}

using System;

namespace DropIt
{
    public sealed partial class Fall
    {
        // This owns a three-storey rehearsal only. Keeping private solver
        // access here prevents a live Fall from being resumed by a UI action.
        internal sealed class ServicePracticeSession
        {
            internal enum Stage { Closed, Aiming, Dropping, Prompt, Released, Held, Through, Clear }
            internal const string Flag="-campaignServicePractice";
            internal const int Brace=1;
            internal const double Window=.72, TeachingRate=.50;
            internal const double WallLimit=Window/TeachingRate;
            const double FrameLimit=.10;
            readonly TowerStack rail;
            readonly bool loan;
            internal Fall Sim {get;}=new();
            internal Stage State {get; private set;}
            internal bool Spent {get; private set;}
            internal double Rest {get; private set;}
            internal bool Active=>State!=Stage.Closed;
            internal bool Finished=>State is Stage.Held or Stage.Through or Stage.Clear;
            internal bool ComparingSeam=>Sim.AimX==rail.CertifiedX;
            internal double Remaining=>State==Stage.Prompt?Math.Max(0,1-promptTime/WallLimit):0;
            internal bool ShowPop=>State==Stage.Released&&Sim.Time-openedAt<.56;
            double promptTime,openedAt;
            bool keyHeld,pointerHeld;

            internal ServicePracticeSession(TowerStack practice=null,bool loan=true)
            {
                rail=practice??TowerStack.ComposeServiceShortPractice();
                this.loan=loan;
                if(!Sim.SetStackCore(rail,false,false,false,false,servicePractice:true))
                    throw new ArgumentException("Only a dedicated service practice rail is allowed.",nameof(practice));
            }
            internal bool Open()
            {
                if(Active)return false;
                Prepare(false);return true;
            }
            internal bool Choose(int lane)
            {
                if(!Finished||lane is not (1 or 2))return false;
                Prepare(lane==2);return true;
            }
            internal bool Start()
            {
                if(State!=Stage.Aiming&&!Finished)return false;
                Prepare(ComparingSeam);
                if(!Sim.Release())return false;
                State=Stage.Dropping;
                return true;
            }
            void Prepare(bool seam)
            {
                Sim.State=Phase.Aiming;
                Sim.Aim(seam?rail.CertifiedX:0);
                promptTime=Rest=openedAt=0;Spent=false;
                SuspendInput();
                State=Stage.Aiming;
            }
            internal void Leave()
            {
                Prepare(false);
                State=Stage.Closed;
            }
            internal void SuspendInput(){keyHeld=pointerHeld=true;}

            bool AtBlockedStation()
            {
                var s=Sim;
                if(!loan||Spent||s.Stack!=rail||s.DeveloperMass||s.HasCampaignRaz||s.Charge!=ChargePhase.Off||
                    s.State!=Phase.Stopped||s.StopFloor!=Brace||s.stackFloor!=Brace||s.Count!=2||
                    s.OpenedCount!=1||!s.IsOpen(0)||s.IsOpen(Brace)||s.Velocity!=0||s.X!=0||
                    s.Bottom!=rail.SurfaceY(Brace,s.X))return false;
                var h=s.Events[s.Count-1];
                var plate=rail[Brace];
                return h.Floor==Brace&&h.Storey==Brace&&!h.Open&&!h.IsFixture&&!h.IsCoreTarget&&
                    !h.Boosted&&!h.Bypassed&&h.Time==s.Time&&h.X==s.X&&h.Energy<h.Resistance&&
                    h.Resistance==plate.Resistance(s.X)&&plate.Material==FloorMaterial.Braced&&!plate.AtSeam(s.X);
            }

            internal void Step(double dt,bool key=false,bool pointer=false,bool onButton=false,bool focused=true)
            {
                if(!Active)return;
                if(!focused||!double.IsFinite(dt)){SuspendInput();return;}
                if(dt<=0)return;
                // Sample the raw pointer level separately. Dragging a held
                // click onto the action is not a new press.
                bool edge=(key&&!keyHeld)||(pointer&&!pointerHeld&&onButton);
                keyHeld=key;pointerHeld=pointer;
                if(Finished){Rest=Math.Min(2,Rest+dt);return;}
                if(State==Stage.Aiming)return;
                if(State==Stage.Prompt)
                {
                    promptTime+=dt;
                    if(promptTime+1e-12>=WallLimit||!AtBlockedStation())
                    {State=Stage.Held;return;}
                    if(edge)OpenLatch();
                    return;
                }
                Sim.Tick(Math.Min(FrameLimit,dt));
                if(Sim.State!=Phase.Stopped)return;
                // Input on the impact frame cannot trigger an unseen action.
                if(AtBlockedStation())State=Stage.Prompt;
                else if(Sim.StopFloor==Brace)State=Stage.Held;
                else if(Sim.StopFloor==2&&!Sim.IsOpen(2)&&Sim.IsOpen(Brace))
                    State=Spent?Stage.Through:Stage.Clear;
                else throw new InvalidOperationException("Unexpected end of service practice.");
            }
            void OpenLatch()
            {
                // A manual release, never a fake second hit or a Ráz charge.
                // Keep the failure recorded and resume the next sweep from rest
                // at the exact same X, Y and solver time.
                Spent=true;openedAt=Sim.Time;
                Sim.opened[Brace]=true;
                Sim.OpenedCount++;
                Sim.stackFloor++;
                Sim.sweptFixture=false;
                Sim.stackFixture=rail[Sim.stackFloor].TouchesFixture(Sim.X);
                Sim.Held=Sim.remainder=0;
                Sim.StopFloor=-1;
                Sim.State=Phase.Falling;
                State=Stage.Released;
            }
        }
    }
}

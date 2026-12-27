using System;

namespace DropIt
{
    // The local ledger already verifiably records the two opened warmups.
    // Do not infer completion from purchase, balance, seed demos or a live fall.
    internal static class CampaignWorkshopPracticeGate
    {
        internal static bool Offer(bool enabled,bool actualHost,bool verifiedCompletedIntro,Fall.Phase hostPhase)
            =>enabled&&actualHost&&verifiedCompletedIntro&&(hostPhase is Fall.Phase.Aiming or Fall.Phase.Stopped);
    }

    // Free practice owns its Fall. No reference even to the campaign sim,
    // economy, save, record, deck, receipt, achievement or workshop state.
    internal sealed class WorkshopForkSession
    {
        readonly ForkPracticeClock clock=new();
        readonly ForkPracticeFeedback feedback=new();
        internal Fall Sim {get;}=new();
        internal bool Active {get; private set;}
        internal double Rest {get; private set;}
        internal ForkPracticeResult Outcome=>Active?feedback.Result(Sim):ForkPracticeResult.None;
        internal const double AutoReturnSec=1.10;
        internal bool ShouldReturn=>Active&&Sim.State==Fall.Phase.Stopped&&Rest>=AutoReturnSec;

        internal WorkshopForkSession(TowerStack practice)
        {
            if(practice?.Fork.IsShort!=true||practice.FloorCount!=3||
               !Sim.SetStack(practice,allowPickup:false,allowSideLoan:true))
                throw new ArgumentException("A separately authored three-storey practice is required.",nameof(practice));
        }
        internal bool Open()
        {
            if(Active||!Sim.ResetWorkshopFork())return false;
            Active=true;Rest=0;feedback.Reset();clock.Reset();return true;
        }
        internal bool Choose(int lane)
        {
            if(!Active||Sim.State==Fall.Phase.Falling||lane is not (1 or 2))return false;
            Sim.Aim(lane==1?Sim.Stack.Fork.SafeX:Sim.Stack.Fork.RiskyX);
            Rest=0;feedback.Reset();clock.Reset();return true;
        }
        internal bool Start(bool retry)
        {
            if(!Active||!(retry?Sim.Retry():Sim.Release()))return false;
            Rest=0;feedback.Reset();clock.Reset();return true;
        }
        internal bool Press(int direction)
        {
            if(!Active||direction is not (-1 or 1))return false;
            bool accepted=Sim.TryPushSide(direction);
            feedback.Press(Sim,direction,accepted);
            return accepted;
        }
        internal void Step(double dt)
        {
            if(!Active||!(dt>0)||!double.IsFinite(dt))return;
            if(Sim.State==Fall.Phase.Stopped){Rest=Math.Min(2,Rest+dt);return;}
            if(Sim.State!=Fall.Phase.Falling)return;
            if(Sim.ForkRisk)clock.Tick(Sim,dt);
            else Sim.Tick(dt);
        }
        internal ForkPracticeResult Leave(bool showResult)
        {
            var outcome=showResult?Outcome:ForkPracticeResult.None;
            Active=false;Rest=0;feedback.Reset();clock.Reset();
            // Cancel genuine partial falls in this owned transient world; don't
            // create a fake completed attempt or run the rest in the background.
            Sim.ResetWorkshopFork();
            return outcome;
        }
    }
}

using System;

namespace DropIt
{
    internal enum RazPracticeOutcome { None, HeldAtBrace, ThroughWithWeight, ThroughAtSeam }

    // Owns only the isolated Fall; the host
    // bridge has no reason to lend the campaign Sim, camera, receipt or wallet.
    internal sealed class RazPracticeSession
    {
        internal const double ReadyRate=.50, FrameFeedLimit=.10;
        internal Fall Sim {get;}=new();
        internal bool Active {get; private set;}
        internal bool Ready=>Active&&Sim.CanArm;
        internal double Rest {get; private set;}
        internal RazPracticeSession(TowerStack layout=null)
        {
            if(!Sim.SetRazShortPractice(layout??TowerStack.ComposeRazShortPractice()))
                throw new InvalidOperationException("Bad isolated Ráz practice.");
        }
        internal bool Open()
        {
            if(Active||!Sim.ResetRazShortPractice())return false;
            Active=true;Rest=0;return true;
        }
        internal bool SelectComparisonSeam(bool seam)
        {
            if(!Active||Sim.State==Fall.Phase.Falling)return false;
            Sim.Aim(seam?Sim.Stack.CertifiedX:0);
            Rest=0;return true;
        }
        internal bool Start()
        {
            if(!Active||!(Sim.State==Fall.Phase.Stopped?Sim.Retry():Sim.Release()))return false;
            Rest=0;return true;
        }
        internal bool PressE()=>Active&&Sim.ArmCharge();
        internal RazPracticeOutcome Outcome
        {
            get
            {
                if(!Active||Sim.State!=Fall.Phase.Stopped||Sim.Count<2)return RazPracticeOutcome.None;
                var brace=Sim.Events[1];
                if(brace.Storey!=1||brace.IsFixture||brace.Bypassed)return RazPracticeOutcome.None;
                if(!brace.Open&&Sim.StopFloor==1)return RazPracticeOutcome.HeldAtBrace;
                if(!brace.Open||Sim.Count!=3||Sim.StopFloor!=2||Sim.Events[2].Open||Sim.IsOpen(2))
                    return RazPracticeOutcome.None;
                return brace.Boosted?RazPracticeOutcome.ThroughWithWeight:RazPracticeOutcome.ThroughAtSeam;
            }
        }
        internal void Step(double dt,bool focused=true)
        {
            if(!Active||!focused||!double.IsFinite(dt)||dt<=0)return;
            if(Sim.State==Fall.Phase.Stopped){Rest=Math.Min(2,Rest+dt);return;}
            if(Sim.State!=Fall.Phase.Falling)return;
            // Presentation budget only, like the existing Boční lesson. A
            // hitch cannot cross pickup and brace before we draw the E cue.
            double pending=Math.Min(dt,FrameFeedLimit);
            if(Sim.CanArm){Sim.Tick(pending*ReadyRate);return;}
            while(pending>1e-12&&Sim.Charge==Fall.ChargePhase.Ahead&&Sim.State==Fall.Phase.Falling)
            {
                double spend=Math.Min(pending,Sim.BudgetToStep);
                if(spend<=0)throw new InvalidOperationException("Invalid Ráz lesson clock carry.");
                Sim.Tick(spend);
                pending-=spend;
                if(Sim.CanArm)return;  // next view frame sees actual collected stock
            }
            if(pending>1e-12)Sim.Tick(pending);
        }
        internal RazPracticeOutcome Leave(bool showResult)
        {
            var result=showResult?Outcome:RazPracticeOutcome.None;
            Active=false;Rest=0;
            if(!Sim.ResetRazShortPractice())throw new InvalidOperationException("Wrong solver in Ráz practice.");
            return result;
        }
    }
}

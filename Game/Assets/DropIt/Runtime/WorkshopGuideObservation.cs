using S=DropIt.Fall.ServicePracticeSession.Stage;
using P=DropIt.Fall.Phase;
using C=DropIt.WorkshopGuideCue;

namespace DropIt
{
    // Bridge from actual engine state, never from a countdown estimated by
    // the character or a synthetic label. No input or sim setters.
    internal static class WorkshopGuideObservation
    {
        internal static WorkshopGuideCue Read(WorkshopForkSession fork,RazPracticeSession raz,Fall.ServicePracticeSession service)
        {
            if(service?.Active==true)
                return service.State switch
                {
                    S.Aiming=>service.ComparingSeam?C.ServiceSafe:C.ServicePrepare,
                    S.Dropping=>service.ComparingSeam?C.ServiceSafe:C.ServiceDrop,
                    S.Prompt=>C.ServiceNow,
                    S.Released when service.Spent=>C.ServiceBreak,
                    S.Held=>C.ServiceHeld,
                    S.Through when service.Spent=>C.ServiceThrough,
                    S.Clear when !service.Spent=>C.ServiceSeam,
                    _=>C.None
                };
            if(raz?.Active==true)
            {
                var sim=raz.Sim;
                bool seam=sim.AimX==sim.Stack.CertifiedX;
                if(sim.State==P.Aiming)return seam?C.RazSafe:C.RazPrepare;
                if(sim.State==P.Stopped)
                    return raz.Outcome switch
                    {
                        RazPracticeOutcome.HeldAtBrace=>C.RazHeld,
                        RazPracticeOutcome.ThroughWithWeight=>C.RazThrough,
                        RazPracticeOutcome.ThroughAtSeam=>C.RazSeam,
                        _=>C.None
                    };
                if(seam)return C.RazSafe;
                if(raz.Ready)return C.RazReady;
                return sim.Charge switch
                {
                    Fall.ChargePhase.Armed=>C.RazArmed,
                    Fall.ChargePhase.Spent=>C.RazSpent,
                    Fall.ChargePhase.Missed=>C.None,
                    _=>C.RazWait
                };
            }
            if(fork?.Active!=true)return C.None;
            var body=fork.Sim;
            if(body.State==P.Aiming)return body.ForkRisk?C.ImpulsePrepare:C.ImpulseSafe;
            if(body.State==P.Stopped)
                return !body.ForkRisk?C.None:fork.Outcome==ForkPracticeResult.Cleared?C.ImpulseClear:C.ImpulseRetry;
            if(!body.ForkRisk)return C.ImpulseSafe;
            if(body.SideLoan==Fall.SideLoanPhase.Ready)
                return ForkPracticeFeedback.SeamArrow(body)!=0?C.ImpulseReady:C.ImpulseReadyNoMarker;
            return body.SideLoan is Fall.SideLoanPhase.Moving or Fall.SideLoanPhase.Spent?C.ImpulseSpent:C.ImpulseWait;
        }
    }
}

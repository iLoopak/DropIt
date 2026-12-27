using System;

namespace DropIt
{
    // One session-local visual mark after the authority has already committed.
    // The existing controller is the only reader of its one-shot outcome.
    internal sealed class CoreFirstContactGate
    {
        internal const string Flag="-campaignCoreFirstContactPreview";
        internal const double SettleSeconds=.46;
        TowerStack stack;
        double contactTime, x;
        int contacts;
        long receiptAttempt;
        bool claimed;
        internal int Rank {get; private set;}=-1;

        internal static bool Requested(string[] args,bool activeCore51Profile,bool campaign,bool nonStandard)
            =>activeCore51Profile&&campaign&&!nonStandard&&args!=null&&Array.IndexOf(args,Flag)>=0;
        internal bool Accept(Core51Outcome verdict,Fall sim,in CampaignCoreHit hit,long settledAttempt)
        {
            if(claimed||verdict!=Core51Outcome.Reveal||sim==null||settledAttempt<=0||
                !Core51Evidence.Matches(sim,sim.Stack,in hit))return false;
            stack=sim.Stack;contactTime=sim.Time;x=sim.X;contacts=sim.Count;
            Rank=hit.Storey;receiptAttempt=settledAttempt;claimed=true;
            return true;
        }
        internal bool AtContact(Fall sim,long settledAttempt)=>Rank>=0&&sim!=null&&settledAttempt==receiptAttempt&&
            ReferenceEquals(stack,sim.Stack)&&
            sim.State==Fall.Phase.Stopped&&sim.StopFloor==Rank&&sim.Time==contactTime&&
            sim.X==x&&sim.Count==contacts&&!sim.DeveloperMass;
        internal bool Settled(Fall sim,double rest,long settledAttempt)=>AtContact(sim,settledAttempt)&&double.IsFinite(rest)&&rest>=SettleSeconds;
        internal void Clear(){stack=null;Rank=-1;receiptAttempt=0;}

        internal static bool Fits(double aspect,double minX,double minY,double maxX,double maxY)
            =>double.IsFinite(aspect)&&aspect>=.85&&aspect<=2.70&&
                minX>=.035&&minY>=.010&&maxX<=.965&&maxY<=.935&&minX<maxX&&minY<maxY;
    }
}

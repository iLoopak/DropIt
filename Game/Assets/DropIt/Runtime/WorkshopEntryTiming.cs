using System;

namespace DropIt
{
    internal enum EntryStage { Approach, Tear, Ready }

    internal readonly struct WorkshopEntryFrame
    {
        public readonly EntryStage Stage;
        public readonly float Magnification, Aperture, Debris;
        public WorkshopEntryFrame(EntryStage stage,float magnification,float aperture,float debris)
        {Stage=stage;Magnification=magnification;Aperture=aperture;Debris=debris;}
    }

    // Only the presentation's wall clock: never Fall.Time, FixedUpdate or RNG.
    internal static class WorkshopEntryTiming
    {
        public const double Cut=.33,End=.61;
        public static WorkshopEntryFrame At(double seconds)
        {
            if(double.IsNaN(seconds)||seconds>=End)
                return new WorkshopEntryFrame(EntryStage.Ready,0,1,1);
            if(seconds<Cut)
            {
                double t=Math.Max(0,seconds)/Cut;
                var ease=(float)(t*t*(3-2*t));
                return new WorkshopEntryFrame(EntryStage.Approach,ease,0,0);
            }
            double tear=(seconds-Cut)/(End-Cut);
            float splash=(float)(1-Math.Pow(1-tear,2.4));
            return new WorkshopEntryFrame(EntryStage.Tear,1,splash,(float)tear);
        }
    }
}

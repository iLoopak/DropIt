using System;

namespace DropIt
{
    // One opt-in presentation interval inside the existing last-Deep IF_ bay.
    // No new phase, gate, floor or room selection. Physical bottom is the same
    // input supplied to the ordinary atlas; camera/landing/clock cannot open it.
    internal static class InfernalBackdropPreview
    {
        internal const string Argument="-campaignInfernalBackdropPreview";
        internal const double EdgeDistance=1.1;
        public static bool LaunchRequested {get;}=RequestedBy(Environment.GetCommandLineArgs());

        internal readonly struct View
        {
            public readonly float Blend,Slide;
            public bool Visible=>Blend>0;
            public View(float blend,float slide){Blend=blend;Slide=slide;}
        }

        internal static bool RequestedBy(string[] args)
            =>args!=null&&Array.IndexOf(args,Argument)>=0;

        public static View Read(CampaignPlan layout,double bottom,in CampaignBackdropMotion.View stock,
            bool requested,bool stockInfernalValidated,bool reduced)
        {
            if(!requested||!stockInfernalValidated||layout==null||!double.IsFinite(bottom)||
                stock.Active!=CampaignPhase.Deep||stock.Next!=CampaignPhase.Deep||stock.Blend!=0)
                return default;
            var deep=layout.At(CampaignPhase.Deep);
            double stop=Fall.SlabY(deep.Last);
            double top=stop+Fall.Spacing;
            double distance=top-bottom;
            // Keep the ordinary fade when a micro/future layout only has one
            // Deep bay. Never blend in any preceding phase or tease Mantle.
            double start=deep.First==deep.Last?CampaignBackdropMotion.RevealDistance:0;
            if(distance<=start||bottom<=stop)return default;
            double t=Math.Clamp(Math.Min(distance-start,bottom-stop)/EdgeDistance,0,1);
            return new View((float)(t*t*(3-2*t)),reduced?0:(float)((distance-start)/(Fall.Spacing-start)));
        }
    }

    internal sealed partial class CampaignArt
    {
        // Original pack validation only; the backdrop neither loads a new room
        // nor depends on the separately authored interior replacement.
        internal bool HasStockInfernalBackdropBay=>infernalOffice;
    }
}

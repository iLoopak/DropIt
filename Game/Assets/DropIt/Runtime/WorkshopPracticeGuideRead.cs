namespace DropIt
{
    internal sealed partial class WorkshopPracticeView
    {
        internal WorkshopGuideCue ObserveGuide()=>WorkshopGuideObservation.Read(session,raz,service);
    }
}

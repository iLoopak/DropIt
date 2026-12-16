namespace DropIt
{
    public sealed partial class DropGame
    {
        CoreFirstContactPreview firstCoreLook;
        long FirstCoreSettledAttempt=>core51?.Available==true?core51.Profile.Receipt.Attempt:0;
        void OpenFirstCoreLook(string[] args,bool serviceRequested)
            =>firstCoreLook=CoreFirstContactPreview.Open(args,core51?.Available==true,CampaignPilot,
                serviceRequested||proof||campaignDiagnostic||DeveloperMass||CampaignMicro);
    }
}

namespace DropIt
{
    internal enum ServiceShopPose { Hidden, Owned, FirstFall, Short, Busy, Ready, Confirm }

    // A quoted confirmation belongs to this modal only. The ledger, not the
    // presentation, judges ownership, the debit and the durable commit.
    internal sealed class WorkshopServicePurchase
    {
        internal bool Armed {get; private set;}
        long revision;
        int cost;
        internal void Cancel(){Armed=false;revision=0;cost=0;}
        internal ServiceShopPose Pose(in CampaignServiceOffer offer,in EconomyProfile profile)
        {
            if(!offer.Available)return ServiceShopPose.Hidden;
            if(offer.Owned)return ServiceShopPose.Owned;
            if(!profile.Warmup||profile.Receipt.Attempt<=0)return ServiceShopPose.FirstFall;
            if(offer.Cost<=0)return ServiceShopPose.Busy;
            if(profile.Balance<offer.Cost)return ServiceShopPose.Short;
            if(!offer.CanBuy)return ServiceShopPose.Busy;
            return Armed&&revision==profile.Revision&&cost==offer.Cost?ServiceShopPose.Confirm:ServiceShopPose.Ready;
        }
        internal static string Copy(ServiceShopPose pose,in CampaignServiceOffer offer,in EconomyProfile p)=>pose switch
        {
            ServiceShopPose.Ready=>$"Klapka · pilot {offer.Cost} Cr · B",
            ServiceShopPose.Confirm=>$"Potvrdit {offer.Cost} Cr · Enter",
            ServiceShopPose.Owned=>"Klapka · namontováno · S",
            ServiceShopPose.Short=>$"Klapka · chybí {offer.Cost-p.Balance} Cr",
            ServiceShopPose.FirstFall=>"Klapka · po prvním pádu",
            ServiceShopPose.Busy=>"Klapka · nedostupná",
            _=>""
        };
        internal bool Input(WorkshopCommand cmd,bool clickedTicket,bool otherClick,bool backClick,
            in CampaignServiceOffer offer,in EconomyProfile profile,out WorkshopIntent intent)
        {
            intent=WorkshopIntent.None;
            var pose=Pose(offer,profile);
            bool confirm=cmd==WorkshopCommand.Confirm;
            if(backClick||cmd is WorkshopCommand.Back or WorkshopCommand.Toggle)
            {
                bool wasArmed=Armed;
                Cancel();
                return wasArmed;
            }
            if(otherClick)
            {
                bool armedConfirm=Armed&&confirm;
                Cancel();
                return armedConfirm;
            }
            if(cmd is not (WorkshopCommand.None or WorkshopCommand.Confirm or WorkshopCommand.OpenServicePurchase))
            {
                Cancel();return false;
            }
            if(cmd==WorkshopCommand.OpenServicePurchase)
            {
                // Even repeated B only opens confirmation; it never charges.
                if(pose==ServiceShopPose.Ready)Arm(offer,profile);
                else if(pose!=ServiceShopPose.Confirm)Cancel();
                return pose!=ServiceShopPose.Hidden;
            }
            if(!clickedTicket&&!(confirm&&Armed))return false;
            if(pose==ServiceShopPose.Confirm)
            {
                Cancel();
                intent=WorkshopIntent.BuyService;
            }
            else if(clickedTicket&&!Armed&&pose==ServiceShopPose.Ready)
                Arm(offer,profile);
            else Cancel(); // stale price/revision is consumed, not redirected to Průsvit
            return true;
        }
        void Arm(in CampaignServiceOffer offer,in EconomyProfile profile)
        {Armed=true;cost=offer.Cost;revision=profile.Revision;}
    }
}

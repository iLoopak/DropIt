using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        readonly WorkshopServicePurchase servicePurchase=new();
        RectTransform serviceTicket;
        WorkshopComicStock serviceTicketArt;
        Text serviceTicketText;

        void RefreshServicePurchase(EconomyFlow flow)
        {
            var offer=flow?.ServiceOffer??default;
            var profile=flow?.Profile??default;
            var pose=servicePurchase.Pose(offer,profile);
            bool visible=pose!=ServiceShopPose.Hidden;
            if(visible&&!serviceTicket)
            {
                // Right side of the existing title strip. No new graph node
                // and no reuse of the free Service or Ráz buttons.
                serviceTicket=Panel(treeFrame,804,109,367,40,"Zkušební nákup servisní klapky");
                serviceTicketArt=ComicAt(serviceTicket,WorkshopComicStock.Form.Ledger);
                serviceTicketText=TextAt(serviceTicket,19,0,323,34,21,"",bold,WorkshopComicStock.Ink);
            }
            TogglePractice(serviceTicket,visible);
            if(!visible)return;
            string label=WorkshopServicePurchase.Copy(pose,offer,profile);
            if(serviceTicketText.text!=label)SetSized(serviceTicketText,label,21,17);
            serviceTicketArt.Emphasis(pose is ServiceShopPose.Ready or ServiceShopPose.Confirm,false);
            serviceTicketText.color=pose==ServiceShopPose.Short?WorkshopComicStock.Rust:WorkshopComicStock.Ink;
        }
        internal void CancelServicePurchase(EconomyFlow flow)
        {
            if(!servicePurchase.Armed)return;
            servicePurchase.Cancel();
            RefreshServicePurchase(flow);
        }
        bool ServicePurchaseInput(EconomyFlow flow,WorkshopCommand command,Vector2 mouse,bool press,out WorkshopIntent intent)
        {
            intent=WorkshopIntent.None;
            if(!serviceTicket)return false;
            bool clicked=press&&serviceTicket.gameObject.activeInHierarchy&&Pixels(serviceTicket).Contains(mouse);
            bool back=press&&Pixels(treeBack).Contains(mouse);
            var offer=flow?.ServiceOffer??default;
            var profile=flow?.Profile??default;
            bool consumed=servicePurchase.Input(command,clicked,press&&!clicked,back,offer,profile,out intent);
            RefreshServicePurchase(flow);
            return consumed;
        }
    }
}

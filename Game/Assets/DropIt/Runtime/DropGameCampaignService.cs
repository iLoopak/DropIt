using UnityEngine;
using TickResult=DropIt.Fall.CampaignServiceRun.TickResult;

namespace DropIt
{
    // Gameplay presentation only. The existing Workshop can opt into the
    // typed buy interface without gaining write access to this run.
    public sealed partial class DropGame
    {
        CampaignServicePilot liveService;
        bool liveServiceKey;
        double servicePopBefore;
        GUIStyle serviceInk;
        bool ServicePending=>liveService?.Run?.Pending==true;

        bool SampleServiceInput()
        {
            if(liveService==null)return false;
            liveServiceKey=Input.GetKey(KeyCode.E);
            if(ServicePending)return true; // no retry, fall steering or modal on a pending decision
            if(Application.isFocused&&Sim.State!=Fall.Phase.Falling&&liveService.ServiceOffer.Owned&&
                Input.GetKeyDown(KeyCode.S))
            {
                Place(CampaignServiceEntry.X); // opt-in alignment, not an automatic drop
                return true;
            }
            return false;
        }
        bool HoldForService()
        {
            if(liveService?.Run?.ObserveStop(liveServiceKey)!=true)return false;
            Controls.SplashSurface(false);
            Wallet?.Hide();
            return true;
        }
        bool PumpCampaignService(double dt)
        {
            if(!ServicePending)return false;
            var result=liveService.Run.Tick(dt,liveServiceKey,Application.isFocused);
            if(result!=TickResult.None)Controls.SplashSurface(true);
            if(result==TickResult.Released)
            {
                servicePopBefore=Sim.Time+.60;
                Scene.RevealCampaignServiceHatch();
            }
            else if(result==TickResult.Expired)
                Economy?.Finish(Sim);
            return true; // do not spend this same frame in the resumed solver
        }
        void LoseLiveServiceFocus()=>liveService?.Run?.SuspendInput();

        void OnGUI()
        {
            DrawPlayerModeEntry();
            var service=liveService;
            if(service==null||PresentationBlocks||Workshop?.Visible==true||Event.current.type!=EventType.Repaint)return;
            bool pending=ServicePending;
            bool pop=service.Run?.Spent==true&&Sim.Time<servicePopBefore;
            string line=pending?"ZÁSEK!  Uvolnit · E":pop?"KŘUP!":
                service.ServiceOffer.Owned&&Sim.State!=Fall.Phase.Falling?
                    (CampaignServiceEntry.InLane(Sim.X)?Sim.State==Fall.Phase.Stopped?"SERVISNÍ DRÁHA · S / R":
                    "SERVISNÍ DRÁHA · mezerník":"SERVISNÍ DRÁHA · zarovnat S"):"";
            if(line.Length==0)return;
            float w=Mathf.Min(Screen.width*.88f,450f),h=pending?70:52;
            var box=new Rect((Screen.width-w)*.5f,pending?Screen.height*.72f:Screen.height*.16f,w,h);
            var prior=GUI.color;
            GUI.color=new Color32(27,22,47,255);
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            if(pending)
            {
                GUI.color=new Color32(255,172,78,255);
                GUI.DrawTexture(new Rect(box.x+8,box.yMax-11,(float)(w-16)*(float)service.Run.Remaining,5),
                    Texture2D.whiteTexture);
            }
            GUI.color=Color.white;
            serviceInk??=new GUIStyle(GUI.skin.label)
            {
                alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,
                font=Resources.Load<Font>(ReceiptTypography.BoldKey)
            };
            serviceInk.fontSize=w<340?20:27;
            serviceInk.normal.textColor=new Color32(255,244,220,255);
            GUI.Label(new Rect(box.x,box.y,box.width,box.height-(pending?8:0)),line,serviceInk);
            GUI.color=prior;
        }
    }
}

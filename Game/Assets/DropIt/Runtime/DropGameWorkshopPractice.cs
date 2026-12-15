using System;
using UnityEngine;

namespace DropIt
{
    public sealed partial class DropGame
    {
        bool tryWorkshopFork;
        WorkshopPracticeView workshopFork;
        bool InWorkshopPractice=>workshopFork?.Active==true;

        // A saved, naturally completed introduction unlocks the free
        // rehearsal, not its price, the current balance, or a required miss.
        bool OfferWorkshopFork()=>CampaignWorkshopPracticeGate.Offer(tryWorkshopFork,
            CampaignPilot&&!proof&&!campaignDiagnostic&&!DeveloperMass&&!BoardFixture&&!CampaignMicro&&
                Economy?.IsCampaignWallet==true,Economy?.CanCampaignPractice==true,Sim.State);
        void EnterWorkshopFork()
        {
            if(!OfferWorkshopFork()||Workshop?.Visible!=true||Workshop.Entering||!Workshop.FocusIsImpulse)return;
            try
            {
                if(workshopFork==null)
                {
                    // A fixed isolated exercise, not the live layout and not a deck draw.
                    var basis=UpperTower.Compose(41,UpperProfile.Mixed24,Availability,
                        desk,boardDesk,conferenceFixture,bistroFixture);
                    var tiny=ForkLessonProfile.ThreeFloors(basis);
                    workshopFork=new WorkshopPracticeView(this,tiny,WorkshopPracticeView.FreeLayer(),reducedMotion);
                }
                if(workshopFork.Open())Workshop.PresentFork(workshopFork.Texture,workshopFork.Phase);
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {
                DisableWorkshopFork(e);
            }
        }
        void DisableWorkshopFork(Exception e)
        {
            tryWorkshopFork=false;
            workshopFork?.Dispose();workshopFork=null;
            Workshop?.EndFork(ForkPracticeResult.None);
            Workshop?.FailPracticeOffer();
            Workshop?.Refresh(Economy);
            Debug.LogWarning("DropIt: workshop exercise unavailable in this player: "+e.Message);
        }
        void InputWorkshopFork(Vector2 mouse,bool press,WorkshopCommand command,bool space,bool retry,int impulse,int lane)
        {
            try
            {
                // Escape/P/Back only return to this card. Nothing is replayed to
                // the poster, wallet, main pad, or campaign on the same input frame.
                if(command==WorkshopCommand.Back||command==WorkshopCommand.Toggle||(press&&Workshop.HitPracticeBack(mouse)))
                {
                    LeaveWorkshopFork(showResult:workshopFork.Phase==Fall.Phase.Stopped);
                    return;
                }
                if(press&&Workshop.HitPracticeStart(mouse)){space=true;press=false;}
                workshopFork.Input(mouse,press,lane,impulse,space,retry);
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {
                DisableWorkshopFork(e);
            }
        }
        void StepWorkshopFork(double dt)
        {
            try
            {
                if(workshopFork.Step(dt))LeaveWorkshopFork(showResult:true);
                else Workshop.PresentFork(workshopFork.Texture,workshopFork.Phase);
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {
                DisableWorkshopFork(e);
            }
        }
        void LeaveWorkshopFork(bool showResult)
        {
            var result=workshopFork.Close(showResult);
            Workshop.EndFork(result);
            // The same WorkshopView stays visible with the same branch/index.
            // Do not call Open/Close, Aim, Launch, Wallet.Show, ResetView or any save function.
            Workshop.Refresh(Economy);
        }
    }
}

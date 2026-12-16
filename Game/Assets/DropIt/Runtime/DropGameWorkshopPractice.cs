using System;
using UnityEngine;

namespace DropIt
{
    public sealed partial class DropGame
    {
        bool tryWorkshopFork,tryWorkshopRaz;
        WorkshopPracticeView workshopFork,workshopRaz;
        bool InWorkshopRaz=>workshopRaz?.Active==true;
        bool InWorkshopPractice=>workshopFork?.Active==true||InWorkshopRaz||InWorkshopService;

        // A saved, naturally completed introduction unlocks the free
        // rehearsal, not its price, the current balance, or a required miss.
        bool ActualPracticeHost=>CampaignPilot&&!proof&&!campaignDiagnostic&&!DeveloperMass&&!BoardFixture&&!CampaignMicro&&
            Economy?.IsCampaignWallet==true;
        bool OfferWorkshopFork()=>CampaignWorkshopPracticeGate.Offer(tryWorkshopFork,
            ActualPracticeHost,Economy?.CanCampaignPractice==true,Sim.State);
        bool OfferWorkshopRaz()=>CampaignWorkshopPracticeGate.Offer(tryWorkshopRaz,
            ActualPracticeHost,Economy?.CanCampaignPractice==true,Sim.State)
            &&TowerStack.Has(Availability,RoomShell.Dispatch)&&TowerStack.Has(Availability,RoomShell.Workbench)
            &&TowerStack.Has(Availability,RoomShell.Meeting)&&(workshopRaz!=null||WorkshopPracticeView.FreeLayer()>=24);
        void EnterWorkshopRaz()
        {
            if(InWorkshopPractice||!OfferWorkshopRaz()||Workshop?.Visible!=true||Workshop.Entering||!Workshop.FocusIsRaz)return;
            try
            {
                workshopRaz??=new WorkshopPracticeView(this,TowerStack.ComposeRazShortPractice(),
                    WorkshopPracticeView.FreeLayer(),reducedMotion);
                if(workshopRaz.Open())ShowWorkshopRaz();
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {DisableWorkshopRaz(e);}
        }
        void ShowWorkshopRaz()=>Workshop.PresentRaz(workshopRaz.Texture,workshopRaz.Phase,
            workshopRaz.RazReady,workshopRaz.RazOutcome,workshopRaz.ComparingSeam);
        void InputWorkshopRaz(Vector2 mouse,bool press,WorkshopCommand command,bool space,bool retry,bool e,int lane)
        {
            try
            {
                if(command==WorkshopCommand.Back||command==WorkshopCommand.Toggle||(press&&Workshop.HitPracticeBack(mouse)))
                {
                    var result=workshopRaz.RazOutcome;
                    workshopRaz.Close(showResult:false);
                    Workshop.EndRaz(result);
                    Workshop.Refresh(Economy);
                    return;
                }
                bool falling=workshopRaz.Phase==Fall.Phase.Falling,stopped=workshopRaz.Phase==Fall.Phase.Stopped;
                if(stopped&&press&&Workshop.HitRazCompare(mouse))lane=workshopRaz.ComparingSeam?1:2;
                workshopRaz.InputRaz(space||(stopped&&retry)||(press&&Workshop.HitPracticeStart(mouse)),
                    falling&&Application.isFocused&&(e||(press&&Workshop.HitRazArm(mouse))),lane);
            }
            catch(Exception ex) when(ex is InvalidOperationException or ArgumentException or UnityException)
            {DisableWorkshopRaz(ex);}
        }
        void StepWorkshopRaz(double dt)
        {
            try
            {
                workshopRaz.Step(dt,Application.isFocused);
                ShowWorkshopRaz();
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {DisableWorkshopRaz(e);}
        }
        void DisableWorkshopRaz(Exception e)
        {
            tryWorkshopRaz=false;
            workshopRaz?.Dispose();workshopRaz=null;
            Workshop?.EndRaz(RazPracticeOutcome.None);
            Workshop?.FailRazPracticeOffer();
            Workshop?.Refresh(Economy);
            Debug.LogWarning("DropIt: Ráz practice unavailable in this player: "+e.Message);
        }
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

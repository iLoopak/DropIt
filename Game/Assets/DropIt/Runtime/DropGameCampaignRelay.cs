using System;
using UnityEngine;

namespace DropIt
{
    // Private opt-in. The normal player still owns the splash, scene,
    // manual aim, Space, R, rerolls, contacts, Workshop, receipt and ending.
    public sealed partial class DropGame
    {
        CampaignRelayAccount relay;
        CampaignRelayRing relayRing;
        bool relayWriteError;

        bool OpenRelay(bool cuePreview,bool playerMode=false)
        {
            if(CampaignPilot&&CampaignModels!=null&&!campaignDiagnostic&&!CampaignMicro&&
                !proof&&!DeveloperMass&&lens&&cream&&orange&&washer&&slab)
            {
                var quote=Resources.Load<TextAsset>(Core51PublicEntry.Resource);
                if(quote)relay=cuePreview?CampaignRelayAccount.PreviewCue(quote.text):
                    CampaignRelayAccount.Open(Application.persistentDataPath,quote.text,playerMode);
            }
            if(relay!=null)return true;
            if(playerMode)return false;
            RefuseRelay("Chybí úplná kampaň nebo nelze otevřít samostatný účet.");
            return false;
        }
        void RefuseRelay(string why)
        {
            enabled=false;
            Debug.LogWarning("DROPIT RELAY: "+why);
            if(Application.isBatchMode||Array.IndexOf(Environment.GetCommandLineArgs(),"-nographics")>=0)
            {Application.Quit(2);return;}
            new GameObject("Štafeta / spuštění").AddComponent<CampaignRelayRefusal>().Reason=why;
        }

        bool SampleRelayInput()
        {
            var intent=CampaignRelayControls.Select(relay,Sim,Application.isFocused,PresentationBlocks||Workshop?.Visible==true,
                Input.GetKeyDown(KeyCode.S),Input.GetKeyDown(KeyCode.T));
            if(intent==CampaignRelayControls.Intent.Align){Place(relay.Course.Approach);return true;}
            if(intent==CampaignRelayControls.Intent.Repeat)
            {
                Place(relay.Notes.Aim);
                if(relay.Repeat(Sim))Launch(false);
                relay.Disarm();
                return true;
            }
            if(Input.GetMouseButtonDown(0)&&Controls.OverRelay(Input.mousePosition))
            {dragging=false;return true;}
            return false;
        }
        void StepRelay(double dt)
        {
            var run=relay.Flight;
            int before=run.Spent;
            double prior=run.LastCue;
            bool refill=run.Refilled;
            int key=CampaignRelayControls.Arrows(Input.GetKey(KeyCode.LeftArrow),Input.GetKey(KeyCode.RightArrow));
            run.Frame(dt,key,Application.isFocused,Input.GetKey(KeyCode.T));
            if((prior!=run.LastCue&&!run.Borrowing)||(!refill&&run.Refilled))sound.ChargeFound();
            if(before<run.Spent&&!run.Repeating)sound.Rebound();
        }
        void PresentRelay()
        {
            bool visible=!PresentationBlocks&&Workshop?.Visible!=true;
            Controls.ShowRelay(relay,Sim,visible,relayWriteError);
            relayRing.Present(visible&&!relayWriteError&&relay.Ledger.Available?relay:null,Sim,
                Scene.WasherWorkshopFocus,Time.unscaledDeltaTime);
        }
    }

    internal sealed partial class EconomyView
    {
        CampaignRelayAccount relayGuide;
        internal void SetRelayLabel(CampaignRelayAccount mode)
        {
            relayGuide=mode;
            SetCore51Public(Core51PublicStatus.Ready);
            ReceiptUi.Set(purseLabel,mode.CuePreview?"NÁHLED PRŮSVITU / Cr":"ŠTAFETA / Cr");
        }
    }
}

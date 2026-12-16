using System;
using UnityEngine;
using ServiceStage=DropIt.Fall.ServicePracticeSession.Stage;

namespace DropIt
{
    public sealed partial class DropGame
    {
        bool tryWorkshopService;
        WorkshopPracticeView workshopService;
        bool InWorkshopService=>workshopService?.Active==true;
        bool OfferWorkshopService()=>CampaignWorkshopPracticeGate.Offer(tryWorkshopService,
            ActualPracticeHost,Economy?.CanCampaignPractice==true,Sim.State)
            &&TowerStack.Has(Availability,RoomShell.Dispatch)&&TowerStack.Has(Availability,RoomShell.Workbench)
            &&TowerStack.Has(Availability,RoomShell.Meeting)&&(workshopService!=null||WorkshopPracticeView.FreeLayer()>=24);

        void EnterWorkshopService()
        {
            if(InWorkshopPractice||!OfferWorkshopService()||Workshop?.Visible!=true||
                Workshop.Entering||!Workshop.IsFullTree)return;
            try
            {
                workshopService??=new WorkshopPracticeView(this,TowerStack.ComposeServiceShortPractice(),
                    WorkshopPracticeView.FreeLayer(),reducedMotion);
                if(workshopService.Open())ShowWorkshopService();
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {DisableWorkshopService(e);}
        }
        void ShowWorkshopService()=>Workshop.PresentService(workshopService.Texture,workshopService.Phase,
            workshopService.ServiceStage,workshopService.ServiceWindow,workshopService.ServicePop,workshopService.ServiceSeam);

        void InputWorkshopService(Vector2 mouse,bool press,WorkshopCommand command,bool space,bool retry,
            int lane,bool key,bool pointer)
        {
            try
            {
                if(command==WorkshopCommand.Back||command==WorkshopCommand.Toggle||(press&&Workshop.HitPracticeBack(mouse)))
                {
                    workshopService.Close(false);
                    Workshop.EndServicePractice();
                    Workshop.Refresh(Economy);
                    return;
                }
                bool end=workshopService.ServiceFinished;
                if(!Application.isFocused){workshopService.SuspendServiceInput();return;}
                if(end&&press&&Workshop.HitServiceCompare(mouse))lane=workshopService.ServiceSeam?1:2;
                workshopService.InputService(space||end&&retry||press&&Workshop.HitPracticeStart(mouse),
                    lane,key,pointer,Workshop.HitServiceArm(mouse));
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {DisableWorkshopService(e);}
        }
        void StepWorkshopService(double dt)
        {
            try
            {
                workshopService.Step(dt,Application.isFocused);
                ShowWorkshopService();
            }
            catch(Exception e) when(e is InvalidOperationException or ArgumentException or UnityException)
            {DisableWorkshopService(e);}
        }
        void DisableWorkshopService(Exception e)
        {
            tryWorkshopService=false;
            workshopService?.Dispose();workshopService=null;
            Workshop?.EndServicePractice();
            Workshop?.SetServicePracticeOffer(false);
            Workshop?.Refresh(Economy);
            Debug.LogWarning("DropIt: service practice unavailable in this player: "+e.Message);
        }
    }

    internal sealed partial class WorkshopView
    {
        RectTransform serviceEntry,serviceNote,serviceArm,serviceMeter,serviceCompare;
        UnityEngine.UI.Text serviceNoteText,serviceCompareText;
        bool practiceServiceOffer;
        internal void SetServicePracticeOffer(bool allowed)=>practiceServiceOffer=allowed;
        internal void EndServicePractice()=>HidePractice();
        bool ServiceEntryIntent(WorkshopCommand command,Vector2 mouse,bool press)=>serviceEntry&&
            serviceEntry.gameObject.activeInHierarchy&&(command==WorkshopCommand.TryService||press&&Pixels(serviceEntry).Contains(mouse));
        void SetServiceEntryVisible(bool visible)
        {
            if(visible&&!serviceEntry)
            {
                // In the spare title strip, not another node/branch or an
                // action falsely assigned to the pre-impact timing skill.
                serviceEntry=Panel(treeFrame,377,109,410,40,"Samostatná zkouška servisní klapky");
                ComicAt(serviceEntry,WorkshopComicStock.Form.Ledger);
                var caption=TextAt(serviceEntry,13,0,350,34,21,"",bold,WorkshopComicStock.Ink);
                SetSized(caption,"Servisní klapka · Vyzkoušet zdarma",21,17);
                TextAt(serviceEntry,367,0,29,34,18,"U",mono,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            }
            TogglePractice(serviceEntry,visible);
        }
        void CreateServiceControls()
        {
            serviceNote=Panel(practiceCover,39,88,410,53,"Servisní reakce");
            Ink(serviceNote,Navy);
            serviceNoteText=TextAt(serviceNote,12,0,386,53,24,"",bold,Cream);
            labels.Remove(serviceNoteText);

            serviceArm=Panel(practiceCover,39,-91,310,55,"Uvolnění zachycené pračky");
            serviceArm.anchorMin=serviceArm.anchorMax=Vector2.zero;
            Ink(serviceArm,Orange);
            labels.Remove(TextAt(serviceArm,0,0,310,47,24,
                "ZÁSEK!  Uvolnit · E",bold,Navy,TextAnchor.MiddleCenter));
            serviceMeter=Panel(serviceArm,10,46,290,5,"Zbývající čas na reakci");
            Ink(Panel(serviceArm,10,46,290,5,"Podklad odpočtu"),Rust);
            serviceMeter.SetAsLastSibling();
            Ink(serviceMeter,Navy);

            serviceCompare=Panel(practiceCover,275,-88,221,49,"Srovnávací dráha servisu");
            serviceCompare.anchorMin=serviceCompare.anchorMax=Vector2.zero;
            Ink(serviceCompare,Navy);
            serviceCompareText=TextAt(serviceCompare,0,0,221,49,19,"",bold,Cream,TextAnchor.MiddleCenter);
            labels.Remove(serviceCompareText);
        }
        void HideServiceControls()
        {
            TogglePractice(serviceNote,false);TogglePractice(serviceArm,false);TogglePractice(serviceCompare,false);
        }
        internal void PresentService(Texture picture,Fall.Phase phase,ServiceStage state,double remaining,bool pop,bool seam)
        {
            bool prompting=state==ServiceStage.Prompt;
            PresentPracticePicture(picture,phase,"SERVISNÍ KLAPKA · BEZ ODMĚNY",allowStart:!prompting);
            TogglePractice(practiceRazHint,false);TogglePractice(practiceRazArm,false);TogglePractice(practiceRazCompare,false);
            if(!serviceNote)CreateServiceControls();
            string line=state switch
            {
                ServiceStage.Aiming=>seam?"Touhle dráhou projedeš spárou.":"Po nárazu uvolni klapku.",
                ServiceStage.Released when pop=>"KŘUP!",
                ServiceStage.Held=>"Výztuha drží.",
                ServiceStage.Through=>"O patro dál!",
                ServiceStage.Clear=>"Spárou bez pomoci.",
                _=>""
            };
            TogglePractice(serviceNote,line.Length>0);SetPracticeCopy(serviceNoteText,line);
            TogglePractice(serviceArm,prompting);
            if(prompting)serviceMeter.sizeDelta=new Vector2((float)(290*remaining),5);
            TogglePractice(serviceCompare,state is ServiceStage.Held or ServiceStage.Through or ServiceStage.Clear);
            SetPracticeCopy(serviceCompareText,seam?"Srovnat: klapka · 1":"Srovnat: spára · 2");
        }
        internal bool HitServiceArm(Vector2 p)=>ForkHit(serviceArm,p);
        internal bool HitServiceCompare(Vector2 p)=>ForkHit(serviceCompare,p);
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        RectTransform practiceCover,practiceBack,practiceStart,practiceRazHint,practiceRazArm,practiceRazCompare;
        RawImage practicePicture;
        Text practiceStartLabel,practiceTitle,practiceRazNote,practiceRazCompareLabel;
        bool practiceOffer,practiceUnavailable,practiceRazOffer,practiceRazUnavailable;
        ForkPracticeResult practiceResult;
        RazPracticeOutcome practiceRazResult;
        internal bool FocusIsImpulse=>fullTree?.Pinned==true&&fullTree.ItemId=="steer.impulse";
        internal bool FocusIsRaz=>fullTree?.Pinned==true&&fullTree.ItemId=="strike.coupler";
        internal void SetPracticeOffer(bool allowed,bool allowRaz=false)
        {
            practiceOffer=allowed&&!practiceUnavailable;
            practiceRazOffer=allowRaz&&!practiceRazUnavailable;
        }
        internal void FailRazPracticeOffer(){practiceRazOffer=false;practiceRazUnavailable=true;}
        internal void FailPracticeOffer(){practiceOffer=false;practiceUnavailable=true;}
        internal void EndFork(ForkPracticeResult outcome){HidePractice();practiceResult=outcome;}
        internal void EndRaz(RazPracticeOutcome outcome){HidePractice();practiceRazResult=outcome;}
        void HidePractice()
        {
            if(practiceCover)practiceCover.gameObject.SetActive(false);
            if(practicePicture)practicePicture.texture=null;
        }
        void ClearPractice()
        {CloseTryout();EndFork(ForkPracticeResult.None);practiceRazResult=RazPracticeOutcome.None;}
        void CreateForkCover()
        {
            RectTransform root=(RectTransform)canvas.transform;
            practiceCover=Panel(root,0,0,0,0,"Cvičná věž · obraz");
            practiceCover.anchorMin=Vector2.zero;practiceCover.anchorMax=Vector2.one;
            Ink(practiceCover,Cobalt);
            var picture=Panel(practiceCover,0,0,0,0,"Izolovaný herní obraz");
            picture.anchorMin=Vector2.zero;picture.anchorMax=Vector2.one;
            practicePicture=picture.gameObject.AddComponent<RawImage>();
            practicePicture.raycastTarget=false;
            var title=Panel(practiceCover,39,34,410,49,"Zkouška Bočního impulsu");
            Ink(title,Navy);
            practiceTitle=TextAt(title,12,0,392,49,20,"BOČNÍ IMPULS · BEZ ODMĚNY",bold,Cream);
            labels.Remove(practiceTitle);
            practiceBack=Panel(practiceCover,-195,34,159,51,"Zpět do dílny");
            practiceBack.anchorMin=practiceBack.anchorMax=Vector2.one;
            Ink(practiceBack,Navy);
            labels.Remove(TextAt(practiceBack,0,0,159,51,21,"Zpět · Esc",bold,Cream,TextAnchor.MiddleCenter));
            practiceStart=Panel(practiceCover,39,-88,221,49,"Ovládání cvičného pádu");
            practiceStart.anchorMin=practiceStart.anchorMax=Vector2.zero;
            Ink(practiceStart,Orange);
            practiceStartLabel=TextAt(practiceStart,0,0,221,49,21,"Pusť · mezerník",bold,Navy,TextAnchor.MiddleCenter);
            labels.Remove(practiceStartLabel);
        }
        void CreateRazControls()
        {
            practiceRazHint=Panel(practiceCover,39,88,340,43,"Krátká instrukce Rázu");
            Ink(practiceRazHint,Navy);
            practiceRazNote=TextAt(practiceRazHint,12,0,316,43,20,"Po sebrání závaží stiskni E.",bold,Cream);
            labels.Remove(practiceRazNote);

            practiceRazArm=Panel(practiceCover,39,-88,221,49,"Ráz pouze po skutečném sebrání");
            practiceRazArm.anchorMin=practiceRazArm.anchorMax=Vector2.zero;
            Ink(practiceRazArm,Orange);
            labels.Remove(TextAt(practiceRazArm,0,0,221,49,21,"RÁZ PŘIPRAVEN · E",bold,Navy,TextAnchor.MiddleCenter));

            practiceRazCompare=Panel(practiceCover,277,-88,222,49,"Srovnávací dráha Rázu");
            practiceRazCompare.anchorMin=practiceRazCompare.anchorMax=Vector2.zero;
            Ink(practiceRazCompare,Navy);
            practiceRazCompareLabel=TextAt(practiceRazCompare,0,0,222,49,19,"Srovnat: spára · 2",bold,Cream,TextAnchor.MiddleCenter);
            labels.Remove(practiceRazCompareLabel);
        }
        internal static string RazResultCopy(RazPracticeOutcome result)=>result switch
        {
            RazPracticeOutcome.HeldAtBrace=>"Výztuha drží.",
            RazPracticeOutcome.ThroughWithWeight=>"Výztuha povolila!",
            RazPracticeOutcome.ThroughAtSeam=>"Spára projetá bez Rázu.",
            _=>""
        };
        internal void PresentFork(Texture picture,Fall.Phase phase)
        {
            HideServiceControls();
            PresentPracticePicture(picture,phase,"BOČNÍ IMPULS · BEZ ODMĚNY");
            TogglePractice(practiceRazHint,false);TogglePractice(practiceRazArm,false);TogglePractice(practiceRazCompare,false);
        }
        internal void PresentRaz(Texture picture,Fall.Phase phase,bool ready,RazPracticeOutcome result,bool seam)
        {
            HideServiceControls();
            PresentPracticePicture(picture,phase,"RÁZ · CVIČENÍ BEZ ODMĚNY");
            if(!practiceRazHint)CreateRazControls();
            bool aiming=phase==Fall.Phase.Aiming,ended=phase==Fall.Phase.Stopped;
            TogglePractice(practiceRazHint,aiming||ended);
            if(aiming||ended)
                SetPracticeCopy(practiceRazNote,ended?RazResultCopy(result):
                    seam?"Tahle dráha vede spárou.":"Po sebrání závaží stiskni E.");
            TogglePractice(practiceRazArm,ready);
            TogglePractice(practiceRazCompare,ended&&result!=RazPracticeOutcome.None);
            SetPracticeCopy(practiceRazCompareLabel,seam?"Srovnat: závaží · 1":"Srovnat: spára · 2");
        }
        static void SetPracticeCopy(Text text,string line)
        {if(text.text!=line)text.text=line;}
        static void TogglePractice(RectTransform panel,bool active)
        {if(panel&&panel.gameObject.activeSelf!=active)panel.gameObject.SetActive(active);}
        void PresentPracticePicture(Texture picture,Fall.Phase phase,string title,bool allowStart=true)
        {
            if(!practiceCover)CreateForkCover();
            SetPracticeCopy(practiceTitle,title);
            if(practicePicture.texture!=picture)practicePicture.texture=picture;
            if(!practiceCover.gameObject.activeSelf)practiceCover.gameObject.SetActive(true);
            TogglePractice(practiceStart,allowStart&&phase!=Fall.Phase.Falling);
            string text=phase==Fall.Phase.Stopped?"Zopakovat · R":"Pusť · mezerník";
            if(practiceStartLabel.text!=text)practiceStartLabel.text=text;
        }
        bool ForkHit(RectTransform rect,Vector2 p)=>rect&&rect.gameObject.activeInHierarchy&&
            RectTransformUtility.RectangleContainsScreenPoint(rect,p,lens);
        internal bool HitPracticeBack(Vector2 p)=>ForkHit(practiceBack,p);
        internal bool HitPracticeStart(Vector2 p)=>ForkHit(practiceStart,p);
        internal bool HitRazArm(Vector2 p)=>ForkHit(practiceRazArm,p);
        internal bool HitRazCompare(Vector2 p)=>ForkHit(practiceRazCompare,p);
    }
}

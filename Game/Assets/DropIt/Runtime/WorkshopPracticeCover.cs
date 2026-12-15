using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        RectTransform practiceCover,practiceBack,practiceStart;
        RawImage practicePicture;
        Text practiceStartLabel;
        bool practiceOffer,practiceUnavailable;
        ForkPracticeResult practiceResult;
        internal bool FocusIsImpulse=>fullTree?.Pinned==true&&fullTree.ItemId=="steer.impulse";
        internal void SetPracticeOffer(bool allowed)=>practiceOffer=allowed&&!practiceUnavailable;
        internal void FailPracticeOffer(){practiceOffer=false;practiceUnavailable=true;}
        internal void EndFork(ForkPracticeResult outcome)
        {
            if(practiceCover)practiceCover.gameObject.SetActive(false);
            if(practicePicture)practicePicture.texture=null;
            practiceResult=outcome;
        }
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
            labels.Remove(TextAt(title,12,0,392,49,20,"BOČNÍ IMPULS · BEZ ODMĚNY",bold,Cream));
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
        internal void PresentFork(Texture picture,Fall.Phase phase)
        {
            if(!practiceCover)CreateForkCover();
            if(practicePicture.texture!=picture)practicePicture.texture=picture;
            if(!practiceCover.gameObject.activeSelf)practiceCover.gameObject.SetActive(true);
            if(practiceStart.gameObject.activeSelf!=(phase!=Fall.Phase.Falling))
                practiceStart.gameObject.SetActive(phase!=Fall.Phase.Falling);
            string text=phase==Fall.Phase.Stopped?"Zopakovat · R":"Pusť · mezerník";
            if(practiceStartLabel.text!=text)practiceStartLabel.text=text;
        }
        bool ForkHit(RectTransform rect,Vector2 p)=>rect&&rect.gameObject.activeInHierarchy&&
            RectTransformUtility.RectangleContainsScreenPoint(rect,p,lens);
        internal bool HitPracticeBack(Vector2 p)=>ForkHit(practiceBack,p);
        internal bool HitPracticeStart(Vector2 p)=>ForkHit(practiceStart,p);
    }
}

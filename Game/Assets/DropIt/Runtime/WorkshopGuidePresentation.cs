using System;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    public sealed partial class DropGame
    {
        static readonly string[] guideArgs=Environment.GetCommandLineArgs();
        static readonly bool guideRequested=Array.IndexOf(guideArgs,WorkshopGuideState.Flag)>=0;
        static readonly bool guideVoiceRequested=guideRequested&&Array.IndexOf(guideArgs,WorkshopGuideState.VoiceFlag)>=0;
        const string GuidePortrait="DropIt/WorkshopGuide/Servisacka";
        const string GuideVoiceRoot="DropIt/WorkshopGuide/Voice/";
        WorkshopGuideState guideSession;
        WorkshopGuideVoiceState guideVoiceSession;
        Texture2D guidePortrait;
        AudioSource guideVoice;
        bool lookedForGuide,voiceLease;

        // A post-presentation observer. The existing Update has already
        // handled selection, purchases, practice timing and animation. This
        // callback can only paint, or start/stop one local optional voice.
        void LateUpdate()
        {
            if(!WorkshopGuideState.Allowed(guideRequested,CampaignPilot,CampaignMicro,DeveloperMass)||Workshop==null)return;
            if(!Workshop.Visible)
            {
                guideSession?.Present(WorkshopGuideSurface.Closed,WorkshopGuideCue.None);
                Workshop.ClearGuidePaint();
                DriveGuideVoice(WorkshopGuideSurface.Closed,WorkshopGuideCue.None);
                return;
            }
            if(PresentationBlocks||Workshop.Entering)
            {
                Workshop.ClearGuidePaint();
                DriveGuideVoice(WorkshopGuideSurface.Covered,WorkshopGuideCue.None);
                return;
            }
            if(!lookedForGuide)
            {
                lookedForGuide=true;
                guidePortrait=Resources.Load<Texture2D>(GuidePortrait);
            }
            // No fallback silhouette or title if the approved cutout is not installed.
            if(!guidePortrait)return;
            var drill=InWorkshopService?workshopService:InWorkshopRaz?workshopRaz:
                workshopFork?.Active==true?workshopFork:null;
            bool practice=drill!=null;
            if(!Workshop.HasGuidePlacement(practice))
            {
                Workshop.ClearGuidePaint();
                DriveGuideVoice(WorkshopGuideSurface.Covered,WorkshopGuideCue.None);
                return;
            }
            guideSession??=new WorkshopGuideState();
            var surface=practice?WorkshopGuideSurface.Practice:WorkshopGuideSurface.Map;
            // Read the same cached offers that currently drive the map controls;
            // querying OfferWorkshopRaz() here would probe scene layers per frame.
            bool serviceHover=!practice&&Application.isFocused&&Workshop.HitGuideServiceEntry(Input.mousePosition);
            var cue=practice?drill.ObserveGuide():Workshop.GuidePreview(Economy?.CanCampaignPractice==true,serviceHover);
            // Only observe the button in its own inert description rectangle.
            // No Use(), focus capture, input routing, gesture or Space hook.
            bool dismiss=!practice&&Application.isFocused&&Input.GetMouseButtonDown(0)&&
                Workshop.HitGuideDismiss(Input.mousePosition);
            cue=guideSession.Present(surface,cue,dismiss,!practice&&(Workshop.GuideNavigated||serviceHover));
            bool painted=Workshop.PaintGuide(guidePortrait,cue,practice);
            // An unpainted cue must not speak; preserve the real practice
            // epoch even during silent snapshots so aiming narration won't replay.
            DriveGuideVoice(surface,painted?cue:WorkshopGuideCue.None);
        }

        void DriveGuideVoice(WorkshopGuideSurface surface,WorkshopGuideCue cue)
        {
            if(!guideVoiceRequested)return;
            guideVoiceSession??=new WorkshopGuideVoiceState();
            bool audible=Application.isFocused&&!AudioListener.pause&&AudioListener.volume>0;
            var output=guideVoiceSession.Follow(surface,cue,audible);
            if(output.Stop&&voiceLease)
            {if(guideVoice)guideVoice.Stop();voiceLease=false;}
            if(output.Play==null)return;
            // Deliberately local assets only; a missing clip is simply silent.
            var clip=Resources.Load<AudioClip>(GuideVoiceRoot+output.Play);
            if(!clip)return;
            if(!guideVoice)
            {
                guideVoice=gameObject.AddComponent<AudioSource>();
                guideVoice.playOnAwake=false;
                guideVoice.spatialBlend=0;
                guideVoice.volume=.72f;
                guideVoice.loop=false;
            }
            guideVoice.clip=clip;
            guideVoice.Play();voiceLease=true;
        }
    }

    internal sealed partial class WorkshopView
    {
        readonly struct GuidePlacement
        {
            internal readonly RectTransform Parent;
            internal readonly float X,Y,W,H;
            internal readonly Text Stock;
            internal GuidePlacement(RectTransform parent,float x,float y,float w,float h,Text stock)
            {Parent=parent;X=x;Y=y;W=w;H=h;Stock=stock;}
            internal bool Valid=>Parent&&Parent.gameObject.activeInHierarchy&&W>=370&&H>=54;
        }
        RectTransform guideBubble,guidePortraitBox,guidePaper,guideTail,guideWash,guideNext;
        RawImage guideBust;
        Text guideSpeech,guideCoveredStock;
        Image guidePracticeStockPlate;
        WorkshopGuideCue paintedGuide,lastGuideFit;
        GuidePlacement lastGuidePlacement;
        bool guideFits,stockEnabled,stockPlateEnabled;

        // The text pointer is the *actual* existing description rectangle,
        // not an independently guessed location or a second set of hit targets.
        GuidePlacement PlaceGuide(bool practice)
        {
            if(!Visible||Entering||!IsFullTree||(core51Page&&core51Page.gameObject.activeInHierarchy))
                return default;
            if(practice)
            {
                var old=practiceRazNote&&practiceRazNote.gameObject.activeInHierarchy?practiceRazNote:
                    serviceNoteText&&serviceNoteText.gameObject.activeInHierarchy?serviceNoteText:null;
                return new GuidePlacement(practiceCover,39,89,456,77,old);
            }
            if(practiceCover&&practiceCover.gameObject.activeInHierarchy||!treeCopy)return default;
            var label=treeCopy.rectTransform;
            if(!(label.parent is RectTransform p))return default;
            float top=-label.anchoredPosition.y;
            float next=treeInvoke&&treeInvoke.parent==p?-treeInvoke.anchoredPosition.y:top+label.rect.height+2;
            return new GuidePlacement(p,label.anchoredPosition.x,top,label.rect.width,
                WorkshopGuideState.ParagraphHeight(top,label.rect.height,next),treeCopy);
        }
        internal bool HasGuidePlacement(bool practice)=>PlaceGuide(practice).Valid;
        internal bool GuideNavigated=>fullTree!=null&&(fullTree.Pinned||fullTree.Focus!=0||paintedHover>=0);
        internal bool HitGuideServiceEntry(Vector2 at)=>fullTree?.Pinned==false&&
            serviceEntry&&serviceEntry.gameObject.activeInHierarchy&&Pixels(serviceEntry).Contains(at);
        internal WorkshopGuideCue GuidePreview(bool walletCanPractice,bool serviceHover)=>
            serviceHover&&practiceServiceOffer&&walletCanPractice?WorkshopGuideCue.PreviewService:
                WorkshopGuideState.Map(TreePreviewId,practiceOffer&&walletCanPractice,practiceRazOffer&&walletCanPractice);
        internal bool HitGuideDismiss(Vector2 at)=>paintedGuide==WorkshopGuideCue.Intro&&guideNext&&
            guideNext.gameObject.activeInHierarchy&&Pixels(guideNext).Contains(at);

        void CreateGuide(GuidePlacement placement)
        {
            guideBubble=Panel(placement.Parent,0,0,0,0,"Servisačka · stručná rada");
            var nonInteractive=guideBubble.gameObject.AddComponent<CanvasGroup>();
            nonInteractive.blocksRaycasts=false;nonInteractive.interactable=false;
            guideTail=Panel(guideBubble,0,0,14,14,"Ocas bubliny");
            guideTail.localRotation=Quaternion.Euler(0,0,45);
            Ink(guideTail,WorkshopComicStock.Ink);
            guidePaper=Panel(guideBubble,0,0,0,0,"Okraj dialogu");
            Ink(guidePaper,WorkshopComicStock.Ink);
            guideWash=Panel(guidePaper,2,2,0,0,"Papír dialogu");
            Ink(guideWash,WorkshopComicStock.Cream);
            guidePortraitBox=Panel(guideBubble,0,0,0,0,"Portrét Servisačky");
            guideBust=guidePortraitBox.gameObject.AddComponent<RawImage>();
            guideBust.raycastTarget=false;
            guideSpeech=TextAt(guideWash,0,0,100,32,25,"",body,WorkshopComicStock.Ink,TextAnchor.MiddleLeft,true);
            guideSpeech.verticalOverflow=VerticalWrapMode.Truncate;
            // Existing map Fits() assumes every registered label is below
            // the fitted sheet. Practice uses another full-screen parent.
            labels.Remove(guideSpeech);
            guideNext=Panel(guideWash,0,0,0,0,"Přeskočit přivítání");
            Ink(guideNext,WorkshopComicStock.Gold);
            labels.Remove(TextAt(guideNext,0,0,61,28,21,"Dál",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter));
            guideBubble.gameObject.SetActive(false);
        }

        static void SetGuideRect(RectTransform rect,float x,float y,float w,float h)
        {rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}

        void RestoreGuideStock()
        {
            if(guideCoveredStock)guideCoveredStock.enabled=stockEnabled;
            guideCoveredStock=null;
            if(guidePracticeStockPlate)guidePracticeStockPlate.enabled=stockPlateEnabled;
            guidePracticeStockPlate=null;
        }
        internal void ClearGuidePaint()
        {
            if(guideBubble&&guideBubble.gameObject.activeSelf)guideBubble.gameObject.SetActive(false);
            paintedGuide=WorkshopGuideCue.None;
            RestoreGuideStock();
        }
        internal bool PaintGuide(Texture2D portrait,WorkshopGuideCue cue,bool practice)
        {
            var slot=PlaceGuide(practice);
            if(cue==WorkshopGuideCue.None||!slot.Valid||!portrait)
            {ClearGuidePaint();return false;}
            if(!guideBubble)CreateGuide(slot);
            bool intro=cue==WorkshopGuideCue.Intro;
            if(lastGuideFit!=cue||lastGuidePlacement.Parent!=slot.Parent||lastGuidePlacement.X!=slot.X||
                lastGuidePlacement.Y!=slot.Y||lastGuidePlacement.W!=slot.W||lastGuidePlacement.H!=slot.H)
            {
                if(guideBubble.parent!=slot.Parent)guideBubble.SetParent(slot.Parent,false);
                guideBubble.SetAsLastSibling();
                SetGuideRect(guideBubble,slot.X,slot.Y,slot.W,slot.H);
                float bustH=slot.H-4,bustW=bustH*portrait.width/portrait.height;
                float boxX=bustW+10,boxW=slot.W-boxX;
                SetGuideRect(guidePortraitBox,0,3,bustW,bustH);
                guideBust.texture=portrait;
                SetGuideRect(guideTail,boxX-7,slot.H*.53f,14,14);
                SetGuideRect(guidePaper,boxX,0,boxW,slot.H);
                SetGuideRect(guideWash,2,2,boxW-4,slot.H-4);
                SetGuideRect(guideSpeech.rectTransform,9,2,boxW-(intro?88:22),slot.H-8);
                SetGuideRect(guideNext,boxW-70,(slot.H-32)/2,61,28);
                TogglePractice(guideNext,intro);
                SetSized(guideSpeech,WorkshopGuideState.Line(cue),25,20);
                guideFits=guideSpeech.preferredHeight<=guideSpeech.rectTransform.rect.height+.5f;
                lastGuidePlacement=slot;lastGuideFit=cue;
            }
            if(!guideFits){ClearGuidePaint();return false;}
            if(guideCoveredStock!=slot.Stock)
            {
                RestoreGuideStock();
                guideCoveredStock=slot.Stock;
                if(guideCoveredStock)
                {
                    stockEnabled=guideCoveredStock.enabled;guideCoveredStock.enabled=false;
                    if(practice)
                    {
                        guidePracticeStockPlate=guideCoveredStock.transform.parent.GetComponent<Image>();
                        if(guidePracticeStockPlate)
                        {stockPlateEnabled=guidePracticeStockPlate.enabled;guidePracticeStockPlate.enabled=false;}
                    }
                }
            }
            if(!guideBubble.gameObject.activeSelf)guideBubble.gameObject.SetActive(true);
            paintedGuide=cue;
            return true;
        }
    }
}

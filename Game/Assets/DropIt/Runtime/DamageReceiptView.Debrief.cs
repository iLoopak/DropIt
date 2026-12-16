using System;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class DamageReceiptView
    {
        Canvas debriefCanvas;
        RectTransform debriefRoot,debriefArt;
        CanvasGroup debriefOpacity;
        DebriefArtReveal debriefReveal;
        long debriefAttempt;
        bool debriefReduced,debriefAssetMissing;

        void PrepareDebrief(RectTransform root)
        {
            if(!campaign)return; // Only the real, explicitly gated campaign wallet constructs this scope.
            var args=Environment.GetCommandLineArgs();
            if(!DebriefArtPolicy.Requested(campaign,args))return;
            debriefCanvas=root.GetComponent<Canvas>();
            debriefRoot=root;
            debriefReduced=Array.IndexOf(args,"-reducedMotion")>=0;
        }

        void StageDebrief(in EconomyReceipt report,bool verifiedIntro)
        {
            if(debriefCanvas)
                debriefAttempt=DebriefArtPolicy.Eligible(report,verifiedIntro)?report.Attempt:0;
        }

        static DebriefScreenRect PixelRect(Rect r)=>new(r.xMin,r.yMin,r.xMax,r.yMax);
        static DebriefScreenRect ScreenChild(RectTransform child,Rect viewport,float scale)
        {
            // Same anchored pixel mapping as the enclosing EconomyView.
            var anchors=child.anchorMax-child.anchorMin;
            var size=Vector2.Scale(viewport.size,anchors)+child.sizeDelta*scale;
            var anchor=child.anchorMin+Vector2.Scale(anchors,child.pivot);
            var min=viewport.min+Vector2.Scale(viewport.size,anchor)+child.anchoredPosition*scale-Vector2.Scale(size,child.pivot);
            return new DebriefScreenRect(min.x,min.y,min.x+size.x,min.y+size.y);
        }

        void TickDebrief()
        {
            if(!debriefCanvas||!debriefCanvas.isActiveAndEnabled||debriefAttempt<=0||debriefAssetMissing)
            {DismissDebrief();return;}
            var viewport=debriefCanvas.pixelRect;
            float scale=debriefCanvas.scaleFactor;
            if(!DebriefArtPolicy.TryPlace(PixelRect(viewport),PixelRect(Screen.safeArea),
                ScreenChild(Rect,viewport,scale),scale,out var slot))
            {DismissDebrief();return;}

            for(int i=0;i<debriefRoot.childCount;i++)
            {
                if(debriefRoot.GetChild(i) is RectTransform other&&other!=debriefArt&&
                    other.gameObject.activeInHierarchy&&slot.Overlaps(ScreenChild(other,viewport,scale)))
                {DismissDebrief();return;}
            }

            if(!debriefArt)
            {
                var texture=Resources.Load<Texture2D>(DebriefArtPolicy.Texture);
                if(!texture){debriefAssetMissing=true;return;}
                debriefArt=ReceiptUi.Box(debriefRoot,ReceiptUi.TopRight,0,0,0,0,"Revizor · ilustrace");
                debriefArt.SetAsFirstSibling();
                var art=debriefArt.gameObject.AddComponent<RawImage>();
                art.texture=texture;
                art.raycastTarget=false;
                debriefOpacity=debriefArt.gameObject.AddComponent<CanvasGroup>();
                debriefOpacity.blocksRaycasts=false;
                debriefOpacity.interactable=false;
            }

            var position=new Vector2((slot.Right-viewport.xMax)/scale,(slot.Top-viewport.yMax)/scale);
            var size=new Vector2(slot.Width/scale,slot.Height/scale);
            if(debriefArt.anchoredPosition!=position)debriefArt.anchoredPosition=position;
            if(debriefArt.sizeDelta!=size)debriefArt.sizeDelta=size;
            float alpha=debriefReveal.Show(debriefAttempt,Time.unscaledTimeAsDouble,debriefReduced);
            if(alpha<=0){DismissDebrief();return;}
            if(debriefOpacity.alpha!=alpha)debriefOpacity.alpha=alpha;
            ReceiptUi.Visible(debriefArt,true);
        }

        void DismissDebrief()
        {
            if(!debriefArt)return;
            ReceiptUi.Visible(debriefArt,false);
            debriefReveal.Hide();
        }

        void ClearDebrief()
        {
            debriefAttempt=0;
            DismissDebrief();
        }
    }
}

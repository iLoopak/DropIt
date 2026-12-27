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
        RawImage debriefImage;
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

        bool DebriefClear(in DebriefScreenRect art,in DebriefScreenRect shiftedPaper,
            Rect viewport,float scale,bool peek)
        {
            var shiftedShadow=shiftedPaper.Move(DebriefArtPolicy.ShadowRight*scale,-DebriefArtPolicy.ShadowDown*scale);
            for(int i=0;i<debriefRoot.childCount;i++)
            {
                // Paper itself (with its actual shadow and porous top edge)
                // must cover the last few pixels of the portrait.
                if(debriefRoot.GetChild(i) is not RectTransform other||
                    other==debriefArt||other==Rect||other==shadow||!other.gameObject.activeInHierarchy)continue;
                var box=ScreenChild(other,viewport,scale);
                if(art.Overlaps(box)||peek&&(shiftedPaper.Overlaps(box)||shiftedShadow.Overlaps(box)))return false;
            }
            return true;
        }

        float TickDebrief(float stockTop)
        {
            if(!debriefCanvas||!debriefCanvas.isActiveAndEnabled||debriefAttempt<=0||debriefAssetMissing)
            {DismissDebrief();return 0;}
            var viewport=debriefCanvas.pixelRect;
            var bounds=PixelRect(viewport);
            var safe=PixelRect(Screen.safeArea);
            float scale=debriefCanvas.scaleFactor;
            // Undo only the last presenter's vertical offset in our geometry.
            // Applying the chosen pose once below avoids moving paper twice per tick.
            var stock=ScreenChild(Rect,viewport,scale).Move(0,(stockTop-Rect.anchoredPosition.y)*scale);
            bool peek=DebriefArtPolicy.TryPeek(bounds,safe,stock,scale,out var slot,out float move)&&
                DebriefClear(slot,stock.Move(0,-move),viewport,scale,true);
            if(!peek)
            {
                move=0;
                if(!DebriefArtPolicy.TryPlace(bounds,safe,stock,scale,out slot)||
                    !DebriefClear(slot,stock,viewport,scale,false))
                {DismissDebrief();return 0;}
            }

            if(!debriefArt)
            {
                var texture=Resources.Load<Texture2D>(DebriefArtPolicy.Texture);
                if(!texture){debriefAssetMissing=true;return 0;}
                debriefArt=ReceiptUi.Box(debriefRoot,ReceiptUi.TopRight,0,0,0,0,"Revizor · ilustrace");
                debriefArt.SetAsFirstSibling(); // real paper and shadow are in front
                debriefImage=debriefArt.gameObject.AddComponent<RawImage>();
                debriefImage.texture=texture;
                debriefImage.raycastTarget=false;
                debriefOpacity=debriefArt.gameObject.AddComponent<CanvasGroup>();
                debriefOpacity.blocksRaycasts=false;
                debriefOpacity.interactable=false;
            }

            var position=new Vector2((slot.Right-viewport.xMax)/scale,(slot.Top-viewport.yMax)/scale);
            var size=new Vector2(slot.Width/scale,slot.Height/scale);
            var uv=peek?new Rect(DebriefArtPolicy.PeekU,DebriefArtPolicy.PeekV,DebriefArtPolicy.PeekWidth,
                DebriefArtPolicy.PeekHeight):new Rect(0,0,1,1);
            if(debriefImage.uvRect!=uv)debriefImage.uvRect=uv;
            if(debriefArt.anchoredPosition!=position)debriefArt.anchoredPosition=position;
            if(debriefArt.sizeDelta!=size)debriefArt.sizeDelta=size;
            float alpha=debriefReveal.Show(debriefAttempt,Time.unscaledTimeAsDouble,debriefReduced);
            if(alpha<=0){DismissDebrief();return 0;}
            if(debriefOpacity.alpha!=alpha)debriefOpacity.alpha=alpha;
            ReceiptUi.Visible(debriefArt,true);
            return move/scale;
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

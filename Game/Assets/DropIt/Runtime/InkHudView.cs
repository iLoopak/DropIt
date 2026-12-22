using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class Hud
    {
        static readonly Color32 InkDark=new(40,29,47,255), InkPaper=new(255,239,213,255),
            InkPeach=new(242,211,174,255), InkOrange=new(255,161,96,255),
            InkCyan=new(160,232,224,255), InkPink=new(248,168,196,255),
            InkRust=new(144,77,82,255), InkMuted=new(234,216,206,255);
        Font inkDisplay;
        RectTransform inkRouteBack;
        Text inkMode,inkMaxDepth,inkResultWord,inkResultDepth,inkAimHint;
        InkHudGraphic inkBurst;
        CanvasGroup inkBurstFade;
        bool inkReduced;
        double inkLastMax=-1,inkLastDepth=-1;
        internal bool InkPilot {get; private set;}
        internal string InkAimHint=>inkAimHint?inkAimHint.text:"";
        internal bool InkGuideMaxVisible=>inkMaxDepth&&inkMaxDepth.isActiveAndEnabled;
        internal bool InkMotionActive=>inkBurst&&inkBurst.gameObject.activeSelf;
        internal bool InkGlyphs=>inkDisplay&&"ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽáčďéěíňóřšťúůýž!".ToCharArray().AllGlyphs(inkDisplay);
        internal bool InkBounds(out string why)
        {
            var corners=new Vector3[4];
            foreach(var value in canvas.gameObject.GetComponentsInChildren<Text>(false))
            {
                if(!value.isActiveAndEnabled||string.IsNullOrEmpty(value.text))continue;
                var rect=value.rectTransform;
                rect.GetWorldCorners(corners);
                foreach(var corner in corners)
                {
                    var px=RectTransformUtility.WorldToScreenPoint(cam,corner);
                    if(px.x<-.8f||px.x>Screen.width+.8f||px.y<-.8f||px.y>Screen.height+.8f)
                    {why=$"{value.text}: {px} off screen";return false;}
                }
                if(value.preferredWidth>rect.rect.width+.65f)
                {why=$"{value.text}: {value.preferredWidth:0.0}>{rect.rect.width:0.0}";return false;}
            }
            why="";return true;
        }

        // These are replacements for paint and headings, not duplicate hitboxes.
        // Click, drag, HUD data, charge eligibility, tab/modal and receipts keep their owners.
        void DressInk(RectTransform root,Text logo,bool reduced,bool forkLesson)
        {
            InkPilot=true;inkReduced=reduced;
            inkDisplay=Resources.Load<Font>("DropIt/InkHud/Bangers-Regular");
            var fontSize=inkDisplay?60:42;
            title.sizeDelta=new Vector2(296,84);
            title.anchoredPosition=new Vector2(40,-29);
            var cheek=Tag(title,0,13,43,59,InkOrange,InkDark,"Otisk pračky");
            var washer=Panel(cheek,BL,5,7,31,43);
            PaintInk(washer,InkShapeKind.Washer,InkDark);
            logo.rectTransform.anchoredPosition=new Vector2(49,10);
            logo.rectTransform.sizeDelta=new Vector2(247,66);
            Display(logo,fontSize,InkPaper);
            // The old straight rule is decorative only. The new status slip sits below.
            foreach(var graphic in title.GetComponentsInChildren<Image>(true))
                if(graphic)graphic.enabled=false;
            var modePlate=Tag(title,48,-1,167,23,InkDark,InkRust,"Hlavička režimu",false);
            inkMode=Label(modePlate,"MÍŘENÍ",7,1,153,22,14,InkPaper);
            inkMode.font=ReceiptTypography.Bold();
            StripHudOutline(inkMode);

            // A sculpted paper bracket replaces the separate default title row.
            inkRouteBack=Tag(towerStrip,-12,-12,270,stripHeight+22,InkDark,InkRust,"Ink · řez věží");
            inkRouteBack.SetAsFirstSibling();
            InkGuideRows(VisibleRows);
            RectTransform marginLine=Panel(inkRouteBack,BL,8,14,1.5f,1);
            marginLine.anchorMax=new Vector2(0,1);
            marginLine.offsetMin=new Vector2(8,14);marginLine.offsetMax=new Vector2(9.5f,-14);
            PaintInk(marginLine,InkShapeKind.Flat,InkRust);
            Display(towerTitle,26,InkPaper);
            // The whole left margin uses the same projection and sample list as the baseline.
            towerTitle.rectTransform.sizeDelta=new Vector2(178,29);
            inkMaxDepth=Label(towerStrip,"",174,stripHeight-36,76,28,18,InkCyan,TextAnchor.MiddleRight);
            inkMaxDepth.font=ReceiptTypography.Bold();
            StripHudOutline(inkMaxDepth);
            if(forkLesson)inkMaxDepth.gameObject.SetActive(false);
            for(int i=0;i<towerLabels.Length;i++)
            {
                towerLabels[i].color=InkMuted;
                towerDecks[i].color=InkMuted;
                supports[i].GetComponent<Image>().enabled=false;
                AttachMark(supports[i],InkShapeKind.Hatch,InkPink,InkDark);
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                {
                    var seam=towerSeams[i,lane];
                    seam.enabled=false;
                    AttachMark(seam.rectTransform,InkShapeKind.Seam,InkOrange,InkDark);
                }
            }
            alignment.GetComponent<Image>().color=InkCyan;
            alignment.SetAsLastSibling();pickupDot.SetAsLastSibling();deepPickupDot.SetAsLastSibling();
            towerLegend.enabled=false;
            var legend=towerLegend.rectTransform;
            var seamKey=Panel(legend,BL,0,5,15,8);PaintInk(seamKey,InkShapeKind.Seam,InkOrange,InkDark);
            var guardKey=Panel(legend,BL,86,5,16,8);PaintInk(guardKey,InkShapeKind.Hatch,InkPink,InkDark);
            Label(legend,"Spára",21,0,57,20,16,InkPaper);
            Label(legend,"Výztuha",109,0,103,20,16,InkPaper);

            // A keycap (not a false clickable primary action) plus an explicit aim hint.
            var aimNotes=aiming.GetComponentsInChildren<Text>(true);
            aiming.sizeDelta=new Vector2(288,99);
            var help=Tag(aiming,0,2,275,39,InkDark,InkRust,"Klávesa pro puštění");
            help.SetAsFirstSibling();
            if(aimNotes.Length>=3)
            {
                aimNotes[0].text="Pusť ji!";
                PlaceText(aimNotes[0],13,1,120,41);
                Display(aimNotes[0],30,InkPaper);
                inkAimHint=aimNotes[1];
                aimNotes[1].text=forkLesson?"Dráha 1 / 2 nebo klik":"Táhni myší  ·  A / D";
                PlaceText(aimNotes[1],1,47,281,34);
                aimNotes[1].fontSize=19;aimNotes[1].color=InkPaper;
                aimNotes[2].text="MEZERNÍK";
                PlaceText(aimNotes[2],135,1,119,42);
                aimNotes[2].font=ReceiptTypography.Bold();aimNotes[2].fontSize=17;
                aimNotes[2].alignment=TextAnchor.MiddleRight;aimNotes[2].color=InkCyan;
            }

            // Same real controls and original hit areas; F1 and F2 stay visible and clickable,
            // but as two compact status cuttings, not an imaginary settings panel.
            shake.anchoredPosition=new Vector2(-36,-31);
            freeze.anchoredPosition=new Vector2(-36,-71);
            SettingsCut(shake,shakeLabel);
            SettingsCut(freeze,freezeLabel);
            RestyleButton(retry,InkOrange,30);
            RestyleButton(aim,InkPeach,27);
            RestyleButton(newLayout,InkPeach,26);
            depthResult.enabled=false;
            var resultWordPlate=Tag(stopped,-2,161,230,58,new Color32(46,45,129,255),InkDark,"Otisk dopadu");
            var resultMeterPlate=Tag(stopped,0,142,163,25,InkDark,InkRust,"Hloubka dopadu");
            inkResultWord=Label(resultWordPlate,"KONEC PÁDU",11,0,207,61,41,InkPaper);
            inkResultDepth=Label(resultMeterPlate,"",11,1,143,23,17,InkCyan);
            Display(inkResultWord,inkDisplay?41:28,InkPaper);inkResultDepth.font=ReceiptTypography.Bold();
            StripHudOutline(inkResultWord);StripHudOutline(inkResultDepth);

            var chargeCard=Tag(pickupPreview,0,2,264,55,InkPeach,InkDark,"Závaží / trasa");
            chargeCard.SetAsFirstSibling();
            PlaceText(pickupPreviewTitle,13,26,236,26);
            PlaceText(pickupPreviewNote,13,7,236,22);
            pickupPreviewTitle.color=pickupPreviewNote.color=InkDark;
            StripHudOutline(pickupPreviewTitle);StripHudOutline(pickupPreviewNote);
            var ticket=Panel(pickupPreview,TL,0,0,3,55);
            PaintInk(ticket,InkShapeKind.Flat,InkCyan);
            chargePaper.color=InkPeach;
            if(fastPanel)
            {
                fastBack.raycastTarget=false;
                fastTitle.fontSize=18;fastNote.fontSize=15;
                var chipTag=Panel(fastPanel,TL,0,0,4,58);
                PaintInk(chipTag,InkShapeKind.Flat,InkCyan);
                StripHudOutline(fastTitle);StripHudOutline(fastNote);
            }

            // One passive, reusable mesh in the peripheral sky. No camera movement,
            // no overlay on the tower centre, no change to simulation/other HUD.
            if(!reduced)
            {
                var dust=Panel(root,BL,0,0,0,0);
                dust.anchorMax=Vector2.one;dust.offsetMin=dust.offsetMax=Vector2.zero;
                dust.SetAsFirstSibling();
                inkBurst=PaintInk(dust,InkShapeKind.Burst,InkOrange,InkPink);
                inkBurstFade=dust.gameObject.AddComponent<CanvasGroup>();
                inkBurstFade.blocksRaycasts=false;inkBurstFade.interactable=false;
                dust.gameObject.SetActive(false);
            }
        }

        void InkGuideRows(int rows)
        {
            if(!inkRouteBack)return;
            float y=stripHeight-(upperGuide?65:54)-RowStep*rows-10;
            inkRouteBack.anchoredPosition=new Vector2(-12,y);
            inkRouteBack.sizeDelta=new Vector2(270,stripHeight+10-y);
        }

        void InkTick(Fall sim,bool shakeEnabled,double visualRest)
        {
            if(!InkPilot)return;
            bool landed=sim.State==Fall.Phase.Stopped;
            if(inkMode.text!=(landed?"VÝSLEDEK":"MÍŘENÍ"))inkMode.text=landed?"VÝSLEDEK":"MÍŘENÍ";
            if(inkLastMax!=sim.MaxDepth)
            {
                inkLastMax=sim.MaxDepth;
                inkMaxDepth.text=$"{sim.MaxDepth:0}\u00a0m";
            }
            if(landed)
            {
                string type=campaignResult?CampaignOpening.Material(sim):null;
                if(type!=null&&inkResultWord.text!=type)inkResultWord.text=type;
                if(inkLastDepth!=sim.Depth){inkLastDepth=sim.Depth;inkResultDepth.text=$"{sim.Depth:0.##}\u00a0m";}
            }
            if(!inkBurst)return;
            bool show=landed&&!inkReduced&&shakeEnabled&&visualRest>=0&&visualRest<.38;
            if(inkBurst.gameObject.activeSelf!=show)inkBurst.gameObject.SetActive(show);
            if(show)
            {
                float t=Mathf.Clamp01((float)visualRest/.38f);
                inkBurstFade.alpha=.76f*(1-t*t);
            }
        }

        void SettingsCut(RectTransform area,Text value)
        {
            // Keep the full original click area and its Centre() proof contract.
            value.rectTransform.sizeDelta=new Vector2(214,27);
            value.rectTransform.anchoredPosition=new Vector2(13,5);
            value.fontSize=16;
            value.color=InkDark;
            StripHudOutline(value);
            var slab=Tag(area,7,5,228,27,InkPeach,InkDark,"Stav volby");
            slab.SetAsFirstSibling();
        }

        void RestyleButton(RectTransform area,Color face,int size)
        {
            var labels=area.GetComponentsInChildren<Text>(true);
            area.GetComponent<Image>().color=Color.clear;
            var patch=Tag(area,0,0,area.sizeDelta.x,area.sizeDelta.y,face,InkDark,"Tištěné tlačítko");
            patch.SetAsFirstSibling();
            if(labels.Length>=1)
            {
                Display(labels[0],size,InkDark);StripHudOutline(labels[0]);
            }
            if(labels.Length>=2)
            {
                labels[1].fontSize=16;labels[1].font=ReceiptTypography.Bold();
                labels[1].color=InkDark;StripHudOutline(labels[1]);
            }
        }

        RectTransform Tag(RectTransform p,float x,float y,float width,float height,
            Color fill,Color shadow,string name,bool drop=true)
        {
            var r=Panel(p,BL,x,y,width,height);r.gameObject.name=name;
            PaintInk(r,drop?InkShapeKind.Plate:InkShapeKind.Flat,fill,shadow);
            return r;
        }

        static InkHudGraphic PaintInk(RectTransform r,InkShapeKind kind,Color color,Color dark=default)
        {
            var g=r.gameObject.AddComponent<InkHudGraphic>();
            g.style=kind;g.color=color;g.Ink=dark;
            g.raycastTarget=false;
            return g;
        }

        void AttachMark(RectTransform carrier,InkShapeKind kind,Color color,Color edge)
        {
            // A disabled stock Image does not share the CanvasRenderer that paints our mark.
            var layer=Panel(carrier,BL,0,0,0,0);
            layer.anchorMax=Vector2.one;layer.offsetMin=layer.offsetMax=Vector2.zero;
            PaintInk(layer,kind,color,edge);
        }

        static void PlaceText(Text label,float x,float y,float w,float h)
        {label.rectTransform.anchoredPosition=new Vector2(x,y);label.rectTransform.sizeDelta=new Vector2(w,h);}

        void Display(Text label,int size,Color tone)
        {
            if(inkDisplay){label.font=inkDisplay;label.fontStyle=FontStyle.Normal;}
            else label.fontStyle=FontStyle.Bold;
            label.fontSize=size;label.color=tone;
        }

        static void StripHudOutline(Text label)
        {
            foreach(var shade in label.GetComponents<Shadow>())shade.effectColor=Color.clear;
        }
    }

    internal static class InkFontAudit
    {
        internal static bool AllGlyphs(this char[] chars,Font f)
        {
            foreach(char glyph in chars)if(!f.HasCharacter(glyph))return false;
            return true;
        }
    }

    internal enum InkShapeKind { Plate, Flat, Washer, Hatch, Seam, Burst }
    internal sealed class InkHudGraphic : MaskableGraphic
    {
        internal InkShapeKind style;
        internal Color Ink;

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r=rectTransform.rect;
            if(r.width<=0||r.height<=0)return;
            Vector2 Pt(float x,float y)=>new(r.xMin+x*r.width,r.yMin+y*r.height);
            Vector2 Origin(float x,float y)=>new(r.xMin+x,r.yMin+y);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                int i=v.currentVertCount;
                v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);
                v.AddVert(c,tint,Vector2.zero);v.AddVert(d,tint,Vector2.zero);
                v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
            }
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color tint)
            {
                int i=v.currentVertCount;
                v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);v.AddVert(c,tint,Vector2.zero);
                v.AddTriangle(i,i+1,i+2);
            }
            void Dot(Vector2 center,float rx,float ry,Color tint)
            {
                int i=v.currentVertCount;
                v.AddVert(center,tint,Vector2.zero);
                const int N=20;
                for(int k=0;k<N;k++)
                {
                    float a=2*Mathf.PI*k/N;
                    v.AddVert(center+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry),tint,Vector2.zero);
                }
                for(int k=0;k<N;k++)v.AddTriangle(i,i+1+k,i+1+(k+1)%N);
            }

            if(style==InkShapeKind.Plate)
            {
                float w=r.width,h=r.height;
                float bevel=Mathf.Min(11,h*.24f);
                Quad(Origin(3,-3),Origin(w-bevel+3,-3),Origin(w+3,h-3),Origin(3,h-3),Ink);
                Quad(Origin(0,0),Origin(w-bevel,0),Origin(w,h),Origin(0,h),color);
            }
            else if(style==InkShapeKind.Flat)Quad(Pt(0,0),Pt(1,0),Pt(1,1),Pt(0,1),color);
            else if(style==InkShapeKind.Washer)
            {
                Quad(Pt(.02f,0),Pt(.86f,0),Pt(.99f,1),Pt(.12f,1),color);
                Quad(Pt(.12f,.09f),Pt(.79f,.09f),Pt(.89f,.92f),Pt(.23f,.92f),new Color32(255,166,107,255));
                Dot(Pt(.49f,.43f),r.width*.275f,r.height*.235f,new Color32(255,235,201,255));
                Dot(Pt(.49f,.43f),r.width*.215f,r.height*.187f,color);
                Quad(Pt(.31f,.8f),Pt(.7f,.8f),Pt(.72f,.84f),Pt(.32f,.84f),color);
            }
            else if(style==InkShapeKind.Seam)
            {
                // A splintered notch, different from the pickup's round diamond.
                Quad(Pt(.04f,.05f),Pt(.40f,.05f),Pt(.79f,.98f),Pt(.43f,.98f),color);
                Quad(Pt(.53f,.05f),Pt(.88f,.05f),Pt(.98f,.54f),Pt(.72f,.54f),color);
            }
            else if(style==InkShapeKind.Hatch)
            {
                Quad(Pt(0,0),Pt(1,0),Pt(1,1),Pt(0,1),Ink);
                for(int i=0;i<3;i++)
                {
                    float t=i*.26f;
                    Quad(Pt(t,.06f),Pt(t+.18f,.06f),Pt(t+.42f,.94f),Pt(t+.24f,.94f),color);
                }
            }
            else if(style==InkShapeKind.Burst)
            {
                // Lean in from the corners only; never under the washer or receipt.
                for(int i=0;i<16;i++)
                {
                    float t=i/15f,thick=i%5==0?.015f:.0038f;
                    float farY=.04f+t*.27f;
                    Tri(Pt(0,farY),Pt(.16f,.36f+t*.14f),Pt(0,farY+thick),i%3==0?Ink:color);
                    farY=.48f+t*.46f;
                    Tri(Pt(1,farY),Pt(.86f,.48f+t*.15f),Pt(1,farY+thick),i%4==0?Ink:color);
                }
            }
        }
    }
}

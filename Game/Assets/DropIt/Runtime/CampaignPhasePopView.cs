using System;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    // A small decorative print stamp and a margin accent. No raycast layer
    // or overlay on the centre of play, and no camera/solver state is changed.
    internal sealed class CampaignPhasePopView : IDisposable
    {
        static readonly Color32 Ink=new(32,23,48,255), Paper=new(255,235,204,255),
            Mint=new(172,223,202,255), Amber=new(255,197,110,255), Rose=new(249,161,151,255);
        readonly bool quiet;
        readonly Canvas canvas;
        readonly CanvasGroup opacity;
        readonly RectTransform badge;
        readonly CampaignPhasePopInk margin,slip;
        readonly CampaignStampCaption title;
        readonly Font display,regular;
        readonly CampaignPhasePopTiming cue=new();
        CampaignPhase last=CampaignPhase.Tower;

        public CampaignPhasePopView(Camera lens,bool reduced)
        {
            quiet=reduced;
            var root=new GameObject("DROP IT! · Otisk sestupu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;canvas.planeDistance=1.02f;canvas.sortingOrder=8;canvas.pixelPerfect=true;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1440,900);
            scaler.matchWidthOrHeight=.40f;
            var where=(RectTransform)root.transform;
            // Keep the text above the washer and its upcoming weak/brace row,
            // below F1/F2, in the right margin even at 4:3.
            badge=Part(where,"Jednořádkový otisk",new Vector2(CampaignStampFit.BadgeLeft,CampaignStampFit.BadgeBottom),
                new Vector2(CampaignStampFit.BadgeRight,CampaignStampFit.BadgeTop));
            opacity=badge.gameObject.AddComponent<CanvasGroup>();opacity.blocksRaycasts=false;opacity.interactable=false;
            slip=Part(badge,"Okrový papírový výsek",Vector2.zero,Vector2.one).gameObject.AddComponent<CampaignPhasePopInk>();
            slip.raycastTarget=false;
            var words=Part(badge,"Bangers · jmenovka",new Vector2(CampaignStampFit.Left,CampaignStampFit.Bottom),
                new Vector2(CampaignStampFit.Right,CampaignStampFit.Top));
            title=words.gameObject.AddComponent<CampaignStampCaption>();title.raycastTarget=false;
            title.color=Ink;title.alignment=TextAnchor.MiddleCenter;title.alignByGeometry=true;
            title.resizeTextForBestFit=false;title.supportRichText=false;
            title.horizontalOverflow=HorizontalWrapMode.Overflow;title.verticalOverflow=VerticalWrapMode.Overflow;
            display=Resources.Load<Font>("DropIt/InkHud/Bangers-Regular");
            regular=ReceiptTypography.Bold();
            var ticks=Part(where,"Hrana papíru",new Vector2(.982f,.693f),new Vector2(.998f,.856f));
            margin=ticks.gameObject.AddComponent<CampaignPhasePopInk>();margin.Margin=true;
            margin.raycastTarget=false;canvas.enabled=false;
        }

        static RectTransform Part(RectTransform parent,string name,Vector2 low,Vector2 high)
        {
            var o=new GameObject(name,typeof(RectTransform));
            var r=(RectTransform)o.transform;r.SetParent(parent,false);
            r.anchorMin=low;r.anchorMax=high;r.offsetMin=r.offsetMax=Vector2.zero;
            return r;
        }

        static Color32 Tint(CampaignPhase phase)=>phase==CampaignPhase.Cavern?Mint:
            phase==CampaignPhase.Mantle?Rose:phase==CampaignPhase.Core?Amber:Paper;

        public void Draw(CampaignPlan plan,Fall.Phase state,double bottom,double time,bool coreCeilingOpen)
        {
            if(!cue.Observe(plan,state,bottom,time,coreCeilingOpen,out var phase,out float age))
            {
                canvas.enabled=false;
                return;
            }
            if(last!=phase)
            {
                last=phase;
                title.Show(CampaignBackdropMotion.Stamp(phase),display,regular);
                slip.color=Tint(phase);
            }
            title.Fit();
            var (alpha,slide,pulse)=CampaignPhasePopTiming.Look(age,quiet);
            opacity.alpha=alpha;
            badge.anchoredPosition=new Vector2(10*slide,0);
            var color=Tint(phase);color.a=(byte)Mathf.RoundToInt(pulse*255);
            margin.color=color;
            canvas.enabled=true;
        }

        public void Reset(){cue.Reset();canvas.enabled=false;}
        public void Dispose(){if(canvas)Object.Destroy(canvas.gameObject);}
    }

    // Measure the actual face at a fixed atlas point size once per caption,
    // independent of the current canvas DPI or the previous text generator.
    // A camera-sized render target can relayout after Draw(), so refit there
    // too. The anchors, pulse and paper dimensions never change.
    internal sealed class CampaignStampCaption : Text
    {
        const int Probe=64;
        float widthEm,heightEm;
        public void Show(string value,Font display,Font fallback)
        {
            var face=display;
            if(face)
                foreach(char c in value)if(c!=' '&&!face.HasCharacter(c)){face=null;break;}
            if(!face)face=fallback;
            (widthEm,heightEm)=Measure(face,value,face==display);
            font=face;text=value;
            Fit();
        }

        static (float width,float height) Measure(Font face,string value,bool bangers)
        {
            var broad=(value.Length*.72f+.18f,1.18f);
            if(!face||!face.dynamic)return broad;
            face.RequestCharactersInTexture(value,Probe,FontStyle.Normal);
            int pen=0,left=0,right=0,low=0,high=0;
            foreach(char c in value)
            {
                bool measured=face.GetCharacterInfo(c,out var g,Probe,FontStyle.Normal);
                if(c==' ')
                {
                    // A dynamic atlas can skip blank glyph quads. This is
                    // normal; do not measure an entire word gap as another letter.
                    pen+=measured&&g.advance>0?g.advance:(bangers?16:40);
                    continue;
                }
                if(!measured)return broad;
                left=Math.Min(left,pen+g.minX);right=Math.Max(right,pen+g.maxX);
                low=Math.Min(low,g.minY);high=Math.Max(high,g.maxY);
                pen+=g.advance;
            }
            return right>left&&high>low?((Math.Max(pen,right)-left)/(float)Probe,(high-low)/(float)Probe):broad;
        }

        public void Fit()
        {
            if(!font||text.Length==0)return;
            var box=rectTransform.rect.size;
            int candidate=CampaignStampFit.Size(box.x,box.y,pixelsPerUnit,widthEm,heightEm,text.Length);
            if(candidate>0&&candidate!=fontSize)fontSize=candidate;
        }
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Fit();
        }
    }

    internal sealed class CampaignPhasePopInk : MaskableGraphic
    {
        public bool Margin;
        static readonly Color32 Stroke=new(32,23,48,255);
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            if(color.a<=0)return;
            var r=GetPixelAdjustedRect();
            if(Margin)
            {
                Quad(m,r,color,.06f,.18f,.76f,.30f,.98f,.56f,.32f,.48f);
                Quad(m,r,color,.12f,.58f,.72f,.64f,.89f,.93f,.36f,.81f);
                return;
            }
            Quad(m,r,Stroke,0,.03f,.94f,0,1,.88f,.055f,.99f);
            Quad(m,r,color,.020f,.123f,.925f,.089f,.980f,.805f,.072f,.903f);
        }
        static void Quad(VertexHelper m,Rect r,Color32 paint,float ax,float ay,float bx,float by,float cx,float cy,float dx,float dy)
        {
            int p=m.currentVertCount;
            void V(float x,float y)=>m.AddVert(new Vector3(r.xMin+x*r.width,r.yMin+y*r.height),paint,Vector2.zero);
            V(ax,ay);V(bx,by);V(cx,cy);V(dx,dy);
            m.AddTriangle(p,p+1,p+2);m.AddTriangle(p,p+2,p+3);
        }
    }
}

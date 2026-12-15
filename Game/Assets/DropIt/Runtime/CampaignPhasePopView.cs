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
        readonly Text title;
        readonly Font display,regular;
        readonly CampaignPhasePopTiming cue=new();
        CampaignPhase last=CampaignPhase.Tower;
        Vector2 lastTextSize;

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
            badge=Part(where,"Jednořádkový otisk",new Vector2(.770f,.735f),new Vector2(.974f,.809f));
            opacity=badge.gameObject.AddComponent<CanvasGroup>();opacity.blocksRaycasts=false;opacity.interactable=false;
            slip=Part(badge,"Okrový papírový výsek",Vector2.zero,Vector2.one).gameObject.AddComponent<CampaignPhasePopInk>();
            slip.raycastTarget=false;
            var words=Part(badge,"Bangers · jmenovka",new Vector2(.074f,.09f),new Vector2(.926f,.94f));
            title=words.gameObject.AddComponent<Text>();title.raycastTarget=false;
            title.color=Ink;title.alignment=TextAnchor.MiddleCenter;title.resizeTextForBestFit=false;
            title.supportRichText=false;title.horizontalOverflow=HorizontalWrapMode.Overflow;
            title.verticalOverflow=VerticalWrapMode.Truncate;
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
                title.text=CampaignBackdropMotion.Stamp(phase);
                bool hasGlyphs=display;
                if(hasGlyphs)
                    foreach(char c in title.text)if(c!=' '&&!display.HasCharacter(c)){hasGlyphs=false;break;}
                title.font=hasGlyphs?display:regular;
                lastTextSize=Vector2.zero;
                slip.color=Tint(phase);
            }
            var layout=title.rectTransform.rect.size;
            if(layout.x>4&&layout.y>4&&layout!=lastTextSize)
            {
                lastTextSize=layout;
                var probe=title.GetGenerationSettings(new Vector2(1024,256));
                probe.fontSize=42;
                float px=title.cachedTextGeneratorForLayout.GetPreferredWidth(title.text,probe);
                float width=px/Mathf.Max(.01f,title.pixelsPerUnit);
                int byWidth=Mathf.FloorToInt(42*(layout.x-4)/Mathf.Max(1,width));
                int byHeight=Mathf.FloorToInt(layout.y*.65f);
                title.fontSize=Mathf.Clamp(Mathf.Min(byWidth,byHeight),12,45);
            }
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

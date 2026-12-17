using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Project the same plane as the slab top, following the two exposed
    // corners of the diorama. No line through the room, raycaster or collider.
    internal sealed class DepthMark
    {
        const string Key="dropit.depth.mm.v1";
        readonly Camera lens;
        readonly bool proof,disabled;
        readonly RectTransform root,left,right;
        readonly CanvasGroup line,message;
        readonly Text label,toast;
        static readonly Color32 Paper=new Color32(255,244,220,255);
        DepthRecord record;
        public double BestMetres=>record.BestMm*.001;
        public double PreviousMetres=>record.PreviousMm*.001;
        public bool Breaking=>record.Breaking;
        public bool MarkerVisible=>!disabled && line.alpha>.01f;
        public bool ToastVisible=>!disabled && message.alpha>.01f;

        public DepthMark(Camera lens,bool proof,bool disabled,TowerSkyBackdrop skyline=null)
        {
            this.lens=lens;
            this.proof=proof;
            this.disabled=disabled;
            bool temporary=proof||Application.isEditor||Application.isBatchMode||Debug.isDebugBuild;
            record=temporary ? new DepthRecord(disabled) :
                new DepthRecord(disabled,()=>PlayerPrefs.GetInt(Key,0),Save);
            if(disabled)return;

            var go=new GameObject("Depth mark",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            root=(RectTransform)go.transform;
            var canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=2;
            canvas.pixelPerfect=true;
            var scale=go.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1440,900);
            scale.matchWidthOrHeight=.4f;
            var marks=Rect(root,"Personal best");
            line=marks.gameObject.AddComponent<CanvasGroup>();
            left=Tick(marks,true,skyline);
            right=Tick(marks,false,skyline);
            label=Caption(marks,18);
            toast=Caption(root,20);
            toast.text="Tohle bude nový rekord!";
            toast.fontStyle=FontStyle.BoldAndItalic;
            skyline?.Protect(label);
            skyline?.Protect(toast);
            message=toast.gameObject.AddComponent<CanvasGroup>();
            Cancel();
        }
        static void Save(int mm)
        {
            try { PlayerPrefs.SetInt(Key,mm); PlayerPrefs.Save(); }
            catch(PlayerPrefsException) { Debug.LogWarning("Depth record is only available for this session."); }
        }
        static RectTransform Rect(RectTransform parent,string name)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;
            r.sizeDelta=Vector2.zero;
            return r;
        }
        static RectTransform Tick(RectTransform parent,bool fromLeft,TowerSkyBackdrop skyline)
        {
            var r=Rect(parent,"Tick");
            r.pivot=new Vector2(fromLeft?1:0,.5f);
            var stripe=r.gameObject.AddComponent<Image>();
            stripe.color=Paper;
            stripe.raycastTarget=false;
            skyline?.Protect(stripe,thin:true);
            return r;
        }
        static Text Caption(RectTransform parent,int size)
        {
            var r=Rect(parent,"Caption");
            r.pivot=new Vector2(0,.5f);
            var text=r.gameObject.AddComponent<Text>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=size;
            text.fontStyle=FontStyle.Bold;
            text.alignment=TextAnchor.MiddleLeft;
            text.color=Paper;
            text.raycastTarget=false;
            return text;
        }

        public void ClearProof()
        {
            if(!proof||disabled)return;
            record=new DepthRecord();
            Cancel();
        }
        public void Cancel()
        {
            record.Cancel();
            if(!disabled)line.alpha=message.alpha=0;
        }
        public void Begin()
        {
            record.Begin();
            if(record.PreviousMm!=0)label.text=$"Rekord {PreviousMetres:0.##}\u00a0m";
        }
        public void Show(Fall sim,double dt)
        {
            if(disabled||sim.State==Fall.Phase.Aiming)return;
            bool stopped=sim.State==Fall.Phase.Stopped;
            if(stopped && (sim.StopFloor<0 || sim.Count==0 || sim.Events[sim.Count-1].Open))
            {
                Cancel();
                return;
            }
            double depth=sim.Depth;
            record.Sample(depth,stopped,dt);
            message.alpha=(float)record.ToastAlpha;
            line.alpha=PreviousMetres>sim.MaxDepth+1e-6?0:(float)record.LineAlpha*Mathf.Clamp01((float)(depth-PreviousMetres+9));
            if(!MarkerVisible&&!ToastVisible)return;

            var size=root.rect.size;
            float y=(float)Fall.BottomAt(PreviousMetres);
            var a=lens.WorldToViewportPoint(new Vector3(-6.10f,y,-1.45f));
            var b=lens.WorldToViewportPoint(new Vector3(6.10f,y,2.95f));
            float lx=a.x*size.x-8,rx=b.x*size.x+8,ry=b.y*size.y;
            float gutter=Mathf.Min(lx,size.x-rx)-8;
            // Keep the text in the margin. A square window has room for two
            // short stacked lines; a very narrow crop gets edge ticks only.
            float length=Mathf.Clamp(gutter*.14f,8,36);
            left.sizeDelta=right.sizeDelta=new Vector2(length,3);
            left.anchoredPosition=new Vector2(Mathf.Max(length,lx),a.y*size.y);
            right.anchoredPosition=new Vector2(Mathf.Min(size.x-length,rx),ry);
            bool compact=gutter<150;
            label.enabled=gutter>=50;
            label.fontSize=gutter<75?14:18;
            float offset=compact?0:length+8;
            label.rectTransform.sizeDelta=new Vector2(Mathf.Max(0,gutter-offset),52);
            label.rectTransform.anchoredPosition=new Vector2(rx+offset,compact?ry+29:ry);
            line.alpha*=Mathf.Clamp01((ry-26)/18);
            // Do not chase the old record out of frame. Keep the one-shot
            // announcement steady while the camera settles on the next floor.
            float width=Mathf.Clamp((size.x-size.y)*.5f-22,56,275);
            float x=Mathf.Min(size.x-width-12,(size.x+size.y)*.5f+8);
            toast.fontSize=width<110?15:20;
            toast.rectTransform.sizeDelta=new Vector2(width,96);
            toast.rectTransform.anchoredPosition=new Vector2(x,size.y*.40f);
        }
    }
}

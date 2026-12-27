using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Cinematic observes a verified terminal sweep. It can show or skip the
    // cutscene only; it cannot end, re-score, re-seed or otherwise affect a run.
    internal sealed class CampaignEnding : IDisposable
    {
        static readonly CultureInfo Czech=CultureInfo.GetCultureInfo("cs-CZ");
        static readonly Color32 Ink=new(32,23,48,255), Cream=new(255,235,204,255),
            Sulphur=new(255,207,118,255), Mint=new(178,224,205,255);
        readonly Camera lens;
        readonly CampaignEndingTiming timing;
        readonly Canvas canvas;
        readonly CampaignEndingInk card;
        readonly RectTransform surface, live, win, button, pill, sound, eye, detail, orbitCaption, flightArt;
        readonly CanvasGroup liveOpacity, winOpacity;
        readonly Text meta, sub, buttonText, skip, impact, orbitWords;
        readonly RawImage washerInk;
        readonly Image buttonStock;
        readonly Outline focusMark;
        Vector3 washer, oldPosition;
        float oldSize;
        bool wide, laidOut, cameraSaved;
        internal bool Blocking=>timing.Blocking;
        internal EndingPhase Phase=>timing.Phase;
        internal bool WasSkipped=>timing.WasSkipped;
        internal EndingFrame Frame=>timing.Frame;
        internal bool Visible=>canvas&&canvas.enabled;
        internal bool ButtonInteractive=>timing.Ready;
        internal bool HasOrbitalAtlas=>card.HasOrbitalAtlas;

        internal CampaignEnding(Camera camera,bool reducedMotion)
        {
            lens=camera;
            timing=new CampaignEndingTiming(reducedMotion);
            var go=new GameObject("DROP IT! · Výprava do jádra",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            var root=surface=(RectTransform)go.transform;
            canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens; canvas.planeDistance=1.02f; canvas.sortingOrder=18;
            canvas.pixelPerfect=true;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1440,900);scaler.matchWidthOrHeight=.40f;

            card=Stretch(root,"Dělený komiks a řez planetou").gameObject.AddComponent<CampaignEndingInk>();
            card.raycastTarget=false;
            // Same original rendered product art as the existing Dílna; the
            // mesh visible at contact is the actual game actor, not this plate.
            flightArt=Patch(root,"Komiksová pračka po vystřelení");
            washerInk=flightArt.gameObject.AddComponent<RawImage>();
            washerInk.texture=Resources.Load<Texture2D>("DropIt/Workshop-Washer");
            washerInk.raycastTarget=false; flightArt.gameObject.SetActive(false);
            var headline=Resources.Load<Font>("DropIt/InkHud/Bangers-Regular");
            Font regular=ReceiptTypography.Regular(), mono=ReceiptTypography.Bold();
            live=Stretch(root,"Skutečný dopad a orbita");liveOpacity=Group(live);
            orbitCaption=Patch(live,"Krátký orientační titulek");
            orbitWords=Caption(orbitCaption,"",mono,Cream,24,14,TextAnchor.MiddleLeft);
            eye=Patch(live,"Skutečná hloubka");
            meta=Caption(eye,"",mono,Cream,25,14,TextAnchor.MiddleLeft);
            sound=Patch(live,"Nárazová sazba");
            impact=Caption(sound,"KŘACH!",headline?headline:mono,Sulphur,185,44,TextAnchor.MiddleCenter);
            impact.rectTransform.localRotation=Quaternion.Euler(0,0,7f);
            var strike=impact.gameObject.AddComponent<Outline>();strike.effectColor=Ink;
            strike.effectDistance=new Vector2(3.5f,-3.5f);

            win=Stretch(root,"Konečný výsledek");winOpacity=Group(win);
            detail=Patch(win,"Čitelné rozhodnutí");
            var label=Caption(detail,"VYHRÁNO!",headline?headline:mono,Cream,122,34,TextAnchor.MiddleLeft);
            label.rectTransform.localRotation=Quaternion.Euler(0,0,2.4f);
            var pop=label.gameObject.AddComponent<Shadow>();pop.effectColor=new Color32(131,61,83,255);
            pop.effectDistance=new Vector2(4.5f,-4f);
            sub=Caption(Patch(win,"Ověřený výsledek"),"",regular,Mint,25,15,TextAnchor.MiddleLeft);
            button=Patch(win,"Pokračuj na skutečný protokol");
            buttonStock=Stretch(button,"Potvrzovací papír").gameObject.AddComponent<Image>();
            buttonStock.raycastTarget=false;buttonStock.color=Cream;
            focusMark=buttonStock.gameObject.AddComponent<Outline>();focusMark.effectColor=Sulphur;
            focusMark.effectDistance=new Vector2(2.5f,-2.5f);
            buttonText=Caption(button,"Výsledek pádu  [Enter]",mono,Ink,24,14,TextAnchor.MiddleCenter);
            buttonText.rectTransform.offsetMin=new Vector2(14,3);buttonText.rectTransform.offsetMax=new Vector2(-14,-3);
            pill=Patch(live,"Přeskoč jen animaci");
            var skipStock=Stretch(pill,"Kontrastní podklad").gameObject.AddComponent<Image>();
            skipStock.color=Ink;skipStock.raycastTarget=false;
            skip=Caption(pill,"Přeskočit  [Esc]",mono,Cream,22,14,TextAnchor.MiddleCenter);
            skip.rectTransform.offsetMin=new Vector2(10,2);skip.rectTransform.offsetMax=new Vector2(-10,-2);
            canvas.enabled=false;
        }

        internal bool Kick(in CampaignCoreHit hit,Vector3 washerFocus)
        {
            if(!lens||!canvas||!double.IsFinite(hit.DepthMetres)||hit.DepthMetres<=0||
                !Finite(washerFocus)||!timing.Begin())return false;
            washer=washerFocus;
            oldPosition=lens.transform.position;oldSize=lens.orthographicSize;
            cameraSaved=!timing.Quiet&&lens.orthographic;
            string metres=hit.DepthMetres.ToString("0.#",Czech)+" m";
            meta.text="KONTAKT S JÁDREM\n"+metres+" POD STARTEM";
            sub.text=hit.DebugOrProof?"TESTOVACÍ PRŮCHOD  ·  "+metres:metres+" pod startem  ·  Planeta v kusech.";
            card.LoadOrbitalArt(); // never loads the atlas before a verified CoreHit
            canvas.enabled=true;
            Present(timing.Frame);
            return true;
        }
        internal bool Pump(double seconds,bool focused)
        {
            bool pressed=Input.GetKeyDown(KeyCode.Mouse0);
            bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||
                Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.JoystickButton0);
            bool esc=Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.JoystickButton1);
            bool mouseConfirm=pressed&&timing.Phase==EndingPhase.Victory&&
                RectTransformUtility.RectangleContainsScreenPoint(button,Input.mousePosition,lens);
            bool mouseSkip=pressed&&timing.Phase==EndingPhase.Approach&&
                RectTransformUtility.RectangleContainsScreenPoint(pill,Input.mousePosition,lens);
            return Drive(seconds,focused,Input.anyKey||Input.GetMouseButton(0)||Input.GetKey(KeyCode.JoystickButton0)||
                Input.GetKey(KeyCode.JoystickButton1),enter||mouseConfirm,esc||mouseSkip);
        }
        internal bool Drive(double seconds,bool focused,bool held,bool confirm=false,bool skip=false)
        {
            bool consumed=timing.Advance(seconds,focused,held,confirm,skip);
            if(!consumed)return false;
            if(timing.Phase==EndingPhase.Done)
            {
                RestoreCamera();canvas.enabled=false;
            }
            else Present(timing.Frame);
            return true;
        }
        internal void LoseFocus()=>timing.LoseFocus();
        internal void Reset(){RestoreCamera();timing.Reset();if(canvas)canvas.enabled=false;}
        internal Vector2 ButtonCentre=>RectTransformUtility.WorldToScreenPoint(lens,button.position);
        internal Vector2 SkipCentre=>RectTransformUtility.WorldToScreenPoint(lens,pill.position);

        void Present(EndingFrame frame)
        {
            float aspect=lens.targetTexture?(float)lens.targetTexture.width/lens.targetTexture.height:lens.aspect;
            aspect=(float)CampaignEndingTiming.SafeAspect(aspect);
            Layout(aspect>=1.28f);
            if(cameraSaved&&frame.Curtain<.999)
            {
                float size=(float)CampaignEndingTiming.CloseSize(aspect);
                var t=lens.transform;
                var centre=washer+(float)(1-2*CampaignEndingTiming.FocusX(aspect))*size*aspect*t.right+
                    (float)(1-2*CampaignEndingTiming.FocusY(aspect))*size*t.up;
                float distance=Vector3.Dot(washer-oldPosition,t.forward);
                distance=Mathf.Max(lens.nearClipPlane+.6f,distance);
                t.position=Vector3.Lerp(oldPosition,centre-t.forward*distance,(float)frame.Focus);
                lens.orthographicSize=Mathf.Lerp(oldSize,size,(float)frame.Focus);
            }
            else if(frame.Curtain>=.999)RestoreCamera(); // the closed panel masks the exact cut back
            var placement=CampaignEndingTiming.Compose(in frame,aspect);
            bool washerTexture=washerInk.texture;
            card.Frame(frame,placement,wide,timing.Quiet,!washerTexture);
            bool flying=frame.Planet>.01&&frame.Curtain>=.999;
            flightArt.gameObject.SetActive(flying&&washerTexture);
            if(flying&&washerTexture)
            {
                var anchor=new Vector2((float)placement.WasherX,(float)placement.WasherY);
                flightArt.anchorMin=flightArt.anchorMax=anchor;
                flightArt.anchoredPosition=Vector2.zero;
                float height=surface.rect.height;
                if(height<=0)height=Screen.height/Mathf.Max(.25f,canvas.scaleFactor);
                flightArt.sizeDelta=Vector2.one*height*(float)placement.WasherSize;
                flightArt.localRotation=Quaternion.Euler(0,0,timing.Quiet?13:(float)placement.Spin);
                washerInk.color=new Color32(255,255,255,(byte)Mathf.RoundToInt((float)frame.Planet*255));
            }
            bool running=timing.Phase==EndingPhase.Approach;
            live.gameObject.SetActive(running);
            liveOpacity.alpha=running?1:0;
            impact.color=new Color32(255,207,118,(byte)Mathf.RoundToInt((float)frame.Impact*255));
            impact.enabled=running&&frame.Impact>.015;
            meta.color=new Color32(255,235,204,(byte)Mathf.RoundToInt(255f*(1-(float)frame.Curtain)));
            string cue=frame.Beat switch
            {
                EndingBeat.Eject=>"ZPÁTKY NA POVRCH",
                EndingBeat.OrbitHold=>"PRAČKA VE VESMÍRU",
                EndingBeat.Detonation=>"ROZPAD PLANETY",
                _=>""
            };
            if(orbitWords.text!=cue)orbitWords.text=cue;
            orbitWords.enabled=running&&cue.Length!=0;
            orbitWords.color=new Color32(255,235,204,(byte)Mathf.RoundToInt((float)frame.Planet*255));
            buttonText.text=timing.Phase==EndingPhase.Release?"Pusť tlačítko":"Výsledek pádu  [Enter]";
            win.gameObject.SetActive(frame.Copy>.005);
            winOpacity.alpha=(float)frame.Copy;
            bool hover=timing.Ready&&RectTransformUtility.RectangleContainsScreenPoint(button,Input.mousePosition,lens);
            buttonStock.color=hover?Sulphur:Cream;
            focusMark.enabled=timing.Ready;
            skip.enabled=running;
        }
        void Layout(bool landscape)
        {
            if(laidOut&&wide==landscape)return;
            laidOut=true;wide=landscape;
            if(wide)
            {
                Box(eye,.065f,.767f,.33f,.116f);
                Box(orbitCaption,.075f,.849f,.40f,.061f);
                Box(sound,.11f,.305f,.47f,.295f);
                Box(detail,.071f,.39f,.48f,.253f);
                Box((RectTransform)sub.transform.parent,.075f,.273f,.455f,.092f);
                Box(button,.073f,.173f,.292f,.073f);
                Box(pill,.769f,.055f,.179f,.058f);
            }
            else
            {
                Box(eye,.072f,.814f,.68f,.116f);
                Box(orbitCaption,.089f,.882f,.52f,.063f);
                Box(sound,.085f,.303f,.78f,.219f);
                Box(detail,.078f,.238f,.85f,.142f);
                Box((RectTransform)sub.transform.parent,.091f,.154f,.79f,.077f);
                Box(button,.131f,.065f,.738f,.074f);
                Box(pill,.555f,.062f,.37f,.066f);
            }
            detail.GetComponentInChildren<Text>(true).alignment=wide?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            sub.alignment=wide?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
        }
        void RestoreCamera()
        {
            if(!cameraSaved)return;
            cameraSaved=false;
            if(lens){lens.transform.position=oldPosition;lens.orthographicSize=oldSize;}
        }
        public void Dispose(){Reset();if(canvas)Object.Destroy(canvas.gameObject);}
        static bool Finite(Vector3 v)=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z);
        static RectTransform Patch(RectTransform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.pivot=new Vector2(.5f,.5f);return r;
        }
        static RectTransform Stretch(RectTransform parent,string name)
        {
            var r=Patch(parent,name);Box(r,0,0,1,1);return r;
        }
        static CanvasGroup Group(RectTransform r)
        {
            var group=r.gameObject.AddComponent<CanvasGroup>();group.interactable=group.blocksRaycasts=false;return group;
        }
        static void Box(RectTransform r,float l,float b,float w,float h)
        {
            r.anchorMin=new Vector2(l,b);r.anchorMax=new Vector2(l+w,b+h);r.offsetMin=r.offsetMax=Vector2.zero;
        }
        static Text Caption(RectTransform parent,string value,Font face,Color tint,int max,int min,TextAnchor align)
        {
            var t=Stretch(parent,"Text").gameObject.AddComponent<Text>();
            t.text=value;t.color=tint;t.font=face;t.fontSize=max;t.alignment=align;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=min;t.resizeTextMaxSize=max;
            return t;
        }
    }
}

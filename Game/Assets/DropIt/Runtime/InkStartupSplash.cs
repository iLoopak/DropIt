using System;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal sealed class InkStartupSplash : IDisposable
    {
        static readonly Color32 Ink=new(29,22,47,255), Cream=new(255,239,213,255),
            Cyan=new(160,232,224,255);
        readonly Camera lens;
        readonly Miniature scene;
        readonly Miniature.SplashMount home;
        readonly StartupSplashTiming timing;
        readonly Canvas canvas;
        readonly RectTransform surface,heading,folio,prompt,release;
        readonly SplashInkStock stock,buttonStock;
        readonly CanvasGroup folioOpacity,releaseOpacity;
        readonly Image veil;
        readonly Text title,eye,word,releaseWord;
        bool narrow,laidOut;
        bool mounted=true;
        public bool Blocking=>timing.Blocking;
        internal bool PreludePlateVisible=>timing.Phase is SplashPhase.Ready or SplashPhase.NeedNeutral;

        internal InkStartupSplash(Camera lens,Miniature scene,bool reducedMotion)
        {
            this.lens=lens;this.scene=scene;
            home=scene.ReadSplashMount();
            timing=new StartupSplashTiming(reducedMotion);

            var go=new GameObject("DROP IT! · Úvodní obraz",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            surface=(RectTransform)go.transform;
            canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=1.1f;
            canvas.sortingOrder=14;
            canvas.pixelPerfect=true;
            var scaler=go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1440,900);
            scaler.matchWidthOrHeight=.40f;

            folio=Stretch(surface,"Úvodní raznice");
            folioOpacity=folio.gameObject.AddComponent<CanvasGroup>();
            folioOpacity.blocksRaycasts=folioOpacity.interactable=false;
            stock=Stretch(folio,"Papír oříznutý okolo skutečného stroje").gameObject.AddComponent<SplashInkStock>();
            stock.raycastTarget=false;

            heading=Patch(folio,"Titul");
            var font=Resources.Load<Font>("DropIt/InkHud/Bangers-Regular");
            title=Caption(heading,"DROP IT!",font?font:ReceiptTypography.Bold(),Cream,140,
                font?FontStyle.Normal:FontStyle.BoldAndItalic,TextAnchor.MiddleLeft);
            var titleInk=title.gameObject.AddComponent<Outline>();
            titleInk.effectColor=Ink;titleInk.effectDistance=new Vector2(3.2f,-3.2f);
            var deepShadow=title.gameObject.AddComponent<Shadow>();
            deepShadow.effectColor=new Color32(130,56,70,255);deepShadow.effectDistance=new Vector2(8,-7);
            title.resizeTextForBestFit=true;title.resizeTextMinSize=34;title.resizeTextMaxSize=140;

            var kicker=Patch(folio,"Zkušební list");
            eye=Caption(kicker,"NÁRAZOVÁ ZKOUŠKA  /  01",ReceiptTypography.Bold(),Cream,22,FontStyle.Normal,TextAnchor.MiddleLeft);
            eye.resizeTextForBestFit=true;eye.resizeTextMinSize=13;eye.resizeTextMaxSize=22;

            prompt=Patch(folio,"Pokyn ke spuštění");
            buttonStock=Stretch(prompt,"Papírový pokyn · bez falešného click area").gameObject.AddComponent<SplashInkStock>();
            buttonStock.Button=true;
            buttonStock.raycastTarget=false;
            word=Caption(prompt,"Stiskni libovolné tlačítko",ReceiptTypography.Bold(),Ink,26,FontStyle.Normal);
            word.resizeTextForBestFit=true;word.resizeTextMinSize=15;word.resizeTextMaxSize=26;
            word.rectTransform.offsetMin=new Vector2(21,3);word.rectTransform.offsetMax=new Vector2(-24,-3);

            // If somebody holds Space/Mouse while the hoist ends, the actual
            // roof is already visible. The same key still cannot drop the washer.
            release=Patch(surface,"Uvolni potvrzení");
            releaseOpacity=release.gameObject.AddComponent<CanvasGroup>();
            releaseOpacity.blocksRaycasts=releaseOpacity.interactable=false;
            var releasePlate=Stretch(release,"Závorka").gameObject.AddComponent<Image>();
            releasePlate.raycastTarget=false;releasePlate.color=Ink;
            releaseWord=Caption(release,"Pusť tlačítko",ReceiptTypography.Bold(),Cyan,23,FontStyle.Normal);
            releaseWord.resizeTextForBestFit=true;releaseWord.resizeTextMinSize=13;releaseWord.resizeTextMaxSize=23;
            release.gameObject.SetActive(false);

            veil=Stretch(surface,"Tichý předěl při omezeném pohybu").gameObject.AddComponent<Image>();
            veil.color=new Color32(27,22,43,0);
            veil.raycastTarget=false;veil.enabled=false;
            // Do not wait for a later Setup frame: the real scene is already
            // posed over the roof by the usual ResetView; no duplicate model.
            Present(timing.Frame);
        }

        static RectTransform Patch(RectTransform parent,string name)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.pivot=new Vector2(.5f,.5f);
            return r;
        }

        static RectTransform Stretch(RectTransform parent,string name)
        {
            var r=Patch(parent,name);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            return r;
        }

        static Text Caption(RectTransform parent,string value,Font font,Color color,int size,
            FontStyle style,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var r=Stretch(parent,"Sazba");
            var t=r.gameObject.AddComponent<Text>();
            t.raycastTarget=false;t.font=font;t.fontSize=size;t.fontStyle=style;t.color=color;t.alignment=align;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.text=value;
            return t;
        }

        static void Anchors(RectTransform r,float l,float b,float w,float h)
        {
            r.anchorMin=new Vector2(l,b);r.anchorMax=new Vector2(l+w,b+h);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        void Layout(double aspect)
        {
            bool vertical=aspect<1.18;
            if(laidOut&&narrow==vertical)return;
            narrow=vertical;laidOut=true;
            stock.Vertical=narrow;
            stock.SetVerticesDirty();
            var kicker=(RectTransform)eye.transform.parent;
            if(narrow)
            {
                Anchors(kicker,.099f,.328f,.80f,.05f);
                Anchors(heading,.095f,.177f,.83f,.14f);
                Anchors(prompt,.091f,.081f,.818f,.078f);
                Anchors(release,.27f,.10f,.46f,.069f);
                heading.localRotation=Quaternion.Euler(0,0,1.3f);
            }
            else
            {
                Anchors(kicker,.065f,.698f,.395f,.057f);
                Anchors(heading,.056f,.425f,.438f,.259f);
                Anchors(prompt,.061f,.267f,.386f,.076f);
                Anchors(release,.35f,.112f,.30f,.065f);
                heading.localRotation=Quaternion.Euler(0,0,3.4f);
            }
            title.alignment=narrow?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            eye.alignment=narrow?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        }

        internal bool Pump(double seconds,bool focused)
        {
            // Any real key or mouse press. Poll aggregate legacy joystick
            // buttons explicitly as well; analog drift is never a press.
            bool pressed=Input.anyKeyDown, held=Input.anyKey;
            for(int i=0;i<20&&(!pressed||!held);i++)
            {
                var key=(KeyCode)((int)KeyCode.JoystickButton0+i);
                pressed|=Input.GetKeyDown(key);held|=Input.GetKey(key);
            }
            bool skip=timing.Phase==SplashPhase.Reveal&&Input.GetKeyDown(KeyCode.Escape);
            return Drive(seconds,focused,pressed,held,skip);
        }

        internal bool Drive(double seconds,bool focused,bool pressed,bool held,bool skip=false)
        {
            bool trapped=timing.Advance(seconds,focused,pressed,held,skip);
            if(trapped)Present(timing.Frame,held||pressed);
            return trapped;
        }
        internal void LoseFocus()=>timing.Advance(0,false,false,false);

        void Present(SplashFrame frame,bool inputStillDown=false)
        {
            if(!canvas||!lens)return;
            double aspect=lens.targetTexture?(double)lens.targetTexture.width/lens.targetTexture.height:lens.aspect;
            if(!double.IsFinite(aspect))aspect=1.6;
            Layout(aspect);
            if(timing.Phase is SplashPhase.Reveal or SplashPhase.Ready or SplashPhase.NeedNeutral)
            {
                scene.PoseSplashMount(home,frame,aspect);
            }
            else if(mounted)
            {
                mounted=false;scene.RestoreSplashMount();
            }

            // Preserve a subdued static credit for the full initial card;
            // no stage flashes, shakes, score or timer are hidden below it.
            folioOpacity.alpha=(float)frame.Print;
            folio.gameObject.SetActive(frame.Print>.001);
            bool waiting=frame.WaitingForRelease&&inputStillDown;
            release.gameObject.SetActive(waiting);
            releaseOpacity.alpha=waiting?1f:0f;
            veil.enabled=frame.Veil>.001;
            if(veil.enabled)veil.color=new Color32(27,22,43,(byte)Mathf.RoundToInt((float)frame.Veil*255));
            if(!Blocking)canvas.enabled=false;
        }

        public void Dispose()
        {
            if(canvas)Object.Destroy(canvas.gameObject);
        }
    }

    // One procedural paper silhouette made for the title; no copied mask, image,
    // foil graphics import, raster washer, Screen Capture, or second camera.
    internal sealed class SplashInkStock : MaskableGraphic
    {
        static readonly Color32 Cobalt=new(37,34,132,255), Dark=new(29,22,47,255),
            Cream=new(255,231,195,255), Peach=new(255,165,102,255), Rose=new(166,99,112,255),
            Teal=new(159,222,210,255), Dim=new(58,54,149,245);
        public bool Vertical,Button;

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var rect=rectTransform.rect;
            if(rect.width<=0||rect.height<=0)return;
            Vector2 P(float x,float y)=>new(rect.xMin+x*rect.width,rect.yMin+y*rect.height);
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color tint)
            {
                int i=v.currentVertCount;
                v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);v.AddVert(c,tint,Vector2.zero);
                v.AddTriangle(i,i+1,i+2);
            }
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            {
                Tri(a,b,c,tint);Tri(a,c,d,tint);
            }
            if(Button)
            {
                Quad(P(0,.01f),P(.96f,.01f),P(1,.94f),P(.02f,.94f),Dark);
                Quad(P(.006f,.13f),P(.945f,.13f),P(.986f,1),P(.028f,1),Cream);
                Quad(P(.927f,.24f),P(.95f,.24f),P(.976f,.92f),P(.953f,.92f),Peach);
                return;
            }
            if(Vertical)
            {
                Quad(P(0,0),P(1,0),P(1,.48f),P(0,.408f),Dark);
                Quad(P(0,.026f),P(1,.018f),P(1,.463f),P(0,.391f),Cobalt);
                Quad(P(0,.391f),P(1,.463f),P(1,.475f),P(0,.401f),Peach);
                Tri(P(.48f,1),P(1,.92f),P(1,1),Rose);
            }
            else
            {
                Quad(P(0,0),P(.405f,0),P(.508f,1),P(0,1),Dark);
                Quad(P(0,.014f),P(.386f,.014f),P(.492f,.986f),P(0,.986f),Cobalt);
                Quad(P(.386f,.014f),P(.399f,.014f),P(.505f,.986f),P(.492f,.986f),Peach);
                Tri(P(.756f,0),P(1,.175f),P(1,0),Cobalt);
                Tri(P(.832f,0),P(1,.158f),P(1,.125f),Rose);
                Tri(P(.806f,1),P(1,.939f),P(1,1),Rose);
            }
            // Fine offset dot print lies beneath the title, never on the prompt.
            const int columns=23,rows=33;
            for(int y=0;y<rows;y++)
            for(int x=0;x<columns;x++)
            {
                float a=.011f+x*.014f,b=.028f+y*.028f;
                bool under=Vertical?b<.357f&&x<17:b<.235f||(a<.053f&&b>.785f);
                if(!under||(x+y)%11==0)continue;
                float r=.0008f+.0022f*Mathf.Clamp01(1-a*2.1f-b*.5f);
                Quad(P(a-r,b),P(a,b-r*1.48f),P(a+r,b),P(a,b+r*1.48f),Dim);
            }
            float lx=Vertical?.079f:.065f,ly=Vertical?.386f:.779f;
            Quad(P(lx,ly),P(lx+.079f,ly),P(lx+.081f,ly+.003f),P(lx,ly+.003f),Peach);
            for(int i=0;i<3;i++)
            {
                float x=(Vertical?.84f:.892f)+i*.017f,y=Vertical?.371f:.052f;
                Quad(P(x,y),P(x+.008f,y),P(x+.024f,y+.034f),P(x+.016f,y+.034f),i==0?Teal:Peach);
            }
        }
    }
}

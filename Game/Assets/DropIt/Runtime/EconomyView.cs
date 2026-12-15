using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // One small receipt, never blocks the release flow. Uses the same Canvas
    // scaling and label family as the older controls, in the empty upper right.
    internal sealed class EconomyView
    {
        const float Width=326,Inset=14,ButtonHeight=44;
        static readonly Vector2 TR=Vector2.one,TL=new Vector2(0,1);
        static readonly Color32 Ink=new Color32(27,30,55,247),Paper=new Color32(255,244,220,255),
            Dim=new Color32(205,211,239,255),Gold=new Color32(255,195,102,255),
            Edge=new Color32(100,109,153,255);
        readonly Canvas canvas;
        readonly Font font;
        readonly RectTransform panel,button;
        readonly Image buttonPaint;
        readonly Text purse,headline,noteA,noteB,buttonLabel;
        readonly Text[] labels;
        bool clickable;
        TowerStack diagrammed;
        InsightGates gates;
        public string BalanceText=>purse.text;
        public string Headline=>headline.text;
        public string FirstGate=>noteA.text;
        public string SecondGate=>noteB.text;

        public EconomyView(Camera lens)
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=new GameObject("Dílna HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=2;
            canvas.sortingOrder=2;
            canvas.pixelPerfect=true;
            var scale=root.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1440,900);
            scale.matchWidthOrHeight=.4f;
            panel=Box((RectTransform)root.transform,TR,-36,-121,Width,100,"Účet");
            Paint(panel,Ink);
            Paint(Box(panel,TL,0,0,Width,2,"Horní linka"),Gold);
            Paint(Box(panel,TL,Inset,-43,Width-2*Inset,1,"Dělítko"),Edge);
            var title=Label(panel,TL,Inset,-9,127,30,18,"DÍLNA",Paper);
            purse=Label(panel,TR,-Inset,-7,154,32,23,"",Gold,TextAnchor.MiddleRight);
            headline=Label(panel,TL,Inset,-51,Width-2*Inset,28,21,"",Paper);
            noteA=Label(panel,TL,Inset,-83,Width-2*Inset,24,17,"",Dim);
            noteB=Label(panel,TL,Inset,-107,Width-2*Inset,24,17,"",Dim);
            button=Box(panel,TL,Inset,-140,Width-2*Inset,ButtonHeight,"Koupit průsvit");
            buttonPaint=Paint(button,Gold);
            buttonLabel=Label(button,TL,0,0,Width-2*Inset,ButtonHeight,18,"",Ink,TextAnchor.MiddleCenter);
            labels=new[]{title,purse,headline,noteA,noteB,buttonLabel};
        }
        static RectTransform Box(RectTransform parent,Vector2 anchor,float x,float y,float width,float height,string name)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=anchor;
            r.sizeDelta=new Vector2(width,height);
            r.anchoredPosition=new Vector2(x,y);
            return r;
        }
        static Image Paint(RectTransform rect,Color color)
        {
            var img=rect.gameObject.AddComponent<Image>();
            img.color=color;img.raycastTarget=false;
            return img;
        }
        Text Label(RectTransform parent,Vector2 anchor,float x,float y,float width,float height,int pt,string text,
            Color color,TextAnchor alignment=TextAnchor.MiddleLeft)
        {
            var label=Box(parent,anchor,x,y,width,height,"Popisek").gameObject.AddComponent<Text>();
            label.font=font;label.fontSize=pt;label.fontStyle=FontStyle.Bold;
            label.text=text;label.color=color;label.alignment=alignment;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            label.raycastTarget=false;
            return label;
        }
        static void Set(Text field,string text,Color color)
        {
            if(field.text!=text)field.text=text;
            if(field.color!=color)field.color=color;
        }
        static void Visible(GameObject view,bool show)
        {
            if(view.activeSelf!=show)view.SetActive(show);
        }
        public void Hide()
        {
            clickable=false;
            phase=(Fall.Phase)(-1);
            Visible(panel.gameObject,false);
        }
        // These rectangles are anchored, unrotated direct descendants of this
        // canvas. Project them in screen pixels rather than through the moving
        // camera's last render target (which may be an offscreen screenshot).
        Rect ScreenBox(RectTransform rect)
        {
            var parent=rect==panel?canvas.pixelRect:ScreenBox((RectTransform)rect.parent);
            float scale=canvas.scaleFactor;
            var size=rect.sizeDelta*scale;
            var origin=parent.min+Vector2.Scale(parent.size,rect.anchorMin)+rect.anchoredPosition*scale;
            return new Rect(origin-Vector2.Scale(size,rect.pivot),size);
        }
        public bool Consume(Vector2 p,out bool buy)
        {
            buy=clickable&&ScreenBox(button).Contains(p);
            return panel.gameObject.activeInHierarchy&&ScreenBox(panel).Contains(p);
        }
        public Vector2 BuyCentre=>ScreenBox(button).center;
        public void Dispose()
        {
            if(canvas)Object.Destroy(canvas.gameObject);
        }
        public bool Fits(out string detail)
        {
            detail="";
            if(!panel.gameObject.activeInHierarchy)return true;
            var bounds=canvas.pixelRect;
            foreach(var text in labels)
            {
                if(!text.gameObject.activeInHierarchy)continue;
                float preferred=text.preferredWidth, room=text.rectTransform.rect.width;
                if(preferred>room+.5f)
                {detail=$"width of '{text.text}': {preferred:0.0}>{room:0.0}";return false;}
                var r=ScreenBox(text.rectTransform);
                if(r.xMin<bounds.xMin||r.yMin<bounds.yMin||r.xMax>bounds.xMax||r.yMax>bounds.yMax)
                {
                    detail=$"'{text.text}' at {r}, scale {canvas.scaleFactor} / {bounds}";
                    return false;
                }
            }
            return true;
        }

        EconomyProfile shown;
        EconomyFinish last;
        bool available;
        Fall.Phase phase=(Fall.Phase)(-1);
        int match=-1;
        public void Show(Fall sim,EconomyFlow flow)
        {
            if(sim.State==Fall.Phase.Falling){Hide();return;}
            Visible(panel.gameObject,true);
            var profile=flow.Profile;
            bool guidance=profile.Insight&&sim.State==Fall.Phase.Aiming&&sim.Stack!=null;
            bool remodel=guidance&&!ReferenceEquals(diagrammed,sim.Stack);
            if(remodel){diagrammed=sim.Stack;gates=InsightGates.Read(sim.Stack);}
            int alignment=guidance?gates.Alignment(sim.Stack,sim.AimX):-1;
            if(phase==sim.State&&available==flow.Available&&shown.Revision==profile.Revision&&
                last==flow.LastFinish&&match==alignment&&!remodel)return;
            phase=sim.State;available=flow.Available;shown=profile;last=flow.LastFinish;match=alignment;
            Set(purse,$"{profile.Balance:N0} Cr",Gold);
            string heading,a="",b="",buy="";
            Color colourA=Dim,colourB=Dim;
            clickable=flow.CanBuy;
            if(!flow.Available)
            {
                heading="Účet není dostupný";
                a="Výplata ani nákup se neuložily.";
            }
            else if(sim.State==Fall.Phase.Stopped&&flow.LastFinish==EconomyFinish.Paid)
            {
                var r=profile.Receipt;
                heading=$"Za pád  +{r.Credited:N0} Cr";
                a=$"Desky +{r.Slabs}   ·   Vybavení +{r.Fixtures}";
                if(r.Bonus>0)
                {
                    if(r.Warmup>0)b=$"Start +{r.Warmup}";
                    if(r.Risk>0)b+=(b.Length>0?"  ·  ":"")+$"Výztuha +{r.Risk}";
                    if(r.Catch>0)b+=(b.Length>0?"  ·  ":"")+$"Záchyt +{r.Catch}";
                }
                else if(r.Total==0)b="Úvodní patra platí jen poprvé.";
                else if(r.Credited<r.Total)b="Dosažen limit účtu.";
                if(profile.Insight)buy="Průsvit odemčen";
            }
            else if(guidance)
            {
                heading="Průsvit";
                string Gate(int rank,int bit)=>rank<0?"":$"{InsightGates.DepthAt(rank):0} m  ·  "+
                    ((alignment&bit)!=0?"Ve spáře":"Mimo spáru");
                a=Gate(gates.First,1);b=Gate(gates.Second,2);
                if((alignment&1)!=0)colourA=Gold;
                if((alignment&2)!=0)colourB=Gold;
            }
            else if(profile.Receipt.Attempt>0)
            {
                heading="Průsvit";
                a="Ukáže spáry prvních dvou výztuh.";
                if(!clickable)b="Cena: 8 Cr.";
            }
            else
            {
                heading="První výplata";
                a="Dokonči pád a otevři dílnu.";
            }
            if(clickable)buy="Průsvit · 8 Cr    [P]";
            bool hasButton=buy.Length!=0;
            Visible(button.gameObject,hasButton);
            bool lineA=a.Length!=0,lineB=b.Length!=0;
            Visible(noteA.gameObject,lineA);
            Visible(noteB.gameObject,lineB);
            Set(headline,heading,Paper);Set(noteA,a,colourA);Set(noteB,b,colourB);
            Set(buttonLabel,buy,clickable?Ink:Paper);
            buttonPaint.color=clickable?Gold:Edge;
            float body=lineB?137:lineA?113:86;
            button.anchoredPosition=new Vector2(Inset,-body);
            panel.sizeDelta=new Vector2(Width,body+(hasButton?ButtonHeight+12:2));
        }
    }
}

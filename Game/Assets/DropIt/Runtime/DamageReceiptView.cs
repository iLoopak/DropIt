using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // One ink family for the workshop and the thermal stock; stock itself doesn't
    // use any texture/font from the OS or change the project's ordinary HUD font.
    internal static class ReceiptTypography
    {
        public const string RegularKey="DropIt/SpaceMono-Regular", BoldKey="DropIt/SpaceMono-Bold";
        public static Font Regular()=>Load(RegularKey);
        public static Font Bold()=>Load(BoldKey);
        static Font Load(string key)
        {
            var font=Resources.Load<Font>(key);
            return font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        static readonly NumberFormatInfo Czech=new()
        {
            NumberDecimalSeparator=",", NumberGroupSeparator="\u00a0",
        };
        public static string Credits(int n)=>n.ToString("N0",Czech)+" Cr";
        public static string Added(int n)=>"+"+Credits(n);
        public static string Depth(double depth)=>depth.ToString("0.##",Czech)+"\u00a0m";
    }

    internal static class ReceiptUi
    {
        public static readonly Vector2 TopLeft=new(0,1),TopRight=Vector2.one;

        public static RectTransform Box(RectTransform parent,Vector2 anchor,float x,float y,float width,float height,string name)
        {
            var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=anchor;
            rect.sizeDelta=new Vector2(width,height);
            rect.anchoredPosition=new Vector2(x,y);
            return rect;
        }
        public static UnityEngine.UI.Image Paint(RectTransform rect,Color color)
        {
            var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color=color;
            image.raycastTarget=false;
            return image;
        }
        public static Text Text(RectTransform parent,float x,float y,float width,float height,Font font,int size,string content,
            Color ink,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var label=Box(parent,TopLeft,x,-y,width,height,"Popisek").gameObject.AddComponent<Text>();
            label.font=font;label.fontSize=size;label.fontStyle=FontStyle.Normal;
            label.text=content;label.color=ink;label.alignment=anchor;
            label.supportRichText=false;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            label.raycastTarget=false;
            return label;
        }
        public static void Set(Text field,string text)=>field.text=text;
        public static void Visible(RectTransform rect,bool visible)
        {
            if(rect.gameObject.activeSelf!=visible)rect.gameObject.SetActive(visible);
        }
    }

    internal sealed partial class DamageReceiptView
    {
        const float Inset=20, RowY=116, RowStep=26;
        const int Capacity=6;  // 2 fixed lines, up to 3 awards, and an exact cap adjustment.
        static readonly Color32 Paper=new(255,239,206,255),Ink=new(28,31,42,255),
            LowInk=new(85,62,37,255),Rust=new(126,46,22,255),Rule=new(154,125,85,255);
        readonly float top;
        readonly bool campaign;
        readonly CanvasGroup appear;
        readonly RectTransform shadow,perforation,footer,stamp,bars;
        readonly Text id,depth,total,note;
        readonly Entry[] entries=new Entry[Capacity];
        readonly Text[] fixedLabels;
        long attempt=-1;
        string printedTip;
        double revealUntil;
        int line;

        sealed class Entry
        {
            public RectTransform Holder {get;}
            public Text Title {get;}
            public Text Amount {get;}
            public Entry(RectTransform holder,Text title,Text amount)
            {Holder=holder;Title=title;Amount=amount;}
        }

        public RectTransform Rect {get;}
        public bool Visible=>Rect.gameObject.activeSelf;
        public string Total=>total.text;

        public DamageReceiptView(RectTransform canvas,float x,float y,float width,Font regular,Font bold,bool campaign=false)
        {
            this.campaign=campaign;
            top=y;
            shadow=ReceiptUi.Box(canvas,ReceiptUi.TopRight,x+3,y-4,width,277,"Stín papíru");
            Stock(shadow,new Color32(11,15,54,130));
            Rect=ReceiptUi.Box(canvas,ReceiptUi.TopRight,x,y,width,277,"Účet za škodu");
            appear=Rect.gameObject.AddComponent<CanvasGroup>();
            appear.blocksRaycasts=false;appear.interactable=false;
            Stock(Rect,Paper);

            float content=width-2*Inset;
            var issuer=ReceiptUi.Text(Rect,Inset,14,content,26,regular,19,"DROP IT / EVIDENCE ŠKOD",LowInk);
            var heading=ReceiptUi.Text(Rect,Inset,42,content,36,bold,31,"ÚČET ZA ŠKODU",Ink);
            // Static label positions leave room in the rare case of a very large case ID.
            id=ReceiptUi.Text(Rect,Inset,80,content-122,24,regular,19,"",LowInk);
            depth=ReceiptUi.Text(Rect,width-Inset-117,80,117,24,bold,21,"",Ink,TextAnchor.MiddleRight);
            Dotted(Rect,Inset,108,content);
            const float amount=117;
            for(int i=0;i<entries.Length;i++)
            {
                var row=ReceiptUi.Box(Rect,ReceiptUi.TopLeft,Inset,0,content,RowStep,"Řádek škody");
                entries[i]=new Entry(row,ReceiptUi.Text(row,0,0,content-amount-6,RowStep,regular,20,"",Ink),
                    ReceiptUi.Text(row,content-amount,0,amount,RowStep,bold,21,"",Ink,TextAnchor.MiddleRight));
            }
            perforation=ReceiptUi.Box(Rect,ReceiptUi.TopLeft,Inset,0,content,2,"Perforace");
            Dotted(perforation,0,0,content);
            footer=ReceiptUi.Box(Rect,ReceiptUi.TopLeft,Inset,0,content,114,"Součet účtu");
            var credited=ReceiptUi.Text(footer,0,0,100,44,bold,20,"PŘIPSÁNO",Ink);
            total=ReceiptUi.Text(footer,105,0,content-105,44,bold,36,"",Ink,TextAnchor.MiddleRight);
            note=ReceiptUi.Text(footer,0,47,content,25,regular,18,"",LowInk);
            bars=ReceiptUi.Box(footer,ReceiptUi.TopLeft,0,-78,86,20,"Tisková značka");
            PrintBars(bars);
            stamp=ReceiptUi.Box(footer,ReceiptUi.TopLeft,content-136,-75,136,28,"Razítko");
            Edge(stamp,0,0,136,2);Edge(stamp,0,26,136,2);
            Edge(stamp,0,0,2,28);Edge(stamp,134,0,2,28);
            var stampText=ReceiptUi.Text(stamp,7,0,122,28,bold,18,"ZAÚČTOVÁNO",Rust,TextAnchor.MiddleCenter);
            fixedLabels=new[] {issuer,heading,id,depth,credited,total,note,stampText};
            PrepareDebrief(canvas);
            Hide();
        }

        static void Stock(RectTransform rect,Color color)
        {
            var stock=rect.gameObject.AddComponent<ReceiptStock>();
            stock.color=color;stock.raycastTarget=false;
        }
        static void Edge(RectTransform parent,float x,float y,float w,float h)
            =>ReceiptUi.Paint(ReceiptUi.Box(parent,ReceiptUi.TopLeft,x,-y,w,h,"Otisk"),Rust);
        static void Dotted(RectTransform parent,float x,float y,float width)
        {
            const float step=8;
            for(float i=0;i+4<=width;i+=step)
                ReceiptUi.Paint(ReceiptUi.Box(parent,ReceiptUi.TopLeft,x+i,-y,4,1,"Dírka"),Rule);
        }
        static void PrintBars(RectTransform parent)
        {
            ReadOnlySpan<byte> strokes=stackalloc byte[]{2,1,3,1,1,2,3,1,2,1,1,3,1,2,1,3,2,1};
            int x=0;
            foreach(int w in strokes)
            {
                ReceiptUi.Paint(ReceiptUi.Box(parent,ReceiptUi.TopLeft,x,0,w,18,"Strojový tisk"),LowInk);
                x+=w+2;
            }
        }
        void Row(string title,int amount,bool correction=false)
        {
            var e=entries[line];
            e.Holder.anchoredPosition=new Vector2(Inset,-RowY-line*RowStep);
            ReceiptUi.Set(e.Title,title);
            e.Title.color=correction?Rust:Ink;
            ReceiptUi.Set(e.Amount,amount==0?"0 Cr":correction?"−"+ReceiptTypography.Credits(amount):ReceiptTypography.Added(amount));
            e.Amount.color=correction?Rust:amount==0?LowInk:Ink;
            ReceiptUi.Visible(e.Holder,true);
            line++;
        }
        public void Present(in EconomyReceipt r,double metres,bool introAlreadyPaid,bool still,string guidance=null)
        {
            if(!Visible || attempt!=r.Attempt || guidance!=printedTip)
            {
                attempt=r.Attempt;printedTip=guidance;
                ReceiptUi.Visible(shadow,true);
                ReceiptUi.Visible(Rect,true);
                var caseId=r.Attempt.ToString("D6",CultureInfo.InvariantCulture);
                // The actual full serial remains visible even if it eventually exceeds six digits.
                id.fontSize=caseId.Length>14?15:19;
                ReceiptUi.Set(id,"#"+caseId);
                ReceiptUi.Set(depth,ReceiptTypography.Depth(metres));
                line=0;
                Row(campaign?"Nové desky":"Desky",r.Slabs);
                Row("Vybavení",r.Fixtures);
                if(r.Warmup>0)Row("Úvodní prémie",r.Warmup);
                if(r.Risk>0)Row("První výztuha",r.Risk);
                if(r.Catch>0)Row(campaign?"První přízemí":"První záchyt",r.Catch);
                if(r.Credited<r.Total)Row("Limit účtu",r.Total-r.Credited,true);
                for(int i=line;i<entries.Length;i++)ReceiptUi.Visible(entries[i].Holder,false);
                float y=RowY+line*RowStep+6;
                perforation.anchoredPosition=new Vector2(Inset,-y);
                footer.anchoredPosition=new Vector2(Inset,-y-9);
                ReceiptUi.Set(total,ReceiptTypography.Added(r.Credited));
                bool noteVisible=r.Total==0||guidance!=null;
                ReceiptUi.Set(note,guidance??(noteVisible
                    ?campaign?"Bez nové placené škody.":introAlreadyPaid?"Úvodní odměna jen jednou.":"Bez bodovaných škod.":""));
                ReceiptUi.Visible(note.rectTransform,noteVisible);
                // Pull the stamp and its opposing print bars up when there's no exception line.
                float shorten=noteVisible?0:24;
                footer.sizeDelta=new Vector2(footer.sizeDelta.x,114-shorten);
                stamp.anchoredPosition=new Vector2(stamp.anchoredPosition.x,-75+shorten);
                bars.anchoredPosition=new Vector2(bars.anchoredPosition.x,-78+shorten);
                Rect.sizeDelta=new Vector2(Rect.sizeDelta.x,y+9+footer.sizeDelta.y+6);
                shadow.sizeDelta=Rect.sizeDelta;
                // The whole content, including the total, is legible on frame one.
                // This feeds the paper down a few units, not a blocking reveal or count-up.
                revealUntil=Time.unscaledTimeAsDouble+(still?0:.18);
                StageDebrief(r,introAlreadyPaid);
            }
            Tick(still);
        }
        public void Tick(bool still)
        {
            if(!Visible)return;
            float t=still?0:Mathf.Clamp01((float)((revealUntil-Time.unscaledTimeAsDouble)/.18));
            float stockTop=top+7*t*t;
            float receiptTop=stockTop-TickDebrief(stockTop);
            var destination=new Vector2(Rect.anchoredPosition.x,receiptTop);
            if(Rect.anchoredPosition!=destination)Rect.anchoredPosition=destination;
            if(shadow.anchoredPosition.y!=receiptTop-4)
                shadow.anchoredPosition=new Vector2(shadow.anchoredPosition.x,receiptTop-4);
            float a=1-.12f*t*t;
            if(appear.alpha!=a)appear.alpha=a;
        }
        public void Hide()
        {
            ReceiptUi.Visible(Rect,false);
            ReceiptUi.Visible(shadow,false);
            ClearDebrief();
        }

        public bool Fits(Func<Text,bool> check)
        {
            if(!Visible)return true;
            foreach(var text in fixedLabels)if(!check(text))return false;
            for(int i=0;i<line;i++)
                if(!check(entries[i].Title)||!check(entries[i].Amount))return false;
            return true;
        }
    }
}

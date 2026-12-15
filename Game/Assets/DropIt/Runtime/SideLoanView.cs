using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Pilot-only HUD. It reports an endpoint on the authored cutaway, not
    // a forecast of the remaining physics or a hidden hint about the winner.
    internal sealed class SideLoanView
    {
        static readonly Color32 Ink=new(22,25,53,255), Panel=new(26,29,69,250),
            Cream=new(255,244,220,255), Muted=new(211,217,243,255),
            Brass=new(255,198,103,255), Inactive=new(63,66,103,255);
        const float Width=286;
        readonly Canvas canvas;
        readonly RectTransform root,card,left,right;
        readonly Text title,stock,note,leftCue,rightCue,leftKey,rightKey;
        readonly Image leftPaint,rightPaint;
        readonly Text[] allText;
        bool canLeft,canRight,picking;

        internal SideLoanView(Camera lens)
        {
            var surface=new GameObject("Zkouška Bočního impulsu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            root=(RectTransform)surface.transform;
            canvas=surface.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=2;
            canvas.sortingOrder=2;
            canvas.pixelPerfect=true;
            var scale=surface.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1440,900);
            scale.matchWidthOrHeight=.4f;
            card=ReceiptUi.Box(root,ReceiptUi.TopRight,-36,-121,Width,81,"Půjčený impuls");
            ReceiptUi.Paint(card,Panel);
            ReceiptUi.Paint(ReceiptUi.Box(card,ReceiptUi.TopLeft,0,0,Width,2,"Půjčka / linka"),Brass);
            var mono=ReceiptTypography.Bold();
            var plain=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title=ReceiptUi.Text(card,12,8,212,25,mono,18,"PŮJČENÝ IMPULS",Cream);
            stock=ReceiptUi.Text(card,222,8,52,25,mono,18,"1×",Brass,TextAnchor.MiddleRight);
            left=ReceiptUi.Box(card,ReceiptUi.TopLeft,12,-36,125,61,"Doleva");
            right=ReceiptUi.Box(card,ReceiptUi.TopLeft,149,-36,125,61,"Doprava");
            leftPaint=ReceiptUi.Paint(left,Brass);
            rightPaint=ReceiptUi.Paint(right,Brass);
            leftKey=ReceiptUi.Text(left,4,0,117,30,plain,20,"← Vlevo",Ink,TextAnchor.MiddleCenter);
            rightKey=ReceiptUi.Text(right,4,0,117,30,plain,20,"Vpravo →",Ink,TextAnchor.MiddleCenter);
            leftCue=ReceiptUi.Text(left,4,29,117,22,plain,17,"",Ink,TextAnchor.MiddleCenter);
            rightCue=ReceiptUi.Text(right,4,29,117,22,plain,17,"",Ink,TextAnchor.MiddleCenter);
            note=ReceiptUi.Text(card,12,40,Width-24,28,plain,17,"",Muted);
            allText=new[]{title,stock,note,leftCue,rightCue,leftKey,rightKey};
        }

        static void Set(Text text,string value)
        {if(text.text!=value)text.text=value;}

        // Same screen-space rectangles for click and resize checks. The camera
        // tracks the washer, but neither a world ray nor frame delta moves UI.
        Rect ScreenBox(RectTransform area)
        {
            var parent=area.parent==root?canvas.pixelRect:ScreenBox((RectTransform)area.parent);
            float scale=canvas.scaleFactor;
            var size=area.sizeDelta*scale;
            var origin=parent.min+Vector2.Scale(parent.size,area.anchorMin)+area.anchoredPosition*scale;
            return new Rect(origin-Vector2.Scale(size,area.pivot),size);
        }
        internal Vector2 Centre(int d)=>ScreenBox(d<0?left:right).center;
        internal string Choice(int d)=>(d<0?leftCue:rightCue).text;
        internal string Stock=>stock.text;
        internal bool Visible=>card.gameObject.activeSelf;
        bool Over(RectTransform r,Vector2 p)=>r.gameObject.activeInHierarchy&&ScreenBox(r).Contains(p);
        internal bool Consumes(Vector2 p)=>Over(card,p);
        internal int Click(Vector2 p)=>canLeft&&Over(left,p)?-1:canRight&&Over(right,p)?1:0;
        internal int ClickFork(Vector2 p)=>picking?(Over(left,p)?1:Over(right,p)?2:0):0;
        internal void Dispose(){if(canvas)Object.Destroy(canvas.gameObject);}

        string Cue(Fall f,int direction)
        {
            if(!f.CanPushSide(direction))return "Okraj";
            double goal=f.SideDestination(direction);
            int next=-1;
            for(int at=f.OpenedCount;at<f.LowestAuthoredFloor;at++)
            {
                if(f.Stack[at].Material!=FloorMaterial.Braced)continue;
                next=at;
                break;
            }
            if(next<0)return "Změna dráhy";
            for(int i=0;i<f.PickupCount;i++)
            {
                var socket=f.PickupAt(i);
                if(f.PickupVisible(i)&&socket.Storey<=next&&socket.LinesUp(goal))return "K závaží";
            }
            return f.Stack[next].AtSeam(goal)?"Ke spáře":"Mimo spáru";
        }

        internal void Show(Fall f)
        {
            bool fork=f.Stack?.Fork.Enabled==true;
            picking=fork&&f.State!=Fall.Phase.Falling;
            if(picking)
            {
                ReceiptUi.Visible(card,true);
                ReceiptUi.Visible(left,true);ReceiptUi.Visible(right,true);
                canLeft=canRight=false;
                card.sizeDelta=new Vector2(Width,135);
                note.rectTransform.anchoredPosition=new Vector2(12,-100);
                Set(title,"VYBER START");
                Set(stock,"");
                Set(leftKey,"1  Spára");Set(rightKey,"2  Impuls");
                Set(leftCue,"Bez zásahu");
                Set(rightCue,"Na zkoušku");
                Set(note,f.ForkRisk?"Po kruhu použij šipku.":"Přímá cesta, bez zkoušky.");
                leftPaint.color=f.ForkRisk?Inactive:Brass;
                rightPaint.color=f.ForkRisk?Brass:Inactive;
                leftKey.color=leftCue.color=f.ForkRisk?Muted:Ink;
                rightKey.color=rightCue.color=f.ForkRisk?Ink:Muted;
                return;
            }
            var stage=f.SideLoan;
            Set(title,"PŮJČENÝ IMPULS");
            Set(leftKey,"← Vlevo");Set(rightKey,"Vpravo →");
            bool ready=stage==Fall.SideLoanPhase.Ready;
            bool spent=stage is Fall.SideLoanPhase.Moving or Fall.SideLoanPhase.Spent;
            ReceiptUi.Visible(card,stage!=Fall.SideLoanPhase.Off&&f.State!=Fall.Phase.Stopped);
            ReceiptUi.Visible(left,ready);ReceiptUi.Visible(right,ready);
            canLeft=f.CanPushSide(-1);canRight=f.CanPushSide(1);
            card.sizeDelta=new Vector2(Width,ready?135:81);
            var text=ready?(fork?"Šipka před výztuhou.":"Cíl posunu, ne jistý průraz"):
                spent?"Využito · nová svislice":fork?"Kruh nabije jeden posun.":"Po 2 deskách · šipky, až 25 cm";
            var position=new Vector2(12,ready?-100:-39);
            note.rectTransform.anchoredPosition=position;
            Set(stock,spent?"0×":fork&&!ready?"":"1×");
            Set(note,text);
            if(!ready)return;
            Set(leftCue,Cue(f,-1));Set(rightCue,Cue(f,1));
            leftPaint.color=canLeft?Brass:Inactive;
            rightPaint.color=canRight?Brass:Inactive;
            leftKey.color=leftCue.color=canLeft?Ink:Muted;
            rightKey.color=rightCue.color=canRight?Ink:Muted;
        }

        internal bool Fits(out string reason)
        {
            foreach(var text in allText)
            {
                if(!text.gameObject.activeInHierarchy)continue;
                var r=ScreenBox(text.rectTransform);
                var b=canvas.pixelRect;
                if(r.xMin<b.xMin||r.xMax>b.xMax||r.yMin<b.yMin||r.yMax>b.yMax||
                    text.preferredWidth>text.rectTransform.rect.width+.5f)
                {reason=$"{text.text} at {r}; preferred {text.preferredWidth:0.0}/{text.rectTransform.rect.width:0.0}";return false;}
            }
            reason="";
            return true;
        }
    }
}

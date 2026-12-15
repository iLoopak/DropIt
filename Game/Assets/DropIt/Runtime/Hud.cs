using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // All buttons share a single hit-test pass so a UI press can never drop the load.
    internal sealed class Hud
    {
        public enum Action { None, Aim, Retry, Shake, Freeze, NewLayout, BoardOff, BoardLeft, BoardRight }
        readonly Camera cam;
        readonly Canvas canvas;
        readonly Font font;
        readonly RectTransform aiming, stopped, title, shake, freeze, retry, aim, boardRoot, newLayout, layoutRoot;
        readonly bool boardTools;
        public bool DeveloperBadge {get;}
        readonly RectTransform[] boardButtons=new RectTransform[3];
        readonly Image[] boardBacks=new Image[3];
        readonly Text[] boardLabels=new Text[3];
        readonly Text boardHint;
        readonly Text shakeLabel, freezeLabel;
        readonly Color ink=new Color32(9,36,239,255), paper=new Color32(255,244,220,255);
        readonly Color dim=new Color32(194,210,255,255);
        readonly Color tile=new Color32(40,54,211,255);
        static readonly Vector2 TL=new Vector2(0,1),TR=Vector2.one,BL=Vector2.zero,BR=new Vector2(1,0);

        public Hud(Camera lens,bool showBoardTools,bool developerMass)
        {
            cam=lens;
            boardTools=showBoardTools;
            DeveloperBadge=developerMass;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root=new GameObject("Controls",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=2;
            canvas.pixelPerfect=true;
            var scale=root.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1440,900);
            scale.matchWidthOrHeight=.4f;
            var parent=(RectTransform)root.transform;
            title=Panel(parent,TL,40,-34,235,65);
            var logo=Label(title,"DROP IT!",0,0,234,64,43,paper);
            logo.fontStyle=FontStyle.BoldAndItalic;
            var bar=Panel(title,BL,2,-1,174,4);
            bar.gameObject.AddComponent<Image>().color=paper;
            aiming=Panel(parent,BL,40,44,295,99);
            Label(aiming,"Podrž, táhni, pusť.",0,44,292,47,26,paper);
            Label(aiming,"A / D    posun",1,20,255,31,17,dim);
            Label(aiming,"Mezerník    pustit",1,-6,255,31,17,dim);
            stopped=Panel(parent,BL,40,44,238,140);
            retry=Button(stopped,"Znovu","R",69);
            aim=Button(stopped,"Zamířit","Mezerník",0);
            shake=Panel(parent,TR,-36,-34,235,38);
            freeze=Panel(parent,TR,-36,-72,235,38);
            shakeLabel=Label(shake,"",0,0,235,38,16,paper,TextAnchor.MiddleRight);
            freezeLabel=Label(freeze,"",0,0,235,38,16,paper,TextAnchor.MiddleRight);
            boardRoot=Panel(parent,BR,-36,43,264,103);
            Label(boardRoot,"ODRAZOVÁ DESKA",0,75,264,26,17,paper);
            var options=new[]{"1  Vyp.","2  Vlevo","3  Vpravo"};
            for(int i=0;i<options.Length;i++)
            {
                var rect=Panel(boardRoot,BL,90*i,33,84,38);
                boardButtons[i]=rect;
                boardBacks[i]=rect.gameObject.AddComponent<Image>();
                boardLabels[i]=Label(rect,options[i],0,0,84,38,16,paper,TextAnchor.MiddleCenter);
            }
            boardHint=Label(boardRoot,"",0,0,264,23,15,dim);
            layoutRoot=Panel(parent,BR,-36,43,264,83);
            newLayout=Panel(layoutRoot,BL,0,29,264,48);
            newLayout.gameObject.AddComponent<Image>().color=paper;
            Label(newLayout,"Nové rozložení",14,0,236,48,20,ink);
            Label(layoutRoot,"Jiná spára a rozmístění kanceláří.",1,0,260,23,15,dim);
            if(developerMass)
            {
                var badge=Panel(parent,TL,40,-114,115,28);
                badge.gameObject.AddComponent<Image>().color=paper;
                Label(badge,"DEV · PRŮRAZ",0,0,115,28,13,ink,TextAnchor.MiddleCenter);
            }
        }
        RectTransform Panel(RectTransform parent,Vector2 anchor,float x,float y,float width,float height)
        {
            var obj=new GameObject("Group",typeof(RectTransform));
            var rect=(RectTransform)obj.transform;
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=anchor;
            rect.sizeDelta=new Vector2(width,height);
            rect.anchoredPosition=new Vector2(x,y);
            return rect;
        }
        Text Label(RectTransform parent,string value,float x,float y,float width,float height,int size,Color color,
            TextAnchor align=TextAnchor.MiddleLeft)
        {
            var r=Panel(parent,BL,x,y,width,height);
            var text=r.gameObject.AddComponent<Text>();
            text.font=font;
            text.fontSize=size;
            text.fontStyle=FontStyle.Bold;
            text.color=color;
            text.text=value;
            text.alignment=align;
            text.horizontalOverflow=HorizontalWrapMode.Overflow;
            text.verticalOverflow=VerticalWrapMode.Overflow;
            text.raycastTarget=false;
            return text;
        }
        RectTransform Button(RectTransform parent,string label,string key,float y)
        {
            var back=Panel(parent,BL,0,y,220,56);
            back.gameObject.AddComponent<Image>().color=paper;
            Label(back,label,16,0,140,56,22,ink);
            Label(back,key,124,0,80,56,16,ink,TextAnchor.MiddleRight);
            return back;
        }
        bool Over(RectTransform t,Vector2 p)=>t.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(t,p,cam);
        public Vector2 Centre(Action command)
        {
            var r=command==Action.Retry?retry:command==Action.Aim?aim:command==Action.Shake?shake:
                command==Action.Freeze?freeze:command==Action.NewLayout?newLayout:boardButtons[(int)command-(int)Action.BoardOff];
            return RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(r.rect.center));
        }
        public Action Click(Vector2 p)
        {
            if(Over(shake,p))return Action.Shake;
            if(Over(freeze,p))return Action.Freeze;
            if(Over(retry,p))return Action.Retry;
            if(Over(aim,p))return Action.Aim;
            if(Over(newLayout,p))return Action.NewLayout;
            for(int i=0;i<boardButtons.Length;i++)
                if(Over(boardButtons[i],p))return (Action)((int)Action.BoardOff+i);
            return Action.None;
        }
        public void Show(Fall sim,bool shakeEnabled)
        {
            var phase=sim.State;
            bool free=phase!=Fall.Phase.Falling, preparing=phase==Fall.Phase.Aiming;
            aiming.gameObject.SetActive(preparing);
            boardRoot.gameObject.SetActive(preparing&&boardTools);
            layoutRoot.gameObject.SetActive(free&&!boardTools);
            stopped.gameObject.SetActive(phase==Fall.Phase.Stopped);
            shake.gameObject.SetActive(free);
            freeze.gameObject.SetActive(free);
            title.gameObject.SetActive(free);
            if(!free)return;
            shakeLabel.text=shakeEnabled?"F1   Otřesy   zap.":"F1   Otřesy   vyp.";
            freezeLabel.text=sim.HitPause?"F2   Pauza při nárazu   zap.":"F2   Pauza při nárazu   vyp.";
            if(!preparing||!boardTools)return;
            var board=sim.Board;
            int active=board==Fall.BoardPlacement.Off?0:board==Fall.BoardPlacement.Left?1:2;
            for(int i=0;i<boardButtons.Length;i++)
            {
                boardBacks[i].color=i==active?paper:tile;
                boardLabels[i].color=i==active?ink:paper;
            }
            boardHint.text=board==Fall.BoardPlacement.Off?"Přímý pád bez odrazu.":
                !Fall.WouldRebound(board,sim.X)?"Mimo desku. Pád zůstane rovný.":
                Fall.IsOuterSeam(Fall.BoardPreviewX(board,sim.X))?"Odraz míří na slabé místo.":
                    "Odraz míří mimo slabé místo.";
        }
    }
}

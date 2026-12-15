using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // One top-level screen and one input owner. This is intentionally a field
    // service diagram, not a row of shop cards over the falling washer.
    internal sealed class WorkshopView
    {
        const float W=1200,H=760;
        static readonly Vector2 TL=new Vector2(0,1),Centre=new Vector2(.5f,.5f);
        static readonly Color32 Void=new Color32(11,15,27,255),Board=new Color32(23,31,48,255),
            Tile=new Color32(35,47,69,255),Recess=new Color32(16,23,39,255),Trace=new Color32(68,86,118,255),
            Grid=new Color32(31,42,61,255),Paper=new Color32(255,244,221,255),Note=new Color32(186,200,224,255),
            Orange=new Color32(255,163,91,255),Mint=new Color32(137,224,185,255);
        readonly Canvas canvas;
        readonly RectTransform sheet,back,buy;
        readonly Font mono,bold,body;
        readonly Text purse,inspectorSection,inspectorName,inspectorStatus,inspectorDescription,tip,buyLabel;
        readonly Image statusTile,buyTile;
        readonly List<Text> labels=new();
        readonly List<(Image image,WorkshopNode node)> traces=new();
        readonly Node[] nodes=new Node[WorkshopModel.NodeCount];
        bool canBuy;

        sealed class Node
        {
            public RectTransform Rect;
            public Image Frame,Face;
            public Text Status;
        }

        public bool Visible=>canvas&&canvas.gameObject.activeSelf;
        public bool DisplayFontLoaded {get;}
        public bool CanBuy=>canBuy;
        public WorkshopNode Selected {get; private set;}
        public string InspectorStatus=>inspectorStatus.text;
        public string BalanceText=>purse.text;

        public WorkshopView(Camera camera)
        {
            body=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mono=Resources.Load<Font>("DropIt/SpaceMono-Regular");
            bold=Resources.Load<Font>("DropIt/SpaceMono-Bold");
            DisplayFontLoaded=mono&&bold;
            if(!mono)mono=body;
            if(!bold)bold=body;
            var root=new GameObject("Dílna",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=camera;
            canvas.planeDistance=1.5f;
            canvas.sortingOrder=21;
            canvas.pixelPerfect=true;
            var scale=root.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(W,H);
            scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var screen=(RectTransform)root.transform;
            var curtain=Panel(screen,0,0,0,0,"Clona");
            curtain.anchorMin=Vector2.zero;curtain.anchorMax=Vector2.one;
            Ink(curtain,Void);
            sheet=Panel(screen,0,0,W,H,"Montážní list");
            sheet.anchorMin=sheet.anchorMax=sheet.pivot=Centre;

            // Print marks and a large title, rather than a game-engine menu bar.
            Ink(Panel(sheet,24,28,5,71,"Oranžová ryska"),Orange);
            TextAt(sheet,40,22,322,24,18,"DROP IT / SERVISNÍ LIST",mono,Orange);
            TextAt(sheet,38,47,192,60,54,"DÍLNA",bold,Paper);
            TextAt(sheet,243,57,454,44,27,"Úpravy pračky mezi pády",body,Paper);
            var balance=Panel(sheet,796,28,212,69,"Peníze");
            Ink(balance,Tile);
            TextAt(balance,12,8,198,23,18,"ZŮSTATEK",mono,Note);
            purse=TextAt(balance,12,28,198,36,26,"",bold,Orange);
            back=Panel(sheet,1021,28,155,69,"Zpět");
            Ink(back,Tile);
            TextAt(back,0,8,155,32,25,"Zpět",bold,Paper,TextAnchor.MiddleCenter);
            TextAt(back,0,41,155,20,16,"Esc / P",mono,Note,TextAnchor.MiddleCenter);

            var map=Panel(sheet,24,122,812,550,"Schéma");
            Ink(map,Board);
            var info=Panel(sheet,851,122,325,550,"Detail vybrané části");
            Ink(info,Board);
            Ink(Panel(map,0,0,812,2,"Horní okraj"),Trace);
            Ink(Panel(info,0,0,325,2,"Horní okraj"),Trace);
            for(int x=20;x<805;x+=32)Ink(Panel(map,x,63,1,469,"Svislý rastr"),Grid);
            for(int y=66;y<533;y+=32)Ink(Panel(map,20,y,768,1,"Vodorovný rastr"),Grid);
            TextAt(map,20,16,432,32,22,"SCHÉMA / 01",mono,Note);
            TextAt(map,602,17,185,26,17,"SERVISNÍ SÍŤ",mono,Note,TextAnchor.MiddleRight);
            TextAt(map,29,79,220,32,22,"A  MÍŘENÍ",bold,Orange);
            TextAt(map,551,79,236,32,22,"B  MANÉVRY",bold,Orange);
            TextAt(map,294,380,115,29,22,"C  RÁZ",bold,Orange);

            Wire(map,246,171,264,171,WorkshopNode.Insight);
            Wire(map,264,171,264,233,WorkshopNode.Insight);
            Wire(map,264,233,289,233,WorkshopNode.Insight);
            Wire(map,517,233,538,233,WorkshopNode.Nudge);
            Wire(map,538,155,538,233,WorkshopNode.Nudge);
            Wire(map,538,155,551,155,WorkshopNode.Nudge);
            Wire(map,667,204,667,232,WorkshopNode.Transfer,true);
            Wire(map,403,320,403,420,WorkshopNode.Bounce,true);

            AddNode(map,WorkshopNode.Insight,29,114,217,106);
            AddNode(map,WorkshopNode.Nudge,551,108,236,96);
            AddNode(map,WorkshopNode.Transfer,551,232,236,96);
            AddNode(map,WorkshopNode.Bounce,285,420,236,96);
            AddWasher(map,289,144,228,176);

            inspectorSection=TextAt(info,19,21,286,31,19,"",mono,Note);
            inspectorName=TextAt(info,19,61,286,56,33,"",bold,Paper);
            statusTile=Ink(Panel(info,19,131,287,36,"Stav úpravy"),Tile);
            inspectorStatus=TextAt((RectTransform)statusTile.transform,10,1,267,34,19,"",bold,Paper);
            inspectorDescription=TextAt(info,19,195,286,172,26,"",body,Paper,TextAnchor.UpperLeft,true);
            Ink(Panel(info,19,390,287,1,"Dělítko účtu"),Trace);
            buy=Panel(info,19,406,287,59,"Potvrdit úpravu");
            buyTile=Ink(buy,Tile);
            buyLabel=TextAt(buy,0,0,287,59,25,"",bold,Void,TextAnchor.MiddleCenter);
            tip=TextAt(info,19,479,286,54,21,"",body,Note,TextAnchor.UpperLeft,true);

            TextAt(sheet,25,689,720,34,20,"Šipky / Tab   výběr      Enter   potvrdit",mono,Note);
            TextAt(sheet,872,689,302,34,20,"Esc   zpět ke hře",mono,Note,TextAnchor.MiddleRight);
            Close();
        }

        static RectTransform Panel(RectTransform parent,float x,float y,float width,float height,string name)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=TL;
            r.anchoredPosition=new Vector2(x,-y);
            r.sizeDelta=new Vector2(width,height);
            return r;
        }
        static Image Ink(RectTransform rect,Color32 paint)
        {
            var img=rect.gameObject.AddComponent<Image>();img.raycastTarget=false;img.color=paint;
            return img;
        }
        Text TextAt(RectTransform parent,float x,float y,float width,float height,int px,string value,Font face,
            Color32 paint,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
        {
            var label=Panel(parent,x,y,width,height,value.Length>0?value:"Justovaný text").gameObject.AddComponent<Text>();
            label.text=value;label.font=face;label.fontSize=px;label.fontStyle=FontStyle.Normal;
            label.alignment=align;label.color=paint;label.raycastTarget=false;
            label.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            labels.Add(label);
            return label;
        }
        void Wire(RectTransform map,float x0,float y0,float x1,float y1,WorkshopNode id,bool dashed=false)
        {
            bool vertical=x0==x1;
            float length=vertical?Mathf.Abs(y1-y0):Mathf.Abs(x1-x0);
            float x=Mathf.Min(x0,x1),y=Mathf.Min(y0,y1);
            if(!dashed)
            {
                traces.Add((Ink(Panel(map,x-(vertical?1:0),y-(vertical?0:1),
                    vertical?3:length+1,vertical?length+1:3,"Vodič"),Trace),id));
                return;
            }
            for(float q=0;q<length;q+=12)
            {
                float width=Mathf.Min(7,length-q);
                traces.Add((Ink(Panel(map,x+(vertical?-1:q),y+(vertical?q:-1),
                    vertical?3:width,vertical?width:3,"Přerušovaný vodič"),Trace),id));
            }
        }
        Node BuildNode(RectTransform map,WorkshopNode id,float left,float top,float width,float height)
        {
            var r=Panel(map,left,top,width,height,WorkshopModel.Name(id));
            var frame=Ink(r,Trace);
            var face=Ink(Panel(r,3,3,width-6,height-6,"Kryt"),Tile);
            var n=new Node{Rect=r,Frame=frame,Face=face};
            nodes[(int)id]=n;
            return n;
        }
        void AddNode(RectTransform map,WorkshopNode id,float left,float top,float width,float height)
        {
            var node=BuildNode(map,id,left,top,width,height);
            TextAt(node.Rect,13,9,width-26,22,17,WorkshopModel.Code(id).Split('/')[0].Trim(),mono,Note);
            TextAt(node.Rect,13,32,width-26,32,25,WorkshopModel.Name(id),bold,Paper);
            node.Status=TextAt(node.Rect,13,65,width-26,20,17,"",mono,Note);
        }
        void AddWasher(RectTransform map,float left,float top,float width,float height)
        {
            var root=BuildNode(map,WorkshopNode.Washer,left,top,width,height);
            var washer=Panel(root.Rect,38,19,152,119,"Oranžová pračka").gameObject.AddComponent<WorkshopWasher>();
            washer.raycastTarget=false;
            TextAt(root.Rect,0,134,width,34,27,"PRAČKA",bold,Paper,TextAnchor.MiddleCenter);
            TextAt(root.Rect,12,10,35,24,17,"00",mono,Note);
        }
        static string MiniState(WorkshopStatus status)=>status switch
        {
            WorkshopStatus.Planned=>"V PLÁNU",
            WorkshopStatus.FirstDrop=>"PO PRVNÍM PÁDU",
            WorkshopStatus.NotEnough=>$"{RunEconomy.InsightCost} Cr · ZAMČENO",
            WorkshopStatus.Ready=>$"{RunEconomy.InsightCost} Cr · DOSTUPNÝ",
            WorkshopStatus.Owned=>"ODEMČENO",
            WorkshopStatus.Unavailable=>"NEDOSTUPNÉ",
            _=>""
        };
        public void Open(EconomyFlow flow)
        {
            Selected=WorkshopNode.Washer;
            canvas.gameObject.SetActive(true);
            Refresh(flow);
        }
        public void Close()
        {
            canBuy=false;
            if(canvas)canvas.gameObject.SetActive(false);
        }
        public void Dispose()
        {
            if(canvas)Object.Destroy(canvas.gameObject);
        }
        public void Refresh(EconomyFlow flow,bool bought=false)
        {
            var profile=flow.Profile;
            var status=WorkshopModel.Status(Selected,profile,flow.Available);
            canBuy=status==WorkshopStatus.Ready&&flow.CanBuy;
            purse.text=$"{profile.Balance:N0} Cr";
            foreach(var segment in traces)
                segment.image.color=segment.node==Selected?Orange:Trace;
            for(int i=0;i<nodes.Length;i++)
            {
                var node=nodes[i];
                var id=(WorkshopNode)i;
                node.Frame.color=id==Selected?Orange:Trace;
                node.Face.color=id==Selected?Tile:Recess;
                if(!node.Status)continue;
                var state=WorkshopModel.Status(id,profile,flow.Available);
                node.Status.text=MiniState(state);
                node.Status.color=state==WorkshopStatus.Owned?Mint:state==WorkshopStatus.Ready?Orange:Note;
            }
            inspectorSection.text=WorkshopModel.Code(Selected);
            inspectorName.text=WorkshopModel.Name(Selected);
            inspectorDescription.text=WorkshopModel.Description(Selected);
            inspectorStatus.text=status switch
            {
                WorkshopStatus.Base=>"VÝCHOZÍ STROJ",
                WorkshopStatus.FirstDrop or WorkshopStatus.NotEnough=>"ZAMČENO",
                _=>MiniState(status)
            };
            var active=status==WorkshopStatus.Ready;
            var owned=status==WorkshopStatus.Owned;
            statusTile.color=active?Orange:Tile;
            inspectorStatus.color=active?Void:owned?Mint:Paper;
            buy.gameObject.SetActive(canBuy);
            buyTile.color=Orange;
            buyLabel.text=$"Koupit za {RunEconomy.InsightCost} Cr";
            tip.text=status switch
            {
                WorkshopStatus.Base=>"Pád začíná až po návratu ze schématu.",
                WorkshopStatus.Planned=>"V tomto buildu nejde koupit.",
                WorkshopStatus.FirstDrop=>"Nejdřív dokonči první pád.",
                WorkshopStatus.NotEnough=>$"Chybí {RunEconomy.InsightCost-profile.Balance} Cr.",
                WorkshopStatus.Owned=>bought?"Zaplaceno. Průsvit uvidíš při míření.":"Aktivní při míření.",
                WorkshopStatus.Unavailable=>"Nelze načíst nebo zapsat účet.",
                _=>"Trvalé odemčení pro další pády."
            };
        }

        // All nodes have fixed top-left anchors inside a fitted canvas. The
        // transform is independent of the moving camera and offline captures.
        Rect Pixels(RectTransform item)
        {
            float scale=canvas.scaleFactor;
            if(item==sheet)
            {
                var size=new Vector2(W,H)*scale;
                return new Rect(canvas.pixelRect.center-size*.5f,size);
            }
            var parent=Pixels((RectTransform)item.parent);
            var left=parent.xMin+item.anchoredPosition.x*scale;
            var top=parent.yMax+item.anchoredPosition.y*scale;
            var extent=item.sizeDelta*scale;
            return new Rect(left,top-extent.y,extent.x,extent.y);
        }
        public Vector2 NodeCentre(WorkshopNode node)=>Pixels(nodes[(int)node].Rect).center;
        public Vector2 BuyCentre=>Pixels(buy).center;
        public Vector2 BackCentre=>Pixels(back).center;

        public WorkshopIntent Input(EconomyFlow flow,WorkshopCommand command,Vector2 mouse,bool press)
        {
            if(!Visible)return WorkshopIntent.None;
            if(command==WorkshopCommand.Toggle||command==WorkshopCommand.Back||
                (press&&Pixels(back).Contains(mouse)))return WorkshopIntent.Close;
            if(command==WorkshopCommand.Confirm||(press&&canBuy&&Pixels(buy).Contains(mouse)))
                return canBuy?WorkshopModel.Confirm(Selected,flow.Profile,flow.Available):WorkshopIntent.None;
            var target=WorkshopModel.Move(Selected,command);
            if(press)
                for(int i=0;i<nodes.Length;i++)
                    if(Pixels(nodes[i].Rect).Contains(mouse)){target=(WorkshopNode)i;break;}
            if(target!=Selected){Selected=target;Refresh(flow);}
            return WorkshopIntent.None;
        }

        public bool Fits(out string detail)
        {
            detail="";
            if(!Visible)return true;
            var bounds=canvas.pixelRect;
            foreach(var label in labels)
            {
                if(!label.gameObject.activeInHierarchy)continue;
                bool wrapping=label.horizontalOverflow==HorizontalWrapMode.Wrap;
                float have=wrapping?label.rectTransform.rect.height:label.rectTransform.rect.width;
                float need=wrapping?label.preferredHeight:label.preferredWidth;
                var pixels=Pixels(label.rectTransform);
                if(need>have+.6f)
                {detail=$"'{label.text}' {(wrapping?"height":"width")} {need:F1}>{have:F1}";return false;}
                if(pixels.xMin<bounds.xMin||pixels.yMin<bounds.yMin||pixels.xMax>bounds.xMax||pixels.yMax>bounds.yMax)
                {detail=$"'{label.text}' rect {pixels}, bounds {bounds}";return false;}
            }
            return true;
        }

        public bool FontHasCzech
        {
            get
            {
                const string Czech="ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽáčďéěíňóřšťúůýž";
                // Dynamic fonts may not yet have glyphs in the Unity atlas.
                mono.RequestCharactersInTexture(Czech,24);
                bold.RequestCharactersInTexture(Czech,24);
                body.RequestCharactersInTexture(Czech,24);
                foreach(char ch in Czech)
                    if(!mono.HasCharacter(ch)||!bold.HasCharacter(ch)||!body.HasCharacter(ch))return false;
                return true;
            }
        }
    }
}

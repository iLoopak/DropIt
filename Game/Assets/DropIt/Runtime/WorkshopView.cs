using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Same modal input owner and ledger contract; the service print is art,
    // a large real washer, and only the four genuinely inspectable nodes.
    internal sealed class WorkshopView
    {
        const float W=1200,H=800;
        static readonly Vector2 TL=new(0,1),Centre=new(.5f,.5f);
        static readonly Color32 Cobalt=new(17,40,192,255),Navy=new(18,14,57,255),
            Cream=new(255,244,220,255),Linen=new(255,235,204,255),Note=new(213,218,245,255),
            Orange=new(255,156,84,255),Hover=new(255,192,123,255),Amber=new(255,207,129,255),
            Mint=new(156,241,199,255),Rust=new(126,46,22,255),Field=new(49,32,55,255);
        readonly Canvas canvas;
        readonly RectTransform sheet,back,buy,curtain,heroArt,skipHint;
        readonly Camera lens;
        readonly WorkshopPaperBreak paper;
        readonly Vector2 heroHome;
        Vector3 cameraHome,cameraFocus;
        float startingSize;
        double started;
        bool heldCamera;
        readonly Font mono,bold,body;
        readonly Text purse,inspectorSection,inspectorName,inspectorStatus,inspectorDescription,tip,buyLabel,confirmHint;
        readonly Image buyPaint;
        readonly WorkshopInk backEdge,rootPlate,rootFocus;
        readonly List<Text> labels=new();
        readonly Node[] nodes=new Node[WorkshopModel.NodeCount];
        readonly WorkshopInk[] paths=new WorkshopInk[WorkshopModel.NodeCount];
        bool canBuy;

        sealed class Node
        {
            public RectTransform Target;
            public Text Title,Status;
            public WorkshopInk Halo,Focus;
        }

        public bool Visible=>canvas&&canvas.gameObject.activeSelf;
        public bool DisplayFontLoaded {get;}
        public bool Entering {get; private set;}
        public bool PosterAssetsLoaded {get;}
        public bool CanBuy=>canBuy;
        public WorkshopNode Selected {get; private set;}
        public string InspectorStatus=>inspectorStatus.text;
        public string BalanceText=>purse.text;

        public WorkshopView(Camera camera)
        {
            lens=camera;
            body=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mono=Resources.Load<Font>(ReceiptTypography.RegularKey);
            bold=Resources.Load<Font>(ReceiptTypography.BoldKey);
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
            curtain=Panel(screen,0,0,0,0,"Kobalt");
            curtain.anchorMin=Vector2.zero;curtain.anchorMax=Vector2.one;
            Ink(curtain,Cobalt);
            sheet=Panel(screen,0,0,W,H,"Servisní plakát");
            sheet.anchorMin=sheet.anchorMax=sheet.pivot=Centre;

            var print=Resources.Load<Texture2D>("DropIt/Workshop-Poster");
            var hero=Resources.Load<Texture2D>("DropIt/Workshop-Washer");
            PosterAssetsLoaded=print&&hero;
            if(print)
                TextureAt(Panel(sheet,0,0,W,H,"Orientační tisk"),print);
            else
                Ink(Panel(sheet,28,625,1144,117,"Servisní pásek"),Linen);

            Route(WorkshopNode.Insight,new(116,330),new(219,430),new(286,381),new(444,369));
            Route(WorkshopNode.Nudge,new(866,235),new(813,204),new(800,228),new(741,267));
            Route(WorkshopNode.Transfer,new(908,274),new(915,295),new(911,317),new(907,335));
            Route(WorkshopNode.Bounce,new(827,507),new(787,460),new(771,474),new(713,484));

            if(hero)
            {
                heroArt=Panel(sheet,346,107,533,533,"Studio · herní pračka");
                TextureAt(heroArt,hero);
            }
            else
            {
                heroArt=Panel(sheet,402,198,394,335,"Záložní kresba");
                heroArt.gameObject.AddComponent<WorkshopWasher>().raycastTarget=false;
            }
            heroHome=heroArt.anchoredPosition;

            var washer=Panel(sheet,401,165,406,433,"Výchozí pračka");
            rootPlate=MarkAt(sheet,497,551,231,39,"Štítek stroje",WorkshopInk.Mark.Nameplate,Navy);
            rootFocus=MarkAt(sheet,729,561,14,18,"Zaměření pračky",WorkshopInk.Mark.Notch,Orange);
            var washerName=TextAt(sheet,509,552,203,37,25,"00 / PRAČKA",bold,Cream,TextAnchor.MiddleCenter);
            nodes[(int)WorkshopNode.Washer]=new Node{Target=washer,Title=washerName};
            AddNode(WorkshopNode.Insight,48,247,299,107,88,300,144,250,195);
            AddNode(WorkshopNode.Nudge,862,181,313,107,904,235,954,192,221);
            AddNode(WorkshopNode.Transfer,865,321,312,110,907,374,955,333,221);
            AddNode(WorkshopNode.Bounce,814,476,359,108,858,529,908,490,255);

            TextAt(sheet,37,19,351,35,19,"DROP IT / SERVISNÍ PLAKÁT",mono,Cream);
            TextAt(sheet,33,49,258,84,76,"DÍLNA",bold,Cream);
            TextAt(sheet,291,91,352,39,20,"ÚPRAVY PRO DALŠÍ PÁD",mono,Note);
            TextAt(sheet,853,33,176,28,18,"ZŮSTATEK",mono,Note);
            purse=TextAt(sheet,851,61,173,39,32,"",bold,Cream);
            back=Panel(sheet,1036,40,136,59,"Zpět");
            backEdge=MarkAt(back,0,0,136,59,"Tisková linka",WorkshopInk.Mark.Back,Note);
            TextAt(back,12,0,68,59,25,"Zpět",bold,Cream);
            TextAt(back,86,0,44,59,18,"Esc",bold,Amber);

            inspectorSection=TextAt(sheet,62,634,269,29,18,"",mono,Rust);
            inspectorName=TextAt(sheet,61,660,282,45,36,"",bold,Navy);
            inspectorStatus=TextAt(sheet,63,708,269,27,19,"",bold,Rust);
            inspectorDescription=TextAt(sheet,357,641,546,91,25,"",body,Field,TextAnchor.MiddleLeft,true);

            buy=Panel(sheet,940,641,212,62,"Potvrdit úpravu");
            buyPaint=Ink(buy,Orange);
            buyLabel=TextAt(buy,0,0,212,62,22,"",bold,Navy,TextAnchor.MiddleCenter);
            tip=TextAt(sheet,940,637,212,92,23,"",body,Rust,TextAnchor.MiddleLeft,true);
            TextAt(sheet,140,756,330,38,21,"Šipky / Tab: výběr",mono,Cream);
            confirmHint=TextAt(sheet,493,756,291,38,20,"Enter: potvrdit",mono,Note,TextAnchor.MiddleCenter);
            TextAt(sheet,901,756,171,38,19,"Esc / P: zpět",mono,Cream);
            var paperRect=Panel(screen,0,0,0,0,"Protržení výkresu");
            paperRect.anchorMin=Vector2.zero;paperRect.anchorMax=Vector2.one;
            paper=paperRect.gameObject.AddComponent<WorkshopPaperBreak>();
            paper.raycastTarget=false;paperRect.gameObject.SetActive(false);
            skipHint=Panel(screen,-120,18,240,40,"Přeskočení vstupu");
            skipHint.anchorMin=skipHint.anchorMax=new Vector2(.5f,0);
            skipHint.anchoredPosition=new Vector2(-120,56);
            Ink(skipHint,Navy);
            // Separate from the laid-out poster; it is only visible mid-entry.
            var hint=TextAt(skipHint,0,0,240,40,19,"Esc / P: přeskočit",mono,Cream,TextAnchor.MiddleCenter);
            labels.Remove(hint);skipHint.gameObject.SetActive(false);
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
        static void TextureAt(RectTransform rect,Texture2D texture)
        {
            var img=rect.gameObject.AddComponent<RawImage>();
            img.raycastTarget=false;img.texture=texture;
        }
        Text TextAt(RectTransform parent,float x,float y,float width,float height,int px,string value,Font face,
            Color32 paint,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
        {
            var label=Panel(parent,x,y,width,height,value.Length>0?value:"Justovaný text").gameObject.AddComponent<Text>();
            label.text=value;label.font=face;label.fontSize=px;label.fontStyle=FontStyle.Normal;label.supportRichText=false;
            label.alignment=align;label.color=paint;label.raycastTarget=false;
            label.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            labels.Add(label);
            return label;
        }
        static WorkshopInk MarkAt(RectTransform parent,float x,float y,float w,float h,string name,
            WorkshopInk.Mark kind,Color color,Vector2[] path=null)
        {
            var ink=Panel(parent,x,y,w,h,name).gameObject.AddComponent<WorkshopInk>();
            ink.raycastTarget=false;ink.color=color;ink.SetMark(kind,path);
            return ink;
        }
        void Route(WorkshopNode node,params Vector2[] points)
        {
            var path=MarkAt(sheet,0,0,W,H,"Vybraná cesta",WorkshopInk.Mark.Route,Amber,points);
            path.SetDash(true);path.gameObject.SetActive(false);
            paths[(int)node]=path;
        }
        void AddNode(WorkshopNode id,float left,float top,float width,float height,float px,float py,float x,float y,float textWidth)
        {
            var r=Panel(sheet,left,top,width,height,WorkshopModel.Name(id));
            var halo=MarkAt(sheet,px-46,py-46,92,92,"Obrys",WorkshopInk.Mark.Halo,Note);
            var focus=MarkAt(sheet,px-48,py-48,96,96,"Zaměření",WorkshopInk.Mark.Focus,Amber);
            TextAt(sheet,x,y,textWidth,28,19,WorkshopModel.Code(id),mono,Note);
            var title=TextAt(sheet,x,y+30,textWidth,43,29,WorkshopModel.Name(id),bold,Cream);
            var status=TextAt(sheet,x,y+72,textWidth,26,19,"",mono,Note);
            nodes[(int)id]=new Node{Target=r,Title=title,Status=status,Halo=halo,Focus=focus};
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
        public void Open(EconomyFlow flow,bool animate=false,Vector3 focus=default)
        {
            Selected=WorkshopNode.Washer;
            canvas.gameObject.SetActive(true);
            Refresh(flow);
            if(!animate||!lens||!lens.orthographic||!PosterAssetsLoaded)return;

            // Visible is already true here, so all gameplay input and sim ticks
            // are fenced before even the first camera-only frame.
            cameraHome=lens.transform.position;
            startingSize=lens.orthographicSize;
            var forward=lens.transform.forward;
            float distance=Vector3.Dot(focus-cameraHome,forward);
            cameraFocus=focus-forward*distance;
            started=Time.unscaledTimeAsDouble;
            Entering=heldCamera=true;
            curtain.gameObject.SetActive(false);
            sheet.gameObject.SetActive(false);
            skipHint.gameObject.SetActive(true);
        }
        void ReleaseLens()
        {
            if(!heldCamera)return;
            heldCamera=false;
            if(!lens)return;
            lens.transform.position=cameraHome;
            lens.orthographicSize=startingSize;
        }
        void SetPortrait(float extra)
        {
            heroArt.localScale=Vector3.one*(1+extra);
            var size=heroArt.sizeDelta;
            heroArt.anchoredPosition=heroHome+new Vector2(-size.x,size.y)*(.5f*extra);
        }
        void StepEntry()
        {
            var frame=WorkshopEntryTiming.At(Time.unscaledTimeAsDouble-started);
            if(frame.Stage==EntryStage.Approach)
            {
                if(!lens){FinishEntry();return;}
                lens.transform.position=Vector3.Lerp(cameraHome,cameraFocus,frame.Magnification);
                // Zoom, without rotating, changing target, or re-simulating the washer.
                lens.orthographicSize=Mathf.Lerp(startingSize,2.38f,frame.Magnification);
            }
            else if(frame.Stage==EntryStage.Tear)
            {
                curtain.gameObject.SetActive(true);
                sheet.gameObject.SetActive(true);
                ReleaseLens(); // fully behind the poster from this frame onward
                paper.gameObject.SetActive(true);
                paper.Reveal(frame.Aperture,frame.Debris);
                float settle=1-frame.Aperture;
                SetPortrait(.18f*settle*settle);
            }
            else FinishEntry();
        }
        void FinishEntry()
        {
            if(!Entering)return;
            Entering=false;
            ReleaseLens();
            curtain.gameObject.SetActive(true);
            sheet.gameObject.SetActive(true);
            paper.gameObject.SetActive(false);
            skipHint.gameObject.SetActive(false);
            SetPortrait(0);
        }
        public void Close()
        {
            FinishEntry();
            canBuy=false;
            if(canvas)canvas.gameObject.SetActive(false);
        }
        public void Dispose()
        {
            // If a playtest is closed mid-zoom, no camera property is left changed.
            FinishEntry();
            if(canvas)Object.Destroy(canvas.gameObject);
        }
        public void Refresh(EconomyFlow flow,bool bought=false)
        {
            var profile=flow.Profile;
            var status=WorkshopModel.Status(Selected,profile,flow.Available);
            canBuy=status==WorkshopStatus.Ready&&flow.CanBuy;
            purse.text=ReceiptTypography.Credits(profile.Balance);
            purse.fontSize=purse.text.Length>9?22:32;

            previousHover=null;
            VisualFocus(profile,flow.Available,null);
            inspectorSection.text=WorkshopModel.Code(Selected);
            inspectorName.text=WorkshopModel.Name(Selected);
            inspectorDescription.text=WorkshopModel.Description(Selected);
            inspectorStatus.text=status switch
            {
                WorkshopStatus.Base=>"VÝCHOZÍ STROJ",
                WorkshopStatus.FirstDrop or WorkshopStatus.NotEnough=>"ZAMČENO",
                _=>MiniState(status)
            };
            // The context strip's state stays truthful independent of mouse hover.
            inspectorStatus.color=status==WorkshopStatus.Owned?new Color32(23,87,68,255):Rust;
            buy.gameObject.SetActive(canBuy);
            confirmHint.gameObject.SetActive(canBuy);
            buyPaint.color=Orange;
            buyLabel.text=$"Koupit za {RunEconomy.InsightCost} Cr";
            tip.text=status switch
            {
                WorkshopStatus.Base=>"Vyber úpravu ve schématu.",
                WorkshopStatus.Planned=>"Zatím není k dispozici.",
                WorkshopStatus.FirstDrop=>"Nejdřív dokonči první pád.",
                WorkshopStatus.NotEnough=>$"Chybí {RunEconomy.InsightCost-profile.Balance} Cr.",
                WorkshopStatus.Owned=>bought?"Zaplaceno. Zkus míření.":"Aktivní při míření.",
                WorkshopStatus.Unavailable=>"Účet se nenačetl.",
                _=>""
            };
            tip.gameObject.SetActive(!canBuy);
        }
        void VisualFocus(EconomyProfile profile,bool available,WorkshopNode? hover)
        {
            bool washer=Selected==WorkshopNode.Washer;
            Show(rootFocus,washer);
            rootPlate.color=washer?Orange:hover==WorkshopNode.Washer?Hover:Navy;
            nodes[0].Title.color=washer||hover==WorkshopNode.Washer?Navy:Cream;
            for(int i=1;i<nodes.Length;i++)
            {
                var id=(WorkshopNode)i;
                var node=nodes[i];
                var status=WorkshopModel.Status(id,profile,available);
                bool selected=Selected==id;
                bool owned=status==WorkshopStatus.Owned;
                bool linked=selected||(id==WorkshopNode.Nudge&&Selected==WorkshopNode.Transfer);
                var path=paths[i];
                Show(path,linked||owned);
                path.SetDash(!owned);
                path.color=owned?Mint:Amber;
                Show(node.Focus,selected);
                Show(node.Halo,owned||hover==id);
                node.Halo.color=owned?Mint:Note;
                node.Title.color=selected||hover==id||status!=WorkshopStatus.Planned?Cream:Note;
                node.Status.color=owned?Mint:status==WorkshopStatus.Ready?Amber:Note;
                var text=MiniState(status);
                if(node.Status.text!=text)node.Status.text=text;
            }
        }
        static void Show(Graphic item,bool visible)
        {
            if(item.gameObject.activeSelf!=visible)item.gameObject.SetActive(visible);
        }

        // All targets have fixed anchors inside the fitted canvas. Input is
        // independent of the scene camera's projection and offscreen captures.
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
        public Vector2 NodeCentre(WorkshopNode node)=>Pixels(nodes[(int)node].Target).center;
        public Vector2 BuyCentre=>Pixels(buy).center;
        public Vector2 BackCentre=>Pixels(back).center;

        public WorkshopIntent Input(EconomyFlow flow,WorkshopCommand command,Vector2 mouse,bool press)
        {
            if(!Visible)return WorkshopIntent.None;
            if(Entering)
            {
                if(command==WorkshopCommand.Back||command==WorkshopCommand.Toggle)FinishEntry();
                else StepEntry();
                // Consume even the last animation frame, whether it finishes
                // itself or the player pressed Esc/P. No early buy/drop/retry.
                return WorkshopIntent.None;
            }
            bool overBack=Pixels(back).Contains(mouse),overBuy=canBuy&&Pixels(buy).Contains(mouse);
            if(command==WorkshopCommand.Toggle||command==WorkshopCommand.Back||(press&&overBack))
                return WorkshopIntent.Close;
            if(command==WorkshopCommand.Confirm||(press&&overBuy))
                return canBuy?WorkshopModel.Confirm(Selected,flow.Profile,flow.Available):WorkshopIntent.None;
            var target=WorkshopModel.Move(Selected,command);
            WorkshopNode? hover=null;
            for(int i=0;i<nodes.Length;i++)
                if(Pixels(nodes[i].Target).Contains(mouse)){hover=(WorkshopNode)i;break;}
            if(press&&hover.HasValue)target=hover.Value;
            if(target!=Selected){Selected=target;Refresh(flow);}
            if(hover!=previousHover)
            {
                previousHover=hover;
                VisualFocus(flow.Profile,flow.Available,hover);
            }
            backEdge.color=overBack?Hover:Note;
            buyPaint.color=overBuy?Hover:Orange;
            return WorkshopIntent.None;
        }
        WorkshopNode? previousHover;

        public bool Fits(out string detail)
        {
            detail="";
            if(!Visible)return true;
            if(!PosterAssetsLoaded){detail="Chybí tisk nebo render pračky.";return false;}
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
                if(pixels.xMin<bounds.xMin-.05f||pixels.yMin<bounds.yMin-.05f||
                    pixels.xMax>bounds.xMax+.05f||pixels.yMax>bounds.yMax+.05f)
                {detail=$"'{label.text}' rect {pixels}, bounds {bounds}";return false;}
            }
            return true;
        }

        public bool FontHasCzech
        {
            get
            {
                const string Czech="ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽáčďéěíňóřšťúůýž";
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

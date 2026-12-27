using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // All buttons share a single hit-test pass so a UI press can never drop the load.
    internal sealed partial class Hud
    {
        public enum Action { None, Aim, Retry, Shake, Freeze, NewLayout, Charge, BoardOff, BoardLeft, BoardRight, FastStart }
        readonly Camera cam;
        readonly Canvas canvas;
        readonly Font font;
        readonly TowerSkyBackdrop skyline;
        readonly RectTransform aiming, stopped, title, shake, freeze, retry, aim, boardRoot, newLayout, layoutRoot;
        readonly bool boardTools,upperGuide;
        readonly RectTransform towerStrip;
        readonly Text towerTitle,towerLegend,depthResult,flightPlace,flightZone;
        const int VisibleRows=UpperTower.TrialCount;
        const int RowStep=21;
        readonly Text[] towerLabels=new Text[VisibleRows], metres=new Text[VisibleRows];
        readonly RectTransform[] towerBars=new RectTransform[VisibleRows];
        readonly Image[] towerDecks=new Image[VisibleRows];
        readonly Image[,] towerSeams=new Image[VisibleRows,TowerStack.Lanes];
        readonly RectTransform[] supports=new RectTransform[VisibleRows];
        readonly int stripHeight;
        readonly int[] guideStoreys=new int[VisibleRows];
        int flightStorey=-1;
        string flightOpening;
        public int GuideStorey(int row)=>guideStoreys[row];
        internal void SplashSurface(bool visible)=>canvas.enabled=visible;
        public string FlightLabel=>flightPlace.gameObject.activeSelf?flightPlace.text:"";
        public int GuideRows {get; private set;}
        public string FloorDepthLabel(int row)=>metres[row].text;
        public string StopLabel=>depthResult.text;
        readonly RectTransform alignment, pickupDot, deepPickupDot, pickupPreview, chargePanel;
        readonly Text pickupPreviewTitle,pickupPreviewNote,chargeTitle,chargeNote;
        readonly Image pickupDotPaint,deepPickupPaint,chargePaper;
        bool chargeClickable;
        public bool ChargeVisible=>chargePanel.gameObject.activeSelf;
        public bool PreviewVisible=>pickupPreview.gameObject.activeSelf;
        internal bool PickupGuideVisible(int i)=>(i==0?pickupDot:deepPickupDot).gameObject.activeInHierarchy;
        internal Vector2 PickupGuidePosition(int i)=>(i==0?pickupDot:deepPickupDot).anchoredPosition;
        TowerStack diagrammed;
        public bool DeveloperBadge {get;}
        internal float UiScale=>canvas.scaleFactor;
        readonly bool campaignResult;
        readonly RectTransform[] boardButtons=new RectTransform[3];
        readonly Image[] boardBacks=new Image[3];
        readonly Text[] boardLabels=new Text[3];
        readonly Text boardHint;
        readonly Text shakeLabel, freezeLabel;
        readonly RectTransform fastPanel;
        readonly Text fastTitle,fastNote;
        readonly Image fastBack;
        internal bool FastStartVisible=>fastPanel&&fastPanel.gameObject.activeSelf;
        internal string FastStartLabel=>fastTitle?fastTitle.text:"";
        readonly Color ink=new Color32(9,36,239,255), paper=new Color32(255,244,220,255);
        readonly Color dim=new Color32(194,210,255,255);
        readonly Color tile=new Color32(40,54,211,255);
        readonly Color gold=new Color32(255,195,102,255);
        readonly Color brassInk=new Color32(43,27,19,255);
        static readonly Vector2 TL=new Vector2(0,1),TR=Vector2.one,BL=Vector2.zero,BR=new Vector2(1,0);

        public Hud(Camera lens,bool showBoardTools,bool developerMass,bool showUpperGuide,TowerSkyBackdrop skyline=null,
            bool showFastStart=false,bool inkHud=false,bool reducedMotion=false,bool forkLesson=false,bool showSurvey=false)
        {
            cam=lens;
            campaignResult=showSurvey;
            this.skyline=skyline;
            upperGuide=showUpperGuide;
            stripHeight=upperGuide?64+VisibleRows*RowStep:238;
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
            var position=Panel(parent,TL,40,-35,235,65);
            flightPlace=Label(position,"",0,28,235,35,23,paper);
            flightZone=Label(position,"",0,2,235,28,16,dim);
            var logo=Label(title,"DROP IT!",0,0,234,64,43,paper);
            logo.fontStyle=FontStyle.BoldAndItalic;
            var bar=Panel(title,BL,2,-1,174,4);
            var barInk=bar.gameObject.AddComponent<Image>();
            barInk.color=paper;
            skyline?.Protect(barInk,thin:true);
            aiming=Panel(parent,BL,40,44,295,99);
            Label(aiming,forkLesson?"Vyber dráhu a pusť.":"Podrž, táhni, pusť.",0,44,292,47,26,paper);
            Label(aiming,forkLesson?"1 / 2   dvě startovní dráhy":"A / D    posun",1,20,255,31,17,dim);
            Label(aiming,"Mezerník    pustit",1,-6,255,31,17,dim);
            stopped=Panel(parent,BL,40,44,238,140);
            retry=Button(stopped,"Znovu","R",69);
            aim=Button(stopped,"Zamířit","Mezerník",0);
            depthResult=Label(stopped,"",1,132,260,34,19,paper);
            depthResult.gameObject.SetActive(upperGuide);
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
            Label(newLayout,showSurvey?"Jiná věž":"Nový pokus",14,0,236,48,20,ink);
            towerStrip=Panel(parent,TL,40,-153,upperGuide?248:204,stripHeight);
            towerTitle=Label(towerStrip,"",0,stripHeight-36,204,28,upperGuide?19:17,paper);
            for(int i=0;i<towerLabels.Length;i++)
            {
                int y=-46-i*RowStep;
                towerBars[i]=Panel(towerStrip,TL,93,y,102,18);
                towerDecks[i]=Panel(towerBars[i],BL,0,7,102,3).gameObject.AddComponent<Image>();
                towerDecks[i].color=dim;
                skyline?.Protect(towerDecks[i],thin:true);
                towerLabels[i]=Label(towerStrip,"",0,stripHeight+y-18,91,18,upperGuide?15:14,paper);
                metres[i]=Label(towerStrip,"",199,stripHeight+y-18,49,18,14,dim,TextAnchor.MiddleRight);
                metres[i].gameObject.SetActive(upperGuide);
                supports[i]=Panel(towerBars[i],BL,0,5,16,7);
                supports[i].gameObject.AddComponent<Image>().color=ink;
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                {
                    float x=51+(float)TowerStack.LaneX(lane)*16;
                    var mark=Panel(towerBars[i],BL,x-6,5,12,7).gameObject.AddComponent<Image>();
                    mark.color=new Color32(255,195,102,255);
                    skyline?.Protect(mark,thin:true);
                    towerSeams[i,lane]=mark;
                }
            }
            towerLegend=Label(towerStrip,upperGuide?"Žlutá: spára   ·   Tmavá: výztuha":
                "Žlutá: spára  •  Tmavá: výztuha",0,25,upperGuide?248:206,19,upperGuide?14:12,dim);
            alignment=Panel(towerStrip,TL,144,-43,2,125);
            alignment.gameObject.AddComponent<Image>().color=new Color32(255,112,38,195);
            pickupDot=Panel(towerStrip,TL,144,-84,8,8);
            pickupDot.pivot=new Vector2(.5f,.5f);
            pickupDot.localRotation=Quaternion.Euler(0,0,45);
            pickupDotPaint=pickupDot.gameObject.AddComponent<Image>();
            skyline?.Protect(pickupDotPaint,thin:true);
            deepPickupDot=Panel(towerStrip,TL,144,-84,8,8);
            deepPickupDot.pivot=pickupDot.pivot;
            deepPickupDot.localRotation=pickupDot.localRotation;
            deepPickupPaint=deepPickupDot.gameObject.AddComponent<Image>();
            skyline?.Protect(deepPickupPaint,thin:true);
            pickupPreview=Panel(parent,BR,-36,139,264,57);
            pickupPreviewTitle=Label(pickupPreview,"Závaží +30 %",0,28,264,26,17,gold);
            pickupPreviewNote=Label(pickupPreview,"",0,-2,264,27,14,dim);
            chargePanel=Panel(parent,BR,-36,111,264,57);
            chargePaper=chargePanel.gameObject.AddComponent<Image>();
            chargeTitle=Label(chargePanel,"",14,24,237,29,18,brassInk);
            chargeNote=Label(chargePanel,"",14,4,237,23,14,brassInk);
            if(showFastStart||showSurvey)
            {
                // Lower right, above New layout. Never over the campaign wallet/Průsvit.
                fastPanel=showSurvey?Panel(parent,BR,-36,146,264,58):Panel(parent,TR,-36,-127,242,58);
                fastBack=fastPanel.gameObject.AddComponent<Image>();
                fastTitle=Label(fastPanel,"",12,29,220,25,18,paper);
                fastTitle.fontStyle=FontStyle.Bold;
                fastNote=Label(fastPanel,"",12,6,220,20,14,dim);
                fastPanel.gameObject.SetActive(false);
            }
            if(developerMass)
            {
                var badge=Panel(parent,TL,40,-114,115,28);
                badge.gameObject.AddComponent<Image>().color=paper;
                Label(badge,"DEV · PRŮRAZ",0,0,115,28,13,ink,TextAnchor.MiddleCenter);
            }
            if(inkHud)DressInk(parent,logo,reducedMotion,forkLesson);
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
            if(color==paper||color==dim||color==gold)skyline?.Protect(text);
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
                command==Action.Freeze?freeze:command==Action.NewLayout?newLayout:command==Action.Charge?chargePanel:command==Action.FastStart?fastPanel:
                boardButtons[(int)command-(int)Action.BoardOff];
            return RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(r.rect.center));
        }
        public Action Click(Vector2 p)
        {
            if(Over(shake,p))return Action.Shake;
            if(Over(freeze,p))return Action.Freeze;
            if(Over(retry,p))return Action.Retry;
            if(Over(aim,p))return Action.Aim;
            if(Over(newLayout,p))return Action.NewLayout;
            if(chargeClickable&&Over(chargePanel,p))return Action.Charge;
            if(FastStartVisible&&Over(fastPanel,p))return Action.FastStart;
            for(int i=0;i<boardButtons.Length;i++)
                if(Over(boardButtons[i],p))return (Action)((int)Action.BoardOff+i);
            return Action.None;
        }
        public bool GuideFits()
        {
            // For a fixed 12-row proof the bottom legend and deepest label
            // must both be on screen, left of the central cutaway.
            if(!towerStrip.gameObject.activeSelf||GuideRows<=0)return false;
            var legend=towerLegend.rectTransform;
            var row=metres[GuideRows-1].rectTransform;
            var l=RectTransformUtility.WorldToScreenPoint(cam,legend.TransformPoint(legend.rect.min));
            var r=RectTransformUtility.WorldToScreenPoint(cam,row.TransformPoint(row.rect.max));
            var top=RectTransformUtility.WorldToScreenPoint(cam,towerStrip.TransformPoint(towerStrip.rect.max));
            return l.x>=0&&l.y>=0&&top.y<=Screen.height&&r.x<=Screen.width*.28f&&r.y>l.y;
        }
        void TowerGuide(Fall sim,bool active)
        {
            var tower=sim.Stack;
            towerStrip.gameObject.SetActive(active&&tower!=null);
            if(tower==null||!active)return;
            // Keep the 12-row legend readable down to 640×480; avoid growing
            // the rest of the HUD over the washer when the window is small.
            float scale=upperGuide?Mathf.Max(1f,Mathf.Min(1.30f,.58f/Mathf.Max(.01f,canvas.scaleFactor))):1f;
            towerStrip.localScale=Vector3.one*scale;
            if(!ReferenceEquals(tower,diagrammed))
            {
                diagrammed=tower;
                bool mixed=UpperTower.IsMixed(tower);
                var lesson=tower.Fork;
                var journey=tower.Campaign;
                towerTitle.text=journey!=null?"CESTA K JÁDRU":lesson.Enabled?"ZKUŠEBNÍ ŘEZ":mixed?"ŘEZ · 24 PATER":upperGuide?"ŘEZ VĚŽÍ":
                    tower.Recipe==TowerRecipe.HotelLed?"ŘEZ HOTELEM":"ŘEZ KANCELÁŘEMI";
                int rows=0;
                int previewCount=lesson.Enabled?lesson.Gate+1:tower.FloorCount;
                for(int at=0;at<previewCount&&rows<guideStoreys.Length;at++)
                {
                    bool spotlight=journey!=null?journey.Preview(at,tower):
                        !mixed||at<2||tower[at].Material!=FloorMaterial.Plaster||tower[at].Section!=tower[at-1].Section;
                    if(spotlight)guideStoreys[rows++]=at;
                }
                GuideRows=rows;
                for(int i=0;i<towerBars.Length;i++)
                {
                    bool show=i<rows;
                    towerLabels[i].gameObject.SetActive(show);
                    towerBars[i].gameObject.SetActive(show);
                    metres[i].gameObject.SetActive(show&&upperGuide);
                    if(!show)continue;
                    int at=guideStoreys[i];
                    var f=tower[at];
                    bool catchFloor=f.Material==FloorMaterial.Terminal;
                    bool warmup=at<(lesson.Enabled?lesson.Gate:2);
                    towerLabels[i].text=warmup?(InkPilot?"Volný":"Volný průraz"):
                        lesson.Enabled&&at==lesson.Gate?"Výztuha":mixed&&f.Section!=tower[at-1].Section&&
                        !catchFloor?ZoneLabel(f.Section):f.Role switch
                    {
                        FloorRole.Workplace=>"Kancelář",FloorRole.Meeting=>"Jednání",FloorRole.Guest=>"Pokoj",
                        FloorRole.Dining=>"Restaurace",FloorRole.Residential=>"Byt",FloorRole.Arrival=>upperGuide?"Záchyt":"Přízemí",
                        FloorRole.Leadership=>upperGuide?"Vedení":"Zázemí",
                        FloorRole.Lounge=>upperGuide?"Salonek":"Zázemí",_=>"Zázemí"
                    };
                    if(journey!=null&&!warmup)
                        towerLabels[i].text=journey.IsUpper(at)?"Výztuha":CampaignPlan.Label(journey.PhaseAt(at));
                    if(InkPilot&&catchFloor)
                    {
                        towerLabels[i].text=journey!=null?"JÁDRO":"TESTOVACÍ KONEC";
                        towerLabels[i].rectTransform.sizeDelta=new Vector2(157,18);
                        // The terminal has neither a breakable seam nor reinforcement.
                        towerBars[i].gameObject.SetActive(false);
                    }
                    else if(InkPilot)towerLabels[i].rectTransform.sizeDelta=new Vector2(91,18);
                    if(upperGuide)
                    {
                        metres[i].text=$"{Fall.DepthAt(tower.SurfaceY(at,Fall.AimLimit)):0}\u00a0m";
                        metres[i].color=catchFloor?paper:dim;
                        towerDecks[i].color=catchFloor?paper:f.Material==FloorMaterial.Braced?
                            new Color32(125,170,213,255):dim;
                    }
                    supports[i].gameObject.SetActive(f.Supported);
                    supports[i].anchoredPosition=new Vector2(43+(float)f.SupportX*16,5);
                    for(int lane=0;lane<TowerStack.Lanes;lane++)
                    {
                        var marker=towerSeams[i,lane];
                        marker.rectTransform.anchoredPosition=new Vector2(45+(float)f.WeakX(lane)*16,5);
                        marker.gameObject.SetActive(f.HasWeakLane(lane));
                    }
                }
                alignment.sizeDelta=new Vector2(2,RowStep*rows-3);
                towerLegend.rectTransform.anchoredPosition=new Vector2(0,stripHeight-(upperGuide?65:54)-RowStep*rows);
                InkGuideRows(rows);
            }
            alignment.anchoredPosition=new Vector2(144+(float)sim.X*16,-43);
            PlacePickupGuide(sim.PickupAt(0),pickupDot,pickupDotPaint,sim);
            PlacePickupGuide(sim.PickupAt(1),deepPickupDot,deepPickupPaint,sim);
        }

        void PlacePickupGuide(MassPickup pickup,RectTransform dot,Image paint,Fall sim)
        {
            dot.gameObject.SetActive(pickup.Enabled);
            if(!pickup.Enabled)return;
            float y=-86;
            if(sim.ExtendedSupport)
            {
                int row=0;
                while(row<GuideRows&&guideStoreys[row]!=pickup.Storey)row++;
                if(row==GuideRows){dot.gameObject.SetActive(false);return;}
                y=-45-RowStep*row;
            }
            dot.anchoredPosition=new Vector2(144+(float)pickup.X*16,y);
            paint.color=InkPilot?(pickup.LinesUp(sim.X)?InkCyan:InkOrange):
                (pickup.LinesUp(sim.X)?paper:gold);
        }

        void ChargeGuide(Fall sim)
        {
            var state=sim.Charge;
            bool preview=sim.State==Fall.Phase.Aiming&&(sim.Pickup.Enabled||sim.CampaignRazPreview);
            pickupPreview.gameObject.SetActive(preview);
            if(preview&&!sim.Pickup.Enabled)
            {
                pickupPreviewTitle.text="Ráz · tady bez závaží";
                pickupPreviewTitle.color=InkPilot?InkDark:paper;
                pickupPreviewNote.text="Nácvik najdeš v Dílně (P).";
            }
            else if(preview)
            {
                bool mixed=sim.ExtendedSupport;
                var pick=sim.PickupAt(1).LinesUp(sim.X)?sim.PickupAt(1):sim.Pickup;
                bool onCourse=pick.LinesUp(sim.X);
                pickupPreviewTitle.text=!mixed?"Závaží +30 %":onCourse?$"Závaží +30 % · {pick.Storey+1}. patro":
                    sim.PickupCount==2?"Dvě závaží · dvě trasy":"Závaží +30 %";
                pickupPreviewNote.text=onCourse?(mixed?"E po sebrání, před výztuhou.":"Střed sedí. Po sebrání stiskni E."):
                    sim.HasCampaignRaz?(sim.X<pick.X?"Závaží je vpravo od startu.":"Závaží je vlevo od startu."):
                    "Srovnej střed s bodem v řezu.";
                if(sim.HasCampaignRaz)pickupPreviewTitle.text=$"Ráz · {pick.Storey+1}. patro";
                if(sim.BenchStrike&&onCourse)pickupPreviewNote.text="Před minulým nárazem stiskni E.";
                pickupPreviewTitle.color=InkPilot?InkDark:(onCourse?paper:gold);
            }
            bool latch=sim.CanPulseStrata,latched=sim.PendingStrata;
            chargeClickable=latch||sim.CanArm||sim.CanQueueBenchStrike;
            bool pending=sim.BenchStrike&&(sim.CanQueueBenchStrike||sim.QueuedBenchStrike);
            bool show=(sim.State==Fall.Phase.Falling&&(latch||latched||pending||state==Fall.ChargePhase.Ready||state==Fall.ChargePhase.Armed))||
                state==Fall.ChargePhase.Spent;
            chargePanel.gameObject.SetActive(show);
            if(!show)return;
            chargePanel.anchoredPosition=new Vector2(-36,sim.State==Fall.Phase.Stopped?143:48);
            chargePaper.color=state==Fall.ChargePhase.Armed?gold:paper;
            if(latch||latched)
            {
                chargeTitle.text=latched?"Západka připravena":"ZÁPADKA · E TEĎ";
                chargeNote.text=latched?"Povolí při skutečném nárazu.":"Stiskni E nebo klepni.";
                chargePaper.color=latched?gold:paper;
            }
            else if(pending)
            {
                chargeTitle.text=sim.QueuedBenchStrike?"Ráz připraven":"VÝZTUHA · E TEĎ";
                chargeNote.text=sim.QueuedBenchStrike?"Čeká na skutečné závaží.":"E nebo klik před nárazem.";
            }
            else if(state==Fall.ChargePhase.Ready)
            {
                chargeTitle.text=chargeClickable?(sim.HasCampaignRaz?"RÁZ · E TEĎ":"Závaží sebráno · E"):"Závaží nevyužito";
                chargeNote.text=chargeClickable?
                    sim.ExtendedSupport&&sim.Stack[sim.OpenedCount].Material==FloorMaterial.Braced?
                    (sim.HasCampaignRaz?"E nebo klik před deskou.":"E teď, před výztuhou."):
                    "Aktivuj teď, nebo si ho nech níž.":"Dno průrazem nezměníš.";
            }
            else if(state==Fall.ChargePhase.Armed)
            {
                chargeTitle.text="Připraveno na náraz";
                chargeNote.text="+30 % hmotnost na příští desce.";
            }
            else
            {
                chargeTitle.text="Závaží spotřebováno";
                chargeNote.text="Další dopady bez bonusu.";
            }
        }

        static string ZoneLabel(FloorSection zone)=>zone switch
        {
            FloorSection.Business=>"Kanceláře",FloorSection.Hospitality=>"Hotel",
            FloorSection.Homes=>"Rezidence",FloorSection.Events=>"Restaurace",
            FloorSection.Service=>"Zázemí",_=>"Záchyt"
        };
        void FlightGuide(Fall sim,EconomyFlow firstFlight)
        {
            var journey=sim.Stack?.Campaign;
            bool visible=sim.State==Fall.Phase.Falling&&(journey!=null||UpperTower.IsMixed(sim.Stack)||sim.Stack?.Fork.Enabled==true);
            flightPlace.gameObject.SetActive(visible);
            flightZone.gameObject.SetActive(visible);
            if(!visible){flightStorey=-1;flightOpening=null;return;}
            int next=sim.SurveyRank;
            string stamp=firstFlight==null?null:CampaignOpening.Flight(sim,firstFlight);
            if(next==flightStorey&&stamp==flightOpening)return;
            flightStorey=next;flightOpening=stamp;
            flightPlace.text=journey!=null?CampaignPlan.Label(journey.PhaseAt(next)):
                sim.Stack.Fork.Enabled?$"Zkouška · patro {next+1}":$"Patro {next+1} z {sim.Stack.FloorCount}";
            flightZone.text=stamp??(journey!=null?(sim.LaunchRank>0?$"{sim.Depth:0} m pod střechou":$"{sim.Depth:0} m pod startem"):ZoneLabel(sim.Stack[next].Section));
        }

        internal void ShowFastStart(Fall sim,FastStart mode)
        {
            if(fastPanel==null||mode==null)return;
            bool falling=sim.State==Fall.Phase.Falling;
            int slabs=falling?0:mode.Ready(sim);
            bool armed=slabs>0;
            bool shown=falling?mode.Active:(!InkPilot||armed);
            if(fastPanel.gameObject.activeSelf!=shown)fastPanel.gameObject.SetActive(shown);
            if(!shown)return;
            fastBack.color=armed&&!falling?(InkPilot?InkCyan:gold):(InkPilot?InkDark:new Color32(14,32,89,222));
            fastTitle.color=armed&&!falling?brassInk:paper;
            fastNote.color=armed&&!falling?brassInk:dim;
            if(falling)
            {
                fastTitle.text="Rychlý rozjezd · 2×";
                fastNote.text="Jen ověřené průrazy · 0 Cr";
            }
            else
            {
                fastTitle.text=armed?"Rychlý rozjezd  [G]":"Rychlý rozjezd";
                fastNote.text=armed?$"{slabs} ověřené desky · 0 Cr":
                    !FastStart.ClearCourse(sim)?"Tahle trasa zůstává normální":
                    mode.Progress(sim)==1?FastStart.AwaitSecond:FastStart.AwaitFirst;
            }
        }

        int surveyEnd=-1;
        bool surveyMoving;
        internal void ShowSurvey(Fall sim,CampaignSurvey survey)
        {
            if(fastPanel==null||survey==null)return;
            bool falling=sim.State==Fall.Phase.Falling;
            int end=falling?survey.Through:survey.Ready(sim);
            bool shown=end>=CampaignSurvey.Minimum&&(!falling||survey.Active);
            if(fastPanel.gameObject.activeSelf!=shown)fastPanel.gameObject.SetActive(shown);
            if(!shown){surveyEnd=-1;return;}
            // A full receipt owns the right rail. On a short widescreen keep the
            // second launch choice beside the layout switch, outside the paper.
            float logicalHeight=canvas.pixelRect.height/Mathf.Max(.01f,canvas.scaleFactor);
            Vector2 launchPosition=logicalHeight<804?new Vector2(-408,72):new Vector2(-36,146);
            if(fastPanel.anchoredPosition!=launchPosition)fastPanel.anchoredPosition=launchPosition;
            if(surveyEnd==end&&surveyMoving==falling)return;
            surveyEnd=end;surveyMoving=falling;
            fastBack.color=falling?(InkPilot?InkDark:ink):(InkPilot?InkCyan:gold);
            fastTitle.color=falling?paper:brassInk;fastNote.color=falling?dim:brassInk;
            fastTitle.text=falling?"Známá trasa · 4×":"Zrychlit známou trasu";
            fastNote.text=falling?"G / klik: zpátky na 1×":$"G / klik · prvních {end} pater";
        }

        public void Show(Fall sim,bool shakeEnabled,double visualRest=0,EconomyFlow firstFlight=null)
        {
            var phase=sim.State;
            bool free=phase!=Fall.Phase.Falling, preparing=phase==Fall.Phase.Aiming;
            aiming.gameObject.SetActive(preparing);
            boardRoot.gameObject.SetActive(preparing&&boardTools);
            layoutRoot.gameObject.SetActive(free&&!boardTools);
            stopped.gameObject.SetActive(phase==Fall.Phase.Stopped);
            if(upperGuide&&phase==Fall.Phase.Stopped)
            {
                bool atCatch=sim.StopFloor==sim.LowestAuthoredFloor&&(sim.Depth==sim.MaxDepth||
                    sim.Count>0&&sim.Events[sim.Count-1].IsCoreTarget);
                string material=campaignResult?CampaignOpening.Material(sim):null;
                if(material!=null)depthResult.text=$"{material} · {sim.Depth:0.##}\u00a0m";
                else depthResult.text=atCatch?$"{(sim.Stack?.Campaign!=null?"Jádro":"Záchyt")} · {sim.Depth:0.##}\u00a0m":
                    $"Dopad · {sim.Depth:0.##}\u00a0m";
            }
            shake.gameObject.SetActive(free);
            freeze.gameObject.SetActive(free);
            title.gameObject.SetActive(free);
            TowerGuide(sim,preparing);
            FlightGuide(sim,firstFlight);
            ChargeGuide(sim);
            InkTick(sim,shakeEnabled,visualRest);
            if(!free)return;
            shakeLabel.text=InkPilot?(shakeEnabled?"F1 · Otřesy zap.":"F1 · Otřesy vyp."):
                (shakeEnabled?"F1   Otřesy   zap.":"F1   Otřesy   vyp.");
            freezeLabel.text=InkPilot?(sim.HitPause?"F2 · Pauza při nárazu zap.":"F2 · Pauza při nárazu vyp."):
                (sim.HitPause?"F2   Pauza při nárazu   zap.":"F2   Pauza při nárazu   vyp.");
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

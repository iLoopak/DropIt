using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Wallet is a compact HUD. A paid, completed fall gets one non-modal
    // printout. Opening Dílna never purchases an upgrade from this surface.
    internal sealed partial class EconomyView
    {
        const float Width=348, Right=-36, Top=-121, BarHeight=53;
        static readonly Color32 Ink=new(22,25,53,255), Panel=new(26,29,69,250),
            Cream=new(255,244,220,255), Muted=new(211,217,243,255),
            Brass=new(255,198,103,255), Hover=new(255,223,157,255);
        readonly Canvas canvas;
        readonly RectTransform root,bar,workshop,context,garageButton;
        readonly Image workshopPaint;
        readonly Text purse,purseLabel,workshopLabel,hotkey,headline,noteA,noteB;
        readonly DamageReceiptView receipt;
        readonly Text[] labels;

        // Read-only UI signals used by the native playtest proof.
        public string BalanceText=>purse.text;
        public string AccountText=>purseLabel.text;
        public string Headline=>receipt.Visible?receipt.Total:headline.text;
        public string FirstGate=>noteA.text;
        public string SecondGate=>noteB.text;
        public bool ReceiptVisible=>receipt.Visible;
        public Vector2 WorkshopCentre=>ScreenBox(workshop).center;

        TowerStack diagrammed;
        InsightGates gates;
        CampaignSurvey survey;
        int observedGate=-1;
        bool learnedGates;
        internal void SetSurvey(CampaignSurvey mode)=>survey=mode;
        CampaignBench ordinaryBench;
        int shownKey=-1,shownPart=-1,shownRank=-1,shownDirection=9,shownGarage=-1;string shownGoal;
        internal void SetBench(CampaignBench value)=>ordinaryBench=value;
        EconomyProfile shown;
        EconomyFinish last;
        bool available;
        Fall.Phase phase=(Fall.Phase)(-1);
        int match=-1;
        Core51PublicStatus core51Public;
        bool importNotice;
        internal bool Core51Public=>core51Public!=Core51PublicStatus.Off;
        internal void SetCore51Public(Core51PublicStatus status)
        {
            core51Public=status;
            importNotice=status is Core51PublicStatus.CopiedExisting or Core51PublicStatus.StartedEmpty;
            if(Core51Public)ReceiptUi.Set(purseLabel,"PILOT FINÁLE / Cr");
        }

        public EconomyView(Camera lens,EconomyPricing pricing,bool campaign=false,bool campaignRaz=false)
        {
            var regular=ReceiptTypography.Regular();
            var bold=ReceiptTypography.Bold();
            var legacy=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var surface=new GameObject("Dílna HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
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

            // Both states share an upper-right rail. At 640×480 this uses less
            // than 27% of the width and stays well above both bottom controls.
            receipt=new DamageReceiptView(root,Right,Top-BarHeight-12,Width,regular,bold,campaign);
            bar=ReceiptUi.Box(root,ReceiptUi.TopRight,Right,Top,Width,BarHeight,"Zůstatek a dílna");
            ReceiptUi.Paint(bar,Panel);
            ReceiptUi.Paint(ReceiptUi.Box(bar,ReceiptUi.TopLeft,0,0,3,BarHeight,"Dílenská linka"),Brass);
            string account=campaignRaz?"PILOT RÁZ / Cr":campaign?"KAMPAŇ / Cr":pricing switch
            {
                EconomyPricing.Mixed24FlatV3=>"24P / JEDNOTNĚ",
                EconomyPricing.Mixed24BandsV3=>"24P / PÁSMA",
                _=>"ZŮSTATEK"
            };
            purseLabel=ReceiptUi.Text(bar,12,2,172,21,regular,16,account,Muted);
            purse=ReceiptUi.Text(bar,12,21,186,29,bold,22,"",Cream);
            workshop=ReceiptUi.Box(bar,ReceiptUi.TopRight,-5,-5,130,43,"Otevřít dílnu");
            workshopPaint=ReceiptUi.Paint(workshop,Brass);
            workshopLabel=ReceiptUi.Text(workshop,12,0,77,43,bold,21,"Dílna",Ink);
            ReceiptUi.Paint(ReceiptUi.Box(workshop,ReceiptUi.TopLeft,92,-8,1,27,"Oddělení klávesy"),Ink);
            hotkey=ReceiptUi.Text(workshop,95,0,31,43,bold,19,"P",Ink,TextAnchor.MiddleCenter);
            context=ReceiptUi.Box(root,ReceiptUi.TopRight,Right,Top-BarHeight-9,Width,78,"Průsvit / stav účtu");
            ReceiptUi.Paint(context,Panel);
            headline=ReceiptUi.Text(context,12,3,Width-24,28,bold,20,"",Cream);
            noteA=ReceiptUi.Text(context,12,33,Width-24,24,legacy,21,"",Muted);
            noteB=ReceiptUi.Text(context,12,58,Width-24,24,legacy,21,"",Muted);
            // Reuse the left side of the existing wallet rail. At 640 px it
            // stays disjoint from Dílna, the animated receipt and bottom keys.
            garageButton=ReceiptUi.Box(bar,ReceiptUi.TopLeft,4,-1,186,48,"Přestavit naviják");
            ReceiptUi.Paint(ReceiptUi.Box(garageButton,ReceiptUi.TopLeft,8,-46,150,2,"Volba stanoviště"),Brass);
            labels=new[]{purseLabel,purse,workshopLabel,hotkey,headline,noteA,noteB};
            Hide();
        }

        public void Hide()
        {
            phase=(Fall.Phase)(-1);
            ReceiptUi.Visible(bar,false);
            ReceiptUi.Visible(context,false);
            ReceiptUi.Visible(garageButton,false);
            HideCore51Note();
            receipt.Hide();
        }

        // Rects used for input are unrotated and anchored to this camera canvas.
        // Screen proof can render offscreen; do not hit test through lens projection.
        Rect ScreenBox(RectTransform rect)
        {
            var parent=rect.parent==root?canvas.pixelRect:ScreenBox((RectTransform)rect.parent);
            float scale=canvas.scaleFactor;
            var size=rect.sizeDelta*scale;
            var origin=parent.min+Vector2.Scale(parent.size,rect.anchorMin)+rect.anchoredPosition*scale;
            return new Rect(origin-Vector2.Scale(size,rect.pivot),size);
        }
        bool Over(RectTransform t,Vector2 p)=>t.gameObject.activeInHierarchy&&ScreenBox(t).Contains(p);
        internal bool HitGarage(Vector2 p)=>Over(garageButton,p);
        internal bool HitFormation(Vector2 p)=>ordinaryBench?.SawFormation==true&&Over(context,p);
        public bool Consume(Vector2 p,out bool openWorkshop)
        {
            openWorkshop=Over(workshop,p)||OverCore51Note(p);
            // Clicking paper (without a button) should not accidentally start
            // another drop. Normal Retry, Aim and different layout are elsewhere.
            return Over(bar,p)||Over(context,p)||Over(receipt.Rect,p)||OverCore51Note(p);
        }

        public void Dispose()
        {
            if(canvas)Object.Destroy(canvas.gameObject);
        }

        public bool Fits(out string detail)
        {
            string error="";
            bool Fit(Text label)
            {
                if(!label.gameObject.activeInHierarchy)return true;
                var r=ScreenBox(label.rectTransform);
                var bounds=canvas.pixelRect;
                float preferred=label.preferredWidth, room=label.rectTransform.rect.width;
                if(preferred>room+.5f)
                {error=$"width of '{label.text}': {preferred:0.0}>{room:0.0}";return false;}
                if(r.xMin<bounds.xMin||r.yMin<bounds.yMin||r.xMax>bounds.xMax||r.yMax>bounds.yMax)
                {error=$"'{label.text}' at {r}, scale {canvas.scaleFactor} / {bounds}";return false;}
                return true;
            }
            foreach(var label in labels)
                if(!Fit(label)){detail=error;return false;}
            if(core51Message&&(!Fit(core51Message)||!Fit(core51Prompt))){detail=error;return false;}
            bool ok=receipt.Fits(Fit);
            detail=error;
            return ok;
        }

        public void Show(Fall sim,EconomyFlow flow)
        {
            if(sim.State==Fall.Phase.Falling){importNotice=false;Hide();return;}
            ReceiptUi.Visible(bar,true);
            var paint=Over(workshop,Input.mousePosition)?Hover:Brass;
            if(workshopPaint.color!=(Color)paint)workshopPaint.color=paint;

            var profile=flow.Profile;
            int local=ordinaryBench?.StationChoice==true?(sim.LaunchRank>0?2:1):0;
            bool guidance=flow.Available&&profile.Insight&&sim.State==Fall.Phase.Aiming&&sim.Stack!=null&&sim.LaunchRank==0;
            int focus=guidance?(survey?.Focus??-1):-1;
            bool remodel=guidance&&(!ReferenceEquals(diagrammed,sim.Stack)||observedGate!=focus);
            if(remodel)
            {
                diagrammed=sim.Stack;observedGate=focus;learnedGates=false;
                gates=survey!=null?survey.Lens(sim.Stack,out learnedGates):InsightGates.Read(sim.Stack);
            }
            int alignment=guidance?gates.Alignment(sim.Stack,sim.AimX):-1;
            if(guidance&&learnedGates&&survey.BeforeFocus(sim))alignment|=8;
            string relayHint=guidance?CampaignRelayControls.Lens(relayGuide,sim):null;
            if(relayHint!=null)alignment|=4;
            int tool=(int)(ordinaryBench?.Equipped??BenchPart.None);
            var signal=ordinaryBench?.Signal??default;
            int rank=tool==(int)BenchPart.Scanner&&signal.Found?signal.Rank:-1;
            int side=rank>=0?signal.Direction(sim.AimX):0;
            string goal=ordinaryBench?.Goal();
            bool onSeam=local==2&&sim.Stack[sim.LaunchRank].AtSeam(sim.AimX);
            if(onSeam)alignment+=16;
            int pin=-1,direction=0;
            bool known=flow.Available&&ordinaryBench?.SawFormation==true;
            if(known)pin=ordinaryBench.GuidedPin(sim.AimX,out direction);
            var marker=known?ordinaryBench.SeenFormation:default;
            int markerKey=pin<0?-1:((marker.Rank*8+marker.Remaining(ordinaryBench.Layers.Initial))*3+pin)*3+direction;
            if(shownKey==markerKey&&shownGarage==local&&shownGoal==goal&&shownPart==tool&&shownRank==rank&&shownDirection==side&&shown.Balance==profile.Balance&&
                phase==sim.State&&available==flow.Available&&shown.Revision==profile.Revision&&
                last==flow.LastFinish&&match==alignment&&!remodel)
            {
                receipt.Tick(!sim.HitPause);
                return;
            }
            shownKey=markerKey;shownGarage=local;shownPart=tool;shownRank=rank;shownDirection=side;shownGoal=goal;
            phase=sim.State;available=flow.Available;shown=profile;last=flow.LastFinish;match=alignment;
            ReceiptUi.Set(purse,ReceiptTypography.Credits(profile.Balance));

            bool paid=flow.Available&&sim.State==Fall.Phase.Stopped&&last==EconomyFinish.Paid;
            if(paid)
                receipt.Present(profile.Receipt,sim.Depth,profile.Warmup,!sim.HitPause,
                    sim.TimedKeys>0?(sim.TimedStrike>=0?$"Pružina: vráceno {sim.TimedReturn:0.0} J.":"Pružina: bez druhého rázu."):
                    sim.PadSpent>0?$"Odrazy od výztuhy: {sim.PadSpent}/{Fall.PadLimit}.":known?(sim.NewStrata!=0?"Ulomeno. Teď ":"Další: ")+marker.Piece(pin).ToLowerInvariant()+".":sim.ExcursionGap>0?
                    $"Přelet: {sim.ExcursionGap} známých pater bez Cr.":sim.AnchorFitted&&sim.RotorSpent>0?
                    $"Výjezdy: {sim.RotorSpent} · návraty: {sim.AnchorReturns}.":profile.Insight&&profile.Receipt.Credited>0&&goal!=null?goal:survey!=null?CampaignOpening.ReceiptTip(sim,profile,flow.CanBuy):null);
            else
                receipt.Hide();

            string heading="",a="",b="";
            Color colourA=Muted,colourB=Muted;
            if(!flow.Available)
            {
                if(core51Public==Core51PublicStatus.NeedsCopy)
                {heading="Potvrď zkušební kopii";a="Původní postup zůstane.";b="-campaignCore51CopyV1";}
                else if(core51Public==Core51PublicStatus.PriceUnavailable)
                {heading="Pilot finále vypnutý";a="Ceník playtestu není platný.";}
                else if(Core51Public)
                {heading="Pilotní účet neotevřen";a="Původní postup zůstal.";}
                else {heading="Účet není dostupný";a="Změny se neuložily.";}
            }
            else if(importNotice)
            {
                heading=core51Public==Core51PublicStatus.StartedEmpty?"Zkušební účet: 0 Cr":"Zkušební kopie hotová";
                a="Původní postup je zvlášť.";
            }
            else if(survey!=null&&!guidance)
            {
                var opening=CampaignOpening.Aim(sim,profile,flow.IsCampaignWallet&&flow.Available,flow.CanBuy);
                if(opening==CampaignOpening.AimCard.FirstFall)
                {
                    heading="Kampaň · první pád";a="Proraz dva stropy.";
                    b=$"Za první dva získáš {CampaignCredits.Warmup} Cr.";
                }
                else if(opening==CampaignOpening.AimCard.OptionalPart)
                {
                    heading="Co zkusit dál";a=$"P: Průsvit za {RunEconomy.InsightCost} Cr.";
                    b="A / D: zkus jinou stopu.";
                }
            }
            else if(guidance)
            {
                heading=learnedGates?"Průsvit · poslední náraz":"Průsvit";
                string GateDepth(int rank)=>ReceiptTypography.Depth(learnedGates?Fall.DepthAt(sim.Stack.SurfaceY(rank,sim.AimX)):InsightGates.DepthAt(rank));
                string Gate(int rank,int bit)=>rank<0?"":GateDepth(rank)+"  ·  "+
                    ((alignment&bit)!=0?"Ve spáře":"Mimo spáru");
                a=Gate(gates.First,1);b=Gate(gates.Second,2);
                if((alignment&1)!=0)colourA=Brass;
                if((alignment&2)!=0)colourB=Brass;
                if((alignment&8)!=0)
                {
                    b=GateDepth(gates.Second)+"  ·  Dřív narazíš";
                    colourB=Muted;
                }
                if(relayHint!=null)b=ReceiptTypography.Depth(InsightGates.DepthAt(gates.Second))+"  ·  "+relayHint;
            }
            if(guidance&&tool==(int)BenchPart.Scanner)
            {
                heading="Stíny nábytku";
                if(rank<0){a="V dosahu nic nového.";b="P: změnit výbavu.";}
                else
                {
                    bool buffet=sim.Stack[rank].Fixture==FloorFixture.Bistro;
                    a=(buffet?"Bufet":"Stůl")+" · "+(rank+1)+". patro";
                    b=side==0?"V ose · rozbij ho.":side>0?"Přesuň pračku doprava.":"Přesuň pračku doleva.";
                    colourB=side==0?Brass:Muted;
                }
            }
            if(guidance&&tool==(int)BenchPart.Timed)
            {
                heading="Na čas";a="F u běžné desky: napnout.";
                int hit=ordinaryBench.TimedStopAt(sim.X);b=hit>=0?$"Minule stop: {hit+1}. patro.":"F před výztuhou: vrátit tlak.";
            }
            if(guidance&&tool==(int)BenchPart.Pad)
            {
                heading="Cílený odraz";a="Před deskou zvol ← nebo →.";
                b="Bez volby padáš rovně. Až 2×.";
            }
            if(guidance&&tool==(int)BenchPart.Excursion)
            {
                heading="Vnějším obloukem";
                a="Výlet: šipky v "+(ordinaryBench.OutsideCourse.Door+1)+". patře.";
                b="← Svah · Věž → · E včas";
            }
            if(guidance&&tool==(int)BenchPart.Anchor)
            {
                heading="Pevný bod";a="Šipka: výjezd do strany.";
                b="Opačná šipka: návrat na stopu.";
            }
            if(guidance&&tool==(int)BenchPart.Rotor)
            {
                heading="Boční impuls";a="Po 2 stropech: ← nebo →.";
                b="Pruh změň za letu. Až 3×.";
            }
            if(local==2&&sim.State==Fall.Phase.Aiming)
            {
                heading="Garáž · "+(sim.LaunchRank+1)+". patro";
                a=onSeam?"Spára je pod pračkou.":"A / D: najdi spáru.";
                b="Krátký rozběh. Mezerník: pusť.";colourA=onSeam?Brass:Muted;
            }
            if(known&&pin>=0&&sim.State==Fall.Phase.Aiming)
            {
                heading=(marker.Rank+1)+". · "+marker.Name;
                a=marker.Piece(pin)+(marker.RequiresPulse(ordinaryBench.Layers.Initial,pin)?" · západka E":" · volný dopad");
                b=direction==0?"V ose: pusť.":direction<0?"Doleva: Shift+A":"Doprava: Shift+D";
                int candidates=marker.Remaining(ordinaryBench.Layers.Initial);
                if((candidates&(candidates-1))!=0)b+=" · jiný: Tab/klik";
                colourA=direction==0?Brass:Muted;
            }
            if(ordinaryBench!=null)
            {
                ReceiptUi.Set(purseLabel,local==2?"B: Zpět na střechu":local==1?"B: Start z garáže":
                    goal!=null&&(tool==0||tool==(int)BenchPart.Rotor)?"DÍLY V DÍLNĚ · P":"KAMPAŇ / Cr");
                purseLabel.color=local!=0?Brass:Muted;
            }
            ReceiptUi.Visible(context,heading.Length!=0);
            context.sizeDelta=new Vector2(Width,b.Length>0?89:65);
            ReceiptUi.Set(headline,heading);
            ReceiptUi.Set(noteA,a);noteA.color=colourA;
            ReceiptUi.Set(noteB,b);noteB.color=colourB;
            ReceiptUi.Visible(noteA.rectTransform,a.Length!=0);
            ReceiptUi.Visible(noteB.rectTransform,b.Length!=0);
            ReceiptUi.Visible(garageButton,local!=0);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Shared by the practice loan and the purchased campaign rotor. It reports a crossing, not
    // a forecast of the remaining physics or a hidden hint about the winner.
    internal sealed class SideLoanView
    {
        static readonly Color32 Ink=new(22,25,53,255), Panel=new(26,29,69,250),
            Cream=new(255,244,220,255), Muted=new(211,217,243,255),
            Brass=new(255,198,103,255), Inactive=new(63,66,103,255);
        const float Width=286;
        static readonly Color32 Mint=new(96,210,157,255),LockDim=new(43,53,75,255);
        readonly Canvas canvas;
        readonly RectTransform root,card,left,right,meterBase,meterFill,momentum,momentumTrack,momentumBand,momentumCursor;
        readonly RectTransform pressureTrack,pressureNeedle;readonly Image pressureBand;
        readonly Text title,stock,note,leftCue,rightCue,leftKey,rightKey,receiptResult,receiptNext,momentumKey,momentumHint;
        readonly RectTransform receipt;
        readonly ForkPracticeFeedback practice;
        readonly Image leftPaint,rightPaint,momentumPaint;
        readonly Text[] allText;
        bool canLeft,canRight,picking,canMomentum;
        readonly bool campaign;

        internal SideLoanView(Camera lens,bool lesson=false,bool campaign=false)
        {
            this.campaign=campaign;
            var surface=new GameObject(campaign?"Boční impuls":"Zkouška Bočního impulsu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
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
            meterBase=ReceiptUi.Box(card,ReceiptUi.TopLeft,12,-133,Width-24,4,"Čas pro volbu");
            ReceiptUi.Paint(meterBase,Inactive);
            meterFill=ReceiptUi.Box(meterBase,ReceiptUi.TopLeft,0,0,Width-24,4,"Zbývá");
            ReceiptUi.Paint(meterFill,Brass);ReceiptUi.Visible(meterBase,false);
            momentum=ReceiptUi.Box(card,ReceiptUi.TopLeft,12,-70,Width-24,36,"Jedno nabití Zámku setrvačnosti");
            momentumPaint=ReceiptUi.Paint(momentum,LockDim);
            momentumKey=ReceiptUi.Text(momentum,8,1,Width-40,20,mono,13,"",Cream,TextAnchor.MiddleCenter);
            momentumHint=ReceiptUi.Text(momentum,8,19,Width-40,15,plain,13,"",Muted,TextAnchor.MiddleCenter);
            momentumTrack=ReceiptUi.Box(card,ReceiptUi.TopLeft,12,-110,Width-24,7,"Skutečné časovací okno");
            ReceiptUi.Paint(momentumTrack,Inactive);
            momentumBand=ReceiptUi.Box(momentumTrack,ReceiptUi.TopLeft,0,0,1,7,"Přesné načasování");ReceiptUi.Paint(momentumBand,Mint);
            momentumCursor=ReceiptUi.Box(momentumTrack,ReceiptUi.TopLeft,0,2,3,11,"Aktuální okamžik");ReceiptUi.Paint(momentumCursor,Cream);
            ReceiptUi.Visible(momentum,false);ReceiptUi.Visible(momentumTrack,false);
            pressureTrack=ReceiptUi.Box(card,ReceiptUi.TopLeft,12,-107,Width-24,10,"Na čas / čas do střetu");ReceiptUi.Paint(pressureTrack,Inactive);
            float w=Width-24,from=w*(float)PressureDial.Position(PressureDial.FullFar),to=w*(float)PressureDial.Position(PressureDial.FullNear);
            pressureBand=ReceiptUi.Paint(ReceiptUi.Box(pressureTrack,ReceiptUi.TopLeft,from,0,to-from,10,"Pásmo plného sepnutí"),Mint);
            pressureNeedle=ReceiptUi.Box(pressureTrack,ReceiptUi.TopLeft,0,3,4,16,"Živá ryska");ReceiptUi.Paint(pressureNeedle,Cream);ReceiptUi.Visible(pressureTrack,false);
            if(lesson)
            {
                practice=new ForkPracticeFeedback();
                receipt=ReceiptUi.Box(card,ReceiptUi.TopLeft,12,-103,Width-24,56,"Výsledkový lístek zkoušky");
                ReceiptUi.Paint(receipt,Cream);
                receiptResult=ReceiptUi.Text(receipt,8,2,246,24,plain,18,"",Ink);
                receiptResult.fontStyle=FontStyle.Bold;
                receiptNext=ReceiptUi.Text(receipt,8,28,246,23,plain,16,"",Ink);
                ReceiptUi.Visible(receipt,false);
                allText=new[]{title,stock,note,leftCue,rightCue,leftKey,rightKey,receiptResult,receiptNext,momentumKey,momentumHint};
            }
            else allText=new[]{title,stock,note,leftCue,rightCue,leftKey,rightKey,momentumKey,momentumHint};
        }

        static void Set(Text text,string value)
        {if(text.text!=value)text.text=value;}
        static void SetKey(Text text,string value,bool cue=false)
        {
            Set(text,value);
            int size=cue?29:20;
            var style=cue?FontStyle.Bold:FontStyle.Normal;
            if(text.fontSize!=size)text.fontSize=size;
            if(text.fontStyle!=style)text.fontStyle=style;
        }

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
        internal string Instruction=>note.text;
        internal string Key(int d)=>(d<0?leftKey:rightKey).text;
        internal string LessonResult=>receiptResult?receiptResult.text:"";
        internal void ResetPractice()=>practice?.Reset();
        internal void ObservePress(Fall f,int direction,bool accepted)=>practice?.Press(f,direction,accepted);
        internal bool Visible=>card.gameObject.activeSelf;
        bool Over(RectTransform r,Vector2 p)=>r.gameObject.activeInHierarchy&&ScreenBox(r).Contains(p);
        internal bool Consumes(Vector2 p)=>Over(card,p);
        internal bool ClickMomentum(Vector2 p)=>canMomentum&&Over(momentum,p);
        internal int Click(Vector2 p)=>canLeft&&Over(left,p)?-1:canRight&&Over(right,p)?1:0;
        internal int ClickFork(Vector2 p)=>picking?(Over(left,p)?1:Over(right,p)?2:0):0;
        internal void Dispose(){if(canvas)Object.Destroy(canvas.gameObject);}
        internal void SplashSurface(bool visible)=>canvas.enabled=visible;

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

        internal void Show(Fall f,double rest=0)
        {
            if(!campaign||!f.TimedFitted)ReceiptUi.Visible(pressureTrack,false);
            if(campaign&&f.ExcursionFitted){ShowExcursion(f,rest);return;}
            ResetExcursionCard();
            if(campaign){if(f.TimedFitted)ShowTimed(f);else if(f.PadFitted)ShowPad(f);else ShowRotor(f);return;}
            bool fork=f.Stack?.Fork.Enabled==true;
            picking=fork&&f.State!=Fall.Phase.Falling;
            bool result=picking&&f.State==Fall.Phase.Stopped;
            if(receipt)
            {
                ReceiptUi.Visible(receipt,result);
                ReceiptUi.Visible((RectTransform)note.transform,!result);
                if(result)
                {
                    var copy=ForkPracticeFeedback.Copy(practice.Result(f));
                    Set(receiptResult,copy.Outcome);Set(receiptNext,copy.Next);
                }
            }
            if(picking)
            {
                ReceiptUi.Visible(card,true);
                ReceiptUi.Visible(left,true);ReceiptUi.Visible(right,true);
                canLeft=canRight=false;
                card.sizeDelta=new Vector2(Width,result?172:135);
                note.rectTransform.anchoredPosition=new Vector2(12,-100);
                Set(title,result?"VÝSLEDEK ZKOUŠKY":"VYBER START");
                Set(stock,"");
                SetKey(leftKey,"1  Spára");SetKey(rightKey,"2  Impuls");
                Set(leftCue,"Bez zásahu");
                Set(rightCue,"Přes kroužek");
                Set(note,f.ForkRisk?"Po kroužku se ukáže šipka.":"Pusť bez dalšího zásahu.");
                leftPaint.color=f.ForkRisk?Inactive:Brass;
                rightPaint.color=f.ForkRisk?Brass:Inactive;
                leftKey.color=leftCue.color=f.ForkRisk?Muted:Ink;
                rightKey.color=rightCue.color=f.ForkRisk?Ink:Muted;
                return;
            }
            var stage=f.SideLoan;
            Set(title,"PŮJČENÝ IMPULS");
            bool ready=stage==Fall.SideLoanPhase.Ready;
            int target=fork&&ready?ForkPracticeFeedback.SeamArrow(f):0;
            SetKey(leftKey,target<0?"← TEĎ":"← Vlevo",target<0);
            SetKey(rightKey,target>0?"→ TEĎ":"Vpravo →",target>0);
            bool spent=stage is Fall.SideLoanPhase.Moving or Fall.SideLoanPhase.Spent;
            ReceiptUi.Visible(card,stage!=Fall.SideLoanPhase.Off&&f.State!=Fall.Phase.Stopped);
            ReceiptUi.Visible(left,ready);ReceiptUi.Visible(right,ready);
            canLeft=f.CanPushSide(-1);canRight=f.CanPushSide(1);
            card.sizeDelta=new Vector2(Width,ready?135:81);
            var text=ready?(fork?"Stiskni šipku nebo klikni.":"Cíl posunu, ne jistý průraz"):
                spent?"Využito · nová svislice":fork?"Šipka se ukáže po průletu.":"Po 2 deskách · šipky, až 25 cm";
            if(fork)Set(title,ready?"NABITO":spent?"POUŽITO":"ČEKEJ NA KROUŽEK");
            var position=new Vector2(12,ready?-100:-39);
            note.rectTransform.anchoredPosition=position;
            Set(stock,spent?"0×":fork&&!ready?"":"1×");
            Set(note,text);
            if(!ready)return;
            Set(leftCue,Cue(f,-1));Set(rightCue,Cue(f,1));
            bool litLeft=canLeft&&(!fork||target==-1);
            bool litRight=canRight&&(!fork||target==1);
            leftPaint.color=litLeft?Brass:Inactive;
            rightPaint.color=litRight?Brass:Inactive;
            leftKey.color=leftCue.color=litLeft?Ink:Muted;
            rightKey.color=rightCue.color=litRight?Ink:Muted;
        }

        void ResetExcursionCard()
        {
            card.anchorMin=card.anchorMax=card.pivot=ReceiptUi.TopRight;
            card.anchoredPosition=new Vector2(-36,-121);
            title.rectTransform.sizeDelta=new Vector2(212,25);title.fontSize=18;
            stock.rectTransform.anchoredPosition=new Vector2(222,-8);
            stock.rectTransform.sizeDelta=new Vector2(52,25);stock.fontSize=18;
            note.fontSize=17;ReceiptUi.Visible(meterBase,false);
            canMomentum=false;ReceiptUi.Visible(momentum,false);ReceiptUi.Visible(momentumTrack,false);
        }
        void ShowExcursion(Fall f,double rest)
        {
            var c=ExcursionPilot.Read(f,rest);var m=ExcursionPilot.ReadMomentum(f,rest);
            ReceiptUi.Visible(card,c.Visible||m.Visible);canLeft=c.Left;canRight=c.Right;canMomentum=m.Actionable;picking=false;
            if(!c.Visible&&!m.Visible)return;
            bool low=c.Visible?c.Low:true;
            var anchor=low?new Vector2(.5f,0):ReceiptUi.TopRight;
            card.anchorMin=card.anchorMax=card.pivot=anchor;
            card.anchoredPosition=low?new Vector2(0,28):new Vector2(-36,-121);
            title.rectTransform.sizeDelta=new Vector2(191,25);title.fontSize=16;
            stock.rectTransform.anchoredPosition=new Vector2(203,-8);stock.rectTransform.sizeDelta=new Vector2(71,25);stock.fontSize=16;
            note.fontSize=15;
            Set(title,c.Visible?c.Title:"SETRVAČNOST");Set(stock,c.Visible?c.Stock:"");Set(note,c.Visible?c.Note:"Skutečný další náraz");
            ReceiptUi.Visible(left,c.Choices);ReceiptUi.Visible(right,c.Choices);
            card.sizeDelta=new Vector2(Width,ExcursionPilot.CardHeight(c,m));
            note.rectTransform.anchoredPosition=new Vector2(12,c.Choices?-101:-39);
            ReceiptUi.Visible(meterBase,c.Meter);
            if(c.Meter)meterFill.sizeDelta=new Vector2((Width-24)*c.Remaining,4);
            ReceiptUi.Visible(momentum,m.Visible);ReceiptUi.Visible(momentumTrack,m.Visible&&m.Meter);
            if(m.Visible)
            {
                float y=c.Choices?142:70;
                momentum.anchoredPosition=new Vector2(12,-y);
                momentumTrack.anchoredPosition=new Vector2(12,-y-40);
                Set(momentumKey,m.Label);Set(momentumHint,m.Detail);
                bool perfect=m.Actionable&&m.Quality>=.92f;
                momentumPaint.color=perfect?Mint:m.Actionable?Brass:LockDim;
                momentumKey.color=m.Actionable?Ink:Cream;momentumHint.color=m.Actionable?Ink:Muted;
                if(m.Meter)
                {
                    float w=Width-24;
                    momentumBand.anchoredPosition=new Vector2(w*m.PerfectFrom,0);
                    momentumBand.sizeDelta=new Vector2(w*Mathf.Max(0,m.PerfectTo-m.PerfectFrom),7);
                    momentumCursor.anchoredPosition=new Vector2(Mathf.Clamp(w*m.Progress-1.5f,0,w-3),2);
                }
            }
            if(!c.Choices)return;
            SetKey(leftKey,c.LeftKey);SetKey(rightKey,c.RightKey);Set(leftCue,c.LeftCue);Set(rightCue,c.RightCue);
            // The right hand column of the western switch is a valid, free
            // default, not an unbound second button. No pointer event spends it.
            bool passive=c.Phase==ExcursionPilot.Stage.TurnoutReady;
            leftPaint.color=canLeft?Brass:Inactive;rightPaint.color=canRight?Brass:passive?LockDim:Inactive;
            leftKey.color=leftCue.color=canLeft?Ink:Muted;rightKey.color=rightCue.color=canRight?Ink:passive?Cream:Muted;
        }
        // Describes the actual return lane on this plate, never a forecast of earned depth.
        void ShowTimed(Fall f)
        {
            bool show=f.State==Fall.Phase.Falling&&(f.TimedKeys<2||f.TimedPending>=0);
            ReceiptUi.Visible(card,show);picking=false;canLeft=false;canRight=show&&f.TimedSight>=0;
            var dial=PressureDial.For(f);ReceiptUi.Visible(pressureTrack,show&&dial.Visible);
            if(!show)return;
            ReceiptUi.Visible(left,dial.Visible);ReceiptUi.Visible(right,canRight);
            card.sizeDelta=new Vector2(Width,dial.Visible?155:canRight?131:76);
            bool full=f.TimedStored>0,latched=f.TimedPending>=0;
            double lead=dial.Visible?dial.Lead:-1;
            var advice=dial.Read;int distance=f.TimedMark-f.TimedSight;
            string marker=f.TimedMark<0||f.TimedSight<0||distance<0?null:distance>=2&&distance<=4?"Minulá výztuha za "+distance+" patra.":"Minule stop: "+(f.TimedMark+1)+". patro.";
            if(dial.Visible){
                float w=Width-24;pressureNeedle.anchoredPosition=new Vector2(Mathf.Clamp(w*(float)dial.Cursor-2,0,w-4),3);
                pressureBand.color=dial.Useful?Mint:Muted;
                leftPaint.color=LockDim;leftKey.color=Cream;leftCue.color=Muted;
                SetKey(leftKey,dial.Useful&&dial.Full?"TEĎ":$"{lead:0.0} s",dial.Useful&&dial.Full);
                Set(leftCue,dial.Useful?dial.Beat:"Bez výboje");
            }
            Set(title,latched?(f.TimedKeys==1?"NAPÍNÁM PRUŽINU":"SPOJKA ZAJIŠTĚNA"):full?"PRUŽINA POD TLAKEM":f.TimedKeys==0?"NA ČAS":"PRUŽINA PRÁZDNÁ");
            Set(stock,full?$"{f.TimedStored:0.0} J":"1×");
            note.rectTransform.anchoredPosition=new Vector2(12,dial.Visible?-121:canRight?-100:-39);
            Set(note,latched?"Čeká na skutečnou desku.":dial.Visible?dial.Advice:
                full?$"Zbývá {f.TimedLeft} stropů do odtlakování.":f.TimedKeys>0?"Pružina už v tomto pádu netlačí.":marker??"Zpomal na měkké desce. Stisk není povinný.");
            if(!canRight)return;
            SetKey(rightKey,full?"F · Udeřit":"F · Napnout");Set(rightCue,full?(advice==Fall.SpringRead.AlreadyOpen?"Nechat být":advice==Fall.SpringRead.TooHard?"Šetři tlak":dial.Beat):"Odebere rychlost");
            rightPaint.color=dial.Useful&&dial.Full?Mint:Brass;rightKey.color=rightCue.color=Ink;
        }
        void ShowPad(Fall f)
        {
            int rank=f.PadSight,armed=f.PadArmedSide;bool arc=f.InPadArc,choice=rank>=0&&armed==0;
            bool show=f.State==Fall.Phase.Falling&&(choice||arc||armed!=0||f.PadNeed>0&&f.PadSpent<Fall.PadLimit);
            ReceiptUi.Visible(card,show);picking=false;canLeft=choice&&f.CanPad(-1);canRight=choice&&f.CanPad(1);
            if(!show)return;
            ReceiptUi.Visible(left,choice);ReceiptUi.Visible(right,choice);
            card.sizeDelta=new Vector2(Width,choice?131:76);
            Set(title,arc?"ODRAZ OD DESKY":armed<0?"PATKA: VLEVO":armed>0?"PATKA: VPRAVO":choice?"CÍLENÝ ODRAZ":"PRUŽINA");
            Set(stock,$"{Fall.PadLimit-f.PadSpent}×");
            note.rectTransform.anchoredPosition=new Vector2(12,choice?-100:-39);
            Set(note,arc?"Druhý dopad do téže desky.":armed!=0?"Patka zabere až při nárazu.":choice?"Bez šipky: přímý dopad.":ChargeCopy(f.PadNeed));
            if(!choice)return;
            string Cue(int d)=>f.PadPreview(d) switch {Fall.PadGround.Seam=>"Na spáru",Fall.PadGround.Support=>"Na podpěru",Fall.PadGround.Slab=>"Na výztuhu",_=>"Okraj"};
            SetKey(leftKey,"← Vlevo");SetKey(rightKey,"Vpravo →");Set(leftCue,Cue(-1));Set(rightCue,Cue(1));
            leftPaint.color=canLeft?Brass:Inactive;rightPaint.color=canRight?Brass:Inactive;
            leftKey.color=leftCue.color=canLeft?Ink:Muted;rightKey.color=rightCue.color=canRight?Ink:Muted;
        }
        static string RotorCue(Fall.RotorSight item)=>item switch
        {Fall.RotorSight.Edge=>"Okraj",Fall.RotorSight.Furniture=>"K vybavení",Fall.RotorSight.Pin=>"K čepu",Fall.RotorSight.Latch=>"Západka: E",Fall.RotorSight.Seam=>"Ke spáře",Fall.RotorSight.Solid=>"Plná výztuha",_=>"Volná stopa"};
        // Only the room currently reached. A cue describes what the washer
        // will meet, not whether it has the energy to break through.
        void ShowRotor(Fall f)
        {
            bool tether=f.CanRecall(-1)||f.CanRecall(1);
            bool visible=f.RotorFitted&&f.State==Fall.Phase.Falling&&
                (f.RotorSpent<f.RotorCapacity||f.AnchorLeft>0||f.Time-f.RotorLastTime<1);
            ReceiptUi.Visible(card,visible);
            canLeft=visible&&f.CanManoeuvre(-1);canRight=visible&&f.CanManoeuvre(1);
            if(!visible)return;
            bool ready=canLeft||canRight;
            var n=f.RotorCapacity-f.RotorSpent;
            Set(title,tether?"DRŽÍ PEVNÝ BOD":ready?(f.AnchorFitted?"PEVNÝ BOD":f.RotorComboHit?"KOMBO · NABITO":"BOČNÍ IMPULS"):
                f.RotorMoving?"PŘESUN":n==0?"BUBEN DOBĚHL":f.RotorComboHit?"KOMBO · VYBAVENÍ":"NABÍJENÍ BUBNU");
            Set(stock,tether?"ZPĚT":n==3?"3×":n==2?"2×":n==1?"1×":"0×");
            ReceiptUi.Visible(left,ready);ReceiptUi.Visible(right,ready);
            card.sizeDelta=new Vector2(Width,ready?135:81);
            note.rectTransform.anchoredPosition=new Vector2(12,ready?-100:-39);
            string hint=tether?ReturnCopy[f.AnchorLeft]:ready?(f.AnchorFitted?"Výjezd: zapamatuje si stopu.":"Šipka / klik: přejdi o pruh."):
                f.RotorMoving?"Pračka mění dráhu.":n==0?"Další impulsy při novém pádu.":
                f.RotorNeed>0?ChargeCopy(f.RotorNeed):"Před jádrem už nelze uhnout.";
            Set(note,hint);
            if(!ready)return;
            SetKey(leftKey,f.CanRecall(-1)?"← Zpět":"← Vlevo");SetKey(rightKey,f.CanRecall(1)?"Zpět →":"Vpravo →");
            string Cue(int dir,bool available)=>available?RotorCue(f.RotorPreview(dir)):tether?"Bez výjezdu":"Okraj";
            Set(leftCue,Cue(-1,canLeft));Set(rightCue,Cue(1,canRight));
            leftPaint.color=canLeft?Brass:Inactive;rightPaint.color=canRight?Brass:Inactive;
            leftKey.color=leftCue.color=canLeft?Ink:Muted;rightKey.color=rightCue.color=canRight?Ink:Muted;
        }
        static readonly string[] ReturnCopy={"","Poslední strop pro návrat.","Návrat: ještě 2 stropy.","Návrat: ještě 3 stropy.","Návrat: ještě 4 stropy."};
        static readonly string[] chargeCopy={"Nabito.","Ještě 1 strop.","Ještě 2 stropy.","Ještě 3 stropy.","Ještě 4 stropy.",
            "Ještě 5 stropů.","Ještě 6 stropů.","Ještě 7 stropů.","Ještě 8 stropů.","Ještě 9 stropů.","Ještě 10 stropů.","Ještě 11 stropů.","Ještě 12 stropů."};
        static string ChargeCopy(int n)=>chargeCopy[Mathf.Clamp(n,0,chargeCopy.Length-1)];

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

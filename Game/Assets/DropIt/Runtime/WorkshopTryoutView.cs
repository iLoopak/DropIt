using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // One opt-in spread on the existing workshop sheet: no camera, no
    // scene switch, no purchase action. Left-hand cutaway uses real heights,
    // location and local materials from the trial Fall, not a canned movie.
    internal sealed partial class WorkshopView
    {
        bool tryoutHost,tryoutUnavailable;
        SkillTryout run;
        RectTransform tryEntry,tryPickPad,tryPickTimed,trySheet,tryBack,tryGo,trySpeed,tryLane,tryA,tryB,tryTrack,tryNeedle,tryChart,tryCase,tryLayers,tryCompare,tryNeutralBar,tryPlayedBar;
        Image tryBand,tryPaintA,tryPaintB;
        RectTransform[] tryBeds;Image[] tryBedPaint;
        Text tryHeader,tryStep,tryInstructions,tryBeat,tryStamp,tryDepth,tryGoText,trySpeedText,tryLaneText,tryAText,tryBText,tryBaseText,tryRunText,tryUnits;
        Text tryTimingCaption;
        internal bool InTryout=>run!=null;
        internal void EnableTryout(bool normalK)=>tryoutHost=normalK;
        bool TryoutGate(EconomyFlow flow,BenchPart part)=>!tryoutUnavailable&&SkillTryout.Offered(tryoutHost,ordinaryBench?.Available==true,flow?.CanCampaignPractice==true,part);
        bool ShortcutTryout(EconomyFlow flow,WorkshopCommand c)=>TryoutGate(flow,c==WorkshopCommand.ShowTimed?BenchPart.Timed:c==WorkshopCommand.ShowPad?BenchPart.Pad:BenchPart.None);
        void UpdateTryoutEntry(EconomyFlow flow,string id,bool pinned)
        {
            bool eligible=TryoutGate(flow,BenchPart.Pad),on=pinned&&TryoutGate(flow,CampaignBench.Part(id));
            if(eligible&&!tryPickPad){
                // The first earned receipt exposes two small signposts on the
                // existing sheet, even before Průsvit. A click ONLY pins a card.
                tryPickPad=TrySignpost(350,179,"6 · Zkus odraz");tryPickTimed=TrySignpost(544,200,"7 · Zkus Na čas");
            }
            TogglePractice(tryPickPad,eligible&&!on);TogglePractice(tryPickTimed,eligible&&!on);
            if(on&&!tryEntry){
                tryEntry=Panel(treeFrame,365,108,379,43,"Zkusit díl bez koupě");ComicAt(tryEntry,WorkshopComicStock.Form.Ledger).Emphasis(true,false);
                TextAt(tryEntry,7,0,348,37,19,"T · Vyzkoušet bez koupě",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            }
            TogglePractice(tryEntry,on);
        }
        RectTransform TrySignpost(int x,int w,string label)
        {
            var t=Panel(treeFrame,x,108,w,43,label);ComicAt(t,WorkshopComicStock.Form.Ledger);
            TextAt(t,4,0,w-17,37,17,label,bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);return t;
        }
        bool HitTry(RectTransform r,Vector2 p)=>r&&r.gameObject.activeInHierarchy&&Pixels(r).Contains(p);
        bool OpenTryoutIfChosen(EconomyFlow flow,WorkshopCommand c,Vector2 mouse,bool press)
        {
            if(press&&c==WorkshopCommand.None&&(HitTry(tryPickPad,mouse)||HitTry(tryPickTimed,mouse))){
                var target=HitTry(tryPickPad,mouse)?BenchPart.Pad:BenchPart.Timed;
                if(Application.isFocused&&TryoutGate(flow,target)&&fullTree.Inspect(target==BenchPart.Pad?CampaignBench.PadId:CampaignBench.TimedId))Refresh(flow);
                return true;
            }
            if(!fullTree.Pinned||c!=WorkshopCommand.TryTool&&!(press&&HitTry(tryEntry,mouse)))return false;
            var p=CampaignBench.Part(fullTree.ItemId);if(!TryoutGate(flow,p))return false;
            if(!Application.isFocused)return true;
            run=SkillTryout.Open(p);
            if(run==null){tryoutUnavailable=true;UpdateTryoutEntry(flow,fullTree.ItemId,true);SetSized(treeInstruction,"Zkouška není dostupná.",18,16);return true;}
            if(!trySheet)BuildTryout();trySheet.SetAsLastSibling();trySheet.gameObject.SetActive(true);DrawTryout();return true;
        }
        void CloseTryout(){run=null;TogglePractice(trySheet,false);}
        void TryText(Text x,string text){if(x.text!=text)x.text=text;}
        // Hitting Esc or another action consumes the complete frame. Neither
        // the pinned card nor the suspended player's fall sees a press/release.
        internal void DriveTryout(EconomyFlow flow,Vector2 pointer,bool click,WorkshopCommand command,bool space,bool retry,bool f,bool speed,int arrow,double delta,bool focus)
        {
            if(run==null||!focus)return;
            if(command==WorkshopCommand.Back||command==WorkshopCommand.Toggle||click&&HitTry(tryBack,pointer)){
                CloseTryout();Refresh(flow);return;
            }
            if(speed||click&&HitTry(trySpeed,pointer)){run.ToggleSpeed();DrawTryout();return;}
            if(command==WorkshopCommand.Next||click&&HitTry(tryLane,pointer)){run.ToggleLane();DrawTryout();return;}
            bool restart=retry||(click&&HitTry(tryGo,pointer)&&run.State!=SkillTryout.Stage.Ready)||(space&&run.State==SkillTryout.Stage.Result);
            if(restart){run.Reset();DrawTryout();return;}
            if((space||click&&HitTry(tryGo,pointer))&&run.State==SkillTryout.Stage.Ready){run.Start();DrawTryout();return;}
            if(run.State==SkillTryout.Stage.Running){
                if(run.Timed){if(f||click&&HitTry(tryA,pointer))run.Press(0,true);}
                else {int direction=arrow!=0?arrow:click&&HitTry(tryA,pointer)?-1:click&&HitTry(tryB,pointer)?1:0;if(direction!=0)run.Press(direction,true);}
                run.Tick(delta,true);
            }
            DrawTryout();
        }
        RectTransform TryButton(RectTransform parent,int x,int y,int w,int h,string text,Color32 paint,out Image fill,out Text label)
        {
            var t=Panel(parent,x,y,w,h,text);fill=Ink(t,paint);label=TextAt(t,4,0,w-8,h,22,text,bold,Navy,TextAnchor.MiddleCenter);return t;
        }
        void BuildTryout()
        {
            trySheet=Panel(sheet,0,0,W,H,"Zkušební stolice · bez účtenky");Ink(trySheet,Navy);
            Ink(Panel(trySheet,0,0,W,9,"Měděná hrana"),Orange);
            TextAt(trySheet,44,26,720,32,19,"DÍLNA   /   ZKUŠEBNÍ STOLICE      VĚŽ 41",mono,Amber);
            tryHeader=TextAt(trySheet,40,67,910,68,46,"",bold,Cream);
            tryBack=TryButton(trySheet,962,36,193,51,"Esc · Zpět",Linen,out _,out _);
            tryChart=Panel(trySheet,43,157,493,458,"Živý řez zkušební věží");Ink(tryChart,new Color32(32,38,78,255));
            tryUnits=TextAt(tryChart,18,8,453,36,17,"ŽIVÝ ŘEZ   /   5 STARTOVNÍCH STOP",mono,Note);
            for(int i=0;i<5;i++)Ink(Panel(tryChart,54+i*96,61,2,317,"Střed stopy"),new Color32(66,72,109,255));
            for(int i=0;i<5;i++)Ink(Panel(tryChart,21,76+i*73,448,1,"Mřížka hloubky"),new Color32(63,68,104,255));
            tryLayers=Panel(tryChart,16,280,461,18,"Povrch desky na skutečné stopě");
            tryBeds=new RectTransform[51];tryBedPaint=new Image[51];
            for(int i=0;i<tryBeds.Length;i++){tryBeds[i]=Panel(tryLayers,i*9,0,9,16,"Povrch");tryBedPaint[i]=Ink(tryBeds[i],Note);}
            tryCase=Panel(tryChart,0,0,82,82,"Skříň · podle pozice těla");tryCase.gameObject.AddComponent<WorkshopWasher>().raycastTarget=false;
            tryDepth=TextAt(tryChart,18,387,460,53,21,"",bold,Cream,TextAnchor.MiddleLeft,true);
            tryCompare=Panel(tryChart,0,0,493,458,"Dva vypočtené skutečné konce");Ink(tryCompare,new Color32(32,38,78,255));
            TextAt(tryCompare,25,24,441,40,20,"KONEČNÁ HLOUBKA",bold,Note);
            tryBaseText=TextAt(tryCompare,25,105,441,52,30,"",bold,Cream);tryNeutralBar=Panel(tryCompare,25,171,1,18,"Bez zásahu");Ink(tryNeutralBar,Note);
            tryRunText=TextAt(tryCompare,25,223,441,52,30,"",bold,Cream);tryPlayedBar=Panel(tryCompare,25,289,1,18,"Vlastní výsledek");Ink(tryPlayedBar,Orange);
            TextAt(tryCompare,25,349,442,78,20,"Oba pády mají stejnou věž a start. Zbytek dráhy je dopočítaný bez dalších stisků.",body,Note,TextAnchor.MiddleLeft,true);
            tryStep=TextAt(trySheet,572,157,587,76,36,"",bold,Cream,TextAnchor.MiddleLeft,true);
            tryInstructions=TextAt(trySheet,575,246,575,108,26,"",body,Linen,TextAnchor.UpperLeft,true);
            tryBeat=TextAt(trySheet,575,356,578,60,27,"",bold,Mint,TextAnchor.MiddleLeft,true);
            tryTrack=Panel(trySheet,575,423,570,15,"Čas do skutečného nárazu");Ink(tryTrack,new Color32(76,84,119,255));
            float w=tryTrack.sizeDelta.x,lo=w*(float)PressureDial.Position(PressureDial.FullFar),hi=w*(float)PressureDial.Position(PressureDial.FullNear);
            tryBand=Ink(Panel(tryTrack,lo,0,hi-lo,15,"Plné sepnutí"),Mint);tryNeedle=Panel(tryTrack,0,-6,5,27,"Současný okamžik");Ink(tryNeedle,Cream);
            tryTimingCaption=TextAt(trySheet,575,452,575,79,20,"",mono,Note,TextAnchor.MiddleLeft,true);
            tryA=TryButton(trySheet,575,468,279,66,"Akce",Orange,out tryPaintA,out tryAText);
            tryB=TryButton(trySheet,870,468,277,66,"Volba",Orange,out tryPaintB,out tryBText);
            tryStamp=TextAt(trySheet,575,551,575,65,21,"",body,Note,TextAnchor.UpperLeft,true);
            Ink(Panel(trySheet,43,643,1114,2,"Dělicí linka"),new Color32(73,80,113,255));
            tryGo=TryButton(trySheet,43,672,339,64,"Mezerník · Spustit",Amber,out _,out tryGoText);
            trySpeed=TryButton(trySheet,403,672,333,64,"V · Tempo",Linen,out _,out trySpeedText);
            tryLane=TryButton(trySheet,757,672,398,64,"Tab · Stopa",Linen,out _,out tryLaneText);
            TextAt(trySheet,43,749,1112,36,18,"CVIČNÁ VĚŽ 41   /   0 Cr   /   bez koupě, rekordu a změny výbavy",mono,Note);
        }
        static string PadGround(Fall.PadGround m)=>m==Fall.PadGround.Seam?"spára":m==Fall.PadGround.Support?"podpěra":m==Fall.PadGround.Slab?"deska":"okraj";
        static string ReadNumber(double n)=>n.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("cs-CZ"));
        void DrawTryout()
        {
            var s=run;var f=s.Body;bool ready=s.State==SkillTryout.Stage.Ready,done=s.State==SkillTryout.Stage.Result;
            var dial=PressureDial.For(f);var muted=new Color32(121,132,165,255);
            TryText(tryHeader,s.Timed?"Na čas":"Cílený odraz");
            TryText(tryGoText,ready?"Mezerník · Spustit":done?"R · Zopakovat":"R · Od začátku");
            TryText(trySpeedText,s.Slow?"V · Tempo: ½×":"V · Tempo: 1×");
            TogglePractice(tryLane,!s.Timed&&(ready||done));TryText(tryLaneText,s.LeftLane?"Tab · Stopa: vlevo":"Tab · Stopa: střed");
            TogglePractice(tryCompare,done);
            var gauge=s.ShowStroke?s.LastStroke:dial;
            bool showGauge=done?s.ShowStroke:dial.Visible;
            TogglePractice(tryTrack,showGauge);TogglePractice(tryTimingCaption.rectTransform,s.ShowStroke);
            if(showGauge){tryBand.color=gauge.Useful?Mint:muted;tryNeedle.anchoredPosition=new Vector2(Mathf.Clamp(570*(float)gauge.Cursor-2.5f,0,565),6);}
            if(s.ShowStroke)TryText(tryTimingCaption,$"Tvůj stisk: {s.StrokeMs} ms před nárazem\nPlný účinek: {PressureDial.FullNear*1000:0}–{PressureDial.FullFar*1000:0} ms času pádu");
            bool canA=!done&&(s.Timed?f.TimedSight>=0:f.CanPad(-1)),canB=!done&&!s.Timed&&f.CanPad(1);
            bool choice=f.PadArmedSide==0&&!f.InPadArc&&f.PadSpent==0;
            TogglePractice(tryA,!done&&(s.Timed||choice));TogglePractice(tryB,!done&&!s.Timed&&choice);
            tryPaintA.color=ready||!canA?muted:dial.Useful&&dial.Full?Mint:Orange;tryPaintB.color=ready||!canB?muted:Orange;
            TryText(tryAText,s.Timed?(f.TimedKeys==0?"F · Napnout":"F · Udeřit"):"← "+PadGround(f.PadPreview(-1)));
            TryText(tryBText,"→ "+PadGround(f.PadPreview(1)));
            if(done){
                int a=s.StockStop+1,b=f.StopFloor+1;float span=Mathf.Max(a,b);
                tryNeutralBar.sizeDelta=new Vector2(439*a/span,18);tryPlayedBar.sizeDelta=new Vector2(439*b/span,18);
                TryText(tryBaseText,"Bez stisku: "+a+". patro");TryText(tryRunText,"Tvůj pokus: "+b+". patro");
                TryText(tryStep,s.ResultTitle());
                TryText(tryInstructions,s.Timed?(f.TimedStrike>=0?$"Výboj v {f.Events[f.TimedStrike].Storey+1}. patře vrátil {ReadNumber(f.TimedReturn)} J. Ryska ukazuje tvůj druhý stisk.":"Bez druhého stisku se do výztuhy žádná energie nevrátí."):
                    f.PadSpent>0?$"Druhý dopad: X = {ReadNumber(f.PadAt(0).EndX)} m. Stejnou šipku zkus také z druhé startovní stopy.":"Bez šipky se patka nevyklopí. Příště si vyber, kam má druhý dopad mířit.");
                TryText(tryBeat,b>a?$"O {b-a} pater hlouběji":b<a?$"O {a-b} pater výš":"Stejná hloubka");
                TryText(tryStamp,s.ShowStroke?s.StrokeHint():s.Timed&&f.TimedPump>=0?"Bez výboje není žádná ryska stisku. Příště zkus F, až se objeví TEĎ.":"Můžeš zkoušet znovu. Do kampaně se nic nepřipsalo.");return;
            }
            TryText(tryStep,ready?"Připraveno":s.Timed?(s.MissedBank?"75. patro je za tebou":f.TimedKeys==0?"1 / 2 · Ulož tlak":f.TimedPending==SkillTryout.Pump?"Čeká na průraz":f.TimedKeys==1?"2 / 2 · Vyber okamžik":"Stisk přijat"):f.InPadArc?"Druhý dopad":f.PadArmedSide!=0?"Patka připravená":"Vyber druhou stopu");
            TryText(tryInstructions,s.Timed?(s.MissedBank?"Pružina se na první desce nenatáhla. Můžeš ještě zkusit jinou měkkou desku, nebo pokus zopakovat klávesou R.":f.TimedPump<0?"Na 75. patře stiskni F. Část rychlosti se uloží do pružiny až při průrazu.":f.TimedKeys==1?"Na výztuze v 78. patře sleduj rysku zleva. Stiskni F v označeném pásmu, nebo nech pračku projet.":"Síla se vrací při nárazu, ne při stisku."):
                "Šipkou sklop patku. Pračka skočí až při kontaktu a potom znovu narazí do stejné desky. Bez šipky padá rovně.");
            TryText(tryBeat,dial.Visible?dial.Advice+"   /   "+(dial.Useful?dial.Beat:"Bez výboje"):s.Timed?(f.TimedStored>0?"Tlak uložen":s.MissedBank?"Pružina je prázdná":"Nejdřív měkká deska"):f.InPadArc?"Pračka je v oblouku":"Spára ≠ podpěra");
            TryText(tryStamp,ready?"Začneš těsně před cílem. Zpomalit můžeš jen tady ve zkoušce.":s.Timed?$"V pružině: {ReadNumber(f.TimedStored)} J. Časování řídí tvůj stisk.":"Při skoku můžeš získat i ztratit hloubku.");
            int rank=s.Target;float surface=(float)f.Stack.SurfaceY(rank,f.X),bottom=(float)f.Bottom,top=Mathf.Max(surface+7f,bottom+1.5f);
            float Height(float y)=>65+(top-y)*35;
            float plate=Height(surface);bool inFrame=plate<361;TogglePractice(tryLayers,inFrame);
            if(inFrame){tryLayers.anchoredPosition=new Vector2(16,-plate);var m=f.Stack[rank];
                for(int i=0;i<tryBeds.Length;i++){double x=(i+.5-tryBeds.Length*.5)*.12;
                    tryBeds[i].anchoredPosition=new Vector2(i*9,-(Height((float)f.Stack.SurfaceY(rank,x))-plate));
                    tryBedPaint[i].color=m.AtSeam(x)?Mint:m.AtSupport(x)?Orange:Note;}}
            tryCase.anchoredPosition=new Vector2(246+(float)f.X*75-41,-(Height(bottom)-74));
            TryText(tryDepth,$"{rank+1}. patro  /  X {ReadNumber(f.X)} m"+(inFrame?"":"  /  níž ↓"));
        }
    }
}

using System;

namespace DropIt
{
    // The moving needle is a reading of the current exposed deck, not a lane
    // solver. A colour change cannot enqueue, hold, replay or deliver a key.
    internal readonly struct PressureDial
    {
        internal const double Span=1.2,FullNear=.18,FullFar=.42;
        internal static double Position(double lead)=>1-Math.Min(1,Math.Max(0,lead/Span));
        internal readonly double Lead,Cursor;
        internal readonly Fall.SpringRead Read;
        internal bool Visible=>Read!=Fall.SpringRead.None;
        internal bool Full=>Visible&&Lead>=FullNear&&Lead<=FullFar;
        internal bool Useful=>Read==Fall.SpringRead.InRange;
        internal string Advice=>Read==Fall.SpringRead.AlreadyOpen?"PROJDE SAMA":Read==Fall.SpringRead.TooHard?"TLAK NESTAČÍ":Useful?"TLAK POMŮŽE":"";
        internal string Beat=>!Useful?"":Lead>FullFar?"Připrav F":Lead<FullNear?"Pozdě":"TEĎ";
        PressureDial(double lead,Fall.SpringRead a){Lead=lead;Cursor=Position(lead);Read=a;}
        internal static PressureDial For(Fall f){var a=f.TimedRead(out _,out _,out _);return a==Fall.SpringRead.None?default:new PressureDial(f.TimedLead,a);}
    }

    // A workbench instrument with NO campaign ledger, store, input queue,
    // save path, upgrade inventory, deck RNG, currency or Unity objects. It
    // runs an actual stock & tool-equipped pair on its own fixed service rig.
    internal sealed class SkillTryout
    {
        internal enum Stage { Ready, Running, Result }
        internal const int Pump=74,Strike=77,Pad=2; // zero-based ranks on the fixed printed jig
        readonly TowerStack rig;readonly StrataSnapshot untouched;
        internal readonly BenchPart Part;
        internal static bool Offered(bool ordinary,bool available,bool firstReceipt,BenchPart part)=>
            ordinary&&available&&firstReceipt&&(part==BenchPart.Timed||part==BenchPart.Pad);
        internal Fall Body{get;private set;}
        internal Stage State{get;private set;}
        internal bool Slow{get;private set;}=true;
        internal bool LeftLane{get;private set;}
        internal int StockStop{get;private set;}
        internal double StartTime{get;private set;}
        internal double ChosenLead{get;private set;}=-1;
        internal PressureDial LastStroke{get;private set;}
        internal bool StrokeAtHalfSpeed{get;private set;}
        internal bool ShowStroke=>State==Stage.Result&&Timed&&Body.TimedStrike>=0&&LastStroke.Visible;
        internal int StrokeMs=>(int)Math.Round(1000*ChosenLead,MidpointRounding.AwayFromZero);
        internal string StrokeHint()
        {
            if(!ShowStroke)return "";
            if(!LastStroke.Useful)return LastStroke.Read==Fall.SpringRead.AlreadyOpen?"Tahle deska projde i bez tlaku. Příště tlak podrž.":"Na tuhle výztuhu tlak nestačí. Příště zvol jinou desku.";
            if(LastStroke.Full)return "Ryska je uvnitř pásma: plný účinek. Zkus stejné načasování zopakovat.";
            // ChosenLead is physical flight time. The coaching offset is wall time
            // at the speed at the key edge, even if V changes after the result.
            double centre=(PressureDial.FullFar+PressureDial.FullNear)*.5;
            int ms=(int)Math.Round(Math.Abs(ChosenLead-centre)*(StrokeAtHalfSpeed?2:1)*100,MidpointRounding.AwayFromZero)*10;
            return $"Na střed pásma zkus F asi o {ms} ms {(ChosenLead>centre?"později":"dřív")} při tempu {(StrokeAtHalfSpeed?"½×":"1×")}.";
        }
        internal double X=>LeftLane?-Fall.PadPitch:0;
        internal bool Timed=>Part==BenchPart.Timed;
        internal bool MissedBank=>Timed&&Body.TimedKeys==0&&Body.OpenedCount>Pump;
        internal int Target=>Timed?(Body.TimedPump<0&&!MissedBank?Pump:Strike):Pad;
        internal bool AtEntry=>Timed?Body.TimedSight==Pump:Body.PadSight==Pad&&Body.CanPad(-1);
        internal static SkillTryout Open(BenchPart part)
        {
            if(part!=BenchPart.Timed&&part!=BenchPart.Pad)return null;
            // Fixed exercise inventory only. Reusing the live campaign Fall,
            // layers, scene, wardrobe, paid profile or camera is not permitted.
            var t=CampaignRootShelf.Install(CampaignFull.Build(CampaignComposer.StarterSeed,3839,true,true,true,true,true));
            var s=new SkillTryout(part,t);return s.Prepare(false)?s:null;
        }
        SkillTryout(BenchPart p,TowerStack t){Part=p;rig=t;untouched=new StrataSnapshot(new StrataMap(t),0);}
        Fall NewBody(bool active)
        {
            var f=new Fall{HitPause=false};
            if(!f.SetStack(rig)||!f.BindStrata(untouched))return null;
            f.Aim(X);
            if(active&&!(Timed?f.BindTimed(true):f.BindPad(true)))return null;
            return f.Release()?f:null;
        }
        bool Prepare(bool reuseStock)
        {
            if(!reuseStock){var neutral=NewBody(false);if(neutral==null)return false;
                neutral.Tick(600);if(neutral.State!=Fall.Phase.Stopped)return false;StockStop=neutral.StopFloor;}
            Body=NewBody(true);if(Body==null)return false;
            // Silent, neutral run-in only. Start at the first possible input,
            // before a bank, rebound or outcome. No teleport or injected key.
            for(int i=0;i<20000&&Body.State==Fall.Phase.Falling&&!AtEntry;i++)Body.Tick(Fall.Step);
            if(!AtEntry)return false;
            lastInspected=Body.Count;State=Stage.Ready;StartTime=Body.Time;ChosenLead=-1;LastStroke=default;StrokeAtHalfSpeed=false;return true;
        }
        internal bool Start(){if(State!=Stage.Ready)return false;State=Stage.Running;return true;}
        internal bool Reset()=>Prepare(true);
        internal bool ToggleLane(){if(Timed||State==Stage.Running)return false;LeftLane=!LeftLane;return Prepare(false);}
        internal void ToggleSpeed()=>Slow=!Slow;
        internal bool Press(int side,bool focus)
        {
            if(!focus||State!=Stage.Running)return false;
            if(!Timed)return Body.PadSight==Pad&&Body.ArmPad(side);
            if(side!=0)return false;
            // F on any truly available deck works, good or bad; the exercise
            // never substitutes its suggested floor/time for the player's press.
            double lead=Body.TimedKeys==1?Body.TimedLead:-1;
            var dial=lead>=0?PressureDial.For(Body):default;
            if(!Body.KeyTimed())return false;
            if(lead>=0){ChosenLead=lead;LastStroke=dial;StrokeAtHalfSpeed=Slow;}
            return true;
        }
        int lastInspected;
        internal void Tick(double wall,bool focus)
        {
            if(State!=Stage.Running||!focus||!(wall>0)||!double.IsFinite(wall))return;
            Body.Tick(Math.Min(.25,wall)*(Slow?.5:1));
            if(Body.State!=Fall.Phase.Stopped){
                // Show the real impact/return, including the second hit on a
                // rebound. Then compute the remaining passive path to its stop.
                if(Body.Time-StartTime<.5)return;
                while(lastInspected<Body.Count){var h=Body.Events[lastInspected++];
                    if(!h.IsFixture&&h.Storey>=(Timed?Strike:Pad)&&h.Open){Body.Tick(600);break;}}
            }
            if(Body.State==Fall.Phase.Stopped)State=Stage.Result;
        }
        internal string ResultTitle()
        {
            var f=Body;
            if(Timed){if(f.TimedStrike<0)return f.TimedPump<0?"Bez natažení":"Tlak zůstal v pružině";
                return ChosenLead>PressureDial.FullFar?"Předčasný stisk":ChosenLead<PressureDial.FullNear?"Pozdní stisk":"Stisk v přesném okně";}
            return f.PadSpent==0?"Přímý dopad":f.X<X?"Odraz vlevo":"Odraz vpravo";
        }
    }
}

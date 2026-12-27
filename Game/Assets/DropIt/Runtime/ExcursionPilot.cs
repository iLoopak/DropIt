using System;

namespace DropIt
{
    // Presentation only. Every actionable cue uses the same predicate as the
    // real K campaign input handler. No preview launches, extra hits or edits to progress.
    internal static class ExcursionPilot
    {
        internal enum Stage { Hidden, Approach, Choose, Missed, Departure, Air, Aim, Trimmed, Commit, Slide, Land, TurnoutAhead, TurnoutReady, TurnoutCommitted, TurnoutHop }
        internal readonly struct Reading
        {
            internal readonly Stage Phase;
            internal readonly string Title,Stock,Note,LeftKey,RightKey,LeftCue,RightCue;
            internal readonly bool Choices,Left,Right,Low,Meter;
            internal readonly float Remaining;
            internal Reading(Stage phase,string title,string stock,string note,bool low=false,bool choices=false,
                string leftKey="",string rightKey="",string leftCue="",string rightCue="",bool left=false,bool right=false,float remaining=-1)
            {Phase=phase;Title=title;Stock=stock;Note=note;Low=low;Choices=choices;LeftKey=leftKey;RightKey=rightKey;
                LeftCue=leftCue;RightCue=rightCue;Left=left;Right=right;Meter=remaining>=0;Remaining=Math.Max(0,Math.Min(1,remaining));}
            internal bool Visible=>Phase!=Stage.Hidden;
        }
        internal enum MomentumStage { Hidden, Ahead, Ready, Locked, Missed, Carry, Contact, Reserve, ReserveContact }
        internal readonly struct MomentumReading
        {
            internal readonly MomentumStage Phase;
            internal readonly bool Actionable,Meter;
            internal readonly string Label,Detail;
            internal readonly float Progress,PerfectFrom,PerfectTo,Quality;
            internal MomentumReading(MomentumStage phase,string label,string detail,bool actionable=false,bool meter=false,float progress=0,float perfectFrom=0,float perfectTo=0,float quality=0)
            {Phase=phase;Label=label;Detail=detail;Actionable=actionable;Meter=meter;Progress=progress;PerfectFrom=perfectFrom;PerfectTo=perfectTo;Quality=quality;}
            internal bool Visible=>Phase!=MomentumStage.Hidden;
        }
        // Presentation is a strict projection of the solver's one-charge
        // authority and real timing window; no preview input or physics write.
        internal static MomentumReading ReadMomentum(Fall f,double rest=0)
        {
            var v=f.OutsideFlight;if(!f.ExcursionFitted||v==null||v.TurnoutSelected)return default;
            double age=f.Time-v.Start;
            if(!f.InExcursion)
            {
                if(!v.MomentumLocked)return default;
                if(f.MomentumReserveUsed&&f.MomentumReserveContact<f.Count)
                {
                    var h=f.Events[f.MomentumReserveContact];if(f.Time+rest-h.Time<=1.05)
                        return new MomentumReading(MomentumStage.ReserveContact,h.Open?"PRUŽINA · PRŮRAZ":"PRUŽINA · NÁRAZ",
                            Metres(h.Speed)+" · "+(h.Open?"výztuha povolila":"výztuha drží"));
                }
                if(f.MomentumCarryPending)return new MomentumReading(MomentumStage.Carry,"SETRVAČNOST DRŽÍ",Metres(f.MomentumCarrySpeed)+
                    (f.MomentumReserveRemainingEnergy>0?" · pružina nabitá":" · až "+f.MomentumCarryRemaining+" nárazů"));
                if(f.MomentumReserveRemainingEnergy>0)return new MomentumReading(MomentumStage.Reserve,"PRUŽINA NABITÁ","Na těžkou výztuhu · až "+f.MomentumReserveRemainingContacts+" nárazů");
                if(f.MomentumCarryUsed&&f.MomentumCarryContact>=0&&f.MomentumCarryContact+f.MomentumCarryContacts-1<f.Count)
                {
                    var h=f.Events[f.MomentumCarryContact+f.MomentumCarryContacts-1];if(f.Time+rest-h.Time<=1.05)
                        return new MomentumReading(MomentumStage.Contact,h.Open?"DALŠÍ PRŮRAZ":"DALŠÍ NÁRAZ",Metres(h.Speed)+" · "+(h.Open?"prošla":"zastavila"));
                }
                if(Arrival(f,rest,out var hit,out _))return new MomentumReading(MomentumStage.Locked,"ZÁMEK VYUŽIT",Metres(hit.Speed)+" · skutečný dopad");
                return default;
            }
            if(v.MomentumLocked)return new MomentumReading(MomentumStage.Locked,v.Direction<0?"ZAMČENÝ RÁZ · 0×":"ZAMČENÁ PRUŽINA · 0×",
                v.Direction>0&&v.MomentumReserveEnergy>0?"Rezerva pro těžkou výztuhu":v.MomentumQuality>=.90?"Přesně načasováno":v.MomentumQuality>.02?"Částečný zámek":"Mimo ideál",quality:(float)v.MomentumQuality);
            if(v.Direction>0&&v.TrimDirection!=0)return default; // one choice, never both
            double start=v.MomentumWindowStart,end=v.MomentumWindowEnd,span=end-start;
            if(!double.IsFinite(start)||!double.IsFinite(end)||span<=0)return default;
            float P(double x)=>(float)Math.Clamp((x-start)/span,0,1);
            float progress=P(age),lo=P(v.MomentumPerfectStart),hi=P(v.MomentumPerfectEnd);
            if(f.CanExcursionMomentum)
            {
                float q=(float)v.MomentumQualityAt(age);
                return new MomentumReading(MomentumStage.Ready,q>=.92f?"E  ZAMKNI TEĎ":v.Direction<0?"E  ZACHYŤ RÁZ":"E  NATÁHNI PRUŽINU",
                    (v.Direction<0?"Průraz ":"Pružina ")+Number(q*100)+" % · 1×",true,true,progress,lo,hi,q);
            }
            if(age<start&&age>start-.80)return new MomentumReading(MomentumStage.Ahead,"E  ZA OKAMŽIK",v.Direction<0?"Zelená: zachyť ráz":"Zelená: nabije pružinu",meter:true,perfectFrom:lo,perfectTo:hi);
            if(age>end&&age<end+.36)return new MomentumReading(MomentumStage.Missed,"OKNO ZÁMKU MINULO","Běžný dopad bez zámku");
            return default;
        }
        internal static float CardHeight(Reading c,MomentumReading m)
        {
            if(!m.Visible)return c.Choices?142:81;
            return (c.Choices?142:70)+36+(m.Meter?16:6);
        }
        internal static double Speed(ExcursionCourse.Pose p)=>Math.Sqrt(p.VX*p.VX+p.VY*p.VY);
        internal static double TrimStart(ExcursionCourse.Flight v)=>Math.Max(.30,(ExcursionCourse.WallClear-v.X0)/v.VX+.03);
        // Use the very same arithmetic order as Flight.LocalArrival for exact lane boundaries.
        internal static double TrimX(ExcursionCourse.Flight v,int side)=>(v.Offset-ExcursionCourse.RoofLane)+side*ExcursionCourse.RoofLane-v.Offset;
        internal static string MaterialAt(FloorModule m,double x)=>m.AtSeam(x)?"Spára":m.AtSupport(x)?"Podpora":m.Material==FloorMaterial.Braced?"Výztuha":"Deska";
        internal static string RoofCue(ExcursionCourse.Flight v,double x)=>MaterialAt(v.Course.Tower[v.Rank],x);
        // A physical survey, not an outcome predictor: read the roof and the
        // next two decks of the real receiver. Both columns always report the
        // SAME rank; a fixture in a lane is reached before that floor's slab.
        internal readonly struct TurnoutSurvey
        {
            internal readonly int Rank;internal readonly string Hop,Stay;
            internal TurnoutSurvey(int rank,string hop,string stay){Rank=rank;Hop=hop;Stay=stay;}
        }
        internal static TurnoutSurvey ReadTurnoutSurvey(ExcursionCourse.Flight v)
        {
            string Lane(FloorModule m,double x)=>m.TouchesFixture(x)?"Překážka":MaterialAt(m,x);
            string roofHop=Lane(v.Course.Tower[v.Rank],v.TurnoutLandingX),roofStay=Lane(v.Course.Tower[v.Rank],ExcursionCourse.RoofLane);
            for(int rank=v.Rank;rank<=v.Rank+2&&rank<=v.Course.Tower.LowestAuthoredFloor;rank++)
            {
                var m=v.Course.Tower[rank];string hop=Lane(m,v.TurnoutLandingX),stay=Lane(m,ExcursionCourse.RoofLane);
                if(hop!=stay)return new TurnoutSurvey(rank,hop,stay);
            }
            return new TurnoutSurvey(v.Rank,roofHop,roofStay);
        }
        // A receiving tower begins at its real roof, never at the old
        // source roof. Pure visibility; no change to the pooled physics index.
        internal static int CutawayRoof(Fall f)=>f.ExcursionGap>0?f.ExcursionArrival:-1;
        internal static int CutawayDoor(Fall f)=>f.ExcursionFitted&&f.ExcursionGap==0?f.Excursion.Door:-1;
        internal static bool BayVisible(Fall f,int rank)=>rank>=CutawayRoof(f);
        internal static bool RoomVisible(Fall f,int rank)=>rank>CutawayRoof(f)&&rank!=CutawayDoor(f);
        internal static bool Arrival(Fall f,double rest,out Fall.Impact hit,out double age)
        {
            hit=default;age=0;var v=f.OutsideFlight;
            if(v==null||f.InExcursion||f.ExcursionGap==0||f.Time+rest-v.Start-v.Duration>1.45)return false;
            for(int i=f.Count-1;i>=0;i--)
            {
                var h=f.Events[i];if(h.IsFixture||h.Storey!=v.Rank)continue;
                hit=h;age=Math.Max(0,f.Time+rest-h.Time);return true;
            }
            return false;
        }
        static string Number(double n)=>((int)Math.Round(n)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        static string Metres(double n)=>Number(n)+" m/s";
        static string Floor(int rank)=>(rank+1)+". patro";
        internal static Reading Read(Fall f,double rest=0)
        {
            if(!f.ExcursionFitted)return default;
            var c=f.Excursion;var v=f.OutsideFlight;
            bool l=f.CanExcursion(-1),r=f.CanExcursion(1);
            if(v==null)
            {
                if(f.State!=Fall.Phase.Falling)return default;
                int next=c.Door-f.SurveyRank;
                if(next>=0&&next<=2)
                {
                    bool offer=l||r;
                    if(f.ExcursionWindow&&!offer)return new Reading(Stage.Missed,"VÝHOZ NEPROJDE","","Tahle stopa nevede ven.");
                    if(!offer&&f.Bottom<c.DoorY+2.6)return new Reading(Stage.Missed,"OKNO MINUTO","","Pokračuješ uvnitř.");
                    string note=offer?(f.Held>0?"Šipka / klik · jinak dál":"Šipka / klik · zavírá se"):next==0?"Počkej na otevření portálu.":"Za "+next+" strop"+(next==1?"":"y");
                    return new Reading(offer?Stage.Choose:Stage.Approach,offer?"VÝHOZ · TEĎ":"CHYSTÁ SE VÝHOZ","1×",note,
                        choices:true,leftKey:"← Svah",rightKey:"Věž →",leftCue:offer&&!l?"Nedostupné":Floor(c.West),rightCue:offer&&!r?"Nedostupné":Floor(c.East),left:l,right:r,
                        remaining:offer?(float)(f.Held/1.35):-1);
                }
                return default;
            }
            if(!f.InExcursion)
            {
                if(Arrival(f,rest,out var h,out _))return new Reading(Stage.Land,h.Open?"PRŮRAZ STŘECHY":"DOPAD NA STŘECHU",Metres(h.Speed),
                    Floor(v.Rank)+" · "+(v.TurnoutSelected?"vnější stopa":h.Open?"padáš dál":"deska drží"),low:f.State==Fall.Phase.Falling);
                return default;
            }
            double age=f.Time-v.Start;
            var pose=v.At(age);string speed=Metres(Speed(pose));
            if(age<.32&&!l&&!r)return new Reading(Stage.Departure,"MIMO BUDOVU",speed,v.Direction<0?"Poletíš na svah.":"Letíš na druhou věž.",low:true);
            if(v.Direction<0)
            {
                if(v.TurnoutSelected)
                {
                    bool airborne=v.TurnoutAirborne(age);
                    return new Reading(airborne?Stage.TurnoutHop:Stage.TurnoutCommitted,airborne?"NAD HRANOU":"PŘESKOK ZVOLEN",speed,
                        airborne?Floor(v.Rank)+" · vnější stopa":"Vnější stopa · bez zámku E",true);
                }
                if(v.TurnoutAvailable&&!v.MomentumLocked)
                {
                    if(f.CanExcursionTurnout)
                    {
                        var scan=ReadTurnoutSurvey(v);
                        return new Reading(Stage.TurnoutReady,"VÝHYBKA · "+(scan.Rank+1)+". P.",speed,"Přeskok místo zámku E",true,true,
                            "← Přeskok","Bez stisku",scan.Hop,scan.Stay,true,false,
                            (float)((v.TurnoutWindowEnd-age)/(v.TurnoutWindowEnd-v.TurnoutWindowStart)));
                    }
                    if(age<v.TurnoutWindowStart&&age>=v.TurnoutWindowStart-1.10)
                        return new Reading(Stage.TurnoutAhead,"BLÍŽÍ SE VÝHYBKA",speed,"← změní stopu. Žlab nechá E.",true);
                }
                bool slide=age>=v.AirSeconds;
                return new Reading(slide?Stage.Slide:Stage.Air,slide?"SKLUZ PO SVAHU":"LET NA SVAH",speed,
                    Floor(v.Rank)+" · "+(slide?"E před střechou":"E až na svahu"),low:true);
            }
            if(l||r)
            {
                double leftX=TrimX(v,-1),rightX=TrimX(v,1);
                return new Reading(Stage.Aim,"DOLADĚNÍ DOPADU",speed,"Šipka: stopa · E: zámek",true,true,
                    "← Vlevo","Vpravo →",RoofCue(v,leftX),RoofCue(v,rightX),l,r,
                    (float)((v.Duration-.65-age)/(v.Duration-.65-TrimStart(v))));
            }
            if(v.TrimDirection!=0)return new Reading(Stage.Trimmed,"STOPA ZVOLENA",speed,
                Floor(v.Rank)+" · "+RoofCue(v,v.LocalArrival),true);
            bool waiting=age<TrimStart(v);
            return new Reading(waiting?Stage.Air:Stage.Commit,waiting?"LET K ATELIÉRU":"DOSEDNUTÍ",speed,
                waiting?"Za okamžik doladíš dopad.":Floor(v.Rank)+" · "+RoofCue(v,v.LocalArrival),true);
        }
    }
}

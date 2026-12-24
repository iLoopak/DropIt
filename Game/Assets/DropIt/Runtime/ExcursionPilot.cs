using System;

namespace DropIt
{
    // Presentation only. Every actionable cue uses the same predicate as the
    // real K campaign input handler. No preview launches, extra hits or edits to progress.
    internal static class ExcursionPilot
    {
        internal enum Stage { Hidden, Approach, Choose, Missed, Departure, Air, Aim, Trimmed, Commit, Slide, Land }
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
        internal static double Speed(ExcursionCourse.Pose p)=>Math.Sqrt(p.VX*p.VX+p.VY*p.VY);
        internal static double TrimStart(ExcursionCourse.Flight v)=>Math.Max(.30,(ExcursionCourse.WallClear-v.X0)/v.VX+.03);
        // Use the very same arithmetic order as Flight.LocalArrival for exact lane boundaries.
        internal static double TrimX(ExcursionCourse.Flight v,int side)=>(v.Offset-ExcursionCourse.RoofLane)+side*ExcursionCourse.RoofLane-v.Offset;
        internal static string MaterialAt(FloorModule m,double x)=>m.AtSeam(x)?"Spára":m.AtSupport(x)?"Podpora":m.Material==FloorMaterial.Braced?"Výztuha":"Deska";
        internal static string RoofCue(ExcursionCourse.Flight v,double x)=>MaterialAt(v.Course.Tower[v.Rank],x);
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
                    Floor(v.Rank)+" · "+(h.Open?"padáš dál":"deska drží"),low:f.State==Fall.Phase.Falling);
                return default;
            }
            double age=f.Time-v.Start;
            var pose=v.At(age);string speed=Metres(Speed(pose));
            if(age<.32&&!l&&!r)return new Reading(Stage.Departure,"MIMO BUDOVU",speed,v.Direction<0?"Poletíš na svah.":"Letíš na druhou věž.",low:true);
            if(v.Direction<0)
            {
                bool slide=age>=v.AirSeconds;
                return new Reading(slide?Stage.Slide:Stage.Air,slide?"SKLUZ PO SVAHU":"LET NA SVAH",speed,
                    Floor(v.Rank)+" · "+(slide?"k vodárně":"bez korekce"),low:true);
            }
            if(l||r)
            {
                double leftX=TrimX(v,-1),rightX=TrimX(v,1);
                return new Reading(Stage.Aim,"DOLADĚNÍ DOPADU",speed,"Jednou: šipka / klik",true,true,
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

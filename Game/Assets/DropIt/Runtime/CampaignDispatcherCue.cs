using System;

namespace DropIt
{
    // Transparent, one-shot presentation rule. No input, persistence, random
    // draws, time scaling, milestones or effects on the wash cycle belong here.
    internal static class CampaignDispatcherCue
    {
        internal const string Flag="-campaignDispatcher";
        internal const string WitnessFlag="-campaignDispatcherWitness";
        internal const string Portrait="DropIt/InkHud/Dispecer";
        internal const string LineOne="Reklamace věčnosti.",LineTwo="Váš pád evidujeme.";
        internal const double Seconds=3.10;

        internal static bool Has(string[] args,string flag)=>args!=null&&Array.IndexOf(args,flag)>=0;
        internal static bool Requested(string[] args,bool editor,bool batch)=>
            !editor&&!batch&&Has(args,Flag)&&Has(args,"-campaignSlice")&&
            !Has(args,"-campaignProof")&&!Has(args,WitnessFlag)&&!Has(args,"-layoutSeed")&&
            !Has(args,"-campaignMicro")&&!Has(args,"-devInfiniteMass")&&!Has(args,"-devBoard");

        // This is the one authored rear office, not a phase called Hell.
        // Confirm the art separately on the current stack before showing it.
        internal static int Room(CampaignPlan layout)
        {
            if(layout?.DetachedCore!=true)return -1;
            var last=layout.At(CampaignPhase.Deep).Last;
            return last>0&&last<layout.CoreCeiling&&layout.PhaseAt(last)==CampaignPhase.Deep?last:-1;
        }

        internal static bool Crossing(int room,double fromTime,double fromY,double toTime,double toY,bool precedingOpen)=>
            room>0&&precedingOpen&&double.IsFinite(fromTime)&&double.IsFinite(toTime)&&fromTime>=0&&toTime>fromTime&&
            double.IsFinite(fromY)&&double.IsFinite(toY)&&fromY>=Fall.SlabY(room-1)&&
            toY<Fall.SlabY(room-1)&&toY>Fall.SlabY(room);

        internal readonly struct Panel
        {
            public readonly int Left,Bottom,Width,Height;
            public Panel(int left,int bottom,int width,int height){Left=left;Bottom=bottom;Width=width;Height=height;}
        }

        // All units here are target pixels. Do not cover the main shaft or
        // squeeze Czech text into an unreadable strip just to show a portrait.
        internal static bool Fit(int width,int height,double left,double bottom,double right,double top,
            double shaftLeft,out Panel panel)
        {
            panel=default;
            if(width<1||height<1||!double.IsFinite(left)||!double.IsFinite(bottom)||
                !double.IsFinite(right)||!double.IsFinite(top)||!double.IsFinite(shaftLeft)||
                left<0||bottom<0||right>width||top>height||right<=left||top<=bottom)return false;
            const int Pad=24,NoTouch=16;
            int x=(int)Math.Ceiling(left+Pad);
            double field=Math.Min(right-Pad,shaftLeft-NoTouch)-x;
            if(field<232||top-bottom<510)return false;
            int w=(int)Math.Floor(Math.Min(268,field));
            int h=90+(w-40)*13/16; // Portrait retains its 512:416 aspect.
            int y=(int)Math.Floor(bottom+(top-bottom)*.37);
            if(y<bottom+Pad||y+h+6>top-Math.Max(95,(top-bottom)*.116))return false;
            panel=new Panel(x,y,w,h);
            return true;
        }
    }

    // Fixed-step samples, independent of the rate that draws the portrait.
    // A replacement stack or a new clock cannot inherit a previous sweep.
    internal struct CampaignDispatcherSweep
    {
        TowerStack stack;
        double time,bottom;
        bool seeded;
        internal bool Sample(TowerStack course,int room,double at,double y,bool opening)
        {
            if(course==null||!double.IsFinite(at)||!double.IsFinite(y)||at<0)
            {this=default;return false;}
            bool entered=seeded&&ReferenceEquals(course,stack)&&
                CampaignDispatcherCue.Crossing(room,time,bottom,at,y,opening);
            stack=course;time=at;bottom=y;seeded=true;
            return entered;
        }
    }
}

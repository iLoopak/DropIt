using System;

namespace DropIt
{
    internal enum StoryPreludeFrame { None,Pair,Missing,RoofTag,Copy }

    // Only the art printed over an existing screen. Does not advance a reveal
    // or decide what a run earned; those states belong to the game.
    internal sealed class CampaignStoryPrelude
    {
        internal const string Flag="-campaignStoryPrelude";
        internal const string Roof="UCHOVEJTE OBAL",Copy="KOPIE ŽÁDOSTI";
        internal const double Turn=.78, Hold=3.80;
        internal const int PanelW=768,PanelH=232;
        bool titleLeft,launched,warmupSeen;
        long copyAttempt;
        double waiting,left;

        internal static bool Requested(string[] args,bool editor,bool batch)
        {
            bool Has(string flag)=>args!=null&&Array.IndexOf(args,flag)>=0;
            return !editor&&!batch&&Has(Flag)&&Has("-campaignSlice")&&!Has("-campaignMicro")&&
                !Has("-layoutSeed")&&!Has("-campaignProof")&&!Has("-devBoard")&&!Has("-devInfiniteMass");
        }

        // Suspensions and fast paths consume the opportunity without replaying
        // a missed line. A return from the Workshop can't resume a half scene.
        internal StoryPreludeFrame Read(bool title,bool covered,bool focused,bool quiet,Fall.Phase phase,
            long receiptAttempt,bool verifiedWarmup,bool deeper,double dt)
        {
            if(phase!=Fall.Phase.Aiming)launched=true;
            double seconds=double.IsFinite(dt)?Math.Max(dt,0):0;
            if(title&&!titleLeft)
            {
                if(!focused)return StoryPreludeFrame.None;
                // Unity may report an entire loading stall on the first frame.
                // Keep the paired print legible; never touch the stock cover's input clock.
                if(!quiet)waiting=Math.Min(Turn,waiting+Math.Min(.14,seconds));
                return quiet||waiting>=Turn?StoryPreludeFrame.Missing:StoryPreludeFrame.Pair;
            }
            titleLeft=true;
            bool stopped=phase==Fall.Phase.Stopped;
            bool newWarmup=stopped&&verifiedWarmup&&receiptAttempt>0&&!warmupSeen;
            if(newWarmup)
            {
                warmupSeen=true;
                if(!covered&&!deeper&&focused)
                {copyAttempt=receiptAttempt;left=Hold;}
            }
            if(!focused||covered||(copyAttempt!=0&&(!stopped||!verifiedWarmup||deeper||receiptAttempt!=copyAttempt)))
            {HideCopy();return StoryPreludeFrame.None;}
            if(copyAttempt!=0)
            {
                if(!newWarmup)left=Math.Max(0,left-seconds);
                if(left>0)return StoryPreludeFrame.Copy;
                HideCopy();
            }
            return !launched&&phase==Fall.Phase.Aiming?StoryPreludeFrame.RoofTag:StoryPreludeFrame.None;
        }

        internal double CopySeconds=>left;
        internal void HideCopy(){copyAttempt=0;left=0;}

        internal static bool Warmup(Fall sim,EconomyFinish finish,in EconomyReceipt receipt,bool readableReceipt)
        {
            if(!readableReceipt||finish!=EconomyFinish.Paid||receipt.Attempt<=0||receipt.Warmup<=0||
                receipt.Credited<receipt.Warmup||sim?.State!=Fall.Phase.Stopped||sim.DeveloperMass||
                sim.Stack?.Campaign?.DetachedCore!=true||!sim.IsOpen(0)||!sim.IsOpen(1))return false;
            return true;
        }

        internal readonly struct Box
        {
            internal readonly int X,Y,Width,Height;
            internal Box(int x,int y,int w,int h){X=x;Y=y;Width=w;Height=h;}
        }

        // Render target pixels. Title panel uses the original stock's free
        // print margin; the roof and the clue get the left gutter only.
        internal static bool Fit(StoryPreludeFrame frame,int w,int h,double left,double bottom,double right,
            double top,double shaftLeft,out Box place)
        {
            place=default;
            if(w<=0||h<=0||left<0||bottom<0||right>w||top>h||!double.IsFinite(left)||
                !double.IsFinite(bottom)||!double.IsFinite(right)||!double.IsFinite(top)||
                !double.IsFinite(shaftLeft)||right<=left||top<=bottom)return false;
            int x,y,span,rise;
            if(frame is StoryPreludeFrame.Pair or StoryPreludeFrame.Missing)
            {
                if((double)w/h<1.18)return false; // Taller title has a different button and no free strip.
                x=(int)Math.Ceiling(Math.Max(left+12,.061*w));
                y=(int)Math.Ceiling(Math.Max(bottom+10,.079*h));
                double maxX=Math.Min(right-12,.445*w),maxY=Math.Min(top-12,.251*h);
                span=(int)Math.Floor(Math.Min(412,Math.Min(maxX-x,(maxY-y)*PanelW/PanelH)));
                if(span<198)return false;
                rise=span*PanelH/PanelW;
            }
            else if(frame is StoryPreludeFrame.RoofTag or StoryPreludeFrame.Copy)
            {
                if(w<1000||h<640)return false;
                bool roof=frame==StoryPreludeFrame.RoofTag;
                x=(int)Math.Ceiling(Math.Max(left+22,.039*w));
                y=(int)Math.Ceiling(Math.Max(bottom+18,(roof ? .188 : .51)*h));
                double free=Math.Min(right-18,shaftLeft-16)-x;
                if(free<(roof?178:216))return false;
                span=(int)Math.Floor(Math.Min(free,roof?192:300));
                rise=roof?36:span*PanelH/PanelW;
                if(y+rise+8>Math.Min(top-16,.73*h))return false;
            }
            else return false;
            place=new Box(x,y,span,rise);
            return true;
        }
    }
}

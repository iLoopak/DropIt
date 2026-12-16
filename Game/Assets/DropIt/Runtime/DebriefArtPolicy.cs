using System;

namespace DropIt
{
    // Geometry only, in bottom-left-origin screen pixels. Nothing in this layer
    // can create a case, affect the fall, or change a figure on the receipt.
    internal readonly struct DebriefScreenRect
    {
        public readonly float Left,Bottom,Right,Top;
        public float Width=>Right-Left;
        public float Height=>Top-Bottom;
        public bool Valid=>float.IsFinite(Left)&&float.IsFinite(Bottom)&&float.IsFinite(Right)&&
            float.IsFinite(Top)&&Width>0&&Height>0&&float.IsFinite(Width)&&float.IsFinite(Height);
        public DebriefScreenRect(float left,float bottom,float right,float top)
        {Left=left;Bottom=bottom;Right=right;Top=top;}
        public bool Contains(in DebriefScreenRect r)=>Valid&&r.Valid&&Left<=r.Left&&Bottom<=r.Bottom&&Right>=r.Right&&Top>=r.Top;
        public bool Overlaps(in DebriefScreenRect r)=>Valid&&r.Valid&&Left<r.Right&&Right>r.Left&&Bottom<r.Top&&Top>r.Bottom;
        public DebriefScreenRect Intersect(in DebriefScreenRect r)=>
            new(Math.Max(Left,r.Left),Math.Max(Bottom,r.Bottom),Math.Min(Right,r.Right),Math.Min(Top,r.Top));
        public DebriefScreenRect Move(float x,float y)=>new(Left+x,Bottom+y,Right+x,Top+y);
    }

    internal static class DebriefArtPolicy
    {
        internal const string Flag="-debriefArtPilot", Texture="DropIt/Debrief/Revizor";
        internal const float Aspect=1152f/1344f, Gap=12, PaperInset=16, BottomClearance=216;
        // UVs sample only the head and shoulders of the approved D native texture.
        // The cropped edge is hidden by the stock's real 4pt perforation and face.
        internal const float PeekU=.14f, PeekV=.26f, PeekWidth=.74f, PeekHeight=.705f;
        internal const float PeekOverlap=9, PeekShift=122, PeekMaxPixels=140, PeekMinPixels=112;
        internal const float ShadowRight=3, ShadowDown=4;
        const float MinWidth=1120, MinHeight=680, MinPortraitHeight=152, MaxPortraitHeight=260;

        public static bool TryPeek(in DebriefScreenRect canvas,in DebriefScreenRect safe,
            in DebriefScreenRect paper,float scale,out DebriefScreenRect portrait,out float movePixels)
        {
            portrait=default;movePixels=0;
            if(!float.IsFinite(scale)||scale<=0||!canvas.Valid||!safe.Valid)return false;
            var usable=canvas.Intersect(safe);
            if(usable.Width<MinWidth||usable.Height<MinHeight||!usable.Contains(paper))return false;
            float floor=Math.Max(canvas.Bottom+BottomClearance*scale,usable.Bottom+PaperInset*scale);
            float push=Math.Min(Math.Min(PeekShift*scale,PeekMaxPixels),paper.Bottom-floor-ShadowDown*scale);
            if(push<PeekMinPixels)return false;
            var displayed=paper.Move(0,-push);
            // Stock top was already below Dílna; keeping the portrait beneath
            // that line leaves F1/F2 and the fixed wallet rail entirely alone.
            float artTop=paper.Top, artBottom=displayed.Top-PeekOverlap*scale;
            float half=(artTop-artBottom)*Aspect*PeekWidth/PeekHeight*.5f;
            float centre=paper.Left+paper.Width*.44f, padding=PaperInset*scale;
            var placement=new DebriefScreenRect(centre-half,artBottom,centre+half,artTop);
            var paperShadow=displayed.Move(ShadowRight*scale,-ShadowDown*scale);
            if(placement.Left<paper.Left+padding||placement.Right>paper.Right-padding||
                !usable.Contains(placement)||!usable.Contains(displayed)||!usable.Contains(paperShadow))return false;
            portrait=placement;movePixels=push;
            return true;
        }

        public static bool Requested(bool liveCampaign,string[] args)=>
            liveCampaign&&args!=null&&Array.IndexOf(args,Flag)>=0;
        // Only called by the existing live 'Paid' settlement display. The first
        // qualifying drop has the warm-up row; credit total is not an art gate.
        public static bool Eligible(in EconomyReceipt receipt,bool verifiedIntro)=>
            verifiedIntro&&receipt.Attempt>0&&receipt.Warmup==0;

        public static bool TryPlace(in DebriefScreenRect canvas,in DebriefScreenRect safe,
            in DebriefScreenRect paper,float scale,out DebriefScreenRect portrait)
        {
            portrait=default;
            if(!float.IsFinite(scale)||scale<=0||!canvas.Valid||!safe.Valid)return false;
            var usable=canvas.Intersect(safe);
            if(usable.Width<MinWidth||usable.Height<MinHeight||!usable.Contains(paper))return false;
            // Do not insert art left of the receipt; that is the live landing
            // corridor. Keep the low stopped HUD (including spent Ráz) intact.
            float floor=Math.Max(canvas.Bottom+BottomClearance*scale,usable.Bottom+PaperInset*scale);
            float top=paper.Bottom-Gap*scale;
            float height=Math.Min(Math.Min(top-floor,MaxPortraitHeight*scale),
                (paper.Width-2*PaperInset*scale)/Aspect);
            if(height<MinPortraitHeight)return false;
            float half=height*Aspect*.5f, centre=paper.Left+paper.Width*.5f;
            var placement=new DebriefScreenRect(centre-half,top-height,centre+half,top);
            if(!usable.Contains(placement))return false;
            portrait=placement;
            return true;
        }
    }

    internal struct DebriefArtReveal
    {
        internal const double Duration=.16;
        long newest;
        double started;
        bool fading;

        // A given receipt only fades the first time its art can actually fit.
        // Closing the rail (e.g. opening Dílna) settles the fade immediately.
        public float Show(long attempt,double now,bool reduced)
        {
            if(attempt<=0||!double.IsFinite(now))return 0;
            if(attempt>newest){newest=attempt;started=now;fading=!reduced;}
            if(attempt!=newest)return 0;
            if(reduced||now-started>=Duration)fading=false;
            return fading?(float)(.42+.58*Math.Clamp((now-started)/Duration,0,1)):1;
        }
        public void Hide()=>fading=false;
    }
}

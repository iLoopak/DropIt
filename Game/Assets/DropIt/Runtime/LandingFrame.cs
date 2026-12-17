using System;

namespace DropIt
{
    // Framing only: trusts the authored hot range rather than inventing
    // floor indices. Unit-tested without any Unity render/scene dependency.
    internal static class LandingFrame
    {
        internal const double MinAspect=1, MaxAspect=2.40;
        internal const double RoomHalfWidth=6.14, Front=-1.42, Rear=2.86;
        internal const double TailDepth=8.85, TailLength=13.0;
        internal const int Lead=2; // The unchanged Mixed24 stream holds this ahead.
        // Match Miniature's Euler(4,-9,0) ortho camera in world units.
        static readonly double SinPitch=Math.Sin(Math.PI/45), CosPitch=Math.Cos(Math.PI/45);
        static readonly double SinYaw=Math.Sin(Math.PI/20), CosYaw=Math.Cos(Math.PI/20);
        static readonly double RightX=CosYaw,RightZ=SinYaw,UpX=-SinYaw*SinPitch,UpY=CosPitch,UpZ=CosYaw*SinPitch;
        static readonly double UiReference=Math.Pow(1440,.6)*Math.Pow(900,.4);

        internal readonly struct Plan
        {
            public readonly bool Valid,Technical;
            public readonly int AuthoredBelow;
            public readonly double FocusX,FocusY,Orthographic,BottomY,TopY,SafeLeft,SafeRight,Aspect;
            internal Plan(int n,bool technical,double x,double y,double h,double lo,double hi,double left,double right,double aspect)
            {
                Valid=true;Technical=technical;AuthoredBelow=n;FocusX=x;FocusY=y;Orthographic=h;
                BottomY=lo;TopY=hi;SafeLeft=left;SafeRight=right;Aspect=aspect;
            }
            public (double x,double y) Project(double x,double y,double z)=>
                (.5+((x-FocusX)*RightX+z*RightZ)/(2*Orthographic*Aspect),
                 .5+((x-FocusX)*UpX+(y-FocusY)*UpY+z*UpZ)/(2*Orthographic));
        }

        // The technical label requires that the existing material/section
        // are indeed the authored catch. An arbitrary last row isn't ground.
        internal static Plan Choose(int stop,int lastAuthored,int firstLive,int lastLive,bool technical,double slabY,double spacing,double aspect)
        {
            if(stop<0||stop>lastAuthored||firstLive>stop||lastLive<stop||lastLive>lastAuthored||
                !double.IsFinite(slabY)||!double.IsFinite(spacing)||spacing<=0||!double.IsFinite(aspect)||
                aspect<MinAspect||aspect>MaxAspect||technical!=(stop==lastAuthored))return default;
            int n=Math.Min(Lead,Math.Min(lastAuthored-stop,lastLive-stop));
            if(!technical&&n<=0)return default;
            // Keep the entire tower in a single scene corridor. At 640/480
            // the 348pt right receipt starts at x≈.713 even if it wasn't
            // shown in the previous frame. Reserve it unconditionally:
            // a paid receipt must not make the camera cut to another angle.
            double referenceScaleOverWidth = Math.Pow(aspect,-.4)/UiReference;
            double left=Math.Max(.155,284*referenceScaleOverWidth);
            double right=Math.Min(.840,1-405*referenceScaleOverWidth);
            double pxlo=-RoomHalfWidth*RightX+Front*RightZ-.10;
            double pxhi= RoomHalfWidth*RightX+Rear*RightZ+.10;
            // The camera fits an actual lower slab, not just the gap
            // beneath the washer. The real after-stop slab thickness is .65 m.
            double lo=slabY-(technical?TailDepth:n*spacing+.72);
            double hi=slabY+4.25;
            double projectedBottom=UpY*lo+UpX*RoomHalfWidth+UpZ*Front;
            double projectedTop=UpY*hi-UpX*RoomHalfWidth+UpZ*Rear;
            var w=(pxhi-pxlo)/(2*aspect*(right-left));
            double h=Math.Max(7.10,Math.Max(w,(projectedTop-projectedBottom+.55)*.5));
            double centre=(pxlo+pxhi)*.5;
            double fX=(centre-(left+right-1)*h*aspect)/RightX;
            double fY=(projectedBottom+h-.24-UpX*fX)/UpY;
            return new Plan(n,technical,fX,fY,h,lo,hi,left,right,aspect);
        }
    }
}

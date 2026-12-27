using System;

namespace DropIt
{
    // Geometry in the actual footer's coordinates, not inventory or guide state.
    // A renderer may reject an inset whose three live labels have no room.
    internal static class WorkshopGuideInset
    {
        internal readonly struct Plate
        {
            internal readonly float X,Y,W,H;
            internal Plate(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
            internal float Right=>X+W;
            internal float Bottom=>Y+H;
            internal bool Valid=>W>0&&H>0;
        }
        internal readonly struct Layout
        {
            internal readonly Plate Card,Portrait,Metadata;
            internal Layout(in Plate card,in Plate portrait,in Plate metadata)
            {Card=card;Portrait=portrait;Metadata=metadata;}
            internal bool Valid=>Card.Valid&&Portrait.Valid&&Metadata.Valid;
        }
        // Never place art over the hit box or focus brackets of the last row.
        internal static float LastTargetBottom()
        {
            float last=0;
            for(int i=0;i<WorkshopDagChart.Count;i++)
                last=Math.Max(last,WorkshopDagChart.Node(i).Y+WorkshopDagChart.Hit*.5f);
            return last;
        }
        internal static Layout Place(float paperW,float paperH,float paperY,float lastTargetBottom,
            float paragraphLeft,float portraitAspect,bool narrow)
        {
            if(!float.IsFinite(paperW)||!float.IsFinite(paperH)||!float.IsFinite(paperY)||
               !float.IsFinite(lastTargetBottom)||!float.IsFinite(paragraphLeft)||
               !float.IsFinite(portraitAspect)||portraitAspect<.65f||portraitAspect>1.8f||
               paragraphLeft>=paperW||lastTargetBottom<0||paperY<0)return default;
            const float edge=3,clear=12;
            float top=Math.Max(-39,lastTargetBottom+11-paperY);
            float h=Math.Min(176,paperH-6-top);
            float w=narrow?164:194;
            var card=new Plate(edge,top,w,h);
            var meta=new Plate(card.Right+14,0,paragraphLeft-card.Right-14-clear,paperH);
            if(h<142||meta.W<174||card.Right>=paragraphLeft||paperY+card.Y<0)return default;
            // Keep the entire approved texture (head, shoulders and existing
            // drawn hem) inside the cream bevel. Never crop or change the art.
            float lower=h*.870f;
            float artW=Math.Min(w-20,(lower-10)*portraitAspect);
            float artH=artW/portraitAspect;
            if(artH<100)return default;
            var art=new Plate((w-artW)*.5f,lower-artH,artW,artH);
            return new Layout(card,art,meta);
        }
    }
}

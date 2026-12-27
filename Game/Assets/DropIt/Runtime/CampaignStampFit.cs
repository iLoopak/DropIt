using System;

namespace DropIt
{
    // The ink lives inside the existing skewed paper, not the whole HUD.
    // A common optical height keeps Czech words with different lengths from
    // looking like different levels of importance. Width is only a limit.
    internal static class CampaignStampFit
    {
        public const float Left=.10f, Right=.90f, Bottom=.121f, Top=.791f;
        public const float BadgeLeft=.770f, BadgeRight=.974f, BadgeBottom=.735f, BadgeTop=.809f;

        public static int Size(float width,float height,float pixelsPerUnit,float widthEm,float heightEm,int chars)
        {
            if(!float.IsFinite(width)||!float.IsFinite(height)||!float.IsFinite(pixelsPerUnit)||
                !float.IsFinite(widthEm)||!float.IsFinite(heightEm)||
                width<=0||height<=0||pixelsPerUnit<=0||widthEm<=0||heightEm<=0||chars<=0)return 0;
            float pixel=1/Math.Max(.05f,pixelsPerUnit);
            // Dynamic uGUI fonts round each advance to pixels. Leave space
            // for that rounding plus both subpixel ends of the ink.
            float wide=(width-(2+chars*.5f)*pixel)/widthEm;
            // Bangers' Czech acute/caron can rise above 1em. Do not zoom the
            // short titles past this shared ceiling just because they fit.
            float tall=(height-2*pixel)/Math.Max(1.14f,heightEm);
            return (int)Math.Clamp(Math.Floor(Math.Min(wide,tall)),0,96);
        }
    }
}

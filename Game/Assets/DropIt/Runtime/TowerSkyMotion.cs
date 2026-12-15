using System;

namespace DropIt
{
    // Private camera presentation math. No dependency on an attempt, RNG,
    // support lane, pickup, player state, score or economy.
    internal static class TowerSkyMotion
    {
        public const float AtlasWidth=5.12f, AtlasHeight=3.36f;
        public const float MinAspect=4f/3f,MaxAspect=2.40f;
        public const float Distance=53f, Overscan=1.002f;
        public const float HudCeiling=.086f;
        public const float HudEdge=.28f, HudFeather=.061f;
        const float TopFocus=-.62f;

        public static bool Fits(float aspect,float orthographicSize,float near,float far) =>
            float.IsFinite(aspect)&&aspect>=MinAspect&&aspect<=MaxAspect&&
            float.IsFinite(orthographicSize)&&orthographicSize>0&&near<Distance&&far>Distance;

        public static float Phase(float cameraFocusY,double towerDepth)
        {
            if(!float.IsFinite(cameraFocusY)||!double.IsFinite(towerDepth))return 0;
            // Relative height of the camera inside the built upper slice.
            // Short proofs stay high; even the deepest current catch is in
            // the skyline. A literal ground layer is not emitted here.
            return (float)Math.Clamp((TopFocus-cameraFocusY)/Math.Max(144,towerDepth),0,1);
        }
        public static (float farX,float farY,float nearX,float nearY) Shifts(float phase,float cameraFocusX)
        {
            var t=Math.Clamp(phase,0,1);
            // The camera is normally centered; bound any shake or later pan.
            float x=float.IsFinite(cameraFocusX)?Math.Clamp(cameraFocusX,-.40f,.40f):0;
            return (x*.09f,-.024f+.114f*t,x*.17f,-.057f+.357f*t);
        }
        public static (float x,float y) Uv(float ndcX,float ndcY,float aspect,float layerX,float layerY) =>
            (.5f+(ndcX*aspect*Overscan-layerX)/AtlasWidth,
             .5f+(ndcY*Overscan-layerY)/AtlasHeight);

        public static float SideShade(float screenX,float luma)
        {
            var edge=Math.Min(screenX,1-screenX);
            var t=Math.Clamp((edge-HudEdge)/HudFeather,0,1);
            return 1+(Math.Min(1,HudCeiling/Math.Max(.001f,luma))-1)*(1-t*t*(3-2*t));
        }
    }
}

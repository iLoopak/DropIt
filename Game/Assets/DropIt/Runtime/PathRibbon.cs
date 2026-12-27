using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    // Existing line factory for aim marks and launcher rails only. There
    // are no flight-history samples or decorative trajectory ribbons.
    internal static class PathRibbon
    {
        internal static LineRenderer Create(string title, Material mat, float width)
        {
            var line=new GameObject(title).AddComponent<LineRenderer>();
            line.alignment=LineAlignment.View;
            line.useWorldSpace=true;
            line.sharedMaterial=mat;
            line.startWidth=line.endWidth=width;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.positionCount=0;
            return line;
        }
    }
}

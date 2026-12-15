using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // One procedural, pixel-size-independent silhouette, not a row of raycastable
    // UI controls. Teeth are real vertex edges rather than blue cutouts.
    internal sealed class ReceiptStock : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=GetPixelAdjustedRect();
            const float edge=4;
            int count=Mathf.Max(1,Mathf.RoundToInt(r.width/12));
            void Vertex(float x,float y)=>mesh.AddVert(new Vector3(x,y,0),color,Vector2.zero);
            Vertex(r.xMin,r.yMin+edge);Vertex(r.xMin,r.yMax-edge);
            Vertex(r.xMax,r.yMax-edge);Vertex(r.xMax,r.yMin+edge);
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(2,3,0);
            for(int i=0;i<count;i++)
            {
                float a=r.xMin+r.width*i/count,b=r.xMin+r.width*(i+1)/count,m=(a+b)*.5f;
                int v=mesh.currentVertCount;
                Vertex(a,r.yMax-edge);Vertex(m,r.yMax);Vertex(b,r.yMax-edge);
                mesh.AddTriangle(v,v+1,v+2);
                v=mesh.currentVertCount;
                Vertex(a,r.yMin+edge);Vertex(b,r.yMin+edge);Vertex(m,r.yMin);
                mesh.AddTriangle(v,v+1,v+2);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // A flat illustration of the drop load: orange powder-coat, square body,
    // silver window rim and round black door. Baked into the UI mesh, not a
    // second simulated object and not a new game asset.
    internal sealed class WorkshopWasher : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect p=rectTransform.rect;
            Vector2 P(float x,float y)=>new Vector2(p.xMin+p.width*x,p.yMax-p.height*y);
            void Quad(Color32 c,float x0,float y0,float x1,float y1,float x2,float y2,float x3,float y3)
            {
                int i=v.currentVertCount;
                v.AddVert(P(x0,y0),c,Vector2.zero);v.AddVert(P(x1,y1),c,Vector2.zero);
                v.AddVert(P(x2,y2),c,Vector2.zero);v.AddVert(P(x3,y3),c,Vector2.zero);
                v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
            }
            void Box(Color32 c,float x,float y,float w,float h)=>Quad(c,x,y,x+w,y,x+w,y+h,x,y+h);
            void Ellipse(Color32 c,float x,float y,float a,float b)
            {
                const int points=36;
                int index=v.currentVertCount;
                v.AddVert(P(x,y),c,Vector2.zero);
                for(int s=0;s<points;s++)
                {
                    float t=s*Mathf.PI*2/points;
                    v.AddVert(P(x+a*Mathf.Cos(t),y+b*Mathf.Sin(t)),c,Vector2.zero);
                }
                for(int s=0;s<points;s++)v.AddTriangle(index,index+1+s,index+1+(s+1)%points);
            }
            Color32 Dark=new Color32(15,21,35,255), Body=new Color32(245,105,46,255),
                Cream=new Color32(255,235,203,255), Top=new Color32(255,174,90,255),
                Side=new Color32(151,61,38,255);
            Ellipse(new Color32(8,12,22,148),.49f,.93f,.43f,.049f);
            Quad(Dark,.09f,.18f,.22f,.08f,.94f,.08f,.94f,.82f);
            Box(Dark,.08f,.17f,.72f,.73f);
            Quad(Side,.78f,.24f,.91f,.13f,.91f,.79f,.78f,.88f);
            Quad(Top,.10f,.20f,.24f,.11f,.91f,.13f,.78f,.22f);
            Box(Body,.105f,.205f,.673f,.670f);
            Box(Top,.113f,.228f,.657f,.125f);
            Box(new Color32(193,72,37,255),.113f,.348f,.657f,.024f);
            Box(new Color32(68,39,36,255),.160f,.268f,.185f,.037f);
            Box(new Color32(242,182,117,255),.177f,.279f,.148f,.010f);
            Ellipse(Dark,.68f,.288f,.048f,.047f);
            Ellipse(Cream,.675f,.282f,.029f,.027f);
            Ellipse(new Color32(191,62,34,255),.451f,.621f,.251f,.248f);
            Ellipse(Cream,.434f,.602f,.240f,.228f);
            Ellipse(new Color32(122,145,159,255),.438f,.617f,.209f,.196f);
            Ellipse(Dark,.434f,.606f,.187f,.173f);
            Ellipse(new Color32(29,48,68,255),.437f,.606f,.155f,.141f);
            Quad(new Color32(104,150,166,255),.324f,.545f,.437f,.493f,.490f,.511f,.353f,.586f);
            Quad(new Color32(68,98,118,255),.383f,.662f,.534f,.616f,.535f,.635f,.402f,.684f);
            Box(Cream,.657f,.539f,.068f,.087f);
            Box(new Color32(82,92,104,255),.684f,.561f,.022f,.036f);
            Box(Dark,.128f,.876f,.103f,.031f);
            Box(Dark,.652f,.876f,.103f,.031f);
        }
    }
}

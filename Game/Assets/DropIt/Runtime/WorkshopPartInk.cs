using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Original drafting glyphs for the six visible leaf subjects, drawn on the
    // foldout and in the seals from one recipe. Compass lines aren't UI targets.
    internal sealed class WorkshopPartInk : MaskableGraphic
    {
        int plate=-1;
        public void SetPlate(int index)
        {
            if(plate==index)return;
            plate=index;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(plate<0)return;
            var b=rectTransform.rect;
            float m=Mathf.Min(b.width,b.height)/72;
            Vector2 Point(float x,float y)=>b.center+new Vector2(x,-y)*m;
            void Segment(Vector2 a,Vector2 z,float width)
            {
                if((z-a).sqrMagnitude<.0001f)return;
                var d=(z-a).normalized;
                var n=new Vector2(d.y,-d.x)*(width*m*.5f);
                int i=mesh.currentVertCount;
                mesh.AddVert(a+n,color,Vector2.zero);mesh.AddVert(z+n,color,Vector2.zero);
                mesh.AddVert(z-n,color,Vector2.zero);mesh.AddVert(a-n,color,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
            }
            void S(float ax,float ay,float bx,float by,float w=2.8f)=>Segment(Point(ax,ay),Point(bx,by),w);
            void Box(float x,float y,float w,float h,float pen=2.5f)
            {
                S(x,y,x+w,y,pen);S(x+w,y,x+w,y+h,pen);S(x+w,y+h,x,y+h,pen);S(x,y+h,x,y,pen);
            }
            void Circle(float x,float y,float radius,float stroke=2.3f)
            {
                const int n=28;
                for(int i=0;i<n;i++)
                {
                    float a=2*Mathf.PI*i/n,d=2*Mathf.PI*(i+1)/n;
                    S(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),
                        x+radius*Mathf.Cos(d),y+radius*Mathf.Sin(d),stroke);
                }
            }
            void Arrow(float ax,float ay,float bx,float by)
            {
                var a=new Vector2(ax,ay);var z=new Vector2(bx,by);
                var d=(z-a).normalized;
                var n=new Vector2(d.y,-d.x);
                var l=z-8*d+n*5;var r=z-8*d-n*5;
                S(ax,ay,bx,by,3.8f);S(bx,by,l.x,l.y,3.7f);S(bx,by,r.x,r.y,3.7f);
            }
            switch(plate)
            {
                case 0:
                    // Lens, interrupted floor and straight sight ray.
                    Circle(0,-12,13);Circle(0,-12,6);
                    Box(-29,13,22,6);Box(7,13,22,6);
                    S(0,3,0,7,2);Arrow(0,10,0,27);
                    S(-26,-13,-22,-13,1.9f);S(22,-13,26,-13,1.9f);
                    break;
                case 1:
                    // Visible load-bearing zigzag, not a fictional second purchasable lens.
                    Box(-27,-15,54,30);
                    for(int i=0;i<4;i++){float x=-27+i*13.5f;S(x,15,x+13.5f,-15,2.1f);}
                    Arrow(-17,-28,-17,-17);Arrow(17,-28,17,-17);
                    break;
                case 2:
                    // Ordinary chair silhouette in the optical scan corridor.
                    Box(-9,-25,19,18);
                    S(-7,-6,-7,4);Box(-13,4,26,6);
                    S(0,10,0,24);S(-13,24,13,24);
                    S(-25,-13,-25,-3,1.8f);S(25,-13,25,-3,1.8f);
                    S(-25,7,-25,17,1.8f);S(25,7,25,17,1.8f);
                    break;
                case 3:
                    Arrow(-28,0,28,0);S(-27,-12,-11,-12,2.4f);
                    S(-21,12,-7,12,2.4f);S(-10,22,1,22,2);
                    break;
                case 4:
                    Box(-29,-9,20,36);Box(10,0,20,27);
                    S(-29,2,-9,2,2);S(-29,14,-9,14,2);S(10,12,30,12,2);
                    S(-19,-16,-7,-24,2.1f);S(-7,-24,5,-25,2.1f);Arrow(5,-25,20,-7);
                    break;
                case 5:
                    S(-29,12,22,-2,4.0f);S(-6,7,3,24,2.7f);S(3,24,12,3,2.7f);
                    S(-22,-7,-9,4,2.7f);Arrow(-9,4,22,-25);
                    break;
            }
        }
    }
}

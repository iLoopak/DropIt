using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Transparent vector overlays for the original poster: dashed preview
    // routes, distinct solid ownership, and a focus notch seen without color.
    internal sealed class WorkshopInk : MaskableGraphic
    {
        public enum Mark { Route, Halo, Focus, Nameplate, Back, Notch }
        Mark mark;
        Vector2[] controls;
        bool dashed;
        public void SetMark(Mark shape,Vector2[] path=null)
        {mark=shape;controls=path;SetVerticesDirty();}
        public void SetDash(bool value)
        {if(dashed!=value){dashed=value;SetVerticesDirty();}}

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var b=rectTransform.rect;
            Vector2 Top(Vector2 v)=>new(b.xMin+v.x,b.yMax-v.y);
            int V(Vector2 pt)
            {
                int i=mesh.currentVertCount;
                mesh.AddVert(pt,color,Vector2.zero);
                return i;
            }
            void Tri(Vector2 a,Vector2 b1,Vector2 c)
            {
                int i=V(a);V(b1);V(c);mesh.AddTriangle(i,i+1,i+2);
            }
            void Quad(Vector2 a,Vector2 b1,Vector2 c,Vector2 d)
            {
                int i=V(a);V(b1);V(c);V(d);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
            }
            void Stroke(Vector2 a,Vector2 zz,float width)
            {
                var d=(zz-a).normalized;
                var n=new Vector2(-d.y,d.x)*(.5f*width);
                Quad(a+n,zz+n,zz-n,a-n);
            }
            switch(mark)
            {
                case Mark.Route:
                    if(controls==null||controls.Length!=4)return;
                    Vector2 Eval(float t)
                    {
                        float a=1-t;
                        return Top(controls[0]*(a*a*a)+controls[1]*(3*a*a*t)+controls[2]*(3*a*t*t)+controls[3]*(t*t*t));
                    }
                    int segments=(controls[3]-controls[0]).magnitude<85?24:72;
                    for(int i=0;i<segments;i++)
                        if(!dashed||i%6<4)Stroke(Eval((float)i/segments),Eval((float)(i+1)/segments),dashed?3.5f:4.6f);
                    break;
                case Mark.Halo or Mark.Focus:
                    const int steps=40;
                    float radius=b.height*.5f-3;
                    for(int i=0;i<steps;i++)
                    {
                        float t=2*Mathf.PI*i/steps, u=2*Mathf.PI*(i+1)/steps;
                        Vector2 P(float a,float r)=>b.center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                        float thick=mark==Mark.Focus?3.5f:2;
                        Quad(P(t,radius),P(u,radius),P(u,radius-thick),P(t,radius-thick));
                    }
                    if(mark==Mark.Focus)
                        Tri(b.center+new Vector2(radius-1,7),b.center+new Vector2(radius+8,0),b.center+new Vector2(radius-1,-7));
                    break;
                case Mark.Nameplate:
                    Quad(Top(new Vector2(12,0)),Top(new Vector2(b.width,0)),
                        Top(new Vector2(b.width-10,b.height)),Top(new Vector2(0,b.height)));
                    break;
                case Mark.Notch:
                    Tri(Top(new Vector2(0,0)),Top(new Vector2(b.width,b.height*.5f)),Top(new Vector2(0,b.height)));
                    break;
                case Mark.Back:
                    Vector2 tl=Top(new Vector2(1,1)),a1=Top(new Vector2(b.width-11,1)),
                        a2=Top(new Vector2(b.width-1,10)),br=Top(new Vector2(b.width-1,b.height-1)),
                        bl=Top(new Vector2(1,b.height-1));
                    Stroke(tl,a1,2.4f);Stroke(a1,a2,2.4f);Stroke(a2,br,2.4f);Stroke(br,bl,2.4f);Stroke(bl,tl,2.4f);
                    break;
            }
        }
    }
}

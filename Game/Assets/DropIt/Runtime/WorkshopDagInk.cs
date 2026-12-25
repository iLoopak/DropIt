using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed class WorkshopDagInk : MaskableGraphic
    {
        int highlighted=-1;
        internal void Trace(int i){if(highlighted!=i){highlighted=i;SetVerticesDirty();}}
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r=rectTransform.rect;
            if(r.width<=0||r.height<=0)return;
            Vector2 P(float x,float y)=>new(r.xMin+x,r.yMax-y);
            void Strip(Vector2 a,Vector2 b,float width,Color tint)
            {
                var d=(b-a).normalized;
                var n=new Vector2(-d.y,d.x)*(width*.5f);
                int i=v.currentVertCount;
                v.AddVert(a+n,tint,Vector2.zero);v.AddVert(b+n,tint,Vector2.zero);
                v.AddVert(b-n,tint,Vector2.zero);v.AddVert(a-n,tint,Vector2.zero);
                v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
            }
            for(int i=0;i<WorkshopSkillCatalog.BranchCount;i++)
            {
                float y=WorkshopDagChart.Node(i*WorkshopDagChart.Cols+1).Y;
                if(i%2==0)
                {
                    var a=P(211,y-29);var b=P(1162,y-35);
                    var c=P(1153,y+38);var d=P(205,y+41);
                    int n=v.currentVertCount;
                    var tint=new Color32(218,172,111,113);
                    v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);
                    v.AddVert(c,tint,Vector2.zero);v.AddVert(d,tint,Vector2.zero);
                    v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);
                }
                Strip(P(205,y+45),P(1157,y+44),1.25f,new Color32(155,113,110,110));
            }
            // Base edges are always the real graph within a lane. Cross-lane
            // dependency wires are drawn only when inspecting either endpoint.
            // Two passes keep the inspected wire above a crowded crossing.
            foreach(bool emphasis in new[]{false,true})
            {
                int ordinal=0;
                foreach(var e in WorkshopDagChart.Edges)
                {
                    int channel=ordinal++%3;
                    bool selected=e.From==highlighted||e.To==highlighted;
                    if(selected!=emphasis)continue;
                    var a=WorkshopDagChart.Node(e.From);var b=WorkshopDagChart.Node(e.To);
                    bool same=a.Lane==b.Lane;
                    if(!same&&!selected)continue;
                    float xa=a.X,ya=a.Y,xb=b.X,yb=b.Y,sign=xb>=xa?1f:-1f;
                    float thickness=selected?(e.Alternative?3.7f:5.0f):e.Alternative?2.45f:3.3f;
                    Color tint=e.Alternative?(selected?WorkshopComicStock.Rust:new Color32(160,105,95,232)):
                        selected?WorkshopComicStock.Ink:new Color32(88,87,139,220);
                    void Segment(float ux,float uy,float vx,float vy)
                    {
                        var u=P(ux,uy);var w=P(vx,vy);
                        if(!e.Alternative){Strip(u,w,thickness,tint);return;}
                        float l=(w-u).magnitude;
                        if(l<1f)return;
                        for(float t=0;t<l;t+=12f)
                            Strip(Vector2.Lerp(u,w,t/l),Vector2.Lerp(u,w,Mathf.Min(l,t+6.6f)/l),thickness,tint);
                    }
                    if(same&&Mathf.Abs(a.Column-b.Column)==1)
                    {
                        Segment(xa+28*sign,ya,xb-28*sign,yb);
                    }
                    else if(same)
                    {
                        float side=b.Column%3==0?1f:-1f;
                        float lift=(24f+channel*5f)*side;
                        Segment(xa+19*sign,ya+side*16f,xa+39*sign,ya+lift);
                        Segment(xa+39*sign,ya+lift,xb-35*sign,yb+lift);
                        Segment(xb-35*sign,yb+lift,xb-18*sign,yb+side*16f);
                    }
                    else
                    {
                        float vertical=yb>ya?1f:-1f,exit=b.Column==WorkshopDagChart.Cols-1?-1f:1f;
                        float rail=xb+44f*exit;
                        Segment(xa+23f*sign,ya+14f*vertical,xa+35f*sign,ya+34f*vertical);
                        Segment(xa+35f*sign,ya+34f*vertical,rail,ya+34f*vertical);
                        Segment(rail,ya+34f*vertical,rail,yb-32f*vertical);
                        Segment(rail,yb-32f*vertical,xb+23f*exit,yb-14f*vertical);
                    }
                }
            }
        }
    }
}

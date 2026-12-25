using System;
using System.Collections.Generic;

namespace DropIt
{
    internal sealed partial class PetrifiedSeaMesh
    {
        private const float SeaPi=(float)Math.PI;
        private static float SeaS(float a)=>(float)Math.Sin(a);
        private static float SeaC(float a)=>(float)Math.Cos(a);
        private static float SeaClamp(float a,float lo,float hi)=>Math.Max(lo,Math.Min(hi,a));
        private static float SeaMix(float a,float b,float t)=>a+(b-a)*t;
        private static float SeaEase(float a,float lo,float hi){float t=SeaClamp((a-lo)/(hi-lo),0,1);return t*t*(3-2*t);}
        private static V3 SeaV(float x,float depth,float z)=>new V3(x,-depth,z);
        private static float SeaHash(uint seed,int i)
        {
            uint a=unchecked(seed+0x9e3779b9u*(uint)(i+173));a^=a>>16;a=unchecked(a*0x7feb352du);a^=a>>15;a=unchecked(a*0x846ca68bu);a^=a>>16;
            return (a&0xffffu)/65535f;
        }
        private static float SeaPhase(uint seed)=>6.2831853f*SeaHash(seed,71);
        // Smooth continuous longitudinal profile: all nodes are evaluated in the
        // same coordinate system irrespective of which stream chunk owns them.
        private static float SeaFold(float x,float d,float p)=>d+1.6f*SeaS(x*.53f+d*.078f+p)+.37f*SeaS(x*1.35f-d*.18f+p*.74f);
        private static float SeaBackZ(float x,float d,float p)
        {
            float f=SeaFold(x,d,p);
            return 4.12f+.38f*SeaS(f*.98f)+.24f*SeaS(x*.68f+d*.21f+p)+.16f*SeaC(x*1.58f-d*.37f+p);
        }
        private static float SeaFaultX(float d,float p)=>2.30f*SeaS(d*.084f+p)+.80f*SeaS(d*.21f+p*.7f)-.24f*SeaC(d*.28f+p);
        // A geological layer follows a wavy scalar field. Cutting each mesh
        // face at its actual contour (instead of colouring a square cell)
        // produces long continuous strata even across the triangular lattice.
        private readonly struct SeaSample
        {
            public readonly V3 Point;public readonly float Layer;
            public SeaSample(V3 v,float t){Point=v;Layer=t;}
        }
        private static int SeaRock(int band,float h,bool accent)
        {
            int b=((band%5)+5)%5;float t=(band+.5f)*3.1f/Math.Max(1f,h);
            if(t<.32f)
            {
                if(accent)return b%2==0?4:3;
                return b==0||b==4?3:b==3?1:2;
            }
            if(t<.70f)
            {
                if(accent)return b==2?5:4;
                return b==2?2:b==4?1:3;
            }
            if(accent)return b==2?3:2;
            return b==1||b==4?1:0;
        }
        private static int SeaClip(ReadOnlySpan<SeaSample> v,Span<SeaSample> r,float threshold,bool above)
        {
            int count=0;if(v.Length==0)return count;
            SeaSample last=v[v.Length-1];bool keep=above?last.Layer>=threshold:last.Layer<=threshold;
            foreach(SeaSample a in v)
            {
                bool inside=above?a.Layer>=threshold:a.Layer<=threshold;
                if(inside!=keep)
                {
                    float q=(threshold-last.Layer)/(a.Layer-last.Layer);
                    r[count++]=new SeaSample(last.Point+(a.Point-last.Point)*q,threshold);
                }
                if(inside)r[count++]=a;last=a;keep=inside;
            }
            return count;
        }
        private void SeaLayerStrip(ReadOnlySpan<SeaSample> triangle,float lo,float hi,int mat)
        {
            // Clipping a convex triangle twice yields at most five vertices. No
            // per-face managed lists while the next strip is built during a fall.
            Span<SeaSample> first=stackalloc SeaSample[6],clipped=stackalloc SeaSample[6];
            int n=SeaClip(triangle,first,lo,true),count=SeaClip(first.Slice(0,n),clipped,hi,false);
            for(int j=1;j+1<count;j++)Tri(mat,clipped[0].Point,clipped[j].Point,clipped[j+1].Point);
        }
        private void SeaLayerTriangle(V3 a,V3 b,V3 c,float h,float phase)
        {
            float f(V3 v)=>SeaFold(v.x,-v.y,phase);
            float x=f(a),y=f(b),z=f(c),lo=Math.Min(x,Math.Min(y,z)),hi=Math.Max(x,Math.Max(y,z));
            Span<SeaSample> v=stackalloc SeaSample[3];v[0]=new SeaSample(a,x);v[1]=new SeaSample(b,y);v[2]=new SeaSample(c,z);
            const float size=3.10f;
            for(int n=(int)Math.Floor(lo/size);n<=(int)Math.Floor(hi/size);n++)
            {
                float low=n*size,high=(n+1)*size;
                // A rare narrow calcite lamina is part of the continuous rock,
                // not an independently projected texture or a checker pattern.
                float cut=low+((n%3)==0?.29f:0f);
                if(cut>low)SeaLayerStrip(v,low,cut,SeaRock(n,h,true));
                SeaLayerStrip(v,cut,high,SeaRock(n,h,false));
            }
        }
        private void SeaLayers(V3 a,V3 b,V3 c,V3 d,float h,float p)
        {
            SeaLayerTriangle(a,b,c,h,p);SeaLayerTriangle(a,c,d,h,p);
        }
        private void SeaQuad(int m,V3 a,V3 b,V3 c,V3 d){Tri(m,a,b,c);Tri(m,a,c,d);}
        private void SeaFace(int m,V3 a,V3 b,V3 c,V3 d,V3 inside)
        {
            V3 n=V3.Cross(b-a,c-a);
            if(n.Dot(inside-a)>0)SeaQuad(m,d,c,b,a);else SeaQuad(m,a,b,c,d);
        }
        private static V3 SeaAvg(V3[] a){V3 b=new V3(0,0,0);foreach(V3 c in a)b+=c;return b*(1f/a.Length);}
        private void SeaCap(int m,V3[] a,V3 inner)
        {
            V3 c=SeaAvg(a);
            for(int j=0;j<a.Length;j++)
            {
                V3 u=a[j],v=a[(j+1)%a.Length];
                if(V3.Cross(u-c,v-c).Dot(inner-c)>0)Tri(m,c,v,u);else Tri(m,c,u,v);
            }
        }
        private void SeaJoin(V3[] a,V3[] b,int m,int stripe=-1,bool start=false,bool end=false)
        {
            V3 centre=(SeaAvg(a)+SeaAvg(b))*.5f;
            for(int j=0;j<a.Length;j++)
            {
                int next=(j+1)%a.Length;
                SeaFace(j%3==0&&stripe>=0?stripe:m,a[j],a[next],b[next],b[j],centre);
            }
            if(start)SeaCap(m,a,centre);if(end)SeaCap(m,b,centre);
        }
        // Native rock relief folded into an open U rather than room boxes. The
        // cut face is an irregular profile with real depth and an interior edge.
        private static V3 SeaSide(int sign,int j,float d,float p,float h)
        {
            float u=j/6f,t=d/Math.Max(1f,h);
            float n=.46f*SeaS(d*.39f+p*1.3f+sign)+.24f*SeaS(d*.89f-p*.6f+sign*2)+.32f*SeaS(d*.145f+sign*1.6f+p);
            float opening=5.56f+n+.35f*SeaEase(t,.27f,.43f)-.25f*SeaEase(t,.69f,.95f);
            float back=7.20f;
            float x=SeaMix(opening,back,u)+.25f*SeaS(u*SeaPi*2.5f+d*.66f+p)*SeaS(u*SeaPi);
            x=Math.Max(4.44f,x);
            float z=SeaMix(-.62f,SeaBackZ(back*sign,d,p),u)+.25f*SeaS(d*.46f+u*5f+sign)*SeaS(u*SeaPi);
            return SeaV(sign*x,d,z);
        }
        // The mineralized fracture winds through all depths. This ridge is
        // sculpted with a keel, two secondary folds and a shale/pale seam,
        // evaluated along the same boundaries as the geological background.
        static readonly float[] SeaVeinX={-1f,-.75f,-.29f,.08f,.50f,1f};
        static readonly float[] SeaVeinRelief={.02f,.22f,.53f,.36f,.20f,.02f};
        private static V3 SeaVein(int j,float d,float p)
        {
            float centre=SeaFaultX(d,p),w=.57f+.13f*SeaS(d*.41f+p)+.08f*SeaC(d*.85f-p);
            float xx=centre+w*SeaVeinX[j];
            return SeaV(xx,d,Math.Max(2.61f,SeaBackZ(xx,d,p)-SeaVeinRelief[j]-.045f));
        }
        // Each closed section is fluted. Broad tapering sections (including
        // their back caps) make petrified growth visible as 3-D limestone, not
        // a decal or an assortment of narrow cylindrical rods.
        private static V3[] SeaSection(int side,float x,float d,float z,float wd,float thickness,float height,float tilt,int n)
        {
            var a=new V3[n];
            for(int j=0;j<n;j++)
            {
                float angle=j*2f*SeaPi/n;
                float v=1f+.12f*SeaC(angle*3f+tilt);
                a[j]=SeaV(side*(x+wd*SeaC(angle)*v),d+height*SeaS(angle+tilt*.35f),z+thickness*SeaS(angle)*v);
            }
            return a;
        }
        // Reef: a lobed, tapering bell-shaped growth with three distinct folded
        // petals at its crown. The common base is visibly larger than the tips.
        private void SeaReef(int side,float d,float seed,float scale)
        {
            float z=-.22f+.18f*seed;
            var baseSection=SeaSection(side,5.85f,d+.42f*scale,z,.51f*scale,.43f*scale,.14f*scale,seed,7);
            var throat=SeaSection(side,5.51f,d-.14f*scale,z+.08f,.55f*scale,.48f*scale,.15f*scale,seed+.8f,7);
            SeaJoin(baseSection,throat,5,3,true,false);
            for(int k=0;k<3;k++)
            {
                float lateral=(k-1)*.38f*scale;
                var low=SeaSection(side,5.55f+lateral,d-.15f*scale+k*.04f,z+.14f*(k-1),.29f*scale,.39f*scale,.12f*scale,seed+k,7);
                var mid=SeaSection(side,5.43f+lateral*1.3f,d-.56f*scale-.1f*(k%2),z+.14f*(k-1),.38f*scale,.47f*scale,.16f*scale,seed+k,7);
                var crest=SeaSection(side,5.33f+lateral*1.85f,d-.95f*scale-.22f*(k%2),z+.16f*(k-1),.23f*scale,.32f*scale,.11f*scale,seed+k+.3f,7);
                var tip=SeaSection(side,5.29f+lateral*1.98f,d-1.11f*scale-.22f*(k%2),z+.16f*(k-1),.08f*scale,.13f*scale,.035f*scale,seed+k+.8f,7);
                SeaJoin(low,mid,5,3,false,false);SeaJoin(mid,crest,5,4,false,false);SeaJoin(crest,tip,4,5,false,true);
            }
        }
        // Surf zone: curved beds curl out of the side wall, making a succession
        // of real layered wave crests visible from the descending camera.
        private void SeaWave(int side,float d,float seed,float scale)
        {
            for(int stripe=0;stripe<2;stripe++)
            {
                V3[] last=null;
                for(int j=0;j<=5;j++)
                {
                    float t=j/5f,ang=t*1.9f+.15f;
                    float x=6.22f-(1.14f-.13f*stripe)*SeaS(ang)*scale;
                    float y=d+(.91f-.16f*stripe)*SeaC(ang)*scale+stripe*.22f;
                    float z=-.42f+stripe*.42f+.18f*SeaS(t*SeaPi);
                    float w=(.49f-.16f*t)*scale,dp=(.57f-.24f*t)*scale;
                    var a=SeaSection(side,x,y,z,w,dp,.23f*scale,seed+stripe*.7f+t,7);
                    if(last!=null)SeaJoin(last,a,stripe==0?3:2,stripe==0?4:3,j==1,j==5);
                    last=a;
                }
            }
        }
        // In the abyss the same side profiles turn into angular, split shale
        // plates. A tapered convex facet has visible thickness and a bevel.
        private void SeaFlake(int side,float d,float z,float scale,float seed,int mat)
        {
            V3[] a={SeaV(side*(6.18f+.13f*seed),d+.43f*scale,z),SeaV(side*(5.43f+.20f*seed),d+.15f*scale,z-.18f),SeaV(side*(4.48f+.17f*seed),d-.32f*scale,z-.09f),SeaV(side*5.26f,d-.85f*scale,z+.13f),SeaV(side*6.02f,d-.20f*scale,z+.21f)};
            var b=new V3[a.Length];for(int i=0;i<a.Length;i++)b[i]=a[i]+new V3(side*.22f,-.06f,.47f);
            SeaJoin(a,b,mat,1,true,true);
        }
        private void SeaAbyss(int side,float d,float seed,float scale)
        {
            for(int k=0;k<4;k++)SeaFlake(side,d+.23f*k,-.30f+.43f*k,scale*(.95f-.10f*k),seed,k%3==1?2:0);
        }
        // A handful of rare, multi-storey focal formations. They live at
        // different depths, alternate sides and each has a different silhouette.
        // Their nearest faces are behind the actual moving-machine envelope.
        private static V3[] SeaRibbonSection(int side,float x,float d,float z,float nx,float nd,float width,float thickness,float salt)
        {
            var a=new V3[8];
            for(int j=0;j<a.Length;j++)
            {
                float angle=j*2f*SeaPi/a.Length,scale=1f+.09f*SeaS(3f*angle+salt);
                a[j]=SeaV(side*(x+nx*width*SeaC(angle)*scale),d+nd*width*SeaC(angle)*scale,z+thickness*SeaS(angle));
            }
            return a;
        }
        private void SeaGreatBreak(int side,float depth,float salt)
        {
            // Massive recurved bedding, three overlaid crescents taper toward
            // different tips; the undercut leaves a visible hollow in the wall.
            for(int rib=0;rib<3;rib++)
            {
                V3[] last=null;int steps=12;
                for(int j=0;j<=steps;j++)
                {
                    float t=j/(float)steps,theta=1.48f-(3.67f-rib*.37f)*t;
                    float r=2.86f-rib*.55f-.45f*t;
                    float x=2.90f+r*SeaC(theta),d=depth+4.1f*SeaS(theta)*(1f-rib*.15f)-.15f*rib;
                    float width=(.69f-.14f*rib)*(1f-.62f*t)+.09f;
                    var a=SeaRibbonSection(side,x,d,2.50f+.28f*rib,SeaC(theta),SeaS(theta),width,.42f-.06f*rib,salt+rib);
                    if(last!=null)SeaJoin(last,a,rib==0?3:rib==1?2:4,rib==0?4:3,j==1,j==steps);last=a;
                }
            }
        }
        private void SeaGreatReef(int side,float depth,float salt)
        {
            // A fossil crown has a heavy foot, broad calcite fronds and gaps
            // between its uneven finger-lobes; not a row of repeated coral props.
            var foot=SeaSection(side,3.54f,depth+4.35f,2.65f,.91f,.64f,.35f,salt,9);
            var throat=SeaSection(side,2.91f,depth+2.93f,2.51f,.82f,.62f,.35f,salt+.9f,9);
            SeaJoin(foot,throat,3,5,true,false);
            var crown=SeaSection(side,2.64f,depth+1.55f,2.54f,.98f,.54f,.28f,salt+.33f,9);
            SeaJoin(throat,crown,5,3,false,false);
            for(int k=0;k<7;k++)
            {
                float angle=(k-3)*.43f+.08f*SeaS(salt+k*2.7f),spread=3.0f+ .60f*SeaS(k*2.1f+salt);
                float tipX=2.76f+SeaS(angle)*spread,tipD=depth-4.25f+1.30f*Math.Abs(SeaS(angle))+.54f*SeaS(k*2.2f+salt);
                float rootX=2.61f+.22f*(k-3),rootD=depth+2.06f+ .26f*Math.Abs(k-3);
                V3[] prior=null;int steps=6;
                for(int j=0;j<=steps;j++)
                {
                    float t=j/(float)steps,curve=SeaS(t*SeaPi);
                    float x=SeaMix(rootX,tipX,t)+.34f*curve*SeaS(salt+k),d=SeaMix(rootD,tipD,t);
                    float width=.065f+(.44f+.09f*SeaC(k*2.7f))*SeaS(SeaPi*t);
                    float z=2.61f+.17f*SeaS(k*1.1f)+.10f*curve;
                    var a=SeaRibbonSection(side,x,d,z,SeaC(angle),SeaS(angle),width,.17f+.29f*curve,salt+k);
                    if(prior!=null)SeaJoin(prior,a,k%3==0?3:5,j%3==0?4:3,j==1,j==steps);prior=a;
                    if(j==3||j==4)
                    {
                        float sign=j==3?-1:1, reach=.75f+.24f*SeaC(k*1.72f+salt);
                        SeaFrond(side,x,d,2.52f+.12f*SeaS(k+salt),x+sign*reach+.28f*SeaS(angle),d-1.11f-.21f*SeaC(k+salt),salt+k,k%3==1?4:5);
                    }
                }
            }
        }
        private static V3 SeaGeodePoint(int side,float d,float salt,float radius,float theta,float z)
        {
            float wobble=1f+.075f*SeaS(theta*3f+salt)+.045f*SeaC(theta*7f-salt);
            return SeaV(side*(2.68f+2.45f*radius*wobble*SeaC(theta)),d+4.25f*radius*wobble*SeaS(theta),z+.11f*SeaS(theta*2f+salt));
        }
        private void SeaGeode(int side,float depth,float salt)
        {
            // Actual negative space: a dark cup 1.25m behind its broken rim,
            // not a black decal. Irregular open mineral stone surrounds it.
            const int segments=28;float[] radius={1.04f,.93f,.77f,.58f,.39f};float[] z={3.25f,2.14f,1.82f,2.28f,3.12f};
            for(int j=0;j<segments;j++)
            {
                float a=j*2f*SeaPi/segments,b=(j+1)*2f*SeaPi/segments;
                for(int k=0;k<radius.Length-1;k++)
                {
                    int mat=k==0?1:k==1?(j%5==1?3:2):k==2?(j%6<2?4:1):0;
                    V3 v0=SeaGeodePoint(side,depth,salt,radius[k],a,z[k]),v1=SeaGeodePoint(side,depth,salt,radius[k],b,z[k]),v2=SeaGeodePoint(side,depth,salt,radius[k+1],b,z[k+1]),v3=SeaGeodePoint(side,depth,salt,radius[k+1],a,z[k+1]);
                    if(side<0)SeaQuad(mat,v3,v2,v1,v0);else SeaQuad(mat,v0,v1,v2,v3);
                }
                V3 border0=SeaGeodePoint(side,depth,salt,radius[4],a,z[4]),border1=SeaGeodePoint(side,depth,salt,radius[4],b,z[4]),centre=SeaV(side*2.68f,depth,3.31f);
                if(side<0)Tri(0,border1,border0,centre);else Tri(0,border0,border1,centre);
                if(j%5==0||j%7==3)
                {
                    float t=(a+b)*.5f;
                    V3 basePoint=SeaGeodePoint(side,depth,salt,.66f,t,2.44f),tip=SeaGeodePoint(side,depth,salt,.35f,t+.13f,2.04f);
                    float baseX=side*basePoint.x,baseD=-basePoint.y;
                    var root=SeaRibbonSection(side,baseX,baseD,basePoint.z,SeaC(t+1.57f),SeaS(t+1.57f),.28f,.22f,salt+j);
                    var crystal=SeaRibbonSection(side,side*tip.x,-tip.y,tip.z,SeaC(t+1.57f),SeaS(t+1.57f),.035f,.055f,salt+j);
                    SeaJoin(root,crystal,j%2==0?4:2,3,true,true);
                }
            }
        }
        private void SeaShaleFins(int side,float depth,float salt)
        {
            // Crooked intersecting strata shelf with a wide hollow underneath;
            // the tilted sheets are actual beveled volumes, not a coloured line.
            for(int k=0;k<5;k++)
            {
                float d=depth+(k-2)*1.44f+.20f*SeaS(salt+k),s=SeaS(k*.8f+salt),x0=5.8f-.18f*k,x1=.90f+1.0f*SeaS(k*.77f+salt);
                V3[] a={SeaV(side*x0,d+1.13f,2.20f+.19f*k),SeaV(side*(x0-1.10f),d+.76f,2.11f+.16f*k),SeaV(side*x1,d-1.17f-.22f*s,2.31f+.14f*k),SeaV(side*(x1+.36f),d-2.03f,2.62f+.14f*k),SeaV(side*(x0+.05f),d-.24f,2.70f+.14f*k)};
                var b=new V3[a.Length];for(int j=0;j<a.Length;j++)b[j]=a[j]+new V3(side*.16f,-.19f,.42f);
                SeaJoin(a,b,k%2==0?0:1,k%3==0?2:1,true,true);
            }
        }
        internal void Sculpt(in PetrifiedSeaPlan plan,int chunk)
        {
            if(chunk<0||chunk>=plan.Count)return;
            float top=plan.Top(chunk),bottom=plan.Bottom(chunk),height=plan.Height;
            if(bottom<=top||height<=0)return;
            float p=SeaPhase(plan.Seed);
            var rows=new List<float>(36){top};
            // Fixed global lattice, with exact shared chunk end caps rather
            // than resampling the rock independently in its own local frame.
            const float step=1.90f;
            for(int k=(int)Math.Floor(top/step)+1;k*step<bottom-.0001f;k++)if(k*step>top+.0001f)rows.Add(k*step);
            rows.Add(bottom);
            const int columns=12;const float half=7.20f;
            for(int i=1;i<rows.Count;i++)
            {
                float a=rows[i-1],b=rows[i],mid=(a+b)*.5f;
                smoothBack=true;
                for(int j=0;j<columns;j++)
                {
                    float x=-half+2f*half*j/columns,y=-half+2f*half*(j+1)/columns;
                    SeaLayers(SeaV(x,a,SeaBackZ(x,a,p)),SeaV(y,a,SeaBackZ(y,a,p)),SeaV(y,b,SeaBackZ(y,b,p)),SeaV(x,b,SeaBackZ(x,b,p)),height,p);
                }
                SeaReturn(-1,a,b,height,p);SeaReturn(1,a,b,height,p);
                smoothBack=false;
                for(int side=-1;side<=1;side+=2)
                {
                    for(int j=0;j<6;j++)
                    {
                        V3 v0=SeaSide(side,j,a,p,height),v1=SeaSide(side,j+1,a,p,height),v2=SeaSide(side,j+1,b,p,height),v3=SeaSide(side,j,b,p,height);
                        if(side==-1)SeaLayers(v3,v2,v1,v0,height,p);else SeaLayers(v0,v1,v2,v3,height,p);
                    }
                }
                for(int j=0;j<5;j++)
                {
                    int mat=j==2?4:j==1||j==3?3:2;
                    if(mid/height>.72f&&j!=2)mat=j==0||j==4?1:2;
                    SeaQuad(mat,SeaVein(j,a,p),SeaVein(j+1,a,p),SeaVein(j+1,b,p),SeaVein(j,b,p));
                }
            }
            // Off-centre formations seeded by the same global coordinates.
            // Only features whose complete extents fit this chunk are emitted;
            // the continuous walls, vein and strata themselves never break.
            // One large formation per designated stretch, positioned well inside its
            // owning chunk so no streamed cut can slice the design in half.
            float[] positions={.232f,.461f,.765f,.914f};int focal=-1;
            for(int n=0;n<positions.Length;n++)
            {
                float intended=height*positions[n];if(intended<top||intended>=bottom)continue;
                focal=n;float d=SeaClamp(intended,top+5.9f,bottom-5.9f);
                int sign=(SeaHash(plan.Seed,900+n)>.5f?1:-1);float salt=SeaHash(plan.Seed,680+n)*2f*SeaPi;
                if(n==0)SeaGreatBreak(sign,d,salt);else if(n==1)SeaGreatReef(sign,d,salt);else if(n==2){SeaGeode(sign,d,salt);SeaDogtooth(sign,d,salt);}else SeaShaleFins(sign,d,salt);
            }
            // Visual beds belong to world depth; keep both ends of each projecting
            // sill wholly inside its chunk. At most two ledges so the original
            // 4,500-triangle per-chunk budget remains in force.
            for(int k=0;k<(focal==1?1:2);k++)
            {
                int side=SeaHash(plan.Seed,chunk*13+k+401)>.5f?1:-1;
                float u=SeaHash(plan.Seed,chunk*17+k+510),d=SeaMix(top+2.9f,bottom-3.1f,(k+.28f+.40f*u)*.5f);
                SeaCornice(side,d,3.8f+1.55f*u,p+chunk+k,d/height<.30f?0:d/height<.67f?1:2);
            }
            const float pitch=8.1f;
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=(int)Math.Floor(top/pitch)-1;k*pitch<bottom+pitch;k++)
                {
                    float r=SeaHash(plan.Seed,k*13+side*7),d=k*pitch+2.7f+1.4f*(r-.5f)+(side==1?.88f:-.50f);
                    if(d<top+1.8f||d>bottom-1.4f||r<(focal>=0?.74f:.22f))continue;
                    int before=Faces.Count;float scale=.82f+.36f*r,frac=d/height;
                    if(frac<.31f)SeaWave(side,d,r*SeaPi,scale);
                    else if(frac<.69f)SeaReef(side,d,r,scale);
                    else SeaAbyss(side,d,r,scale);
                    // Never cut an authored form in half, or evict the rear solid,
                    // to fit an unusually crowded seed. Only optional little
                    // side fossils can be omitted from this stream budget.
                    if(Faces.Count>4500)Faces.RemoveRange(before,Faces.Count-before);
                }
            }
        }
    }
}

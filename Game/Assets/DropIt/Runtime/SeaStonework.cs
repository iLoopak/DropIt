using System;
using System.Collections.Generic;

namespace DropIt
{
    // Cross-bedded oolite, massive reef limestone and paper shale. Source positions are
    // in the original slab's metre frame: y=0 is always the REAL contact surface.
    // Seven closed, complementary volumes share EXACTLY the same faults. The intact
    // model omits the internal walls, so opening a real tile exposes a fresh interior.
    internal static class SeaBedCut
    {
        internal const int Kinds=3,Patterns=4,Pieces=7;
        static readonly float[] X={-1.2f,.119f,1.2f,1.2f,-.433f,-1.2f,-.61f,.014f,.712f,.417f,-.516f};
        static readonly float[] Z={-1.35f,-1.35f,-1.35f,2.85f,2.85f,2.85f,-.028f,-.773f,.168f,1.458f,1.313f};
        static readonly int[][] Hull={new[]{6,7,8,9,10},new[]{0,1,7,6},new[]{1,2,8,7},
            new[]{2,3,9,8},new[]{3,4,9},new[]{4,5,10,9},new[]{5,0,6,10}};
        static readonly float[][] Y={new[]{0f,-.082f,-.17f,-.34f,-.43f,-.53f,-.65f},
            new[]{0f,-.087f,-.21f,-.40f,-.50f,-.59f,-.65f},
            new[]{0f,-.065f,-.13f,-.23f,-.34f,-.43f,-.52f,-.59f,-.65f}};
        static readonly float[][] Erosion={new[]{.042f,.012f,.094f,.045f,.017f,.089f,.13f},
            new[]{.031f,.022f,.015f,.16f,.091f,.035f,.128f},
            new[]{.025f,.012f,.17f,.035f,.19f,.038f,.16f,.044f,.19f}};
        static readonly int[][] Beds={new[]{3,4,3,2,3,1},new[]{5,3,5,2,4,1},new[]{1,0,1,0,2,0,1,0}};
        internal static int Key(uint seed,int first,int last,int rank,int tile)
        {
            if(rank<first||rank>last||tile<0||tile>4)return -1;
            float t=(rank-first+.5f)/(last-first+1);
            // Facies change along the 294m section, not randomly every tile.
            int k=t<.30f?0:t<.67f?1:2;
            uint h=unchecked((uint)(rank*73+tile*107)*2654435761u+seed);h^=h>>13;
            return k*Patterns+(int)(h%Patterns);
        }
        static bool Exterior(int a,int b)=>a<6&&b<6&&(Math.Abs(a-b)==1||Math.Abs(a-b)==5);
        static V3 P(int key,int level,int a,int b,int sample)
        {
            // Canonical edge parameter avoids cracks from reversed floating point.
            if(a>b){(a,b)=(b,a);sample=4-sample;}
            int kind=key/Patterns;float t=sample*.25f,x=X[a]+(X[b]-X[a])*t,z=Z[a]+(Z[b]-Z[a])*t;
            float u=(key%Patterns)*1.417f, baseY=Y[kind][level], k=-baseY/.65f;
            float S(float a0)=>(float)Math.Sin(a0);
            float swell=S(x*2.9f+z*.35f+u)*.5f+.31f*S(x*7.2f-z*.7f+1.53f*u)+.19f*S(z*3.1f+x+u);
            // All shifts share the physical ends, fit the original contact envelope
            // and leave the foreground seam/support plates in front of this facing.
            float end=Math.Min(1f,Math.Max(0f,(1.2f-Math.Abs(x))*4));
            // The top is flat because it is a real load surface. The exposed underside
            // instead loses a variable wedge (up to 24cm) to weathering. Shared
            // tile ends and all seven cut pieces still meet exactly.
            float scallop=(.5f+.5f*S(3.2f*x+1.65f*z+u+.48f*S(5.1f*x-u)));
            float y=baseY+k*k*end*scallop*(kind==0?.21f:kind==1?.24f:.17f);
            if(level!=0&&level!=Y[kind].Length-1)y+=swell*S(k*(float)Math.PI)*(.048f+.007f*(2-kind))*end;
            float wav=Erosion[kind][level]*(.85f+.46f*swell*end);
            if(z<-.9f)z+=wav*Math.Min(1f,(-z-.9f)/.45f);
            else if(z>2.42f)z-=wav*Math.Min(1f,(z-2.42f)/.43f);
            else {z+=.033f*S(x*4.5f+z*2+u)*S(k*(float)Math.PI);x+=.038f*end*S(z*3f+x+u)*S(k*(float)Math.PI);}
            return new V3(x,y,z);
        }
        static int Cap(int k)=>k==0?3:k==1?4:1;
        internal static List<LandmarkFace> Build(int key,int piece)
        {
            if(key<0||key>=Kinds*Patterns||piece< -1||piece>=Pieces)throw new ArgumentOutOfRangeException();
            int kind=key/Patterns,last=Y[kind].Length-1;var faces=new List<LandmarkFace>();
            void Triangle(int mat,V3 a,V3 b,V3 c)
            {
                V3 v=V3.Cross(b-a,c-a);if(v.Dot(v)<1e-14f)return;
                // Fixed polygon orientation: re-entrant shale lips must not flip normals.
                faces.Add(new LandmarkFace(0,mat,a,b,c));
            }
            for(int j=0;j<Hull.Length;j++)
            {
                if(piece>=0&&j!=piece)continue;
                int[] poly=Hull[j];V3 centre=default;
                foreach(int v in poly)centre+=new V3(X[v],-.325f,Z[v]);
                centre*=1f/poly.Length;
                // The caps are tessellated by the same partition in the intact model.
                for(int l=0;l<=last;l+=last)
                {
                    var average=new V3(centre.x,Y[kind][l],centre.z);
                    for(int e=0;e<poly.Length;e++)
                        for(int s=0;s<4;s++)
                        {
                            V3 a=P(key,l,poly[e],poly[(e+1)%poly.Length],s),b=P(key,l,poly[e],poly[(e+1)%poly.Length],s+1);
                            Triangle(l==0?Cap(kind):0,average,l==0?b:a,l==0?a:b);
                        }
                }
                for(int e=0;e<poly.Length;e++)
                {
                    int a=poly[e],b=poly[(e+1)%poly.Length];bool outer=Exterior(a,b);
                    if(piece<0&&!outer)continue;
                    for(int l=0;l<last;l++)for(int s=0;s<4;s++)
                    {
                        V3 p=P(key,l,a,b,s),q=P(key,l,a,b,s+1),r=P(key,l+1,a,b,s+1),v=P(key,l+1,a,b,s);
                        int mat=outer?Beds[kind][l]:kind==0?4:kind==1?2:1;
                        // A mineral lens pinches out instead of becoming a polished
                        // stripe across five perfectly regular panels.
                        if(outer&&mat==4&&Math.Sin((p.x+q.x)*2.34f+(key%Patterns)*1.6f+p.z*.8f)<.12f)mat=kind==1?5:3;
                        if(kind==2&&outer&&mat==2&&Math.Sin((p.x+q.x)*1.4f+p.z+key)<.48f)mat=1;
                        // Shared diagonal convention on two sides of an internal fault.
                        if(a>b){Triangle(mat,p,q,v);Triangle(mat,q,r,v);}
                        else{Triangle(mat,p,q,r);Triangle(mat,p,r,v);}
                    }
                }
            }
            return faces;
        }
    }

    internal sealed partial class PetrifiedSeaMesh
    {
        // Three real shelves share a receding bevel, a dark eroded underside and
        // a nested lighter crest. They bridge empty spans along the sides; none
        // faces the washer as if it were another target.
        void SeaCornice(int side,float d,float span,float salt,int kind)
        {
            V3[] prior=null;
            for(int i=0;i<=11;i++)
            {
                float t=i/11f,bell=SeaS(SeaPi*t),run=t*span;
                float px=6.9f-run,dd=d+run*(kind==2?.40f:-.22f)+.23f*SeaS(t*4.8f+salt);
                float pace=.56f+.44f*bell;
                float z=SeaBackZ(side*px,dd,phase)-.06f;
                float depth=Math.Min(.96f,.12f+(.53f+.32f*SeaS(t*SeaPi))*bell);
                var a=new[]{SeaV(side*px,dd-.32f*pace,z+.06f),
                    SeaV(side*px,dd-.29f*pace,z-depth*.30f),SeaV(side*px,dd-.17f*pace,z-depth*.86f),
                    SeaV(side*px,dd-.08f*pace,z-depth),SeaV(side*px,dd+.08f*pace,z-depth*.84f),
                    SeaV(side*px,dd+.13f*pace,z-depth*.42f),SeaV(side*px,dd+.31f*pace,z-depth*.31f),
                    SeaV(side*px,dd+.38f*pace,z+.08f)};
                if(prior!=null)
                {
                    V3 inside=(SeaAvg(prior)+SeaAvg(a))*.5f;
                    for(int j=0;j<a.Length;j++)
                    {
                        int n=(j+1)%a.Length;
                        int mat=j==2?(kind==2?2:4):j==4||j==5?0:kind==2?1:kind==1?5:3;
                        SeaFace(mat,prior[j],prior[n],a[n],a[j],inside);
                    }
                    if(i==1)SeaCap(kind==2?1:3,prior,inside);
                    if(i==11)SeaCap(kind==2?1:3,a,inside);
                }
                prior=a;
            }
        }
        // A proper geological cut does not stop at an upright cardboard edge.
        // The wing starts on the rear seam, then erodes 4–6 metres away behind
        // the foreground silhouette. Neither the collision plane nor the hole
        // leading into the next bed gets wider.
        static float ReturnRock(float x,float d,float p)
        {
            float side=x<0?-1:1,far=Math.Abs(x)-7.2f;
            if(far<=0)return SeaBackZ(x,d,p);
            return SeaBackZ(7.2f*side,d,p)+far*.39f+(.60f*SeaS(d*.27f+p+far*.36f)+.28f*SeaC(d*.57f-far*.5f))*SeaEase(far,0,3.8f);
        }
        void SeaReturn(int side,float a,float b,float height,float p)
        {
            const float edge=7.20f;
            for(int j=0;j<2;j++)
            {
                float u=side*(j==0?edge:10.65f),v=side*(j==0?10.65f:17.4f);
                var A=SeaV(u,a,ReturnRock(u,a,p));var B=SeaV(v,a,ReturnRock(v,a,p));
                var C=SeaV(v,b,ReturnRock(v,b,p));var D=SeaV(u,b,ReturnRock(u,b,p));
                if(side>0)SeaLayers(A,B,C,D,height,p);else SeaLayers(D,C,B,A,height,p);
            }
        }
        void SeaFrond(int side,float x,float d,float z,float tipx,float tipd,float salt,int tint)
        {
            V3[] prev=null;
            for(int j=0;j<=3;j++)
            {
                float t=j/3f,xx=SeaMix(x,tipx,t),dd=SeaMix(d,tipd,t)-.21f*SeaS(t*SeaPi);
                float w=(1f-t)*.23f+.037f,zz=z-.12f*SeaS(t*SeaPi);
                var a=new[]{SeaV(side*(xx-w),dd,zz),SeaV(side*xx,dd+.11f*w,zz-w*.77f),SeaV(side*(xx+w),dd,zz),SeaV(side*xx,dd-.11f*w,zz+w*.77f)};
                if(prev!=null)SeaJoin(prev,a,tint,3,false,j==3);
                prev=a;
            }
        }
        // Calcite teeth grow out of, not across, the geode opening. Each prism
        // has a dark foot, varied facets, an asymmetric mineral end and pockets
        // of negative space. No emissive rewards or false pins.
        void SeaDogtooth(int side,float depth,float salt)
        {
            for(int i=0;i<17;i++)
            {
                float h=.5f+.5f*SeaS(i*64.37f+salt),theta=i*2.399963f+salt*.23f;
                var root=SeaGeodePoint(side,depth,salt,.74f+.039f*h,theta,2.29f);
                var apex=SeaGeodePoint(side,depth,salt,.51f-.16f*h,theta+.055f*SeaS(5*i+salt),1.85f+.11f*h);
                var axis=(apex-root).Unit;var u=V3.Cross(axis,new V3(0,0,1)).Unit;
                var v=V3.Cross(axis,u).Unit;float radius=.089f+.12f*h;V3[] a=new V3[5],b=new V3[5];
                for(int k=0;k<5;k++){float ang=2*SeaPi*k/5+salt+i;var spoke=u*SeaC(ang)*radius+v*SeaS(ang)*radius;
                    a[k]=root+spoke*.69f;b[k]=root+(apex-root)*(.59f+.11f*SeaS(k+salt))+spoke;}
                SeaJoin(a,b,i%4==0?2:4,3,true,false);
                var inside=(root+apex)*.5f;
                for(int k=0;k<5;k++){var x=b[k];var y=b[(k+1)%5];if(V3.Cross(y-x,apex-x).Dot(inside-x)>0)Tri(4,y,x,apex);else Tri(4,x,y,apex);}
            }
        }
    }
}

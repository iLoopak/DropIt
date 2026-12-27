using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // One inhabited water district. The actual solver channel stays exactly
    // where it was; this is its masonry load path, landscape and water supply.
    internal sealed partial class ExcursionView
    {
        static void ValleyBridge09(Batch b,ExcursionCourse c,HillGrid g)
        {
            float[] piers={-92.0f,-81.9f,-73.5f,-64f,-46f,-26.5f,-12f};
            float Deck(float x)=>(float)c.RampY(x)-.39f;
            for(int i=1;i<piers.Length;i++)
            {
                float a=piers[i-1],d=piers[i],w=d-a,lo=Math.Min(Deck(a),Deck(d)),spanDepth=.53f*w+1.05f;
                // Stepped on the incline: horizontal spring line and voussoirs
                // have real thickness. Only the cap follows the original chute.
                void Arch(float spring,float rise,float inset,bool lower)
                {
                    const int steps=18;float rad=w*.5f-inset,mid=(a+d)*.5f;
                    Vector3 On(float t,float add,float z)=>
                        V(mid-(rad+add)*Cos(t*Math.PI),spring+(rise+add)*Sin(t*Math.PI),z);
                    for(int j=0;j<steps;j++)
                    {
                        float t=j/(float)steps,u=(j+1)/(float)steps,ring=.68f+(j==8||j==9?.16f:0);
                        var A=On(t,0,-1.89f);var D=On(u,0,-1.89f);
                        var U=On(t,ring,-2.015f);var T=On(u,ring,-2.015f);
                        var L=On(t,0,1.89f);var R=On(u,0,1.89f);
                        b.Face(Ink.Rock,A,D,R,L);
                        Ink block=j==8||j==9?Ink.Sand:j%5==1?Ink.Rock:Ink.Clay;
                        b.Face(block,A,U,T,D);
                        var backU=On(t,ring,1.95f);var backT=On(u,ring,1.95f);
                        b.Face(Ink.Clay,L,R,backT,backU);
                        // The facing masonry is recessed behind the stone arch lip.
                        float y0=lower?spring+rise+1.55f:Deck(U.x),y1=lower?spring+rise+1.55f:Deck(T.x);
                        b.Face(Ink.Blush,V(U.x,U.y,-1.82f),V(U.x,y0,-1.82f),V(T.x,y1,-1.82f),V(T.x,T.y,-1.82f));
                        b.Face(Ink.Clay,V(U.x,U.y,1.82f),V(T.x,T.y,1.82f),V(T.x,y1,1.82f),V(U.x,y0,1.82f));
                        if(lower)b.Face(Ink.Rock,V(U.x,y0,-1.82f),V(U.x,y0,1.82f),V(T.x,y1,1.82f),V(T.x,y1,-1.82f));
                    }
                }
                float crown=lo-2.0f,rise=spanDepth;
                Arch(crown-rise,rise,.79f,false);
                float midx=(d+a)*.5f,ground=g.At(midx,0);
                if(crown-rise-ground>15.8f&&w>15f)
                {
                    float top2=crown-rise-2.85f;
                    Arch(top2-.48f*w,.48f*w,1.08f,true);
                }
                // Recessed blind oculi break the high triangular spandrels on
                // the incline; carved brick courses follow the pitched cap.
                for(int sign=0;sign<2;sign++)
                {
                    float xx=Lerp(a,d,sign==0?.18f:.80f),yy=Deck(xx)-1.75f;
                    if(yy>(crown-rise*.17f)+.75f)RoundSign(b,Ink.Sand,Ink.DarkPine,xx,yy,-1.92f,.65f,.43f,14);
                }
                for(int k=0;k<8;k++)
                {
                    float x0=Lerp(a,d,(k+.09f)/8),x1=Lerp(a,d,(k+.94f)/8);
                    float e0=Deck(x0),e1=Deck(x1);
                    b.Face(k%3==0?Ink.Rock:Ink.Clay,V(x0,e0-.66f,-1.89f),V(x0,e0-.56f,-1.89f),V(x1,e1-.56f,-1.89f),V(x1,e1-.66f,-1.89f));
                }
                // A dark reveal and long, warm cap emphasize the two actual
                // grade changes; no visual guide or post overhangs the rider.
                var A=V(a,Deck(a),-1.91f);var B=V(d,Deck(d),-1.91f);
                b.Face(Ink.Paper,A,V(a,A.y+.13f,-1.91f),V(d,B.y+.13f,-1.91f),B);
                b.Face(Ink.Clay,V(a,A.y-.26f,-1.92f),A,B,V(d,B.y-.26f,-1.92f));
                b.Face(Ink.Rock,V(a,A.y-.26f,1.88f),V(d,B.y-.26f,1.88f),V(d,B.y+.12f,1.88f),V(a,A.y+.12f,1.88f));
            }
            foreach(float x in piers)
            {
                float top=Math.Min(Deck(x-2.65f),Deck(x+2.65f))-.12f,floor=Math.Min(g.At(x,-2.8f),g.At(x,2.8f))-.6f;
                float height=top-floor;if(height<.4f)continue;
                // Thick buttressed masonry piers, wider at their springing feet.
                float wid=x==-46?3.8f:2.55f,depth=4.40f;
                for(int face=0;face<4;face++)
                {
                    Vector3 P(int j,bool high){float w=high?wid*.5f:wid*.82f,z=high?depth*.5f:depth*.72f;
                        return V(x+(j%4==0||j%4==3?-w:w),high?top:floor,j%4<2?-z:z);}
                    b.Face(face==0?Ink.Clay:Ink.Rock,P(face,false),P(face,true),P(face+1,true),P(face+1,false));
                }
                // Keystone haunch flush with the sloping deck even on the
                // fast descending run: a level pier cap alone leaves a gap.
                float left=x-wid*.50f,right=x+wid*.50f;
                foreach(float side in new[]{-1f,1f})
                {
                    float z=side*depth*.50f;
                    b.Face(Ink.Blush,V(left,top-.05f,z),V(left,Deck(left)-.02f,z),V(right,Deck(right)-.02f,z),V(right,top-.05f,z));
                }
                b.BevelBox(Ink.Sand,x,top-.62f,0,wid+.44f,.46f,depth+.34f,.09f);
                if(height>8.5f)
                {
                    for(int j=0;j<4;j++)
                    {
                        float yy=top-.98f-j*.52f;
                        b.Box(j%2==0?Ink.Rock:Ink.Clay,x+wid*.23f,yy,-depth*.51f,wid*.42f,.11f,.13f);
                        b.Box(Ink.Rock,x-wid*.32f,yy-.21f,-depth*.52f,wid*.16f,.075f,.10f);
                    }
                }
                if(height>7)b.Box(Ink.Rock,x,floor+height*.19f,0,wid*1.55f,.52f,depth*1.38f);
                if(height>24)b.Box(Ink.Clay,x,top-height*.41f,0,wid*1.29f,.30f,depth*1.21f);
            }
        }
        static List<(float x,float z)> Brook09(Batch b,ExcursionCourse c,HillGrid g)
        {
            // Light glints and shoals are individual shapes, not a single
            // cyan rectangle. A narrow gravel bank becomes a continuous towpath.
            var path=new List<(float x,float z)>(); float datum=(float)c.WestRoof-38f;
            (float x,float y,float half) At(float z)
            {
                float x=CreekX09(z),blend=Smooth(-62,-54,z);
                return(x,datum+(CreekBed09(c,z)+.40f)*blend+.085f,(1.48f+.26f*Sin(z*.36f)+.21f*Cos(z*.14f))*blend+.14f);
            }
            for(int j=0;j<=104;j++)
            {
                float z=-62.0f+j*70.0f/104;var q=At(z);float tx=q.x+4.4f+.58f*Sin(z*.21f);
                path.Add((tx,z));
                if(j==0)continue;
                float pz=-62.0f+(j-1)*70.0f/104;var p=At(pz);
                Vector3 A(float dx)=>V(p.x+dx,p.y,pz);Vector3 B(float dx)=>V(q.x+dx,q.y,z);
                b.Face(Ink.Glass,A(-p.half),B(-q.half),B(q.half),A(p.half));
                if(j%8==2)
                {
                    b.Face(Ink.SkyMint,A(-p.half*.80f),B(-q.half*.65f),B(-q.half*.20f),A(-p.half*.33f));
                    if(j%16==2)b.Tri(Ink.Paper,B(q.half*.32f),V(q.x+q.half*.77f,q.y+.013f,z+.14f),B(q.half*.69f));
                }
                if(j>11&&j<94&&j%10==0)
                {
                    float xx=q.x+(j%3==0?-1:1)*q.half*.83f;
                    Rock07(b,xx,q.y-.24f,z,.48f+.12f*Sin(z),c.Tower.Seed,j+934);
                }
            }
            var paths=path.ToArray();D7Ribbon(b,paths,g.At,Ink.Clay,-.63f,.63f,.055f);
            D7Ribbon(b,paths,g.At,Ink.Sand,-.44f,.44f,.082f);
            // The stream now begins at a real springhead, always descending
            // from here. No invisible reversal at a fading upstream endpoint.
            var source=At(8);float sx=source.x,sy=source.y;
            foreach(float off in new[]{-1.53f,1.53f})
            {
                b.Box(Ink.Rock,sx+off,sy+.52f,8.48f,.56f,1.44f,1.68f);
                b.Box(Ink.Sand,sx+off,sy+1.22f,8.38f,.76f,.18f,1.80f);
            }
            b.Box(Ink.Clay,sx,sy+1.43f,8.70f,3.76f,.46f,1.25f);
            b.Box(Ink.Paper,sx,sy+1.68f,8.68f,3.92f,.14f,1.38f);
            for(int j=-3;j<=3;j++)b.Box(Ink.DarkPine,sx+j*.37f,sy+.61f,8.36f,.076f,1.25f,.095f);
            return path;
        }
        static void ValleyGardens09(Batch b,ExcursionCourse c,HillGrid g)
        {
            // Orchard remnants and woodland at different scales and exposures.
            // Keep the receiver's near-camera dolly bay and creek banks open.
            uint s=c.Tower.Seed;
            for(int i=0;i<32;i++)
            {
                float z=-44+5.0f*(i%9)+1.2f*Sin(i*3),x=i<15?-38f+3.45f*Sin(i*2.7):-76f+5.6f*Sin(i*1.9);
                if(Math.Abs(z)<6.2f||Math.Abs(x-CreekX09(z))<6.9f||g.Steep(x,z)>1.25f)continue;
                float y=g.At(x,z),h=2.8f+1.6f*H(s,i,941);
                Drum(b,Ink.Umber,Ink.Clay,x,y-.12f,z,.12f,.075f,h*.69f,5);
                b.Crown(i%3==0?Ink.Moss:Ink.Leaf,x-.13f,y+h*.68f,z,h*.42f,h*.29f,h*.37f);
                b.Crown(i%3==0?Ink.Turf:Ink.Leaf,x+h*.17f,y+h*.87f,z+.25f,h*.31f,h*.26f,h*.26f);
            }
            // Slender alders follow the brook in uneven clumps, warm orchard
            // trees occupy the grass shelves, conifers trace the far ridge.
            for(int i=0;i<32;i++)
            {
                float z=-43.0f+1.83f*i,x=CreekX09(z)+(i%3==0?-1:1)*(7.3f+2.4f*Sin(i*1.35f));
                if(Math.Abs(z)<4.0f)continue;
                float y=g.At(x,z),h=4.5f+3.7f*H(s,i,949);
                Drum(b,Ink.Umber,Ink.Sand,x,y-.16f,z,.13f,.08f,h*.77f,6);
                // Tapered poplar silhouette, dark mass and lime sunward crown.
                b.Crown(i%3==0?Ink.DarkPine:Ink.Moss,x,y+h*.63f,z,1.10f,h*.40f,.87f);
                b.Crown(i%3==0?Ink.Leaf:Ink.Turf,x+.19f,y+h*.73f,z+.14f,.91f,h*.29f,.74f);
            }
            for(int i=0;i<18;i++)
            {
                float x=-83.5f+i*3.48f+1.3f*Sin(i*2.7f),z=5.1f+2.5f*(1+Sin(i*1.18f));
                if(Math.Abs(x+26)<6||Math.Abs(x-CreekX09(z))<5.4f)continue;
                DrawTree07(b,x,g.At(x,z),z,.82f+.23f*H(s,i,911),(i%4==0?0:2),s,i+1603);
            }
            Footbridge09(b,c,g);
            OrchardTerraces09(b,c,g);
            // Broad low sandstone ledges emerge in groups on the sunny bank.
            // Separate cap and toe silhouettes; no evenly stacked turf stripes.
            foreach(var q in new[]{(-39f,-12f,4.2f),(-64f,-18f,3.8f),(-84f,9f,3.1f),(-33f,-19f,3.6f)})
            for(int i=0;i<3;i++)
            {
                float x=q.Item1+i*1.55f,z=q.Item2+i*.78f,wid=q.Item3*(1-.16f*i),h=1.04f+.23f*i;
                Vector3 P(int j,int k)
                {
                    float a=6.283185f*(j%11)/11,rad=(1+.14f*Sin(j%11*2.25f+x))*
                              (k==0?.79f:k==1?1.00f:.84f);
                    float xx=x+wid*rad*Cos(a),zz=z+wid*.61f*rad*Sin(a);
                    float level=g.At(x,z)+.12f*(xx-x)+.10f*(zz-z)+.16f*Sin(j%11*2.7f);
                    return V(xx,k==0?Math.Min(level-.54f,g.At(xx,zz)-.10f):level+(k==1?h*.38f:h),zz);
                }
                for(int j=0;j<11;j++)
                {
                    b.Face(Ink.Rock,P(j,0),P(j,1),P(j+1,1),P(j+1,0));
                    b.Face(j%4==0?Ink.Clay:Ink.Sand,P(j,1),P(j,2),P(j+1,2),P(j+1,1));
                    b.Tri(i==0?Ink.Rock:Ink.Sand,P(j,2),V(x,g.At(x,z)+h+.1f,z),P(j+1,2));
                }
            }
            // Small, angled rock fins hug the hill instead of improbable pointed towers.
            for(int i=0;i<21;i++)
            {
                float x=-80+i*.82f,z=8.5f+3.4f*Sin(i*.23f);
                float y=g.At(x,z);Rock07(b,x,y-.3f,z,1.05f+.48f*Sin(i*.61f),s,i+406);
            }
        }
        static void OrchardTerraces09(Batch b,ExcursionCourse c,HillGrid g)
        {
            // Three planted ribbons track real height contours on the sunny
            // eastern bank. If a level does not exist on a seed, do not draw
            // a forced vertical line or hang a road in empty air.
            float datum=(float)c.WestRoof-38f,rel=(float)c.RampTop-datum;
            for(int tier=0;tier<3;tier++)
            {
                var line=new List<(float x,float z)>(); float lastZ=0;
                float xa=-44.5f+tier*1.7f,xb=-16.5f-tier*1.1f;
                for(int j=0;j<=54;j++)
                {
                    float x=Lerp(xa,xb,j/54f),y=datum+rel*(.43f+tier*.12f)+.61f*Sin((x+41)*.15f+tier);
                    float lo=-52,hi=-5.3f;
                    if(g.At(x,lo)>=y||g.At(x,hi)<=y||x-CreekX09(hi)<3)continue;
                    for(int n=0;n<13;n++){float mid=(lo+hi)*.5f;if(g.At(x,mid)<y)lo=mid;else hi=mid;}
                    float z=(lo+hi)*.5f;
                    if(line.Count>0&&Math.Abs(z-lastZ)>2.6f)break;
                    line.Add((x,z));lastZ=z;
                }
                if(line.Count<6)continue;
                for(int j=1;j<line.Count;j++)
                {
                    var p=line[j-1];var q=line[j];float w=.48f+.12f*Sin(j*.11f+tier);
                    float a=g.At(p.x,p.z+w)+.10f,d=g.At(q.x,q.z+w)+.10f;
                    float z0=p.z-w,z1=q.z-w,f0=g.At(p.x,z0)-.12f,f1=g.At(q.x,z1)-.12f;
                    // Dry-stone edge, real level gravel tread and grass cap.
                    b.Face(j%7<2?Ink.Rock:Ink.Clay,V(p.x,f0,z0),V(p.x,a-.16f,z0),V(q.x,d-.16f,z1),V(q.x,f1,z1));
                    b.Face(Ink.Sand,V(p.x,a-.16f,z0),V(p.x,a,z0),V(q.x,d,z1),V(q.x,d-.16f,z1));
                    b.Face(Ink.Sand,V(p.x,a,z0),V(p.x,a,p.z+w),V(q.x,d,q.z+w),V(q.x,d,z1));
                    // Broken hedgerows. Elliptical leaf masses and clusters of
                    // small golden fruit, not a row of identical large balls.
                    if(j%6==2&&j>3&&j<line.Count-3)
                    {
                        float zz=q.z+w+.95f,yy=g.At(q.x,zz);
                        Drum(b,Ink.Umber,Ink.Clay,q.x,yy-.11f,zz,.10f,.075f,1.30f,5);
                        b.Crown(Ink.DarkPine,q.x,yy+1.23f,zz,1.12f,.62f,.72f);
                        b.Crown(tier==1?Ink.Birch:Ink.Leaf,q.x+.16f,yy+1.53f,zz,1.00f,.50f,.62f);
                        if((j+tier)%2==0)b.Crown(Ink.Ochre,q.x+.25f,yy+1.29f,zz-.54f,.20f,.19f,.17f);
                    }
                }
            }
        }
        static void Observatory09(Batch b,float x,float y,float z)
        {
            // Oxidised seam-metal cupola with an eaved drum and small lantern.
            // Squashed revolving profile, not a sphere placed on the old box.
            Drum(b,Ink.Paper,Ink.Sand,x,y,z,4.43f,4.39f,1.05f,20);
            Drum(b,Ink.Clay,Ink.Paper,x,y+1.03f,z,4.29f,4.19f,1.72f,20);
            for(int k=0;k<12;k++){float a=k*6.283185f/12;
                Drum(b,Ink.Paper,Ink.Sand,x+4.14f*Cos(a),y+1.13f,z+4.14f*Sin(a),.13f,.13f,1.71f,5);}
            Drum(b,Ink.Navy,Ink.Paper,x,y+2.72f,z,4.52f,4.53f,.31f,24);
            float[] heights={0,.58f,1.33f,2.17f,2.89f,3.46f,3.81f};
            float[] radii={4.40f,4.36f,4.04f,3.49f,2.79f,1.91f,.83f};
            for(int i=1;i<heights.Length;i++)Drum(b,i%3==0?Ink.DarkPine:Ink.Glass,Ink.SkyMint,x,y+3.03f+heights[i-1],z,radii[i-1],radii[i],heights[i]-heights[i-1],24);
            Drum(b,Ink.Sand,Ink.Paper,x,y+6.84f,z,.83f,.77f,.82f,12);
            Drum(b,Ink.Navy,Ink.Sun,x,y+7.66f,z,.96f,.065f,1.04f,12);
            b.Box(Ink.Ochre,x,y+8.94f,z,.10f,.64f,.10f);
        }
        static void WinterGarden09(Batch b,float x,float y,float z)
        {
            // Barrel-vaulted glasshouse: curved two-tone glass panes between
            // modeled glazing bars, open clerestory band, masonry base.
            const float length=12.4f,rad=3.10f,wall=2.15f;
            b.Box(Ink.Paper,x,y+.31f,z,length+.55f,.65f,rad*2+.48f);
            foreach(float side in new[]{-1f,1f})
            {
                b.Box(Ink.Glass,x,y+1.18f,z+side*rad,length,1.43f,.12f);
                b.Box(Ink.Sand,x,y+1.92f,z+side*rad,length+.13f,.13f,.19f);
            }
            Vector3 P(float xx,int i,float scale)
            {
                float a=i*MathF.PI/12;return V(xx,y+wall+rad*.77f*Sin(a)*scale,z+rad*Cos(a)*scale);
            }
            for(int j=0;j<6;j++)
            {
                float a=x-length*.5f+length*j/6,d=x-length*.5f+length*(j+1)/6;
                for(int i=0;i<12;i++)
                {
                    b.Face((i+j)%5==0?Ink.SkyMint:Ink.Glass,P(a,i,1),P(d,i,1),P(d,i+1,1),P(a,i+1,1));
                    b.Face(Ink.Sand,P(a,i,1.016f),P(a+.11f,i,1.016f),P(a+.11f,i+1,1.016f),P(a,i+1,1.016f));
                    if(j==0)b.Tri(Ink.Steel,P(a,i,1),P(a,i+1,1),V(a,y+wall,z));
                    if(j==5)b.Tri(Ink.Steel,P(d,i+1,1),P(d,i,1),V(d,y+wall,z));
                }
                foreach(float side in new[]{-1f,1f})b.Box(Ink.Paper,a,y+1.31f,z+side*rad,.12f,1.70f,.16f);
            }
            b.Box(Ink.Sand,x,y+wall+rad*.77f+.055f,z,length+.23f,.16f,.19f);
        }
        static void Footbridge09(Batch b,ExcursionCourse c,HillGrid g)
        {
            // Small vermilion footbridge with splayed pylons. It is at
            // pedestrian scale below the big aqueduct, not a second play rail.
            const float z=-16.6f;float cx=CreekX09(z),y=g.At(cx,z)+.62f;
            float Y(float x)=>y+.96f*(1-(x-cx)*(x-cx)/25f);
            for(int j=0;j<14;j++)
            {
                float x=cx-5+j*10f/14,X=cx-5+(j+1)*10f/14,a=Y(x),d=Y(X);
                b.Face(Ink.Sand,V(x,a,z-.68f),V(x,a,z+.68f),V(X,d,z+.68f),V(X,d,z-.68f));
                foreach(float off in new[]{-.70f,.70f})
                {
                    b.Face(Ink.Brick,V(x,a-.22f,z+off),V(x,a,z+off),V(X,d,z+off),V(X,d-.22f,z+off));
                    b.Face(Ink.Brick,V(x,a+.82f,z+off),V(x,a+.95f,z+off),V(X,d+.95f,z+off),V(X,d+.82f,z+off));
                    if(j%3==0)b.Box(Ink.Brick,x,a+.43f,z+off,.11f,.99f,.12f);
                }
            }
        }
        static void WaterTower09(Batch b,ExcursionCourse c,HillGrid g)
        {
            // Municipal headwater pavilion: circular foundation; a tiny door,
            // radially spaced arched windows and cool enamel tank below a hip roof.
            const float x=-26,z=9;float y=g.At(x,z);
            Drum(b,Ink.Rock,Ink.Paper,x,y-.42f,z,2.72f,2.70f,.63f,18);
            Drum(b,Ink.Sand,Ink.Paper,x,y+.18f,z,1.88f,1.68f,3.98f,16);
            for(int k=0;k<8;k++)
            {
                float a=6.283185f*k/8,xx=x+1.68f*Cos(a),zz=z+1.68f*Sin(a);
                Drum(b,Ink.Clay,Ink.Paper,xx,y+.28f,zz,.17f,.145f,3.86f,6);
            }
            ArchedWindow(b,x,y+.29f,z-1.84f,1.12f,2.47f,Ink.Paper,Ink.DarkPine);
            Drum(b,Ink.Paper,Ink.Sand,x,y+4.10f,z,2.16f,2.35f,.48f,20);
            Drum(b,Ink.DarkPine,Ink.Glass,x,y+4.53f,z,2.17f,2.91f,1.13f,24);
            Drum(b,Ink.Glass,Ink.SkyMint,x,y+5.66f,z,2.91f,2.90f,2.16f,24);
            Drum(b,Ink.SkyMint,Ink.Paper,x,y+5.90f,z,2.95f,2.95f,.115f,24);
            Drum(b,Ink.SkyMint,Ink.Paper,x,y+7.61f,z,2.95f,2.95f,.115f,24);
            Drum(b,Ink.Paper,Ink.Clay,x,y+7.79f,z,3.06f,3.06f,.19f,24);
            Drum(b,Ink.Clay,Ink.Brick,x,y+7.98f,z,3.06f,.64f,1.73f,24);
            Drum(b,Ink.Glass,Ink.SkyMint,x,y+9.68f,z,.62f,.60f,.64f,12);
            Drum(b,Ink.Clay,Ink.Sand,x,y+10.30f,z,.78f,.07f,.47f,12);
            b.Box(Ink.Sun,x,y+11.03f,z,.075f,.57f,.075f);
            // Service stair climbs the actual short crest from the inspection
            // path to the tank, never over the play corridor.
            for(int t=0;t<16;t++)
            {
                float xx=Lerp(-18.9f,-25.1f,t/15f),zz=Lerp(4.5f,6.4f,t/15f),yy=g.At(xx,zz);
                b.Box(Ink.Sand,xx,yy+.045f,zz,.56f,.24f,1.02f);
            }
            for(int k=0;k<12;k++){float a=k*6.283185f/12;
                Drum(b,Ink.DarkPine,Ink.SkyMint,x+2.89f*Cos(a),y+5.71f,z+2.89f*Sin(a),.045f,.045f,1.94f,5);}
        }
    }
}

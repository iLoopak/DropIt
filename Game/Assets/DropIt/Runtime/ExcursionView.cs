using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One world, drawn in the solver's metres. The wide view is not a
    // prerecorded illustration. The cutaway is rebound to the selected
    // receiving tower with an origin rebase at the real roof contact.
    internal sealed class ExcursionView
    {
        enum Ink { Paper,Navy,Brick,Ochre,Glass,Steel,Leaf,Moss,Rock,Sun,Shadow,White,Sand,Clay,SkyMint,SeaFog,Birch }
        static readonly Color32[] Palette={
            new(251,222,174,255),new(30,42,66,255),new(183,83,70,255),new(227,151,72,255),
            new(63,142,148,255),new(83,111,118,255),new(122,163,96,255),new(73,116,94,255),
            new(135,125,111,255),new(255,199,92,255),new(59,76,93,255),new(255,243,216,255),
            new(216,188,153,255),new(174,142,121,255),new(155,191,180,255),new(114,155,167,255),new(166,183,106,255)};
        readonly Material[] paint=new Material[Palette.Length];
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Transform root,door,city,east,west,eastRoof,westRoof;
        ExcursionCourse course;
        internal ExcursionView(Material source)
        {
            for(int i=0;i<paint.Length;i++)
            {
                paint[i]=new Material(source){name="Exterior / "+(Ink)i,color=Palette[i]};
                if(paint[i].HasProperty("_BaseColor"))paint[i].SetColor("_BaseColor",Palette[i]);
            }
            root=new GameObject("VEDLEJŠÍ DŮM • SERVISNÍ SVAH").transform;
            door=Group("Otevřený servisní portál");
            city=Group("Ulice a daleká zástavba");
            east=Group("Východ · střešní ateliér");
            west=Group("Západ · terasové průmyslové město");
            eastRoof=Group("Východ · skutečná dopadová deska",east);
            westRoof=Group("Západ · skutečná dopadová deska",west);
            Reset();
        }
        Transform Group(string name,Transform parent=null)
        {var o=new GameObject(name).transform;o.SetParent(parent?parent:root,false);return o;}
        internal void Reset(){root.gameObject.SetActive(false);root.position=Vector3.zero;}
        internal void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            foreach(var m in owned)if(m)Object.Destroy(m);
            foreach(var mat in paint)if(mat)Object.Destroy(mat);
        }
        sealed class Batch
        {
            readonly List<Vector3>[] vertices=new List<Vector3>[Palette.Length];
            readonly List<int>[] tris=new List<int>[Palette.Length];
            internal Batch(){for(int i=0;i<vertices.Length;i++){vertices[i]=new();tris[i]=new();}}
            void Face(Ink ink,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                var v=vertices[(int)ink];var t=tris[(int)ink];int n=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
            }
            internal void Box(Ink color,float x,float y,float z,float w,float h,float depth)
            {
                float a=x-w/2,b=x+w/2,c=y-h/2,d=y+h/2,e=z-depth/2,f=z+depth/2;
                Vector3 p=new(a,c,e),q=new(b,c,e),r=new(b,d,e),s=new(a,d,e),
                    P=new(a,c,f),Q=new(b,c,f),R=new(b,d,f),S=new(a,d,f);
                Face(color,p,s,r,q);Face(color,P,Q,R,S);Face(color,p,P,S,s);Face(color,q,r,R,Q);
                Face(color,s,S,R,r);Face(color,p,q,Q,P);
            }
            internal void Bank(Ink top,Ink front,float ax,float ay,float bx,float by,float z0,float z1,float bottom)
            {
                Vector3 a=new(ax,ay,z0),b=new(bx,by,z0),c=new(bx,by,z1),d=new(ax,ay,z1),
                    A=new(ax,bottom,z0),B=new(bx,bottom,z0),C=new(bx,bottom,z1),D=new(ax,bottom,z1);
                // Order by x; all normals face the visible volume.
                if(ax>bx){(a,b)=(b,a);(c,d)=(d,c);(A,B)=(B,A);(C,D)=(D,C);}
                Face(top,a,d,c,b);Face(front,a,b,B,A);Face(front,d,D,C,c);Face(front,a,A,D,d);Face(front,b,c,C,B);
            }
            internal void Layer(Ink top,Ink front,float ax,float ay,float bx,float by,float z0,float z1,float thickness)
            {
                if(ax>bx){(ax,bx)=(bx,ax);(ay,by)=(by,ay);}
                Vector3 a=new(ax,ay,z0),b=new(bx,by,z0),c=new(bx,by,z1),d=new(ax,ay,z1),
                    A=new(ax,ay-thickness,z0),B=new(bx,by-thickness,z0),C=new(bx,by-thickness,z1),D=new(ax,ay-thickness,z1);
                Face(top,a,d,c,b);Face(front,a,b,B,A);Face(front,d,D,C,c);Face(front,a,A,D,d);Face(front,b,c,C,B);
            }
            internal void Crown(Ink color,float x,float y,float z,float rx,float ry,float rz)
            {
                const int N=9;
                Vector3 Point(int i,int band)
                {
                    float angle=6.283185f*(i%N)/N+band*.29f;
                    float h=band==0?-.64f:band==1?0:.65f,r=band==1?1:.72f;
                    return new Vector3(x+(float)Math.Cos(angle)*rx*r,y+h*ry,z+(float)Math.Sin(angle)*rz*r);
                }
                for(int j=0;j<N;j++)
                {
                    Face(color,Point(j,0),Point(j,1),Point(j+1,1),Point(j+1,0));
                    Face(color,Point(j,1),Point(j,2),Point(j+1,2),Point(j+1,1));
                    Face(color,Point(j,2),new Vector3(x,y+ry,z),new Vector3(x,y+ry,z),Point(j+1,2));
                    Face(color,Point(j,0),Point(j+1,0),new Vector3(x,y-ry,z),new Vector3(x,y-ry,z));
                }
            }
            internal void Commit(Transform parent,Material[] mats,List<Mesh> owned)
            {
                for(int i=0;i<vertices.Length;i++)
                {
                    if(vertices[i].Count==0)continue;
                    var m=new Mesh{name="Hand-built exterior / "+(Ink)i};
                    if(vertices[i].Count>65535)m.indexFormat=IndexFormat.UInt32;
                    m.SetVertices(vertices[i]);m.SetTriangles(tris[i],0);m.RecalculateNormals();m.RecalculateBounds();
                    var g=new GameObject("Exterior / "+(Ink)i,typeof(MeshFilter),typeof(MeshRenderer));
                    g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=m;
                    var renderer=g.GetComponent<MeshRenderer>();renderer.sharedMaterial=mats[i];
                    renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;
                    owned.Add(m);
                }
            }
        }
        void Clear(Transform group)
        {
            for(int i=group.childCount-1;i>=0;i--)
            {
                var child=group.GetChild(i);
                if(child==eastRoof||child==westRoof)continue;
                child.gameObject.SetActive(false);Object.Destroy(child.gameObject);
            }
        }
        void Build(ExcursionCourse c)
        {
            course=c;Clear(door);Clear(city);Clear(east);Clear(west);Clear(eastRoof);Clear(westRoof);
            foreach(var m in owned)if(m)Object.Destroy(m);owned.Clear();
            float y=(float)c.DoorY,ey=(float)c.EastRoof,wy=(float)c.WestRoof,ex=(float)ExcursionCourse.Right,wx=(float)ExcursionCourse.Left;
            // The unbroken overhead deck and floor are the stock real slabs.
            // Replace the fused stock side wall with two genuine open ports.
            var bay=new Batch();bay.Box(Ink.Brick,0,y+2.75f,2.95f,12,5.50f,.34f);
            bay.Box(Ink.Paper,0,y+.34f,2.69f,11.8f,.55f,.18f);
            for(int k=-2;k<=2;k++)
            {
                bay.Box(Ink.Navy,k*2.15f,y+2.8f,2.68f,1.8f,3.8f,.19f);
                bay.Box(Ink.Glass,k*2.15f,y+2.8f,2.55f,1.5f,3.35f,.08f);
                bay.Box(Ink.Steel,k*2.15f,y+2.8f,2.47f,.08f,3.35f,.10f);
            }
            for(int d=-1;d<=1;d+=2)
            {
                float x=d*5.9f;
                for(int k=-1;k<=1;k+=2)bay.Box(Ink.Sun,x,y+2.8f,k>0?2.45f:-2.70f,.44f,5.6f,.37f);
                bay.Box(Ink.Navy,x,y+5.37f,0,.62f,.35f,5.65f);
                bay.Box(Ink.Ochre,x,y+.09f,0,.84f,.12f,5.4f);
                for(int i=0;i<6;i++)bay.Box(i%2==0?Ink.Navy:Ink.Sun,x,y+.16f,-2.1f+i*.84f,.72f,.025f,.38f);
            }
            bay.Commit(door,paint,owned);
            var skyline=new Batch();
            // The original building's visible rooms occupy Z <= 3. Place
            // detailed structural spine behind them, not across the exit.
            Tower(skyline,0,y+38,8.2f,6.3f,19,Ink.Paper,Ink.Glass,false);
            // Stepped rooftop neighbourhoods and a long road, far enough
            // behind the entire physical route never to masquerade as collision.
            for(int i=0;i<16;i++)
            {
                float x=-133+i*18.4f,z=14+i%3*3.4f;
                float baseY=wy-50+Mathf.Abs(x)*.08f;
                float height=43+(i*29%62);
                float half=5.0f+(i%4)*1.25f;
                int floors=Mathf.Max(3,Mathf.FloorToInt(height/6));
                // Muted skyline with distinct silhouettes, different setbacks
                // and roof plant. These are distant buildings, not receivers.
                Tower(skyline,x,baseY+height,half,z+11,floors,i%3==0?Ink.Sand:Ink.SeaFog,
                    i%2==0?Ink.SkyMint:Ink.Steel,true);
                skyline.Box(Ink.Sand,x-half*.22f,baseY+height+.55f,z+12,half*1.1f,1.3f,4.0f);
                if(i%3==0)
                {
                    skyline.Box(Ink.Clay,x+half*.33f,baseY+height+2,z+12,half*.8f,4,3);
                    skyline.Box(Ink.Paper,x+half*.33f,baseY+height+4,z+12,half*.9f,.4f,3.3f);
                }
                if(i%4==0)skyline.Box(Ink.Steel,x,baseY+height+4,z+12,.18f,8, .18f);
                // Smaller nearer wings create visible layers instead of a
                // row of identically sized repeated office facades.
                skyline.Box(i%2==0?Ink.Clay:Ink.SkyMint,x+4,wy-30,z-3,half*1.5f,22+(i*17%19),4);
                skyline.Box(Ink.Paper,x+4,wy-19+(i*17%19)*.5f,z-3,half*1.55f,.5f,4.4f);
            }
            skyline.Box(Ink.Shadow,-3,wy-33,14,285,1.5f,22);
            skyline.Box(Ink.Ochre,-3,wy-32.18f,9,281,.05f,.32f);
            skyline.Commit(city,paint,owned);
            var E=new Batch();Tower(E,ex,ey,6.2f,4.0f,17,Ink.Paper,Ink.Glass,false);
            // A sculptural finned lift shaft on the OUTSIDE of the roof
            // catch strip; central six metres are unobstructed.
            E.Box(Ink.Brick,ex+8.8f,ey-23,4.8f,3.8f,46,5.4f);
            for(int k=0;k<8;k++)E.Box(Ink.Sun,ex+8.8f,ey-2-5.8f*k,1.98f,3.9f,.42f,.34f);
            E.Box(Ink.Navy,ex+8.8f,ey+.22f,4.8f,4.1f,.44f,5.8f);
            E.Commit(east,paint,owned);Roof(eastRoof,ex,ey,Ink.Glass);
            var W=new Batch();Tower(W,wx,wy,6.2f,4.0f,16,Ink.Brick,Ink.Paper,false);
            // Exactly the two planes the physical washer slides on; side
            // faces continue to foundations, textured by segmented retaining
            // bands and planted terraces outside the swept central strip.
            float rx=(float)ExcursionCourse.RampStart,bx=(float)ExcursionCourse.RampBend,end=(float)c.RampEnd;
            float top=(float)c.RampTop,bend=(float)c.RampJoint;
            W.Layer(Ink.Rock,Ink.Steel,rx,top,bx,bend,-3.6f,3.6f,1.25f);
            W.Layer(Ink.Rock,Ink.Steel,bx,bend,end,wy,-3.6f,3.6f,1.25f);
            W.Layer(Ink.Leaf,Ink.Moss,rx,top-.24f,bx,bend-.24f,3.6f,12,4.0f);
            W.Layer(Ink.Leaf,Ink.Moss,bx,bend-.24f,end,wy-.24f,3.6f,12,4.0f);
            // Real sloping surface stays untouched; its exposed foundation
            // is broken into three offset terraces, bands of stone and
            // green shelves, so the panorama reads as landscape, not a wedge.
            for(int tier=0;tier<7;tier++)
            {
                float lower=1.25f+tier*4.6f,z=-4.4f-tier*1.15f;
                Ink cap=tier%2==0?Ink.Leaf:Ink.Moss,wall=tier%3==0?Ink.Clay:tier%3==1?Ink.Rock:Ink.Sand;
                W.Layer(cap,wall,rx,top-lower,bx,bend-lower,z,13,4.60f);
                W.Layer(cap,wall,bx,bend-lower,end,wy-lower,z,13,4.60f);
                for(int j=0;j<20;j++)
                {
                    float x=Mathf.Lerp(rx,end,(j+.35f)/20),h=(float)c.RampY(x)-lower;
                    W.Box(tier%2==0?Ink.Sand:Ink.Clay,x,h-1.10f,z-.035f,3.0f,.26f,.12f);
                    if((j+2*tier)%5==0)W.Box(Ink.Moss,x,h-.14f,z+.26f,2.4f,.24f,.72f);
                    if(tier%2==0&&j%6==2)Tree(W,x,h,z+.42f,j+tier);
                }
            }
            W.Bank(Ink.Moss,Ink.Rock,rx,top-33.45f,bx,bend-33.45f,-12.1f,14,wy-48);
            W.Bank(Ink.Moss,Ink.Rock,bx,bend-33.45f,end,wy-33.45f,-12.1f,14,wy-48);
            for(int k=0;k<24;k++)
            {
                float x=Mathf.Lerp(rx,end,(k+.5f)/24),h=(float)c.RampY(x);
                W.Box(Ink.Navy,x,h-.14f,-3.58f,.26f,.37f,.16f);
                if(k%2==0)W.Box(Ink.Paper,x,h+.055f,-2.82f,.40f,.07f,.75f);
                if(k%3==0)Tree(W,x,h-.2f,6.7f+(k%4),k);
                if(k%4==0)W.Box(Ink.Paper,x,h-5.0f,-3.7f,3.2f,1.2f,.25f);
            }
            W.Commit(west,paint,owned);Roof(westRoof,wx,wy,Ink.Ochre);
        }
        void Roof(Transform root,float x,float y,Ink colour)
        {
            var b=new Batch();b.Box(Ink.Paper,x,y-.25f,0,12.0f,.5f,5.8f);
            b.Box(colour,x,y-.033f,0,10.8f,.055f,4.5f);
            for(int k=-2;k<=2;k++)
            {
                b.Box(Ink.Sun,x+2.4f*k,y-.005f,-2.4f,1.9f,.011f,.25f);
                if(k!=0)b.Box(Ink.White,x+2.4f*k,y-.005f,2.25f,1.7f,.011f,.13f);
            }
            b.Commit(root,paint,owned);
        }
        static void Tower(Batch b,float x,float roof,float half,float z,int floors,Ink body,Ink glass,bool closed)
        {
            float h=floors*6;
            b.Box(body,x,roof-h/2,z+2,half*2,h,3.0f);
            for(int k=0;k<floors;k++)
            {
                float y=roof-k*6-3;
                b.Box(Ink.Navy,x,y,z+.48f,half*2-.55f,4.3f,.23f);
                for(int i=-2;i<=2;i++)
                {
                    float dx=(half-.45f)*i/2.5f;
                    b.Box(glass,x+dx,y,z+.32f,half*.34f,3.5f,.13f);
                    b.Box(Ink.White,x+dx,y+1.68f,z+.22f,half*.34f,.13f,.20f);
                }
                b.Box(body,x,roof-k*6-.14f,z,half*2+.32f,.28f,.8f);
                b.Box(Ink.Ochre,x+half-.14f,y,z+.05f,.24f,5.7f,.38f);
                if(closed)b.Box(Ink.Steel,x-half+.14f,y,z+.05f,.24f,5.7f,.38f);
            }
        }
        static void Tree(Batch b,float x,float y,float z,int seed)
        {
            float h=2.1f+(seed%5)*.24f;
            b.Box(Ink.Rock,x,y+h*.45f,z,.18f,h*.90f,.18f);
            b.Crown(Ink.Moss,x,y+h*.86f,z,.83f,.80f,.76f);
            b.Crown(Ink.Leaf,x-.13f,y+h*1.15f,z,.61f,.69f,.59f);
            b.Crown(seed%2==0?Ink.Birch:Ink.Leaf,x+.54f,y+h*.96f,z+.31f,.48f,.47f,.48f);
        }
        double Wide(Fall f,double rest,bool quiet)
        {
            var flight=f.OutsideFlight;if(flight==null)return 0;
            if(f.InExcursion)
                return quiet?1:Mathf.SmoothStep(0,1,(float)Math.Min(1,(f.Time-flight.Start)/.34));
            double after=f.Time+rest-(flight.Start+flight.Duration);
            return quiet?0:1-Mathf.SmoothStep(0,1,(float)Math.Clamp(after/1.30,0,1));
        }
        internal void Present(Fall f,double rest)
        {
            if(!f.ExcursionFitted){Reset();return;}
            if(!ReferenceEquals(course,f.Excursion))Build(f.Excursion);
            var flight=f.OutsideFlight;
            bool aperture=flight==null,
                wide=flight!=null&&(f.InExcursion||Wide(f,rest,false)>0);
            root.gameObject.SetActive(aperture||wide);
            root.position=new Vector3(f.ExcursionGap>0?(float)-flight.Offset:0,0,0);
            door.gameObject.SetActive(aperture||f.InExcursion);
            city.gameObject.SetActive(wide);
            east.gameObject.SetActive(wide&&flight.Direction>0);
            west.gameObject.SetActive(wide&&flight.Direction<0);
            eastRoof.gameObject.SetActive(f.InExcursion);
            westRoof.gameObject.SetActive(f.InExcursion);
        }
        internal float Zoom(Fall f,double rest,bool quiet)=>(float)Wide(f,rest,quiet);
        internal void Frame(Fall f,double rest,float aspect,bool quiet,ref Vector3 focus,ref float size)
        {
            double blend=Wide(f,rest,quiet);if(blend<=0)return;
            var flight=f.OutsideFlight;float shift=f.ExcursionGap>0?(float)-flight.Offset:0;
            float x=(float)flight.Offset*.5f+shift, y=(float)((flight.Course.DoorY+flight.EndY)*.5);
            // Show BOTH the takeoff and the receiving deck at peak reveal,
            // including the actual hillside, rather than track an icon.
            float width=Mathf.Abs((float)flight.Offset)+21, height=Mathf.Abs((float)(flight.Course.DoorY-flight.EndY))+24;
            float target=Mathf.Max(height*.5f,width*.5f/Mathf.Max(.45f,aspect));
            focus=Vector3.Lerp(focus,new Vector3(x,y,0),(float)blend);size=Mathf.Lerp(size,target,(float)blend);
        }
    }
}

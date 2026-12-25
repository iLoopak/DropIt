using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // Garden-city water district: composed streets and lots, industrial
    // brick/glazed workshop architecture, connected grounds. Decorative
    // geometry only. The original hull / swept strip and catch roofs are
    // never modified. Coordinates are expressed in the excursion world.
    internal sealed partial class ExcursionView
    {
        static void D7Panel(Batch b,Ink ink,float x,float y,float z,float w,float h)
        {
            b.Face(ink,V(x-w/2,y-h/2,z),V(x-w/2,y+h/2,z),V(x+w/2,y+h/2,z),V(x+w/2,y-h/2,z));
        }
        static void D7Window(Batch b,float x,float y,float z,float w,float h,Ink surround,Ink pane,bool paired=false,bool sill=false)
        {
            D7Panel(b,surround,x,y,z,w+.19f,h+.17f);
            D7Panel(b,pane,x,y,z-.015f,w,h);
            // Deliberate two- or four-light sash; a tiny shadow at top.
            D7Panel(b,Ink.Shadow,x,y+h*.40f,z-.030f,w,.11f);
            if(paired)
            {
                D7Panel(b,surround,x,y,z-.033f,.11f,h);
                D7Panel(b,surround,x,y+h*.03f,z-.035f,w,.08f);
            }
            if(sill)b.Box(Ink.Sand,x,y-h*.51f,z-.02f,w+.25f,.14f,.22f);
        }
        static void D7Roof(Batch b,float x,float y,float z,float w,float d,float h,Ink colour,bool mansard=false)
        {
            float a=x-w*.53f,e=x+w*.53f,p=z-d*.55f,q=z+d*.55f;
            if(!mansard)
            {
                float r=w*.30f;
                var A=V(a,y,p);var B=V(e,y,p);var C=V(e,y,q);var D=V(a,y,q);
                var U=V(x-r,y+h,z);var T=V(x+r,y+h,z);
                b.Face(colour,A,U,T,B);b.Face(colour,D,C,T,U);b.Tri(colour,A,D,U);b.Tri(colour,B,T,C);
                b.Box(Ink.Shadow,x,y-.045f,z,w*1.065f,.13f,d*1.11f);
                b.Box(colour,x,y+h+.025f,z,2*r+.14f,.08f,.13f);
            }
            else
            {
                float f=x-w*.37f,g=x+w*.37f,l=z-d*.34f,m=z+d*.34f;
                b.Face(colour,V(a,y,p),V(f,y+h,l),V(g,y+h,l),V(e,y,p));
                b.Face(colour,V(e,y,p),V(g,y+h,l),V(g,y+h,m),V(e,y,q));
                b.Face(colour,V(e,y,q),V(g,y+h,m),V(f,y+h,m),V(a,y,q));
                b.Face(colour,V(a,y,q),V(f,y+h,m),V(f,y+h,l),V(a,y,p));
                b.Box(Ink.Clay,x,y+h,z,w*.75f,.15f,d*.68f);
                b.Box(Ink.Shadow,x,y-.05f,z,w*1.066f,.13f,d*1.11f);
            }
        }
        // A terrain- or datum-conforming continuous ribbon with shared
        // centreline corners. Each surface band is independent and can be
        // used for roadway, verge, curb or walking surface without overlays
        // suspended over the terrain. Upside is +Y.
        static void D7Ribbon(Batch b,(float x,float z)[] path,Func<float,float,float> ground,
            Ink ink,float from,float to,float lift)
        {
            Vector3 Point(int i,float side)
            {
                var p=path[i];var pp=path[Math.Max(0,i-1)];var nn=path[Math.Min(path.Length-1,i+1)];
                float dx=nn.x-pp.x,dz=nn.z-pp.z,d=MathF.Sqrt(dx*dx+dz*dz);
                float x=p.x-dz*side/Math.Max(.001f,d),z=p.z+dx*side/Math.Max(.001f,d);
                return V(x,ground(x,z)+lift,z);
            }
            for(int i=1;i<path.Length;i++)b.Face(ink,Point(i-1,from),Point(i-1,to),Point(i,to),Point(i,from));
        }
        static (float x,float z)[] D7Sample(params (float x,float z)[] points)
        {
            // Catmull-Rom centreline at near-uniform 1.6 m depth. The actual
            // road is then sampled at BOTH edges against the same surface.
            var p=new List<(float x,float z)>();
            for(int k=0;k<points.Length-1;k++)
            {
                var a=points[Math.Max(k-1,0)];var b=points[k];var c=points[k+1];var d=points[Math.Min(k+2,points.Length-1)];
                int n=Math.Max(2,(int)Math.Ceiling(Math.Sqrt(Math.Pow(c.x-b.x,2)+Math.Pow(c.z-b.z,2))/1.6));
                for(int j=0;j<n;j++)
                {
                    float t=j/(float)n,t2=t*t,t3=t2*t;
                    float C(float q,float r,float s,float u)=>.5f*((2*r)+(-q+s)*t+(2*q-5*r+4*s-u)*t2+(-q+3*r-3*s+u)*t3);
                    p.Add((C(a.x,b.x,c.x,d.x),C(a.z,b.z,c.z,d.z)));
                }
            }
            p.Add(points[points.Length-1]);return p.ToArray();
        }
        static void D7Road(Batch b,(float x,float z)[] path,Func<float,float,float> ground,float half, bool city,bool marks)
        {
            D7Ribbon(b,path,ground,Ink.Coal,-half,half,.055f);
            foreach(int s in new[]{-1,1})
            {
                float a=Math.Min(s*half,s*(half+.18f)),d=Math.Max(s*half,s*(half+.18f));
                D7Ribbon(b,path,ground,Ink.Sand,a,d,.13f);
                if(city)D7Ribbon(b,path,ground,Ink.Paper,Math.Min(s*(half+.18f),s*(half+1.35f)),Math.Max(s*(half+.18f),s*(half+1.35f)),.095f);
            }
            if(marks)
            {
                for(int j=0;j<path.Length-1;j+=5)
                    D7Ribbon(b,new[]{path[j],path[Math.Min(j+1,path.Length-1)]},ground,Ink.White,-.055f,.055f,.062f);
            }
        }
        static void D7Crosswalk(Batch b,float x,float y,float z,float w)
        {
            for(int k=0;k<6;k++)b.Box(Ink.White,x-w*.45f+w*.18f*k,y+.079f,z,.30f,.012f,1.70f);
        }
        static void D7Bench(Batch b,float x,float y,float z)
        {
            b.Box(Ink.Steel,x-.65f,y+.24f,z,.13f,.48f,.42f);b.Box(Ink.Steel,x+.65f,y+.24f,z,.13f,.48f,.42f);
            b.Box(Ink.Umber,x,y+.50f,z,1.54f,.11f,.50f);b.Box(Ink.Umber,x,y+.87f,z+.22f,1.54f,.28f,.13f);
        }
        static void D7Garden(Batch b,float x,float y,float z,float w,float d,int variant)
        {
            b.Box(Ink.Sand,x,y+.10f,z,w+.45f,.23f,d+.45f);
            b.Box(Ink.Moss,x,y+.24f,z,w,.16f,d);
            for(int k=0;k<3;k++)
            {
                float xx=x-w*.36f+w*.36f*k;
                if((variant+k)%3==0)Woodland(b,xx,y+.28f,z,.83f,variant*9+k);
                else Shrub(b,xx,y+.28f,z,.65f,variant*11+k);
            }
        }
        // Row houses deliberately differ in cornice, roof and storefront;
        // no independently random floor-height city wall. Frontage is South.
        static void D7House(Batch b,float x,float y,float z,float w,float d,int floors,int style,Ink masonry,Ink roof)
        {
            float h=floors*3.25f,front=z-d/2;
            // Every plot has its own low paved front, set-back doorway and
            // green verge rather than sitting directly on the basin floor.
            b.Box(Ink.Sand,x,y+.015f,z,w+.70f,.035f,d+1.94f);
            b.Box(Ink.Paper,x,y+.056f,front-.61f,w+.42f,.078f,1.40f);
            b.Box(Ink.Rock,x,y+.20f,z,w+.24f,.43f,d+.18f);
            b.Box(masonry,x,y+.28f+h/2,z,w,h,d);
            b.Box(Ink.Sand,x,y+.28f,z,w+.15f,.21f,d+.12f);
            if(style%3==0)
            {
                Gable(b,x,y+h+.27f,z,w+.2f,2.75f,d,masonry,roof);
                D7Window(b,x,y+h+1.04f,front-.075f,.62f,.72f,Ink.Sand,Ink.Navy);
            }
            else D7Roof(b,x,y+h+.27f,z,w+.10f,d+.06f,style%3==1?1.82f:2.55f,roof,style%3==1);
            b.Box(Ink.Sand,x,y+h+.22f,front-.05f,w+.24f,.22f,.34f);
            if(style%3==1)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    float xx=x+i*w*.23f;
                    Gable(b,xx,y+h+.69f,front+.23f,1.12f,1.43f,1.14f,Ink.Paper,roof);
                    D7Window(b,xx,y+h+1.22f,front-.37f,.59f,.69f,Ink.Sand,Ink.Navy);
                }
            }
            else b.Box(Ink.Brick,x+w*.30f,y+h+1.91f,z+.35f,.48f,1.96f,.55f);
            for(int i=0;i<floors;i++)
            {
                float yy=y+.27f+1.80f+3.25f*i;
                if(i==0 && style%4==0)
                {
                    // Neighbourhood shop with recessed shopfront and handrail.
                    D7Panel(b,Ink.Navy,x,yy,front-.02f,w*.83f,2.44f);
                    for(int t=-1;t<=1;t+=2)D7Window(b,x+t*w*.26f,yy-.08f,front-.04f,w*.28f,1.71f,Ink.Sand,Ink.Glass,true);
                    D7Panel(b,Ink.Umber,x,yy-.39f,front-.06f,w*.15f,1.98f);
                    b.Box(Ink.Sun,x,yy+1.11f,front-.43f,w*.85f,.17f,.91f);
                }
                else
                {
                    for(int j=-1;j<=1;j++)
                    {
                        if(i==0 && j==0)
                        {
                            D7Panel(b,Ink.Sand,x,yy-.22f,front-.024f,1.09f,2.43f);
                            D7Panel(b,style%2==0?Ink.DarkPine:Ink.Umber,x,yy-.26f,front-.037f,.83f,2.27f);
                            continue;
                        }
                        D7Window(b,x+j*w*.29f,yy,front-.021f,w*.18f,1.48f,Ink.Sand,Ink.Glass,(i+j+style)%3==0,true);
                    }
                }
                if(i>0&&style%4==2)b.Box(Ink.Sand,x,yy-1.42f,front-.17f,w+.10f,.15f,.36f);
            }
            // Readable side-wall openings at block edges, never an empty cube.
            if(style%2==0)
                for(int i=0;i<floors;i++)
                {
                    float sx=x+w/2+.012f,yy=y+1.9f+3.25f*i;
                    b.Face(Ink.Navy,V(sx,yy-.7f,z-.72f),V(sx,yy-.7f,z+.72f),V(sx,yy+.7f,z+.72f),V(sx,yy+.7f,z-.72f));
                }
        }
        static void D7ArcadeHall(Batch b,float x,float y,float z,float w,float d,int kind)
        {
            Ink wall=kind==0?Ink.Brick:Ink.Sand,trim=kind==0?Ink.Sand:Ink.Paper;
            float front=z-d*.5f;
            b.Box(Ink.Rock,x,y+.30f,z,w+.3f,.6f,d+.4f);
            b.Box(wall,x,y+4.4f,z,w,8.3f,d);
            b.Box(trim,x,y+8.25f,z,w+.48f,.45f,d+.45f);
            Gable(b,x,y+8.55f,z,w+.45f,4.2f,d,wall,kind==0?Ink.Moss:Ink.Clay);
            int slots=Math.Max(3,(int)(w/3.5f));float spacing=w/slots;
            for(int i=0;i<slots;i++)
            {
                float cx=x-w/2+(i+.5f)*spacing;
                ArchedWindow(b,cx,y+3.28f,front-.10f,spacing*.66f,5.7f,trim,Ink.Navy);
                b.Box(trim,cx,y+.39f,front-.12f,spacing*.72f,.22f,.34f);
                if(i<slots-1)b.Box(Ink.Clay,cx+spacing*.5f,y+4.2f,front-.13f,.23f,7.85f,.33f);
            }
            RoundSign(b,Ink.Sand,Ink.Navy,x,y+9.91f,front-.26f,1.09f,.76f,16);
            if(kind==0)
            {
                // Glazed skylight strip and ventilation lanterns of the
                // covered produce hall, in the same utilitarian vocabulary.
                b.Box(Ink.Navy,x,y+12.44f,z,w*.58f,.78f,.98f);
                for(int j=-2;j<=2;j++)b.Box(Ink.Glass,x+j*w*.106f,y+12.46f,z-.50f,w*.085f,.46f,.04f);
                D7Roof(b,x,y+12.85f,z,w*.62f,1.32f,.45f,Ink.DarkPine);
            }
        }
        static void D7Campanile(Batch b,float x,float y,float z)
        {
            const float w=6.9f,d=7.8f;float front=z-d/2;
            b.Box(Ink.Rock,x,y+.6f,z,w+1,.9f,d+1);
            b.Box(Ink.Brick,x,y+10.55f,z,w,20.0f,d);
            b.Box(Ink.Paper,x,y+20.75f,z,w+.55f,.52f,d+.55f);
            b.Box(Ink.Sand,x,y+24.4f,z,5.95f,7.3f,6.65f);
            for(int i=0;i<3;i++)
            {
                float yy=y+5.0f+i*5.45f;
                ArchedWindow(b,x-.0f,yy,front-.08f,2.67f,3.8f,Ink.Sand,Ink.Navy);
                b.Box(Ink.Clay,x,yy-2.05f,front-.1f,3.1f,.22f,.37f);
            }
            for(int s=-1;s<=1;s+=2)b.Box(Ink.Clay,x+s*3.14f,y+10.45f,front-.12f,.47f,19.65f,.43f);
            RoundSign(b,Ink.Navy,Ink.Paper,x,y+24.85f,z-3.40f,2.08f,1.78f,24);
            for(int i=0;i<12;i++){
                float a=i*MathF.PI/6;float xx=x+1.53f*Cos(a),yy=y+24.85f+1.53f*Sin(a);
                D7Panel(b,Ink.Navy,xx,yy,z-3.46f,.12f,.12f);
            }
            b.Box(Ink.Navy,x,y+25.35f,z-3.48f,.14f,1.18f,.035f);
            b.Box(Ink.Navy,x-.43f,y+24.85f,z-3.48f,.94f,.14f,.035f);
            b.Box(Ink.Sand,x,y+28.15f,z,6.4f,.42f,7.12f);
            Drum(b,Ink.Moss,Ink.DarkPine,x,y+28.36f,z,3.55f,2.31f,2.75f,12);
            Drum(b,Ink.Moss,Ink.DarkPine,x,y+31.10f,z,2.31f,.18f,4.65f,12);
            Drum(b,Ink.Umber,Ink.Sun,x,y+35.73f,z,.18f,.07f,1.75f,8);
        }
        // Setback Art-Deco and masonry apartment blocks. Different height
        // breakpoints and a real podium with vertical pilasters, rather than
        // 30 similar rectangular towers raised from one fake strip.
        static void D7Block(Batch b,float x,float y,float z,float w,float d,int floors,int style,Ink body,bool far=false)
        {
            float h=floors*3.80f,front=z-d/2;
            b.Box(Ink.Sand,x,y+.025f,z,w+2.1f,.055f,d+2.35f);
            b.Box(Ink.Paper,x,y+.067f,front-.63f,w+1.1f,.092f,1.72f);
            int lower=Math.Max(2,(int)(floors*.58f));float lowerH=lower*3.80f;
            bool stepped=style%3!=0;
            b.Box(Ink.Rock,x,y+.48f,z,w+.40f,.97f,d+.44f);
            if(!stepped)
            {
                b.Box(body,x,y+.65f+h/2,z,w,h,d);
                b.Box(Ink.Sand,x,y+h+.75f,z,w+.55f,.38f,d+.55f);
                if(style%2==0) D7Roof(b,x,y+h+.97f,z,w,d,Math.Min(2.9f,w*.21f),Ink.Clay,true);
                else b.Box(Ink.Navy,x+w*.15f,y+h+1.44f,z+.7f,w*.47f,1.07f,d*.51f);
            }
            else
            {
                b.Box(body,x,y+.65f+lowerH/2,z,w,lowerH,d);
                b.Box(Ink.Sand,x,y+lowerH+.77f,z,w+.35f,.28f,d+.35f);
                float ww=w*(style%2==0?.79f:.65f),dd=d*.79f,shift=(style%2==0?-.08f:.13f)*w;
                b.Box(body,x+shift,y+.65f+(h+lowerH)*.5f,z+.60f,ww,h-lowerH,dd);
                b.Box(Ink.Paper,x+shift,y+h+.77f,z+.60f,ww+.35f,.32f,dd+.35f);
                b.Box(Ink.Sand,x+shift+ww*.19f,y+h+1.48f,z+1.1f,ww*.45f,1.24f,dd*.54f);
                if(style%2!=0)b.Box(Ink.Navy,x+shift+ww*.19f,y+h+2.55f,z+1.1f,.18f,2.65f,.18f);
            }
            for(int i=0;i<floors;i++)
            {
                float yy=y+.65f+1.92f+3.80f*i;
                bool upper=stepped&&i>=lower;
                float xx=x+(upper?(style%2==0?-.08f:.13f)*w:0);
                float ww=w*(upper?(style%2==0?.79f:.65f):1),fz=upper?z+.60f-d*.395f:front;
                if(style%4==1 && i>0)
                {
                    // Wide factory atelier glazing, vertical bronze mullions.
                    D7Panel(b,Ink.Shadow,xx,yy,fz-.014f,ww*.84f,2.32f);
                    D7Panel(b,Ink.Steel,xx,yy,fz-.025f,ww*.81f,2.10f);
                    for(int j=-2;j<=2;j++)D7Panel(b,body,xx+j*ww*.145f,yy,fz-.035f,.14f,2.21f);
                    if(!far&&i%3==0)b.Box(Ink.Sand,xx,yy-1.27f,fz-.23f,ww*.95f,.19f,.53f);
                }
                else
                {
                    int n=far?3:4;float space=ww/(n+.4f);
                    for(int j=0;j<n;j++)D7Window(b,xx+(j-(n-1)*.5f)*space,yy,fz-.026f,space*.57f,2.18f,
                        far?Ink.SeaFog:Ink.Sand,(style+i+j)%6==0?Ink.Glass:Ink.Steel,!far && style%3==0,!far&&i%3==1);
                    if(!far&&i%3==0)b.Box(Ink.Sand,xx,yy-1.52f,fz-.12f,ww+.08f,.16f,.31f);
                }
            }
            // The western municipal skyline contains named, different
            // roof silhouettes and functional street facades, not a row of
            // colour-swapped office boxes. Keep distant pieces economical.
            if(far&&x==-185f)Observatory09(b,x+1.6f,y+h+.96f,z+.6f);
            if(far&&x==-105f)WinterGarden09(b,x-1.6f,y+h+.90f,z+.6f);
            if(far&&x==-131f)
            {
                float xx=x-w*.08f;
                D7Roof(b,xx,y+h+.96f,z+.60f,w*.84f,d*.86f,3.8f,Ink.Clay,true);
                for(int k=-1;k<=1;k++){float u=xx+k*w*.235f;Gable(b,u,y+h+1.11f,z-d*.32f,2f,2.1f,1.9f,Ink.Sand,Ink.Navy);
                    D7Window(b,u,y+h+1.95f,z-d*.32f-1.02f,.80f,.76f,Ink.Paper,Ink.Glass);}
                RoundSign(b,Ink.Clay,Ink.Paper,x,y+lowerH-2.6f,front-.22f,1.95f,1.53f,20);
                D7Panel(b,Ink.Navy,x+.38f,y+lowerH-2.6f,front-.35f,.86f,.18f);
                D7Panel(b,Ink.Navy,x,y+lowerH-2.12f,front-.35f,.15f,.96f);
            }
            if(!far)
            {
                float pillars=stepped?lowerH:h;
                for(int j=-1;j<=1;j++)b.Box(style%2==0?Ink.Clay:body,x+j*w*.459f,y+.65f+pillars/2,front-.15f,.48f,pillars,.39f);
            }
        }
        static void D7Viaduct(Batch b,float x0,float x1,float y,float z)
        {
            // Articulated real masonry arches and a pair of steel rails.
            // This lies behind the civic core, not in the washer's flight.
            const float spacing=9.6f,half=3.63f;float n=Math.Max(1,MathF.Floor((x1-x0)/spacing));
            for(int i=0;i<(int)n;i++)
            {
                float x=x0+(i+.5f)*spacing;
                foreach(int dir in new[]{-1,1})b.Box(Ink.Brick,x+dir*4.25f,y+2.2f,z,1.15f,4.4f,3.8f);
                for(int j=0;j<10;j++)
                {
                    float a=j*MathF.PI/10,aa=(j+1)*MathF.PI/10;
                    var profile=new[]{(half*Cos(a),4.3f+half*Sin(a)),((half+.90f)*Cos(a),4.3f+(half+.90f)*Sin(a)),((half+.90f)*Cos(aa),4.3f+(half+.90f)*Sin(aa)),(half*Cos(aa),4.3f+half*Sin(aa))};
                    Profile(b,j%2==0?Ink.Sand:Ink.Clay,Ink.Brick,x,y,z,3.80f,profile);
                }
                b.Box(Ink.Brick,x,y+8.89f,z,spacing,1.12f,3.85f);
                b.Box(Ink.Sand,x,y+9.43f,z,spacing,.27f,4.24f);
            }
            float length=n*spacing,centre=x0+length*.5f;
            b.Box(Ink.Coal,centre,y+9.59f,z,length,.22f,3.70f);
            foreach(float off in new[]{-1.00f,1.00f})b.Box(Ink.Steel,centre,y+9.76f,z+off,length,.12f,.13f);
        }
        static void D7Tram(Batch b,float x,float y,float z)
        {
            float w=6.2f;
            b.Box(Ink.Navy,x,y+.54f,z,w+.30f,.52f,1.71f);
            b.Box(Ink.Ochre,x,y+1.55f,z,w,1.75f,1.82f);
            b.Box(Ink.Paper,x,y+2.47f,z,w+.08f,.26f,1.87f);
            for(int j=-2;j<=2;j++)D7Window(b,x+j*w*.17f,y+1.84f,z-.92f,w*.13f,.77f,Ink.Umber,Ink.Glass,false,false);
            b.Box(Ink.Steel,x,y+2.81f,z,1.30f,.25f,.25f);
            b.Box(Ink.Navy,x,y+3.18f,z,.32f,.79f,.24f);
            foreach(float dx in new[]{-2.16f,2.16f})foreach(float zz in new[]{-.87f,.87f})b.Box(Ink.Navy,x+dx,y+.20f,z+zz,.76f,.40f,.18f);
        }
        static void D7Ridges(Batch b,float y)
        {
            // The horizon is actual rounded 3-D massing. Every layer meets
            // its own valley toe; no large vertical cards or floating boxes.
            for(int layer=0;layer<3;layer++)
            {
                float zz=166+layer*61;Ink ink=layer==0?Ink.SeaFog:layer==1?Ink.Lavender:Ink.BlueMist;
                float Height(float x,float z)
                {
                    float k=13.7f*layer,wand=10.4f*Sin(x*.016f+k)+4.8f*Sin(x*.048f-k);
                    float rz=(z-(zz+8+wand))/(30+layer*3.4f);
                    float along=15+11*Cos(x*.017f+k)+4.8f*Sin(x*.041f+.8f*k)+2.2f*Cos(x*.086f-k);
                    float dome=22f*Bell09(x,z,-114+layer*56,zz+11,54+9*layer,26)
                               +25f*Bell09(x,z,76-layer*35,zz+19,68,31);
                    float edge=Smooth(zz-35,zz-18,z)*(1-Smooth(zz+50,zz+65.8f,z));
                    return y+.01f+(along+dome)*(float)Math.Exp(-1.35f*rz*rz)*edge;
                }
                for(int i=0;i<60;i++)for(int j=0;j<14;j++)
                {
                    float a=-330+i*11,d=a+11,p=zz-35+j*7.2f,q=p+7.2f;
                    b.Face(ink,V(a,Height(a,p),p),V(a,Height(a,q),q),V(d,Height(d,q),q),V(d,Height(d,p),p));
                }
            }
        }
        static void D7Ground(Batch b,float y,float a,float d,float p,float q)
        {
            // The very distant valley datum dissolves in the same blue
            // atmosphere as the ridges, not a sharp green horizon sliver.
            if(p<112&&q>112){D7Ground(b,y,a,d,p,112);D7Ground(b,y,a,d,112,q);return;}
            b.Box(p>=112?Ink.SeaFog:Ink.Leaf,(a+d)*.5f,y-1.15f,(p+q)*.5f,d-a,2.30f,q-p);
        }
        static void D7Bridge(Batch b,float x,float y)
        {
            // Low masonry arch with real opening under its curved deck.
            // All the foreground geometry is 35+ m below the playable roof.
            float Deck(float xx,float z)=>y+.04f+1.62f*(1-Smooth(1.0f,11.3f,Math.Abs(z+14.1f)));
            var path=D7Sample((x,-27.1f),(x,-22.3f),(x,-16f),(x,-10.0f),(x,-5f),(x,-1.5f));
            D7Ribbon(b,path,Deck,Ink.Paper,-2.62f,2.62f,.03f);
            D7Ribbon(b,path,Deck,Ink.Coal,-1.84f,1.84f,.06f);
            for(int j=1;j<path.Length;j++)
            {
                var a=path[j-1];var d=path[j];
                foreach(int dir in new[]{-1,1})
                {
                    float xx=x+dir*2.52f;
                    b.Face(Ink.Sand,V(xx,Deck(xx,a.z)-.09f,a.z),V(xx,Deck(xx,a.z)+.49f,a.z),V(xx,Deck(xx,d.z)+.49f,d.z),V(xx,Deck(xx,d.z)-.09f,d.z));
                    b.Face(Ink.Paper,V(xx-dir*.1f,Deck(xx,a.z)+.50f,a.z),V(xx-dir*.1f,Deck(xx,d.z)+.50f,d.z),V(xx+dir*.1f,Deck(xx,d.z)+.50f,d.z),V(xx+dir*.1f,Deck(xx,a.z)+.50f,a.z));
                }
            }
            // Arch soffit has shape in the actual vertical section. The
            // sloping stone sides do not fill the water opening.
            for(int j=0;j<16;j++)
            {
                float a=Lerp(-21f,-7.2f,j/16f),d=Lerp(-21f,-7.2f,(j+1)/16f);
                float Arch(float z)=>y-.78f+1.78f*(float)Math.Sqrt(Math.Max(0,1-Math.Pow((z+14.1f)/6.92f,2)));
                foreach(int dir in new[]{-1,1})
                {
                    float xx=x+dir*2.40f;
                    b.Face(j%2==0?Ink.Rock:Ink.Clay,V(xx,Arch(a),a),V(xx,Deck(xx,a)-.04f,a),V(xx,Deck(xx,d)-.04f,d),V(xx,Arch(d),d));
                }
                b.Face(Ink.Shadow,V(x-2.37f,Arch(a),a),V(x+2.37f,Arch(a),a),V(x+2.37f,Arch(d),d),V(x-2.37f,Arch(d),d));
            }
        }
        static void D7Canal(Batch b,float y)
        {
            // A real depressed municipal canal excavated into the basin.
            // Unlike a stripe sprayed on ground, its continuous water plane
            // is below the embankment, with sloped masonry banks, lock edge
            // and pedestrian promenade. It is entirely east of the hill.
            const float a=-3,d=275,p=-21,q=-7.20f;
            D7Ground(b,y,-325,a,-145,388);D7Ground(b,y,d,325,-145,388);
            D7Ground(b,y,a,d,-145,p);D7Ground(b,y,a,d,q,388);
            b.Box(Ink.Rock,(a+d)*.5f,y-2.40f,(p+q)*.5f,d-a,1.2f,q-p);
            b.Box(Ink.Glass,(a+d)*.5f,y-.77f,(p+q)*.5f,d-a,.045f,q-p-.36f);
            foreach(float z in new[]{p,q})
            {
                b.Box(Ink.Clay,(a+d)*.5f,y-.43f,z,d-a,.94f,.44f);
                b.Box(Ink.Paper,(a+d)*.5f,y+.045f,z,d-a,.15f,.64f);
                float off=z==p?-1.42f:1.42f;
                b.Box(Ink.Sand,(a+d)*.5f,y+.065f,z+off,d-a,.075f,2.08f);
            }
            b.Box(Ink.Rock,a+.11f,y-.42f,(p+q)*.5f,.50f,1.02f,q-p);
            b.Box(Ink.Sand,a+.11f,y+.07f,(p+q)*.5f,.70f,.16f,q-p+.48f);
            // Short pale ribbons and occasional utility boats establish
            // the water district's scale; no hover or animated shortcut.
            for(int i=0;i<22;i++)
            {
                float xx=8+i*12.1f,z=-14.12f+2.76f*Sin(i*1.14f);
                b.Face(Ink.SkyMint,V(xx-1.8f,y-.738f,z),V(xx-1.5f,y-.738f,z+.13f),V(xx+1.3f,y-.738f,z+.10f),V(xx+1.55f,y-.738f,z-.06f));
            }
            foreach(float x in new[]{29,112,212})
            {
                Profile(b,Ink.Brick,Ink.Navy,x,y-.43f,-15.0f,1.40f,new[]{(-2.20f,-.21f),(2.12f,-.21f),(2.50f,.20f),(2.04f,.46f),(-2.16f,.46f),(-2.57f,.19f)});
                b.Box(Ink.Paper,x-.52f,y+.22f,-15,2.06f,.34f,1.24f);
                b.Box(Ink.Steel,x-.68f,y+.49f,-15,.14f,.22f,.13f);
            }
            D7Bridge(b,54,y);D7Bridge(b,149,y);
            Func<float,float,float> g=(x,z)=>y;
            foreach(float x in new[]{54,149})
            {
                D7Road(b,D7Sample((x,-1.5f),(x,8),(x,x>128?29.0f:17.0f)),g,1.84f,true,false);
                D7Road(b,D7Sample((x,-27),(x,-36),(x,-42.2f)),g,1.84f,true,false);
            }
            for(int i=0;i<8;i++)
            {
                float x=17+i*31.7f;
                if(Math.Abs(x-54)<9||Math.Abs(x-149)<9)continue;
                b.Box(Ink.Sand,x,y+.075f,-25.1f,8.7f,.13f,2.05f);
                b.Box(Ink.Moss,x,y+.17f,-25.1f,8.3f,.14f,1.68f);
                b.Crown(i%2==0?Ink.Turf:Ink.Leaf,x-2.35f,y+.62f,-25.1f,1.68f,.61f,.69f);
                b.Crown(Ink.DarkPine,x+2.25f,y+.62f,-25.1f,1.68f,.61f,.69f);
                D7Bench(b,x,y+.10f,-23.32f);
            }
        }
        static void District07Basin(Batch b,ExcursionCourse c,float wy)
        {
            float y=wy-38;
            // Continuous datum below all attached streets, no eight metre
            // rectangle underneath each row of houses. Broad enough that the
            // camera never perceives its edge as a floating city slab.
            D7Canal(b,y);
            D7Ridges(b,y);
            Func<float,float,float> g=(x,z)=>y;
            var boulevard=D7Sample((-275,28),(-195,28),(-154,30),(-95,28),(-47,30),(10,28),(58,29),(115,31),(161,29),(223,30),(275,28));
            D7Road(b,boulevard,g,3.20f,true,true);
            var ring=D7Sample((-215,58),(-151,60),(-91,58),(-39,61),(19,58),(72,62),(135,60),(202,58));
            D7Road(b,ring,g,2.65f,true,true);
            foreach(float xx in new[]{-174f,-120f,-69f,-27f,33f,84f,142f,191f})
            {
                D7Road(b,D7Sample((xx,29.3f),(xx,45.0f),(xx+(xx>0?1.8f:-1.4f),58.8f)),g,2.35f,true,false);
                // Cut the sidewalks at actual junctions with a continuous
                // asphalt crossing. The lip is only 8 cm above tarmac.
                b.Box(Ink.Coal,xx,y+.115f,29.3f,4.73f,.075f,10.8f);
                D7Crosswalk(b,xx,y+.080f,34.2f,4.0f);
            }
            // Trees / ordered lights along the arterial, with pedestrian
            // breaks at intersections. Keep all props beyond moving actors.
            for(int i=0;i<14;i++)
            {
                float x=-202+30.5f*i,z=29+3.45f;
                if(i%3==0)D7Garden(b,x,y+.07f,z+2.4f,6.1f,2.65f,i);
                else StreetLamp(b,x,y+.09f,z+1.06f);
            }
            for(int j=0;j<7;j++)Car(b,-218+j*68,y+.07f,27.7f,j%2==0?Ink.Brick:Ink.SkyMint);
            // Designed front/middle town blocks. One small historic core,
            // public square and medium-height neighbourhoods. Every lot has
            // a real street frontage and some depth between structures.
            D7ArcadeHall(b,-89,y,43.0f,21,12,0);
            D7Campanile(b,-48,y,43.5f);
            D7ArcadeHall(b,-10,y,45.7f,20,13,1);
            b.Box(Ink.Paper,11,y+.08f,43,20.3f,.14f,14.4f);
            // Civic plaza fountain with shallow stone kerb and blue water;
            // trees/benches deliberately frame rather than fill the square.
            Drum(b,Ink.Sand,Ink.Paper,8,y+.14f,42.4f,3.27f,3.20f,.57f,24);
            Drum(b,Ink.Glass,Ink.SkyMint,8,y+.72f,42.4f,2.77f,2.77f,.045f,24);
            Drum(b,Ink.Sand,Ink.Paper,8,y+.77f,42.4f,.42f,.29f,1.33f,12);
            Drum(b,Ink.SkyMint,Ink.Paper,8,y+2.10f,42.4f,.20f,.20f,.33f,10);
            foreach(float s in new[]{-1f,1f}){D7Garden(b,11+s*7.4f,y+.1f,48.8f,4.3f,3.6f,(int)(s+4));D7Bench(b,5+s*4.0f,y+.15f,37.7f);}
            // Designed stagger of low brick homes meets the civic centre;
            // then taller glazed atelier blocks toward east side.
            float[] homes={-200,-184,-162,-151,-139,-129,-107,-73,-59,45,57,70,98,110,122,155,167,179,207};
            for(int i=0;i<homes.Length;i++)
            {
                float x=homes[i],w=6.7f+(i%3)*1.28f,z=39.8f+(i%4)*1.20f;
                Ink brick=i%5==0?Ink.Brick:i%5==1?Ink.Sand:i%5==2?Ink.Paper:i%5==3?Ink.Blush:Ink.Ochre;
                D7House(b,x,y,z,w,8.6f+(i%2),2+(i%4==2?1:0),i,brick,i%3==0?Ink.Clay:i%3==1?Ink.Navy:Ink.Moss);
                if(i%3==0)
                {
                    float zz=z+5.9f;
                    b.Box(Ink.Sand,x,y+.09f,zz,w+.65f,.14f,2.22f);
                    b.Box(Ink.Moss,x,y+.19f,zz,w+.18f,.12f,1.78f);
                    b.Crown(Ink.DarkPine,x-w*.24f,y+.63f,zz,1.52f,.68f,.74f);
                    b.Crown(Ink.Turf,x+w*.24f,y+.56f,zz,1.36f,.59f,.69f);
                }
            }
            // These deliberately placed taller forms step up BEHIND the
            // lower lots, separating foreground, middle city and horizon.
            var skyline=new (float x,float z,float w,float depth,int levels,int style,Ink face)[]{
                (-207,72,16,13,7,3,Ink.SeaFog),(-185,72,18,14,9,1,Ink.Sand),(-160,72,14,10,6,0,Ink.Blush),
                (-131,76,15,12,7,2,Ink.Lavender),(-105,70,20,13,8,1,Ink.SkyMint),(-74,77,14,11,10,2,Ink.Sand),
                (-25,76,19,14,6,0,Ink.SeaFog),(19,71,16,11,8,3,Ink.Sand),(46,76,15,13,12,2,Ink.SkyMint),
                (78,72,18,14,7,1,Ink.Sand),(109,76,14,12,11,2,Ink.Steel),(135,70,22,14,6,1,Ink.SeaFog),
                (163,77,15,12,10,3,Ink.Lavender),(190,72,19,14,7,0,Ink.Sand),(218,75,15,12,8,2,Ink.SkyMint)};
            foreach(var k in skyline)D7Block(b,k.x,y,k.z+5.5f,k.w,k.depth,k.levels,k.style,k.face,true);
            // Lower rear terraces appear BETWEEN and behind the skyline,
            // not as equally high generic office slabs. Gardens and roofs
            // create a textured, inhabited depth without competing towers.
            float[] back={-197,-172,-145,-117,-89,-43,0,31,64,96,123,176,204};
            for(int i=0;i<back.Length;i++)
            {
                float x=back[i],z=97+(i%3)*3.1f;
                D7House(b,x,y,z,9.7f+(i%3),9.2f,2+i%2,i+3,i%4==0?Ink.Sand:i%4==1?Ink.Blush:i%4==2?Ink.SeaFog:Ink.Paper,i%2==0?Ink.Moss:Ink.Clay);
                if(i%2==0)
                {
                    b.Box(Ink.Sand,x+7.6f,y+.08f,z-2.7f,4.7f,.15f,4.4f);
                    b.Crown(Ink.DarkPine,x+7.6f,y+2.27f,z-2.7f,1.63f,2.10f,1.53f);
                }
            }
            // Industrial-garden city transit line. Visible through breaks
            // between civic landmarks, lower than the far skyline.
            D7Viaduct(b,-152,-45,y,64.7f);D7Tram(b,-117,y+9.84f,64.7f);D7Tram(b,-110.1f,y+9.84f,64.7f);
            // One green depot wing supports the viaduct's civic approach.
            D7ArcadeHall(b,-187,y,51.9f,16,9,0);
        }
        static void District07Quarter(Batch b,ExcursionCourse c,float x0,float x1,float baseY,float zNear,float zFar,int district)
        {
            float street=(zNear+zFar)/2-(district==1?1.7f:0);Func<float,float,float> g=(x,z)=>baseY;
            D7Road(b,D7Sample((x0,street),(x0+(x1-x0)*.46f,street+.55f),(x1,street)),g,2.30f,true,true);
            // Actual connection to common arterial at z≈29 and a small cross
            // street after the frontage, not a row on an isolated rectangle.
            D7Road(b,D7Sample((x0+2.4f,street),(x0+2.4f,22.0f),(x0+2.4f,29.0f)),g,2.30f,true,false);
            int k=0;
            for(float x=x0+8.6f;x<x1-4.1f;x+=10.5f+(k%2)*2.1f,k++)
            {
                float w=7.9f+(k%3)*.65f;
                Ink wall=k%5==0?Ink.Blush:k%5==1?Ink.Sand:k%5==2?Ink.Ochre:k%5==3?Ink.Brick:Ink.Paper;
                D7House(b,x,baseY,street+5.60f+(k%2)*.32f,w,6.65f,2+(k%4==3?1:0),k+district,wall,k%2==0?Ink.Clay:Ink.Navy);
                if(k%2==0)D7Garden(b,x,baseY+.08f,street-5.0f,4.0f,2.5f,k+district);
                else StreetLamp(b,x+.6f,baseY+.1f,street+2.65f);
            }
            if(x1-x0>18)Car(b,x0+13.5f,baseY+.06f,street-.85f,district==2?Ink.Brick:Ink.SkyMint);
        }
        static void D7PipeX(Batch b,Ink ink,float x0,float x1,float y,float z,float r,int n=10)
        {
            for(int i=0;i<n;i++)
            {
                float a=i*2*MathF.PI/n,aa=(i+1)*2*MathF.PI/n;
                var p=V(x0,y+r*Cos(a),z+r*Sin(a));var q=V(x0,y+r*Cos(aa),z+r*Sin(aa));
                var P=V(x1,p.y,p.z);var Q=V(x1,q.y,q.z);
                b.Face(ink,p,q,Q,P);b.Tri(ink,V(x0,y,z),q,p);b.Tri(ink,V(x1,y,z),P,Q);
            }
        }
        static void D7SawtoothHall(Batch b,float x,float y,float z,float w,float depth,Ink wall)
        {
            b.Box(Ink.Rock,x,y+.4f,z,w+.4f,.8f,depth+.22f);
            b.Box(wall,x,y+3.15f,z,w,5.65f,depth);
            float front=z-depth*.5f;
            for(int j=-1;j<=1;j++)D7Window(b,x+j*w*.29f,y+3.0f,front-.022f,w*.18f,2.66f,Ink.Sand,Ink.Navy,true,true);
            for(int i=0;i<3;i++)
            {
                float xx=x-w/2+(i+.5f)*w/3,ww=w/3;
                Profile(b,Ink.Moss,Ink.DarkPine,xx,y+6.03f,z,depth+.42f,new[]{(-ww*.50f,0),(ww*.50f,0),(ww*.50f,1.65f)});
                b.Box(Ink.Glass,xx+ww*.49f,y+6.83f,z,.10f,1.34f,depth+.22f);
                b.Box(Ink.Sand,xx,y+6.0f,front-.16f,ww+.07f,.22f,.27f);
            }
        }
        static void District07Pumpworks(Batch b,ExcursionCourse c,float x,float roof)
        {
            // A vertical, century-old brick pumpworks: heavy masonry plinth,
            // tall grouped window bays, lintel and cornice cadence, green
            // boiler annex and rooftop hydraulic architecture. Front facade
            // deliberately remains behind actual streamed receiving rooms.
            const float h=74;float yf=roof-h,front=3.63f;
            b.BevelBox(Ink.Brick,x,roof-h/2,7.8f,12.6f,h,8.35f,.31f);
            b.Box(Ink.Clay,x,yf+7.8f,7.75f,13.50f,15.6f,8.55f);
            b.Box(Ink.Sand,x,yf+15.65f,7.8f,13.72f,.65f,8.72f);
            // Buttresses define bays and corners from quarry plinth to roof.
            for(int j=-2;j<=2;j++)
            {
                float xx=x+3.13f*j;
                b.Box(j%2==0?Ink.Clay:Ink.Brick,xx,roof-31.0f,front+.08f,j%2==0?.54f:.29f,60.9f,.46f);
                b.BevelBox(Ink.Sand,xx,roof-1.10f,front-.04f,j%2==0?.91f:.63f,.44f,.56f,.09f);
            }
            for(int k=0;k<10;k++)
            {
                float yy=roof-5.15f-k*6.10f;
                for(int j=-1;j<=1;j++)
                {
                    float xx=x+j*3.60f;
                    if(k%3==0)
                        ArchedWindow(b,xx,yy,front-.105f,2.32f,4.24f,Ink.Sand,k%2==0?Ink.Navy:Ink.Glass);
                    else
                        D7Window(b,xx,yy,front-.17f,2.19f,3.53f,Ink.Clay,Ink.Glass,true,true);
                    b.Box(Ink.Sand,xx,yy-2.21f,front-.12f,2.74f,.17f,.49f);
                }
                if(k%3==0)b.Box(Ink.Sand,x,yy+2.81f,front-.11f,13.52f,.30f,.49f);
            }
            b.BevelBox(Ink.Clay,x,roof-.55f,7.8f,13.52f,.77f,8.63f,.16f);
            b.BevelBox(Ink.Sand,x,roof-.08f,7.8f,13.90f,.27f,8.98f,.078f);
            // Historic waterwheel emblem at rear wall, not over the true
            // landing plate. A small crown gives the receiver a unique profile.
            RoundSign(b,Ink.Sand,Ink.Navy,x,roof-2.9f,front-.30f,1.31f,1.02f,20);
            for(int i=0;i<8;i++)
            {
                float a=i*MathF.PI/4;float xx=x+.76f*Cos(a),yy=roof-2.90f+.76f*Sin(a);
                D7Panel(b,Ink.Sun,xx,yy,front-.35f,.19f,.19f);
            }
            RoundSign(b,Ink.Brick,Ink.Sun,x,roof-2.9f,front-.36f,.42f,.19f,16);
            D7SawtoothHall(b,x,roof-3.60f,10.03f,11.1f,4.7f,Ink.Brick);
            // Keep every tall fitting on the FAR side of the actual roof.
            Drum(b,Ink.Brick,Ink.Umber,x+6.42f,roof-7.0f,11.84f,1.20f,.80f,17.4f,14);
            for(int i=0;i<4;i++)Drum(b,Ink.Sand,Ink.Clay,x+6.42f,roof+4.18f+i*1.62f,11.84f,.99f-.04f*i,.99f-.04f*i,.18f,14);
            Drum(b,Ink.Navy,Ink.Shadow,x+6.42f,roof+10.28f,11.84f,1.04f,1.04f,.36f,14);
            // Oxidised reservoir and riveted banded cap on its own steel legs.
            float tx=x-5.13f,tz=13.72f;
            for(int d=-1;d<=1;d+=2)for(int e=-1;e<=1;e+=2)Drum(b,Ink.Steel,Ink.Navy,tx+d*1.40f,roof-8.20f,tz+e*1.30f,.16f,.16f,11.6f,8);
            Drum(b,Ink.Glass,Ink.Steel,tx,roof+3.18f,tz,2.67f,2.57f,3.33f,16);
            Drum(b,Ink.Moss,Ink.DarkPine,tx,roof+6.51f,tz,2.73f,.17f,1.22f,16);
            for(int j=0;j<3;j++)Drum(b,Ink.Navy,Ink.Sand,tx,roof+3.40f+j*1.3f,tz,2.72f-.03f*j,2.72f-.03f*j,.13f,16);
            // Low lateral boiler wing grounds the tower in a recognisable
            // municipal site. Its entire mass is WELL behind the sightline.
            float yard=(float)c.WestRoof-38f;
            D7SawtoothHall(b,x-10.6f,yard,9.80f,7.9f,9.3f,Ink.Clay);
            D7SawtoothHall(b,x+10.7f,yard,9.14f,7.7f,8.1f,Ink.Brick);
            D7PipeX(b,Ink.Steel,x-14.4f,x+14.2f,yard+7.35f,12.05f,.39f,10);
            foreach(float xx in new[]{x-12.6f,x-8.4f,x+8.5f,x+12.8f})D7PipeX(b,Ink.Navy,xx-.16f,xx+.16f,yard+7.35f,12.05f,.48f,10);
        }
        static void District07CourtLink(Batch b,ExcursionCourse c,HillGrid grid)
        {
            float datum=(float)c.WestRoof-38f;
            Func<float,float,float> g=(x,z)=>x<grid.X[0]?datum:grid.At(x,z);
            // This is the lower municipal route, not a second collision
            // surface. It physically links the paved forecourt to worker
            // housing and the valley boulevard outside the rounded hill.
            var road=D7Sample((-108.3f,-15.0f),(-119.6f,-15.2f),(-131.0f,-18.5f),(-145.2f,-20.4f),(-157.4f,-17.5f),(-166.0f,-16.0f),(-173.5f,-13.7f),(-174.2f,2.5f),(-174.2f,15.4f));
            // Curving access road crosses a truly convex bank now: subdivide
            // its roadbed across width as well as length so hills cannot
            // pierce the middle of a single broad quad. It still joins the
            // existing boulevard at the identical street coordinates.
            var fine=new List<(float x,float z)>();
            for(int i=1;i<road.Length;i++){var a=road[i-1];var d=road[i];for(int j=0;j<3;j++)fine.Add((Lerp(a.x,d.x,j/3f),Lerp(a.z,d.z,j/3f)));}
            fine.Add(road[^1]);var f=fine.ToArray();
            for(int j=0;j<6;j++)D7Ribbon(b,f,g,Ink.Coal,Lerp(-2.03f,2.03f,j/6f),Lerp(-2.03f,2.03f,(j+1)/6f),.090f);
            foreach(int k in new[]{-1,1})
            {
                float u=2.03f*k,v=2.21f*k;D7Ribbon(b,f,g,Ink.Sand,Math.Min(u,v),Math.Max(u,v),.15f);
                for(int j=0;j<3;j++){u=(2.21f+.39f*j)*k;v=(2.21f+.39f*(j+1))*k;D7Ribbon(b,f,g,Ink.Paper,Math.Min(u,v),Math.Max(u,v),.105f);}
            }
            for(int j=0;j<f.Length-3;j+=18)D7Ribbon(b,new[]{f[j],f[j+1],f[j+2]},g,Ink.White,-.055f,.055f,.13f);
            // Taper at the court threshold; flat stone to match the court's
            // grid-based height and a pair of short retaining cheeks.
            D7Ribbon(b,new[]{(-108.72f,-15f),(-111.05f,-15.06f)},g,Ink.Paper,-2.14f,2.14f,.075f);
            for(int j=8;j<road.Length-16;j+=14)
            {
                var p=road[j];float z=p.z-3.70f;
                // Tiny low utility signage/curbs only; no tall foreground
                // trees or rail that could invalidate the receiving rays.
                if(p.x>-115)continue;
                float yy=g(p.x,z);
                b.Box(Ink.Rock,p.x,yy+.21f,z,.61f,.43f,.52f);
                b.Box(Ink.Sand,p.x,yy+.45f,z,.72f,.10f,.62f);
                b.Box(Ink.Sun,p.x,yy+.51f,z,.24f,.07f,.22f);
            }
        }
    }
}

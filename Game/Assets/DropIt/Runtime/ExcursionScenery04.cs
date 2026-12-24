using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // All decoration is behind the physical room or outside the swept
    // corridor. The central hillside is the two original planes from
    // ExcursionCourse.RampY. Nothing here changes the mover or the account.
    internal sealed partial class ExcursionView
    {
        static float Sin(double x)=>(float)Math.Sin(x);
        static float Cos(double x)=>(float)Math.Cos(x);
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Clamp(float x,float a,float b)=>Math.Max(a,Math.Min(b,x));
        static float H(uint seed,int a,int b=0)
        {
            uint x=unchecked(seed^(uint)(a*0x45d9f3b)^(uint)(b*0x27d4eb2d));
            x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;return (x&65535)/65535f;
        }
        static float Smooth(float a,float b,float v){float t=Clamp((v-a)/(b-a),0,1);return t*t*(3-2*t);}
        static Vector3 V(float x,float y,float z)=>new(x,y,z);

        // These extruded contours are specific architectural pieces, not
        // repeated rectangular floor tiles. Winding is the same as Batch.Box.
        static void Profile(Batch b,Ink front,Ink edge,float cx,float cy,float z,float depth,(float x,float y)[] pts)
        {
            Vector3 a=V(cx+pts[0].x,cy+pts[0].y,z-depth/2),A=V(a.x,a.y,z+depth/2);
            for(int i=1;i<pts.Length-1;i++)
            {
                Vector3 p=V(cx+pts[i].x,cy+pts[i].y,z-depth/2),q=V(cx+pts[i+1].x,cy+pts[i+1].y,z-depth/2);
                b.Tri(front,a,q,p);b.Tri(front,A,V(p.x,p.y,z+depth/2),V(q.x,q.y,z+depth/2));
            }
            for(int i=0;i<pts.Length;i++)
            {
                var p=pts[i];var q=pts[(i+1)%pts.Length];Vector3 P=V(cx+p.x,cy+p.y,z-depth/2),Q=V(cx+q.x,cy+q.y,z-depth/2);
                b.Face(edge,P,V(P.x,P.y,z+depth/2),V(Q.x,Q.y,z+depth/2),Q);
            }
        }
        static void Drum(Batch b,Ink ink,Ink cap,float x,float y,float z,float r0,float r1,float h,int n=12)
        {
            for(int i=0;i<n;i++)
            {
                double a=6.28318530718*i/n,aa=6.28318530718*(i+1)/n;
                var p=V(x+r0*Cos(a),y,z+r0*Sin(a));var q=V(x+r0*Cos(aa),y,z+r0*Sin(aa));
                var P=V(x+r1*Cos(a),y+h,z+r1*Sin(a));var Q=V(x+r1*Cos(aa),y+h,z+r1*Sin(aa));
                b.Face(ink,p,P,Q,q);b.Tri(cap,V(x,y+h,z),Q,P);b.Tri(ink,V(x,y,z),p,q);
            }
        }
        static void RoundSign(Batch b,Ink outer,Ink centre,float x,float y,float z,float r,float inner,int n=20)
        {
            for(int i=0;i<n;i++)
            {
                float a=6.2831853f*i/n,aa=6.2831853f*(i+1)/n;
                var p=V(x+r*Cos(a),y+r*Sin(a),z);var q=V(x+r*Cos(aa),y+r*Sin(aa),z);
                Vector3 P=V(x+inner*Cos(a),y+inner*Sin(a),z-.035f),Q=V(x+inner*Cos(aa),y+inner*Sin(aa),z-.035f);
                b.Face(outer,p,P,Q,q);b.Tri(centre,V(x,y,z-.045f),Q,P);
            }
        }
        static void Chevron(Batch b,Ink ink,float x,float y,float z,int d,float k)
        {
            Profile(b,ink,Ink.Navy,x,y,z,.06f,new[]{(-.9f*k*d,-.8f*k),(.0f,-.8f*k),(.9f*k*d,0),(0,.8f*k),(-.9f*k*d,.8f*k),(0,0)});
        }
        static void Panes(Batch b,float x,float y,float z,float w,float h,Ink frame,Ink glass,int divs=2,bool lit=false)
        {
            b.Box(frame,x,y,z,w+.18f,h+.18f,.18f);
            b.Box(lit?Ink.Sand:glass,x,y,z-.12f,w,h,.10f);
            for(int i=1;i<divs;i++)b.Box(frame,x-w*.5f+i*w/divs,y,z-.2f,.075f,h,.12f);
            b.Box(Ink.Shadow,x,y+h*.49f,z-.19f,w,.11f,.13f);
            if(lit)b.Box(Ink.White,x+w*.17f,y-h*.36f,z-.19f,w*.37f,h*.095f,.07f);
        }
        static void Sill(Batch b,float x,float y,float z,float w,Ink ink=Ink.Paper)
        {
            b.Box(Ink.Shadow,x,y-.05f,z,w+.26f,.13f,.46f);
            b.Box(ink,x,y+.05f,z-.04f,w+.35f,.14f,.52f);
        }
        static void Gable(Batch b,float x,float y,float z,float w,float h,float depth,Ink wall,Ink roof)
        {
            // Profile points are counter-clockwise.
            Profile(b,wall,wall,x,y,z,depth,new[]{(-w/2,0),(w/2,0),(w/2,h*.75f),(0,h),(-w/2,h*.75f)});
            Profile(b,roof,Ink.Shadow,x,y,z,depth+.38f,new[]{(-w*.54f,h*.72f),(0,h+.25f),(0,h+.45f),(-w*.54f,h*.79f)});
            Profile(b,roof,Ink.Shadow,x,y,z,depth+.38f,new[]{(0,h+.25f),(w*.54f,h*.72f),(w*.54f,h*.79f),(0,h+.45f)});
            b.Box(roof,x,y+h+.43f,z,.18f,.15f,depth+.44f);
        }
        static void ArchedWindow(Batch b,float x,float y,float z,float w,float h,Ink wall,Ink glass)
        {
            int k=7;var pts=new (float,float)[k+3];pts[0]=(-w/2,0);pts[1]=(w/2,0);
            for(int i=0;i<=k;i++){double a=Math.PI*i/k;pts[2+i]=(w/2*Cos(a),h-w/2+w/2*Sin(a));}
            Profile(b,wall,wall,x,y,z,.15f,pts);
            var ins=new (float,float)[pts.Length];
            for(int i=0;i<pts.Length;i++)ins[i]=(pts[i].Item1*.81f,pts[i].Item2*.86f+.12f);
            Profile(b,glass,glass,x,y,z-.10f,.08f,ins);
            b.Box(wall,x,y+h*.36f,z-.17f,w*.052f,h*.66f,.11f);
            b.Box(wall,x,y+h*.36f,z-.17f,w*.78f,.075f,.09f);
        }
        void BuildWorld(ExcursionCourse c,float y,float ey,float wy,float ex,float wx)
        {
            var bay=new Batch();ServiceAperture(bay,y);bay.Commit(door,paint,owned,true);
            var world=new Batch();DepartureTower(world,c,y,wy);District07Basin(world,c,wy);world.Commit(city,paint,owned);
            var E=new Batch();EasternAtelier(E,c,ex,ey);District07Quarter(E,c,42,128,wy-38,12,24,1);E.Commit(east,paint,owned,true);
            CatchRoof(eastRoof,ex,ey,Ink.Glass,true);
            var W=new Batch();Hillside(W,c);District07Pumpworks(W,c,wx,wy);
            District07Quarter(W,c,-214,-166,wy-38,8,22,2);W.Commit(west,paint,owned,true);
            CatchRoof(westRoof,wx,wy,Ink.Brick,false);
        }

        static void ServiceAperture(Batch b,float y)
        {
            // Real stock slabs remain the floor and ceiling. New port
            // frames and fittings are strictly behind or in front of Z=0.
            b.Box(Ink.Brick,0,y+2.68f,3.18f,12,5.36f,.42f);
            b.Box(Ink.Paper,0,y+.34f,2.88f,11.8f,.55f,.19f);
            for(int k=-2;k<=2;k++)
            {
                Panes(b,k*2.15f,y+2.73f,2.87f,1.55f,3.46f,Ink.Navy,Ink.Glass,2,k==1);
                Sill(b,k*2.15f,y+1.02f,2.77f,1.70f,Ink.Sand);
                b.Box(Ink.Brick,k*2.15f+.98f,y+2.7f,2.73f,.23f,4.55f,.22f);
            }
            for(int d=-1;d<=1;d+=2)
            {
                float x=d*5.92f;
                // Mechanical-yellow lifting frame spans the visible front
                // and rear corners, never the swept washer's footprint.
                foreach(float z in new[]{-2.85f,2.68f})
                {
                    b.Box(Ink.Navy,x,y+2.74f,z,.74f,5.42f,.58f);
                    b.Box(Ink.Sun,x,y+2.74f,z-.015f,.47f,5.14f,.63f);
                    b.Box(Ink.Shadow,x,y+.33f,z,.83f,.52f,.83f);
                    for(int i=0;i<3;i++)b.Box(Ink.White,x,y+1.06f+i*1.35f,z-.34f,.23f,.23f,.07f);
                }
                b.Box(Ink.Navy,x,y+5.44f,0,.68f,.24f,6.12f);
                b.Box(Ink.Ochre,x,y+.04f,0,.99f,.08f,5.35f);
                for(int i=0;i<5;i++)
                    b.Box(i%2==0?Ink.Navy:Ink.Sun,x,y+.085f,-2.16f+.84f*i,.85f,.02f,.36f);
                Chevron(b,Ink.Sun,d*4.06f,y+3.03f,2.55f,d,.52f);
                RoundSign(b,Ink.Navy,Ink.Sun,d*4.90f,y+4.09f,2.55f,.46f,.28f);
            }
        }
        static void DepartureTower(Batch b,ExcursionCourse c,float y,float wy)
        {
            // One ochre Art-Deco-style structure with an off-axis clock
            // turret, tall ribbons of glazing and dark terracotta piers.
            // Rear depth allows the existing interior cutaway to remain real.
            float top=y+34,bottom=wy-48,h=top-bottom;
            b.Box(Ink.Sand,0,(top+bottom)/2,7.2f,14.4f,h,6.7f);
            b.Box(Ink.Brick,-7.2f,(top+bottom)/2,8.35f,2.0f,h,8.2f);
            b.Box(Ink.Clay,7.05f,(top+bottom)/2,7.8f,1.7f,h,7.5f);
            b.Box(Ink.Shadow,0,(top+bottom)/2,3.92f,12.7f,h,.18f);
            // Big vertical carved strips and grouped two-storey portals,
            // not a generic grid of identical square windows.
            for(int j=-3;j<=3;j++)
            {
                float x=j*1.94f;
                b.Box(j%3==0?Ink.Brick:Ink.Sand,x+.80f,(top+bottom)/2,3.70f,.32f,h,.47f);
                for(int k=0;k<Math.Max(1,(int)(h/6));k++)
                {
                    float Y=top-3-k*6;
                    if(Y>y-0.5f&&Y<y+6.6f)continue;
                    float ht=k%4==0?3.05f:4.22f;
                    Panes(b,x,Y,3.54f,1.50f,ht,Ink.Navy,Ink.Glass,1,H(c.Tower.Seed,k,j)>.91f);
                    Sill(b,x,Y-ht*.5f-.06f,3.42f,1.52f,k%3==0?Ink.Ochre:Ink.Sand);
                }
            }
            for(int k=0;k<5;k++)b.BevelBox(k%2==0?Ink.Paper:Ink.Brick,0,top-.24f-k*.36f,7.1f,15.2f-k*.55f,.32f,7.2f-k*.24f,.09f);
            b.BevelBox(Ink.Brick,-3.6f,top+3.4f,9.3f,4.6f,7.0f,4.2f,.25f);
            b.BevelBox(Ink.Paper,-3.6f,top+6.92f,9.3f,5.2f,.53f,4.8f,.14f);
            RoundSign(b,Ink.Ochre,Ink.Navy,-3.6f,top+4.22f,6.99f,1.26f,1.02f);
            b.Box(Ink.White,-3.6f,top+4.59f,6.91f,.11f,.85f,.08f);
            b.Box(Ink.White,-3.96f,top+4.22f,6.91f,.80f,.11f,.08f);
            Drum(b,Ink.Shadow,Ink.Steel,4.8f,top,10.6f,.87f,.67f,3.2f,10);
            b.Box(Ink.Ochre,7.36f,y+2.9f,4.45f,.34f,4.45f,.33f);
        }

        // Continuous, sculpted ridgeline. At the two plane boundaries the
        // central strip is exact; only the natural continuous hillsides to
        // either side have curvature, ridges and patch colour variation.
        // A permanent excavated pumpworks forecourt. The recess follows the
        // actual receiving building footprint, not the current camera. The
        // original two collision planes and their dressed curbs are untouched.
        static float Forecourt(float x,float z)
        {
            float dx=Math.Abs(x-(float)ExcursionCourse.Left);
            return (1-Smooth(9f,31f,dx))*Smooth(2.10f,4.35f,-z);
        }
        static float CourtHeight(ExcursionCourse c,float x,float z)=>
            (float)c.WestRoof-27.5f+.72f*Sin((x+100)*.18f)+.53f*Cos((z+13)*.19f);
        static float TerrainY(ExcursionCourse c,float x,float z)
        {
            float end=(float)c.RampEnd,start=(float)ExcursionCourse.RampStart;
            float xx=Clamp(x,end,start),ridge=(float)c.RampY(xx);
            float valley=(float)c.WestRoof-29+3.2f*Sin((x+61)*.10)+1.4f*Cos(z*.12+x*.083);
            float width=31+5.5f*Sin(x*.071+1.3)+2.7f*Cos(x*.21)+(z>0?5:0);
            float edge=Math.Max(0,Math.Abs(z)-1.70f);
            float q=edge/width;
            float drop=1-(float)Math.Exp(-q*q*1.15);
            float undulation=(3.3f*Sin(x*.085+z*.15)+1.9f*Cos(x*.19-z*.10)+.48f*Sin(x*.41+z*.20))*Smooth(0,13,edge);
            float Y=Lerp(ridge-.12f,valley,drop)+undulation;
            // Broad, weathered folds and two drainage gullies break the
            // previous monotone plane. On the camera-facing side erosion
            // ONLY lowers the 06 profile; preserve its verified sightline.
            float fore=Smooth(4.0f,16.0f,-z);
            float erosion=1.1f+2.6f*(.5f+.5f*Sin(x*.102f+z*.19f+1.6f))+1.8f*(.5f+.5f*Cos(x*.19f-z*.11f));
            float bands=.65f*(.5f+.5f*Sin(x*.48f+z*.17f));
            Y-=fore*(erosion+bands)*(1-Forecourt(x,z))*.91f;
            // Water-eroded horizontal benches in the real fore-slope. These
            // are broad ledges cut DOWN from the old surface, not colour
            // bands or artificial stairs under the playable chute. Slowly
            // changing strata elevation avoids perfectly stacked horizons.
            float benchBase=(float)c.WestRoof-38f,step=5.75f;
            float warp=1.05f*Sin(x*.071f+z*.035f)+.52f*Cos(x*.12f-z*.09f);
            float level=(Y-benchBase+warp)/step,low=(float)Math.Floor(level),part=level-low;
            float shelf=benchBase-warp+step*(low+Smooth(.53f,.97f,part));
            float cut=Smooth(6.4f,13.2f,-z)*(1-Forecourt(x,z))*Smooth(3.0f,9.0f,Y-benchBase);
            Y=Lerp(Y,Math.Max(benchBase,Math.Min(Y,shelf)),cut*.86f);
            // Soft back shoulders and two irregular rounded hummocks rise
            // BEHIND the physical channel, with no possible forward-ray blockage.
            float rearGate=Smooth(4.1f,13.4f,z);
            float lobe1=(float)Math.Exp(-Math.Pow((x+69)/27,2)-Math.Pow((z-30)/18,2));
            float lobe2=(float)Math.Exp(-Math.Pow((x+30)/19,2)-Math.Pow((z-31)/14,2));
            float lobe3=(float)Math.Exp(-Math.Pow((x+114)/20,2)-Math.Pow((z-22)/16,2));
            Y+=rearGate*(8.0f*lobe1+6.6f*lobe2+5.0f*lobe3+1.35f*Sin(x*.31f+z*.18f));
            // The chute is cut along the FOREGROUND FACE of a larger
            // irregular green ridge, not the apex of a triangular wedge.
            // Two rounded back spurs rise above it to break the straight
            // physical profile visually; all of this is behind Z=3.3.
            float lengthGate=Smooth(end+3,end+23,x)*(1-Smooth(start-12,start-2,x));
            float spur=(8.0f+3.1f*Sin((x+44)*.12f)+2.4f*Cos((x+74)*.23f));
            float qBack=(z-12.6f)/10.7f;
            Y+=spur*(float)Math.Exp(-qBack*qBack)*Smooth(3.3f,9,z)*lengthGate;
            // Rounded, narrowing ends (not vertical rectangular caps).
            if(x<end)Y=Lerp(Y,valley,Smooth(0,22,end-x));
            if(x>start)Y=Lerp(Y,valley,Smooth(0,8,x-start));
            // No rock protrudes above the receiving slab at the bottom,
            // or through the initial launch's unobstructed corridor.
            if(x<end+3.0f&&Math.Abs(z)<4.0f)Y=Math.Min(Y,(float)c.WestRoof-.36f);
            if(x>start-.001f&&Math.Abs(z)<2.05f)Y=Math.Min(Y,(float)c.RampTop-.22f);
            // Lower the foreground into a believable service court and reveal
            // the waterworks' actual lower bays. A separate excavated footprint
            // under the receiving deck joins the forecourt without a phantom
            // grassy lid inside the building. At x >= RampEnd and |z| <= 2.10
            // retain the prior height exactly, including both dressed plane edges.
            float court=Forecourt(x,z),dx=Math.Abs(x-(float)ExcursionCourse.Left);
            float foundation=(1-Smooth(6.7f,9.3f,dx))*Smooth(.015f,1.2f,end-x)*(1-Smooth(3.2f,6.6f,Math.Abs(z)));
            float recess=Math.Max(court,foundation);
            Y=Lerp(Y,Math.Min(Y,CourtHeight(c,x,z)),recess);
            // The whole hill now meets the SAME valley datum continuously
            // at its far edge, rather than a vertical rectangular land slab.
            // Keep the entire physical central strip and its curbs exactly.
            float datum=(float)c.WestRoof-38f;
            float rim=Smooth(-166,-143,x)*(1-Smooth(-10,-4,x))*(1-Smooth(52,78,Math.Abs(z)));
            if(x>=end&&x<=start&&Math.Abs(z)<=2.10f)return Y;
            return Lerp(datum,Y,rim);
        }
        static Ink GroundInk(ExcursionCourse c,float x,float z,float steep)
        {
            float patch=Sin(x*.17+z*.13)+.6f*Cos(z*.23-x*.058)+.34f*Sin(x*.43+z*.39);
            if(Forecourt(x,z)>.76f)return steep>.76f?Ink.Rock:patch>.25f?Ink.Sand:Ink.Rock;
            if(steep>1.85f)return patch>.65f?Ink.Rock:patch<-.68f?Ink.Clay:Ink.Moss;
            if(steep>1.12f)return patch>.83f?Ink.Rock:patch>-.25f?Ink.Leaf:Ink.Moss;
            return patch>.50f?Ink.Turf:patch>-.62f?Ink.Leaf:Ink.Moss;
        }
        // A shared tessellated heightfield lets planted props and winding
        // trails sit on the exact surface they are rendered on (rather than
        // a different analytic approximation above/below large triangles).
        sealed class HillGrid
        {
            internal readonly float[] X,Z;
            internal readonly float[,] Y;
            internal HillGrid(ExcursionCourse c)
            {
                var xs=new List<float>();for(float x=-166;x<-4;x+=1.38f)xs.Add(x);
                xs.AddRange(new[]{(float)c.RampEnd,(float)ExcursionCourse.RampBend,(float)ExcursionCourse.RampStart,-4f,-110f,-106.5f,-100f,-95f,-91f,-82f});
                xs.Sort();var unique=new List<float>();foreach(float x in xs)if(unique.Count==0||x-unique[unique.Count-1]>.0001f)unique.Add(x);
                X=unique.ToArray();
                var zz=new List<float>();for(float z=-78;z<-36;z+=3.5f)zz.Add(z);
                for(float z=-36;z<=36;z+=1.50f)zz.Add(z);
                for(float z=39.5f;z<78;z+=3.5f)zz.Add(z);
                zz.AddRange(new[]{78f,-4.35f,-3.3f,-2.10f,-1.7f,1.7f,2.10f,3.3f,4.35f});zz.Sort();
                var zs=new List<float>();foreach(float z in zz)if(zs.Count==0||z-zs[zs.Count-1]>.0001f)zs.Add(z);
                Z=zs.ToArray();Y=new float[X.Length,Z.Length];
                for(int i=0;i<X.Length;i++)for(int j=0;j<Z.Length;j++)Y[i,j]=TerrainY(c,X[i],Z[j]);
            }
            static int Cell(float[] v,float x)
            {int i=Array.BinarySearch(v,x);return i>=0?Math.Min(i,v.Length-2):Math.Max(0,Math.Min(~i-1,v.Length-2));}
            internal float At(float x,float z)
            {
                int i=Cell(X,x),j=Cell(Z,z);
                float u=Clamp((x-X[i])/(X[i+1]-X[i]),0,1),v=Clamp((z-Z[j])/(Z[j+1]-Z[j]),0,1);
                float p=Y[i,j],q=Y[i+1,j],r=Y[i+1,j+1],s=Y[i,j+1];
                if((i+j)%2==0)return v>=u?p+(s-p)*v+(r-s)*u:p+(q-p)*u+(r-q)*v;
                return u+v<=1?p+(q-p)*u+(s-p)*v:r+(q-r)*(1-v)+(s-r)*(1-u);
            }
            internal float Steep(float x,float z)=>Math.Max(Math.Abs(At(x+.65f,z)-At(x-.65f,z))/1.3f,Math.Abs(At(x,z+.65f)-At(x,z-.65f))/1.3f);
        }
        void Hillside(Batch b,ExcursionCourse c)
        {
            float end=(float)c.RampEnd,start=(float)ExcursionCourse.RampStart,bend=(float)ExcursionCourse.RampBend;
            var grid=new HillGrid(c);var xs=grid.X;var zs=grid.Z;
            CommitGround07(grid,c);
            // Exposed masonry foundation sides and rear: the front opens
            // onto the real lower paved courtyard. Leave the chute corridor
            // completely open; no wall touches the physical route or cabin.
            float bed=(float)c.WestRoof-31.0f;
            foreach(float wallX in new[]{-106.5f,-91f})
                for(int j=0;j<zs.Length-1;j++)
                {
                    float z0=zs[j],z1=zs[j+1];
                    if(z0<-4.3501f||z1>3.3001f||(z0<2.10f&&z1>-2.10f))continue;
                    float h0=grid.At(wallX,z0),h1=grid.At(wallX,z1);
                    if(wallX<-100)b.Face(Ink.Brick,V(wallX,h0,z0),V(wallX,h1,z1),V(wallX,bed,z1),V(wallX,bed,z0));
                    else b.Face(Ink.Clay,V(wallX,h1,z1),V(wallX,h0,z0),V(wallX,bed,z0),V(wallX,bed,z1));
                }
            for(int i=0;i<xs.Length-1;i++)
            {
                float a=xs[i],d=xs[i+1];const float rear=3.3f;
                if(a<-106.5001f||d>-90.9999f)continue;
                b.Face(Ink.Brick,V(a,grid.At(a,rear),rear),V(d,grid.At(d,rear),rear),V(d,bed,rear),V(a,bed,rear));
            }
            // The broad organic hill meets the real basin floor on ALL
            // sides; no floating rectangular land tiles in the wide view.
            float foundation=(float)c.WestRoof-38f;
            for(int i=0;i<xs.Length-1;i++)
                foreach(int j in new[]{0,zs.Length-1})
                {
                    Vector3 p=V(xs[i],grid.Y[i,j],zs[j]),q=V(xs[i+1],grid.Y[i+1,j],zs[j]);
                    if(Math.Abs(p.y-foundation)+Math.Abs(q.y-foundation)<.02f)continue;
                    if(j==0)b.Face(Ink.Moss,p,q,V(q.x,foundation,q.z),V(p.x,foundation,p.z));
                    else b.Face(Ink.Moss,q,p,V(p.x,foundation,p.z),V(q.x,foundation,q.z));
                }
            for(int j=0;j<zs.Length-1;j++)
                foreach(int i in new[]{0,xs.Length-1})
                {
                    Vector3 p=V(xs[i],grid.Y[i,j],zs[j]),q=V(xs[i],grid.Y[i,j+1],zs[j+1]);
                    if(Math.Abs(p.y-foundation)+Math.Abs(q.y-foundation)<.02f)continue;
                    if(i==0)b.Face(Ink.Moss,q,p,V(p.x,foundation,p.z),V(q.x,foundation,q.z));
                    else b.Face(Ink.Moss,p,q,V(q.x,foundation,q.z),V(p.x,foundation,p.z));
                }
            // A narrow weathered stone / maintenance channel, bounded by
            // the exact two collision planes, is the ONLY physical route.
            float top=(float)c.RampTop,joint=(float)c.RampJoint,last=(float)c.WestRoof;
            b.Layer(Ink.Rock,Ink.Umber,start,top,bend,joint,-1.78f,1.78f,.28f);
            b.Layer(Ink.Rock,Ink.Umber,bend,joint,end,last,-1.78f,1.78f,.28f);
            b.Layer(Ink.Sand,Ink.Clay,start,top-.025f,bend,joint-.025f,-2.10f,-1.77f,.18f);
            b.Layer(Ink.Sand,Ink.Clay,bend,joint-.025f,end,last-.025f,-2.10f,-1.77f,.18f);
            b.Layer(Ink.Sand,Ink.Clay,start,top-.025f,bend,joint-.025f,1.77f,2.10f,.18f);
            b.Layer(Ink.Sand,Ink.Clay,bend,joint-.025f,end,last-.025f,1.77f,2.10f,.18f);
            // Sparse striped waymarks on the outside curb, engraved seams
            // and retaining posts. Never put a blocking object in the strip.
            for(int i=0;i<16;i++)
            {
                float x=Lerp(start-1,end+2,(i+.2f)/16),y=(float)c.RampY(x);
                b.Box(i%4==0?Ink.Sun:Ink.Steel,x,y+.23f,-2.31f,.20f,.59f,.18f);
                if(i%4==0)
                {
                    b.Box(Ink.Navy,x,y+.63f,-2.31f,.48f,.44f,.14f);
                    Chevron(b,Ink.Sun,x,y+.63f,-2.40f,-1,.21f);
                }
            }
            // A winding, fairly graded contour trail. Derive its depth
            // from real rendered terrain and tessellate both edges densely.
            var trail=new List<(float x,float z)>();
            float foot=(float)c.WestRoof-22,crest=grid.At(-21,-10);
            for(int j=0;j<=104;j++)
            {
                float t=j/104f,x=Lerp(-21,-128,t),height=Lerp(crest,foot,t)+.7f*Sin(t*8.6);
                float lo=-63,hi=-5.4f;
                for(int n=0;n<16;n++){float mid=(lo+hi)*.5f;if(grid.At(x,mid)<height)lo=mid;else hi=mid;}
                float z=(lo+hi)*.5f-.50f*Sin(t*19);
                // The old contour path now descends to the excavated stone
                // court, then becomes its curved access lane, continuously.
                float footGate=(1-Smooth(-111,-89,x));
                z=Lerp(z,-13.6f+1.35f*Sin((x+104)*.15f),footGate);
                trail.Add((x,z));
                if(j==0)continue;
                var (px,pz)=trail[j-1];const float half=.85f;
                // A real, narrow level footway across each side section.
                // Sample its high side so the tread is not buried inside an
                // incline; a lower rubble-masonry face visibly supports it.
                float Tread(float xx,float zz)
                {
                    float hi=float.MinValue;
                    for(int i=-2;i<=2;i++)hi=Math.Max(hi,grid.At(xx,zz+i*half*.5f));
                    return hi+.085f;
                }
                float py=Tread(px,pz),pathY=Tread(x,z),g0=grid.At(px,pz-half)-.035f,g1=grid.At(x,z-half)-.035f;
                b.Face(Ink.Sand,V(px,py,pz-half),V(px,py,pz+half),V(x,pathY,z+half),V(x,pathY,z-half));
                // Stone footing and darker coursing along the downhill edge;
                // discrete segment lengths follow the true winding contour.
                float m0=Lerp(g0,py,.49f),m1=Lerp(g1,pathY,.49f);
                b.Face(j%4==0?Ink.Rock:Ink.Clay,V(px,g0,pz-half),V(px,m0,pz-half),V(x,m1,z-half),V(x,g1,z-half));
                b.Face(j%3==0?Ink.Sand:Ink.Rock,V(px,m0,pz-half),V(px,py-.08f,pz-half),V(x,pathY-.08f,z-half),V(x,m1,z-half));
                b.Face(Ink.Paper,V(px,py-.08f,pz-half),V(px,py+.035f,pz-half),V(x,pathY+.035f,z-half),V(x,pathY-.08f,z-half));
                b.Face(Ink.Rock,V(px,py,pz+half),V(px,py+.12f,pz+half),V(x,pathY+.12f,z+half),V(x,pathY,z+half));
                if(j%23==0)b.Box(Ink.Shadow,x,pathY+.21f,z-half+.1f,.12f,.36f,.15f);
            }
            Vegetation07(b,c,grid,trail);
            PumpworksCourt(b,c,grid);
            // Connected road at the actual new valley datum is provided by
            // the district module after the same grid is constructed.
            District07CourtLink(b,c,grid);
            // Two isolated little outbuildings on stable outside slopes.
            float xx=-27,zz=7.6f,yy=grid.At(xx,zz);
            HillCabin(b,grid,xx,zz,3.7f,2.8f,4.1f,Ink.Paper,Ink.Brick,5);
            xx=-122;zz=-24;yy=grid.At(xx,zz);
            HillCabin(b,grid,xx,zz,3.1f,2.5f,3.3f,Ink.Sand,Ink.Clay,7);
            // A tiny illustrated stone well is a recognizable metre cue.
            xx=-35;zz=5.1f;yy=grid.At(xx,zz);
            Drum(b,Ink.Sand,Ink.Rock,xx,yy-.25f,zz,.78f,.76f,.85f,10);
            Drum(b,Ink.Navy,Ink.SkyMint,xx,yy+.58f,zz,.53f,.53f,.025f,10);
            b.Box(Ink.Umber,xx,yy+1.42f,zz,.08f,1.80f,1.8f);
            b.Box(Ink.Umber,xx-.64f,yy+1.43f,zz,.11f,1.85f,.11f);
            b.Box(Ink.Umber,xx+.64f,yy+1.43f,zz,.11f,1.85f,.11f);
        }
        static void PumpworksCourt(Batch b,ExcursionCourse c,HillGrid grid)
        {
            // A paved inspection apron and narrow masonry-bound switchback
            // sit on the exact new mesh, far below the playable roof. No
            // opaque front rail, tall props, or another collision surface.
            float x0=(float)ExcursionCourse.Left-8.8f,x1=(float)ExcursionCourse.Left+8.8f;
            const float z0=-22.5f,z1=-7.6f;
            for(int i=0;i<11;i++)for(int j=0;j<9;j++)
            {
                float a=Lerp(x0,x1,i/11f)+.02f,d=Lerp(x0,x1,(i+1)/11f)-.02f;
                float k=Lerp(z0,z1,j/9f)+.02f,l=Lerp(z0,z1,(j+1)/9f)-.02f;
                float lift=.055f;
                b.Face((i+j)%5==0?Ink.Rock:(j%3==0?Ink.Sand:Ink.Paper),V(a,grid.At(a,k)+lift,k),V(a,grid.At(a,l)+lift,l),V(d,grid.At(d,l)+lift,l),V(d,grid.At(d,k)+lift,k));
            }
            // Flanking low stone cheeks and steps emphasize that this is a
            // lower industrial yard cut into terrain, not a vanished hill.
            for(int side=-1;side<=1;side+=2)
            {
                float x=(float)ExcursionCourse.Left+side*9.45f;
                for(int j=0;j<9;j++)
                {
                    float z=z0+1.48f*j,y=grid.At(x,z);
                    b.Box(Ink.Brick,x,y+.31f,z,.48f,.64f,1.44f);
                    b.Box(Ink.Sand,x,y+.67f,z,.61f,.14f,1.44f);
                }
            }
            // Three low tread lines along the side service approach.
            float xx=x1+1.62f;
            for(int i=0;i<8;i++)
            {
                float z=-17.4f+i*1.14f,y=grid.At(xx,z);
                b.Box(Ink.Shadow,xx,y+.075f,z,1.36f,.15f,.23f);
            }
        }
        static void HillCabin(Batch b,HillGrid grid,float x,float z,float w,float h,float depth,Ink wall,Ink roof,int variant)
        {
            float lo=float.MaxValue,hi=float.MinValue;
            foreach(float dx in new[]{-w*.56f,w*.56f})foreach(float dz in new[]{-depth*.56f,depth*.56f})
            {float y=grid.At(x+dx,z+dz);lo=Math.Min(lo,y);hi=Math.Max(hi,y);}
            float baseY=hi+.11f,height=baseY-lo+.30f;
            b.Box(Ink.Rock,x,baseY-height*.5f,z,w+.59f,height,depth+.60f);
            Cabin(b,x,baseY,z,w,h,depth,wall,roof,variant);
        }
        static void Stone(Batch b,float x,float y,float z,float s,int seed)
        {
            b.Crown(seed%3==0?Ink.Clay:Ink.Rock,x,y+.30f*s,z,1.2f*s,.65f*s,.81f*s);
            b.Crown(Ink.Sand,x+.66f*s,y+.18f*s,z+.37f*s,.46f*s,.31f*s,.58f*s);
        }
        static void Shrub(Batch b,float x,float y,float z,float s,int seed)
        {
            b.Crown(Ink.Moss,x,y+.38f*s,z,.94f*s,.50f*s,.75f*s);
            b.Crown(seed%4==0?Ink.Birch:Ink.Leaf,x-.36f*s,y+.59f*s,z+.31f*s,.63f*s,.54f*s,.61f*s);
            b.Crown(Ink.Leaf,x+.38f*s,y+.43f*s,z-.34f*s,.54f*s,.43f*s,.53f*s);
        }
        static void Woodland(Batch b,float x,float y,float z,float s,int seed)
        {
            float h=(2.9f+(seed%7)*.34f)*s;
            Drum(b,seed%5==0?Ink.Sand:Ink.Umber,Ink.Umber,x,y-.15f,z,.16f*s,.075f*s,h*.78f,6);
            if(seed%3==0)
            {
                for(int j=0;j<3;j++)
                    Drum(b,j==0?Ink.DarkPine:j==1?Ink.Moss:Ink.Leaf,Ink.Leaf,x,y+h*(.27f+j*.19f),z,
                        h*(.23f-j*.047f),.035f,h*(.46f-j*.055f),8);
            }
            else
            {
                b.Crown(Ink.Moss,x,y+h*.71f,z,h*.29f,h*.34f,h*.25f);
                b.Crown(seed%4==0?Ink.Birch:Ink.Leaf,x+h*.10f,y+h*.88f,z,h*.23f,h*.31f,h*.24f);
                b.Crown(Ink.Leaf,x-h*.17f,y+h*.78f,z+.34f*s,h*.18f,h*.24f,h*.18f);
            }
        }
        static void Cabin(Batch b,float x,float y,float z,float w,float h,float depth,Ink wall,Ink roof,int variant)
        {
            b.Box(Ink.Umber,x,y-.36f,z,w+.42f,1.55f,depth+.40f);
            Gable(b,x,y+.09f,z,w,h,depth,wall,roof);
            float facade=z-depth*.5f-.02f;
            Panes(b,x-w*.25f,y+h*.43f,facade,w*.24f,h*.35f,Ink.Navy,Ink.Glass,2,variant%4==0);
            Panes(b,x+w*.25f,y+h*.43f,facade,w*.24f,h*.35f,Ink.Navy,Ink.Glass,2,false);
            b.Box(Ink.Umber,x,y+h*.28f,facade-.07f,w*.17f,h*.52f,.20f);
            b.Box(Ink.Shadow,x+w*.31f,y+h*.86f,z+.19f,.42f,h*.43f,.50f);
        }

        static void EasternAtelier(Batch b,ExcursionCourse c,float x,float roof)
        {
            // Sculptural petrol-glass atelier, tiered asymmetrical crown and
            // exposed dark lift tower. Roof underside at the real slab.
            float h=92;
            b.BevelBox(Ink.Glass,x,roof-h/2,7.0f,13.8f,h,7.7f,.28f);
            b.Box(Ink.Navy,x,roof-h/2,3.09f,13.8f,h,.22f);
            b.BevelBox(Ink.Brick,x+7.82f,roof-41,7.7f,3.65f,82,8.9f,.22f);
            b.Box(Ink.Ochre,x+9.74f,roof-42,7.0f,.42f,85,9.4f);
            b.Box(Ink.Paper,x-6.55f,roof-34,6.3f,.62f,69,7.8f);
            for(int k=0;k<15;k++)
            {
                float y=roof-3-k*6;
                for(int j=0;j<5;j++)
                    Panes(b,x-5.3f+2.65f*j,y,2.96f,2.43f,4.45f,Ink.Navy,(k+j)%5==0?Ink.SkyMint:Ink.Glass,1,k%7==3&&j==2);
                b.Box(Ink.Steel,x,y-2.32f,2.86f,13.9f,.24f,.45f);
                if(k%3==0)
                {
                    b.Box(Ink.Paper,x-2.02f,y-2.05f,2.70f,9.9f,.45f,.72f);
                    b.Box(Ink.Ochre,x+8.0f,y,3.10f,2.8f,.31f,.38f);
                }
                b.Box(Ink.Sand,x+7.9f,y-.40f,3.12f,.62f,3.2f,.13f);
            }
            // Rear stepped atelier volumes above the real open landing
            // roof. All fins, planters and skylights remain outside Z +/-2.
            b.Box(Ink.Paper,x+2.25f,roof+1.08f,7.95f,8.4f,2.2f,5.7f);
            b.BevelBox(Ink.Shadow,x+2.25f,roof+2.27f,7.95f,9.0f,.27f,6.1f,.075f);
            for(int j=0;j<3;j++)
            {
                float xx=x-.7f+2.65f*j;
                Profile(b,Ink.SkyMint,Ink.Navy,xx,roof+2.43f,8.01f,4.6f,new[]{(-1.35f,0),(1.35f,0),(1.35f,.56f),(-1.35f,1.48f)});
                b.Box(Ink.Paper,xx,roof+2.52f,5.65f,2.55f,.18f,.15f);
            }
            b.Box(Ink.Brick,x+7.82f,roof+1.85f,7.7f,3.65f,3.75f,8.9f);
            b.Box(Ink.Sun,x+7.82f,roof+3.8f,7.7f,4.1f,.32f,9.35f);
            // A large washer-port emblem distinguishes this building in the
            // vista. It is exterior lettering/icon geometry, not a billboard.
            RoundSign(b,Ink.Sun,Ink.Navy,x+7.86f,roof-2.9f,3.11f,1.27f,.84f);
            RoundSign(b,Ink.Paper,Ink.Glass,x+7.86f,roof-2.9f,3.02f,.68f,.38f);
            for(int i=0;i<3;i++)b.Box(Ink.White,x+7.86f,roof-5.1f-i*.39f,3.04f,2.0f-i*.36f,.19f,.10f);
            Drum(b,Ink.Steel,Ink.Navy,x-4.1f,roof,8.6f,.54f,.43f,3.4f,10);
            b.Box(Ink.Moss,x-3.5f,roof+.20f,5.3f,2.8f,.40f,1.4f);
            Shrub(b,x-3.5f,roof+.37f,5.3f,.65f,4);
        }
        static void WesternPumpworks(Batch b,ExcursionCourse c,float x,float roof)
        {
            // Short brick waterworks with tall arched openings, plaster
            // cornices and copper-green boiler house; not an office grid.
            float h=74;
            b.Box(Ink.Brick,x,roof-h*.5f,7.3f,12.5f,h,7.6f);
            b.Box(Ink.Clay,x-6.7f,roof-35,7.3f,1.3f,70,7.6f);
            b.Box(Ink.Ochre,x+6.7f,roof-35,7.3f,1.15f,70,7.6f);
            for(int k=0;k<12;k++)
            {
                float y=roof-5.2f-k*6;
                for(int j=-1;j<=1;j++)
                {
                    ArchedWindow(b,x+j*3.65f,y,3.48f,2.74f,4.24f,Ink.Sand,k%4==1?Ink.SkyMint:Ink.Navy);
                    Sill(b,x+j*3.65f,y-.07f,3.31f,2.7f,Ink.Clay);
                }
                b.Box(k%3==0?Ink.Paper:Ink.Clay,x,y+4.52f,3.20f,12.98f,.30f,.64f);
                if(k%2==0)
                    for(int j=0;j<6;j++)b.Box(Ink.Brick,x-5.4f+j*1.9f,y-0.30f,3.17f,1.55f,.16f,.12f);
            }
            // Rear machine hall and chimney stand well behind the final
            // segment. The central roof deck matches the physical endpoint.
            Gable(b,x-3.5f,roof-.08f,8.6f,5.9f,4.6f,3.5f,Ink.Brick,Ink.Moss);
            Gable(b,x+2.2f,roof-.08f,9.3f,4.6f,3.5f,4.8f,Ink.Clay,Ink.DarkPine);
            Drum(b,Ink.Brick,Ink.Umber,x+6.35f,roof-4,9.2f,1.15f,.78f,15,12);
            for(int j=0;j<3;j++)Drum(b,Ink.Sand,Ink.Clay,x+6.35f,roof+5.3f+j*1.62f,9.2f,.96f,.96f,.19f,12);
            Drum(b,Ink.Navy,Ink.Shadow,x+6.35f,roof+10.98f,9.2f,1.10f,1.10f,.38f,12);
            RoundSign(b,Ink.Paper,Ink.Navy,x,roof-2.28f,3.09f,1.42f,1.14f);
            // Waterwheel motif: eight spokes, a rust centre hub.
            for(int i=0;i<8;i++)
            {
                float a=i*MathF.PI/4;float xx=x+.80f*Cos(a),yy=roof-2.28f+.80f*Sin(a);
                Profile(b,Ink.Ochre,Ink.Navy,xx,yy,2.98f,.07f,new[]{(-.11f,-.11f),(.11f,-.11f),(.11f,.11f),(-.11f,.11f)});
            }
            RoundSign(b,Ink.Brick,Ink.Sun,x,roof-2.28f,2.94f,.38f,.19f);
        }
        void CatchRoof(Transform root,float x,float y,Ink colour,bool eastward)
        {
            var b=new Batch();b.Box(Ink.Paper,x,y-.23f,0,12.0f,.46f,5.8f);
            b.Box(colour,x,y-.026f,0,10.9f,.048f,4.55f);
            // Graphic painted receiving target and scale. The markings have
            // effectively zero height, and no prop crosses the incoming body.
            for(int k=-2;k<=2;k++)
            {
                b.Box(Ink.White,x+2.4f*k,y-.005f,-2.37f,1.63f,.011f,.24f);
                b.Box(Ink.Sun,x+2.4f*k,y-.005f,2.37f,1.63f,.011f,.24f);
            }
            for(int j=0;j<8;j++)
            {
                float xx=x-4.65f+j*1.31f;
                b.Box(j%2==0?Ink.Sun:Ink.Navy,xx,y-.006f,eastward?-1.98f:1.98f,.92f,.01f,.31f);
            }
            b.Box(Ink.Navy,x,y-.23f,-2.96f,12.0f,.27f,.06f);
            b.Box(Ink.Ochre,x,y-.10f,-2.99f,12.0f,.10f,.06f);
            b.Commit(root,paint,owned,true);
        }

        // The street scene has three different city scales. The hill is not
        // placed in front of giant identical offices anymore: smaller houses
        // in valleys, landmarks halfway back, slender distant silhouettes.
        static void Quarter(Batch b,ExcursionCourse c,float x0,float x1,float baseY,float zNear,float zFar,int district)
        {
            uint seed=c.Tower.Seed;float street=(zNear+zFar)*.5f;
            float foundation=district==3?1.12f:8.60f;
            b.Box(Ink.Clay,(x0+x1)*.5f,baseY-foundation*.5f,street,(x1-x0)+2,foundation,zFar-zNear+12);
            b.Box(Ink.Coal,(x0+x1)*.5f,baseY-.045f,street,x1-x0,.12f,4.8f);
            b.Box(Ink.Paper,(x0+x1)*.5f,baseY+.02f,street-2.75f,x1-x0,.15f,1.1f);
            b.Box(Ink.Sand,(x0+x1)*.5f,baseY+.02f,street+2.75f,x1-x0,.15f,1.1f);
            int k=0;
            for(float x=x0+3.8f;x<x1-3.8f;x+=6.8f+H(seed,k,91)*2.1f,k++)
            {
                float w=4.4f+H(seed,k,district*31)*2.15f,z=street+6.8f+H(seed,k,24)*1.8f,h=4.6f+H(seed,k,13)*6.8f;
                Ink wall=k%5==0?Ink.Ochre:k%5==1?Ink.Blush:k%5==2?Ink.Paper:k%5==3?Ink.SkyMint:Ink.Sand;
                Ink roof=k%3==0?Ink.Brick:k%3==1?Ink.Navy:Ink.Clay;
                Cabin(b,x,baseY+.12f,z,w,h,5.1f,wall,roof,k);
                if(h>7.5f)
                {
                    Panes(b,x-w*.24f,baseY+h*.63f,z-2.61f,w*.26f,1.25f,Ink.Clay,Ink.Glass,1,false);
                    Panes(b,x+w*.24f,baseY+h*.63f,z-2.61f,w*.26f,1.25f,Ink.Clay,Ink.Glass,1,k%3==0);
                }
                if(k%3==0)Woodland(b,x-w*.50f,baseY,street-3.1f,.66f,k+13);
                if(k%2==0)StreetLamp(b,x+w*.36f,baseY,street+2.73f);
                if(k%4==0)Car(b,x,baseY,street-1.03f,k%8==0?Ink.Brick:Ink.SkyMint);
            }
            for(float x=x0+2.2f;x<x1;x+=8.2f)b.Box(Ink.Sun,x,baseY+.025f,street,2.7f,.018f,.10f);
        }
        static void StreetLamp(Batch b,float x,float y,float z)
        {
            Drum(b,Ink.Navy,Ink.Shadow,x,y,z,.075f,.042f,2.60f,6);
            b.Box(Ink.Shadow,x+.23f,y+2.51f,z,.55f,.12f,.14f);
            b.Box(Ink.Sun,x+.48f,y+2.43f,z,.21f,.14f,.22f);
        }
        static void Car(Batch b,float x,float y,float z,Ink body)
        {
            b.Box(Ink.Navy,x,y+.29f,z,2.45f,.32f,1.13f);
            b.Box(body,x,y+.58f,z,2.67f,.46f,1.08f);
            Profile(b,body,Ink.Glass,x-.12f,y+.77f,z,.94f,new[]{(-.79f,0),(.71f,0),(.38f,.48f),(-.43f,.48f)});
            b.Box(Ink.Glass,x-.16f,y+1.0f,z-.48f,.58f,.33f,.06f);
            foreach(float dx in new[]{-.88f,.88f})
                foreach(float dz in new[]{-.56f,.56f})b.Box(Ink.Navy,x+dx,y+.23f,z+dz,.47f,.44f,.19f);
        }
        static void DistantBasin(Batch b,ExcursionCourse c,float wy)
        {
            float ground=wy-36;
            // A continuous distant basin floor and layered mountain
            // silhouettes whose material colours shift toward the same sky.
            b.Box(Ink.SeaFog,0,ground-1,55,460,2.0f,282);
            for(int layer=0;layer<3;layer++)
            {
                float z=87+layer*32;
                Ink ink=layer==0?Ink.SeaFog:layer==1?Ink.Lavender:Ink.BlueMist;
                for(int j=0;j<32;j++)
                {
                    float ax=-252+j*16,bx=ax+16;
                    float y1=ground+30+14*Sin(ax*.031+layer*.8f)+5*Sin(ax*.11+layer*2),
                        y2=ground+30+14*Sin(bx*.031+layer*.8f)+5*Sin(bx*.11+layer*2);
                    b.Face(ink,V(ax,ground-1,z),V(ax,y1+4*layer,z),V(bx,y2+4*layer,z),V(bx,ground-1,z));
                }
            }
            // Mid city: broad low apartment blocks, terracotta towers,
            // distant civic forms and restrained modern towers. Varied
            // front planes, silhouette, windows and varying setback.
            uint seed=c.Tower.Seed;
            for(int row=0;row<2;row++)
            {
                float z=39+row*24;int k=0;
                for(float x=-180+row*7;x<185;x+=15.5f+H(seed,k,90+row)*10.0f,k++)
                {
                    float w=9+H(seed,k,51+row)*7,h=24+H(seed,k,25+row)*48,deep=8+H(seed,k,21+row)*7;
                    // Explicit silhouettes; distant palette uses fewer
                    // separate trim faces to keep panorama geometry cheap.
                    Ink body=row==1?Ink.BlueMist:k%4==0?Ink.Sand:k%4==1?Ink.SeaFog:k%4==2?Ink.SkyMint:Ink.Lavender;
                    Ink glass=row==1?Ink.SeaFog:Ink.Steel;
                    if(k%5==0)h*=1.24f;
                    float roof=ground+h,zz=z+H(seed,k,41+row)*5;
                    if(k%5==1)
                    {
                        h*=.66f;roof=ground+h;
                        b.Box(body,x,ground+h/2,zz,w*1.48f,h,deep);
                        b.Box(Ink.Paper,x,roof+.30f,zz,w*1.53f,.6f,deep+.6f);
                        for(int j=0;j<(int)(h/4.0f);j++)
                        {
                            float y=roof-2.1f-j*4.0f;
                            b.Box(glass,x,y,zz-deep/2-.06f,w*1.28f,1.61f,.11f);
                            for(int l=-2;l<=2;l++)b.Box(body,x+l*w*.25f,y,zz-deep/2-.14f,.28f,1.73f,.15f);
                            if(j%2==0)b.Box(Ink.Sand,x-w*.25f,y-1.0f,zz-deep/2-.30f,w*.57f,.20f,.56f);
                        }
                    }
                    else if(k%5==2)
                    {
                        b.Box(body,x,ground+h*.38f,zz,w*1.1f,h*.76f,deep);
                        b.Box(body,x-w*.14f,ground+h*.86f,zz+.8f,w*.70f,h*.28f,deep*.78f);
                        b.Box(Ink.Sand,x-w*.14f,roof+.26f,zz+.8f,w*.76f,.52f,deep*.85f);
                        for(int i=0;i<4;i++)b.Box(glass,x-w*.41f+i*w*.27f,ground+h*.39f,zz-deep/2-.08f,w*.16f,h*.66f,.14f);
                        b.Box(Ink.Steel,x-w*.14f,roof+2.9f,zz+.8f,.20f,5.8f,.20f);
                    }
                    else if(k%5==3)
                    {
                        Gable(b,x,ground,zz,w,h*.75f,deep,body,Ink.Clay);
                        float low=h*.52f;
                        for(int j=0;j<(int)(low/5);j++)for(int l=-1;l<=1;l++)
                            Panes(b,x+l*w*.27f,ground+3.0f+j*5.0f,zz-deep/2-.03f,w*.17f,2.8f,Ink.Sand,glass,1,false);
                    }
                    else
                    {
                        b.Box(body,x,ground+h/2,zz,w,h,deep);
                        int floors=(int)(h/5.5f);
                        for(int j=0;j<floors;j++)
                        {
                            float y=roof-2.75f-j*5.5f;
                            b.Box(glass,x+(k%2==0?0:w*.10f),y,zz-deep/2-.06f,w*.79f,3.3f,.12f);
                            for(int l=-1;l<=1;l++)b.Box(body,x+l*w*.25f,y,zz-deep/2-.13f,.26f,3.4f,.12f);
                            if(j%3==0)b.Box(Ink.Paper,x,y-1.75f,zz-deep/2-.14f,w+.3f,.16f,.31f);
                        }
                        b.Box(body,x+w*.17f,roof+.78f,zz+.8f,w*.52f,1.56f,deep*.68f);
                    }
                }
            }
            Quarter(b,c,-125,121,ground+.12f,24,36,3);
            // Civic clock tower and little domed tank at the far transit
            // boulevard, designed as silhouette landmarks.
            float X=25,Z=49,Y=ground;
            b.Box(Ink.Sand,X,Y+18,Z,7.6f,36,7.0f);
            for(int i=0;i<4;i++)b.Box(Ink.Shadow,X,Y+4+i*6,Z-3.58f,3.6f,3.8f,.14f);
            b.Box(Ink.Paper,X,Y+36,Z,8.35f,.55f,7.6f);
            RoundSign(b,Ink.Navy,Ink.Paper,X,Y+32,Z-3.73f,2.4f,2.05f);
            b.Box(Ink.Shadow,X,Y+32.88f,Z-3.80f,.18f,1.8f,.10f);
            b.Box(Ink.Shadow,X-.65f,Y+32,Z-3.80f,1.40f,.17f,.10f);
            Drum(b,Ink.Moss,Ink.Ochre,X,Y+36,Z,4.4f,.26f,5.8f,8);
            Drum(b,Ink.Steel,Ink.Ochre,X,Y+42,Z,.24f,.10f,3.7f,8);
            X=-32;Z=42;for(int d=-1;d<=1;d+=2)for(int e=-1;e<=1;e+=2)
                Drum(b,Ink.Steel,Ink.Navy,X+d*1.65f,Y,Z+e*1.65f,.26f,.19f,13,6);
            Drum(b,Ink.Glass,Ink.Navy,X,Y+13,Z,4.1f,3.9f,3.9f,14);
            Drum(b,Ink.Paper,Ink.Sand,X,Y+16.9f,Z,4.1f,0.2f,1.9f,14);
            // Cloud silhouettes at far depth. Actual meshes, not a screen
            // plate; keep in muted cream so they don't compete with the action.
            for(int i=0;i<6;i++)
            {
                float x=-175+i*68,y=wy+63+7*Sin(i*1.78),z=147+5*Cos(i);
                b.Crown(Ink.White,x,y,z,13,2.9f,3.7f);
                b.Crown(Ink.White,x+10,y+.4f,z+1,8.1f,2.5f,3.2f);
            }
        }
    }
}

using System;

namespace DropIt
{
    internal sealed partial class DeepLandmarkMesh
    {
        // All of this sculpted relief has an open front facing -Z. It is behind the
        // washing-machine sweep, not an additional collision surface. The three
        // small geological supports are separately removable meshes.
        private const float DLpi = (float)Math.PI;
        private static float DLSin(float x) => (float)Math.Sin(x);
        private static float DLCos(float x) => (float)Math.Cos(x);
        private static float DLExp(float x) => (float)Math.Exp(x);
        private static V3 DLxy(float x, float y, float z = 1.67f) => new V3(x,y,z);
        private static V3 DLpolar(float cx,float cy,float rx,float ry,float theta,float z)
            => DLxy(cx + rx*DLCos(theta),cy + ry*DLSin(theta),z);
        private static float DLdot(V3 a,V3 b) => a.x*b.x+a.y*b.y+a.z*b.z;
        private static V3 DLcross(V3 a,V3 b) => DLxy(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        private static V3 DLcentroid(V3[] a)
        {
            V3 c=DLxy(0,0,0);
            foreach(var p in a) c=c+p;
            return c*(1f/a.Length);
        }
        private void DLface(int part,int mat,V3 a,V3 b,V3 c,V3 d,V3 interior)
        {
            if(DLdot(DLcross(b-a,c-a),interior-a)>0f) Quad(part,mat,d,c,b,a);
            else Quad(part,mat,a,b,c,d);
        }
        private void DLcap(int part,int mat,V3[] points,V3 interior)
        {
            V3 centre=DLcentroid(points);
            for(int j=0;j<points.Length;j++)
            {
                V3 a=points[j],b=points[(j+1)%points.Length];
                if(DLdot(DLcross(a-centre,b-centre),interior-centre)>0f) Tri(part,mat,centre,b,a);
                else Tri(part,mat,centre,a,b);
            }
        }
        // A closed segment with independent face materials. Faceted stone, fossil
        // nacre and forged bevels use identical topological treatment, not tubes.
        private void DLsegment(int part,int[] mats,V3[] a,V3[] b,bool capStart=true,bool capEnd=true)
        {
            V3 inside=(DLcentroid(a)+DLcentroid(b))*.5f;
            for(int j=0;j<a.Length;j++)
            {
                int k=(j+1)%a.Length;
                DLface(part,mats[j%mats.Length],a[j],a[k],b[k],b[j],inside);
            }
            if(capStart) DLcap(part,mats[0],a,inside);
            if(capEnd) DLcap(part,mats[0],b,inside);
        }
        private V3[] DLcrystalSection(float x,float y,float width,float depth,float twist)
        {
            var p=new V3[6];
            // Horizontal irregular hexagon, deliberately flattened only in depth.
            for(int j=0;j<6;j++)
            {
                float a=j*DLpi/3f+twist;
                p[j]=DLxy(x+width*DLCos(a),y+(j%2==0?.045f:-.045f),1.81f+depth*(.5f+.5f*DLSin(a)));
            }
            return p;
        }
        private void DLcrystal(int part,float x0,float y0,float x1,float y1,float w,float depth,float twist,bool focal)
        {
            var foot=DLcrystalSection(x0,y0,w*.7f,depth*.72f,twist);
            var belly=DLcrystalSection(x0+(x1-x0)*.62f,y0+(y1-y0)*.62f,w,depth,twist+.11f);
            var shoulder=DLcrystalSection(x0+(x1-x0)*.83f,y0+(y1-y0)*.83f,w*.72f,depth*.65f,twist+.18f);
            int[] facets=focal?new[]{1,2,3,2,0,1}:new[]{0,1,2,1,0,1};
            DLsegment(part,facets,foot,belly,true,false);
            DLsegment(part,facets,belly,shoulder,false,false);
            V3 tip=DLxy(x1,y1,1.90f), c=(DLcentroid(shoulder)+tip)*.5f;
            for(int j=0;j<6;j++)
            {
                V3 a=shoulder[j],b=shoulder[(j+1)%6];
                if(DLdot(DLcross(b-a,tip-a),c-a)>0f) Tri(part,facets[j],b,a,tip);
                else Tri(part,facets[j],a,b,tip);
            }
        }
        // Three chambers differ radically in profile: a vaulted pointed arch,
        // a coiled fossil cross section, and a circular foundry portal.
        private void Karst(in DeepLandmarkRoom room)
        {
            float asym=.32f*room.Sign,seed=room.Spice;
            // Buttresses fan outward into terraces, leaving an uninterrupted
            // central opening between two actual, thick stone walls.
            for(int side=-1;side<=1;side+=2)
            {
                Plate(0,0,new[]{DLxy(side*6.45f,.02f),DLxy(side*4.3f,.02f),DLxy(side*3.0f,2.1f),DLxy(side*3.35f,4.35f),DLxy(side*5.35f,4.65f),DLxy(side*6.45f,3.8f)},.75f);
                Plate(0,1,new[]{DLxy(side*5.93f,.20f,1.59f),DLxy(side*4.45f,.20f,1.59f),DLxy(side*3.37f,2.0f,1.59f),DLxy(side*3.7f,3.6f,1.59f),DLxy(side*5.45f,3.15f,1.59f)},.31f);
                // Irregular ribs along the vault, continuous substantial masonry.
                V3[] previous=null;
                for(int step=0;step<=10;step++)
                {
                    float t=step/10f;
                    float x=side*(4.55f*(1f-t)) + asym*t;
                    float y=3.0f+5.9f*t+.28f*DLSin(t*DLpi);
                    float dw=.52f+1.12f*(1f-t)+.18f*DLSin(step*1.83f+side);
                    // Cross section normal to the rising vault, stepped toward the viewer.
                    float nx=side*.80f,ny=.60f;
                    var section=new[]{DLxy(x-nx*dw,y-ny*dw,1.64f),DLxy(x+nx*dw,y+ny*dw,1.64f),DLxy(x+nx*(dw+.15f),y+ny*(dw+.15f),2.18f),DLxy(x-nx*dw,y-ny*dw,2.30f)};
                    if(previous!=null) DLsegment(0,new[]{step%3==0?2:1,0,0,2},previous,section,step==1,step==10);
                    previous=section;
                }
                // Layered calcite curtains: tall crystals have real facets and
                // alternating taper, not identical rods rendered as an organ.
                for(int k=0;k<8;k++)
                {
                    float p=k/7f;
                    float x=side*(3.25f+2.55f*p);
                    float y=.08f+.16f*(k%3);
                    float h=2.75f+2.15f*p + .55f*DLSin(k*2.7f+seed*3f+side);
                    DLcrystal(0,x,y,x+side*(.14f+.26f*DLSin(k*1.8f)),h,.24f+.14f*(k%3),.52f,k*.39f,k%3==1);
                }
                for(int k=0;k<4;k++)
                {
                    float x=side*(1.12f+.78f*k)+asym;
                    float y=7.65f-.66f*k;
                    DLcrystal(0,x,y,x+side*.21f,y-1.10f-.30f*(k%2),.24f+.04f*k,.38f,k*.55f,k==0);
                }
            }
            // Roof finial is off-centre; its underside forms the apex of the arch.
            DLcrystal(0,asym,9.12f,asym+.18f,7.23f,.56f,.58f,.32f,true);
            for(int p=0;p<3;p++)
            {
                float x=(float)room.Gate.PinX(p),lean=(p-1)*.19f+asym*.28f;
                // A dark socket and a pale, detachable stone column rising from
                // the corresponding shear pin. The upper throat remains open.
                Plate(0,0,new[]{DLxy(x-.46f,.02f,1.70f),DLxy(x+.46f,.02f,1.70f),DLxy(x+.39f,.46f,1.70f),DLxy(x-.39f,.46f,1.70f)},.38f);
                DLcrystal(p+1,x,.18f,x+lean,3.0f+.32f*(1-p%2),.54f,.56f,.27f+p*.49f,true);
                DLcrystal(p+1,x-.31f,.18f,x+lean-.56f,1.73f+.30f*seed,.23f,.28f,.42f,true);
                DLcrystal(p+1,x+.32f,.21f,x+lean+.48f,1.92f-.32f*seed,.24f,.32f,.24f,false);
            }
        }
        private V3[] DLshellSection(float theta,float end,float cx,float cy,float mirror,float inflation)
        {
            float r=3.20f*DLExp(.194f*(theta-end));
            // The profile is a thick lenticular shell with a step on its front
            // lip. Each growing whorl overlaps the previous turn radially.
            float[] radial={.48f,.57f,.77f,1.04f,1.34f,1.43f,1.32f,.62f};
            float[] z={1.96f,1.72f,1.60f,1.56f,1.66f,1.86f,2.37f,2.35f};
            var result=new V3[radial.Length];
            for(int j=0;j<radial.Length;j++)
            {
                float d=r*(1f+(radial[j]-1f)*inflation);
                result[j]=DLxy(cx+mirror*d*DLCos(theta),cy+d*.91f*DLSin(theta),z[j]);
            }
            return result;
        }
        private void Nautilus(in DeepLandmarkRoom room)
        {
            float m=room.Sign,seed=room.Spice,cx=-m*.42f,cy=4.75f;
            float end=-.44f+.25f*seed,start=end-4.35f*DLpi;
            // Broader lithic bedding on the sides, leaving the silhouette and
            // the coiled outer aperture distinctly visible.
            for(int s=-1;s<=1;s+=2)
            {
                Plate(0,0,new[]{DLxy(s*6.38f,.06f,1.79f),DLxy(s*4.25f,.06f,1.79f),DLxy(s*3.68f,1.60f,1.79f),DLxy(s*5.0f,3.55f,1.79f),DLxy(s*6.45f,3.2f,1.79f)},.65f);
                Plate(0,1,new[]{DLxy(s*6.5f,3.33f,1.87f),DLxy(s*5.08f,3.58f,1.87f),DLxy(s*5.44f,6.8f,1.87f),DLxy(s*6.45f,7.62f,1.87f)},.45f);
            }
            int shellSteps=86;
            V3[] previous=DLshellSection(start,end,cx,cy,m,1f);
            for(int i=1;i<=shellSteps;i++)
            {
                float t=start+(end-start)*i/shellSteps;
                var section=DLshellSection(t,end,cx,cy,m,1f);
                DLsegment(0,new[]{0,2,1,2,3,1,0,0},previous,section,i==1,i==shellSteps);
                // Mineralized chamber septa appear as curved, raised structural
                // ribs across the shell, with smaller ribs toward the umbilicus.
                if(i%4==0 || i==shellSteps)
                {
                    float dt=.035f+.007f*(i%3);
                    var a=DLshellSection(t-dt,end,cx,cy,m,.98f);
                    var b=DLshellSection(t+dt*.72f,end,cx,cy,m,.98f);
                    // Keep the new rib inside the allowed depth; make it proud
                    // from the shell by moving the main ridge, not its extremes.
                    for(int j=0;j<5;j++)
                    {
                        float z=1.555f+.06f*Math.Abs(j-2);
                        a[j]=DLxy(a[j].x,a[j].y,z);b[j]=DLxy(b[j].x,b[j].y,z);
                    }
                    DLsegment(0,new[]{1,2,2,3,2,1,0,0},a,b);
                }
                previous=section;
            }
            // An indented seam on the inside of the spiral, and an actual
            // muscular-looking outer lip/hood around the terminal aperture.
            float ap=end;
            var lipA=DLshellSection(ap-.055f,end,cx,cy,m,1.13f);
            var lipB=DLshellSection(ap+.065f,end,cx,cy,m,1.13f);
            DLsegment(0,new[]{2,3,2,2,3,1,0,0},lipA,lipB);
            float mouthX=cx+m*3.10f*DLCos(ap),mouthY=cy+3.1f*.91f*DLSin(ap);
            // Splayed tentacle impressions etched into a detached underlying
            // rock stratum. Each is a tapered, kinked 3D fossil, not a flat line.
            for(int k=0;k<7;k++)
            {
                V3 last=DLxy(mouthX+m*.13f*(k-3),mouthY-.18f*(k%2),1.87f);
                float reach=.92f+.22f*k;
                for(int j=1;j<=6;j++)
                {
                    float f=j/6f;
                    float px=mouthX+m*(.18f*(k-3)+reach*DLSin(f*1.50f)+.22f*DLSin(f*4f+k));
                    float py=mouthY-(.65f+.25f*k)*f+.48f*DLSin(f*DLpi+k*.18f)*f;
                    V3 next=DLxy(px,py,1.88f);
                    Tube(0,j%3==0?1:2,last,next,.19f*(1f-(j-1)/7f),.19f*(1f-j/7f),6);
                    last=next;
                }
            }
            // Mineralized strata interrupted by three individually detachable
            // ammonite-fragment wedges on the real pin positions.
            for(int p=0;p<3;p++)
            {
                float x=(float)room.Gate.PinX(p),lean=m*.18f+(p-1)*.13f;
                Plate(0,0,new[]{DLxy(x-.52f,.01f,1.77f),DLxy(x+.52f,.01f,1.77f),DLxy(x+.46f,.31f,1.77f),DLxy(x-.44f,.31f,1.77f)},.30f);
                Plate(p+1,1,new[]{DLxy(x-.52f,.24f),DLxy(x+.48f,.24f),DLxy(x+.58f,1.08f),DLxy(x+.12f+lean,2.15f),DLxy(x-.64f,1.35f)},.51f);
                Plate(p+1,2,new[]{DLxy(x-.41f,.40f,1.57f),DLxy(x+.24f,.40f,1.57f),DLxy(x+.38f,1.04f,1.57f),DLxy(x+.09f+lean,1.83f,1.57f),DLxy(x-.45f,1.16f,1.57f)},.12f);
                // Repeated scalloped chamber edges are structural bone ridges.
                for(int j=0;j<4;j++)
                {
                    float y=.53f+j*.29f,w=.35f-.055f*j;
                    Plate(p+1,j==2?3:2,new[]{DLxy(x-w,y,1.56f),DLxy(x+w,y+.10f,1.56f),DLxy(x+w-.02f,y+.24f,1.56f),DLxy(x-w,y+.14f,1.56f)},.17f);
                }
            }
        }
        private V3[] DLforgeSection(float t,float cx,float cy,float inner,float outer,float lip)
        {
            float ri=inner,ro=outer;
            return new[]{DLpolar(cx,cy,ri,ri,t,2.30f),DLpolar(cx,cy,ri,ri,t,1.86f),DLpolar(cx,cy,ri+lip,ri+lip,t,1.56f),DLpolar(cx,cy,ro-lip,ro-lip,t,1.56f),DLpolar(cx,cy,ro,ro,t,1.86f),DLpolar(cx,cy,ro,ro,t,2.35f)};
        }
        private void DLforgeRing(float cx,float cy,float inner,float outer,float lip,int segments,int[] mats,bool breaker)
        {
            for(int i=0;i<segments;i++)
            {
                float a=i*2f*DLpi/segments,b=(i+1)*2f*DLpi/segments;
                int p=0;
                // Two lower shoulders support the ring until the core roof
                // fractures; the crown locking wedge waits for the real strike.
                if(breaker)
                {
                    float mid=.5f*(a+b);
                    if(mid>3.32f && mid<3.96f) p=1;
                    else if(mid>5.47f && mid<6.12f) p=3;
                    else if(mid>1.28f && mid<1.87f) p=2;
                }
                float gap=breaker?.018f:.007f;
                DLsegment(p,mats,DLforgeSection(a+gap,cx,cy,inner,outer,lip),DLforgeSection(b-gap,cx,cy,inner,outer,lip));
            }
        }
        private void Furnace(in DeepLandmarkRoom room)
        {
            float cx=.12f*room.Sign,cy=5.72f;
            // Oblique dark foundry foundations are separate from the Jádro and
            // do not occupy its visible central oval at floor level.
            for(int s=-1;s<=1;s+=2)
            {
                Plate(0,0,new[]{DLxy(s*6.5f,.01f,1.67f),DLxy(s*4.85f,.01f,1.67f),DLxy(s*4.67f,2.8f,1.67f),DLxy(s*6.48f,2.75f,1.67f)},.75f);
                Plate(0,0,new[]{DLxy(s*6.48f,2.75f,1.67f),DLxy(s*4.67f,2.8f,1.67f),DLxy(s*3.35f,4.63f,1.67f),DLxy(s*5.43f,4.95f,1.67f)},.75f);
                // Stepped depth offsets keep the inlays physically distinct from the
                // adjacent ring fronts (including at grazing viewing angles).
                Plate(0,1,new[]{DLxy(s*6.20f,.30f,1.60f),DLxy(s*5.08f,.30f,1.60f),DLxy(s*5.02f,2.73f,1.60f),DLxy(s*6.04f,2.45f,1.60f)},.24f);
                Plate(0,1,new[]{DLxy(s*6.04f,2.45f,1.60f),DLxy(s*5.02f,2.73f,1.60f),DLxy(s*3.89f,4.05f,1.60f),DLxy(s*5.26f,4.38f,1.60f)},.24f);
                Plate(0,0,new[]{DLxy(s*6.39f,5.1f,1.74f),DLxy(s*3.68f,6.96f,1.74f),DLxy(s*4.34f,8.48f,1.74f),DLxy(s*6.49f,9.36f,1.74f)},.79f);
                Plate(0,1,new[]{DLxy(s*5.92f,5.58f,1.61f),DLxy(s*4.36f,7.03f,1.61f),DLxy(s*4.75f,8.06f,1.61f),DLxy(s*6.13f,8.48f,1.61f)},.22f);
                for(int k=0;k<3;k++)
                {
                    float y=.95f+k*.68f,x=s*(5.48f+.19f*k);
                    Plate(0,k==1?3:2,new[]{DLxy(x-.33f,y,1.57f),DLxy(x+.33f,y+.07f,1.57f),DLxy(x+.30f,y+.29f,1.57f),DLxy(x-.35f,y+.19f,1.57f)},.30f);
                }
            }
            // Coaxial, copper-faced curved induction bands and structural
            // polygonal blocks enclose an EMPTY opening, not another core.
            DLforgeRing(cx,cy,3.01f,3.52f,.14f,24,new[]{0,1,0,1,0,0},true);
            DLforgeRing(cx,cy,2.69f,2.95f,.055f,24,new[]{2,3,2,1,0,0},true);
            DLforgeRing(cx,cy,2.40f,2.63f,.055f,24,new[]{0,2,2,3,1,0},true);
            for(int s=-1;s<=1;s+=2)
            {
                int p=s<0?1:3;
                // Thick shear shoes attach the detachable ring shoulders to the
                // main diagonal piers. Their loss leaves a clearly notched arch.
                Plate(p,1,new[]{DLxy(s*4.65f,2.28f,1.63f),DLxy(s*4.00f,2.36f,1.63f),DLxy(s*2.28f,3.36f,1.63f),DLxy(s*2.86f,4.30f,1.63f),DLxy(s*4.37f,3.17f,1.63f)},.72f);
                Plate(p,2,new[]{DLxy(s*4.35f,2.53f,1.55f),DLxy(s*3.75f,2.65f,1.55f),DLxy(s*2.77f,3.38f,1.55f),DLxy(s*3.03f,3.81f,1.55f)},.27f);
            }
            Plate(2,1,new[]{DLxy(cx-1.13f,8.16f,1.63f),DLxy(cx+1.07f,8.16f,1.63f),DLxy(cx+.75f,9.25f,1.63f),DLxy(cx,9.56f,1.63f),DLxy(cx-.74f,9.25f,1.63f)},.66f);
            Plate(2,3,new[]{DLxy(cx-.73f,8.45f,1.55f),DLxy(cx+.73f,8.45f,1.55f),DLxy(cx+.47f,9.06f,1.55f),DLxy(cx,9.26f,1.55f),DLxy(cx-.47f,9.06f,1.55f)},.25f);
        }
    }
}

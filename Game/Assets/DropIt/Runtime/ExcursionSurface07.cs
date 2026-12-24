using System;

namespace DropIt
{
    // The real surface's metre-space height controls grass, erosion and strata.
    // A unique sRGB albedo (not a repeating noise tile) is baked once for a world.
    // Pure code, no engine random state, shaders, files, or per-frame allocation.
    internal static class ExcursionSurface07
    {
        readonly struct Pigment
        {
            internal readonly float R,G,B;
            internal Pigment(float r,float g,float b){R=r;G=g;B=b;}
        }
        static Pigment Mix(Pigment a,Pigment b,float t)=>new(Lerp(a.R,b.R,t),Lerp(a.G,b.G,t),Lerp(a.B,b.B,t));
        static Pigment Mul(Pigment a,float t)=>new(a.R*t,a.G*t,a.B*t);
        static float Sat(float t)=>Math.Clamp(t,0f,1f);
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Smooth(float a,float b,float t){t=Sat((t-a)/(b-a));return t*t*(3-2*t);}
        static uint Hash(uint seed,int ix,int iy,int iz)
        {
            unchecked
            {
                uint h=seed^(uint)ix*0x9E3779B9u^(uint)iy*0xC2B2AE35u^(uint)iz*0x85EBCA6Bu;
                h^=h>>16;h*=0x7FEB352Du;h^=h>>15;h*=0x846CA68Bu;h^=h>>16;
                return h;
            }
        }
        static float Lattice(uint salt,int x,int y,int z)=>(Hash(salt,x,y,z)>>8)*(1f/16777215f);
        static float Noise(uint salt,float x,float y,float z)
        {
            int ix=(int)MathF.Floor(x),iy=(int)MathF.Floor(y),iz=(int)MathF.Floor(z);
            float sx=x-ix,sy=y-iy,sz=z-iz;sx=sx*sx*(3f-2f*sx);sy=sy*sy*(3f-2f*sy);sz=sz*sz*(3f-2f*sz);
            return Lerp(Lerp(Lerp(Lattice(salt,ix,iy,iz),Lattice(salt,ix+1,iy,iz),sx),
                            Lerp(Lattice(salt,ix,iy+1,iz),Lattice(salt,ix+1,iy+1,iz),sx),sy),
                        Lerp(Lerp(Lattice(salt,ix,iy,iz+1),Lattice(salt,ix+1,iy,iz+1),sx),
                            Lerp(Lattice(salt,ix,iy+1,iz+1),Lattice(salt,ix+1,iy+1,iz+1),sx),sy),sz);
        }
        // Sample actual metre-space XYZ rather than a planar UV pattern.
        // The anisotropic texel density is accounted for using the actual
        // surface arc-length over both texture axes before mip generation.
        static float Filtered(uint seed,float x,float y,float z,float f,float footprint)
        {
            float weight=1-Smooth(.32f,.92f,f*footprint);
            if(weight<.0001f)return .5f;
            return .5f+(Noise(seed,x*f,y*f,z*f)-.5f)*weight;
        }
        static float Read(float[] data,int n,float x,float z)
        {
            float px=Sat(x)*(n-1),pz=Sat(z)*(n-1);
            int i=Math.Min(n-2,(int)px),j=Math.Min(n-2,(int)pz);float sx=px-i,sz=pz-j;
            int k=j*n+i;
            return Lerp(Lerp(data[k],data[k+1],sx),Lerp(data[k+n],data[k+n+1],sx),sz);
        }
        static byte Byte(float x)=>(byte)Math.Clamp((int)(x+.5f),0,255);

        // Texture order matches Unity Texture2D.SetPixels32: row 0 is z=minZ
        // (v=0), within a row x ascends. Return packed sRGB R,G,B bytes only.
        // Sample callbacks at shared macro grid points then derive metre-scale
        // central differences. Cost stays bounded even on a new course rebuild.
        internal static byte[] Bake(uint seed,int size,float minX,float maxX,float minZ,float maxZ,
            Func<float,float,float> heightAt,Func<float,float,float> forecourtAt)
        {
            if(size<32||size>1024||!float.IsFinite(minX)||!float.IsFinite(maxX)||!float.IsFinite(minZ)||
                !float.IsFinite(maxZ)||maxX-minX<.01f||maxZ-minZ<.01f||heightAt==null||forecourtAt==null)
                throw new ArgumentException("Surface bounds, callbacks or size invalid.");
            int n=Math.Clamp(size/4+1,33,193);
            var h=new float[n*n];var slopes=new float[n*n];var risesX=new float[n*n];var risesZ=new float[n*n];var hollows=new float[n*n];var court=new float[n*n];
            float cellX=(maxX-minX)/(n-1),cellZ=(maxZ-minZ)/(n-1);
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                int k=j*n+i;float x=minX+i*cellX,z=minZ+j*cellZ;
                float y=heightAt(x,z),m=forecourtAt(x,z);
                if(!float.IsFinite(y)||!float.IsFinite(m))throw new ArgumentException("Non-finite terrain sample.");
                h[k]=y;court[k]=Sat(m);
            }
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                int k=j*n+i,il=Math.Max(0,i-1),ir=Math.Min(n-1,i+1),jd=Math.Max(0,j-1),ju=Math.Min(n-1,j+1);
                float l=h[j*n+il],r=h[j*n+ir],d=h[jd*n+i],u=h[ju*n+i];
                float dx=(r-l)/((ir-il)*cellX),dz=(u-d)/((ju-jd)*cellZ);
                slopes[k]=MathF.Sqrt(dx*dx+dz*dz);risesX[k]=dx;risesZ[k]=dz;
                // Low amplitude, local concavity pigment only. Actual directional
                // light, shadow and geometry normals are supplied by URP/Lit.
                hollows[k]=i==0||j==0||i==n-1||j==n-1?0f:
                    Math.Clamp(((l-2*h[k]+r)/(cellX*cellX)+(d-2*h[k]+u)/(cellZ*cellZ))*.35f,-1f,1f);
            }
            var rgb=new byte[size*size*3];
            uint salt0=seed^0x1B873593u,salt1=seed^0x27D4EB2Du,salt2=seed^0xB5297A4Du,salt3=seed^0x68E31DA4u,
                 salt4=seed^0xC2B2AE35u,salt5=seed^0x165667B1u,salt6=seed^0x9E3779B9u;
            float spanX=maxX-minX,spanZ=maxZ-minZ;
            for(int j=0;j<size;j++)for(int i=0;i<size;i++)
            {
                float v=(j+.5f)/size,u=(i+.5f)/size,x=minX+spanX*u,z=minZ+spanZ*v;
                float slope=Read(slopes,n,u,v),elevation=Read(h,n,u,v),hollow=Read(hollows,n,u,v),courtMask=Smooth(.30f,.93f,Read(court,n,u,v));
                float dx=Read(risesX,n,u,v),dz=Read(risesZ,n,u,v);
                float footprint=Math.Max(MathF.Sqrt(1+dx*dx)*spanX/size,MathF.Sqrt(1+dz*dz)*spanZ/size);
                // Height is part of every field, including domain warp. Equal
                // world metres on a cliff and meadow therefore have the same
                // pigment scale instead of a tall streak projected from XZ.
                float wx=x+4.4f*(Noise(salt0,x*.077f,elevation*.077f,z*.077f)-.5f),
                      wy=elevation+4.9f*(Noise(salt1,x*.071f+13,elevation*.071f,z*.071f+6)-.5f),
                      wz=z+4.6f*(Noise(salt2,x*.083f,elevation*.083f-10,z*.083f)-.5f);
                float patch=Filtered(salt3,wx,wy,wz,.095f,footprint),
                      detail=Filtered(salt4,wx+18,wy-8,wz,.218f,footprint),
                      speck=Filtered(salt5,x,elevation,z,.91f,footprint),
                      grit=Filtered(salt6,x+9,elevation-7,z+5,2.1f,footprint),
                      fleck=Filtered(salt1,x-10,elevation+4,z,.49f,footprint);
                float organic=.62f*patch+.27f*detail+.11f*fleck;
                float moisture=.73f*Filtered(salt2,wx-18,wy+12,wz+7,.058f,footprint)+.27f*detail;
                // Sheltered pockets carry moss and grass even on medium
                // slopes. Exposed slopes reveal irregular connected rock
                // islands, while flatter dry ground breaks into warm soil.
                float moss=Smooth(.45f,.79f,moisture+.075f*hollow),
                      exposed=Smooth(1.09f,2.38f,slope+(organic-.48f)*1.22f-.29f*moss),
                      soil=(.58f*Smooth(.66f,1.57f,slope+(patch-.45f)*.71f))+
                           .57f*Smooth(.55f,.81f,organic+.12f*(.5f-moisture));
                soil=(1-exposed)*Sat(soil)*(.52f+.48f*detail);

                // Art-directed warm late-summer meadow: lichen-sage pockets,
                // ochre seedheads and cool moist greens. Small details lie on
                // true surface metres, with a coherent broad ecological field.
                var grass=Mix(new Pigment(43,117,77),new Pigment(147,183,82),Smooth(.18f,.76f,organic));
                grass=Mix(grass,new Pigment(45,133,98),moss*.62f);
                grass=Mix(grass,new Pigment(194,183,102),Smooth(.57f,.83f,patch)*.36f);
                grass=Mul(grass,.91f+.19f*fleck+.11f*(speck-.5f)+.05f*(grit-.5f));

                var earth=Mix(new Pigment(109,79,51),new Pigment(190,144,90),Smooth(.20f,.80f,.58f*detail+.42f*patch));
                earth=Mix(earth,new Pigment(157,111,72),Smooth(.35f,.83f,moisture)*.24f);
                earth=Mul(earth,.88f+.22f*speck+.095f*(grit-.5f));
                earth=Mix(earth,new Pigment(208,169,112),Smooth(.71f,.91f,grit)*.37f);

                // Weathered sandstone/shale faces. A rotated volume field
                // yields individually broken angular fracture patches, rather
                // than a sine-wave band repeating across the entire hill.
                // The second field is gently flattened along bedding locally,
                // but modulated by independent 3D grains so it cannot become
                // an uninterrupted stripe or a repeated technical ramp.
                float rx=.81f*wx+.33f*wy-.48f*wz,ry=-.35f*wx+.93f*wy+.11f*wz,rz=.45f*wx+.08f*wy+.89f*wz;
                float fractured=Filtered(salt6,rx,ry,rz,.31f,footprint),
                      matrix=Filtered(salt2,rx+20,ry*1.65f,rz-7,.18f,footprint*1.65f),
                      chipped=Filtered(salt0,rx,ry,rz,.74f,footprint);
                float seams=(1-Smooth(.026f,.104f,Math.Abs(fractured-.49f)))*Smooth(.36f,.67f,detail)*.71f;
                var rock=Mix(new Pigment(100,91,77),new Pigment(182,153,113),Smooth(.19f,.81f,.46f*matrix+.30f*patch+.24f*chipped));
                rock=Mix(rock,new Pigment(105,119,108),Smooth(.44f,.83f,moisture)*.36f);
                rock=Mix(rock,new Pigment(72,66,55),seams*.48f);
                rock=Mix(rock,new Pigment(201,176,126),Smooth(.66f,.88f,chipped)*.25f);
                rock=Mul(rock,.88f+.23f*speck+.067f*(grit-.5f));
                // A little organic colour survives even the steepest exposed
                // rock; actual geometry and scene lighting supply silhouette.
                rock=Mix(rock,grass,moss*Smooth(.48f,.80f,patch)*.18f);
                var ground=Mix(Mix(grass,earth,soil),rock,exposed);
                var courtGround=Mix(new Pigment(133,114,87),new Pigment(188,163,121),Smooth(.18f,.83f,.48f*detail+.52f*patch));
                courtGround=Mix(courtGround,rock,Smooth(.75f,1.8f,slope)*.63f);
                courtGround=Mul(courtGround,.91f+.16f*speck+.045f*(grit-.5f));
                ground=Mix(ground,courtGround,courtMask);
                ground=Mul(ground,1-.045f*Math.Max(0,hollow));
                int k=(j*size+i)*3;rgb[k]=Byte(ground.R);rgb[k+1]=Byte(ground.G);rgb[k+2]=Byte(ground.B);
            }
            return rgb;
        }
    }
}

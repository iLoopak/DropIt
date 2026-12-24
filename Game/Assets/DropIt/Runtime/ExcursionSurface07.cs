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
        static uint Hash(uint seed,int ix,int iz)
        {
            unchecked
            {
                uint h=seed^(uint)ix*0x9E3779B9u^(uint)iz*0x85EBCA6Bu;
                h^=h>>16;h*=0x7FEB352Du;h^=h>>15;h*=0x846CA68Bu;h^=h>>16;
                return h;
            }
        }
        static float Lattice(uint salt,int x,int z)=>(Hash(salt,x,z)>>8)*(1f/16777215f);
        static float Noise(uint salt,float x,float z)
        {
            int ix=(int)MathF.Floor(x),iz=(int)MathF.Floor(z);
            float sx=x-ix,sz=z-iz;sx=sx*sx*(3f-2f*sx);sz=sz*sz*(3f-2f*sz);
            return Lerp(Lerp(Lattice(salt,ix,iz),Lattice(salt,ix+1,iz),sx),
                        Lerp(Lattice(salt,ix,iz+1),Lattice(salt,ix+1,iz+1),sx),sz);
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
            var h=new float[n*n];var slopes=new float[n*n];var hollows=new float[n*n];var court=new float[n*n];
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
                slopes[k]=MathF.Sqrt(dx*dx+dz*dz);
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
                // Domain warp stretches pigment around contours instead of
                // leaving rectangular lattice islands or large triangular patches.
                float wx=x+6.1f*(Noise(salt0,x*.055f+13.5f,z*.058f)-.5f),
                      wz=z+6.6f*(Noise(salt1,x*.051f,z*.061f-8.7f)-.5f);
                float organic=.63f*Noise(salt2,wx*.099f,wz*.084f)+.23f*Noise(salt3,wx*.229f+8,wz*.213f)+.14f*Noise(salt4,wx*.49f,wz*.52f-5);
                float wet=.67f*Noise(salt1,wx*.045f-6,wz*.058f+11)+.24f*Noise(salt4,wx*.142f,wz*.129f)+.09f*Noise(salt0,wx*.59f,wz*.53f);
                float grain=Noise(salt5,x*1.83f,z*1.91f),fine=Noise(salt6,x*4.11f,z*4.33f),
                      brush=.72f*Noise(salt1,x*.89f,z*.54f)+.28f*Noise(salt3,x*2.35f,z*1.53f);
                // Material transitions react to actual incline. Narrow variation
                // in the threshold yields natural erosion fingers, not confetti.
                float bare=Smooth(.52f,1.05f,slope+(organic-.48f)*.43f),
                      ledge=Smooth(.99f,1.87f,slope+(organic-.50f)*.66f),
                      worn=Smooth(.63f,.83f,organic+(slope*.12f)-(wet-.5f)*.22f),
                      earthMask=(1-ledge)*Sat(.84f*bare+.74f*worn);

                // Meadow: olive/sage, warm seedheads and darker moist moss.
                var grass=Mix(new Pigment(48,119,70),new Pigment(145,182,80),Smooth(.18f,.78f,organic));
                grass=Mix(grass,new Pigment(53,135,97),Smooth(.48f,.89f,wet)*.42f);
                grass=Mix(grass,new Pigment(198,199,111),Smooth(.62f,.98f,brush)*.22f);
                grass=Mul(grass,.96f+.11f*(grain-.38f)+.036f*(fine-.5f));

                // Earth and weathered scree: anisotropic colour variation
                // follows the same warped contours and breaks up exposed soil.
                var earth=Mix(new Pigment(114,83,56),new Pigment(188,152,101),Smooth(.19f,.81f,organic*.61f+brush*.39f));
                earth=Mix(earth,new Pigment(158,112,68),Smooth(.35f,.83f,wet)*.27f);
                earth=Mul(earth,.94f+.13f*grain+.05f*(fine-.5f));

                // Slate / shale: stratification in height-space with a slow
                // lateral bend. This retains bands on a steep face, rather than
                // a landscape-wide repeated wallpaper oriented to camera XZ.
                // Height-dominant strata remain horizontal across an inclined
                // projection; deliberate slow lateral drift, broad ledges and
                // narrower darker seams. No stretched vertical noise alone.
                float bed=elevation+.058f*wx+.036f*wz+(Noise(salt6,wx*.032f,wz*.048f)-.5f)*1.95f;
                float seam=.5f+.5f*MathF.Sin(bed*2.02f+(organic-.5f)*1.15f);
                float broad=.5f+.5f*MathF.Sin(bed*.74f+(wet-.5f)*1.1f);
                // Analytic anti-aliasing for genuinely steep faces: when a
                // texel spans a large vertical rise, average the fine seam
                // pigment before mip generation. Broad beds remain legible.
                float phaseStep=2.02f*slope*Math.Max(spanX,spanZ)/size;
                float seamFilter=1/(1+.48f*phaseStep*phaseStep);
                float seams=Smooth(.72f,.96f,seam)*seamFilter,pale=Smooth(.19f,.86f,.52f*organic+.20f*brush+.28f*broad);
                var rock=Mix(new Pigment(82,104,101),new Pigment(163,148,121),pale);
                rock=Mix(rock,new Pigment(64,78,78),seams*.46f);
                rock=Mix(rock,new Pigment(189,174,137),Smooth(.62f,.91f,brush)*.20f);
                rock=Mul(rock,.94f+.13f*grain+.04f*(fine-.5f));

                float cutFace=Smooth(.62f,1.58f,slope);
                earth=Mix(earth,new Pigment(117,90,66),seams*cutFace*.34f);
                earth=Mix(earth,new Pigment(197,171,122),broad*cutFace*.23f);
                var ground=Mix(Mix(grass,earth,earthMask),rock,Math.Max(ledge,.30f*cutFace));
                // The actual excavated forecourt remains a coherent warm stone
                // ground. Authored paving lies on top; only the underlying
                // packed earth and shoulder have subdued grain / stone changes.
                var courtGround=Mix(new Pigment(137,127,99),new Pigment(191,169,126),Smooth(.23f,.78f,.56f*organic+.44f*brush));
                courtGround=Mix(courtGround,rock,Smooth(.75f,1.9f,slope)*.63f);
                courtGround=Mul(courtGround,.96f+.075f*grain+.027f*(fine-.5f));
                ground=Mix(ground,courtGround,courtMask);
                ground=Mul(ground,1-.045f*Math.Max(0,hollow));
                int k=(j*size+i)*3;rgb[k]=Byte(ground.R);rgb[k+1]=Byte(ground.G);rgb[k+2]=Byte(ground.B);
            }
            return rgb;
        }
    }
}

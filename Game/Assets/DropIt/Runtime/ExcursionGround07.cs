using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    internal sealed partial class ExcursionView
    {
        // A single shared-vertex terrain mesh, actual metre-space UVs, no
        // random triangle-colour palette. Smooth normal fields carry the
        // existing scene light across the full sculpted relief.
        void CommitGround07(HillGrid grid,ExcursionCourse c)
        {
            var xs=grid.X;var zs=grid.Z;int nx=xs.Length,nz=zs.Length;
            float xmin=xs[0],xmax=xs[^1],zmin=zs[0],zmax=zs[^1];
            var v=new List<Vector3>(nx*nz);var uv=new List<Vector2>(nx*nz);var triangles=new List<int>((nx-1)*(nz-1)*6);
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
            {
                v.Add(V(xs[i],grid.Y[i,j],zs[j]));
                uv.Add(new Vector2((xs[i]-xmin)/(xmax-xmin),(zs[j]-zmin)/(zmax-zmin)));
            }
            for(int i=0;i<nx-1;i++)for(int j=0;j<nz-1;j++)
            {
                float a=xs[i],d=xs[i+1],z0=zs[j],z1=zs[j+1];
                // Continuous ground under the open arches; chute faces are separate real geometry.
                if(a>=-106.5001f&&d<=-90.9999f&&z0>=-4.3501f&&z1<=3.3001f)continue;
                int p=i*nz+j,q=(i+1)*nz+j,r=q+1,s=p+1;
                if((i+j)%2==0){triangles.Add(p);triangles.Add(s);triangles.Add(r);triangles.Add(p);triangles.Add(r);triangles.Add(q);}
                else{triangles.Add(p);triangles.Add(s);triangles.Add(q);triangles.Add(s);triangles.Add(r);triangles.Add(q);}
            }
            const int size=512;
            var rgb=ExcursionSurface07.Bake(c.Tower.Seed,size,xmin,xmax,zmin,zmax,grid.At,Forecourt);
            var pixels=new Color32[size*size];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(rgb[i*3],rgb[i*3+1],rgb[i*3+2],255);
            groundTexture=new Texture2D(size,size,TextureFormat.RGBA32,true,false){name="Exterior / continuous mineral-and-meadow albedo",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
            groundTexture.SetPixels32(pixels);groundTexture.Apply(true,true);
            var white=new Color32(255,255,255,255);
            groundPaint=new Material(paint[(int)Ink.White]){name="Exterior / sculpted lit hillside",color=white};
            if(groundPaint.HasProperty("_BaseColor"))groundPaint.SetColor("_BaseColor",white);
            if(groundPaint.HasProperty("_BaseMap"))groundPaint.SetTexture("_BaseMap",groundTexture);
            if(groundPaint.HasProperty("_Smoothness"))groundPaint.SetFloat("_Smoothness",.13f);
            var mesh=new Mesh{name="Sculpted terrain / shared smooth surface"};
            if(v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var obj=new GameObject("Sculpted valley · organic meadow, shale and clay",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(west,false);obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=groundPaint;
            renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
        }

        // Sculpted woodland clusters, dressed with the same metre-scale
        // palette as the industrial garden city and the terrain texture.
        static void Vegetation07(Batch b,ExcursionCourse c,HillGrid g,List<(float x,float z)> trail)
        {
            uint seed=c.Tower.Seed;
            // Deliberate ridge-top firs create silhouette; birches inhabit
            // two damp folds, and front erosion gullies carry sparse scrub.
            var groves=new (float x,float z,float radius,int kind,int count)[]{
                (-25,20,9,0,20),(-48,24,11,0,23),(-75,17,9,0,20),(-112,22,12,1,18),(-144,26,12,1,18),
                (-90,37,11,1,19),(-42,45,11,2,18),(-28,-26,10,2,17),(-62,-33,12,1,20),(-127,-37,11,2,19),
                (-91,-53,12,2,18),(-152,-12,8,2,13),(-51,-56,13,1,17),(-20,-47,8,0,12)};
            var planted=new List<(float x,float z,float r)>();
            for(int cluster=0;cluster<groves.Length;cluster++)
            {
                var q=groves[cluster];
                for(int j=0;j<q.count;j++)
                {
                    int n=cluster*37+j;float a=6.2831853f*H(seed,n,711),radius=q.radius*(float)Math.Sqrt(H(seed,n,712));
                    float x=q.x+radius*Cos(a),z=q.z+radius*Sin(a);
                    if(x<g.X[0]+4||x>g.X[^1]-6||Math.Abs(z)>70||!GreenSafe(c,x,z,trail))continue;
                    float s=g.Steep(x,z),scale=Lerp(.76f,1.22f,H(seed,n,713));
                    if(planted.Exists(p=>(p.x-x)*(p.x-x)+(p.z-z)*(p.z-z)<(p.r+1.60f)*(p.r+1.60f)))continue;
                    float y=g.At(x,z);bool scrub=s>2.28f||H(seed,n,714)<.08f;
                    if(scrub){Shrub(b,x,y,z,scale*.94f,n);planted.Add((x,z,1.0f));continue;}
                    int type=H(seed,n,715)<.21f?(q.kind+1)%3:q.kind;
                    DrawTree07(b,x,y,z,scale,type,seed,n);planted.Add((x,z,1.65f*scale));
                }
            }
            // Small shrubs, grass tufts, and exposed layered rock occur in
            // pockets where slope/erosion make biological/visual sense. The
            // zone actually traversed by the washer is deliberately clean.
            for(int i=0;i<330;i++)
            {
                float x=Lerp(-160,-13,H(seed,i,823)),z=Lerp(-69,66,H(seed,i,824));
                if(!GreenSafe(c,x,z,trail))continue;
                float y=g.At(x,z),s=g.Steep(x,z),noise=H(seed,i,825);
                if(s>.88f&&noise>.74f)
                    Rock07(b,x,y,z,Lerp(.66f,1.65f,H(seed,i,826)),seed,i);
                else if(noise<.16f)Shrub(b,x,y,z,Lerp(.44f,.83f,H(seed,i,827)),i);
                else if(s<1.38f&&(Math.Abs(z)<45||i%3==0))Tufts07(b,g,x,z,Lerp(.28f,.61f,H(seed,i,828)),seed,i);
            }
            // Layers of ochre/slate rock emerge from three weathered rear
            // escarpments. Front gullies get only smaller low outcrops to
            // preserve the full 06 visibility corridor.
            var outcrops=new (float x,float z,float size)[]{(-37,12,2.3f),(-60,10,2.0f),(-83,12,2.1f),(-113,30,2.6f),(-134,26,2.4f),(-47,-16,1.05f),(-76,-18,1.1f),(-126,-12,.85f)};
            for(int i=0;i<outcrops.Length;i++)
            {
                var p=outcrops[i];for(int j=0;j<5;j++)
                {
                    int n=i*13+j;float x=p.x+(H(seed,n,891)-.5f)*4.8f,z=p.z+(H(seed,n,892)-.5f)*3.1f;
                    if(!GreenSafe(c,x,z,trail))continue;
                    Rock07(b,x,g.At(x,z),z,p.size*Lerp(.50f,1.05f,H(seed,n,893)),seed,n+700);
                }
            }
        }
        static bool GreenSafe(ExcursionCourse c,float x,float z,List<(float x,float z)> trail)
        {
            if(Math.Abs(z)<4.4f||Forecourt(x,z)>.12f||Math.Abs(x-CreekX09(z))<4.4f||Math.Abs(x+26)<5.4f&&Math.Abs(z-9)<6.2f||z>22f)return false;
            if(x>-110&&x<-88&&z<15f)return false; // actual receiver opening, forecourt and retaining face
            if(z<0&&x>-128&&x<-57&&z>-27)return false;
            if(x<-108&&z>-26&&z<-7)return false; // actual west access road reservation // keep the certified foreground sightline open
            int nearest=Math.Clamp((int)Math.Round((z+62)*104/70),0,trail.Count-1);
            return Math.Abs(x-trail[nearest].x)>2.0f||Math.Abs(z-trail[nearest].z)>1.65f;
        }
        static void DrawTree07(Batch b,float x,float y,float z,float scale,int kind,uint seed,int id)
        {
            float h=(kind==0?6.6f:kind==1?5.8f:5.3f)*scale*Lerp(.80f,1.18f,H(seed,id,851)),trunk=(kind==1?.13f:.19f)*scale;
            Ink bark=kind==1?Ink.Birch:Ink.Umber;
            // Fixed authored silhouette/detail tiers (not temporal LOD pops):
            // trees across the valley do not need tiny hidden branch faces.
            // Counts/stems/height/spacing stay, and foreground models remain
            // fully shaped; preserve headroom across all seeded landscapes.
            bool distant=Math.Abs(z)>21||x<-128;
            Drum(b,bark,Ink.Shadow,x,y-.12f,z,trunk,trunk*.47f,h*.83f,6);
            if(kind==0)
            {
                // Irregular radial bough edges and a real conical profile,
                // shaded forest greens instead of repeated cone stacks.
                for(int j=0;j<(distant?3:4);j++)
                {
                    float baseY=y+h*(.25f+j*.14f),radius=h*(.25f-j*.045f),height=h*(.34f-j*.026f);
                    Bough07(b,j%2==0?Ink.DarkPine:Ink.Moss,Ink.Leaf,x,baseY,z,radius,height,seed,id*7+j,distant?7:9);
                }
            }
            else
            {
                if(kind==1)for(int j=0;j<(distant?1:3);j++)Drum(b,Ink.Umber,Ink.Birch,x,y+h*(.25f+j*.12f),z,trunk*.72f,trunk*.70f,.055f*scale,6);
                // Dense, asymmetrical canopies with individual branch arms
                // and sunlit lobes. Never identical ornamental balls.
                for(int j=0;j<3;j++)
                {
                    float a=6.2831853f*j/3+H(seed,id,852)*2,rx=h*.16f*Cos(a),rz=h*.16f*Sin(a),yy=y+h*(.67f+j*.075f);
                    if(!distant)Branch07(b,bark,V(x,y+h*.38f,z),V(x+rx,yy,z+rz),trunk*.64f);
                    b.Crown(j%2==0?Ink.Leaf:Ink.Moss,x+rx,yy,z+rz,h*.245f,h*.19f,h*.22f);
                    if(!distant)b.Crown(kind==1?Ink.Birch:Ink.Turf,x+rx*.77f,yy+h*.10f,z+rz*.80f,h*.17f,h*.13f,h*.17f);
                }
                b.Crown(kind==1?Ink.Turf:Ink.Leaf,x+h*.025f,y+h*.91f,z-h*.03f,h*.19f,h*.15f,h*.18f);
            }
        }
        static void Branch07(Batch b,Ink ink,Vector3 start,Vector3 end,float radius)
        {
            float dx=end.x-start.x,dy=end.y-start.y,dz=end.z-start.z,l=(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
            float ux=dz/(float)Math.Max(.01,Math.Sqrt(dx*dx+dz*dz)),uz=-dx/(float)Math.Max(.01,Math.Sqrt(dx*dx+dz*dz));
            float vx=(dy*uz)/l,vy=(dz*ux-dx*uz)/l,vz=-dy*ux/l;
            Vector3 P(Vector3 a,int j,float rad){float angle=6.2831853f*j/6;return V(a.x+rad*(ux*Cos(angle)+vx*Sin(angle)),a.y+rad*vy*Sin(angle),a.z+rad*(uz*Cos(angle)+vz*Sin(angle)));}
            for(int j=0;j<6;j++)b.Face(ink,P(start,j,radius),P(start,j+1,radius),P(end,j+1,radius*.32f),P(end,j,radius*.32f));
        }
        static void Bough07(Batch b,Ink shadow,Ink light,float x,float y,float z,float radius,float height,uint seed,int id,int n)
        {
            Vector3 P(int j,int band)
            {
                float a=6.2831853f*(j%n)/n,ruffle=Lerp(.85f,1.12f,H(seed,id*13+(j%n),861));
                float r=radius*(band==0?1:band==1?.56f:.12f)*ruffle;
                return V(x+r*Cos(a),y+height*(band==0?.04f+.14f*(j%2):band==1?.52f:.98f),z+r*Sin(a));
            }
            for(int j=0;j<n;j++)
            {
                b.Face(j%4==0?light:shadow,P(j,0),P(j,1),P(j+1,1),P(j+1,0));
                b.Face(light,P(j,1),P(j,2),P(j+1,2),P(j+1,1));
                b.Tri(shadow,P(j+1,0),P(j,0),V(x,y+height*.19f,z));
                b.Tri(light,P(j,2),V(x,y+height,z),P(j+1,2));
            }
        }
        static void Rock07(Batch b,float x,float y,float z,float scale,uint seed,int id)
        {
            const int n=9;
            Vector3 P(int j,int band)
            {
                float angle=6.2831853f*(j%n)/n+band*.21f;float r=scale*Lerp(.72f,1.24f,H(seed,id*11+j%n,871))*(band==0?.98f:band==1?1.00f:.69f);
                float h=band==0?-.22f:band==1?.30f:.74f;h+=.20f*(H(seed,id*11+j%n,872)-.5f);
                return V(x+1.35f*r*Cos(angle)+band*.09f*scale,y+scale*h,z+.74f*r*Sin(angle));
            }
            for(int j=0;j<n;j++)
            {
                b.Face(j%3==0?Ink.Clay:Ink.Rock,P(j,0),P(j,1),P(j+1,1),P(j+1,0));
                b.Face(j%2==0?Ink.Sand:Ink.Rock,P(j,1),P(j,2),P(j+1,2),P(j+1,1));
                b.Tri(Ink.Rock,P(j,2),V(x+.24f*scale,y+.86f*scale,z),P(j+1,2));
            }
        }
        static void Tufts07(Batch b,HillGrid grid,float x,float z,float scale,uint seed,int id)
        {
            for(int j=0;j<5;j++)
            {
                int n=id*5+j;float xx=x+(H(seed,n,881)-.5f)*1.3f,zz=z+(H(seed,n,882)-.5f)*1.0f,y=grid.At(xx,zz)+.013f;
                float a=6.2831853f*H(seed,n,883),h=scale*Lerp(.50f,1.20f,H(seed,n,884)),w=.052f*scale;
                b.Tri(j%3==0?Ink.Birch:Ink.Turf,V(xx-w*Cos(a),y,zz-w*Sin(a)),V(xx+.22f*h*Cos(a),y+h,zz+.22f*h*Sin(a)),V(xx+w*Cos(a),y,zz+w*Sin(a)));
                b.Tri(Ink.Leaf,V(xx+w*Cos(a),y,zz+w*Sin(a)),V(xx+.22f*h*Cos(a),y+h,zz+.22f*h*Sin(a)),V(xx-w*Cos(a),y,zz-w*Sin(a)));
            }
        }
    }
}

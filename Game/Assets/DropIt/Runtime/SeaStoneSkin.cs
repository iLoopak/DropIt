using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Actual Resources materials make URP retain the normal-mapped Lit variant in a
    // Player build. Tangent-space grain, differing specular response and the cut
    // faces remain attached to their own fragments after the original impact.
    internal sealed class SeaStoneSkin
    {
        static readonly string[] Names={"slate","marl","chlorite","sandstone","calcite","coquina"};
        readonly Material[] paint=new Material[6];
        readonly Skin[,] beds=new Skin[SeaBedCut.Kinds*SeaBedCut.Patterns,SeaBedCut.Pieces+1];
        readonly Matrix4x4[] meterToMesh=new Matrix4x4[SeaBedCut.Pieces+1];
        bool calibrated,ready,attempted;int warm,lastWarmFrame=-1;
        internal sealed class Skin
        {
            internal Mesh Mesh;internal Material[] Materials;
        }
        internal bool Ensure()
        {
            if(attempted)return ready;attempted=true;
            for(int i=0;i<Names.Length;i++)
            {
                var m=Resources.Load<Material>("DropIt/PetrifiedCut/"+Names[i]+"-surface");
                if(!m||!m.shader||!m.shader.isSupported||m.shader.name!="Universal Render Pipeline/Lit"||
                    !m.GetTexture("_BaseMap")||!m.GetTexture("_BumpMap"))return false;
                paint[i]=m;
            }
            return ready=true;
        }
        internal void Calibrate(Transform frame,Transform whole,Transform[] shards)
        {
            if(calibrated)return;
            // Relative matrices, not absolute Y at the bottom of a 2 km tower.
            Matrix4x4 Up(Transform t)
            {
                var m=Matrix4x4.identity;
                for(;t&&t!=frame;t=t.parent)m=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)*m;
                return m.inverse;
            }
            meterToMesh[0]=Up(whole);
            for(int i=0;i<shards.Length;i++)meterToMesh[i+1]=Up(shards[i]);calibrated=true;
        }
        static Vector3 V(V3 v)=>new(v.x,v.y,v.z);
        static Vector2 UV(V3 q,V3 flat,int rock,int salt)
        {
            // Fixed world-scale projection per face; rear profile always uses XY.
            float ax=Mathf.Abs(flat.x),ay=Mathf.Abs(flat.y),az=Mathf.Abs(flat.z);
            Vector2 v=ay>az*1.12f&&ay>ax?new Vector2(q.x,q.z):ax>az*1.12f?new Vector2(q.z,q.y):new Vector2(q.x,q.y);
            // Oblique beds on sand and slate, chunk-independent phase everywhere.
            float pitch=rock==3?.22f:rock==0?.14f:rock==5?-.14f:.055f;
            return new Vector2((v.x+v.y*pitch)*.29f+rock*.341f+salt*.223f,
                (v.y-v.x*pitch)*.29f+rock*.117f+salt*.319f);
        }
        internal Skin Pack(List<LandmarkFace> faces,Matrix4x4 map,PetrifiedSeaMesh sea,int salt,string title)
        {
            int n=faces.Count*3;var pts=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];
            var ids=new List<int>[paint.Length];for(int i=0;i<ids.Length;i++)ids[i]=new List<int>();
            var nm=map.inverse.transpose;bool reverse=map.determinant<0;
            for(int i=0;i<faces.Count;i++)
            {
                int k=i*3;var f=faces[i];var flat=PetrifiedSeaMesh.FaceNormal(f);var bucket=ids[f.Mat];
                void Put(int ix,V3 q)
                {
                    pts[ix]=map.MultiplyPoint3x4(V(q));norm[ix]=nm.MultiplyVector(V(sea==null?flat:sea.Normal(f,q,flat))).normalized;
                    uv[ix]=UV(q,f.Part!=0?new V3(0,0,-1):flat,f.Mat,salt);
                }
                Put(k,f.A);Put(k+1,f.B);Put(k+2,f.C);bucket.Add(k);bucket.Add(k+(reverse?2:1));bucket.Add(k+(reverse?1:2));
            }
            var result=new Mesh{name=title,vertices=pts,uv=uv,normals=norm};var used=new List<Material>(6);
            int count=0;for(int i=0;i<ids.Length;i++)if(ids[i].Count>0)count++;result.subMeshCount=count;
            for(int i=0;i<ids.Length;i++)if(ids[i].Count>0){result.SetTriangles(ids[i],used.Count,false);used.Add(paint[i]);}
            result.RecalculateBounds();result.RecalculateTangents();result.UploadMeshData(true);
            return new Skin{Mesh=result,Materials=used.ToArray()};
        }
        internal Skin Bed(int key,int piece)
        {
            if(!calibrated||!ready||key<0)return null;
            return beds[key,piece+1]??=(Pack(SeaBedCut.Build(key,piece),meterToMesh[piece+1],null,key,"Řez podložím "+key+"/"+piece));
        }
        // Spread the one-time builds over the approach, with an immediate fallback
        // for restores/jumps. No per-frame work after these 96 shared meshes exist.
        internal void Warm()
        {
            if(!calibrated||!ready||warm>=beds.Length||lastWarmFrame==Time.frameCount)return;
            lastWarmFrame=Time.frameCount;
            int k=warm/(SeaBedCut.Pieces+1),piece=warm%(SeaBedCut.Pieces+1)-1;
            Bed(k,piece);warm++;
        }
        internal void Dispose(){foreach(var skin in beds)if(skin!=null&&skin.Mesh)Object.Destroy(skin.Mesh);}
    }
}

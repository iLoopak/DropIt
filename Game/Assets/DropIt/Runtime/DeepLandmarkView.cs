using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One streamed renderer / four materials across all three multi-storey
    // chambers. Mesh topology changes on entering a different landmark only.
    internal sealed class DeepLandmarkView
    {
        readonly DeepLandmarkMotion motion=new();
        readonly Material source;readonly bool reduced;
        GameObject root;Mesh mesh;Material[] paint;
        DeepLandmarkRoom current;bool bound;
        DeepLandmarkMesh authored;Vector3[] points;readonly float[] drawn={-1,-1,-1,-1};
        readonly DeepLandmarkMotion.Movement[] movement=new DeepLandmarkMotion.Movement[4];
        static readonly Color32[,] Colours={
            {new(45,76,88,255),new(49,151,154,255),new(180,234,222,255),new(242,176,87,255)},
            {new(82,51,63,255),new(181,104,75,255),new(244,215,155,255),new(117,205,186,255)},
            {new(52,36,64,255),new(133,76,95,255),new(232,155,92,255),new(255,215,123,255)}
        };
        internal DeepLandmarkView(Material baseMaterial,bool reduce){source=baseMaterial;reduced=reduce;}
        internal void Reset(){motion.Reset();for(int i=0;i<4;i++)drawn[i]=-1;}
        internal void Hit(Fall f,in Fall.Impact h)=>motion.Hit(f,h);
        void SetUp()
        {
            if(root)return;
            root=new GameObject("Podzemní řez",typeof(MeshFilter),typeof(MeshRenderer));
            mesh=new Mesh{name="Architektura otevřené šachty"};mesh.MarkDynamic();root.GetComponent<MeshFilter>().sharedMesh=mesh;
            paint=new Material[4];for(int i=0;i<4;i++)paint[i]=new Material(source);
            var mr=root.GetComponent<MeshRenderer>();mr.sharedMaterials=paint;
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Install(in DeepLandmarkRoom next)
        {
            SetUp();current=next;bound=true;authored=DeepLandmarkMesh.Build(next);
            var ids=new List<int>[] {new(),new(),new(),new()};points=new Vector3[authored.Faces.Count*3];
            for(int i=0;i<authored.Faces.Count;i++)
            {
                var f=authored.Faces[i];var tris=ids[f.Mat];int j=3*i;
                tris.Add(j);tris.Add(j+1);tris.Add(j+2);points[j]=Unity(f.A);points[j+1]=Unity(f.B);points[j+2]=Unity(f.C);
            }
            mesh.Clear();mesh.vertices=points;mesh.subMeshCount=4;
            int k=(int)next.Kind;
            for(int i=0;i<4;i++)
            {
                var c=Colours[k,i];var m=paint[i];
                if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);if(m.HasProperty("_Color"))m.SetColor("_Color",c);
                mesh.SetTriangles(ids[i],i,false);drawn[i]=-1;
            }
            root.transform.position=new Vector3(0,(float)next.Map.Tower.BedY(next.Rank),0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        static Vector3 Unity(V3 p)=>new(p.x,p.y,p.z);
        internal void Draw(Fall f,int first,int last,double now)
        {
            if(!DeepLandmarkRoom.Select(f,first,last,out var place)){if(root&&root.activeSelf)root.SetActive(false);return;}
            if(!bound||!current.EqualsLayout(place))Install(place);
            if(!root.activeSelf)root.SetActive(true);
            int mask=place.Mask(f),dirty=0;
            for(int p=0;p<4;p++)
            {
                float next=motion.Stroke(place,p,mask,now,reduced);
                if(drawn[p]==next)continue;
                drawn[p]=next;dirty|=1<<p;movement[p]=DeepLandmarkMotion.Prepare(place,p,authored.Pivots[p],next);
            }
            if(dirty==0)return;
            for(int i=0;i<authored.Faces.Count;i++)
            {
                var tri=authored.Faces[i];if((dirty&(1<<tri.Part))==0)continue;
                var move=movement[tri.Part];int j=i*3;
                points[j]=Unity(move.Apply(tri.A));points[j+1]=Unity(move.Apply(tri.B));points[j+2]=Unity(move.Apply(tri.C));
            }
            mesh.vertices=points;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        internal void Dispose()
        {
            if(root)Object.Destroy(root);if(mesh)Object.Destroy(mesh);
            if(paint!=null)foreach(var m in paint)if(m)Object.Destroy(m);
        }
    }
}

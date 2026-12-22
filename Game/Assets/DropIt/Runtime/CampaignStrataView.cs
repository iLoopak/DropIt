using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One streamed formation mesh plus one pooled keyed fragment. No colliders,
    // implicit currency, instantiated stock rooms or per-frame mesh rebuilding.
    internal sealed class CampaignStrataView
    {
        readonly GameObject root,fragment;
        readonly Mesh mesh,chip;
        readonly Material[] paint=new Material[4];
        readonly List<Vector3> pos=new(750);
        readonly List<int>[] idx={new(),new(),new(),new()};
        static readonly Color32[] Tints={new(52,142,137,255),new(187,121,70,255),new(54,158,168,255),
            new(132,101,55,255),new(191,165,129,255),new(151,168,175,255),new(218,175,112,255),
            new(134,182,154,255),new(100,104,144,255),new(79,142,158,255)};
        StrataSnapshot snap;int id=-1,mask=-1;double hitTime=-10;
        Vector3 chipAt;float side;readonly bool reduce;
        internal CampaignStrataView(Material original,bool reduceMotion)
        {
            reduce=reduceMotion;
            root=new GameObject("Nosná vrstva",typeof(MeshFilter),typeof(MeshRenderer));
            mesh=new Mesh{name="Znovupoužitelná konstrukce"};mesh.MarkDynamic();root.GetComponent<MeshFilter>().sharedMesh=mesh;
            for(int j=0;j<paint.Length;j++)paint[j]=new Material(original);
            Coat(0,new Color32(45,40,59,255));Coat(2,new Color32(240,155,67,255));Coat(3,new Color32(255,235,188,255));
            root.GetComponent<MeshRenderer>().sharedMaterials=paint;root.SetActive(false);
            fragment=new GameObject("Odlomený čep",typeof(MeshFilter),typeof(MeshRenderer));
            chip=new Mesh{name="Zkosený úlomek"};
            chip.vertices=new[]{new Vector3(-.15f,-.08f,-.08f),new Vector3(.14f,-.06f,-.09f),new Vector3(.08f,.13f,-.06f),new Vector3(-.02f,.01f,.14f)};
            chip.triangles=new[]{0,2,1,1,2,3,2,0,3,0,1,3};chip.RecalculateNormals();
            fragment.GetComponent<MeshFilter>().sharedMesh=chip;fragment.GetComponent<MeshRenderer>().sharedMaterial=paint[2];fragment.SetActive(false);
        }
        void Coat(int n,Color c){var m=paint[n];if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);if(m.HasProperty("_Color"))m.SetColor("_Color",c);}
        void Stroke(StrataDesign.Stroke rod)
        {
            Vector3 a=new(rod.Ax,rod.Ay,rod.Az),b=new(rod.Bx,rod.By,rod.Bz);
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis,Mathf.Abs(axis.z)<.91f?Vector3.forward:Vector3.up).normalized;
            var v=Vector3.Cross(axis,u);int n=rod.N,start=pos.Count;var ids=idx[rod.Mat];
            for(int t=0;t<2;t++)for(int k=0;k<n;k++){float z=k*(2*Mathf.PI/n);pos.Add((t==0?a:b)+(u*Mathf.Cos(z)+v*Mathf.Sin(z))*(t==0?rod.From:rod.To));}
            void Tri(int x,int y,int z){ids.Add(start+x);ids.Add(start+y);ids.Add(start+z);}
            for(int k=0;k<n;k++){int h=(k+1)%n;Tri(k,h,h+n);Tri(k,h+n,k+n);}
            for(int k=1;k+1<n;k++){Tri(0,k+1,k);Tri(n,n+k,n+k+1);}
        }
        internal void Hit(Fall f,in Fall.Impact h)
        {
            if(!h.Open||h.StrataBit==0||f.Strata is not StrataSnapshot s)return;
            int k=s.Map.IdAt(h.Storey);if(k<0)return;int n=(h.StrataBit>>(3*k))&7,p=n==1?0:n==2?1:2;
            chipAt=new Vector3((float)s.Map.Gates[k].PinX(p),(float)s.Map.Tower.BedY(h.Storey)+(float)Fall.Desk,-.1f);
            side=p==0?-1:p==2?1:((h.Storey&1)==0?-1:1);hitTime=h.Time;
        }
        internal void Draw(Fall f,int first,int last,double now)
        {
            var s=f.Strata as StrataSnapshot;int k=-1,bits=-1;
            if(s!=null){bits=s.Initial|f.NewStrata;k=s.Map.First(bits);if(k>=0){int rank=s.Map.Gates[k].Rank;if(rank<first||rank>last)k=-1;}}
            if(k!=id||mask!=bits||!ReferenceEquals(s,snap))
            {
                id=k;mask=bits;snap=s;root.SetActive(k>=0);
                if(k>=0){var g=s.Map.Gates[k];Coat(1,Tints[k]);root.transform.position=new Vector3(0,(float)s.Map.Tower.BedY(g.Rank),0);
                    pos.Clear();foreach(var sub in idx)sub.Clear();StrataDesign.Emit(g,bits,Stroke);
                    mesh.Clear();mesh.SetVertices(pos);mesh.subMeshCount=4;
                    for(int j=0;j<4;j++)mesh.SetTriangles(idx[j],j,false);mesh.RecalculateBounds();mesh.RecalculateNormals();}
            }
            float t=(float)(now-hitTime);bool on=s!=null&&f.State!=Fall.Phase.Aiming&&t>=0&&t<.62f;
            if(fragment.activeSelf!=on)fragment.SetActive(on);if(!on)return;
            float drift=reduce?.25f:1;fragment.transform.SetPositionAndRotation(chipAt+new Vector3(drift*side*t*.93f,.54f*t-2.15f*t*t,-.28f*t),
                Quaternion.Euler(drift*56*t,drift*29*t,drift*side*260*t));
        }
        internal void Reset(){hitTime=-10;if(fragment.activeSelf)fragment.SetActive(false);}
        internal void Dispose(){Object.Destroy(root);Object.Destroy(fragment);Object.Destroy(mesh);Object.Destroy(chip);foreach(var m in paint)Object.Destroy(m);}
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // A fitted facing on the existing slab's cut edge, not another collider.
    // Leave the actual weak intervals unplated. When the original shutter
    // opens, remove exactly the exposed 2.4m opening from this same facing.
    internal sealed class PracticeBeam
    {
        const float Front=-1.38f,Low=-.59f,High=-.07f;
        readonly GameObject plate;
        readonly Mesh mesh;
        readonly Material steel,hatch;
        readonly List<Vector3> vertices=new List<Vector3>(144);
        readonly List<int> metal=new List<int>(96), stripes=new List<int>(128);
        readonly List<Vector2> intervals=new List<Vector2>(TowerStack.Lanes+2);
        int mask;
        double shift;
        bool opened;
        internal bool Visible=>plate.activeInHierarchy;
        internal bool HasCollider=>plate.GetComponent<Collider>();
        internal int WeakMask=>mask;
        internal int TriangleCount=>metal.Count/3+stripes.Count/3;

        internal PracticeBeam(Transform carrier,Material basis)
        {
            plate=new GameObject("Zkouška / obklad hrany skutečné výztuhy",typeof(MeshFilter),typeof(MeshRenderer));
            plate.transform.SetParent(carrier,false);
            var view=plate.GetComponent<MeshRenderer>();
            steel=new Material(basis){name="Tmavý obklad výztuhy"};
            hatch=new Material(basis){name="Diagonální výstraha"};
            steel.SetColor("_BaseColor",new Color32(31,35,48,255));
            hatch.SetColor("_BaseColor",new Color32(252,202,120,255));
            view.sharedMaterials=new[]{steel,hatch};
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows=false;
            mesh=new Mesh{name="Zkouška / výztuha s reálnými spárami"};
            mesh.MarkDynamic();
            plate.GetComponent<MeshFilter>().sharedMesh=mesh;
        }

        internal void Bind(FloorModule floor)
        {
            mask=floor.WeakMask;shift=floor.WeakShift;
            opened=false;
            Rebuild(float.PositiveInfinity);
            plate.SetActive(true);
        }

        internal void Hide()=>plate.SetActive(false);

        internal void Open(float x)
        {
            if(opened||!Visible)return;
            opened=true;
            Rebuild(x);
        }

        void Rebuild(float hole)
        {
            intervals.Clear();vertices.Clear();metal.Clear();stripes.Clear();
            float start=-5.97f,edge=(float)TowerStack.SeamHalfWidth;
            for(int i=0;i<TowerStack.Lanes;i++)
            {
                if((mask&(1<<i))==0)continue;
                float seam=(float)(TowerStack.LaneX(i)+shift);
                Segment(start,seam-edge,hole);
                start=seam+edge;
            }
            Segment(start,5.97f,hole);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.subMeshCount=2;
            mesh.SetTriangles(metal,0);
            mesh.SetTriangles(stripes,1);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
        }

        internal bool IsSteel(float x)
        {
            foreach(var s in intervals)if(x>s.x&&x<s.y)return true;
            return false;
        }

        void Segment(float left,float right,float hole)
        {
            if(float.IsPositiveInfinity(hole)||hole+1.2f<=left||hole-1.2f>=right)Band(left,right);
            else {Band(left,Mathf.Max(left,hole-1.2f));Band(Mathf.Min(right,hole+1.2f),right);}
        }

        void Band(float left,float right)
        {
            if(right-left<.01f)return;
            intervals.Add(new Vector2(left,right));
            Quad(metal,new Vector3(left,Low,Front),new Vector3(left,High,Front),
                new Vector3(right,High,Front),new Vector3(right,Low,Front));
            Quad(metal,new Vector3(left,High,Front),new Vector3(left,High,-1.34f),
                new Vector3(right,High,-1.34f),new Vector3(right,High,Front));
            float z=Front-.001f;
            for(float q=left+.12f;q+.31f<=right-.08f;q+=.54f)
                Quad(stripes,new Vector3(q,Low+.09f,z),new Vector3(q+.16f,High-.09f,z),
                    new Vector3(q+.31f,High-.09f,z),new Vector3(q+.15f,Low+.09f,z));
        }

        void Quad(List<int> destination,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            destination.Add(n);destination.Add(n+1);destination.Add(n+2);
            destination.Add(n);destination.Add(n+2);destination.Add(n+3);
        }

        internal void Dispose()
        {
            Object.Destroy(plate);Object.Destroy(mesh);Object.Destroy(steel);Object.Destroy(hatch);
        }
    }
}

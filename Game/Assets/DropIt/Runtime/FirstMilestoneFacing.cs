using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Preview-only paint. Every gap and broken opening is read from the
    // real slab or impact; these marks have no colliders or gameplay hooks.
    internal sealed class FirstMilestoneFacing
    {
        sealed class Beam
        {
            readonly GameObject board;
            readonly Mesh mesh;
            readonly List<Vector3> v=new List<Vector3>(196);
            readonly List<int> metal=new List<int>(36),diagonal=new List<int>(128);
            public readonly FirstMilestone.Barrier Barrier;
            float shown= float.NaN;
            public bool Visible=>board.activeInHierarchy;
            public Beam(Transform parent,FirstMilestone.Barrier barrier,Material steel,Material amber)
            {
                Barrier=barrier;
                board=new GameObject("Viditelná výztuha / skutečná spára",typeof(MeshFilter),typeof(MeshRenderer));
                board.transform.SetParent(parent,false);
                var r=board.GetComponent<MeshRenderer>();
                r.sharedMaterials=new[]{steel,amber};
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                mesh=new Mesh{name="Přechodový obklad / R34"};mesh.MarkDynamic();
                board.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            public void Paint(Fall f,int first,int last)
            {
                int rank=Barrier.Rank;
                if(rank<first||rank>last){board.SetActive(false);return;}
                board.SetActive(true);
                float hole=float.PositiveInfinity;
                if(f.IsOpen(rank))for(int i=0;i<f.Count;i++)
                    if(f.Events[i].Floor==rank&&f.Events[i].Open){hole=(float)f.Events[i].X;break;}
                if(hole==shown)return;
                shown=hole;
                v.Clear();metal.Clear();diagonal.Clear();
                Cut(-5.96f,(float)Barrier.SeamFrom,hole);
                Cut((float)Barrier.SeamTo,5.96f,hole);
                mesh.Clear();mesh.SetVertices(v);mesh.subMeshCount=2;
                mesh.SetTriangles(metal,0);mesh.SetTriangles(diagonal,1);
                mesh.RecalculateBounds();mesh.RecalculateNormals();
            }
            void Cut(float a,float b,float hole)
            {
                if(float.IsPositiveInfinity(hole)||hole+1.2f<=a||hole-1.2f>=b)Stripe(a,b);
                else {Stripe(a,Mathf.Max(a,hole-1.2f));Stripe(Mathf.Min(b,hole+1.2f),b);}
            }
            void Stripe(float a,float b)
            {
                if(b-a<.014f)return;
                const float front=-1.396f;
                float slab=(float)Fall.SlabY(Barrier.Rank),low=slab-.58f,high=slab-.08f;
                Quad(metal,new Vector3(a,low,front),new Vector3(a,high,front),new Vector3(b,high,front),new Vector3(b,low,front));
                for(float x=a+.105f;x+.31f<b-.055f;x+=.52f)
                    Quad(diagonal,new Vector3(x,low+.09f,front-.004f),new Vector3(x+.15f,high-.09f,front-.004f),
                        new Vector3(x+.31f,high-.09f,front-.004f),new Vector3(x+.16f,low+.09f,front-.004f));
            }
            void Quad(List<int> sub,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int n=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                sub.Add(n);sub.Add(n+1);sub.Add(n+2);sub.Add(n);sub.Add(n+2);sub.Add(n+3);
            }
            public void Dispose(){Object.Destroy(mesh);Object.Destroy(board);}
        }
        readonly Beam[] beams;
        readonly FirstMilestone course;
        readonly bool reduce;
        readonly Material dark,stripes;
        readonly LineRenderer edge,ring,left,right;
        readonly Vector3 marker;
        float age;
        internal bool RingVisible=>edge.enabled;
        internal int VisibleBeams
        {
            get{int n=0;foreach(var b in beams)if(b.Visible)n++;return n;}
        }
        internal FirstMilestoneFacing(Transform parent,Material basis,Material amber,FirstMilestone layout,bool reducedMotion)
        {
            course=layout;reduce=reducedMotion;
            dark=new Material(basis){name="Drop It / tmavý nosník"};
            stripes=new Material(basis){name="Drop It / bezpečnostní pruh"};
            dark.SetColor("_BaseColor",new Color32(31,35,48,255));
            stripes.SetColor("_BaseColor",new Color32(255,195,99,255));
            beams=new[]{new Beam(parent,course.EntryBarrier,dark,stripes),new Beam(parent,course.TransitionBarrier,dark,stripes),
                new Beam(parent,course.ReceivingBarrier,dark,stripes)};
            LineRenderer Line(string name,Material m,float held,int n)
            {
                var l=PathRibbon.Create(name,m,held);l.transform.SetParent(parent,false);
                l.positionCount=n;return l;
            }
            edge=Line("Impuls · okraj značky",dark,.132f,33);
            ring=Line("Impuls · průlet",amber,.072f,33);
            left=Line("Skutečná hrana kapsy / vlevo",basis,.042f,2);
            right=Line("Skutečná hrana kapsy / vpravo",basis,.042f,2);
            marker=new Vector3((float)course.Approach,(float)(Fall.BottomAt(FirstMilestone.MarkerDepth)+Fall.BodyHalfHeight),-1.46f);
            Reset();
        }
        internal void Reset(){age=0;edge.enabled=ring.enabled=left.enabled=right.enabled=false;}
        internal void Present(FirstMilestone.Session s,(int first,int last) range,Vector3 washer,double dt)
        {
            foreach(var beam in beams)beam.Paint(s.Body,range.first,range.last);
            bool slot=s.StarterCompleted&&!s.Collected&&s.Body.State!=Fall.Phase.Stopped&&
                s.Body.OpenedCount<=FirstMilestone.Collect&&s.Body.Bottom>=Fall.BottomAt(FirstMilestone.MarkerDepth)&&
                FirstMilestone.Collect>=range.first&&FirstMilestone.Collect<=range.last;
            bool collecting=s.Collected&&s.Body.State==Fall.Phase.Falling&&!reduce&&age<.24f;
            edge.enabled=ring.enabled=slot||collecting;
            left.enabled=right.enabled=slot;
            if(!edge.enabled)return;
            var centre=marker;
            float radius=.40f;
            if(collecting)
            {
                float t=age/.24f;
                Vector3 end=new Vector3(washer.x,washer.y+.18f,marker.z);
                centre=Vector3.Lerp(marker,end,1-(1-t)*(1-t));
                radius*=(1+.3f*Mathf.Sin(t*Mathf.PI))*(1-.82f*t);
                age+=(float)dt;
            }
            for(int i=0;i<33;i++)
            {
                float a=i*Mathf.PI/16;
                Vector3 p=centre+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                edge.SetPosition(i,p);ring.SetPosition(i,p+Vector3.back*.012f);
            }
            if(slot)
            {
                Mark(left,-(float)FirstMilestone.Tolerance);
                Mark(right,(float)FirstMilestone.Tolerance);
            }
        }
        void Mark(LineRenderer l,float dx)
        {
            Vector3 p=marker+new Vector3(dx,-.58f,-.020f);
            l.SetPosition(0,p);l.SetPosition(1,p+Vector3.up*.29f);
        }
        internal void Dispose()
        {
            foreach(var b in beams)b.Dispose();
            Object.Destroy(edge.gameObject);Object.Destroy(ring.gameObject);
            Object.Destroy(left.gameObject);Object.Destroy(right.gameObject);
            Object.Destroy(dark);Object.Destroy(stripes);
        }
    }
}

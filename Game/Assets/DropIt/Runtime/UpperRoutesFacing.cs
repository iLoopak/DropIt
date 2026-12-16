using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Geometry-derived safety facing, clean silhouette and one matched prop.
    // Every object here is render-only. The solver already owns the contacts.
    internal sealed class UpperRoutesFacing
    {
        sealed class Face
        {
            public readonly int Rank;
            readonly GameObject board;
            readonly Mesh mesh;
            readonly List<Vector3> vertices=new List<Vector3>(200);
            readonly List<int> steel=new List<int>(36),hazard=new List<int>(120);
            readonly UpperMilestoneRoutes plan;
            float last=float.NaN;
            internal bool Visible=>board.activeInHierarchy;
            internal Face(Transform parent,UpperMilestoneRoutes plan,int rank,Material ink,Material stripe)
            {
                Rank=rank;this.plan=plan;
                board=new GameObject("Fill / actual upper gate "+rank,typeof(MeshFilter),typeof(MeshRenderer));
                board.transform.SetParent(parent,false);
                var renderer=board.GetComponent<MeshRenderer>();renderer.sharedMaterials=new[]{ink,stripe};
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                mesh=new Mesh{name="Physical upper seam facing"};mesh.MarkDynamic();
                board.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            internal void Present(Fall body,(int first,int last) range)
            {
                bool visible=Rank>=range.first&&Rank<=range.last;board.SetActive(visible);
                if(!visible)return;
                float hole=float.PositiveInfinity;
                if(body.IsOpen(Rank))for(int i=0;i<body.Count;i++)
                {var hit=body.Events[i];if(hit.Floor==Rank&&hit.Open){hole=(float)hit.X;break;}}
                if(last==hole)return;
                last=hole;vertices.Clear();steel.Clear();hazard.Clear();
                float from=-5.96f;
                for(int lane=0;lane<TowerStack.Lanes;lane++)if(plan.WeakLane(Rank,lane))
                {
                    float x=(float)plan.GateCentre(Rank,lane);
                    Cut(from,x-(float)TowerStack.SeamHalfWidth,hole);
                    from=Math.Max(from,x+(float)TowerStack.SeamHalfWidth);
                }
                Cut(from,5.96f,hole);
                mesh.Clear();mesh.SetVertices(vertices);mesh.subMeshCount=2;
                mesh.SetTriangles(steel,0);mesh.SetTriangles(hazard,1);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
            void Cut(float a,float b,float hole)
            {
                if(float.IsPositiveInfinity(hole)||hole+1.20f<=a||hole-1.20f>=b)Stripe(a,b);
                else {Stripe(a,Mathf.Max(a,hole-1.20f));Stripe(Mathf.Min(b,hole+1.20f),b);}
            }
            void Stripe(float a,float b)
            {
                if(b-a<.025f)return;
                float y=(float)Fall.SlabY(Rank),bottom=y-.59f,top=y-.08f;const float z=-1.396f;
                Quad(steel,new Vector3(a,bottom,z),new Vector3(a,top,z),new Vector3(b,top,z),new Vector3(b,bottom,z));
                for(float x=a+.105f;x+.31f<b-.055f;x+=.52f)
                    Quad(hazard,new Vector3(x,bottom+.09f,z-.004f),new Vector3(x+.15f,top-.09f,z-.004f),
                        new Vector3(x+.31f,top-.09f,z-.004f),new Vector3(x+.16f,bottom+.09f,z-.004f));
            }
            void Quad(List<int> list,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                list.Add(i);list.Add(i+1);list.Add(i+2);list.Add(i);list.Add(i+2);list.Add(i+3);
            }
            internal void Dispose(){Object.Destroy(mesh);Object.Destroy(board);}
        }
        readonly Face[] faces;
        readonly Material dark,warm,mint,cyan,lime;
        readonly LineRenderer edge,ring,left,right;
        readonly UpperMilestoneRoutes plan;
        readonly bool reduce;
        readonly Transform cart;
        readonly MeshRenderer cartSkin;
        readonly Vector3 cartHome;
        float collectAge;
        int lastCue=-1;
        internal bool MarkerVisible=>edge.enabled;
        internal bool CartVisible=>cart.gameObject.activeInHierarchy;
        internal int VisibleFaces
        {
            get{int n=0;foreach(var f in faces)if(f.Visible)n++;return n;}
        }
        internal UpperRoutesFacing(Transform root,UpperMilestoneRoutes route,Material cream,MeshFilter art,MeshRenderer paint,bool reduced)
        {
            plan=route;reduce=reduced;
            if(!art||!art.sharedMesh||!paint||paint.sharedMaterials.Length<1)throw new InvalidOperationException("Cart art missing.");
            Material Ink(string name,Color colour)
            {var m=new Material(cream){name=name};m.SetColor("_BaseColor",colour);return m;}
            dark=Ink("Upper routes / ink",new Color32(32,34,48,255));
            warm=Ink("Upper routes / amber",new Color32(255,172,78,255));
            mint=Ink("Upper routes / mint",new Color32(153,244,218,255));
            var boards=new List<Face>(route.Spring?12:route.Onward?8:5){new Face(root,plan,FirstMilestone.Entry,dark,warm),
                new Face(root,plan,FirstMilestone.Transition,dark,warm),new Face(root,plan,UpperMilestoneRoutes.Split,dark,warm),
                new Face(root,plan,UpperMilestoneRoutes.Merge,dark,mint),new Face(root,plan,UpperMilestoneRoutes.Receiving,dark,warm)};
            if(route.Onward)
            {
                cyan=Ink("Upper routes / cyan transfer",new Color32(115,223,255,255));
                boards.Add(new Face(root,plan,UpperTransferLeg.Gate,dark,cyan));
                boards.Add(new Face(root,plan,UpperTransferLeg.Lip,dark,cyan));
                boards.Add(new Face(root,plan,UpperTransferLeg.Stop,dark,cyan));
            }
            if(route.Spring)
            {
                lime=Ink("Upper routes / charged service steel",new Color32(205,241,125,255));
                boards.Add(new Face(root,plan,UpperSpringLeg.Fork,dark,lime));
                boards.Add(new Face(root,plan,UpperSpringLeg.Shelf,dark,warm));
                boards.Add(new Face(root,plan,UpperSpringLeg.Rail,dark,lime));
                boards.Add(new Face(root,plan,UpperSpringLeg.Stop,dark,lime));
            }
            faces=boards.ToArray();
            LineRenderer Line(string name,Material m,float width,int n)
            {var r=PathRibbon.Create(name,m,width);r.transform.SetParent(root,false);r.positionCount=n;return r;}
            edge=Line("Upper routes / outline",dark,.155f,33);
            ring=Line("Upper routes / pickup",warm,.091f,33);
            left=Line("Upper routes / actual left edge",cream,.048f,2);
            right=Line("Upper routes / actual right edge",cream,.048f,2);
            cart=new GameObject("Upper routes / measured cart sweep").transform;
            cart.SetParent(root,false);
            var mount=new GameObject("Conference cart · fitted to physical fixture").transform;mount.SetParent(cart,false);
            var piece=new GameObject("Media_Camera",typeof(MeshFilter),typeof(MeshRenderer));
            piece.transform.SetParent(mount,false);piece.transform.localRotation=art.transform.rotation;
            piece.GetComponent<MeshFilter>().sharedMesh=art.sharedMesh;
            cartSkin=piece.GetComponent<MeshRenderer>();cartSkin.sharedMaterials=paint.sharedMaterials;
            var bounds=cartSkin.bounds;var size=bounds.size;
            if(size.x<.4f||size.y<.4f||size.z<.3f)throw new InvalidOperationException("Cart art has no usable visible bounds.");
            // Same approved Blender mesh as BoardLink, as a waist-high cart
            // fitting the stock desk sweep between these two real player lines.
            var scale=new Vector3(2.22f/size.x,(float)Fall.Desk/size.y,1.10f/size.z);
            mount.localScale=scale;
            mount.localPosition=-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),scale);
            cartHome=new Vector3((float)plan.Deck[UpperMilestoneRoutes.Cart].FixtureX,(float)Fall.SlabY(UpperMilestoneRoutes.Cart),-.01f);
            cart.localPosition=cartHome;cart.gameObject.SetActive(false);
            Reset();
        }
        internal void Reset(){lastCue=-1;collectAge=0;edge.enabled=ring.enabled=left.enabled=right.enabled=false;}
        internal void Present(UpperMilestoneRoutes.Session run,(int first,int last) range,Vector3 washer,double dt,double rest)
        {
            foreach(var face in faces)face.Present(run.Body,range);
            int upcoming=run.UpcomingMarker,current=run.CurrentOffer;
            if(current!=lastCue){lastCue=current;collectAge=0;}
            bool showCollection=current>=0&&!reduce&&collectAge<.24f;
            int display=showCollection?current:upcoming;
            bool live=display>=0;
            var centre=Vector3.zero;
            if(live)
            {
                int side=display>=2?run.Route:0;
                float marker=(float)(plan.MarkerBottom(display)+Fall.BodyHalfHeight);
                var offset=showCollection?(float)run.CueX(current):(float)plan.MarkerX(display,side);
                centre=new Vector3(offset,marker,-1.47f);
                live=showCollection||Mathf.Abs(washer.y-marker)<12f&&(display<2||side!=0);
            }
            edge.enabled=ring.enabled=live;left.enabled=right.enabled=live&&!showCollection;
            if(live)
            {
                ring.sharedMaterial=display==UpperTransferLeg.Cue?cyan:display==2?mint:warm;
                float radius=display==1||display==UpperTransferLeg.Cue ? .54f : .48f;
                if(showCollection)
                {
                    float t=collectAge/.24f;
                    centre=Vector3.Lerp(centre,new Vector3(washer.x,washer.y+.18f,centre.z),1-(1-t)*(1-t));
                    radius*=(1+.29f*Mathf.Sin(t*Mathf.PI))*(1-.82f*t);collectAge+=(float)dt;
                }
                for(int i=0;i<33;i++)
                {
                    float a=i*Mathf.PI/16;
                    Vector3 p=centre+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                    edge.SetPosition(i,p);ring.SetPosition(i,p+Vector3.back*.012f);
                }
                if(left.enabled){Tick(left,centre,-(float)UpperMilestoneRoutes.Reach);Tick(right,centre,(float)UpperMilestoneRoutes.Reach);}
            }
            bool visible=UpperMilestoneRoutes.Cart>=range.first&&UpperMilestoneRoutes.Cart<=range.last;
            if(visible)
            {
                float u=run.CartHit?Mathf.SmoothStep(0,1,(float)((run.Body.Time+rest-run.CartHitTime)/.44)):0;
                float sign=Mathf.Sign((float)run.CartContactX-cartHome.x);
                if(sign==0)sign=-plan.CartSide;
                cart.localPosition=cartHome+new Vector3(-sign*.51f*u,.32f*u,.59f*u);
                cart.localRotation=Quaternion.Euler(12*u,-sign*16*u,sign*79*u);
                cart.localScale=Vector3.one;
            }
            cart.gameObject.SetActive(visible);
            if(visible&&run.CartHit)
            {
                float lift=cartHome.y+.008f-cartSkin.bounds.min.y;
                if(lift>0)cart.localPosition+=Vector3.up*lift;
            }
        }
        static void Tick(LineRenderer l,Vector3 c,float side)
        {
            Vector3 p=c+new Vector3(side,-.75f,-.020f);
            l.SetPosition(0,p);l.SetPosition(1,p+Vector3.up*.29f);
        }
        internal void Dispose()
        {
            foreach(var face in faces)face.Dispose();
            Object.Destroy(edge.gameObject);Object.Destroy(ring.gameObject);Object.Destroy(left.gameObject);Object.Destroy(right.gameObject);
            Object.Destroy(cart.gameObject);Object.Destroy(dark);Object.Destroy(warm);Object.Destroy(mint);
            if(cyan)Object.Destroy(cyan);
            if(lime)Object.Destroy(lime);
        }
    }
}

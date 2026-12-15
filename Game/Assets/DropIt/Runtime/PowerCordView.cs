using System;
using UnityEngine;
using UnityEngine.Rendering;
using V=DropIt.PowerCordShape.V;
using Slab=DropIt.PowerCordShape.Slab;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal sealed class PowerCordView
    {
        const int Sides=8;
        static readonly Vector3 LocalPort=new Vector3(1.026f,.32f,.11f);
        readonly Transform machine,socket,plug;
        readonly Mesh tube;
        readonly MeshRenderer rubber;
        readonly Slab[] bands=new Slab[8]; // finite 2.48m tail can only need nearby slabs
        readonly V[] samples=new V[PowerCordShape.Knots], route=new V[PowerCordShape.RouteCapacity];
        readonly Vector3[] vertices=new Vector3[PowerCordShape.RouteCapacity*Sides],
            normals=new Vector3[PowerCordShape.RouteCapacity*Sides];
        readonly float[] c=new float[Sides],s=new float[Sides];
        readonly bool quietCord=Array.IndexOf(Environment.GetCommandLineArgs(),"-reducedMotion")>=0;
        int live, bandCount;
        public bool Seated {get; private set;}
        public bool Reeled {get; private set;}
        public bool Visible=>live>1;
        public Vector3 Socket=>socket.position;
        public Vector3 Plug=>plug.position;
        public Vector3 Port=>machine.TransformPoint(LocalPort);
        public float Length=>PowerCordShape.Arc(route,live);
        public bool AllClear
        {
            get
            {
                for(int i=1;i<live;i++)
                    if(!PowerCordShape.Clear(route[i-1],route[i],bands,bandCount,.075f))return false;
                return !Visible||PowerCordShape.Clear(From(plug.position),
                    From(plug.position+plug.forward*PowerCordShape.PlugReach),bands,bandCount,PowerCordShape.PlugRadius);
            }
        }

        public PowerCordView(Transform washer)
        {
            machine=washer;
            var shell=Part.Find(machine,"Washer_Body").GetComponent<Renderer>().sharedMaterial;
            var black=Paint(shell,"Matte black cable",new Color32(24,25,27,255),.17f);
            var grip=Paint(shell,"Moulded strain relief",new Color32(43,47,51,255),.14f);
            var ceramic=Paint(shell,"Launcher socket face",new Color32(235,220,192,255),.29f);
            var metal=Paint(shell,"Launcher mount",new Color32(99,104,111,255),.16f);
            var brass=Paint(shell,"Toy plug contacts",new Color32(193,162,100,255),.32f);
            var block=ChamferedBox();

            Piece(machine,block,"Cord grommet",new Vector3(.999f,.32f,.11f),new Vector3(.117f,.164f,.161f),black);
            Piece(machine,block,"Cord entry collar",new Vector3(1.052f,.32f,.11f),new Vector3(.090f,.114f,.111f),grip);

            socket=new GameObject("Carriage outlet (art only)").transform;
            Piece(socket,block,"Carriage mounting shoe",new Vector3(-.06f,-.163f,.12f),new Vector3(.33f,.238f,.19f),metal);
            Piece(socket,block,"Outlet case",new Vector3(0,0,.001f),new Vector3(.391f,.344f,.158f),metal);
            Piece(socket,block,"Ivory outlet face",new Vector3(0,0,-.076f),new Vector3(.351f,.309f,.050f),ceramic);
            for(int j=-1;j<=1;j+=2)
                Piece(socket,block,"Dark contact recess",new Vector3(j*.060f,.011f,-.105f),new Vector3(.039f,.063f,.014f),black);

            plug=new GameObject("Detached two-pin toy plug").transform;
            Piece(plug,block,"Moulded plug",new Vector3(0,0,.107f),new Vector3(.247f,.187f,.154f),black);
            Piece(plug,block,"Quiet grip stripe",new Vector3(0,.067f,.109f),new Vector3(.255f,.044f,.100f),grip);
            Piece(plug,block,"Plug tail boot",new Vector3(0,0,.025f),new Vector3(.120f,.114f,.077f),grip);
            for(int j=-1;j<=1;j+=2)
                Piece(plug,block,"Blunt toy pin",new Vector3(j*.060f,.010f,.218f),new Vector3(.024f,.041f,.097f),brass);

            var hose=new GameObject("Finite black power cord",typeof(MeshFilter),typeof(MeshRenderer));
            tube=new Mesh{name="Pooled cord sleeve"};
            tube.MarkDynamic();
            var indices=new int[(PowerCordShape.RouteCapacity-1)*Sides*6];
            int k=0;
            for(int a=0;a<PowerCordShape.RouteCapacity-1;a++)
            for(int b=0;b<Sides;b++)
            {
                int i=a*Sides+b, j=a*Sides+(b+1)%Sides;
                indices[k++]=i;indices[k++]=j;indices[k++]=i+Sides;
                indices[k++]=j;indices[k++]=j+Sides;indices[k++]=i+Sides;
            }
            tube.vertices=vertices;tube.normals=normals;tube.triangles=indices;
            hose.GetComponent<MeshFilter>().sharedMesh=tube;
            rubber=hose.GetComponent<MeshRenderer>();
            rubber.sharedMaterial=black;
            rubber.shadowCastingMode=ShadowCastingMode.Off;
            rubber.receiveShadows=false;
            for(int i=0;i<Sides;i++)
            {
                float a=i*2*Mathf.PI/Sides;c[i]=Mathf.Cos(a);s[i]=Mathf.Sin(a);
            }
            Reset();
        }
        public void Reset()
        {
            live=bandCount=0;Seated=Reeled=false;
            rubber.enabled=false;plug.gameObject.SetActive(false);
        }

        public void Draw(Fall sim,double rest,bool still,float lastSpeed)
        {
            bool aiming=sim.State==Fall.Phase.Aiming, stopped=sim.State==Fall.Phase.Stopped;
            float aim=(float)sim.AimX;
            var home=To(PowerCordShape.SocketTail(aim));
            socket.position=home+Vector3.forward*.294f;
            // Keep the socket on the rail after release; the camera leaves
            // it behind. Never drag a second plug/socket down with the washer.
            socket.gameObject.SetActive(aiming||sim.Depth<17);
            Vector3 at=Port;
            V start=From(at), normal=From(machine.right);
            var wanted=PowerCordShape.Plug(start,normal,aim,(float)sim.Time,aiming,stopped,(float)rest,
                stopped?lastSpeed:(float)sim.Velocity,still||quietCord);
            double now=sim.Time+rest;
            FindBands(sim,at.y,now);
            live=PowerCordShape.Build(start,normal,wanted,bands,bandCount,samples,route,
                out var actual,out bool reeled);
            Seated=Visible&&actual.Seated;
            Reeled=reeled;
            rubber.enabled=Visible;plug.gameObject.SetActive(Visible);
            if(!Visible)return;
            plug.SetPositionAndRotation(To(actual.Tail),
                Quaternion.LookRotation(To(actual.Forward),new Vector3(0,.89f,.45f)));
            DrawTube();
        }
        void FindBands(Fall sim,float portY,double now)
        {
            bandCount=0;
            // This tail cannot structurally span 2×6m. Limit reads to the
            // actually reachable Y band, not global vertices/scene counts.
            const float horizon=PowerCordShape.MaxLength+PowerCordShape.PlugReach+.85f;
            int first=Math.Max(0,(int)Math.Floor((-portY-horizon)/Fall.Spacing));
            int last=Math.Min(sim.LowestAuthoredFloor,(int)Math.Ceiling((-portY+horizon)/Fall.Spacing));
            for(int floor=first;floor<=last;floor++)
            {
                bool open=false;float x=0;
                if(sim.IsOpen(floor))
                    for(int i=sim.Count-1;i>=0;i--)
                    {
                        var hit=sim.Events[i];
                        if(hit.IsFixture)continue;
                        if(hit.Storey<floor)break;
                        if(hit.Storey!=floor)continue;
                        // The solver opens first; the visible intact tile
                        // falls just after. Do not thread anything before then.
                        if(hit.Open&&hit.Time+ImpactChoreography.OpenAt<=now){open=true;x=(float)hit.X;}
                        break;
                    }
                float top=(float)Fall.SlabY(floor);
                bands[bandCount++]=new Slab(top-.71f,top+.018f,x,RubbleCourse.HalfHole,open);
            }
        }
        void DrawTube()
        {
            Vector3 lo=To(route[0]),hi=lo;
            Vector3 basis=Vector3.right;
            for(int i=0;i<live;i++)
            {
                var point=To(route[i]);
                var tangent=(To(route[Math.Min(live-1,i+1)])-To(route[Math.Max(0,i-1)])).normalized;
                basis-=Vector3.Dot(basis,tangent)*tangent;
                if(basis.sqrMagnitude<.0005f)basis=Vector3.Cross(tangent,Vector3.forward);
                if(basis.sqrMagnitude<.0005f)basis=Vector3.Cross(tangent,Vector3.up);
                basis.Normalize();
                var bin=Vector3.Cross(tangent,basis).normalized;
                for(int j=0;j<Sides;j++)
                {
                    var n=basis*c[j]+bin*s[j];
                    normals[i*Sides+j]=n;
                    vertices[i*Sides+j]=point+n*PowerCordShape.TubeRadius;
                }
                lo=Vector3.Min(lo,point);hi=Vector3.Max(hi,point);
            }
            // Entire fixed index buffer; unused rings collapse to a point.
            for(int i=live*Sides;i<vertices.Length;i++)
                vertices[i]=To(route[live-1]);
            tube.vertices=vertices;tube.normals=normals;
            tube.bounds=new Bounds((lo+hi)*.5f,hi-lo+Vector3.one*.20f);
        }
        static V From(Vector3 v)=>new V(v.x,v.y,v.z);
        static Vector3 To(V a)=>new Vector3(a.X,a.Y,a.Z);
        static Material Paint(Material source,string name,Color colour,float rough)
        {
            var ret=new Material(source){name=name};
            ret.SetColor("_BaseColor",colour);ret.SetFloat("_Metallic",0);
            ret.SetFloat("_Smoothness",rough);ret.SetColor("_EmissionColor",Color.black);
            return ret;
        }
        static void Piece(Transform parent,Mesh mesh,string name,Vector3 pos,Vector3 scale,Material colour)
        {
            var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            item.transform.SetParent(parent,false);item.transform.localPosition=pos;item.transform.localScale=scale;
            item.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=item.GetComponent<MeshRenderer>();r.sharedMaterial=colour;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
        static Mesh ChamferedBox()
        {
            // Simplified moulded toy shapes. No mains/electrical design.
            Vector2[] outline={
                new Vector2(-.37f,-.50f),new Vector2(.37f,-.50f),new Vector2(.50f,-.37f),new Vector2(.50f,.37f),
                new Vector2(.37f,.50f),new Vector2(-.37f,.50f),new Vector2(-.50f,.37f),new Vector2(-.50f,-.37f)};
            int n=outline.Length;
            var p=new Vector3[n*2];
            var bi=new System.Collections.Generic.List<int>();
            for(int i=0;i<n;i++)
            {
                p[i]=new Vector3(outline[i].x,outline[i].y,-.5f);
                p[n+i]=new Vector3(outline[i].x,outline[i].y,.5f);
                int j=(i+1)%n;
                bi.AddRange(new[]{i,j,n+i,j,n+j,n+i});
                if(i>0&&i<n-1)bi.AddRange(new[]{0,i+1,i,n,n+i,n+i+1});
            }
            var m=new Mesh{name="Toy connector chamfers",vertices=p,triangles=bi.ToArray()};
            m.RecalculateNormals();return m;
        }
    }
}

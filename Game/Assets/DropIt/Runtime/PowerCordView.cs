using System;
using UnityEngine;
using UnityEngine.Rendering;
using V=DropIt.PowerCordShape.V;
using Slab=DropIt.PowerCordShape.Slab;

namespace DropIt
{
    internal sealed class PowerCordView
    {
        const int Sides=8;
        readonly Transform casing,socket,plug;
        readonly Camera lens;
        readonly Mesh tube,block;
        readonly Material[] paint;
        readonly MeshRenderer rubber;
        Slab[] bands=Array.Empty<Slab>();
        float[] apertureX=Array.Empty<float>();
        double[] opensAt=Array.Empty<double>();
        readonly V[] route=new V[PowerCordShape.RouteCapacity];
        readonly Vector3[] vertices=new Vector3[PowerCordShape.RouteCapacity*Sides],
            normals=new Vector3[PowerCordShape.RouteCapacity*Sides];
        readonly float[] c=new float[Sides],s=new float[Sides];
        readonly bool quietCord=Array.IndexOf(Environment.GetCommandLineArgs(),"-reducedMotion")>=0;
        int live, bandCount, seenContacts, launchRings;
        ExcursionCourse.Flight detached;
        public bool Seated {get; private set;}
        public bool Attached {get; private set;}
        public bool Visible=>live>1;
        public int Rings=>live;
        public int OpenPasses {get; private set;}
        public int BlockedBy {get; private set;}
        public Vector3 Socket=>socket.position;
        public Vector3 Plug=>plug.position;
        public Vector3 Port=>casing.TransformPoint(To(PowerCordShape.Rear.PortLocal));
        PowerCordShape.Rear Case=>new PowerCordShape.Rear(From(casing.position),From(casing.right),From(casing.up),From(casing.forward));
        public float TerminalRearGap=>Case.Local(From(Port)).Z-PowerCordShape.Rear.BoxBack-PowerCordShape.TubeRadius;
        public float Length {get; private set;}
        public float Payout {get; private set;}
        public bool AllClear
        {
            get
            {
                var body=Case;
                for(int i=1;i<live;i++)
                    if(!PowerCordShape.Clear(route[i-1],route[i],bands,bandCount,.075f)||!body.Clears(route[i-1],route[i]))return false;
                return true;
            }
        }

        public PowerCordView(Transform washerArtFrame,Camera camera,bool releaseWithView=false)
        {
            casing=washerArtFrame;lens=camera;
            var shell=Part.Find(casing,"Washer_Body").GetComponent<Renderer>().sharedMaterial;
            var black=Paint(shell,"Matte black cable",new Color32(24,25,27,255),.17f);
            var grip=Paint(shell,"Moulded strain relief",new Color32(43,47,51,255),.14f);
            var ceramic=Paint(shell,"Launcher socket face",new Color32(235,220,192,255),.29f);
            var metal=Paint(shell,"Launcher mount",new Color32(99,104,111,255),.16f);
            var brass=Paint(shell,"Toy plug contacts",new Color32(193,162,100,255),.32f);
            block=ChamferedBox();
            if(releaseWithView)paint=new[]{black,grip,ceramic,metal,brass};

            var port=To(PowerCordShape.Rear.PortLocal);
            Piece(casing,block,"Rear casing grommet",new Vector3(port.x,port.y,.813f),new Vector3(.159f,.166f,.094f),black);
            Piece(casing,block,"Rear strain relief",new Vector3(port.x,port.y,.886f),new Vector3(.109f,.112f,.146f),grip);

            socket=new GameObject("Carriage outlet (art only)").transform;
            Piece(socket,block,"Carriage mounting shoe",new Vector3(-.06f,-.163f,.12f),new Vector3(.33f,.238f,.19f),metal);
            Piece(socket,block,"Outlet case",new Vector3(0,0,.001f),new Vector3(.391f,.344f,.158f),metal);
            Piece(socket,block,"Ivory outlet face",new Vector3(0,0,-.076f),new Vector3(.351f,.309f,.050f),ceramic);
            for(int j=-1;j<=1;j+=2)
                Piece(socket,block,"Dark contact recess",new Vector3(j*.060f,.011f,-.105f),new Vector3(.039f,.063f,.014f),black);

            plug=new GameObject("Seated roof connector · set dressing").transform;
            Piece(plug,block,"Moulded plug",new Vector3(0,0,.107f),new Vector3(.247f,.187f,.154f),black);
            Piece(plug,block,"Quiet grip stripe",new Vector3(0,.067f,.109f),new Vector3(.255f,.044f,.100f),grip);
            Piece(plug,block,"Plug tail boot",new Vector3(0,0,.025f),new Vector3(.120f,.114f,.077f),grip);
            for(int j=-1;j<=1;j+=2)
                Piece(plug,block,"Blunt toy pin",new Vector3(j*.060f,.010f,.218f),new Vector3(.024f,.041f,.097f),brass);

            // The plugged connector stays at the outlet. Two graphics-only
            // cheeks suggest a compact pay-out guide on the launch beam.
            Piece(socket,block,"Pay-out guide base",new Vector3(.199f,-.129f,-.01f),new Vector3(.25f,.19f,.17f),metal);
            Piece(socket,block,"Pay-out guide cheek",new Vector3(.228f,-.15f,-.071f),new Vector3(.091f,.152f,.136f),grip);
            var hose=new GameObject("Windowed continuous black power cord",typeof(MeshFilter),typeof(MeshRenderer));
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
        internal void Dispose()
        {
            if(paint==null)return;
            UnityEngine.Object.Destroy(tube);UnityEngine.Object.Destroy(block);
            foreach(var material in paint)UnityEngine.Object.Destroy(material);
        }

        public void Reset()
        {
            live=bandCount=seenContacts=OpenPasses=launchRings=0;detached=null;
            socket.gameObject.SetActive(true);plug.gameObject.SetActive(true);BlockedBy=-1;Seated=Attached=false;
            Payout=Length=0;
            Array.Fill(opensAt,double.PositiveInfinity);
            rubber.enabled=false;
        }

        public void Draw(Fall sim,double rest,bool still)
        {
            if(sim.OutsideFlight!=null)
            {
                var flight=sim.OutsideFlight;double age=sim.Time-flight.Start;
                if(!ReferenceEquals(detached,flight)){detached=flight;launchRings=live;}
                // Pay-out runs from roof toward rear grommet. Recoil removes
                // the trailing sleeve along that *same* last lawful route;
                // it never follows the washer outside, redraws through a wall
                // or leaves a cable attached to the receiver.
                Attached=false;
                live=quietCord||still||!sim.InExcursion||age>=.34?0:Math.Min(launchRings,(int)Math.Ceiling(launchRings*(1-age/.34)*(1-age/.34)));
                rubber.enabled=Visible;if(Visible)DrawTube();
                if(!sim.InExcursion){socket.gameObject.SetActive(false);plug.gameObject.SetActive(false);}
                return;
            }
            bool aiming=sim.State==Fall.Phase.Aiming;
            double now=sim.Time+rest;
            var home=To(PowerCordShape.SocketTail((float)sim.AimX));
            if(sim.LaunchRank>0)home.y=(float)sim.LaunchBottom+2.04f;
            socket.position=home+Vector3.forward*.294f;
            plug.SetPositionAndRotation(home,Quaternion.identity);
            Seated=true;
            // Top hardware never moves below the top rail. Frustum culling
            // handles the two roof pieces; the tube only uploads a local band.
            float centre=(lens.transform.position+lens.transform.forward*34).y;
            float range=lens.orthographicSize+3.0f;
            FindBands(sim,now);
            var rear=Case;
            var plan=PowerCordShape.Build(From(home),rear.Terminal,From(casing.forward),(float)now,aiming||still||quietCord,
                bands,bandCount,centre-range,centre+range,route,rear);
            live=plan.Rings;Length=plan.Metres;Attached=plan.Attached;OpenPasses=plan.OpenPasses;BlockedBy=plan.BlockedBy;
            Payout=aiming?Length:Math.Max(Payout,Length);
            rubber.enabled=Visible;
            if(Visible)DrawTube();
        }
        internal void RevealServicePracticeAperture(Fall sim)
        {
            int brace=Fall.ServicePracticeSession.Brace;
            if(sim.Stack?.IsServiceShortPractice!=true||!sim.IsOpen(brace))return;
            RevealServiceAperture(brace,(float)sim.X,sim);
        }
        internal void RevealServiceAperture(int brace,float x,Fall sim)
        {
            // A service hatch is opened by the latch, not by a second hit.
            // Explicitly feed the same visual opening to the roof cord.
            FindBands(sim,sim.Time);
            opensAt[brace]=sim.Time;
            apertureX[brace]=x;
        }
        void FindBands(Fall sim,double now)
        {
            int count=sim.LowestAuthoredFloor+1;
            if(bands.Length!=count)
            {
                bands=new Slab[count];opensAt=new double[count];apertureX=new float[count];
                Array.Fill(opensAt,double.PositiveInfinity);seenContacts=0;
            }
            if(seenContacts>sim.Count){Array.Fill(opensAt,double.PositiveInfinity);seenContacts=0;}
            while(seenContacts<sim.Count)
            {
                var hit=sim.Events[seenContacts++];
                if(hit.IsFixture||!hit.Open||!sim.IsOpen(hit.Floor)||hit.Floor<0||hit.Floor>=count)continue;
                if(double.IsFinite(opensAt[hit.Floor]))continue; // first geometrical opening owns the hole
                opensAt[hit.Floor]=hit.Time+ImpactChoreography.OpenAt;
                apertureX[hit.Floor]=(float)hit.X;
            }
            int first=sim.LaunchRank;bandCount=count-first;
            for(int i=first;i<count;i++)
            {
                float top=(float)(sim.Stack?.BedY(i)??Fall.SlabY(i));
                bands[i-first]=new Slab(top-.71f,top+.018f,apertureX[i],RubbleCourse.HalfHole,opensAt[i]<=now);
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

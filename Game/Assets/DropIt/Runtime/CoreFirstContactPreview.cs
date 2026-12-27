using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Scoped to the already-existing core renderer while the real stop is
    // held. Identical world bounds/depth and occlusion, no canvas or colliders.
    internal sealed class CoreFirstContactPreview
    {
        const string Resource="DropItCoreFirstContact/";
        readonly CoreFirstContactGate gate=new();
        readonly Shader shader;
        readonly Texture2D picture;
        readonly Vector3 printRight,printUp;
        readonly Vector3 radius=new((float)CampaignCoreShape.RadiusX,(float)CampaignCoreShape.RadiusY,
            (float)CampaignCoreShape.RadiusZ);
        static readonly int Main=Shader.PropertyToID("_CorePrint"),Centre=Shader.PropertyToID("_CoreCentre"),
            AxisR=Shader.PropertyToID("_CoreRight"),AxisU=Shader.PropertyToID("_CoreUp"),
            Tint=Shader.PropertyToID("_BaseColor"),Emission=Shader.PropertyToID("_EmissionColor");

        MeshFilter liveCore,liveRear;
        Mesh stockCore,stockRear;
        MeshRenderer coreRenderer,rearRenderer;
        Material[] oldCoat,oldRear,newCoat,newRear;
        Material ink;
        bool wroteLog;
        CoreFirstContactPreview(Shader shader,Texture2D picture)
        {
            this.shader=shader;this.picture=picture;
            var cameraRotation=Quaternion.Euler(4,-9,0);
            printRight=cameraRotation*Vector3.right/10.4f;
            printUp=cameraRotation*Vector3.up/4.8f;
        }
        internal static CoreFirstContactPreview Open(string[] args,bool live,bool campaign,bool nonStandard)
        {
            if(!CoreFirstContactGate.Requested(args,live,campaign,nonStandard))return null;
            var shader=Resources.Load<Shader>(Resource+"CoreFirstContact");
            var picture=Resources.Load<Texture2D>(Resource+"CoreFirstContactPrint");
            if(!shader||!shader.isSupported||!picture||picture.width!=1248||picture.height!=576)
            {
                Debug.LogWarning("DROPIT CORE LOOK unavailable: stock target retained.");
                return null;
            }
            return new CoreFirstContactPreview(shader,picture);
        }
        internal void Committed(Core51Outcome verdict,Fall sim,in CampaignCoreHit hit,long settledAttempt)
            =>gate.Accept(verdict,sim,in hit,settledAttempt);
        internal void Draw(Fall sim,double rest,Camera camera,Miniature scene,long settledAttempt)
        {
            if(!gate.Settled(sim,rest,settledAttempt)||!camera||!camera.orthographic||scene==null)
            { Unmount();return; }
            int rank=gate.Rank;
            int capRank=sim.Stack.Campaign.CoreCeiling;
            if(!scene.HasStructuralSlab(capRank)||!scene.HasFracturedSlab(capRank)||
                scene.HasStructuralSlab(rank)||!scene.TryCoreFirstContact(rank,out var core,out var rear)||
                Quaternion.Angle(camera.transform.rotation,Quaternion.Euler(4,-9,0))>.12f)
            { Unmount();return; }
            var rend=core.GetComponent<MeshRenderer>();
            if(!rend||!rend.enabled||!core.gameObject.activeInHierarchy)
            { Unmount();return; }
            var centre=new Vector3(0,(float)(Fall.SlabY(rank)+CampaignCoreShape.CentreY),0);
            float cap=(float)Fall.SlabY(capRank);
            if(!Fits(camera,rend.bounds,centre,cap))
            { Unmount();return; }
            if(core==liveCore&&core.sharedMesh==stockCore&&rear==liveRear&&
                (!rear||rear.sharedMesh==stockRear))return;
            Unmount();
            Mount(core,rend,rear,centre);
        }
        bool Fits(Camera camera,Bounds box,Vector3 centre,float cap)
        {
            // Certificate tolerance matches the imported core's validated
            // envelope. Even under resize no new geometry can enter the cap.
            if(!(box.max.y<cap-.55f)||
                !((box.center-centre).sqrMagnitude<.0064f&&(box.extents-radius).sqrMagnitude<.0064f))return false;
            float loX=float.PositiveInfinity,loY=loX,hiX=float.NegativeInfinity,hiY=hiX;
            for(int i=0;i<8;i++)
            {
                var world=box.center+Vector3.Scale(box.extents,
                    new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                var p=camera.WorldToViewportPoint(world);
                if(!(p.z>camera.nearClipPlane&&p.z<camera.farClipPlane))return false;
                loX=Mathf.Min(loX,p.x);hiX=Mathf.Max(hiX,p.x);loY=Mathf.Min(loY,p.y);hiY=Mathf.Max(hiY,p.y);
            }
            return CoreFirstContactGate.Fits(camera.aspect,loX,loY,hiX,hiY);
        }
        void Mount(MeshFilter core,MeshRenderer renderer,MeshFilter rear,Vector3 centre)
        {
            var slots=renderer.sharedMaterials;
            if(!core.sharedMesh||core.sharedMesh.subMeshCount!=slots.Length||slots.Length==0)return;
            liveCore=core;coreRenderer=renderer;stockCore=core.sharedMesh;oldCoat=slots;
            if(!ink)
            {
                ink=new Material(shader){name="DropIt · first core print"};
                ink.SetTexture(Main,picture);
                ink.SetVector(AxisR,printRight);
                ink.SetVector(AxisU,printUp);
            }
            ink.SetVector(Centre,centre);
            newCoat=new Material[oldCoat.Length];
            for(int i=0;i<newCoat.Length;i++)newCoat[i]=ink;
            renderer.sharedMaterials=newCoat;
            GradeRear(rear);
            if(!wroteLog){wroteLog=true;Debug.Log("DROPIT CORE LOOK held on authenticated first contact.");}
        }
        void GradeRear(MeshFilter rear)
        {
            liveRear=rear;stockRear=rear?rear.sharedMesh:null;
            if(!stockRear)return;
            var renderer=rear.GetComponent<MeshRenderer>();
            if(!renderer||!renderer.enabled||!rear.gameObject.activeInHierarchy)return;
            rearRenderer=renderer;
            oldRear=renderer.sharedMaterials;
            newRear=(Material[])oldRear.Clone();
            // The rear bake is not the analytic target. Temporarily grade
            // only its own old iron/disc shader slots, never shared assets.
            for(int i=0;i<newRear.Length;i++)
            {
                var prior=oldRear[i];
                if(!prior||!prior.HasProperty(Tint))continue;
                float scale=prior.name switch
                {
                    "DYCoreHalo"=>.21f,"DYCoreHot"=>.14f,"DYRimHot"=>.31f,
                    "DYCoreDeep"=>.32f,"DYIvory"=>.30f,_=>1
                };
                if(scale==1)continue;
                var shade=new Material(prior){name="DropIt · local rear core quiet paint"};
                var c=prior.GetColor(Tint);
                shade.SetColor(Tint,new Color(c.r*scale,c.g*scale,c.b*scale,c.a));
                if(shade.HasProperty(Emission))shade.SetColor(Emission,prior.GetColor(Emission)*scale);
                newRear[i]=shade;
            }
            renderer.sharedMaterials=newRear;
        }
        static void Restore(MeshFilter filter,MeshRenderer renderer,Mesh stock,Material[] own,Material[] prior)
        {
            if(!filter||!renderer||filter.sharedMesh!=stock||own==null||prior==null)return;
            var now=renderer.sharedMaterials;
            if(now.Length!=own.Length)return;
            for(int i=0;i<now.Length;i++)if(now[i]!=own[i])return;
            renderer.sharedMaterials=prior;
        }
        void Unmount()
        {
            if(newCoat==null&&newRear==null)return;
            Restore(liveCore,coreRenderer,stockCore,newCoat,oldCoat);
            Restore(liveRear,rearRenderer,stockRear,newRear,oldRear);
            if(newRear!=null)
                for(int i=0;i<newRear.Length;i++)
                    if(newRear[i]!=oldRear[i])Object.Destroy(newRear[i]);
            liveCore=liveRear=null;coreRenderer=rearRenderer=null;stockCore=stockRear=null;
            newRear=oldRear=newCoat=oldCoat=null;
        }
        internal void Reset(){Unmount();gate.Clear();}
        internal void Dispose(){Reset();if(ink)Object.Destroy(ink);ink=null;}
    }
}

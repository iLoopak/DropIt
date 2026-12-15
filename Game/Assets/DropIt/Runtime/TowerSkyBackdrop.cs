using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One screen-following quad composites three independently prepared masks.
    // The usual camera clear and all foreground inputs/objects stay intact.
    internal sealed class TowerSkyBackdrop
    {
        const string Pack="DropItTowerSky/";
        static readonly int Sky=Shader.PropertyToID("_DaySky");
        static readonly int Far=Shader.PropertyToID("_FarHighrise");
        static readonly int Near=Shader.PropertyToID("_NearHighrise");
        static readonly int Frame=Shader.PropertyToID("_PlateFrame");
        static readonly int Shift=Shader.PropertyToID("_CityPan");
        static readonly int Quiet=Shader.PropertyToID("_HudShade");

        readonly Camera camera;
        readonly GameObject plate;
        readonly MeshRenderer renderer;
        readonly Mesh mesh;
        readonly Material paint;
        bool reported;
        float lastAspect;
        Vector3 focus;
        double towerDepth;

        public static TowerSkyBackdrop Open(Camera lens)
        {
            var shader=Resources.Load<Shader>(Pack+"TowerSky");
            var sky=Resources.Load<Texture2D>(Pack+"DaySky");
            var far=Resources.Load<Texture2D>(Pack+"FarHighrise");
            var near=Resources.Load<Texture2D>(Pack+"NearHighrise");
            bool Approved(Texture2D t)=>t&&t.width==1024&&t.height==672;
            if(!lens||!shader||!shader.isSupported||!Approved(sky)||!Approved(far)||!Approved(near))
            {
                Debug.LogWarning("DROPIT TOWER SKY unavailable; retaining the original cobalt background.");
                return null;
            }
            return new TowerSkyBackdrop(lens,shader,sky,far,near);
        }

        TowerSkyBackdrop(Camera lens,Shader shader,Texture2D sky,Texture2D far,Texture2D near)
        {
            camera=lens;
            plate=new GameObject("Tower skyline • opt-in",typeof(MeshFilter),typeof(MeshRenderer));
            plate.layer=lens.gameObject.layer;
            plate.transform.SetParent(lens.transform,false);
            plate.transform.localPosition=Vector3.forward*TowerSkyMotion.Distance;
            plate.transform.localRotation=Quaternion.identity;
            mesh=new Mesh{name="Backdrop quad"};
            mesh.vertices=new[]{new Vector3(-1,-1,0),new Vector3(1,-1,0),new Vector3(1,1,0),new Vector3(-1,1,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.triangles=new[]{0,2,1,0,3,2};
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            plate.GetComponent<MeshFilter>().sharedMesh=mesh;
            paint=new Material(shader){name="Tower skyline • opt-in material"};
            paint.SetTexture(Sky,sky);
            paint.SetTexture(Far,far);
            paint.SetTexture(Near,near);
            paint.SetVector(Quiet,new Vector4(TowerSkyMotion.HudCeiling,TowerSkyMotion.HudEdge,
                TowerSkyMotion.HudEdge+TowerSkyMotion.HudFeather,0));
            renderer=plate.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            renderer.allowOcclusionWhenDynamic=false;
            renderer.enabled=false;
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
        }

        public void Draw(Vector3 focus,double towerDepth)
        {
            this.focus=focus;
            this.towerDepth=towerDepth;
        }

        void BeforeCamera(ScriptableRenderContext context,Camera rendered)
        {
            if(rendered!=camera||!plate)return;
            // URP may render the same camera to a different target after
            // Track() (screenshots or resize). Size and sample just before
            // culling this camera, not from stale Update-time dimensions.
            var target=camera.targetTexture;
            float aspect=target?(float)target.width/target.height:camera.aspect;
            float h=camera.orthographicSize;
            bool available=camera.orthographic&&TowerSkyMotion.Fits(aspect,h,camera.nearClipPlane,camera.farClipPlane);
            if(!reported||available!=renderer.enabled||Mathf.Abs(aspect-lastAspect)>.001f)
            {
                reported=true;
                lastAspect=aspect;
                renderer.enabled=available;
                Debug.Log($"DROPIT TOWER SKY {(available?"on":"cobalt fallback")} aspect={aspect:F4}");
            }
            if(!available)return;
            plate.transform.localScale=new Vector3(h*aspect*TowerSkyMotion.Overscan,h*TowerSkyMotion.Overscan,1);
            var (fx,fy,nx,ny)=TowerSkyMotion.Shifts(TowerSkyMotion.Phase(focus.y,towerDepth),focus.x);
            paint.SetVector(Frame,new Vector4(aspect*TowerSkyMotion.Overscan/TowerSkyMotion.AtlasWidth,
                TowerSkyMotion.Overscan/TowerSkyMotion.AtlasHeight,
                1/TowerSkyMotion.AtlasWidth,1/TowerSkyMotion.AtlasHeight));
            paint.SetVector(Shift,new Vector4(fx,fy,nx,ny));
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            if(plate)Object.Destroy(plate);
            if(mesh)Object.Destroy(mesh);
            if(paint)Object.Destroy(paint);
        }
    }
}

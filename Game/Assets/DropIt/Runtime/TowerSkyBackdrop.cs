using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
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
        static readonly int Ink=Shader.PropertyToID("_InkHour");

        readonly Camera camera;
        readonly GameObject plate;
        readonly MeshRenderer renderer;
        readonly Mesh mesh;
        readonly Material paint;
        readonly CampaignBackdropAtlas campaign;
        public bool CampaignReady=>campaign!=null;
        CampaignPhase activePhase=CampaignPhase.Tower,nextPhase=CampaignPhase.Tower;
        float phaseBlend;
        readonly List<Shadow> contrast=new List<Shadow>();
        bool reported;
        float lastAspect;
        Vector3 focus;
        double towerDepth;

        public static TowerSkyBackdrop Open(Camera lens,bool ink=false)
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
            return new TowerSkyBackdrop(lens,shader,sky,far,near,ink);
        }

        public static TowerSkyBackdrop OpenCampaign(Camera lens,bool ink=false)
        {
            if(!lens)return null;
            var atlas=CampaignBackdropAtlas.Open(ink);
            return atlas!=null?new TowerSkyBackdrop(lens,atlas.EffectShader,null,null,null,ink,atlas):Open(lens,ink);
        }

        TowerSkyBackdrop(Camera lens,Shader shader,Texture2D sky,Texture2D far,Texture2D near,bool ink,
            CampaignBackdropAtlas campaign=null)
        {
            camera=lens;
            this.campaign=campaign;
            plate=new GameObject("Tower skyline",typeof(MeshFilter),typeof(MeshRenderer));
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
            paint=new Material(shader){name="Tower skyline material"};
            if(campaign==null)
            {
                paint.SetTexture(Sky,sky);
                paint.SetTexture(Far,far);
                paint.SetTexture(Near,near);
                if(ink)paint.SetFloat(Ink,1);
            }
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

        // A little ink at the presented glyph or line only. Not a new panel,
        // new canvas, raycaster or a large overlay covering the city.
        public void Protect(Graphic graphic,bool thin=false)
        {
            Shadow effect=thin?graphic.gameObject.AddComponent<Shadow>():graphic.gameObject.AddComponent<Outline>();
            effect.effectColor=new Color32(TowerSkyMotion.StrokeR,TowerSkyMotion.StrokeG,TowerSkyMotion.StrokeB,
                TowerSkyMotion.StrokeA);
            effect.useGraphicAlpha=true;
            float radius=graphic is Text text&&text.fontSize>=28?1.95f:1.55f;
            effect.effectDistance=thin?new Vector2(0,-1.25f):new Vector2(radius,-radius);
            effect.enabled=renderer.enabled;
            contrast.Add(effect);
        }

        public void Draw(Vector3 focus,double towerDepth)
        {
            this.focus=focus;
            this.towerDepth=towerDepth;
        }

        // The game publishes real resolved phase data; do not infer a campaign
        // phase from camera traveled distance or the ordinary 24-floor catch.
        public void DrawCampaign(CampaignPhase active,CampaignPhase next,float crossfade,Vector3 worldFocus)
        {
            if(campaign==null)return;
            activePhase=active;
            nextPhase=next;
            phaseBlend=crossfade;
            focus=worldFocus;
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
                if(renderer.enabled!=available)
                {
                    renderer.enabled=available;
                    foreach(var effect in contrast)
                        if(effect)effect.enabled=available;
                    // Covers the first frame and proof captures that replace
                    // the target after Update. Never rebuild every frame.
                    Canvas.ForceUpdateCanvases();
                }
                Debug.Log($"DROPIT TOWER SKY {(available?"on":"cobalt fallback")} aspect={aspect:F4}");
            }
            if(!available)return;
            plate.transform.localScale=new Vector3(h*aspect*TowerSkyMotion.Overscan,h*TowerSkyMotion.Overscan,1);
            paint.SetVector(Frame,new Vector4(aspect*TowerSkyMotion.Overscan/TowerSkyMotion.AtlasWidth,
                TowerSkyMotion.Overscan/TowerSkyMotion.AtlasHeight,
                1/TowerSkyMotion.AtlasWidth,1/TowerSkyMotion.AtlasHeight));
            if(campaign!=null)
            {
                campaign.Draw(paint,activePhase,nextPhase,phaseBlend,focus);
            }
            else
            {
                var (fx,fy,nx,ny)=TowerSkyMotion.Shifts(TowerSkyMotion.Phase(focus.y,towerDepth),focus.x);
                paint.SetVector(Shift,new Vector4(fx,fy,nx,ny));
            }
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            if(plate)Object.Destroy(plate);
            if(mesh)Object.Destroy(mesh);
            if(paint)Object.Destroy(paint);
            if(campaign!=null)campaign.Dispose();
        }
    }
}

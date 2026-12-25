using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // Cosmetic-only atlas for the explicitly selected physical campaign.
    // No floor count, solver, phase progression or record dependencies.
    internal sealed class CampaignBackdropAtlas
    {
        const string Journey="DropItJourneySky/";
        const string Launch="DropItTowerSky/";

        static readonly int[] TexturesA={
            Shader.PropertyToID("_DaySky"),Shader.PropertyToID("_FarHighrise"),Shader.PropertyToID("_NearHighrise")
        };
        static readonly int[] TexturesB={
            Shader.PropertyToID("_NextBase"),Shader.PropertyToID("_NextFar"),Shader.PropertyToID("_NextNear")
        };
        static readonly int PanA=Shader.PropertyToID("_CityPan");
        static readonly int PanB=Shader.PropertyToID("_NextPan");
        static readonly int Mix=Shader.PropertyToID("_JourneyBlend");
        static readonly int InkStages=Shader.PropertyToID("_InkStages");
        static readonly int FlowA=Shader.PropertyToID("_FluidA");
        static readonly int FlowB=Shader.PropertyToID("_FluidB");
        static readonly int FlowParams=Shader.PropertyToID("_FlowMotion");

        sealed class Band
        {
            public readonly Texture2D[] Art;
            public readonly Texture2D Flow;
            readonly float far0,far1,near0,near1,fx,nx;
            public readonly bool LaunchTint;
            public Band(Texture2D[] art,Texture2D flow,float far0,float far1,float near0,float near1,float fx,float nx,bool launchTint)
            {
                Art=art;Flow=flow;this.far0=far0;this.far1=far1;this.near0=near0;this.near1=near1;
                this.fx=fx;this.nx=nx;LaunchTint=launchTint;
            }
            public Vector4 Shifts(float t,float x)
            {
                var (far,near)=CampaignBackdropMotion.Layers(far0,far1,near0,near1,t);
                return new Vector4(x*fx,far,x*nx,near);
            }
        }

        readonly Dictionary<CampaignPhase,Band> bands=new Dictionary<CampaignPhase,Band>(10);
        readonly bool ink;
        Band paintedA,paintedB,infernalPreview;
        public Shader EffectShader {get;}
        CampaignBackdropAtlas(Shader shader,bool ink)
        {
            EffectShader=shader;this.ink=ink;
        }

        // Load only on opt-in startup: this keeps all presentation sets ready
        // across a skipped boundary and avoids synchronous fall-time loads.
        // Non-default textures are deliberately absent from the legacy path.
        public static CampaignBackdropAtlas Open(bool ink)
        {
            var shader=Resources.Load<Shader>(Journey+"CampaignSky");
            if(!shader||!shader.isSupported)return null;
            var a=new CampaignBackdropAtlas(shader,ink);
            if(!a.Add(CampaignPhase.Tower,null,-.024f,.09f,-.057f,.30f,.09f,.17f)
               ||!a.Add(CampaignPhase.Ground,"Podium",-.035f,.095f,-.09f,.147f,.075f,.137f)
               ||!a.Add(CampaignPhase.Garage,"Garage",-.04f,.071f,-.08f,.146f,.072f,.119f)
               ||!a.Add(CampaignPhase.Archive,"Archive",-.05f,.06f,-.065f,.12f,.072f,.119f)
               ||!a.Add(CampaignPhase.Plant,"Plant",-.047f,.10f,-.072f,.172f,.067f,.114f)
               ||!a.Add(CampaignPhase.Shallow,"Shallow",-.047f,.10f,-.072f,.172f,.070f,.119f)
               ||!a.Add(CampaignPhase.Cavern,"Cavern",-.047f,.10f,-.072f,.172f,.073f,.124f)
               ||!a.Add(CampaignPhase.Deep,"Deep",-.047f,.10f,-.072f,.172f,.076f,.129f)
               ||!a.Add(CampaignPhase.Mantle,"Mantle",-.047f,.10f,-.072f,.172f,.079f,.134f)
               ||!a.Add(CampaignPhase.Core,"Core",-.047f,.10f,-.072f,.172f,.082f,.139f))
            {
                a.Dispose();
                return null;
            }
            if(InfernalBackdropPreview.LaunchRequested)a.infernalPreview=OpenInfernalPreview();
            return a;
        }

        // Separate optional pack. Incomplete art cannot switch off the original
        // atlas, or cause a synchronous resource read on the falling path.
        static Band OpenInfernalPreview()
        {
            const string root=Journey+"HellPreview/Hell-";
            var art=new[]{Resources.Load<Texture2D>(root+"Base"),Resources.Load<Texture2D>(root+"Far"),
                          Resources.Load<Texture2D>(root+"Near")};
            foreach(var texture in art)
                if(!texture||texture.width!=1024||texture.height!=672)
                {
                    foreach(var loaded in art)if(loaded)Resources.UnloadAsset(loaded);
                    Debug.LogWarning("DROPIT INFERNAL BACKDROP preview unavailable; retaining the ordinary Deep atlas.");
                    return null;
                }
            var flow=Resources.Load<Texture2D>(root+"Flow");
            if(flow&&(flow.width!=384||flow.height!=252))
            {
                Resources.UnloadAsset(flow);
                flow=null;
            }
            return new Band(art,flow,-.047f,.025f,-.072f,.015f,.064f,.110f,false);
        }

        static bool Approved(Texture2D t)=>t&&((t.width==1024&&t.height==672)||(t.width==768&&t.height==504));

        bool Add(CampaignPhase phase,string pack,float y0,float y1,float z0,float z1,float x,float nearX)
        {
            var art=pack==null
                ?new[]{Resources.Load<Texture2D>(Launch+"DaySky"),Resources.Load<Texture2D>(Launch+"FarHighrise"),
                        Resources.Load<Texture2D>(Launch+"NearHighrise")}
                :new[]{Resources.Load<Texture2D>(Journey+pack+"-Base"),Resources.Load<Texture2D>(Journey+pack+"-Far"),
                        Resources.Load<Texture2D>(Journey+pack+"-Near")};
            int w=art[0]?art[0].width:0;
            foreach(var t in art)if(!Approved(t)||t.width!=w)
            {
                if(pack!=null)
                    foreach(var loaded in art)if(loaded)Resources.UnloadAsset(loaded);
                Debug.LogWarning($"DROPIT JOURNEY SKY missing/invalid {phase}; using the ordinary high skyline.");
                return false;
            }
            // Optional data maps in the two hot stages only; no missing map can
            // turn an otherwise valid campaign back into the ordinary skyline.
            Texture2D flow=null;
            if(phase==CampaignPhase.Mantle||phase==CampaignPhase.Core)
            {
                var optional=Resources.Load<Texture2D>(Journey+pack+"-Flow");
                if(optional&&optional.width==384&&optional.height==252)flow=optional;
                else if(optional)Resources.UnloadAsset(optional);
            }
            bands.Add(phase,new Band(art,flow,y0,y1,z0,z1,x,nearX,pack==null));
            return true;
        }

        static void SetArt(Material paint,int[] ids,int flowId,Band band)
        {
            for(int i=0;i<ids.Length;i++)paint.SetTexture(ids[i],band.Art[i]);
            paint.SetTexture(flowId,band.Flow?band.Flow:Texture2D.blackTexture);
        }

        public void Draw(Material paint,in CampaignBackdropMotion.View motion,in InfernalBackdropPreview.View infernal)
        {
            if(!bands.TryGetValue(motion.Active,out var a))a=bands[CampaignPhase.Tower];
            if(!bands.TryGetValue(motion.Next,out var b))b=a;
            float t=motion.Blend;
            float slideA=motion.SlideA,slideB=motion.SlideB;
            if(infernalPreview!=null&&infernal.Visible&&motion.Active==CampaignPhase.Deep&&
                motion.Next==CampaignPhase.Deep&&t==0)
            {
                b=infernalPreview;
                t=infernal.Blend;
                slideB=infernal.Slide;
            }
            if(t>=1){ a=b;slideA=slideB;t=0; }
            if(t<=0||b==a){ b=a;slideB=slideA;t=0; }
            if(a!=paintedA){ SetArt(paint,TexturesA,FlowA,a);paintedA=a; }
            if(b!=paintedB){ SetArt(paint,TexturesB,FlowB,b);paintedB=b; }
            paint.SetVector(PanA,a.Shifts(slideA,motion.Lateral));
            paint.SetVector(PanB,b.Shifts(slideB,motion.Lateral));
            paint.SetFloat(Mix,t);
            paint.SetVector(FlowParams,new Vector4(motion.FlowPhase,a.Flow?1:0,b.Flow?1:0,0));
            paint.SetVector(InkStages,new Vector4(ink&&a.LaunchTint?1:0,ink&&b.LaunchTint?1:0,0,0));
        }

        public void Dispose()
        {
            // These textures are private to the campaign view, except Tower.
            // No frame outside the campaign should read or retain its atlas.
            foreach(var pair in bands)
                if(!pair.Value.LaunchTint)
                {
                    foreach(var t in pair.Value.Art)if(t)Resources.UnloadAsset(t);
                    if(pair.Value.Flow)Resources.UnloadAsset(pair.Value.Flow);
                }
            if(infernalPreview!=null)
            {
                foreach(var texture in infernalPreview.Art)if(texture)Resources.UnloadAsset(texture);
                if(infernalPreview.Flow)Resources.UnloadAsset(infernalPreview.Flow);
                infernalPreview=null;
            }
            bands.Clear();
        }
    }
}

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

        sealed class Band
        {
            public readonly Texture2D[] Art;
            readonly float far0,far1,near0,near1,fx,nx;
            public readonly bool LaunchTint;
            public Band(Texture2D[] art,float far0,float far1,float near0,float near1,float fx,float nx,bool launchTint)
            {
                Art=art;this.far0=far0;this.far1=far1;this.near0=near0;this.near1=near1;
                this.fx=fx;this.nx=nx;LaunchTint=launchTint;
            }
            public Vector4 Shifts(float t,float x)=>new Vector4(x*fx,Mathf.Lerp(far0,far1,t),x*nx,Mathf.Lerp(near0,near1,t));
        }

        readonly Dictionary<CampaignPhase,Band> bands=new Dictionary<CampaignPhase,Band>(10);
        readonly bool ink;
        Band paintedA,paintedB;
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
            return a;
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
            bands.Add(phase,new Band(art,y0,y1,z0,z1,x,nearX,pack==null));
            return true;
        }

        static void SetArt(Material paint,int[] ids,Band band)
        {
            for(int i=0;i<ids.Length;i++)paint.SetTexture(ids[i],band.Art[i]);
        }

        public void Draw(Material paint,CampaignPhase active,CampaignPhase next,float crossfade,Vector3 focus)
        {
            if(!bands.TryGetValue(active,out var a))a=bands[CampaignPhase.Tower];
            if(!bands.TryGetValue(next,out var b))b=a;
            float t=float.IsFinite(crossfade)?Mathf.Clamp01(crossfade):0;
            if(t>=1){ a=b;t=0; }
            if(t<=0||b==a){ b=a;t=0; }
            if(a!=paintedA){ SetArt(paint,TexturesA,a);paintedA=a; }
            if(b!=paintedB){ SetArt(paint,TexturesB,b);paintedB=b; }
            float x=float.IsFinite(focus.x)?Mathf.Clamp(focus.x,-.4f,.4f):0;
            // Small, monotone optical drift with physical camera travel. This
            // sets only parallax offsets, never advances to a new phase.
            float travel=float.IsFinite(focus.y)?Mathf.Max(0,-.62f-focus.y):0;
            float drift=travel/(96f+travel);
            paint.SetVector(PanA,a.Shifts(drift,x));
            paint.SetVector(PanB,b.Shifts(drift,x));
            paint.SetFloat(Mix,t);
            paint.SetVector(InkStages,new Vector4(ink&&a.LaunchTint?1:0,ink&&b.LaunchTint?1:0,0,0));
        }

        public void Dispose()
        {
            // These textures are private to the campaign view, except Tower.
            // No frame outside the campaign should read or retain its atlas.
            foreach(var pair in bands)
                if(!pair.Value.LaunchTint)
                    foreach(var t in pair.Value.Art)if(t)Resources.UnloadAsset(t);
            bands.Clear();
        }
    }
}

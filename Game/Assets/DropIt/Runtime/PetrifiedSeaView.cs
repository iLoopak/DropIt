using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Three streamed chunks, each batched by its six physical materials.
    // The full deep band is cached in pieces, not instantiated per storey.
    internal sealed class PetrifiedSeaView
    {
        static readonly Color32[] Ink={new(52,70,84,255),new(98,121,132,255),new(118,166,161,255),
            new(190,147,102,255),new(229,201,158,255),new(199,127,115,255)};
        internal readonly SeaStoneSkin Surface=new();
        readonly Transform parent;readonly Material source;
        readonly MeshFilter[] slots=new MeshFilter[PetrifiedSeaPlan.VisibleSlots];
        readonly int[] resident={-1,-1,-1};
        PetrifiedSeaPlan layout;Mesh[] cache;Material[][] slotPaint;Transform root;Material stone;Texture2D palette;
        int previousFirst=-2,previousLast=-2;
        internal PetrifiedSeaView(Transform stage,Material template){parent=stage;source=template;}
        internal void Begin(TowerStack tower)
        {
            if(ReferenceEquals(layout?.Tower,tower))return;
            ClearCourse();layout=PetrifiedSeaPlan.For(tower,true);
            if(layout!=null){cache=new Mesh[layout.Count];slotPaint=new Material[layout.Count][];}
            if(root&&layout!=null)root.localPosition=Vector3.up*layout.OriginY;
        }
        bool Setup()
        {
            if(stone)return true;
            if(!source||!source.shader||!source.shader.isSupported||source.shader.name!="Universal Render Pipeline/Lit"||!source.HasProperty("_BaseMap"))return false;
            palette=new Texture2D(PetrifiedSeaPlan.Palette,1,TextureFormat.RGBA32,false)
                {name="Zkamenělé moře: šest hornin",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            palette.SetPixels32(Ink);palette.Apply(false,true);
            stone=new Material(source){name="Zkamenělé moře"};
            foreach(string k in new[]{"_BaseMap","_MainTex"})if(stone.HasProperty(k)){stone.SetTexture(k,palette);stone.SetTextureScale(k,Vector2.one);stone.SetTextureOffset(k,Vector2.zero);}
            foreach(string k in new[]{"_BaseColor","_Color"})if(stone.HasProperty(k))stone.SetColor(k,Color.white);
            if(stone.HasProperty("_Smoothness"))stone.SetFloat("_Smoothness",.22f);
            if(stone.HasProperty("_Metallic"))stone.SetFloat("_Metallic",0f);
            root=new GameObject("Zkamenělé moře / průřez").transform;root.SetParent(parent,false);root.localPosition=Vector3.up*layout.OriginY;
            for(int i=0;i<slots.Length;i++)
            {
                var go=new GameObject("Část pradávného pobřeží",typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(root,false);go.SetActive(false);slots[i]=go.GetComponent<MeshFilter>();
                var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=stone;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return true;
        }
        Mesh Load(int c)
        {
            if(cache[c])return cache[c];
            var m=PetrifiedSeaMesh.Build(layout,c);
            if(m.Faces.Count==0)return null;
            if(Surface.Ensure())
            {
                var skin=Surface.Pack(m.Faces,Matrix4x4.identity,m,0,"Zkamenělé moře / "+(c+1));
                slotPaint[c]=skin.Materials;return cache[c]=skin.Mesh;
            }
            var vertices=new Vector3[3*m.Faces.Count];var uv=new Vector2[vertices.Length];var normals=new Vector3[vertices.Length];var ids=new int[vertices.Length];
            for(int i=0;i<m.Faces.Count;i++)
            {
                var tri=m.Faces[i];var tint=new Vector2((tri.Mat+.5f)/PetrifiedSeaPlan.Palette,.5f);int a=3*i;
                var flat=PetrifiedSeaMesh.FaceNormal(tri);
                void V(int n,V3 q){var normal=m.Normal(tri,q,flat);vertices[n]=new(q.x,q.y,q.z);uv[n]=tint;normals[n]=new(normal.x,normal.y,normal.z);ids[n]=n;}
                V(a,tri.A);V(a+1,tri.B);V(a+2,tri.C);
            }
            var result=new Mesh{name="Zkamenělé moře / "+(c+1),vertices=vertices,uv=uv,normals=normals,triangles=ids};
            result.RecalculateBounds();result.UploadMeshData(true);return cache[c]=result;
        }
        internal void Sync(int first,int last)
        {
            if(layout==null)return;
            if(last>=layout.First-28&&first<=layout.Last&&Surface.Ensure())Surface.Warm();
            if(first==previousFirst&&last==previousLast)return;
            previousFirst=first;previousLast=last;
            // Prepare the next chunk before the camera reaches it; re-entering
            // a known area uses the same immutable mesh and never generates again.
            if(last<layout.First-8||first>layout.Last){Hide();return;}
            if(!Setup())return; // preserve the full stock scene on a missing material
            if(last<layout.First){if(!cache[0])Load(0);Hide();return;}
            if(!layout.Range(first,last,out int a,out int b)||b-a>=slots.Length){Hide();return;}
            for(int i=0;i<slots.Length;i++)
            {
                int c=PetrifiedSeaPlan.Resident(a,b,i);
                if(c<0){Disable(i);continue;}
                if(resident[i]==c)continue;
                var mesh=Load(c);if(!mesh){Disable(i);continue;}
                slots[i].sharedMesh=mesh;
                var r=slots[i].GetComponent<MeshRenderer>();
                if(slotPaint[c]!=null){r.sharedMaterials=slotPaint[c];r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;}
                else{r.sharedMaterial=stone;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
                slots[i].gameObject.SetActive(true);resident[i]=c;
            }
            if(b+1<cache.Length&&last+2>=layout.FloorAtChunk(b+1)&&!cache[b+1])Load(b+1);
        }
        internal bool Covers(int rank)
        {
            int c=layout?.At(rank)??-1;if(c<0)return false;int s=c%slots.Length;
            return resident[s]==c&&slots[s]&&slots[s].gameObject.activeSelf&&slots[s].sharedMesh;
        }
        internal int BedKey(int rank,int tile)=>layout!=null&&Surface.Ensure()?SeaBedCut.Key(layout.Seed,layout.First,layout.Last,rank,tile):-1;
        void Disable(int i){if(resident[i]<0)return;slots[i].gameObject.SetActive(false);slots[i].sharedMesh=null;resident[i]=-1;}
        void Hide(){for(int i=0;i<slots.Length;i++)Disable(i);}
        void ClearCourse()
        {
            Hide();if(cache!=null)foreach(var m in cache)if(m)Object.Destroy(m);
            cache=null;slotPaint=null;layout=null;previousFirst=previousLast=-2;
        }
        internal void Dispose()
        {
            ClearCourse();Surface.Dispose();if(root)Object.Destroy(root.gameObject);if(stone)Object.Destroy(stone);if(palette)Object.Destroy(palette);
        }
    }

    internal sealed partial class CampaignArt
    {
        // Reuse a shipped, validated URP/Lit rock (the game's cream HUD ribbon is unlit).
        internal Material SeaStone=>models.TryGetValue("DY_Fossil",out var rack)&&rack.Paint!=null&&rack.Paint.Length>0?rack.Paint[0]:null;
        // Whitelist the inert original shell/furnishings only. Never disable a
        // live target, curved core, fossil egg, evidence pin or unique office.
        internal bool StockForSea(Mesh m)=>m&&(m==VisualMesh("DY_Fossil")||m==VisualMesh("DY_FossilRib")||
            m==VisualMesh("DY_Cave")||m==VisualMesh("DY_CrystalClump")||m==VisualMesh("DV_FossilSkull")||m==VisualMesh("DV_GeodeFins"));
    }
    internal sealed partial class CampaignRoomFrame
    {
        int hiddenSeaMask;
        internal void ReplaceSeaStock(CampaignArt catalog,CampaignArt.Mounted[] stock)
        {
            for(int i=0;i<stock.Length&&i<ActiveParts;i++)
            {
                if(geometry[i].sharedMesh!=stock[i].Source.Geometry||!catalog.StockForSea(geometry[i].sharedMesh))continue;
                paint[i].enabled=false;hiddenSeaMask|=1<<i;
            }
        }
        void RestoreSeaStock()
        {
            if(hiddenSeaMask==0)return;
            for(int i=0;i<paint.Length;i++)if((hiddenSeaMask&(1<<i))!=0)paint[i].enabled=true;
            hiddenSeaMask=0;
        }
    }
}

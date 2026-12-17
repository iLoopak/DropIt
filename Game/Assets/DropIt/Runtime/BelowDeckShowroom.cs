using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal sealed class BelowDeckShowroom : MonoBehaviour
    {
        internal const string Mode="-belowDeckShowroom",Proof="-belowDeckProof";
        const int Themes=2,Each=4,Pages=Each*Themes;
        const uint ExampleSeed=25; // first page Garage arrival, exactly one archive Easter egg
        static readonly Color32 Paper=new Color32(239,231,201,255),Ink=new Color32(25,41,43,255),
            Muted=new Color32(183,195,182,255),Panel=new Color32(32,48,53,246),Rule=new Color32(80,109,108,255),
            Lantern=new Color32(216,174,86,255),Folder=new Color32(177,196,157,255);
        readonly Dictionary<string,List<GameObject>> bins=new Dictionary<string,List<GameObject>>(StringComparer.Ordinal);
        readonly Dictionary<string,MeshRenderer> sources=new Dictionary<string,MeshRenderer>(StringComparer.Ordinal);
        readonly Dictionary<string,int> used=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly List<GameObject> active=new List<GameObject>(12);
        readonly BelowDeckCatalog.Card[] cards=new BelowDeckCatalog.Card[Pages];
        DropGame host;
        Camera view;
        Canvas hud;
        Text title,zoneTag,detail,number;
        Image tabGarage,tabArchive;
        RectTransform prev,next,garage,archive;
        GameObject modules;
        uint seed;
        int selected,poolCount,paletteCount;
        bool proof;

        public static bool Requested(string[] argv)=>Array.IndexOf(argv,Mode)>=0||Array.IndexOf(argv,Proof)>=0;
        internal static void Open(DropGame host,string[] argv)
        {
            var panel=new GameObject("BelowDeck · artwork showroom / no game");
            var self=panel.AddComponent<BelowDeckShowroom>();
            try{self.Build(host,argv);}
            catch(Exception e)
            {
                Debug.LogException(e);self.enabled=false;
                if(Array.IndexOf(argv,Proof)>=0)Application.Quit(1);
                else self.ShowError("Chybí výtvarný balík. Použij čerstvý build s BelowDeck.");
            }
        }
        void Build(DropGame game,string[] argv)
        {
            host=game;view=game.lens;
            proof=Array.IndexOf(argv,Proof)>=0;
            seed=ExampleSeed;
            int option=Array.IndexOf(argv,"-belowDeckSeed");
            if(option>=0&&option+1<argv.Length&&uint.TryParse(argv[option+1],out uint custom))seed=custom;
            // The real FBX binding is lazy-loaded only in showcase/proof. No
            // otherwise-unused asset references are kept in the normal scene.
            var prefab=Resources.Load<GameObject>(BelowDeckPrefabCheck.ResourceDirectory+"BelowDeck");
            var concrete=Resources.Load<Material>(BelowDeckPrefabCheck.ResourceDirectory+"BelowDeckDisplayConcrete");
            if(!view||!prefab||!concrete||!game.slab)
                throw new InvalidOperationException("BelowDeck showroom requires an authored prefab and the standard cutaway rig");
            modules=new GameObject("BelowDeck room stage · pooled presentation only");
            modules.transform.SetParent(transform,false);
            var bound=Instantiate(prefab,transform,false);
            bound.name="BelowDeck · original runtime prefab reference";
            // Validate the actual active rig once, before parking the source.
            paletteCount=BelowDeckPrefabCheck.Inventory(bound,true);
            foreach(var part in bound.GetComponentsInChildren<MeshRenderer>(true))sources.Add(part.name,part);
            bound.SetActive(false);
            for(int i=0;i<Pages;i++)
                cards[i]=BelowDeckCatalog.Compose(seed,i>=Each,i%Each,Each,showFixture:true,
                    trueSeamX:i==0?-1.52f:(float?)null);
            WarmStage();
            NeutralDeck(game.slab,concrete);
            BuildHud();
            Show(0);
            if(proof)StartCoroutine(CheckAndCapture(argv));
        }
        void WarmStage()
        {
            var stock=new Dictionary<string,int>(StringComparer.Ordinal);
            foreach(var card in cards)
            {
                used.Clear();
                foreach(var p in card.Mounts)
                {
                    int need=used.TryGetValue(p.Mesh,out int prior)?prior+1:1;
                    used[p.Mesh]=need;
                    stock[p.Mesh]=Math.Max(need,stock.TryGetValue(p.Mesh,out int known)?known:0);
                }
            }
            foreach(var planned in stock)
            {
                var source=sources[planned.Key];
                var pool=new List<GameObject>(planned.Value);
                for(int j=0;j<planned.Value;j++)
                {
                    // Derived from the original instantiated Unity FBX prefab,
                    // retaining exactly its corrected axis, mesh and material slots.
                    var node=Instantiate(source.gameObject,modules.transform,false);
                    node.name=planned.Key;
                    node.transform.localRotation=source.transform.rotation;
                    node.transform.localScale=source.transform.lossyScale;
                    node.SetActive(false);
                    pool.Add(node);poolCount++;
                }
                bins.Add(planned.Key,pool);
            }
            used.Clear();
        }
        void NeutralDeck(GameObject slab,Material concrete)
        {
            // Shared genuine slab art, posed as inert ground display; no Bay or Fall.
            var source=Part.Find(slab.transform,"Slab_Intact");
            for(int i=-2;i<=2;i++)
            {
                var tile=Instantiate(source.gameObject,transform,false);
                tile.name="Display-only slab "+(i+2);
                tile.transform.localPosition=new Vector3(i*2.4f,0,0);
                tile.transform.localRotation=source.rotation;
                tile.transform.localScale=source.lossyScale;
                var r=tile.GetComponent<MeshRenderer>();
                var m=r.sharedMaterials;
                for(int j=0;j<m.Length;j++)m[j]=concrete;
                r.sharedMaterials=m;
            }
        }
        void Show(int page)
        {
            selected=(page+Pages)%Pages;
            foreach(var go in active)go.SetActive(false);
            active.Clear();used.Clear();
            var card=cards[selected];
            foreach(var p in card.Mounts)
            {
                int next=used.TryGetValue(p.Mesh,out var old)?old:0;
                used[p.Mesh]=next+1;
                var obj=bins[p.Mesh][next];
                obj.transform.localPosition=new Vector3(p.Pose.X,p.Pose.Y,p.Pose.Z);
                obj.SetActive(true);active.Add(obj);
            }
            zoneTag.text=card.Archive?"PODZEMÍ  /  ARCHIV":"PODZEMÍ  /  GARÁŽE";
            zoneTag.color=card.Archive?Folder:Lantern;
            title.text=card.Label;
            number.text=$"{selected%Each+1} / {Each}";
            bool fixture=false,cue=false;
            foreach(var p in card.Mounts){fixture|=p.Role=="fixtureCandidate";cue|=p.Role=="trueSeamCue";}
            detail.text=$"{active.Count} modulů · seed {seed} · bez fyziky a odměn"+
                (cue?" · vzor spáry":fixture?" · ukázka překážky":"");
            tabGarage.color=card.Archive?Rule:Lantern;
            tabArchive.color=card.Archive?Folder:Rule;
            Background(card.Archive);
            Fit(view.aspect);
        }
        void Background(bool deep)
        {
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=deep?new Color32(51,55,49,255):new Color32(34,53,58,255);
            RenderSettings.ambientSkyColor=deep?new Color(.72f,.68f,.57f):new Color(.65f,.73f,.78f);
        }
        void Fit(float aspect)
        {
            // Match baseline cutaway camera, framed for foreground read with
            // persistent header and controls. Uses no lens state from gameplay.
            view.orthographic=true;
            view.orthographicSize=Mathf.Max(4.75f,6.85f/Mathf.Max(.72f,aspect));
            view.transform.rotation=Quaternion.Euler(4,-9,0);
            view.transform.position=new Vector3(0,2.29f,0)-view.transform.forward*34;
        }
        void Update()
        {
            if(proof||hud==null||view==null)return;
            Fit(view.aspect);
            if(Input.GetKeyDown(KeyCode.Escape)){Application.Quit();return;}
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))Show(selected+1);
            else if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))Show(selected-1);
            else if(Input.GetKeyDown(KeyCode.Tab))Show((selected+Each)%Pages);
            else if(Input.GetMouseButtonDown(0))Pick(Input.mousePosition);
            for(int i=0;i<Pages;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Show(i);
        }
        void Pick(Vector2 at)
        {
            bool Hit(RectTransform r)=>r&&RectTransformUtility.RectangleContainsScreenPoint(r,at,view);
            if(Hit(prev))Show(selected-1);
            else if(Hit(next))Show(selected+1);
            else if(Hit(garage))Show(0);
            else if(Hit(archive))Show(Each);
        }
        static RectTransform Box(Transform root,string label,Vector2 min,Vector2 max,Vector2 lo,Vector2 hi)
        {
            var r=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(root,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=lo;r.offsetMax=hi;
            return r;
        }
        static Image Fill(RectTransform b,Color32 colour)
        {
            var img=b.gameObject.AddComponent<Image>();img.color=colour;img.raycastTarget=false;return img;
        }
        static Text InkText(RectTransform b,string value,Font face,int size,Color32 colour,TextAnchor anchor)
        {
            var t=b.gameObject.AddComponent<Text>();t.text=value;t.font=face;t.fontSize=size;
            t.color=colour;t.alignment=anchor;t.raycastTarget=false;t.supportRichText=false;
            return t;
        }
        static RectTransform Pad(Transform r,string text,float x,float y,float width,float height,bool right=false)
        {
            Vector2 a=new Vector2(right?1:0,0);
            return Box(r,text,a,a,new Vector2(x,y),new Vector2(x+width,y+height));
        }
        static Font BaseFace=>Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        void BuildHud()
        {
            hud=new GameObject("BelowDeck catalogue UI",typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
            hud.transform.SetParent(transform,false);hud.renderMode=RenderMode.ScreenSpaceCamera;hud.worldCamera=view;
            hud.planeDistance=1.80f;hud.sortingOrder=24;
            var scale=hud.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1020,680);scale.matchWidthOrHeight=.57f;
            var face=BaseFace; var titleFace=Resources.Load<Font>(ReceiptTypography.BoldKey);
            if(!titleFace)titleFace=face;
            var top=Box(hud.transform,"Top presentation plate",new Vector2(0,1),new Vector2(1,1),new Vector2(0,-86),Vector2.zero);
            Fill(top,Panel);
            Fill(Box(top,"Header line",Vector2.zero,Vector2.right,Vector2.zero,new Vector2(0,1)),Rule);
            zoneTag=InkText(Pad(top,"Zone label",26,52,290,24),"",face,14,Lantern,TextAnchor.MiddleLeft);
            title=InkText(Pad(top,"Layout title",26,10,348,42),"",titleFace,28,Paper,TextAnchor.MiddleLeft);
            InkText(Pad(top,"No gameplay",-246,47,218,24,true),"VÝTVARNÁ VZORKOVNICE",face,13,Paper,TextAnchor.MiddleRight);
            InkText(Pad(top,"Shortcut keys",-250,20,222,21,true),"1–8 / ← → · Esc zavřít",face,12,Muted,TextAnchor.MiddleRight);
            var footer=Box(hud.transform,"Catalogue footer",Vector2.zero,Vector2.right,Vector2.zero,new Vector2(0,89));
            Fill(footer,Panel);
            Fill(Box(footer,"Footer line",Vector2.up,Vector2.one,new Vector2(0,-1),Vector2.zero),Rule);
            detail=InkText(Pad(footer,"Non-game details",26,9,465,22),"",face,12,Muted,TextAnchor.MiddleLeft);
            garage=Pad(footer,"Garage tab",26,39,99,36);archive=Pad(footer,"Archive tab",132,39,89,36);
            tabGarage=Fill(garage,Lantern);tabArchive=Fill(archive,Rule);
            InkText(Box(garage,"Garage label",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero),"Garáže",face,16,Ink,TextAnchor.MiddleCenter);
            InkText(Box(archive,"Archive label",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero),"Archiv",face,16,Ink,TextAnchor.MiddleCenter);
            prev=Pad(footer,"Previous layout",-244,39,83,36,true);next=Pad(footer,"Next layout",-111,39,85,36,true);
            Fill(prev,Paper);Fill(next,Paper);
            InkText(Box(prev,"Previous layout label",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero),"‹ Zpět",face,15,Ink,TextAnchor.MiddleCenter);
            InkText(Box(next,"Next layout label",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero),"Další ›",face,15,Ink,TextAnchor.MiddleCenter);
            number=InkText(Pad(footer,"Preview pagination",-155,43,39,29,true),"",face,13,Paper,TextAnchor.MiddleCenter);
        }
        void ShowError(string message)
        {
            var c=new GameObject("Showroom unavailable",typeof(Canvas)).GetComponent<Canvas>();
            c.renderMode=RenderMode.ScreenSpaceOverlay;
            InkText(Box(c.transform,"Missing artwork",Vector2.zero,Vector2.one,new Vector2(24,16),new Vector2(-24,-16)),
                message,BaseFace,20,Paper,TextAnchor.MiddleCenter);
        }
        static void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("BelowDeck showroom proof: "+reason);
        }
        IEnumerator CheckAndCapture(string[] argv)
        {
            yield return null;
            try
            {
                Require(host.Scene==null&&host.Economy==null&&host.Record==null&&host.Sim.Count==0&&
                    host.Sim.Stack==null,"main game or account was opened in the asset preview");
                Require(GetComponentsInChildren<Collider>(true).Length==0&&GetComponentsInChildren<Rigidbody>(true).Length==0,
                    "showroom activated a collider/rigidbody");
                int ix=Array.IndexOf(argv,"-dropProofOut");
                string target=ix>=0&&ix+1<argv.Length?argv[ix+1]:Path.Combine(Application.temporaryCachePath,"DropItBelowDeckProof");
                Directory.CreateDirectory(target);
                var keys=new HashSet<string>(StringComparer.Ordinal);
                var frames=new HashSet<ulong>();
                int rares=0,poses=0;
                for(int i=0;i<Pages;i++)
                {
                    Show(i);
                    Require(keys.Add(cards[i].Name),"an advertised layout was repeated");
                    Require(active.Count==cards[i].Mounts.Length,"runtime stage mounting count");
                    for(int j=0;j<active.Count;j++)
                    {
                        var mount=cards[i].Mounts[j]; var obj=active[j]; var point=mount.Pose;
                        var pose=obj.transform.localPosition;
                        var src=sources[mount.Mesh]; var art=obj.GetComponent<MeshRenderer>();
                        var material=art.sharedMaterials;var original=src.sharedMaterials;
                        Require(obj.activeInHierarchy&&obj.name==mount.Mesh&&pose==new Vector3(point.X,point.Y,point.Z)&&
                            obj.GetComponent<MeshFilter>().sharedMesh==src.GetComponent<MeshFilter>().sharedMesh&&
                            SamePaintSlots(material,original),"actual mounted positions, FBX mesh or swatch mismatch");
                        // Independent original-import bounds plus the slot translation,
                        // not a claim inferred from there being a blue object on screen.
                        var expected=src.bounds;var mounted=art.bounds;
                        Require((mounted.min-expected.min-pose).sqrMagnitude<.0005f&&
                            (mounted.max-expected.max-pose).sqrMagnitude<.0005f,"mounted model was scaled or turned");
                        if(mount.Role=="rareAmbient")rares++;
                        poses++;
                    }
                    string file=(i+1).ToString("00")+"-"+cards[i].Name;
                    Require(frames.Add(Capture(target,file,1440,900)),"duplicate or blank wide gallery frame");
                    Capture(target,file+"-compact",640,480);
                }
                Show(0);
                Require(frames.Contains(Capture(target,"00-return-to-first",1440,900))&&
                    poolCount==CountPool()&&poolCount==modules.transform.childCount,"returning to first allocated new stock or replayed a different frame");
                Require(rares==(BelowDeckCatalog.RareRank(seed,Each)>=0?1:0),"rare authored element was duplicated");
                Debug.Log($"DROPIT BELOW DECK PASS modules={sources.Count} swatches={paletteCount} mounted={poses} cards={keys.Count} pool={poolCount} rare={rares} resolutions=1440x900,640x480 inert=true");
                Debug.Log("DROPIT PROOF PASS mode=belowdeck-showroom");
                Application.Quit(0);
            }
            catch(Exception e){Debug.LogException(e);Application.Quit(1);}
        }
        int CountPool()
        {
            int n=0;foreach(var bin in bins.Values)n+=bin.Count;return n;
        }
        ulong Capture(string dir,string name,int w,int h)
        {
            var prior=view.targetTexture;var activeRT=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                view.targetTexture=rt;Fit(w/(float)h);Canvas.ForceUpdateCanvases();
                view.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                int nonBackdrop=0;
                ulong hash=14695981039346656037ul;
                var pixels=tex.GetPixels32();var background=pixels[w*(int)(h*.49f)+(int)(w*.015f)];
                // Central viewport only: headings cannot make a blank model pass.
                for(int y=(int)(h*.205f);y<h*.79f;y+=11)
                for(int x=(int)(w*.25f);x<w*.75f;x+=11)
                {
                    var p=pixels[w*y+x];
                    if(Math.Abs(p.r-background.r)+Math.Abs(p.g-background.g)+Math.Abs(p.b-background.b)>20)nonBackdrop++;
                    hash=unchecked((hash^((uint)(p.r<<16)|(uint)(p.g<<8)|p.b))*1099511628211ul);
                }
                Require(nonBackdrop>(w*h/6000),$"{name} appears visually empty at {w}x{h}");
                File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
                return hash;
            }
            finally
            {
                view.targetTexture=prior;Fit(view.aspect);RenderTexture.active=activeRT;
                RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);
            }
        }
        static bool SamePaintSlots(Material[] first,Material[] second)
        {
            if(first.Length!=second.Length)return false;
            for(int i=0;i<first.Length;i++)if(first[i]!=second[i])return false;
            return true;
        }
    }
}

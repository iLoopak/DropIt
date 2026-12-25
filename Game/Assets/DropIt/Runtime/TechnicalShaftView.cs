using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    // A conspicuously unbuilt section of a shaft, behind the existing final
    // contact. This isn't a Bay, a replica of the last floor, a prefab pool
    // slot, a ground plane, a collision surface or an accessible room.
    internal sealed class TechnicalShaftView
    {
        readonly Transform root;
        readonly Camera lens;
        readonly Mesh mesh;
        readonly Material[] paint;
        readonly Canvas canvas;
        readonly RectTransform badge;
        readonly Transform guide;
        internal bool Visible=>root&&root.gameObject.activeSelf;
        internal bool LabelVisible=>badge&&badge.gameObject.activeSelf;
        internal Vector3 CaptionPoint=>guide.position;
        internal Bounds WorldBounds=>root.GetComponent<MeshRenderer>().bounds;
        internal bool HasCollider=>root.GetComponentInChildren<Collider>(true)!=null;
        internal float PixelLeft {get; private set;}
        internal float PixelRight {get; private set;}

        internal TechnicalShaftView(Camera lens,Material sample)
        {
            this.lens=lens;
            var frame=new GameObject("Technical catch | unbuilt visual shaft",typeof(MeshFilter),typeof(MeshRenderer));
            root=frame.transform;
            // Preserve an intentionally open front. Two flat side walls and
            // rear shade surround a descending, unoccupied throat. Long
            // vertical rails continue beyond the presented crop, no decks.
            paint=new[]{
                Tone(sample,"Shaft | enamel",new Color32(27,45,65,255)),
                Tone(sample,"Shaft | edge",new Color32(64,84,101,255)),
                Tone(sample,"Shaft | brace",new Color32(98,126,133,255)),
                Tone(sample,"Shaft | caution",new Color32(224,150,78,255)),
            };
            var v=new List<Vector3>(100);
            var triangles=new List<int>[paint.Length];
            for(int i=0;i<triangles.Length;i++)triangles[i]=new List<int>(70);
            void Quad(int material,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int s=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                var t=triangles[material];
                t.AddRange(new[]{s,s+1,s+2,s,s+2,s+3});
            }
            void Front(int material,float l,float r,float hi,float low,float z)
                =>Quad(material,new(l,hi,z),new(r,hi,z),new(r,low,z),new(l,low,z));
            void Side(float x)
                =>Quad(1,new(x,-.64f,2.73f),new(x,-.64f,.30f),new(x,-(float)LandingFrame.TailLength,.30f),
                    new(x,-(float)LandingFrame.TailLength,2.73f));
            const float edge=5.81f, tail=(float)LandingFrame.TailLength;
            Front(0,-edge,edge,-.61f,-tail,2.78f);
            Side(-edge);Side(edge);
            foreach(float x in new[]{-5.8f,-5.15f,5.15f,5.8f})
            {
                Front(2,x-.08f,x+.08f,-.66f,-tail,.29f);
                Front(1,x-.055f,x+.055f,-.67f,-tail,2.70f);
            }
            // Paint below the original plate's front lip only. These are
            // markings on a vertical bracket, not another floor/landing.
            Front(1,-2.36f,2.36f,-.63f,-1.16f,-.90f);
            for(int i=0;i<10;i++)
            {
                float x=-2.24f+i*.43f;
                Quad(3,new(x,-.72f,-.905f),new(x+.14f,-.72f,-.905f),
                    new(x+.35f,-1.04f,-.905f),new(x+.21f,-1.04f,-.905f));
            }
            mesh=new Mesh{name="Technical tail | vertical structure only"};
            mesh.SetVertices(v);
            mesh.subMeshCount=triangles.Length;
            for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i,false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            frame.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=frame.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=paint;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;

            var worldPoint=new GameObject("Shaft caption anchor").transform;
            guide=worldPoint;guide.SetParent(root,false);
            guide.localPosition=new(0,-4.1f,1.30f);
            var screen=new GameObject("Technical catch annotation",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            canvas=screen.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=2;
            canvas.sortingOrder=1; // recess only; keep beneath optional receipt
            canvas.pixelPerfect=true;
            var scaler=screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1440,900);
            scaler.matchWidthOrHeight=.4f;
            badge=(RectTransform)new GameObject("Not ground",typeof(RectTransform)).transform;
            badge.SetParent(screen.transform,false);
            badge.anchorMin=badge.anchorMax=Vector2.zero;
            badge.pivot=new Vector2(.5f,.5f);
            badge.sizeDelta=new Vector2(338,80);
            var ink=new Color32(18,34,49,248);
            var image=badge.gameObject.AddComponent<Image>();
            image.color=ink;image.raycastTarget=false;
            TextLine(24,18,40,"TESTOVACÍ KONEC",new Color32(255,215,155,255));
            TextLine(-14,18,27,"Konec řezu, ne přízemí.",new Color32(239,245,249,255));
            Hide();
        }

        void TextLine(float y,int size,int h,string text,Color color)
        {
            var r=(RectTransform)new GameObject("Shaft text",typeof(RectTransform)).transform;
            r.SetParent(badge,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
            r.anchoredPosition=new Vector2(0,y);
            r.sizeDelta=new Vector2(323,h);
            var t=r.gameObject.AddComponent<Text>();
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle=FontStyle.Bold;
            t.fontSize=y>0?24:size;
            t.color=color;t.alignment=TextAnchor.MiddleCenter;t.text=text;t.raycastTarget=false;
        }

        static Material Tone(Material sample,string name,Color color)
        {
            var mat=new Material(sample){name=name};
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Cull",(float)CullMode.Off);
            mat.SetFloat("_Metallic",0);
            mat.SetFloat("_Smoothness",.15f);
            return mat;
        }

        internal void Place(bool visible,bool label,float deck,LandingFrame.Plan plan)
        {
            if(!visible){Hide();return;}
            root.position=new(0,deck,0);
            if(!Visible)root.gameObject.SetActive(true);
            if(!label||!canvas.isActiveAndEnabled){badge.gameObject.SetActive(false);return;}
            var viewport=lens.WorldToViewportPoint(guide.position);
            var screen=canvas.pixelRect;
            float scale=Mathf.Max(.01f,canvas.scaleFactor), half=badge.sizeDelta.x*scale*.5f;
            float roomL=screen.width*(float)plan.SafeLeft, roomR=screen.width*(float)plan.SafeRight;
            // No overlapping the right-hand printout, even in compact mode
            // or when the economy is missing. Both modes see the same cutaway.
            if(roomR-roomL<2*half||viewport.z<=0||viewport.y<.13f||viewport.y>.83f)
            {
                badge.gameObject.SetActive(false);return;
            }
            float x=Mathf.Clamp(viewport.x*screen.width,roomL+half,roomR-half);
            badge.anchoredPosition=new Vector2(x,viewport.y*screen.height)/scale;
            PixelLeft=x-half;PixelRight=x+half;
            if(!LabelVisible)badge.gameObject.SetActive(true);
        }
        internal void Hide()
        {
            if(Visible)root.gameObject.SetActive(false);
            if(LabelVisible)badge.gameObject.SetActive(false);
        }
        internal void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            if(canvas)Object.Destroy(canvas.gameObject);
            if(mesh)Object.Destroy(mesh);
            foreach(var m in paint)if(m)Object.Destroy(m);
        }
    }
}

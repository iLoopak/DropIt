// Minimal geometry recorder for the production ExcursionView. This is NOT a
// Unity replacement, nor an interaction screenshot. It exports the exact
// vertices and camera inputs to independent technical render/fit checks.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    internal class Object
    {
        public string name;
        public static implicit operator bool(Object o)=>o!=null;
        public static void Destroy(Object o){if(o is GameObject g)g.Destroy();}
    }
    internal struct Vector2{public float x,y;public Vector2(float X,float Y){x=X;y=Y;}public float[] Array=>new[]{x,y};}
    internal enum TextureFormat { RGBA32 }
    internal enum FilterMode { Trilinear }
    internal enum TextureWrapMode { Clamp }
    internal sealed class Texture2D:Object
    {
        public int width,height,anisoLevel;public FilterMode filterMode;public TextureWrapMode wrapMode;
        public Color32[] Pixels;
        public Texture2D(int w,int h,TextureFormat format,bool mip,bool linear){width=w;height=h;}
        public static Texture2D whiteTexture=>null;
        public void SetPixels32(Color32[] p)=>Pixels=p;
        public void Apply(bool mip,bool noRead){}
    }
    internal struct Vector3
    {
        public float x,y,z;
        public Vector3(float X,float Y,float Z){x=X;y=Y;z=Z;}
        public static Vector3 zero=>new(0,0,0);
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>new(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t,a.z+(b.z-a.z)*t);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public float[] Array=>new[]{x,y,z};
    }
    internal struct Color32
    {
        public byte r,g,b,a;
        public Color32(byte R,byte G,byte B,byte A){r=R;g=G;b=B;a=A;}
        public byte[] Array=>new[]{r,g,b,a};
    }
    internal class Material:Object
    {
        public Color32 color;
        public Texture2D BaseMap;
        public Material(Material m){if(m!=null){color=m.color;BaseMap=m.BaseMap;}}
        public bool HasProperty(string name)=>true;
        public void SetColor(string name,Color32 value)=>color=value;
        public void SetFloat(string name,float value){}
        public void SetTexture(string name,Texture2D texture){if(name=="_BaseMap")BaseMap=texture;}
        public void DisableKeyword(string name){}
    }
    internal class GameObject:Object
    {
        public static readonly List<GameObject> All=new();
        public readonly Transform transform;public bool activeSelf=true;
        readonly Dictionary<Type,object> components=new();
        public GameObject(string title,params Type[] types)
        {
            name=title;transform=new Transform(this);All.Add(this);
            foreach(var t in types)components[t]=Activator.CreateInstance(t);
        }
        public bool activeInHierarchy=>activeSelf&&(transform.parent?.gameObject.activeInHierarchy??true);
        public void SetActive(bool show)=>activeSelf=show;
        public T GetComponent<T>() where T:class=>components.TryGetValue(typeof(T),out object item)?(T)item:null;
        internal void Destroy(){SetActive(false);transform.SetParent(null,false);}
    }
    internal class Transform:Object
    {
        public readonly GameObject gameObject;
        public Transform(GameObject g)=>gameObject=g;
        internal Transform parent;
        public Vector3 position;
        readonly List<Transform> children=new();
        public void SetParent(Transform to,bool keep){parent?.children.Remove(this);parent=to;parent?.children.Add(this);}
        public int childCount=>children.Count;
        public Transform GetChild(int i)=>children[i];
        internal Vector3 World=>position+(parent?.World??Vector3.zero);
    }
    internal class Mesh:Object
    {
        public Rendering.IndexFormat indexFormat;
        public List<Vector3> Vertices;public List<int> Triangles;public List<Vector2> Uvs;
        public void SetVertices(List<Vector3> v)=>Vertices=v;
        public void SetTriangles(List<int> t,int slot)=>Triangles=t;
        public void SetUVs(int slot,List<Vector2> u)=>Uvs=u;
        public void RecalculateNormals(){}
        public void RecalculateBounds(){}
    }
    internal class MeshFilter{public Mesh sharedMesh;}
    internal class MeshRenderer
    {
        public Material sharedMaterial;public Rendering.ShadowCastingMode shadowCastingMode;public bool receiveShadows;
    }
    internal static class Mathf
    {
        public static float Abs(float x)=>Math.Abs(x);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static int FloorToInt(float x)=>(int)Math.Floor(x);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        public static float SmoothStep(float a,float b,float t)=>Lerp(a,b,t*t*(3-2*t));
    }
}
namespace UnityEngine.Rendering
{
    internal enum IndexFormat { UInt16,UInt32 }
    internal enum ShadowCastingMode { Off,On }
}

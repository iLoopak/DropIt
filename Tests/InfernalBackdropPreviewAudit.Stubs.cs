using System.Collections.Generic;

namespace DropIt
{
    // Only the Boolean supplied by validation; Unity still owns the real pack.
    internal sealed partial class CampaignArt
    {
        readonly bool infernalOffice;
        internal CampaignArt(bool validated)=>infernalOffice=validated;
    }
}

namespace UnityEngine
{
    // Observer API only. Compiles the real Atlas and captures binds, resources,
    // clamps and lifetime; it cannot tell us whether URP actually renders.
    internal abstract class Object
    {
        public readonly string Name;
        protected Object(string name)=>Name=name;
        public static implicit operator bool(Object obj)=>obj!=null;
    }
    internal sealed class Texture2D:Object
    {
        public readonly int width,height;
        public Texture2D(string name,int w,int h):base(name){width=w;height=h;}
        public static Texture2D blackTexture=new Texture2D("black",1,1);
    }
    internal sealed class Shader:Object
    {
        public bool isSupported=true;
        static readonly Dictionary<string,int> ids=new Dictionary<string,int>();
        public Shader(string name):base(name){}
        public static int PropertyToID(string s)
        {
            if(!ids.TryGetValue(s,out var id))ids.Add(s,id=ids.Count);
            return id;
        }
    }
    internal readonly record struct Vector4(float x,float y,float z,float w);
    internal sealed class Material
    {
        public readonly Dictionary<int,Texture2D> Textures=new Dictionary<int,Texture2D>();
        public readonly Dictionary<int,Vector4> Vectors=new Dictionary<int,Vector4>();
        public readonly Dictionary<int,float> Floats=new Dictionary<int,float>();
        public void SetTexture(int id,Texture2D t)=>Textures[id]=t;
        public void SetVector(int id,Vector4 v)=>Vectors[id]=v;
        public void SetFloat(int id,float x)=>Floats[id]=x;
        public string ReadTexture(string property)=>Textures[Shader.PropertyToID(property)].Name;
        public Vector4 ReadVector(string property)=>Vectors[Shader.PropertyToID(property)];
        public float ReadFloat(string property)=>Floats[Shader.PropertyToID(property)];
    }
    internal static class Resources
    {
        public static readonly Dictionary<string,Object> Stock=new Dictionary<string,Object>();
        public static readonly List<string> Reads=new List<string>();
        public static readonly List<string> Unloads=new List<string>();
        public static T Load<T>(string s) where T:Object
        {Reads.Add(s);return Stock.TryGetValue(s,out var o)?o as T:null;}
        public static void UnloadAsset(Object a)=>Unloads.Add(a.Name);
        public static void Reset(){Stock.Clear();Reads.Clear();Unloads.Clear();}
    }
    internal static class Debug
    {
        public static readonly List<string> Notes=new List<string>();
        public static void LogWarning(string s)=>Notes.Add(s);
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    // One procedural, feathered contact accent. The real form shadow comes from URP.
    internal sealed class SoftFootprint
    {
        readonly SpriteRenderer shadow;
        static Sprite profile;
        public SoftFootprint(Transform parent=null)
        {
            if(!profile)
            {
                const int n=64;
                var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
                tex.wrapMode=TextureWrapMode.Clamp;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    float u=(x+.5f)*2/n-1,v=(y+.5f)*2/n-1;
                    float a=Mathf.Clamp01(1-u*u*u*u-v*v*v*v);
                    tex.SetPixel(x,y,new Color(1,1,1,a*a));
                }
                tex.Apply(false,true);
                profile=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),n,0,SpriteMeshType.FullRect);
            }
            shadow=new GameObject("Penumbra").AddComponent<SpriteRenderer>();
            if(parent)shadow.transform.SetParent(parent,false);
            shadow.sprite=profile;
            shadow.shadowCastingMode=ShadowCastingMode.Off;
            shadow.transform.rotation=Quaternion.Euler(90,0,0);
        }
        public void Hide() => shadow.enabled=false;
        internal void Show() => shadow.enabled=true;
        public void Contact(Vector3 point,float width,float depth)
        {
            shadow.transform.position=point+Vector3.up*.016f;
            shadow.transform.localScale=new Vector3(width,depth,1);
            shadow.color=new Color(.14f,.085f,.04f,.47f);
        }
        public void Place(float x,float y,float distance,bool landed)
        {
            shadow.enabled=distance<2.4f;
            if(!shadow.enabled)return;
            shadow.transform.position=new Vector3(x,y,0);
            float k=Mathf.Clamp01(1-distance/2.4f);
            bool onDesk=y>1;
            shadow.transform.localScale=new Vector3(onDesk?1.85f:2.8f-.42f*k,onDesk?1.0f:2.17f,1);
            shadow.color=new Color(.18f,.08f,.035f,(landed?.52f:.39f)*k*k);
        }
    }
}

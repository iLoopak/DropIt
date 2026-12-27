using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // A real, flat contact lip on top of two irregular clods. The two halves,
    // strata and forked roots share meshes/materials across both streamed floors.
    internal sealed class RootShelfView
    {
        const float Pivot=.575f,W=(float)FloorModule.RootHalfWidth,Half=W*.5f;
        internal sealed class Kit
        {
            internal readonly Material[] Paint;
            internal readonly Mesh[] Shapes={Shape(-1),Shape(1)};
            internal readonly Vector3[][] Points;
            internal Kit(Material source)
            {
                Paint=new[]{Tint(source,new Color32(92,56,48,255),"Humus"),
                    Tint(source,new Color32(173,96,55,255),"Ochre seam"),
                    Tint(source,new Color32(235,185,112,255),"Exposed root")};
                Points=new[]{Shapes[0].vertices,Shapes[1].vertices};
            }
            static Material Tint(Material source,Color c,string name)
            {
                var m=new Material(source){name="Root bank · "+name};
                if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
                if(m.HasProperty("_Color"))m.SetColor("_Color",c);
                return m;
            }
            internal void Dispose(){foreach(var mesh in Shapes)Object.Destroy(mesh);foreach(var m in Paint)Object.Destroy(m);}
        }
        // Profiles are specified in metres. Mirrored signs have the same continuous
        // top at the join and the exact physical outer edge at the washer's depth.
        static Mesh Shape(int sign)
        {
            var v=new List<Vector3>();var faces=new[]{new List<int>(),new List<int>(),new List<int>()};
            void Tri(Vector3 a,Vector3 b,Vector3 c,int m,Vector3 outward)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),outward)<0)(b,c)=(c,b);
                int i=v.Count;var p=new Vector3(sign*Half,Pivot,0);v.Add(a-p);v.Add(b-p);v.Add(c-p);
                faces[m].Add(i);faces[m].Add(i+1);faces[m].Add(i+2);
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int m,Vector3 n){Tri(a,b,c,m,n);Tri(a,c,d,m,n);}
            var outline=new[]{new Vector2(0,-.415f),new Vector2(sign*.48f,-.46f),new Vector2(sign*W,-.23f),
                new Vector2(sign*W,.13f),new Vector2(sign*.65f,.4f),new Vector2(sign*.26f,.45f),
                new Vector2(0,.37f),new Vector2(-.024f,.14f),new Vector2(.026f,-.17f)};
            int n=outline.Length;var top=new Vector3[n];var mid=new Vector3[n];var seam=new Vector3[n];var foot=new Vector3[n];
            var centre=new Vector3(sign*Half,0,0);
            for(int i=0;i<n;i++)
            {
                var p=new Vector3(outline[i].x,0,outline[i].y);float ripple=(i*17%7)*.021f;
                top[i]=p+Vector3.up*(float)Fall.Desk;
                mid[i]=Vector3.Lerp(p,centre,.10f)+Vector3.up*(.79f+ripple+.08f*p.x);
                seam[i]=Vector3.Lerp(p,centre,.18f)+Vector3.up*(.69f+ripple+.10f*p.x);
                // One broad earthen heel carries the projecting lip. The other
                // half is undercut, not a second mirrored piece of furniture.
                float heel=sign<0?Mathf.Clamp01((-p.x-.12f)/.46f):0;
                foot[i]=Vector3.Lerp(p,centre,.38f-heel*.21f)+Vector3.up*((.41f+ripple)*(1-heel)+.028f*heel);
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;var outwards=(top[i]+top[j])*.5f-centre;outwards.y=0;
                Tri(centre+Vector3.up*(float)Fall.Desk,top[i],top[j],0,Vector3.up);
                Quad(top[i],top[j],mid[j],mid[i],0,outwards);Quad(mid[i],mid[j],seam[j],seam[i],1,outwards);
                Quad(seam[i],seam[j],foot[j],foot[i],0,outwards);
                Tri(centre+Vector3.up*.39f,foot[i],foot[j],0,Vector3.down);
            }
            void Twig(Vector3 a,Vector3 b,float ra,float rb,int mat)
            {
                var dir=(b-a).normalized;var u=Vector3.Cross(dir,Vector3.forward).normalized;var w=Vector3.Cross(dir,u);
                for(int j=0;j<5;j++)
                {
                    float t=j*(Mathf.PI*2/5),s=(j+1)*(Mathf.PI*2/5);
                    var x=u*Mathf.Cos(t)+w*Mathf.Sin(t);var y=u*Mathf.Cos(s)+w*Mathf.Sin(s);
                    Quad(a+x*ra,a+y*ra,b+y*rb,b+x*rb,mat,x+y);
                }
            }
            Vector3 P(float x,float y,float z)=>new Vector3(sign*x,y,z);
            if(sign<0)
            {
                var joint=P(.39f,.65f,-.41f);var lower=P(.51f,.35f,-.37f);
                Twig(P(.19f,1.10f,-.414f),P(.25f,.89f,-.431f),.055f,.065f,2);
                Twig(P(.25f,.89f,-.431f),joint,.065f,.058f,2);Twig(joint,lower,.058f,.047f,2);
                Twig(lower,P(.68f,.033f,-.24f),.047f,.012f,2);
                Twig(joint,P(.18f,.45f,-.26f),.031f,.019f,2);Twig(P(.18f,.45f,-.26f),P(.055f,.39f,-.21f),.019f,.006f,2);
                Twig(P(.45f,.37f,.12f),P(.61f,.03f,.20f),.073f,.032f,1);
            }
            else
            {
                // A long diagonal root holds the undercut; thin distal forks stop
                // short of the floor. Keep the two fragments readable in silhouette.
                var arch=P(.53f,.68f,-.36f);var joint=P(.28f,.42f,-.31f);
                Twig(P(.63f,1.10f,-.32f),arch,.061f,.081f,2);Twig(arch,joint,.081f,.073f,2);
                Twig(joint,P(.14f,.22f,-.29f),.073f,.048f,2);Twig(P(.14f,.22f,-.29f),P(.07f,.033f,-.14f),.048f,.014f,2);
                Twig(arch,P(.61f,.51f,-.26f),.041f,.029f,2);Twig(P(.61f,.51f,-.26f),P(.68f,.39f,-.18f),.029f,.007f,2);
                Twig(joint,P(.34f,.23f,-.21f),.028f,.011f,1);
                Twig(P(.32f,.53f,.20f),P(.12f,.033f,.05f),.11f,.039f,0);
            }
            var mesh=new Mesh{name="Root shelf · "+(sign<0?"left":"right"),subMeshCount=3};mesh.SetVertices(v);
            for(int i=0;i<3;i++)mesh.SetTriangles(faces[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        readonly Transform[] part=new Transform[2];readonly Kit kit;
        float depth;bool settled;
        internal RootShelfView(Transform frame,Kit stock)
        {
            kit=stock??throw new System.ArgumentNullException(nameof(stock));
            for(int i=0;i<2;i++)
            {
                var g=new GameObject(i==0?"Severed clod · left":"Severed clod · right");
                part[i]=g.transform;part[i].SetParent(frame,false);
                g.AddComponent<MeshFilter>().sharedMesh=kit.Shapes[i];g.AddComponent<MeshRenderer>().sharedMaterials=kit.Paint;
            }
        }
        internal void Reset(bool dense)
        {
            settled=false;depth=dense?1.18f:.86f;
            for(int i=0;i<2;i++)
            {
                var p=part[i];p.localPosition=new Vector3(i==0?-Half:Half,Pivot,0);
                p.localRotation=Quaternion.identity;p.localScale=new Vector3(1,1,depth);
            }
        }
        internal void Draw(float age,float anchor,float strike,float away)
        {
            if(settled)return;
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1, u=Mathf.Clamp01(age/(i==0?.33f:.42f));
                float slide=1-(1-u)*(1-u),turn=u*u*(3-2*u);
                var p=part[i];var rotation=Quaternion.Euler(s*(i==0?57:69)*turn,0,0);
                float origin=anchor+s*Half;var bounds=kit.Shapes[i].bounds;
                float lo=bounds.min.x,hi=bounds.max.x;
                float pad=away>0?Mathf.Max(origin,strike+(float)CaveSmashRoster.HalfHole-lo+.04f+i*.025f):
                    Mathf.Min(origin,strike-(float)CaveSmashRoster.HalfHole-hi-.04f-i*.025f);
                pad=Mathf.Clamp(pad,-(float)CaveSmashRoster.Edge-lo,(float)CaveSmashRoster.Edge-hi);
                float low=100;foreach(var pt in kit.Points[i])
                    low=Mathf.Min(low,(rotation*new Vector3(pt.x,pt.y,pt.z*depth)).y);
                // Do not lift the intact lip on the first frame; leave a small render margin only at rest.
                float bed=.018f*turn-low;
                p.localRotation=rotation;p.localPosition=new Vector3(Mathf.Lerp(origin,pad,slide)-anchor,
                    Mathf.Max(bed,Mathf.Lerp(Pivot,bed,u*u))+.10f*4*u*(1-u),s*.78f*slide);
            }
            settled=age>=.42f;
        }
    }
}

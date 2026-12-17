using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    // A real little counterweight in the cutaway, with the two guide marks
    // drawn at the same X limits the solver tests against.
    internal sealed class MassChargeView
    {
        readonly Fall sim;
        readonly Transform root, weight;
        readonly LineRenderer left,right;
        readonly Material ownedGold,ownedDark;
        readonly bool still;
        readonly Transform deepRoot, deepWeight;
        readonly LineRenderer deepLeft,deepRight;
        public bool AvailableVisible=>MarkerVisible(0)||MarkerVisible(1);
        public Vector3 Position=>root.position;
        internal bool MarkerVisible(int i)=>i==0?root.gameObject.activeSelf:deepRoot&&deepRoot.gameObject.activeSelf;
        internal Vector3 MarkerPosition(int i)=>i==0?root.position:deepRoot.position;

        public MassChargeView(Fall sim,DropGame art,bool reducedMotion=false)
        {
            this.sim=sim;still=reducedMotion;
            root=new GameObject("Counterweight pickup").transform;
            weight=new GameObject("Enamel and brass").transform;
            weight.SetParent(root,false);
            var gold=ownedGold=Paint(art.cream,"Counterweight enamel",new Color32(255,195,102,255));
            var dark=ownedDark=Paint(art.cream,"Counterweight lip",new Color32(115,65,41,255));
            var cream=art.cream;
            Prism(weight,"Weight casing",new[]{
                new Vector2(-.28f,-.21f),new Vector2(.28f,-.21f),new Vector2(.33f,-.15f),
                new Vector2(.22f,.105f),new Vector2(.15f,.155f),new Vector2(-.15f,.155f),
                new Vector2(-.22f,.105f),new Vector2(-.33f,-.15f)
            },-.14f,.10f,dark);
            Prism(weight,"Glazed face",new[]{
                new Vector2(-.255f,-.183f),new Vector2(.255f,-.183f),new Vector2(.294f,-.145f),
                new Vector2(.195f,.09f),new Vector2(.137f,.131f),new Vector2(-.137f,.131f),
                new Vector2(-.195f,.09f),new Vector2(-.294f,-.145f)
            },-.15f,-.135f,gold);
            Ring(weight, gold,.149f,.083f,new Vector3(0,.183f,-.001f));
            Prism(weight,"Porcelain inset",new[]{
                new Vector2(-.09f,-.114f),new Vector2(.09f,-.114f),new Vector2(.09f,-.083f),
                new Vector2(.029f,-.083f),new Vector2(.029f,.006f),new Vector2(-.029f,.006f),
                new Vector2(-.029f,-.083f),new Vector2(-.09f,-.083f)
            },-.156f,-.15f,cream);
            left=PathRibbon.Create("Counterweight left alignment mark",gold,.036f);
            right=PathRibbon.Create("Counterweight right alignment mark",gold,.036f);
            left.transform.SetParent(root,false);right.transform.SetParent(root,false);
            left.positionCount=right.positionCount=4;
            if(sim.ExtendedSupport&&sim.Stack?.IsRazShortPractice!=true)
            {
                deepRoot=Object.Instantiate(root.gameObject).transform;
                deepRoot.name="Optional deep counterweight pickup";
                deepWeight=deepRoot.GetChild(0);
                deepLeft=deepRoot.GetChild(1).GetComponent<LineRenderer>();
                deepRight=deepRoot.GetChild(2).GetComponent<LineRenderer>();
            }
        }

        internal void DisposePractice()
        {
            if(sim.Stack?.IsRazShortPractice!=true||!root)return;
            foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true))
                if(mesh.sharedMesh)Object.Destroy(mesh.sharedMesh);
            if(ownedGold)Object.Destroy(ownedGold);
            if(ownedDark)Object.Destroy(ownedDark);
        }

        public void Draw(double now)
        {
            DrawSlot(0,root,weight,left,right,now);
            if(deepRoot)DrawSlot(1,deepRoot,deepWeight,deepLeft,deepRight,now);
        }

        void DrawSlot(int index,Transform holder,Transform enamel,LineRenderer minus,LineRenderer plus,double now)
        {
            bool show=sim.PickupVisible(index);
            holder.gameObject.SetActive(show);
            if(!show)return;
            var p=sim.PickupAt(index);
            holder.position=new Vector3((float)p.X,(float)p.WorldY,-.45f);
            enamel.localRotation=Quaternion.Euler(0,still?0:8*Mathf.Sin((float)now*3.1f),-5);
            // The token is wider than its center-alignment range. These short
            // chevrons explicitly show the two exact horizontal thresholds.
            float a=(float)p.HalfWidth;
            Guide(minus,holder.position,-a,-1);Guide(plus,holder.position,a,1);
        }

        static void Guide(LineRenderer line,Vector3 position,float x,int sign)
        {
            var centre=position+new Vector3(x,-.35f,-.24f);
            line.SetPosition(0,centre+new Vector3(.10f*sign,-.11f,0));
            line.SetPosition(1,centre+new Vector3(0,-.11f,0));
            line.SetPosition(2,centre);
            line.SetPosition(3,centre+new Vector3(.10f*sign,0,0));
        }

        static Material Paint(Material source,string name,Color colour)
        {
            var mat=new Material(source){name=name};
            mat.SetColor("_BaseColor",colour);
            return mat;
        }
        static void Renderer(Transform parent,string name,Vector3[] points,int[] indices,Material mat)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            var mesh=new Mesh{name=name,vertices=points,triangles=indices};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        static void Prism(Transform parent,string name,Vector2[] outline,float front,float back,Material mat)
        {
            int n=outline.Length;
            var points=new Vector3[n*2];
            var indices=new List<int>();
            for(int i=0;i<n;i++)
            {
                points[i]=new Vector3(outline[i].x,outline[i].y,front);
                points[i+n]=new Vector3(outline[i].x,outline[i].y,back);
                if(i>0&&i<n-1)
                {
                    indices.AddRange(new[]{0,i+1,i,n,n+i,n+i+1});
                }
                int j=(i+1)%n;
                indices.AddRange(new[]{i,j,n+i,j,n+j,n+i});
            }
            Renderer(parent,name,points,indices.ToArray(),mat);
        }
        static void Ring(Transform parent,Material mat,float outer,float inner,Vector3 pivot)
        {
            const int n=20;
            var points=new Vector3[n*4];
            var indices=new List<int>();
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                float a=i*2*Mathf.PI/n;
                var r=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                points[i]=pivot+r*outer+Vector3.back*.083f;
                points[i+n]=pivot+r*inner+Vector3.back*.083f;
                points[i+2*n]=pivot+r*outer+Vector3.forward*.047f;
                points[i+3*n]=pivot+r*inner+Vector3.forward*.047f;
                indices.AddRange(new[]
                {
                    i,n+i,n+j,i,n+j,j,
                    i+2*n,n+j+2*n,n+i+2*n,i+2*n,j+2*n,n+j+2*n,
                    i,j,i+2*n,j,j+2*n,i+2*n,
                    i+n,i+3*n,j+n,j+n,i+3*n,j+3*n
                });
            }
            Renderer(parent,"Cast loop",points,indices.ToArray(),mat);
        }
    }
}

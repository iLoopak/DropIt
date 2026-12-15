using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    // One little sprung tabletop, not another authored floor. Its offset, preview
    // and motion all read from the same metres / clock as the swept solver.
    internal sealed class BounceBoardView
    {
        readonly Fall sim;
        readonly Transform rig, paddle, arrow, marker;
        readonly LineRenderer[] preview=new LineRenderer[10];
        readonly LineRenderer[] snap=new LineRenderer[3];
        double hitTime=-1;
        float hitX;
        public bool Clean => hitTime<0;
        public bool ArmedVisible => rig.gameObject.activeSelf;
        public bool PreviewVisible => preview[0].positionCount!=0;

        public BounceBoardView(Fall sim, DropGame art)
        {
            this.sim=sim;
            var palette=new Dictionary<string,Material>();
            foreach(var model in new[]{art.washer,art.desk,art.slab,art.office})
                foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
                    foreach(var material in renderer.sharedMaterials)
                        palette[material.name]=material;

            Material iron=palette["Tin"], baseCoat=palette["PineDeep"],
                lip=palette["Honey"], rubber=palette["Gasket"], ivory=palette["Ivory"];
            rig=new GameObject("Spring board").transform;
            paddle=new GameObject("Sprung lip").transform;
            paddle.SetParent(rig,false);
            Plate(paddle,"Porcelain kick plate",new Vector3(0,-.086f,-.12f),
                new Vector3(2.15f,.14f,1.34f),lip);
            Plate(paddle,"Vulcanized rebound surface",new Vector3(0,-.033f,-.11f),
                new Vector3(1.95f,.065f,1.20f),rubber);
            Plate(rig,"Steel catch",new Vector3(0,-.36f,.25f),new Vector3(1.99f,.13f,.96f),baseCoat);
            for(int i=-1;i<=1;i+=2)
            {
                Plate(rig,"Wall rail",new Vector3(.66f*i,-.37f,1.30f),
                    new Vector3(.105f,.09f,2.52f),baseCoat);
                Plate(rig,"Rail anchor",new Vector3(.66f*i,-.37f,2.40f),
                    new Vector3(.22f,.33f,.075f),iron);
                Plate(rig,"Spring seat",new Vector3(.72f*i,-.24f,.13f),
                    new Vector3(.23f,.22f,.34f),iron);
                Plate(paddle,"Corner buffer",new Vector3(.86f*i,-.075f,-.671f),
                    new Vector3(.11f,.08f,.055f),ivory);
            }
            for(int i=-2;i<=2;i++)
                Plate(paddle,"Tread",new Vector3(i*.31f,.001f,-.11f),
                    new Vector3(.114f,.014f,.93f),baseCoat);
            arrow=new GameObject("Direction enamel").transform;
            arrow.SetParent(paddle,false);
            arrow.localPosition=new Vector3(0,-.073f,-.795f);
            var arrowShape=new[]
            {
                new Vector3(-.25f,-.018f,0),new Vector3(.10f,-.018f,0),
                new Vector3(.10f,-.043f,0),new Vector3(.25f,0,0),
                new Vector3(.10f,.043f,0),new Vector3(.10f,.018f,0),new Vector3(-.25f,.018f,0),
            };
            MeshPart(arrow,"Painted arrow",arrowShape,new[]{0,6,5,0,5,1,2,4,3},art.cream);
            marker=new GameObject("Weak joint").transform;
            for(int i=-1;i<=1;i++)
            {
                // Three copper tabs up the face, with a bright tip visible
                // even at the shallow play angle.
                var tab=Plate(marker,"Copper joint tab",new Vector3(i*.145f,-.088f,-1.364f),
                    new Vector3(.071f,.17f,.035f),palette["Copper"]);
                tab.localRotation=Quaternion.Euler(0,0,-13);
                var cap=Plate(marker,"Joint witness mark",new Vector3(i*.145f,.008f,-1.309f),
                    new Vector3(.061f,.016f,.10f),lip);
                cap.localRotation=Quaternion.Euler(0,-13,0);
            }
            for(int i=0;i<preview.Length;i++)
                preview[i]=PathRibbon.Create("Paddle preview "+i,art.cream,.042f);
            for(int i=0;i<snap.Length;i++)
                snap[i]=PathRibbon.Create("Spring kick "+i,art.cream,.045f);
            sim.Rebounded+=OnBounce;
        }

        public void Reset() => hitTime=-1;
        void OnBounce(Fall.Bounce hit)
        {
            hitTime=hit.Time;
            hitX=(float)hit.X;
        }
        public void Draw(double now)
        {
            var setting=sim.Board;
            bool armed=setting!=Fall.BoardPlacement.Off;
            rig.gameObject.SetActive(armed);
            marker.gameObject.SetActive(armed&&(sim.OpenMask&2)==0);
            int direction=(int)setting;
            if(armed)
            {
                float t=hitTime<0?8:(float)(now-hitTime);
                float rebound=t>=0&&t<.45f?Mathf.Sin(t*24f)*Mathf.Exp(-t*9):0;
                rig.position=new Vector3((float)Fall.BoardCentre(setting),(float)Fall.BoardPlane,0);
                marker.position=new Vector3(direction*(float)Fall.BoardTravel,(float)-Fall.Spacing,0);
                paddle.localPosition=Vector3.down*(.17f*Mathf.Max(0,rebound));
                paddle.localRotation=Quaternion.Euler(0,0, direction*(-3.6f+12*rebound));
                arrow.localRotation=Quaternion.Euler(0,0,direction<0?180:0);
                for(int i=0;i<snap.Length;i++)
                {
                    bool pop=t>=0&&t<.105f;
                    snap[i].positionCount=pop?2:0;
                    if(!pop)continue;
                    float a=direction*(.39f+.19f*i);
                    var p=new Vector3(hitX+a*(1+t*10),(float)Fall.BoardPlane+.12f+i*.12f+t*4,-1.26f);
                    snap[i].SetPosition(0,p);
                    snap[i].SetPosition(1,p+new Vector3(direction*.19f,.17f-i*.03f,0));
                }
            }
            else foreach(var burst in snap)burst.positionCount=0;

            bool show=armed&&sim.State==Fall.Phase.Aiming&&Fall.WouldRebound(setting,sim.X);
            Vector3 Ghost(double u)
            {
                double t=u*Fall.ReboundTime;
                return new Vector3((float)(sim.X+direction*Fall.BoardTravel*u),
                    (float)(Fall.BoardPlane+Fall.BoardKick*t-.5*Fall.G*t*t),-1.42f);
            }
            for(int i=0;i<preview.Length;i++)
            {
                var line=preview[i];
                line.positionCount=show?2:0;
                if(!show)continue;
                double from=(i+.40)/preview.Length;
                line.SetPosition(0,Ghost(from));
                line.SetPosition(1,Ghost(from+.055));
            }
        }

        // Two chamfered rings plus a flat upper face. This is a sprung game
        // mechanism; the office and other scenery keep their Blender meshes.
        static Transform Plate(Transform parent,string name,Vector3 centre,Vector3 size,Material paint)
        {
            const int perCorner=4, corners=perCorner*4;
            var vertices=new Vector3[corners*4+2];
            float radius=Mathf.Min(.145f,Mathf.Min(size.x,size.z)*.2f);
            float bevel=Mathf.Min(.042f,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.17f);
            for(int layer=0;layer<4;layer++)
            {
                float inset=layer==0||layer==3?bevel:0;
                float y=layer==0?-size.y*.5f:layer==1?-size.y*.5f+bevel:
                    layer==2?size.y*.5f-bevel:size.y*.5f;
                for(int k=0;k<corners;k++)
                {
                    int q=k/perCorner;
                    float a=(q+(k%perCorner)/(perCorner-1f))*Mathf.PI*.5f;
                    float x=(q==0||q==3?1:-1)*(.5f*size.x-radius);
                    float z=(q<2?1:-1)*(.5f*size.z-radius);
                    vertices[layer*corners+k]=new Vector3(
                        x+Mathf.Cos(a)*(radius-inset),y,z+Mathf.Sin(a)*(radius-inset));
                }
            }
            vertices[corners*4]=Vector3.down*size.y*.5f;
            vertices[corners*4+1]=Vector3.up*size.y*.5f;
            var index=new List<int>(corners*24);
            for(int k=0;k<corners;k++)
            {
                int next=(k+1)%corners;
                for(int layer=0;layer<3;layer++)
                {
                    int l=layer*corners;
                    index.AddRange(new[]{l+k,l+corners+k,l+corners+next,l+k,l+corners+next,l+next});
                }
                index.AddRange(new[]{corners*4,k,next,corners*4+1,corners*3+next,corners*3+k});
            }
            var part=MeshPart(parent,name,vertices,index.ToArray(),paint);
            part.localPosition=centre;
            return part;
        }
        static Transform MeshPart(Transform parent,string name,Vector3[] points,int[] triangles,Material mat)
        {
            var mesh=new Mesh {name=name,vertices=points,triangles=triangles};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return obj.transform;
        }
    }
}

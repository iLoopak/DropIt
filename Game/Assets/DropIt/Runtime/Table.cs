using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal sealed class Table
    {
        readonly Part[] leaves=new Part[2], legs=new Part[2], props=new Part[3];
        double foldedAt=-1;
        float offsetX;
        public bool Clean => foldedAt<0 && props[0].t.gameObject.activeSelf;
        public Table(GameObject prefab)
        {
            var desk=Object.Instantiate(prefab).transform;
            for(int i=0;i<2;i++)
            {
                string side=i==0?"Left":"Right";
                leaves[i]=new Part(desk,"Desk_"+side);
                legs[i]=new Part(desk,"Desk_Leg"+side);
            }
            props[0]=new Part(desk,"Desk_Lamp");
            props[1]=new Part(desk,"Desk_Mug");
            props[2]=new Part(desk,"Desk_Papers");
        }
        public void Fold(double time,float x){foldedAt=time;offsetX=x;}
        public void Reset()
        {
            foldedAt=-1;
            foreach(var p in leaves)p.Pose(Vector3.zero,Vector3.zero);
            foreach(var p in legs)p.Pose(Vector3.zero,Vector3.zero);
            foreach(var p in props){p.Pose(Vector3.zero,Vector3.zero);p.Show(true);}
        }
        public void Update(double now,float bottom,bool coming)
        {
            if(foldedAt<0)
            {
                float tremor=coming?Mathf.Clamp01(1-(bottom-1.15f)/.66f):0;
                props[0].Pose(Vector3.zero,Vector3.forward*(tremor*Mathf.Sin(89*(float)now)*3));
                return;
            }
            float t=(float)(now-foldedAt);
            float fold=Mathf.SmoothStep(0,1,t/.168f);
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                // The two halves rotate from their outer hinges. Keep the legs joined.
                float turn=side*(78*fold+8*Mathf.Sin(29*t)*fold*Mathf.Exp(-3*t));
                var offset=new Vector3(side*fold*(.52f+Mathf.Max(0,side*offsetX)),.08f*Mathf.Sin(fold*Mathf.PI),0);
                leaves[i].Pose(offset,Vector3.forward*turn);
                var hinge=legs[i].p-leaves[i].p;
                legs[i].Pose(offset+Quaternion.Euler(0,0,turn)*hinge-hinge,Vector3.forward*(-side*36*fold));
            }
            for(int i=0;i<props.Length;i++)
            {
                var p=props[i];
                float side=p.p.x<0?-1:1;
                float air=i==0?.79f:i==1?.99f:1.13f;
                float u=Mathf.Min(1,t/air);
                float y=(1-u)*u*(i==0?4.7f:i==1?7.4f:5.7f);
                float drop=i==0?.23f:i==1?.13f:.04f;
                var arc=new Vector3((side*Mathf.Min(3.9f,2.15f+.5f*i+Mathf.Max(0,side*offsetX))-p.p.x)*u,y-u*(p.p.y-drop),-.42f*u);
                p.Pose(arc,new Vector3(0,65*u,side*u*(i==1?450:i==2?5:90)));
            }
        }
    }
}

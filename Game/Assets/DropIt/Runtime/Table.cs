using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal sealed class Table
    {
        readonly Part[] leaves=new Part[2], legs=new Part[2], props=new Part[3];
        readonly Transform frame;
        readonly Renderer[] loose=new Renderer[3];
        double foldedAt=-1;
        ImpactChoreography.Pattern motion;
        public Transform Anchor=>frame;
        public float X => frame.localPosition.x;
        public bool Clean => foldedAt<0 && props[0].t.gameObject.activeSelf;
        public Table(GameObject prefab,Transform parent=null)
        {
            var desk=frame=Object.Instantiate(prefab,parent,false).transform;
            for(int i=0;i<2;i++)
            {
                string side=i==0?"Left":"Right";
                leaves[i]=new Part(desk,"Desk_"+side);
                legs[i]=new Part(desk,"Desk_Leg"+side);
            }
            props[0]=new Part(desk,"Desk_Lamp");
            props[1]=new Part(desk,"Desk_Mug");
            props[2]=new Part(desk,"Desk_Papers");
            for(int i=0;i<props.Length;i++)loose[i]=props[i].t.GetComponent<Renderer>();
        }
        public void Fold(double time,ImpactChoreography.Pattern pattern){foldedAt=time;motion=pattern;}
        public void Reset(float x)
        {
            frame.localPosition=Vector3.right*x;
            foldedAt=-1; motion=default;
            foreach(var p in leaves)p.Pose(Vector3.zero,Vector3.zero);
            foreach(var p in legs)p.Pose(Vector3.zero,Vector3.zero);
            foreach(var p in props){p.Pose(Vector3.zero,Vector3.zero);p.Show(true);}
        }
        public void Update(double now,float bottom,bool coming,RubbleCourse.Surfaces rubble=null,int floor=0)
        {
            if(foldedAt<0)
            {
                float tremor=coming?Mathf.Clamp01(1-(bottom-1.15f)/.66f):0;
                props[0].Pose(Vector3.zero,Vector3.forward*(tremor*Mathf.Sin(89*(float)now)*3));
                return;
            }
            float t=(float)(now-foldedAt);
            for(int i=0;i<2;i++)
            {
                var pose=motion.DeskSide(i==0?-1:1,t);
                var offset=new Vector3(pose.Slide,pose.Lift,0);
                leaves[i].Pose(offset,Vector3.forward*pose.LeafRoll);
                var hinge=legs[i].p-leaves[i].p;
                legs[i].Pose(offset+Quaternion.Euler(0,0,pose.LeafRoll)*hinge-hinge,Vector3.forward*pose.LegRoll);
            }
            for(int i=0;i<props.Length;i++)
            {
                props[i].Pose(motion.DeskProp(i,props[i].p.x,t));
                RubbleView.Settle(props[i],loose[i],rubble,floor,now,t);
            }
        }
    }
}

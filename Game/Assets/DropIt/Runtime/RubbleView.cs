using UnityEngine;

namespace DropIt
{
    internal static class RubbleView
    {
        // Resting overlay, using the existing FBX instance: no mesh duplication,
        // new GameObject, rigid body, material or collider is created.
        public static RubbleCourse.Mark Mark(Renderer mesh,ImpactChoreography.Pose pose)
        {
            var b=mesh.bounds;
            return new RubbleCourse.Mark(b.center.x,b.min.y,b.center.z,pose.Scale,
                b.extents.magnitude/Mathf.Max(.001f,pose.Scale),pose.Pitch,pose.Yaw,pose.Roll);
        }
        public static void Place(Part p,Renderer mesh,RubbleCourse.Frame frame,float sourceY,float fromGap)
        {
            p.Show(true);
            p.t.localScale=p.scale*frame.Scale;
            p.Pose(Vector3.zero,new Vector3(frame.Pitch,frame.Yaw,frame.Roll));
            var b=mesh.bounds;
            var x=RubbleCourse.ClampX(frame.X,b.extents.x,frame.Y+b.size.y,sourceY,fromGap);
            float z=Mathf.Clamp(frame.Z,RubbleCourse.Front+b.extents.z,RubbleCourse.Rear-b.extents.z);
            p.t.position+=new Vector3(x-b.center.x,frame.Y-b.min.y,z-b.center.z);
        }
        // Desks and fixtures already use the full-size authored meshes. Keep the
        // settled ones on a real piece of flooring, not clipped down into a broken rim.
        public static void Settle(Part piece,Renderer mesh,RubbleCourse.Surfaces surfaces,int floor,double now,float time)
        {
            if(!mesh||surfaces==null||time<.52f)return;
            Bounds b=mesh.bounds;
            float bearing=RubbleCourse.FloorY(floor)+.010f;
            if(b.min.y>bearing+.17f)return;
            float lift=Mathf.Max(0,bearing-b.min.y), dx=0;
            if(surfaces.HasGap(floor,now,out var gap)&&b.max.x>gap-RubbleCourse.HalfHole&&b.min.x<gap+RubbleCourse.HalfHole)
            {
                float sign=b.center.x<gap?-1:1;
                dx=RubbleCourse.SafePad(gap,sign,b.extents.x,.02f)-b.center.x;
            }
            if(dx!=0||lift>0)piece.t.position+=new Vector3(dx,lift,0);
        }
    }
}

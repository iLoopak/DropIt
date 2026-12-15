using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    // Only the simulated trajectory is drawn. The two lines share all samples
    // and differ in depth by 6 mm along the viewing axis to avoid z fighting.
    internal sealed class PathRibbon
    {
        struct Point { public double time, bottom, x; }
        readonly Point[] points=new Point[192];
        readonly LineRenderer edge, stripe;
        readonly Fall sim;
        readonly Vector3 forward;
        int start, end;

        public PathRibbon(Fall fall, Camera camera, Material cream, Material orange)
        {
            sim=fall;
            forward=camera.transform.forward;
            edge=Create("Porcelain hem",cream,.58f);
            stripe=Create("Orange path",orange,.58f*.54f);
            sim.Position+=Append;
        }
        internal static LineRenderer Create(string title, Material mat, float width)
        {
            var line=new GameObject(title).AddComponent<LineRenderer>();
            line.alignment=LineAlignment.View;
            line.useWorldSpace=true;
            line.sharedMaterial=mat;
            line.startWidth=line.endWidth=width;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.positionCount=0;
            return line;
        }
        public void Reset()
        {
            start=end=0; Append(0,Fall.Start);
            edge.positionCount=stripe.positionCount=0;
        }
        void Append(double time,double bottom)
        {
            if(end-start>=points.Length) start++;
            points[end++%points.Length]=new Point{time=time,bottom=bottom,x=sim.X};
        }
        public bool Clear => edge.positionCount==0 && stripe.positionCount==0;
        public void Draw(double rest)
        {
            while(start<end)
            {
                var p=points[start%points.Length];
                if(sim.Time+rest-p.time<=1.15 && p.bottom-sim.Bottom<=10)break;
                start++;
            }
            int n=end-start;
            edge.positionCount=stripe.positionCount=n>1?n:0;
            if(n<2)return;
            for(int i=0;i<n;i++)
            {
                var sample=points[(start+i)%points.Length];
                var v=new Vector3((float)sample.x,(float)sample.bottom+Fall.BodyHalfHeight,0)+forward*.38f;
                edge.SetPosition(i,v);
                stripe.SetPosition(i,v-forward*.006f);
            }
        }
    }
}

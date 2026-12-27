using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One opaque, outlined world-space pickup reused across the entire tower.
    // Tick marks are the actual tolerance, not the radius of the outer ring.
    internal sealed class CampaignRelayRing : IDisposable
    {
        readonly GameObject root;
        readonly Material ink,amber,mint;
        readonly LineRenderer edge,ring,left,right;
        readonly bool reduced;
        int previous=-1;
        float age;
        Vector3 cue;
        internal CampaignRelayRing(Material paper,bool reducedMotion)
        {
            reduced=reducedMotion;
            root=new GameObject("Štafeta / průlet kroužkem");
            Material Paint(Color color)
            {
                var m=new Material(paper);
                m.SetColor("_BaseColor",color);return m;
            }
            ink=Paint(new Color32(38,28,47,255));
            amber=Paint(new Color32(255,176,77,255));
            mint=Paint(new Color32(125,250,231,255));
            LineRenderer Line(string name,Material fill,float width,int n)
            {
                var line=PathRibbon.Create(name,fill,width);
                line.transform.SetParent(root.transform,false);
                line.positionCount=n;line.enabled=false;
                return line;
            }
            edge=Line("Obrys",ink,.18f,33);
            ring=Line("Impuls",amber,.105f,33);
            left=Line("Levá hrana",paper,.055f,2);
            right=Line("Pravá hrana",paper,.055f,2);
        }

        internal void Present(CampaignRelayAccount mode,Fall sim,Vector3 washer,float dt)
        {
            var run=mode?.Flight;
            bool aim=mode!=null&&sim.State==Fall.Phase.Aiming&&mode.Capacity>0;
            int current=run?.Offer??-1;
            if(current!=previous)
            {
                age=0;previous=current;
                if(current>=0)cue=Position(run.Course[current],sim.X);
            }
            bool collecting=current>=0&&!reduced&&age<.24f;
            int incoming=run?.Upcoming??-1;
            var at=Vector3.zero;
            if(aim)
            {
                // A reticle on the launch rail, not a second playable pickup.
                // The first real socket is below the initial view.
                at=new Vector3((float)mode.Course.Approach,(float)Fall.Start-1.6f,-1.50f);
            }
            else if(collecting)at=cue;
            else if(incoming>=0)at=Position(run.Course[incoming],sim.X);
            bool show=aim||collecting||incoming>=0&&Mathf.Abs(washer.y-at.y)<12f;
            edge.enabled=ring.enabled=show;
            left.enabled=right.enabled=show&&!collecting;
            if(!show)return;
            bool aligned=aim?mode.Course[0].LinesUp(sim.X):
                collecting||run.Course[incoming].LinesUp(sim.X);
            ring.sharedMaterial=aligned?mint:amber;
            float radius=.57f;
            if(collecting)
            {
                float t=age/.24f;
                at=Vector3.Lerp(cue,new Vector3(washer.x,washer.y+.18f,cue.z),1-(1-t)*(1-t));
                radius*=(1+.31f*Mathf.Sin(t*Mathf.PI))*(1-.82f*t);
                age+=Mathf.Clamp(dt,0,.20f);
            }
            for(int i=0;i<33;i++)
            {
                float a=i*Mathf.PI/16;
                Vector3 p=at+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                edge.SetPosition(i,p);ring.SetPosition(i,p+Vector3.back*.012f);
            }
            if(left.enabled)
            {
                Tick(left,at,-(float)CampaignRelayCourse.Reach);
                Tick(right,at,(float)CampaignRelayCourse.Reach);
            }
        }
        static Vector3 Position(CampaignRelayCourse.Switch turn,double x)=>
            new Vector3((float)turn.Socket(x),(float)(turn.Plane+Fall.BodyHalfHeight),-1.50f);
        static void Tick(LineRenderer line,Vector3 at,float dx)
        {
            line.SetPosition(0,at+new Vector3(dx,-.19f,-.02f));
            line.SetPosition(1,at+new Vector3(dx,.19f,-.02f));
        }

        public void Dispose()
        {
            Object.Destroy(root);Object.Destroy(ink);Object.Destroy(amber);Object.Destroy(mint);
        }
    }
}

using UnityEngine;

namespace DropIt
{
    // Painted target centered on the solver's sweep socket. Its larger
    // drawing never enlarges Reach or grants stock to an off-rail cast.
    internal sealed class ForkTokenView
    {
        internal const float Radius=.29f, PickupSeconds=.24f;
        readonly LineRenderer edge,ring,glyph;
        readonly Material dark;
        readonly bool reduced;
        bool received;
        Vector3 lastSocket;
        float age;
        internal bool SocketVisible {get; private set;}
        internal bool PickupAnimating {get; private set;}
        internal float DrawnRadius {get; private set;}
        internal Vector3 Centre {get; private set;}
        internal Vector3 DrawnCentre {get; private set;}

        internal ForkTokenView(Material cream,Material amber,bool reducedMotion)
        {
            reduced=reducedMotion;
            dark=new Material(cream){name="Dark practice outline"};
            dark.SetColor("_BaseColor",new Color32(27,30,45,255));
            edge=PathRibbon.Create("Půjčka / tmavý lem",dark,.111f);
            ring=PathRibbon.Create("Půjčka / průletový kroužek",amber,.058f);
            glyph=PathRibbon.Create("Půjčka / vodítko",cream,.047f);
            edge.positionCount=ring.positionCount=33;
            glyph.positionCount=3;
            Reset();
        }

        internal void Reset()
        {
            received=false;age=0;DrawnRadius=0;
            SocketVisible=PickupAnimating=edge.enabled=ring.enabled=glyph.enabled=false;
        }

        internal void Collect()
        {
            if(received)return;
            received=true;age=0;
        }

        internal void Show(Fall f,int lastVisible,Vector3 washer,double wall=0)
        {
            var p=f.Stack?.Fork??default;
            SocketVisible=p.Enabled&&f.State!=Fall.Phase.Stopped&&!f.ForkPassed&&p.Gate<=lastVisible;
            PickupAnimating=received&&!reduced&&f.State==Fall.Phase.Falling&&age<PickupSeconds;
            edge.enabled=ring.enabled=glyph.enabled=SocketVisible||PickupAnimating;
            if(!edge.enabled){DrawnRadius=0;return;}
            Centre=new Vector3((float)p.RiskyX,(float)p.WorldY,-1.44f);
            if(!PickupAnimating)
            {
                if(DrawnRadius!=Radius||lastSocket!=Centre)
                {
                    Draw(Centre,Radius,1,0,p.Direction);
                    lastSocket=Centre;
                }
                return;
            }

            // A little unwinding arc pulls toward the moving washer. The
            // cue and stock text are already live; this never gates input.
            float t=age/PickupSeconds;
            float ease=1-(1-t)*(1-t);
            Vector3 end=new Vector3(washer.x,washer.y+.34f,Centre.z-.035f);
            Vector3 pos=Vector3.Lerp(Centre,end,ease)+Vector3.up*(.20f*4*t*(1-t));
            Draw(pos,Radius*(1+.33f*Mathf.Sin(t*Mathf.PI))*(1-.82f*t),
                1-.67f*t,.78f*t*Mathf.PI,p.Direction);
            if(double.IsFinite(wall)&&wall>0)age+=(float)wall;
        }

        void Draw(Vector3 centre,float radius,float arc,float angle,int direction)
        {
            DrawnRadius=radius;
            DrawnCentre=centre;
            for(int i=0;i<33;i++)
            {
                float a=angle+i*Mathf.PI/16*arc;
                Vector3 p=centre+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                edge.SetPosition(i,p);
                ring.SetPosition(i,p+Vector3.back*.012f);
            }
            glyph.SetPosition(0,centre+new Vector3(-direction*.29f,.42f,0)*radius+Vector3.back*.024f);
            glyph.SetPosition(1,centre+new Vector3(direction*.29f,0,0)*radius+Vector3.back*.024f);
            glyph.SetPosition(2,centre+new Vector3(-direction*.29f,-.42f,0)*radius+Vector3.back*.024f);
        }

        internal void Dispose()
        {
            if(edge)Object.Destroy(edge.gameObject);
            if(ring)Object.Destroy(ring.gameObject);
            if(glyph)Object.Destroy(glyph.gameObject);
            if(dark)Object.Destroy(dark);
        }
    }
}

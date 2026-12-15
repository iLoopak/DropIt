using UnityEngine;

namespace DropIt
{
    // A real wall-mounted stock cue, centred on the solver's sweep socket.
    // No collider or flashing VFX and no borrowed energy from the artwork.
    internal sealed class ForkTokenView
    {
        readonly LineRenderer ring, glyph;
        TowerStack seen;
        internal bool Visible=>ring.enabled;
        internal Vector3 Centre {get; private set;}

        internal ForkTokenView(Material cream,Material amber)
        {
            ring=PathRibbon.Create("Půjčka / průletový kroužek",amber,.045f);
            glyph=PathRibbon.Create("Půjčka / vodítko",cream,.030f);
            ring.loop=true;
            ring.positionCount=24;
            glyph.positionCount=3;
            ring.enabled=glyph.enabled=false;
        }

        internal void Show(Fall f,int lastVisible)
        {
            var tower=f.Stack;
            var p=tower?.Fork??default;
            bool show=p.Enabled&&f.State!=Fall.Phase.Stopped&&!f.ForkPassed&&p.Gate<=lastVisible;
            ring.enabled=glyph.enabled=show;
            if(!show||ReferenceEquals(tower,seen))return;
            seen=tower;
            Centre=new Vector3((float)p.RiskyX,(float)p.WorldY,-1.23f);
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12;
                ring.SetPosition(i,Centre+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(float)ForkLessonPlan.Reach);
            }
            glyph.SetPosition(0,Centre+new Vector3(-p.Direction*.03f,.075f,-.015f));
            glyph.SetPosition(1,Centre+new Vector3(p.Direction*.045f,0,-.015f));
            glyph.SetPosition(2,Centre+new Vector3(-p.Direction*.03f,-.075f,-.015f));
        }

        internal void Dispose()
        {
            if(ring)Object.Destroy(ring.gameObject);
            if(glyph)Object.Destroy(glyph.gameObject);
        }
    }
}

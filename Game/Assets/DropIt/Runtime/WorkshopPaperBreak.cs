using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // One single, non-interactive graphic. The jagged aperture really uncovers
    // the poster below it; no whole-screen flash, physics, particles, or audio.
    internal sealed class WorkshopPaperBreak : MaskableGraphic
    {
        const int Edges=32;
        readonly Vector2[] rays=new Vector2[Edges+4];
        readonly float[] angles=new float[Edges+4];
        float rip,scatter;
        public void Reveal(float aperture,float debris)
        {
            if(rip==aperture&&scatter==debris)return;
            rip=aperture;scatter=debris;SetVerticesDirty();
        }
        static readonly float[] Grain={.871f,.971f,.778f,.865f,.817f,.994f,.831f,1,
            .739f,.828f,.963f,.879f,.941f,.811f,.913f,1,.777f,.981f,.838f,.970f,.821f,.914f,
            .869f,1,.789f,.887f,.851f,.970f,.810f,.961f,.780f,.867f};
        static readonly Color32 Plan=new(26,48,124,255),Plate=new(30,53,133,255),Rough=new(255,215,164,255);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(rip>=.998f||scatter>=1)return;
            var bounds=rectTransform.rect;
            Vector2 origin=bounds.center+new Vector2(-.028f*bounds.width,-.013f*bounds.height);
            float far=(bounds.max-origin).magnitude+.03f*bounds.height;
            far=Mathf.Max(far,(bounds.min-origin).magnitude+.03f*bounds.height);
            float radius=Mathf.Lerp(bounds.height*.025f,far*1.45f,rip);
            float EdgeDistance(Vector2 unit)
            {
                float dx=unit.x>=0?bounds.xMax-origin.x:origin.x-bounds.xMin;
                float dy=unit.y>=0?bounds.yMax-origin.y:origin.y-bounds.yMin;
                return Mathf.Min(dx/Mathf.Max(.000001f,Mathf.Abs(unit.x)),dy/Mathf.Max(.000001f,Mathf.Abs(unit.y)));
            }
            Vector2 Ray(int i)
            {
                float a=i*Mathf.PI*2/Edges;
                return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            int V(Vector2 pt,Color32 ink)
            {
                int i=mesh.currentVertCount;mesh.AddVert(pt,ink,Vector2.zero);return i;
            }
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 ink)
            {
                int i=V(a,ink);V(b,ink);V(c,ink);V(d,ink);
                mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
            }
            void Stroke(Vector2 a,Vector2 b,float width,Color32 ink)
            {
                Vector2 z=b-a;
                if(z.sqrMagnitude<.01f)return;
                Vector2 n=new Vector2(-z.y,z.x).normalized*(width*.5f);
                Quad(a+n,b+n,b-n,a-n,ink);
            }

            // Always tessellate the full rect without a diagonal corner hole.
            // Additional rays through the four exact corners make each boundary straight.
            for(int i=0;i<Edges;i++)
            {rays[i]=Ray(i);angles[i]=i*Mathf.PI*2/Edges;}
            for(int i=0;i<4;i++)
            {
                Vector2 to=new Vector2(i%2==0?bounds.xMin:bounds.xMax,i<2?bounds.yMin:bounds.yMax)-origin;
                float a=Mathf.Atan2(to.y,to.x);
                rays[Edges+i]=to.normalized;
                angles[Edges+i]=a>=0?a:a+2*Mathf.PI;
            }
            System.Array.Sort(angles,rays);
            float Jitter(float angle)
            {
                float n=angle/(Mathf.PI*2)*Edges;
                int a=Mathf.FloorToInt(n)%Edges;
                return Mathf.Lerp(Grain[a],Grain[(a+1)%Edges],n-Mathf.Floor(n));
            }
            const float edge=4.5f;
            for(int i=0;i<rays.Length;i++)
            {
                int j=(i+1)%rays.Length;
                var a=rays[i];var b=rays[j];
                float ea=EdgeDistance(a),eb=EdgeDistance(b);
                float da=Mathf.Min(ea,radius*Jitter(angles[i])),db=Mathf.Min(eb,radius*Jitter(angles[j]));
                var ai=origin+a*da;var bi=origin+b*db;
                Quad(ai,origin+a*ea,origin+b*eb,bi,i%5==1?Plate:Plan);
                var ao=origin+a*Mathf.Min(ea,da+edge);var bo=origin+b*Mathf.Min(eb,db+edge);
                Quad(ai,ao,bo,bi,Rough);
            }
            // Short drafting marks remain on the material around the opening.
            var draft=new Color32(193,204,238,184);
            for(int i=0;i<Edges;i+=2)
            {
                var a=Ray(i);
                float inkt=Mathf.Min(EdgeDistance(a),radius*Grain[i]+15);
                float outkt=Mathf.Min(EdgeDistance(a),inkt+(i%4==0?15:7));
                Stroke(origin+a*inkt,origin+a*outkt,1.35f,draft);
            }

            // Eight paper splinters, deterministic from the frame, never simulated.
            float drift=1-(1-scatter)*(1-scatter);
            byte alpha=(byte)(242*(1-scatter*scatter));
            for(int i=0;i<8;i++)
            {
                var d=Ray(i*4+1);var n=new Vector2(-d.y,d.x);
                float distance=bounds.height*(.044f+(.53f+(i%3)*.07f)*drift);
                Vector2 p=origin+d*distance+n*(18*drift*(i%2==0?1:-1));
                float sz=(14+i%3*3)*(1-.60f*scatter);
                var color=i%3==0?new Color32(255,161,96,alpha):new Color32(255,235,202,alpha);
                Quad(p+n*sz,p+d*sz*.8f,p-n*sz*.6f,p-d*sz*.55f,color);
            }
        }
    }
}

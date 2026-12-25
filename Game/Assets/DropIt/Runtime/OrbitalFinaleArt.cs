using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // Color plate from original Blender geometry + one-shot localized painterly
    // VFX. Nothing here observes physics, spawns objects, operates RNG, or advances
    // the end clock. One 1536x1024 alpha atlas, same UI draw call as the comic frame.
    internal static class OrbitalFinaleArt
    {
        internal static readonly Vector2 White=new(1523f/1536f,11.5f/1024f);
        static readonly Rect Whole=UV(0,0,576);
        static readonly Rect[] Plates={UV(599,0,300),UV(909,0,300),UV(1219,0,300),
            UV(599,311,300),UV(909,311,300),UV(1219,311,300)};
        static readonly Rect Flame=UV(0,593,330),Plume=UV(345,628,320),Coal=UV(684,628,320);
        static readonly Color32 Sun=new(254,192,109,255), Core=new(255,235,171,255),
            Umber=new(142,44,55,255), Coral=new(255,121,73,255), Mint=new(196,225,199,255);
        const float Tau=6.283185307f;

        internal static void Paint(VertexHelper v,Rect screen,in EndingFrame f,in EndingLayout p,bool quiet)
        {
            float start=(float)f.Planet, broken=(float)f.Blast;
            Vector2 point=new(screen.xMin+(float)p.PlanetX*screen.width,screen.yMin+(float)p.PlanetY*screen.height);
            float r=(float)p.Radius*screen.height;
            if(r<=0||start<=.001f)return;
            float finish=(float)f.Copy;
            // Make room for the static washer and keep the last large bodies
            // on-screen without shrinking the established whole-orbit shot.
            point-=new Vector2(screen.width*.012f,screen.height*.043f)*finish;
            r*=1-finish*.065f;
            float visibility=1-finish*.12f;
            float igniting=quiet?0:E(broken,.006f,.095f)*(1-E(broken,.12f,.29f));
            float detonation=E(broken,.08f,.30f);
            Vector2 Radial(float q,float scale)=>point+new Vector2(Mathf.Cos(q),Mathf.Sin(q))*(scale*r);
            Color A(Color c,float a){c.a*=Mathf.Clamp01(a);return c;}

            // Retain every pixel of the authentic outer sphere through the
            // whole-orbit hold. Before outbreak, cracks are inside the silhouette.
            if(detonation<.999f)
            {
                Sprite(v,Whole,point,Vector2.one*(2.36f*r),0,new Color(1,1,1,start*(1-detonation)));
                float angle=(float)p.ExitAngle;
                var washer=new Vector2(screen.xMin+(float)p.WasherX*screen.width,screen.yMin+(float)p.WasherY*screen.height);
                var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                // Guided ejection ray is a single printed trace in the same
                // view as the true sphere and never hides the airborne silhouette.
                float scale=Mathf.Max(0,Vector2.Dot(washer-point,direction)-(float)p.WasherSize*screen.height*.4f);
                float toRim=Mathf.Min(scale,r*.978f);
                if(scale>r*.012f)
                {
                    var outer=point+direction*toRim;
                    float opacity=start*(1-detonation);
                    Line(v,point,outer,r*.016f,A(Umber,opacity*.62f));
                    Line(v,point,outer,r*.0077f,A(Sun,opacity*.79f));
                    Line(v,point,outer,r*.0026f,A(Core,opacity*.96f));
                    float after=scale-toRim;
                    if(after>r*.05f)
                    {
                        for(int i=0;i<8;i++)
                        {
                            var a=outer+direction*(after*i*.125f);
                            var b=outer+direction*(after*(i*.125f+.081f));
                            Line(v,a,b,r*.0037f,A(i%4==0?Mint:Sun,opacity*.89f));
                        }
                    }
                }
                if(igniting>.001f)
                {
                    for(int i=0;i<9;i++)
                    {
                        float a=i*Tau/9f+.29f;
                        var tip=point;
                        for(int j=1;j<=7;j++)
                        {
                            float wiggle=.185f*Mathf.Sin(i*2.7f+j*1.78f)*(.75f-j*.065f);
                            var end=Radial(a+wiggle,j*.1275f);
                            float weight=(8-j)/7f;
                            Line(v,tip,end,r*(.011f+.017f*weight),A(Umber,igniting*.84f));
                            Line(v,tip,end,r*(.0040f+.008f*weight),A(Coral,igniting*.96f));
                            if(j<5)Line(v,tip,end,r*.0024f,A(Core,igniting*.86f));
                            if(j==3||j==5)
                            {
                                var twig=Radial(a+wiggle+(i%2==0?1:-1)*.178f,(j+.99f)*.1275f);
                                Line(v,end,twig,r*.0033f,A(Coral,igniting*.65f));
                            }
                            tip=end;
                        }
                    }
                }
            }
            if(detonation<=.001f)return;

            // Exterior fire/corona: energetic but local. Core burst and the
            // pressure wave cannot fill the whole viewport or turn white.
            if(!quiet&&broken<.98f)
            {
                float wave=E(broken,.125f,.30f)*(1-E(broken,.45f,.79f));
                float shock=1.03f+broken*.64f;
                for(int i=0;i<34;i++)
                {
                    float a=Tau*i/34+.08f;
                    float b=a+.153f;
                    Line(v,Radial(a,shock),Radial(b,shock),r*(.0043f+wave*.0065f),A(Sun,wave*.61f*start));
                    if(i%5==1)Line(v,Radial(a+.03f,shock+.087f),Radial(b-.023f,shock+.087f),
                        r*.0021f,A(Coral,wave*.44f*start));
                }
                float rising=E(broken,.09f,.25f), falling=1-E(broken,.49f,.95f);
                float force=rising*falling;
                for(int i=0;i<11;i++)
                {
                    float a=i*Tau/11+.247f+.093f*Mathf.Sin(i*7.13f);
                    float scale=.49f+broken*.36f+(i%3)*.035f;
                    float length=r*(.86f+.73f*((i*11)%13)/12f)*(.61f+.47f*rising);
                    var pos=Radial(a,scale);
                    Sprite(v,i%4==0?Coal:Plume,pos,new Vector2(length,length*(.63f+(i%3)*.11f)),a,
                        new Color(1,.95f,.95f,force*start*(.61f+.35f*((i*3)%11)/10f)));
                }
            }

            // Six exposures use the same real camera and independent curved
            // solid meshes. Blend adjacent poses, never fractions of a stale image.
            float progress=quiet?5:E(broken,.14f,1)*5;
            int aFrame=Mathf.Min(5,Mathf.FloorToInt(progress)), bFrame=Mathf.Min(5,aFrame+1);
            float blend=progress-aFrame;
            Vector2 domain=Vector2.one*(r*3.75f);
            Sprite(v,Plates[aFrame],point,domain,0,new Color(1,1,1,start*detonation*(1-blend)*visibility));
            if(bFrame!=aFrame&&blend>.005f)
                Sprite(v,Plates[bFrame],point,domain,0,new Color(1,1,1,start*detonation*blend*visibility));

            // A few foreground tongues break over the seared lips of the
            // plates. Most of the corona remains behind real Blender shells.
            if(!quiet&&broken<.98f)
            {
                float hot=E(broken,.16f,.31f)*(1-E(broken,.52f,.86f));
                for(int i=0;i<5;i++)
                {
                    float a=.37f+i*Tau/5+.10f*Mathf.Sin(i*2.7f);
                    float len=r*(.91f+.19f*(i%3)+.21f*broken);
                    Sprite(v,i%2==0?Plume:Flame,Radial(a,.64f+.31f*broken),new Vector2(len,len*.61f),a,
                        new Color(1,.94f,.96f,start*hot*(.46f+.10f*(i%3))));
                }
            }
            float simmer=quiet?.173f:Mathf.Lerp(.95f,.192f,E(broken,.39f,.99f));
            float middle=quiet?.48f:Mathf.Lerp(.88f,.50f,E(broken,.37f,.98f));
            Sprite(v,Flame,point,Vector2.one*(r*middle*1.62f),.14f,
                new Color(1,.92f,.94f,simmer*detonation*start));
            if(!quiet&&broken<.96f)
            {
                float pop=E(broken,.13f,.24f)*(1-E(broken,.52f,.96f));
                for(int i=0;i<26;i++)
                {
                    float a=i*Tau/26+.66f;
                    float scale=.72f+broken*(.64f+(i%7)*.055f);
                    var head=Radial(a,scale);
                    var tail=Radial(a-.026f,scale-.095f-(i%4)*.035f);
                    if(i%3==0)
                        Sprite(v,Coal,head,Vector2.one*(r*(.13f+(i%5)*.021f)),a,new Color(1,.91f,.97f,pop*.83f*start));
                    else Line(v,tail,head,r*(.003f+(i%4)*.0015f),A(i%3==1?Coral:Sun,pop*.82f*start));
                }
            }
            for(int i=0;i<11;i++)
            {
                float a=i*Tau/11+.19f*Mathf.Sin(3.13f*i),scale=.69f+(i%4)*.112f;
                var p0=Radial(a,scale);
                float size=r*(.113f+(i%4)*.044f)*(quiet?.65f:Mathf.Lerp(1,.72f,broken));
                Sprite(v,Coal,p0,new Vector2(size,size*.81f),a,new Color(1,.92f,.94f,
                    start*detonation*(quiet?.46f:Mathf.Lerp(.52f,.38f,broken))));
            }
        }

        static float E(float v,float a,float b){float t=Mathf.Clamp01((v-a)/(b-a));return t*t*(3-2*t);}
        static Rect UV(float x,float y,float size)=>Rect.MinMaxRect((x+.5f)/1536f,
            1-(y+size-.5f)/1024f,(x+size-.5f)/1536f,1-(y+.5f)/1024f);
        static void Line(VertexHelper v,Vector2 start,Vector2 end,float half,Color tint)
        {
            Vector2 d=end-start;
            if(d.sqrMagnitude<=1e-8||tint.a<.004f)return;
            var n=new Vector2(-d.y,d.x).normalized*half;
            Quad(v,start-n,start+n,end+n,end-n,tint,White,White,White,White);
        }
        static void Sprite(VertexHelper v,Rect uv,Vector2 at,Vector2 size,float a,Color tint)
        {
            if(tint.a<.004f)return;
            var x=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(size.x*.5f);
            var y=new Vector2(-Mathf.Sin(a),Mathf.Cos(a))*(size.y*.5f);
            Quad(v,at-x-y,at-x+y,at+x+y,at+x-y,tint,new Vector2(uv.xMin,uv.yMin),
                new Vector2(uv.xMin,uv.yMax),new Vector2(uv.xMax,uv.yMax),new Vector2(uv.xMax,uv.yMin));
        }
        static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint,
            Vector2 u0,Vector2 u1,Vector2 u2,Vector2 u3)
        {
            int i=v.currentVertCount;
            v.AddVert(a,tint,u0);v.AddVert(b,tint,u1);v.AddVert(c,tint,u2);v.AddVert(d,tint,u3);
            v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
        }
    }
}

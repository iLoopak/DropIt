using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    // The opening plate has an actual empty centre (live camera). Space art
    // is an original illustration of an intact globe, its shaft and full break.
    internal sealed class CampaignEndingInk : MaskableGraphic
    {
        static readonly Color32 Ink=new(32,23,48,255), Deep=new(46,27,64,255),
            Violet=new(75,41,97,255), Berry=new(137,60,91,255), Rose=new(187,103,109,255),
            Clay=new(223,137,100,255), Amber=new(248,168,91,255), Sulphur=new(255,215,123,255),
            Paper=new(255,232,193,255), Mint=new(178,224,205,255);
        Texture2D orbitalAtlas;
        bool triedOrbitalArt;
        internal bool HasOrbitalAtlas=>orbitalAtlas;
        public override Texture mainTexture=>orbitalAtlas?orbitalAtlas:Texture2D.whiteTexture;
        internal void LoadOrbitalArt()
        {
            if(triedOrbitalArt)return;
            triedOrbitalArt=true;
            var candidate=Resources.Load<Texture2D>("DropIt/OrbitalFinale/PlanetAtlas");
            // Deliberate fallback for an older or partial bundle; the prior
            // vector planet and input sequence remain usable unchanged.
            if(!candidate||candidate.width!=1536||candidate.height!=1024)return;
            orbitalAtlas=candidate;SetMaterialDirty();SetVerticesDirty();
        }
        EndingFrame frame;
        EndingLayout placement;
        bool wide, quiet, fallbackWasher;
        internal void Frame(in EndingFrame next,in EndingLayout layout,bool landscape,bool noMotion,bool missingWasher)
        {
            bool changed=wide!=landscape||quiet!=noMotion||fallbackWasher!=missingWasher||
                frame.Curtain!=next.Curtain||frame.Impact!=next.Impact||frame.Planet!=next.Planet||
                frame.Pullback!=next.Pullback||frame.Flight!=next.Flight||frame.Blast!=next.Blast||frame.Copy!=next.Copy;
            frame=next;placement=layout;wide=landscape;quiet=noMotion;fallbackWasher=missingWasher;
            if(changed)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r=rectTransform.rect;
            if(r.width<=2||r.height<=2)return;
            float sx=r.height/r.width;
            Vector2 P(float x,float y)=>new(r.xMin+x*r.width,r.yMin+y*r.height);
            void Triangle(Vector2 a,Vector2 b,Vector2 c,Color c0)
            {
                int i=v.currentVertCount;
                Vector2 uv=orbitalAtlas?OrbitalFinaleArt.White:Vector2.zero;
                v.AddVert(a,c0,uv);v.AddVert(b,c0,uv);v.AddVert(c,c0,uv);
                v.AddTriangle(i,i+1,i+2);
            }
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color c0)
            {Triangle(a,b,c,c0);Triangle(a,c,d,c0);}
            void Line(Vector2 a,Vector2 b,float half,Color c0)
            {
                Vector2 n=new Vector2(a.y-b.y,b.x-a.x).normalized*half*r.height;
                Quad(a+n,b+n,b-n,a-n,c0);
            }
            void Shape(Color c0,params float[] xs)
            {
                var a=P(xs[0],xs[1]);
                for(int i=2;i+3<xs.Length;i+=2)Triangle(a,P(xs[i],xs[i+1]),P(xs[i+2],xs[i+3]),c0);
            }
            Color A(Color c,float alpha){c.a*=Mathf.Clamp01(alpha);return c;}
            void Diamond(Vector2 at,float radius,Color col)
            {
                float d=radius*r.height;
                Quad(at+new Vector2(0,d),at+new Vector2(d,0),at+new Vector2(0,-d),at+new Vector2(-d,0),col);
            }

            float cover=(float)frame.Curtain, impact=(float)frame.Impact, opened=(float)frame.Planet;
            if(cover<.999f)
            {
                Shape(Ink,0,1,1,1,1,.965f,0,.933f);
                Shape(Deep,0,1,wide?.405f:.64f,1,wide?.346f:.42f,.716f,0,.658f);
                Shape(Berry,0,.658f,wide?.346f:.42f,.716f,wide?.341f:.417f,.698f,0,.637f);
                float foot=wide?.26f:.44f;
                Shape(Ink,0,0,foot,0,foot,.039f,0,.116f);
                Shape(Ink,foot,0,1,0,1,.113f,foot,.039f);
                Line(P(.06f,.913f),P(wide?.267f:.33f,.913f),.0025f,Amber);
                for(int i=0;i<24;i++)
                {
                    if(i%3==2)continue;
                    float x=.029f+i*.0145f;
                    Diamond(P(x,.685f+x*.16f),.0014f,A(Paper,.40f));
                }
                if(!quiet&&impact>.015f)
                {
                    // The ink is not a full-screen flash and stays away from
                    // the physical appliance in the exposed viewport.
                    Shape(A(Berry,impact*.95f),0,.14f,wide?.55f:.58f,.26f,wide?.45f:.45f,.34f,0,.295f);
                    Shape(A(Sulphur,impact*.90f),1,.985f,wide?.807f:.545f,.906f,1,.944f);
                    Shape(A(Paper,impact*.85f),1,.887f,wide?.884f:.83f,.84f,1,.866f);
                    for(int i=0;i<6;i++)
                    {
                        float y=.11f+i*.014f;
                        Line(P(.021f+i*.01f,y),P(.183f+i*.012f,y+.03f),i%2==0?.0015f:.0006f,A(Amber,impact));
                    }
                }
            }
            if(cover>0)
            {
                // Opaque transition is only one dark-ink wipe. The camera may
                // restore under its closed aperture, not while visible.
                float edge=-.29f+cover*1.60f;
                Shape(Ink,-.40f,-.1f,edge-.21f,-.1f,edge+.07f,1.1f,-.4f,1.1f);
                if(cover<.997f)
                {
                    Shape(A(Berry,.92f),edge-.222f,0,edge-.207f,0,edge+.045f,1,edge+.026f,1);
                    Shape(A(Paper,.85f),edge-.207f,0,edge-.199f,0,edge+.052f,1,edge+.045f,1);
                }
                else
                {
                    Shape(Deep,0,0,1,0,1,1,0,1);
                    Shape(Violet,0,.985f,1,.995f,1,.967f,0,.934f);
                    float foot=wide?.515f:.78f;
                    Shape(Ink,0,.014f,foot,.010f,foot,.026f,0,.061f);
                    Shape(Ink,foot,.010f,1,.006f,1,.126f,foot,.026f);
                    Shape(Berry,wide?.618f:.375f,0,1,0,1,.119f);
                    Shape(Berry,wide?.77f:.61f,1,1,.968f,1,1);
                    Line(P(.073f,wide?.925f:.956f),P(wide?.193f:.34f,wide?.925f:.956f),.0027f,Amber);
                    for(int j=0;j<12;j++)for(int i=0;i<13;i++)
                    {
                        float x=.018f+i*.013f,y=.069f+j*.0135f;
                        if((wide||j<3)&&i+2*j<21&&(i+j)%11!=0)
                            Diamond(P(x,y),.0008f+.0021f*(1-(i+2*j)/22f),A(Berry,.69f));
                    }
                }
            }
            if(opened<=.001f)return;
            float cx=(float)placement.PlanetX,cy=(float)placement.PlanetY,radius=(float)placement.Radius;
            float angle=(float)placement.ExitAngle,broken=(float)frame.Blast,end=(float)frame.Copy;
            const float tau=6.2831853f;
            var pivot=P(cx,cy);
            Vector2 Disc(float a,float q)=>P(cx+Mathf.Cos(a)*radius*sx*q,cy+Mathf.Sin(a)*radius*q);
            for(int i=0;i<49;i++)
            {
                float x=.046f+((i*73+29)%509)/570f;
                float y=.134f+((i*97+83)%487)/630f;
                if(end>.01f&&wide&&x<.58f)continue;
                // Keep some empty sky around the intact shape and wash.
                if((P(x,y)-pivot).sqrMagnitude<r.height*r.height*radius*radius*1.43f)continue;
                Diamond(P(x,y),i%11==0?.0048f:.0018f+(i%5)*.0004f,
                    A(i%7==0?Mint:Paper,opened*(i%11==0?.78f:.29f)));
            }

            void Band(float inner,float outer,float start,float endAngle,int steps,Color col,Vector2 shift,float roll=0)
            {
                Vector2 Point(float a,float radiusFraction)=>Disc(a+roll,radiusFraction)+shift;
                for(int i=0;i<steps;i++)
                {
                    float a=Mathf.Lerp(start,endAngle,(float)i/steps),b=Mathf.Lerp(start,endAngle,(i+1f)/steps);
                    if(inner==0)Triangle(pivot+shift,Point(a,outer),Point(b,outer),col);
                    else Quad(Point(a,inner),Point(a,outer),Point(b,outer),Point(b,inner),col);
                }
            }
            if(orbitalAtlas)
            {
                OrbitalFinaleArt.Paint(v,r,in frame,in placement,quiet);
            }
            else if(broken<.005f)
            {
                Band(0,1.012f,0,tau,74,A(Ink,opened),Vector2.zero);
                Band(0,.989f,0,tau,72,A(Berry,opened),Vector2.zero);
                Band(.796f,.981f,1.13f,5.87f,49,A(Rose,opened),Vector2.zero);
                Band(.664f,.800f,1.60f,5.43f,44,A(Clay,opened*.92f),Vector2.zero);
                Band(.525f,.663f,1.89f,5.11f,40,A(Rose,opened*.92f),Vector2.zero);
                Band(.951f,.983f,1.19f,3.54f,28,A(Paper,opened),Vector2.zero);
                Band(.909f,.928f,1.46f,3.25f,20,A(Paper,opened*.37f),Vector2.zero);
                float left=angle-.225f,right=angle+.209f;
                Band(0,.957f,left,right,22,A(Violet,opened),Vector2.zero);
                Band(.752f,.952f,left,right,20,A(Rose,opened),Vector2.zero);
                Band(.512f,.720f,left,right,20,A(Clay,opened),Vector2.zero);
                Band(.238f,.472f,left,right,20,A(Amber,opened),Vector2.zero);
                Band(0,.196f,left,right,20,A(Sulphur,opened),Vector2.zero);
                Line(pivot,Disc(left,.961f),.0023f,A(Paper,opened*.76f));
                Line(pivot,Disc(right,.961f),.0023f,A(Paper,opened*.76f));
                for(int i=0;i<16;i++)
                {
                    float a=1.49f+i*.243f,row=.73f+(i%3)*.061f;
                    Diamond(Disc(a,row),.0032f-(i%3)*.0004f,A(Ink,.29f*opened));
                    Diamond(Disc(a+.12f,row-.035f),.0017f,A(Paper,.58f*opened));
                }
                var c=Disc(angle,.20f);
                Diamond(c,.016f,A(Paper,opened));
                // The dashed edge continues as one trajectory to the actual
                // graphic washer, ending short of its silhouette.
                var w=P((float)placement.WasherX,(float)placement.WasherY);
                var ray=w-pivot;
                if(ray.magnitude>.005f)
                {
                    var tail=w-ray.normalized*(float)(r.height*placement.WasherSize*.38);
                    if(Vector2.Dot(tail-pivot,ray)>0)
                    {
                        float reached=Mathf.Clamp01((float)frame.Flight*.80f+.13f);
                        var exit=Disc(angle,.965f);
                        var tip=Vector2.Lerp(pivot,tail,reached);
                        Line(pivot,tip,.0042f,A(Sulphur,opened*.73f));
                        Line(pivot,tip,.0014f,A(Paper,opened*.87f));
                        for(int i=0;i<8;i++)
                        {
                            var a=Vector2.Lerp(exit,tail,i*.128f);
                            var b=Vector2.Lerp(exit,tail,i*.128f+.075f);
                            if(Vector2.Dot(tail-exit,ray)>0)Line(a,b,.0018f,A(i%3==0?Mint:Sulphur,opened*.89f));
                        }
                    }
                }
            }
            else
            {
                // Ten original plate silhouettes move outward independently.
                // This opens a hole around the whole globe, not a single slash.
                for(int i=0;i<10;i++)
                {
                    float a=i*tau/10f-.15f+(i%3)*.031f,b=(i+1)*tau/10f-.15f+((i+1)%3)*.031f;
                    float mid=.5f*(a+b),gap=.017f+.063f*broken;
                    float travel=radius*broken*(.26f+.31f*((i*7)%11)/10f);
                    var shift=P(cx+Mathf.Cos(mid)*travel*sx,cy+Mathf.Sin(mid)*travel)-pivot;
                    float roll=(i%2==0?1:-1)*broken*(.065f+.036f*(i%3));
                    float outR=.93f+.048f*((i*5)%9)/8f;
                    Band(.34f+.089f*(i%5),outR,a+gap,b-gap,11,A(Ink,opened),shift,roll);
                    Band(.49f+.069f*(i%3),outR*.986f,a+gap+.008f,b-gap-.013f,10,
                        A(i%3==1?Rose:Berry,opened),shift,roll);
                    Band(.773f,outR*.992f,a+gap+.015f,b-gap-.010f,9,A(i%3==2?Amber:Clay,opened),shift,roll);
                    Band(.586f,.738f,a+gap+.053f,b-gap-.035f,6,A(i%2==0?Rose:Sulphur,opened*.91f),shift,roll);
                    if(i%3==0)Band(outR-.025f,outR*.992f,a+gap+.034f,b-gap-.054f,6,A(Paper,opened),shift,roll);
                    if(i%2==0)
                    {
                        var p=Disc(mid+.21f,.31f+.46f*broken)+shift;
                        Diamond(p,.004f+radius*.031f,A(i%3==0?Paper:Amber,opened));
                    }
                }
                if(!quiet&&broken<.98f)
                {
                    var tint=A(Sulphur,opened*Mathf.Sin(Mathf.PI*Mathf.Sqrt(broken))*.73f);
                    for(int i=0;i<22;i++)
                    {
                        float a=i*tau/22f+.095f;
                        Line(Disc(a,.95f+.67f*broken),Disc(a+.098f,.95f+.67f*broken),.0021f,tint);
                    }
                    Diamond(pivot,radius*(.20f+.26f*broken),A(Amber,opened*(1-broken)*.67f));
                }
            }
            if(fallbackWasher)
            {
                // Safe fallback if a player bundle lost the existing art. Keep
                // a readable orange aperture silhouette outside the same globe.
                float x=(float)placement.WasherX,y=(float)placement.WasherY,sz=(float)placement.WasherSize*.35f;
                Shape(A(Ink,opened),x-sz*sx,y-sz,x+sz*sx,y-sz,x+sz*sx,y+sz,x-sz*sx,y+sz);
                Shape(A(Amber,opened),x-sz*sx*.83f,y-sz*.84f,x+sz*sx*.83f,y-sz*.84f,
                    x+sz*sx*.83f,y+sz*.84f,x-sz*sx*.83f,y+sz*.84f);
                Vector2 centre=P(x,y-.07f*sz);
                for(int i=0;i<22;i++)
                {
                    float a=i*tau/22f,b=(i+1f)*tau/22f;
                    Triangle(centre,P(x+Mathf.Cos(a)*sz*sx*.49f,y+(Mathf.Sin(a)*.49f-.07f)*sz),
                        P(x+Mathf.Cos(b)*sz*sx*.49f,y+(Mathf.Sin(b)*.49f-.07f)*sz),A(Ink,opened));
                }
            }
        }
    }
}

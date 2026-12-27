using System;

// Authoring geometry in metres relative to the stock plaster bed. The same
// catalogue drives the native mesh and the headless geometry/clearance audit.
namespace DropIt
{
    internal static class StrataDesign
    {
        internal readonly struct Stroke
        {
            internal readonly int Mat,N;
            internal readonly float Ax,Ay,Az,Bx,By,Bz,From,To;
            internal Stroke(int mat,int n,float x,float y,float z,float X,float Y,float Z,float a,float b)
            {Mat=mat;N=n;Ax=x;Ay=y;Az=z;Bx=X;By=Y;Bz=Z;From=a;To=b;}
        }
        // 0 structural charcoal, 1 local material, 2 cut brass / heartwood, 3 chalk.
        internal static void Emit(StrataMap.Gate g,int state,Action<Stroke> emit)
        {
            int open=g.Remaining(state),bits=(state>>(3*g.Id))&7;
            if(open==0)return;
            void Bar(int m,float x,float y,float z,float X,float Y,float Z,float r,float q=0,int faces=6)
                =>emit(new Stroke(m,faces,x,y,z,X,Y,Z,r,q<=0?r:q));
            void Back(float x,float y,float X,float Y,float r,int m=1)=>Bar(m,x,y,.68f,X,Y,.68f,r);
            void Ring(float x,float y,float z,float rad,int n,float thick,int m,float squish=1)
            {
                for(int j=0;j<n;j++)
                {
                    float a=6.2831853f*j/n,b=6.2831853f*(j+1)/n;
                    Bar(m,x+rad*(float)Math.Cos(a),y+rad*squish*(float)Math.Sin(a),z,
                        x+rad*(float)Math.Cos(b),y+rad*squish*(float)Math.Sin(b),z,thick,thick,5);
                }
            }
            float l=(float)g.PinX(0),c=(float)g.PinX(1),r=(float)g.PinX(2);
            // The closed bed holds across the whole shaft even when the accessible
            // corners are all on one side. Show its load-bearing face from the front.
            Bar(0,-3.85f,.10f,-.27f,3.85f,.10f,-.27f,.071f,.071f,4);
            for(int j=0;j<7;j++){float x=-3.30f+1.10f*j;
                Bar(1,x-.16f,.12f,-.28f,x+.16f,.23f,-.26f,.035f,.035f,4);}
            switch(g.Shape)
            {
                case StrataShape.Bolts: // low scissor lift, four forgings and two clevises
                    Back(l,.13f,r,.13f,.095f,0);Back(l,.94f,r,.94f,.065f);
                    for(int j=0;j<2;j++){float x=j==0?l:c,X=j==0?c:r;Back(x,.19f,X,.88f,.055f);Back(x,.88f,X,.19f,.055f);}
                    break;
                case StrataShape.Counterweight:
                    Back(l,.17f,r,.17f,.065f,0);Back(l,.92f,r,.92f,.06f,0);
                    for(int j=0;j<5;j++){float x=l+(r-l)*(j+.5f)/5;Back(x,.26f,x,.76f,.075f+(j%2)*.025f);Back(x-.08f,.52f,x+.08f,.52f,.035f,3);}
                    Ring(c,.46f,.49f,.31f,8,.055f,2);break;
                case StrataShape.Coupling:
                    Back(l,.36f,r,.36f,.15f);Ring(c,.56f,.53f,.36f,10,.065f,2);
                    for(int j=0;j<6;j++){float x=(float)Math.Cos(j*1.0472f),y=(float)Math.Sin(j*1.0472f);Back(c+.30f*x,.55f+.30f*y,c+.46f*x,.55f+.46f*y,.07f);}
                    break;
                case StrataShape.Roots:
                    for(int j=0;j<3;j++)
                    {float x=(float)g.PinX(j),bend=x+(j==0?.24f:-.19f);Bar(1,x-.18f,.09f,.74f,bend,.48f,.52f,.13f,.08f);
                     Bar(1,bend,.48f,.52f,x,.89f,.24f,.08f,.045f);Bar(2,bend,.48f,.52f,bend+.28f,.72f,.68f,.052f,.015f);}
                    break;
                case StrataShape.Arch:
                    for(int j=0;j<8;j++)
                    {float t=j/8f,T=(j+1)/8f;Back(l+(r-l)*t,.15f+3.1f*t*(1-t),l+(r-l)*T,.15f+3.1f*T*(1-T),j%2==0?.13f:.10f);}
                    break;
                case StrataShape.Wedge:
                    Back(l,.17f,c-.24f,.81f,.15f);Back(c+.24f,.81f,r,.17f,.15f);
                    for(int k=0;k<3;k++)Bar(k==1?2:1,c-.16f+k*.15f,.87f,.52f,c-.12f+k*.12f,.29f+(k%2)*.10f,.5f,.087f,.015f);
                    break;
                case StrataShape.Fossil:
                    Back(l,.16f,r,.24f,.078f,0);
                    for(int k=0;k<5;k++){float x=l+(r-l)*(k+.5f)/5,q=k%2==0?.61f:.73f;Back(x,.22f,x-.14f,q,.09f);
                        Bar(2,x-.14f,q,.68f,x+.07f,q+.11f,.41f,.073f,.032f);}
                    break;
                case StrataShape.Switch:
                    Ring(c,.47f,.59f,.36f,9,.08f,1);Back(l,.80f,c,.33f,.085f,2);Back(c,.33f,r,.65f,.12f);
                    for(int k=0;k<4;k++){float x=l+(c-l)*(k+.5f)/4;Back(x,.24f,x+.12f,.59f,.04f,0);}
                    break;
                case StrataShape.Basalt:
                    for(int k=0;k<7;k++){float x=l+(r-l)*(k+.5f)/7;Bar(k%3==0?0:1,x-.11f,.08f,.65f,x+.07f,.46f+(k*7%5)*.11f,.5f,.14f,.12f);}
                    break;
                default: // cooling crown, lobed jacket connected by a cold side manifold
                    for(int k=0;k<6;k++){float x=l+(r-l)*k/5;Back(x,.21f,x+.08f,.61f+(k%2)*.16f,.12f,1);
                        Bar(2,x+.08f,.61f+(k%2)*.16f,.68f,x+.08f,.67f+(k%2)*.16f,.39f,.075f,.055f);}
                    Back(l,.14f,r,.20f,.09f,0);Ring(r,.58f,.52f,.27f,8,.055f,2);break;
            }
            for(int p=0;p<3;p++)
            {
                if(g.Shape==StrataShape.Bolts&&p==1)continue;
                float x=(float)g.PinX(p);bool gone=(bits&(1<<p))!=0,live=(open&(1<<p))!=0;
                // Even when lugs share a viable passage, their actual metal is
                // on opposite corners of the washer, never three co-located HUD lights.
                Bar(0,x,.07f,-.21f,x,.22f,.33f,.145f,.12f);
                if(gone){Bar(2,x,.15f,-.19f,x+(p==0?-.12f:.12f),.25f,-.28f,.065f,.025f,5);continue;}
                float h=live?(float)Fall.Desk:.46f;
                Bar(1,x,.17f,0,x,h-.14f,0,.125f,.083f,5);
                Bar(live?2:0,x,h-.17f,0,x,h-.035f,0,.143f,.125f,8);
                Bar(live?3:1,x,h-.035f,0,x,h,0,.132f,.132f,5);
                // Split fork distinguishes a timed latch from a plain strike.
                if(live&&g.RequiresPulse(state,p))
                    for(int side=-1;side<=1;side+=2)
                        Bar(2,x+side*.16f,h-.20f,-.17f,x+side*.22f,h-.04f,-.17f,.036f);
            }
        }
    }
}

using System;

namespace DropIt
{
    // Geometry-only cartoon cord. Inputs are posed artwork and frozen impact
    // apertures; nothing in this file can touch the falling body or wallet.
    internal static class PowerCordShape
    {
        public const int Knots=25, RouteCapacity=96;
        public const float Length=2.28f, MaxLength=2.48f, TubeRadius=.037f, PlugRadius=.162f, PlugReach=.28f;
        const float HalfWidth=5.82f, Front=-1.24f, Rear=2.74f;
        const float CableClearance=.083f; // tube radius + edge/piece allowance
        internal readonly struct V
        {
            public readonly float X,Y,Z;
            public V(float x,float y,float z){X=x;Y=y;Z=z;}
            public static V operator +(V a,V b)=>new V(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
            public static V operator -(V a,V b)=>new V(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
            public static V operator *(V a,float k)=>new V(a.X*k,a.Y*k,a.Z*k);
            public float Size=>MathF.Sqrt(X*X+Y*Y+Z*Z);
            public V Unit { get { float d=Size;return d>1e-5f?this*(1/d):new V(0,0,1); } }
            public bool Finite=>float.IsFinite(X)&&float.IsFinite(Y)&&float.IsFinite(Z);
        }
        internal readonly struct Slab
        {
            // Ordered from roof down. A band's span includes the concrete
            // thickness and any outward flex allowance supplied by the view.
            public readonly float Low,High,Hole,Half;
            public readonly bool Open;
            public Slab(float low,float high,float hole,float half,bool open)
            {Low=low;High=high;Hole=hole;Half=half;Open=open;}
        }
        internal readonly struct Pose
        {
            public readonly V Tail,Forward;
            public readonly bool Seated;
            public Pose(V tail,V forward,bool seated=false){Tail=tail;Forward=forward.Unit;Seated=seated;}
        }
        public static V SocketTail(float aimX)=>new V(aimX+1.18f,8.78f,-.41f);
        static V Lerp(V a,V b,float u)=>a+(b-a)*u;
        static float Clamp(float t,float a,float b)=>Math.Max(a,Math.Min(b,t));
        static float Ease(float t){t=Clamp(t,0,1);return t*t*(3-2*t);}
        public static Pose Plug(V port,V exit,float aimX,float seconds,bool aiming,bool stopped,
            float rest,float speed,bool still)
        {
            V home=SocketTail(aimX);
            var toward=new V(0,0,1);
            if(aiming||seconds<=0)return new Pose(home,toward,true);
            float tug=Ease(seconds/.15f);
            float follow=Ease((seconds-.062f)/.46f);
            float settle=stopped?Ease(rest/.73f):0;
            float sway=still?0:(float)Math.Sin(7.5f*(seconds+rest))*.13f*(1-settle)*follow;
            float advert=Clamp(speed/8,0,1);
            V trailing=port+exit*(.48f+sway)+new V(0,1.02f+.30f*advert,-.47f);
            V limp=port+exit*.51f+new V(0,-.52f,-.53f);
            V end=Lerp(trailing,limp,settle);
            V head=Lerp(new V(.23f,.84f,-.56f),new V(.11f,-.93f,-.23f),settle);
            return new Pose(Lerp(home+new V(.06f,-.095f,-.31f)*tug,end,follow),
                Lerp(toward,head,follow));
        }

        static float Curve(V start,V exit,Pose plug,V[] raw,float slack)
        {
            V a=start+exit*.34f, b=plug.Tail-plug.Forward*.28f;
            // Belly pushes away from the face and the visible side panel.
            V bend=(exit*.80f+new V(0,-.48f,-.23f)).Unit;
            float length=0;
            raw[0]=start;
            for(int i=1;i<Knots;i++)
            {
                float t=i/(float)(Knots-1), q=1-t, envelope=16*t*t*q*q;
                raw[i]=start*(q*q*q)+a*(3*q*q*t)+b*(3*q*t*t)+plug.Tail*(t*t*t)+bend*(envelope*slack);
                length+=(raw[i]-raw[i-1]).Size;
            }
            return length;
        }
        static void UseLength(V port,V exit,Pose plug,V[] raw,float desired)
        {
            float a=0,b=1.25f;
            for(int n=0;n<9;n++)
            {
                float m=(a+b)*.5f;
                if(Curve(port,exit,plug,raw,m)<desired)a=m;else b=m;
            }
            Curve(port,exit,plug,raw,(a+b)*.5f);
        }
        static bool Inside(V v,float padding)=>v.Finite&&Math.Abs(v.X)<=HalfWidth-padding&&
            v.Z>=Front+padding&&v.Z<=Rear-padding;
        internal static bool Clear(V a,V b,Slab[] slabs,int count,float padding)
        {
            if(!Inside(a,padding)||!Inside(b,padding))return false;
            float dy=b.Y-a.Y;
            for(int i=0;i<count;i++)
            {
                var s=slabs[i];
                float lo=s.Low-padding, hi=s.High+padding;
                if(Math.Max(a.Y,b.Y)<lo||Math.Min(a.Y,b.Y)>hi)continue;
                if(!s.Open||s.Half<=padding)return false;
                float ma,mb;
                if(Math.Abs(dy)<1e-6f){ma=a.X;mb=b.X;}
                else
                {
                    float va=(lo-a.Y)/dy,vb=(hi-a.Y)/dy;
                    ma=Lerp(a,b,Clamp(Math.Min(va,vb),0,1)).X;
                    mb=Lerp(a,b,Clamp(Math.Max(va,vb),0,1)).X;
                }
                if(Math.Max(Math.Abs(ma-s.Hole),Math.Abs(mb-s.Hole))>s.Half-padding+2e-5f)return false;
            }
            return true;
        }

        // At both faces of every truly opened slab, insert a point anchored
        // inside that contact's real aperture. Do not bend on a normal crack
        // or a cosmetic break. Clamp the pin, never clamp an attached endpoint.
        internal static int Route(V[] raw,int points,Slab[] slabs,int count,V[] path)
        {
            int used=1;
            path[0]=raw[0];
            bool Append(V value,bool fixedEnd)
            {
                V v=value;
                for(int i=0;i<count;i++)
                {
                    var s=slabs[i];
                    if(v.Y<s.Low-CableClearance-1e-5f||v.Y>s.High+CableClearance+1e-5f)continue;
                    if(!s.Open||s.Half<=CableClearance)return false;
                    float left=s.Hole-s.Half+CableClearance, right=s.Hole+s.Half-CableClearance;
                    if(fixedEnd&&(v.X<left||v.X>right))return false;
                    v=new V(Clamp(v.X,left,right),v.Y,v.Z);
                }
                if(used>=path.Length||!Clear(path[used-1],v,slabs,count,CableClearance))return false;
                if((v-path[used-1]).Size<.000001f)return true;
                path[used++]=v;return true;
            }
            for(int i=1;i<points;i++)
            {
                var a=raw[i-1];var b=raw[i];
                float dy=b.Y-a.Y;
                if(Math.Abs(dy)>1e-5f)
                {
                    bool down=dy<0;
                    for(int j=down?0:count-1;down?j<count:j>=0;j+=down?1:-1)
                    {
                        var slab=slabs[j];
                        float hi=slab.High+CableClearance, lo=slab.Low-CableClearance;
                        float t=( (down?hi:lo)-a.Y)/dy, u=( (down?lo:hi)-a.Y)/dy;
                        if(t>0&&t<1&&!Append(Lerp(a,b,t),false))return 0;
                        if(u>0&&u<1&&!Append(Lerp(a,b,u),false))return 0;
                    }
                }
                if(!Append(b,i==points-1))return 0;
            }
            return used>1?used:0;
        }
        internal static float Arc(V[] path,int n)
        {
            float length=0;
            for(int i=1;i<n;i++)length+=(path[i]-path[i-1]).Size;
            return length;
        }
        static Pose GuideTip(V port,Pose pose,Slab[] slabs,int count)
        {
            if(pose.Seated)return pose;
            var tail=pose.Tail;
            var point=pose.Forward*PlugReach;
            for(int i=0;i<count;i++)
            {
                var s=slabs[i];
                float lowest=Math.Min(tail.Y,tail.Y+point.Y), highest=Math.Max(tail.Y,tail.Y+point.Y);
                if(s.Open)
                {
                    float d=Math.Max(s.Low-PlugRadius-highest,lowest-s.High-PlugRadius);
                    if(d>.55f)continue;
                    float left=s.Hole-s.Half+PlugRadius+.028f-Math.Min(0,point.X);
                    float right=s.Hole+s.Half-PlugRadius-.028f-Math.Max(0,point.X);
                    if(left>right)continue;
                    // Ease toward the actual opening *before* reaching it.
                    // This avoids a sudden tug the moment the free plug
                    // meets an opened floor's upper face.
                    float x=tail.X+(Clamp(tail.X,left,right)-tail.X)*(1-Ease(d/.55f));
                    tail=new V(x,tail.Y,tail.Z);
                }
                else if(port.Y>s.High&&lowest<s.High+PlugRadius)
                    tail=new V(tail.X,s.High+PlugRadius+.018f-Math.Min(0,point.Y),tail.Z);
                else if(port.Y<s.Low&&highest>s.Low-PlugRadius)
                    tail=new V(tail.X,s.Low-PlugRadius-.018f-Math.Max(0,point.Y),tail.Z);
            }
            return new Pose(tail,pose.Forward);
        }

        public static int Build(V port,V normal,Pose requested,Slab[] slabs,int count,V[] raw,V[] path,
            out Pose actual,out bool reeled)
        {
            normal=normal.Unit;
            int Try(Pose p,float length)
            {
                if(!Clear(p.Tail,p.Tail+p.Forward*PlugReach,slabs,count,PlugRadius))return 0;
                UseLength(port,normal,p,raw,length);
                int n=Route(raw,Knots,slabs,count,path);
                return Arc(path,n)<=MaxLength?n:0;
            }
            actual=GuideTip(port,requested,slabs,count);reeled=false;
            int visible=Try(actual,Length);
            if(visible!=0||requested.Seated)return visible;
            visible=Try(actual,Length-.28f);
            if(visible!=0)return visible;
            // If a wall/closed slab blocks the loose end, coil it next to
            // the grommet. If even that small pocket is blocked, draw NO
            // dangling piece. There is never an invented aperture or cable
            // tip on the far side of a slab we cannot thread.
            reeled=true;
            var coil=new Pose(port+normal*.29f+new V(0,.29f,-.46f),new V(.18f,.74f,-.44f));
            visible=Try(coil,1.25f);
            if(visible!=0){actual=coil;return visible;}
            coil=new Pose(port+normal*.20f+new V(0,-.24f,-.34f),new V(.27f,-.83f,-.40f));
            visible=Try(coil,1.05f);
            if(visible!=0){actual=coil;return visible;}
            return 0;
        }
    }
}

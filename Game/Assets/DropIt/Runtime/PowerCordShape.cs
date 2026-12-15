using System;

namespace DropIt
{
    // Art only. Current connection is from a permanent roof plug to the washer.
    // Only the camera band gets tube rings; the structural path is still checked
    // from the roof, so a hidden closed slab can never yield a false lower cable.
    internal static class PowerCordShape
    {
        public const int RouteCapacity=128;
        public const float TubeRadius=.037f, Padding=.083f;
        const float HalfWidth=5.82f,Front=-1.24f,RearWall=2.74f;
        internal readonly struct V
        {
            public readonly float X,Y,Z;
            public V(float x,float y,float z){X=x;Y=y;Z=z;}
            public static V operator +(V a,V b)=>new V(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
            public static V operator -(V a,V b)=>new V(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
            public static V operator *(V a,float k)=>new V(a.X*k,a.Y*k,a.Z*k);
            public float Size=>MathF.Sqrt(X*X+Y*Y+Z*Z);
            public bool Finite=>float.IsFinite(X)&&float.IsFinite(Y)&&float.IsFinite(Z);
        }
        internal readonly struct Rear
        {
            // Exact authored Washer_Body bounds (ArtSource/Wave0/Washer-audit.json).
            // Positive local Z faces away from the player, even while the casing
            // rolls or the opt-in drum releases its independent visual pitch.
            public const float BoxHalfX=1,BoxHalfY=1.05f,BoxFront=-.949f,BoxBack=.790f;
            const float X=.36f, Y=.29f, End=.947f, Channel=1.174f;
            public const float SleeveMargin=TubeRadius+.027f;
            readonly V centre,right,up,back;
            public Rear(V centre,V right,V up,V back)
            {this.centre=centre;this.right=right;this.up=up;this.back=back;}
            static float Dot(V a,V b)=>a.X*b.X+a.Y*b.Y+a.Z*b.Z;
            public V Point(float x,float y,float z)=>centre+right*x+up*y+back*z;
            public V Local(V p){var d=p-centre;return new V(Dot(d,right),Dot(d,up),Dot(d,back));}
            public V Terminal=>Point(X,Y,End);
            public static V PortLocal=>new V(X,Y,End);
            public V Guide
            {
                get
                {
                    // Highest corner of the current oriented enclosure in world Y.
                    // The preceding room leg cannot nose into the lid as it bends.
                    float crown=BoxHalfX*Math.Abs(right.Y)+BoxHalfY*Math.Abs(up.Y)+
                        Math.Max(BoxFront*back.Y,BoxBack*back.Y);
                    float y=Math.Max(1.37f,(crown+.147f-right.Y*X-back.Y*Channel)/Math.Max(.50f,up.Y));
                    return Point(X,y,Channel);
                }
            }
            public V Elbow=>Point(X,.67f,Channel);
            public V Tuck=>Point(X,.386f,1.077f);
            public bool Clears(V worldA,V worldB,float pad=SleeveMargin)
            {
                var a=Local(worldA);var b=Local(worldB);
                float first=0,last=1;
                bool SlabTest(float u,float v,float lo,float hi)
                {
                    float d=v-u;
                    if(Math.Abs(d)<1e-6f)return u>=lo&&u<=hi;
                    float t=(lo-u)/d,s=(hi-u)/d;
                    first=Math.Max(first,Math.Min(t,s));last=Math.Min(last,Math.Max(t,s));
                    return first<=last;
                }
                return !(SlabTest(a.X,b.X,-BoxHalfX-pad,BoxHalfX+pad)&&
                    SlabTest(a.Y,b.Y,-BoxHalfY-pad,BoxHalfY+pad)&&SlabTest(a.Z,b.Z,BoxFront-pad,BoxBack+pad));
            }
        }
        internal readonly struct Slab
        {
            public readonly float Low,High,Hole,Half;
            public readonly bool Open;
            public Slab(float low,float high,float hole,float half,bool open)
            {Low=low;High=high;Hole=hole;Half=half;Open=open;}
        }
        internal readonly struct Path
        {
            public readonly int Rings, OpenPasses, BlockedBy;
            public readonly bool Attached;
            public readonly float Metres;
            public readonly V Tip;
            public Path(int rings,int passes,int blocked,bool attached,float metres,V tip)
            {Rings=rings;OpenPasses=passes;BlockedBy=blocked;Attached=attached;Metres=metres;Tip=tip;}
        }
        public static V SocketTail(float aimX)=>new V(aimX+1.18f,8.78f,-.41f);
        static V Lerp(V a,V b,float u)=>a+(b-a)*u;
        static float Clamp(float t,float a,float b)=>Math.Max(a,Math.Min(b,t));
        static bool Inside(V v,float padding)=>v.Finite&&Math.Abs(v.X)<=HalfWidth-padding&&
            v.Z>=Front+padding&&v.Z<=RearWall-padding;
        internal static bool Ain(V v,Slab s,float pad)=>s.Open&&float.IsFinite(s.Hole)&&
            s.Half>pad&&Math.Abs(v.X-s.Hole)<=s.Half-pad+2e-5f;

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
                float va, vb;
                if(Math.Abs(dy)<1e-6f){va=0;vb=1;}
                else
                {
                    va=Clamp((lo-a.Y)/dy,0,1);vb=Clamp((hi-a.Y)/dy,0,1);
                }
                if(!Ain(Lerp(a,b,va),s,padding)||!Ain(Lerp(a,b,vb),s,padding))return false;
            }
            return true;
        }

        // Slabs top-to-bottom. Room legs stay between the padded faces,
        // open spans traverse the immutable contact centre. If the true port is
        // briefly behind an unproven face we end just before it, never beyond it.
        internal static Path Build(V roof,V port,V grommetExit,float time,bool quiet,
            Slab[] slabs,int count,float viewLow,float viewHigh,V[] mesh,Rear? rear=null)
        {
            V tip=roof;
            int n=0,passes=0,block=-1;
            float length=0;
            if(!Inside(roof,Padding)||viewHigh<=viewLow)return default;
            bool append(V p)
            {
                if(!Inside(p,Padding))return false;
                V prev=tip;
                if(rear.HasValue&&!rear.Value.Clears(prev,p))return false;
                float dy=p.Y-prev.Y;
                if(Math.Max(prev.Y,p.Y)>=viewLow&&Math.Min(prev.Y,p.Y)<=viewHigh)
                {
                    var a=prev;var b=p;
                    if(Math.Abs(dy)>1e-6f)
                    {
                        float t=(viewLow-prev.Y)/dy,q=(viewHigh-prev.Y)/dy;
                        a=Lerp(prev,p,Clamp(Math.Min(t,q),0,1));
                        b=Lerp(prev,p,Clamp(Math.Max(t,q),0,1));
                    }
                    if((a-b).Size>1e-5f)
                    {
                        if(n==0){if(mesh.Length<2)return false;mesh[n++]=a;}
                        if((mesh[n-1]-a).Size>2e-4f)return false; // disconnected strip is never bridged
                        if(n==mesh.Length)return false;
                        if((mesh[n-1]-b).Size>1e-5f)mesh[n++]=b;
                    }
                }
                tip=p;length+=(prev-p).Size;return true;
            }
            bool leg(V b,bool final,bool cap=false)
            {
                // No Y overshoot: no Bezier can cut a ceiling behind the pin.
                V a=tip;
                if(!Inside(b,Padding)||b.Y>a.Y+1e-5f)return false;
                float span=a.Y-b.Y;
                if(span<.06f)return append(b);
                int steps=span>=3.0f?8:6;
                float sway=quiet||cap?0:MathF.Sin(4.4f*time+.073f*b.Y)*.104f*Clamp(time*4,0,1);
                float bow=final? .39f*Clamp(span,0,1): .082f;
                if(cap)bow=0;
                for(int i=1;i<=steps;i++)
                {
                    float t=i/(float)steps;
                    float smooth=t*t*(3-2*t),bell=4*t*(1-t);
                    // Tangent enters each slab vertically and exits the appliance
                    // from the side. The static pay-out has a small hanging belly.
                    var p=new V(a.X+(b.X-a.X)*smooth+bell*(sway+bow*grommetExit.X),a.Y-span*t,
                        a.Z+(b.Z-a.Z)*smooth-bell*(.11f+bow*.34f));
                    if(!append(i==steps?b:p))return false;
                }
                return true;
            }
            Path result(bool attached)=>new Path(n,passes,block,attached,length,tip);
            var target=rear.HasValue?rear.Value.Guide:port;
            bool Finish()
            {
                if(!rear.HasValue)return true;
                var end=rear.Value;
                // The paid-out rope stays behind the actual moving rear panel.
                // Tail links still use the same immutable slab predictor before
                // entering real openings. Only the decorative grommet is seated
                // on the washer surface. No per-caster overlay or cutout.
                bool Link(V value)=>Clear(tip,value,slabs,count,Padding-.008f)&&append(value);
                if(Link(end.Elbow)&&Link(end.Tuck)&&Link(port))return true;
                block=-2;return false;
            }
            for(int i=0;i<count;i++)
            {
                var s=slabs[i];
                float hi=s.High+Padding+.012f,lo=s.Low-Padding-.012f;
                if(target.Y>=hi)break; // no need to evaluate deeper decks
                if(!s.Open||s.Half<=Padding||!float.IsFinite(s.Hole))
                {
                    block=i;
                    if(tip.Y>hi)leg(new V(Clamp(tip.X,-5.54f,5.54f),hi,-.44f),false,cap:true);
                    return result(false);
                }
                // The aperture follows the actual broken contact, not aim, side
                // impulse destination, furniture or a generic lane decoration.
                var entry=new V(s.Hole,hi,-.40f);
                if(tip.Y>=hi&&!leg(entry,false)){block=i;return result(false);}
                if(target.Y>lo)
                {
                    if(!Ain(target,s,Padding)||!append(target)){block=i;return result(false);}
                    return result(Finish());
                }
                if(!append(new V(s.Hole,lo,-.40f))){block=i;return result(false);}
                passes++;
            }
            return result(leg(target,!rear.HasValue)&&Finish());
        }
    }
}

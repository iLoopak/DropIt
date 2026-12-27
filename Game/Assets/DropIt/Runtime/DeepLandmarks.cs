using System;
using System.Collections.Generic;

namespace DropIt
{
    internal readonly struct V3
    {
        public readonly float x,y,z;
        public V3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static V3 operator +(V3 a,V3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static V3 operator -(V3 a,V3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static V3 operator *(V3 a,float f)=>new(a.x*f,a.y*f,a.z*f);
        public static V3 operator *(float f,V3 a)=>a*f;
        internal float Dot(V3 a)=>x*a.x+y*a.y+z*a.z;
        internal static V3 Cross(V3 a,V3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        internal V3 Unit=>this*(1/(float)Math.Sqrt(Math.Max(1e-14,Dot(this))));
    }

    internal enum LandmarkKind {Karst,Nautilus,Furnace}

    // A landmark lives where the ordinary course really bears the load, not
    // at a free-floating depth threshold. The last room is the actual target.
    internal readonly struct DeepLandmarkRoom
    {
        public readonly LandmarkKind Kind;public readonly StrataMap.Gate Gate;
        public readonly int Rank,Sign;public readonly float Spice;public readonly uint Seed;
        internal readonly StrataMap Map;
        internal DeepLandmarkRoom(StrataMap map,LandmarkKind kind)
        {
            Map=map;Kind=kind;Seed=map.Tower.Seed;
            Gate=kind==LandmarkKind.Furnace?default:map.Gates[kind==LandmarkKind.Karst?4:6];
            Rank=kind==LandmarkKind.Furnace?map.Tower.Campaign.Core:Gate.Rank;
            uint h=unchecked((Seed^((uint)kind+11)*0x9e3779b9u)*0x85ebca77u);h^=h>>15;
            Sign=(h&1)==0?-1:1;Spice=((h>>8)&255)/255f;
        }
        internal static bool Select(Fall f,int first,int last,out DeepLandmarkRoom room)
        {
            room=default;
            if(f?.Strata is not StrataSnapshot s||!ReferenceEquals(f.Stack,s.Map.Tower)||first<0||last<first)return false;
            for(int i=0;i<3;i++)
            {
                var place=new DeepLandmarkRoom(s.Map,(LandmarkKind)i);
                if(last<place.Rank-2||first>place.Rank+1)continue;
                // The terminal reveal cannot hang above a still-sealed ceiling.
                if(place.Kind==LandmarkKind.Furnace&&!f.IsOpen(f.Stack.Campaign.CoreCeiling))continue;
                room=place;return true;
            }
            return false;
        }
        internal int Mask(Fall f)
        {
            if(f?.Strata is not StrataSnapshot s||!ReferenceEquals(s.Map,Map))return 0;
            if(Kind!=LandmarkKind.Furnace)return ((s.Initial|f.NewStrata)>>(Gate.Id*3))&7;
            if(!f.IsOpen(Map.Tower.Campaign.CoreCeiling))return 0;
            if(f.State!=Fall.Phase.Stopped||f.StopFloor!=Rank||f.Count==0)return 5;
            var h=f.Events[f.Count-1];
            return h.IsCoreTarget&&!h.Open&&!h.Bypassed&&h.Storey==Rank?7:5;
        }
        internal bool EqualsLayout(in DeepLandmarkRoom other)=>ReferenceEquals(Map,other.Map)&&Kind==other.Kind;
    }

    internal readonly struct LandmarkFace
    {
        internal readonly V3 A,B,C;internal readonly int Part,Mat;
        internal LandmarkFace(int p,int m,V3 a,V3 b,V3 c){Part=p;Mat=m;A=a;B=b;C=c;}
    }

    // An inspectable local mesh is shared by the runtime and the native-
    // independent cutaway capture. No Unity colliders, rewards, or timing here.
    internal sealed partial class DeepLandmarkMesh
    {
        internal readonly List<LandmarkFace> Faces=new(2800);
        internal readonly V3[] Pivots=new V3[4];
        internal static DeepLandmarkMesh Build(in DeepLandmarkRoom r)
        {
            var m=new DeepLandmarkMesh();
            switch(r.Kind){case LandmarkKind.Karst:m.Karst(r);break;case LandmarkKind.Nautilus:m.Nautilus(r);break;default:m.Furnace(r);break;}
            var lo=new V3[4];var hi=new V3[4];for(int i=0;i<4;i++){lo[i]=new(100,100,100);hi[i]=new(-100,-100,-100);}
            foreach(var t in m.Faces){Add(t.Part,t.A);Add(t.Part,t.B);Add(t.Part,t.C);}
            void Add(int i,V3 v){var a=lo[i];var b=hi[i];lo[i]=new(Math.Min(v.x,a.x),Math.Min(v.y,a.y),Math.Min(v.z,a.z));hi[i]=new(Math.Max(v.x,b.x),Math.Max(v.y,b.y),Math.Max(v.z,b.z));}
            for(int i=0;i<4;i++)m.Pivots[i]=(lo[i]+hi[i])*.5f;
            return m;
        }
        void Tri(int part,int mat,V3 a,V3 b,V3 c)
        {
            var n=V3.Cross(b-a,c-a);if(n.Dot(n)>1e-12f)Faces.Add(new LandmarkFace(part,mat,a,b,c));
        }
        void Quad(int p,int m,V3 a,V3 b,V3 c,V3 d){Tri(p,m,a,b,c);Tri(p,m,a,c,d);}
        void Plate(int p,int m,V3[] points,float depth)
        {
            if(points==null||points.Length<3||depth<=0)return;int n=points.Length;
            V3 centre=default;double sign=0;for(int k=0;k<n;k++){var a=points[k];var b=points[(k+1)%n];sign+=a.x*b.y-a.y*b.x;centre+=a;}
            centre*=1f/n;V3 dz=new(0,0,depth);
            for(int k=0;k<n;k++)
            {
                var a=points[k];var b=points[(k+1)%n];if(sign>0)(a,b)=(b,a);
                Tri(p,m,centre,a,b);Tri(p,m,centre+dz,b+dz,a+dz);
                Quad(p,m,a,a+dz,b+dz,b);
            }
        }
        void Tube(int p,int m,V3 a,V3 b,float ra,float rb,int sides=7)
        {
            var delta=b-a;if(delta.Dot(delta)<1e-10)return;
            var n=delta.Unit;var u=V3.Cross(n,Math.Abs(n.z)<.90f?new V3(0,0,1):new V3(0,1,0)).Unit;var v=V3.Cross(n,u);
            V3 point(int k){double t=6.283185307179586*k/sides;return u*(float)Math.Cos(t)+v*(float)Math.Sin(t);}
            for(int k=0;k<sides;k++){var c=point(k);var d=point((k+1)%sides);
                Quad(p,m,a+c*ra,a+d*ra,b+d*rb,b+c*rb);Tri(p,m,a,a+d*ra,a+c*ra);Tri(p,m,b,b+c*rb,b+d*rb);}
        }
    }

    // Motion follows a real open fixture (or the actual elliptical Core
    // contact). No predicted collision, early depth, or elapsed timer can arm it.
    internal sealed class DeepLandmarkMotion
    {
        readonly double[,] times=new double[3,3];
        public DeepLandmarkMotion(){Reset();}
        internal void Reset(){for(int i=0;i<3;i++)for(int k=0;k<3;k++)times[i,k]=-10;}
        internal void Hit(Fall f,in Fall.Impact h)
        {
            if(f?.Strata is not StrataSnapshot s||!ReferenceEquals(f.Stack,s.Map.Tower)||h.Bypassed)return;
            if(h.StrataBit!=0&&h.Open&&h.IsFixture)
            {
                int id=s.Map.IdAt(h.Storey);
                if(id!=4&&id!=6)return;
                int b=(h.StrataBit>>(3*id))&7;
                if((f.NewStrata&h.StrataBit)!=0&&(b==1||b==2||b==4))times[id==4?0:1,b==1?0:b==2?1:2]=h.Time;
            }
            else if(h.Storey==s.Map.Tower.Campaign.CoreCeiling&&h.Open&&!h.IsFixture&&f.IsOpen(h.Storey))
            {times[2,0]=times[2,2]=h.Time;}
            else if(h.IsCoreTarget&&h.Storey==s.Map.Tower.Campaign.Core&&!h.Open&&f.State==Fall.Phase.Stopped&&f.IsOpen(s.Map.Tower.Campaign.CoreCeiling))times[2,1]=h.Time;
        }
        internal float Stroke(in DeepLandmarkRoom room,int part,int mask,double now,bool reduced)
        {
            if(part==0||(mask&(1<<(part-1)))==0)return 0;
            double when=times[(int)room.Kind,part-1];
            if(when<0)return 1; // already broken in an earlier paid/settled attempt
            if(now<when)return 0;
            if(reduced)return 1;
            float t=(float)Math.Min(1,Math.Max(0,(now-when)/.76));
            // Fractured pieces first drop, then settle; no continuous ambient movement.
            return t*t*(3-2*t);
        }
        // Prepare once per moving group, not once for every duplicated flat-shaded vertex.
        internal readonly struct Movement
        {
            readonly V3 pivot;
            readonly float cos,sin,dx,dy,dz;
            readonly bool moving;
            internal Movement(V3 centre,float angle,float x,float y,float z)
            {pivot=centre;cos=(float)Math.Cos(angle);sin=(float)Math.Sin(angle);dx=x;dy=y;dz=z;moving=true;}
            internal V3 Apply(V3 original)
            {
                if(!moving)return original;
                var d=original-pivot;float x=pivot.x+d.x*cos-d.y*sin+dx;
                if(original.z<1.65f&&Math.Abs(original.x)>4.03f)x=original.x<0?Math.Min(-4.05f,x):Math.Max(4.05f,x);
                return new V3(x,pivot.y+d.x*sin+d.y*cos+dy,original.z+dz);
            }
        }
        internal static Movement Prepare(in DeepLandmarkRoom r,int part,V3 pivot,float t)
        {
            if(part==0||t==0)return default;
            float side=part==1?-1:part==3?1:r.Sign;
            float angle=r.Kind==LandmarkKind.Karst?side*(part==2?.25f:.19f):r.Kind==LandmarkKind.Nautilus?side*(part==2?.31f:.23f):side*(part==2?.32f:.16f);
            float dx=side*(r.Kind==LandmarkKind.Furnace?(part==2?.10f:.70f):r.Kind==LandmarkKind.Nautilus?.40f:.29f);
            float dy=r.Kind==LandmarkKind.Furnace?(part==2?.49f:.18f):r.Kind==LandmarkKind.Karst?(part==2?-.90f:-.68f):-.49f;
            return new Movement(pivot,angle*t,dx*t,dy*t,(r.Kind==LandmarkKind.Furnace?.13f:.06f)*t);
        }
        internal static V3 Pose(in DeepLandmarkRoom room,int part,V3 original,V3 pivot,float t)
            =>Prepare(room,part,pivot,t).Apply(original);
    }
}

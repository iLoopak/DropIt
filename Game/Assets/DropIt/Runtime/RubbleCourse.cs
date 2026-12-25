using System;

namespace DropIt
{
    // Cosmetic trajectories only. No Unity RNG, colliders, mutable time integration or writes to the solver.
    internal static class RubbleCourse
    {
        internal const float Handoff=.302f, HalfHole=1.20f, Side=5.61f;
        internal const float Lip=.65f, Rear=2.49f, Front=-1.349f;
        internal const float ParkRadius=.62f, ThreadRadius=.52f, Clearance=.020f;
        internal readonly struct Plan
        {
            public readonly bool Active, Thread;
            public readonly float Hand, Nudge, Gravity, Speed, Wiggle, Spin;
            public Plan(bool thread, float hand, float nudge, float u, float v)
            {
                Active=true;Thread=thread;Hand=hand;Nudge=nudge;
                Gravity=thread?3.15f+1.12f*u:7.8f+1.8f*u;
                Speed=thread?1.01f+.33f*v:2.2f+.52f*v;
                Wiggle=u; Spin=v;
            }
        }
        // Bounds are in world metres. Eval samples the *low edge* rather than the
        // origin, so the same motion remains correct for each original angled shard.
        internal readonly struct Mark
        {
            public readonly float X,Y,Z,Scale,Radius,Pitch,Yaw,Roll;
            public Mark(float x,float y,float z,float scale,float radius,float pitch,float yaw,float roll)
            { X=x;Y=y;Z=z;Scale=scale;Radius=radius;Pitch=pitch;Yaw=yaw;Roll=roll; }
        }
        internal readonly struct Frame
        {
            public readonly float X,Y,Z,Scale,Pitch,Yaw,Roll;
            public readonly int Floor, Passed;
            public readonly bool Resting;
            public Frame(float x,float y,float z,float scale,float pitch,float yaw,float roll,int floor,int passed,bool resting)
            { X=x;Y=y;Z=z;Scale=scale;Pitch=pitch;Yaw=yaw;Roll=roll;Floor=floor;Passed=passed;Resting=resting; }
        }
        internal sealed class Surfaces
        {
            double[] openTime=Array.Empty<double>();
            float[] gap=Array.Empty<float>();
            bool[] open=Array.Empty<bool>();
            TowerStack course;
            public float BedY(int rank)=>(float)(course?.BedY(rank)??Fall.SlabY(rank));
            public int Count { get; private set; }
            public bool Clean { get; private set; }=true;
            public int Parity { get; private set; }
            public void Start(uint attempt)=>Parity=(int)(attempt&1);
            public void Reset(int count,TowerStack stack=null)
            {
                course=stack;
                Count=Math.Max(0,count);
                if(open.Length<Count)
                {
                    openTime=new double[Count];
                    gap=new float[Count];
                    open=new bool[Count];
                }
                Clean=true;
                Array.Clear(open,0,open.Length);
            }
            public void Open(int floor,float x,double visibleAt)
            {
                if(floor<0||floor+1>=Count||open[floor])return;
                open[floor]=true;openTime[floor]=visibleAt;gap[floor]=x;Clean=false;
            }
            public bool HasGap(int floor,double now,out float x)
            {
                x=0;
                if(floor<0||floor>=Count||!open[floor]||openTime[floor]>now)return false;
                x=gap[floor];return true;
            }
        }
        internal static Plan Choose(uint seed,int floor,int part,int parity)
        {
            uint a=Mix(seed+127u), b=Mix(seed+211u), c=Mix(seed+331u+unchecked((uint)part*0x85ebca77u));
            // One or two heavy front chips keep their identity on a lower lip.
            // At most one following chip on any pair of consecutive floors.
            bool thread=part==0&&((floor+parity)&1)==0&&(b&7)<5;
            bool wing=part==1||part==2;
            if(!thread&&(!wing||(part!=1+(a&1) && (b&7)>2)))return default;
            float hand=part==1?-1:part==2?1:(c&1)==0?1:-1;
            return new Plan(thread,hand,.105f+.25f*White(c>>8),White(c>>16),White(c>>1));
        }
        internal static float FloorY(int i)=>(float)Fall.SlabY(i);
        internal static float SafePad(float gapX,float hand,float half,float padding)
        {
            half=Math.Min(.99f,Math.Max(.02f,half));
            float low=-Side+half, high=Side-half;
            float l=gapX-HalfHole-half-.05f, r=gapX+HalfHole+half+.05f;
            if(hand<0&&l>=low||r>high)return Clamp(l-padding,low,high);
            return Clamp(r+padding,low,high);
        }
        internal static Frame Sample(Surfaces world,Plan plan,Mark start,int source,float hole,double startTime,double now)
        {
            float t=(float)Math.Max(0,now-startTime);
            int next=source+1,last=Math.Min(next+(plan.Thread?1:0),world.Count-1);
            float channel=Clamp(hole+plan.Nudge*plan.Hand,-Side+ThreadRadius,Side-ThreadRadius);
            float Decision(int n)=>Arrival(plan,start.Y,world.BedY(n)+1.55f);
            double At(int n)=>startTime+Decision(n);
            // Passing requires actual aperture at a stable earlier decision plane.
            // This prevents a frame hitch or earlier/later visible opening from teleporting a chunk sideways.
            if(plan.Thread&&next<last&&t>=Decision(next)&&
                world.HasGap(next,At(next),out float through)&&Math.Abs(channel-through)+ThreadRadius<=HalfHole-.03f)
                next++;
            float at=Decision(next), floor=world.BedY(next)+Clearance;
            float contact=Arrival(plan,start.Y,floor);
            float gap=world.HasGap(next,At(next),out var actual)?actual:hole;
            // Stack mode has no steering. Reserving the same lane also works if this
            // floor opens *after* a shard arrived and was already resting.
            float parked=SafePad(gap,plan.Hand,ParkRadius,plan.Nudge+.065f);
            float settle=Smooth((t-at)/Math.Max(.09f,contact-at));
            float channelBlend=Smooth(t/.24f);
            float x=plan.Thread?Lerp(Lerp(start.X,channel,channelBlend),parked,settle)
                :Lerp(start.X,parked,Smooth(t/Math.Max(.2f,contact)));
            float z=plan.Thread?Lerp(Lerp(start.Z,.72f+.19f*plan.Wiggle,channelBlend),.25f+.18f*plan.Wiggle,settle)
                :Lerp(start.Z,-.58f+.23f*plan.Wiggle,Smooth(t/.65f));
            float landAge=Math.Max(0,t-contact), land=Smooth(landAge/.31f);
            float y=Math.Max(floor,start.Y-plan.Speed*t-.5f*plan.Gravity*t*t);
            // Two small diminishing taps on the landing slab, not an engine body.
            if(t>=contact)
            {
                float p=Unit(landAge/.18f), q=Unit((landAge-.183f)/.12f);
                y+=4*(.075f+.075f*plan.Wiggle)*p*(1-p)+.12f*q*(1-q);
            }
            float tilt=Smooth(t/.33f), pitch=Lerp(start.Pitch,(plan.Wiggle-.52f)*20,tilt);
            float roll=Lerp(start.Roll,plan.Hand*(13+25*plan.Spin),tilt);
            float yaw=Lerp(start.Yaw,plan.Hand*(23+29*plan.Wiggle),tilt);
            float rocking=plan.Hand*(12+12*plan.Spin)*Sine(12*t)*(1-land)*Smooth(t/.16f);
            roll+=rocking;
            float finalScale=Math.Min(.69f,(plan.Thread?ThreadRadius:ParkRadius)/Math.Max(.06f,start.Radius));
            float scale=Lerp(start.Scale,finalScale,Smooth(t/.39f));
            return new Frame(x,y,z,scale,pitch,yaw,roll,next,next-source-1,t>=contact+.32f);
        }
        internal static float ClampX(float x,float half,float maxY,float sourceY,float gap)
        {
            float low=-Side+half,high=Side-half;
            if(maxY>sourceY-Lip-.004f)
            {
                low=Math.Max(low,gap-HalfHole+half); high=Math.Min(high,gap+HalfHole-half);
            }
            return high<low?(low+high)*.5f:Clamp(x,low,high);
        }
        internal static float Arrival(Plan p,float y,float floorY)
        { var d=Math.Max(0,y-floorY);return (float)((Math.Sqrt(p.Speed*p.Speed+2*p.Gravity*d)-p.Speed)/p.Gravity); }
        static float Unit(float x)=>Clamp(x,0,1);
        static float Clamp(float x,float a,float b)=>Math.Max(a,Math.Min(b,x));
        static float Sine(float x)=>(float)Math.Sin(x);
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Smooth(float x){float u=Unit(x);return u*u*(3-2*u);}
        static float White(uint x)=>(x&255)/255f;
        static uint Mix(uint x)
        {
            unchecked { x^=x>>16; x*=0x7feb352du; x^=x>>15; x*=0x846ca68bu; return x^(x>>16); }
        }
    }
}

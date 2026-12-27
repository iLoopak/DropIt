using System;

namespace DropIt
{
    // Pure cosmetic samples in metres/degrees. Nothing consumes UnityEngine.Random,
    // feeds the fall solver, instantiates debris, or carries integration state.
    internal static class ImpactChoreography
    {
        internal enum Style { Punch, Peel, Slough }
        internal const float OpenAt=.025f; // existing flex gets the first beat
        internal const float SideWall=5.61f, RearWall=2.49f, MaxFall=5.45f;
        internal readonly struct Pose
        {
            public readonly float X,Y,Z,Pitch,Yaw,Roll,Scale;
            public Pose(float x,float y,float z,float pitch,float yaw,float roll,float scale=1)
            { X=x; Y=y; Z=z; Pitch=pitch; Yaw=yaw; Roll=roll; Scale=scale; }
        }
        internal readonly struct Fold
        {
            public readonly float Slide,Lift,LeafRoll,LegRoll;
            public Fold(float slide,float lift,float leaf,float leg)
            { Slide=slide; Lift=lift; LeafRoll=leaf; LegRoll=leg; }
        }
        internal static Pose ContainShard(float minX,float maxX,float minYFromTile,float maxZ,
            float maxYFromTile=float.NegativeInfinity, float gapX=0,float maxDrop=MaxFall)
        {
            // Above the underside, the old tile's edges act as a purely visual guide.
            // Let the piece fan out once it has room; don't draw through the intact lips.
            float fallRoom=Smooth((-.653f-maxYFromTile)/.16f);
            float right=Math.Min(SideWall,(gapX+1.2f)*(1-fallRoom)+SideWall*fallRoom);
            float left=Math.Max(-SideWall,(gapX-1.2f)*(1-fallRoom)-SideWall*fallRoom);
            float sides=Math.Min(0,right-maxX)+Math.Max(0,left-minX);
            return new Pose(sides,Math.Max(0,-maxDrop-minYFromTile),Math.Min(0,RearWall-maxZ),0,0,0);
        }
        internal static Pattern Make(uint attempt, Fall.Impact hit)
        {
            uint contact=(uint)(hit.Floor+2);
            uint seed=Mix(unchecked(attempt*0xd2a80a3fu+contact*0x9e3779b9u));
            // Alternate shapes on Retry even if adjacent seeds happen to pick similar jitter.
            var style=(Style)((attempt%3+2*(contact%3))%3);
            return new Pattern(seed,style,(float)hit.X,Unit((float)(hit.Energy-12)/22));
        }
        internal readonly struct Pattern
        {
            public readonly Style Shape;
            readonly uint seed;
            public uint DebrisSeed=>seed;
            readonly float aim, force;
            internal Pattern(uint seed, Style style, float aim,float force)
            { this.seed=seed; Shape=style; this.aim=aim; this.force=force; }
            float Jitter(uint sample) => ((Mix(unchecked(seed+sample*0x8da6b343u))>>8)/16777216f)*2-1;
            float outward(float side) => side*Math.Max(-1,Math.Min(1,aim/Fall.AimLimit));
            public Pose Shard(int i,float pivotX,float age)
            {
                if(age<OpenAt)return default;
                bool core=i==0, front=i==1||i==2, rear=i==4||i==5;
                float side=core ? (Math.Abs(aim)>.16f ? Sign(aim) : Sign(Jitter(51))) : Sign(pivotX);
                float carry=outward(side); // right aim weights right fragments, and vice versa
                float t=age-OpenAt, j=Jitter((uint)(i+11)), k=Jitter((uint)(i+29));
                float delay, kick, down, tumble;
                switch(Shape)
                {
                    case Style.Peel:
                        // One horn of the crack follows the other, curling away under the face.
                        bool leads=Math.Abs(aim)>.21f?carry>0:side*Jitter(53)>0;
                        delay=core?0:rear?.067f:front?(leads?.012f:.066f):(leads?.023f:.083f);
                        kick=front?(leads?1.99f:1.41f):1.24f; down=core?1.8f:front?1.13f:1.02f; tumble=front?189:113;
                        break;
                    case Style.Slough:
                        // A heavy plug makes the opening; the lip follows in stepped, short falls.
                        delay=core?0:rear?.105f:front?.037f:.077f;
                        kick=front?1.48f:1.08f; down=core?2.7f:front?1.94f:1.62f; tumble=front?104:82;
                        break;
                    default:
                        // Bright front chips snap apart at once; the back drops out more quietly.
                        delay=core?0:rear?.060f:front?.007f:.029f;
                        kick=front?2.16f:1.38f; down=core?2.25f:front?1.53f:1.01f; tumble=front?154:131;
                        break;
                }
                if(!core)delay=Math.Max(0,delay+.008f*j);
                float u=Math.Max(0,t-delay);
                float life=core?.59f:rear?.57f:front?.72f:.68f;
                life+=.025f*k;
                if(u>=life)return default;
                float settle=1-E((front?9.8f:7f)*t);
                // The stop leaves the lip intact. On a break, shed the weight below that
                // lip before a piece tumbles sideways; an outward fling first exposes a
                // long triangular corner in front of the washer glass.
                float release=core?.041f:front?.062f:.079f;
                float sink=Smooth(u/release)*(core?.87f:front?.715f:.78f);
                float spread=Math.Max(0,u-release*.76f);
                float flight=1-E((front?11.8f:8.5f)*spread);
                float scale=1-Smooth((u-life+.16f)/.16f);
                float x=core ? side*(.24f+.21f*Math.Abs(carry))*flight
                    : side*(kick+.22f*j+.21f*carry+.19f*force)*flight;
                float y=-sink-.048f*settle-(down+.28f*k)*u-(core?5.5f:6.4f)*u*u;
                float z=core?.23f*flight:rear?-.47f*settle-.19f*flight:front?.16f*settle+.24f*flight:-.13f*flight;
                float pitch=(core?19:rear?-22:front?-16:-24)*(1+.22f*j)*flight;
                float yaw=side*(rear?7:front?13:17)*flight;
                float roll=side*(core?53:tumble+19*j+10*carry)*spread;
                return new Pose(x,y,z,pitch,yaw,roll,scale);
            }
            public Fold DeskSide(int side,float age)
            {
                float j=Jitter(side<0?59u:60u), c=outward(side);
                float delay=Shape==Style.Peel?.030f*(1-c):Shape==Style.Slough?.014f*(1-c):0;
                float t=Math.Max(0,age-delay);
                float u=Smooth(t/(.171f+(Shape==Style.Slough?.071f:Shape==Style.Peel?.022f:0)+.017f*j));
                float arc=Sin(u*(float)Math.PI);
                float reach=.49f+.39f*Math.Max(0,c)+.079f*j;
                float rattle=Sin(32*t)*(Shape==Style.Punch?7:4)*E(t*6)*u;
                return new Fold(side*reach*u,.08f*arc+.025f*u,
                    side*(78*u+rattle),-side*(35f+4*j)*u);
            }
            public Pose DeskProp(int i,float pivotX,float age)
            {
                // Lamp topples, mug bounces, paper catches air. All are the original three objects.
                float j=Jitter((uint)(63+i)), k=Jitter((uint)(71+i));
                float side=i==2?(Math.Abs(aim)>.26f?-Sign(aim):Sign(j)):Sign(pivotX);
                float contact=1-Unit(Math.Abs(pivotX-aim)/2.4f);
                float delay=(i==0?.02f:i==1?.043f:.070f)
                    +(1-contact)*.025f+(Shape==Style.Slough?.031f:Shape==Style.Peel?.018f:0);
                float t=Math.Max(0,age-delay);
                float life=(i==0?.63f:i==1?.83f:.96f)+.10f*j+(Shape==Style.Slough?-.064f:.031f);
                float u=Unit(t/life);
                float progress=1-(1-u)*(1-u);
                float peak=(i==0?.37f:i==1?1.22f:1.01f)*(.77f+.26f*contact+.18f*j)
                    *(Shape==Style.Punch?1.12f:Shape==Style.Slough?.72f:1);
                float baseFloor=i==0?.28f:i==1?.15f:.03f;
                float y=4*peak*u*(1-u)-(1.15f-baseFloor)*u*u;
                float distance=i==0?2.34f:i==1?3.45f:2.49f;
                float x=(side*(distance+.18f*j)-pivotX)*progress;
                float z=(i==0?.24f:i==1?.34f:.48f)*progress;
                float rx=0, ry=0;
                float rz=i==0?-side*83*progress:i==1?side*450*progress:0;
                if(i==1)
                {
                    float v=Unit((t-life)/.18f);
                    y+=4*(.07f+.05f*contact)*v*(1-v);
                    x+=side*.13f*v;
                    ry=side*17*v; rz+=side*15*Sin(v*(float)Math.PI);
                }
                if(i==2)
                {
                    rx=(27+12*j)*Sin(19*t)*4*u*(1-u);
                    ry=side*(32+15*k)*progress;
                    rz+=24*Sin(13*t)*4*u*(1-u);
                }
                return new Pose(x,y,z,rx,ry,rz);
            }
            public Pose Furnishing(float shove,float age)
            {
                float j=Jitter(111), t=Math.Max(0,age), life=E(t*6);
                float u=Smooth(t/(.24f+.034f*j+(Shape==Style.Slough?.087f:0)));
                float spin=Sign(shove)*u*(22+11*j), rattle=Sin(t*(19+3*j))*life;
                return new Pose(shove*u+shove*.037f*rattle,0,0,0,
                    spin+shove*(19+11*j)*rattle,0);
            }
            public float Leaves(float age) => (1+Jitter(113)*.27f)*Sin(age*25)*E(age*5);
        }
        static uint Mix(uint x)
        {
            unchecked { x^=x>>16; x*=0x7feb352du; x^=x>>15; x*=0x846ca68bu; return x^(x>>16); }
        }
        static float Sign(float v)=>v<0?-1:1;
        static float Unit(float v)=>Math.Max(0,Math.Min(1,v));
        static float Smooth(float v) { float t=Unit(v); return t*t*(3-2*t); }
        static float E(float v)=>(float)Math.Exp(-v);
        static float Sin(float v)=>(float)Math.Sin(v);
    }
}

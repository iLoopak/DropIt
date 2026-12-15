using System;
using System.Collections.Generic;

namespace DropIt
{
    // One seeded training pickup. Geometry and the solver share these
    // coordinates; forecasting is only for placement, never for contacts.
    public readonly struct MassPickup
    {
        public const int WarmupSlabs=2;
        public const double Radius=.20, ViewY=-7.00, BottomPlane=ViewY-Fall.BodyHalfHeight;
        public const double Multiplier=1.30;
        public readonly double X;
        public readonly bool Enabled;
        internal readonly int UsefulSlab; // Test/placement metadata, never chosen automatically by play.
        MassPickup(double x,int slab){X=x;Enabled=true;UsefulSlab=slab;}
        // The paired native test may force a pickup over a bearing that
        // the fair placement filter deliberately avoids in the normal game.
        internal static MassPickup AtProofSocket(double x) => new MassPickup(x,-1);
        public bool LinesUp(double x)=>Enabled&&Math.Abs(x-X)<=Radius;
        public static double EffectiveResistance(double nominal)=>nominal/Multiplier;

        internal static MassPickup Choose(TowerStack tower)
        {
            if(tower.LowestAuthoredFloor<=WarmupSlabs)return default;
            // The profile is piecewise constant between fixture, seam and
            // bearing boundaries. Check the whole 40 cm window, not a pixel.
            var edges=new List<double>();
            for(int i=0;i<tower.FloorCount;i++)
            {
                var f=tower[i];
                if(f.Fixture!=FloorFixture.None)
                {
                    double width=f.Fixture==FloorFixture.Conference||f.Fixture==FloorFixture.Bistro?1.95:Fall.Edge;
                    edges.Add(f.FixtureX-width);edges.Add(f.FixtureX+width);
                }
                if(f.Supported){edges.Add(f.SupportX-.57);edges.Add(f.SupportX+.57);}
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                    if(f.HasWeakLane(lane))
                    {
                        edges.Add(TowerStack.LaneX(lane)-TowerStack.SeamHalfWidth);
                        edges.Add(TowerStack.LaneX(lane)+TowerStack.SeamHalfWidth);
                    }
            }
            edges.Sort();
            const int positions=55;
            uint h=unchecked((tower.Seed^0x965cba39u)*0x7feb352du);
            h^=h>>15;
            int first=(int)(h%positions),best=int.MaxValue;
            MassPickup pick=default;
            for(int i=0;i<positions;i++)
            {
                double x=-2.7+.10*((first+i)%positions);
                for(int armAt=WarmupSlabs;armAt<=WarmupSlabs+1;armAt++)
                {
                    if(armAt>=tower.LowestAuthoredFloor)continue;
                    double lo=x-Radius,hi=x+Radius;
                    int gain=Gain(tower,lo,armAt),end=Gain(tower,hi,armAt);
                    if(gain<=0||end<=0)continue;
                    int peak=Math.Max(gain,end);
                    double previous=lo;
                    bool usable=true;
                    foreach(double edge in edges)
                    {
                        if(edge<=lo||edge>=hi)continue;
                        int left=Gain(tower,(previous+edge)*.5,armAt),right=Gain(tower,edge,armAt);
                        if(left==0||right==0){usable=false;break;}
                        peak=Math.Max(peak,Math.Max(left,right));previous=edge;
                    }
                    int tail=Gain(tower,(previous+hi)*.5,armAt);
                    if(!usable||tail==0)continue;
                    // Prefer a small gain to a shortcut all the way down.
                    int value=Math.Max(peak,tail)*4+(armAt-WarmupSlabs);
                    if(value>=best)continue;
                    best=value;pick=new MassPickup(x,armAt);
                }
            }
            return pick;
        }
        static int Gain(TowerStack tower,double x,int armAt)
        {
            if(Math.Abs(x)>Fall.AimLimit)return 0;
            return Math.Max(0,Forecast(tower,x,armAt)-tower.PredictStopFloor(x));
        }

        // Separate simulation-time-free check which starts from the same capped
        // energy budget, solely to place a pickup in interesting authored lanes.
        internal static int Forecast(TowerStack tower,double x,int armAt)
        {
            double e=0,from=Fall.Start;
            for(int i=0;i<tower.FloorCount;i++)
            {
                var f=tower[i];
                double y=-Fall.Spacing*i;
                if(f.TouchesFixture(x))
                {
                    double surface=y+Fall.Desk;
                    e=Math.Min(.5*Fall.Limit*Fall.Limit,e+Fall.G*(from-surface));
                    if(e+1e-8<f.FixtureResistance)return i;
                    e=Math.Max(0,e-f.FixtureResistance);from=surface;
                }
                e=Math.Min(.5*Fall.Limit*Fall.Limit,e+Fall.G*(from-y));
                double r=f.Resistance(x);
                if(i==armAt&&i>=WarmupSlabs&&i<tower.LowestAuthoredFloor)r=EffectiveResistance(r);
                if(e+1e-8<r)return i;
                e=Math.Max(0,e-r);from=y;
            }
            return tower.LowestAuthoredFloor;
        }
    }
}

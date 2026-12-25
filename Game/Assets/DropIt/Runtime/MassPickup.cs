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
        public readonly double X, HalfWidth;
        public readonly bool Enabled;
        public readonly int Storey;
        readonly double rise;
        public double WorldY=>Fall.SlabY(Storey)+5+rise;
        public double SweepY=>WorldY-Fall.BodyHalfHeight;
        internal readonly int UsefulSlab; // Test/placement metadata, never chosen automatically by play.
        MassPickup(double x,int slab,int storey=WarmupSlabs,double halfWidth=Radius,double offset=0)
        {X=x;Enabled=true;UsefulSlab=slab;Storey=storey;HalfWidth=halfWidth;rise=offset;}
        // The paired native test may force a pickup over a bearing that
        // the fair placement filter deliberately avoids in the normal game.
        internal static MassPickup AtProofSocket(double x) => new MassPickup(x,-1);
        internal static MassPickup ForRazShortPractice()=>new MassPickup(0,1,1);
        public bool LinesUp(double x)=>Enabled&&Math.Abs(x-X)<=HalfWidth;
        public static double EffectiveResistance(double nominal)=>nominal/Multiplier;

        internal static MassPickup Choose(TowerStack tower)
        {
            if(tower.LowestAuthoredFloor<=WarmupSlabs)return default;
            var edges=Boundaries(tower);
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
        internal static SupportSockets ChooseMixed(TowerStack tower)
        {
            // Variation is scoped only to the 24-floor recipe. No solver
            // changes, no rerolling the building to accommodate a token.
            if(tower.Recipe!=TowerRecipe.MixedResidential||tower.FloorCount!=24)
                return new SupportSockets(Choose(tower),default);
            var edges=Boundaries(tower);
            uint salt=SupportSockets.Salt(tower.Seed);
            MassPickup first=default, second=default;
            bool extra=salt%5u<2u;
            int gate=0;
            for(int i=WarmupSlabs;i<tower.LowestAuthoredFloor;i++)
            {
                if(tower[i].Material!=FloorMaterial.Braced)continue;
                gate++;
                if(gate==1)
                {
                    first=AtGate(tower,i,salt,edges,default);
                    // First gate is the opportunity the starter grammar guarantees.
                    // Without a real result there is no misleading pickup.
                    if(!first.Enabled||!extra)break;
                }
                else if(gate<=3)
                {
                    second=AtGate(tower,i,salt^unchecked((uint)i*0x85ebca6bu),edges,first);
                    if(second.Enabled)break;
                }
                else break; // intentionally no express giveaway into the catch
            }
            return new SupportSockets(first,second);
        }

        internal const int CampaignLastGate=32, CampaignMaxGain=17;
        internal const double CampaignWideHalfWidth=.24, CampaignMinHalfWidth=.13;
        internal static bool CampaignGeometry(TowerStack tower)
            =>tower?.Recipe==TowerRecipe.CampaignSlice&&tower.Campaign?.DetachedCore==true&&
              tower.Campaign.FirstBraced==WarmupSlabs&&tower.Campaign.IsUpper(CampaignLastGate+CampaignMaxGain);
        internal static MassPickup ChooseCampaign(TowerStack tower)
        {
            if(!CampaignGeometry(tower))return default;
            var bounds=Boundaries(tower,CampaignLastGate+CampaignMaxGain+1,actualShift:true);
            // Use existing bearings, no geometry change/reroll. Offer only a
            // line that really stops at this gate without E in the whole slot
            // and cannot bypass more than the next local stretch if charged.
            for(int gate=WarmupSlabs;gate<=CampaignLastGate;gate++)
            {
                if(tower[gate].Material!=FloorMaterial.Braced)continue;
                int cap=gate+CampaignMaxGain+1;
                // The first authored gate gets the familiar 48 cm slot only.
                // A later seam edge can be narrower, never below 26 cm.
                var wide=TryCampaignGate(tower,gate,cap,CampaignWideHalfWidth,bounds);
                if(wide.Enabled)return wide;
                if(gate>WarmupSlabs)
                {
                    var small=TryCampaignGate(tower,gate,cap,CampaignMinHalfWidth,bounds);
                    if(small.Enabled)return small;
                }
            }
            return default;
        }

        // Paid bench: only a solid hit actually witnessed on this very tower.
        // No new geometry, no terminal target, no route into the Core for free.
        // Stay near the recorded aim and verify the whole narrow pickup window.
        internal static MassPickup AtRecordedBrace(TowerStack tower,int rank,double aim)
        {
            if(!CampaignGeometry(tower)||rank<WarmupSlabs||rank>=tower.Campaign.CoreCeiling||
                tower[rank].Material!=FloorMaterial.Braced||!double.IsFinite(aim))return default;
            int cap=Math.Min(rank+40,tower.Campaign.CoreCeiling);
            if(cap<=rank+1)return default;
            var bounds=Boundaries(tower,cap+1,actualShift:true);
            bool useful(double at)
            {
                if(Forecast(tower,at,-1,rank+1)!=rank)return false;
                int next=Forecast(tower,at,rank,cap);return next>rank&&next<cap;
            }
            const double half=.10;
            for(int i=0;i<=24;i++)
            {
                double x=aim+(i%2==0?1:-1)*((i+1)/2)*.10,lo=x-half,hi=x+half;
                if(lo< -Fall.AimLimit||hi>Fall.AimLimit||!useful(x)||!useful(lo)||!useful(hi))continue;
                double before=lo;bool ok=true;
                foreach(double p in bounds)
                {
                    if(p<=before)continue;if(p>=hi)break;
                    if(!useful((before+p)*.5)||!useful(p)){ok=false;break;}before=p;
                }
                if(ok&&useful((before+hi)*.5))return new MassPickup(x,rank,rank,half,tower.SurfaceY(rank,x)-Fall.SlabY(rank));
            }
            return default;
        }

        static MassPickup TryCampaignGate(TowerStack tower,int gate,int cap,double half,List<double> bounds)
        {
            int bestMax=int.MaxValue, bestMin=0;
            const int slots=115;
            int from=(int)((SupportSockets.Salt(tower.Seed)^unchecked((uint)gate*0x85ebca6bu))%slots);
            MassPickup winner=default;
            for(int i=0;i<slots;i++)
            {
                double x=-2.85+.05*((i+from)%slots);
                double lo=x-half,hi=x+half,previous=lo;
                if(lo< -Fall.AimLimit||hi>Fall.AimLimit)continue;
                int smallest=int.MaxValue,largest=0;
                bool Helps(double at)
                {
                    if(Forecast(tower,at,-1,gate+1)!=gate)return false;
                    int stop=Forecast(tower,at,gate,cap);
                    if(stop<=gate||stop>=cap)return false;
                    int gain=stop-gate;
                    smallest=Math.Min(smallest,gain);largest=Math.Max(largest,gain);
                    return true;
                }
                if(!Helps(lo)||!Helps(hi))continue;
                bool useful=true;
                foreach(double edge in bounds)
                {
                    if(edge<=lo||edge>=hi)continue;
                    if(!Helps((previous+edge)*.5)||!Helps(edge)){useful=false;break;}
                    previous=edge;
                }
                if(!useful||!Helps((previous+hi)*.5)||largest>bestMax||largest==bestMax&&smallest<=bestMin)continue;
                bestMax=largest;bestMin=smallest;
                winner=new MassPickup(x,gate,gate,half);
            }
            return winner;
        }

        static MassPickup AtGate(TowerStack tower,int storey,uint entropy,List<double> edges,MassPickup other)
        {
            const int candidates=55;
            const double reach=.26;
            int from=(int)(entropy%candidates);
            MassPickup best=default;
            int smallest=int.MaxValue;
            for(int i=0;i<candidates;i++)
            {
                double x=-2.7+.10*((from+i)%candidates);
                if(other.Enabled&&Math.Abs(x-other.X)<reach+other.HalfWidth+.10)continue;
                double left=x-reach,right=x+reach;
                if(left< -Fall.AimLimit||right>Fall.AimLimit)continue;
                int peak=0;
                bool Helps(double at)
                {
                    // Without the item, this exact line must hit this slab.
                    // With it, it must earn actual later depth, not the catch.
                    if(tower.PredictStopFloor(at)!=storey)return false;
                    int stop=Forecast(tower,at,storey);
                    int gain=stop-storey;
                    peak=Math.Max(peak,gain);
                    return gain>0&&gain<=8&&stop<tower.LowestAuthoredFloor;
                }
                if(!Helps(left)||!Helps(right))continue;
                double previous=left;
                bool useful=true;
                foreach(double p in edges)
                {
                    if(p<=left||p>=right)continue;
                    if(!Helps((previous+p)*.5)||!Helps(p)){useful=false;break;}
                    previous=p;
                }
                if(!useful||!Helps((previous+right)*.5)||peak>=smallest)continue;
                smallest=peak;
                best=new MassPickup(x,storey,storey,reach);
            }
            return best;
        }

        internal static List<double> Boundaries(TowerStack tower,int until=int.MaxValue,bool actualShift=false)
        {
            // The profile is piecewise constant between fixture, seam and
            // bearing boundaries. Check the whole 40 cm window, not a pixel.
            var edges=new List<double>();
            for(int i=0;i<Math.Min(tower.FloorCount,until);i++)
            {
                var f=tower[i];
                if(f.Fixture!=FloorFixture.None)
                {
                    double width=f.FixtureReach;
                    edges.Add(f.FixtureX-width);edges.Add(f.FixtureX+width);
                }
                if(f.Supported){edges.Add(f.SupportX-.57);edges.Add(f.SupportX+.57);}
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                    if(f.HasWeakLane(lane))
                    {
                        double x=actualShift?f.WeakX(lane):TowerStack.LaneX(lane);
                        edges.Add(x-TowerStack.SeamHalfWidth);edges.Add(x+TowerStack.SeamHalfWidth);
                    }
            }
            edges.Sort();
            return edges;
        }

        static int Gain(TowerStack tower,double x,int armAt)
        {
            if(Math.Abs(x)>Fall.AimLimit)return 0;
            return Math.Max(0,Forecast(tower,x,armAt)-tower.PredictStopFloor(x));
        }

        // Separate simulation-time-free check which starts from the same capped
        // energy budget, solely to place a pickup in interesting authored lanes.
        internal static int Forecast(TowerStack tower,double x,int armAt,int stopBefore=int.MaxValue)
        {
            double e=0,from=Fall.Start;
            int until=Math.Min(tower.FloorCount,stopBefore);
            for(int i=0;i<until;i++)
            {
                var f=tower[i];
                double y=tower.SurfaceY(i,x);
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
            return Math.Min(until,tower.LowestAuthoredFloor);
        }
    }

    // Battery is never a Ráz with a different mesh. A future limited active
    // must advertise a refillable stock. This lane does not have that consumer.
    [Flags] internal enum SupportEffects { None=0, OneSlabFracture=1, RefillActiveStock=2 }
    internal enum SupportKind { Counterweight, ActiveBattery }
    internal static class SupportCatalog
    {
        public const int Revision=1;
        public const SupportEffects Implemented=SupportEffects.OneSlabFracture;
        public static SupportEffects Effect(SupportKind kind)=>kind switch
        {
            SupportKind.Counterweight=>SupportEffects.OneSlabFracture,
            SupportKind.ActiveBattery=>SupportEffects.RefillActiveStock,
            _=>SupportEffects.None
        };
        public static bool CanBind(SupportKind kind,SupportEffects supported)
        {
            var effect=Effect(kind);
            return effect!=SupportEffects.None&&(supported&effect)==effect;
        }
    }

    internal readonly struct SupportSockets
    {
        public readonly MassPickup First, Second;
        public int Count=>First.Enabled?(Second.Enabled?2:1):0;
        internal SupportSockets(MassPickup first,MassPickup second)
        { First=first;Second=second; }
        public MassPickup At(int index)=>index==0?First:index==1?Second:default;
        internal static uint Salt(uint seed)
        {
            uint x=seed^0xcf86e545u;
            x=unchecked((x^(x>>16))*0x7feb352du);
            x=unchecked((x^(x>>15))*0x846ca68bu);
            return x^(x>>16);
        }
    }

}

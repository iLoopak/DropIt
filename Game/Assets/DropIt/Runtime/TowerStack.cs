using System;
using System.Collections.Generic;

namespace DropIt
{
    // Recipe families describe authored usage, independently of slab material
    // and future transitions. A family without its real core assets cannot run.
    // Stable content IDs. These are phases, not floor numbers or price tiers.
    public enum CampaignPhase { Tower, Ground, Garage, Archive, Plant, Shallow, Cavern, Deep, Mantle, Core }

    /// <summary>The authored core is a solid ellipsoid. It is not the final horizontal slab.</summary>
    public static class CampaignCoreShape
    {
        public const double RadiusX=4.60,RadiusY=1.65,RadiusZ=1.85,CentreY=.38,WasherHalfWidth=1;
        internal const double CapResistance=16,CapHold=.18;
        public static double Surface(double washerX)
        {
            // Straight falling box footprint covers Z=0. Its first vertical
            // contact is the highest point of the curved target under that
            // footprint, not its centre and not a trigger at a set depth.
            double closest=Math.Max(0,Math.Abs(washerX)-WasherHalfWidth);
            return CentreY+PointY(closest,0);
        }
        public static double PointY(double x,double z)=>RadiusY*Math.Sqrt(Math.Max(0,
            1-x*x/(RadiusX*RadiusX)-z*z/(RadiusZ*RadiusZ)));
    }

    internal sealed class CampaignPlan
    {
        internal readonly struct Band
        {
            public readonly CampaignPhase Phase;
            public readonly int First, Last;
            public Band(CampaignPhase phase,int first,int last){Phase=phase;First=first;Last=last;}
        }
        internal readonly struct Backdrop
        {
            public readonly CampaignPhase Active,Next;
            public readonly float Blend;
            public Backdrop(CampaignPhase active,CampaignPhase next,float blend){Active=active;Next=next;Blend=blend;}
        }
        readonly Band[] bands;
        readonly CampaignPhase[] byRank;
        public int Count=>byRank.Length;
        public int Ground=>bands[(int)CampaignPhase.Ground].First;
        public int Core=>bands[(int)CampaignPhase.Core].Last;
        public int FirstBraced {get;}
        public bool DetachedCore {get;}
        public int CoreCeiling=>DetachedCore?Core-1:-1;
        public int PreCore=>DetachedCore?CoreCeiling:bands[(int)CampaignPhase.Mantle].Last;
        public bool IsCoreTarget(int rank)=>DetachedCore&&rank==Core;
        public double SurfaceY(int rank,double x)=>Fall.SlabY(rank)+(IsCoreTarget(rank)?CampaignCoreShape.Surface(x):0);
        public Band At(CampaignPhase phase)=>bands[(int)phase];
        public CampaignPhase PhaseAt(int rank)=>byRank[Math.Max(0,Math.Min(Count-1,rank))];
        public bool IsUpper(int rank)=>rank<Ground;
        public bool Preview(int rank,TowerStack tower)
        {
            if(rank<2||rank==Ground||rank==Core||rank==FirstBraced||
                rank==At(CampaignPhase.Garage).First||rank==At(CampaignPhase.Cavern).First)return true;
            if(Count<64)return tower[rank].Material==FloorMaterial.Braced;
            return rank==At(CampaignPhase.Plant).Last||rank==At(CampaignPhase.Deep).Last||
                rank==At(CampaignPhase.Mantle).First||rank==At(CampaignPhase.Archive).First||
                rank==At(CampaignPhase.Shallow).First;
        }
        internal CampaignPlan(int[] bandLengths,int firstBraced,bool detachedCore=false)
        {
            if(bandLengths==null||bandLengths.Length!=(int)CampaignPhase.Core+1||
                bandLengths[(int)CampaignPhase.Ground]!=1||bandLengths[(int)CampaignPhase.Core]!=(detachedCore?2:1)||
                firstBraced<2||firstBraced>=bandLengths[(int)CampaignPhase.Tower])
                throw new ArgumentException("A real ground and termination are required in the journey.");
            int total=0;
            bands=new Band[bandLengths.Length];
            for(int i=0;i<bands.Length;i++)
            {
                if(bandLengths[i]<1||bandLengths[i]>4096)throw new ArgumentOutOfRangeException(nameof(bandLengths));
                bands[i]=new Band((CampaignPhase)i,total,total+bandLengths[i]-1);
                total+=bandLengths[i];
            }
            byRank=new CampaignPhase[total];
            foreach(var b in bands)for(int i=b.First;i<=b.Last;i++)byRank[i]=b.Phase;
            FirstBraced=firstBraced;DetachedCore=detachedCore;
        }
        // Physical grade is exactly the Ground slab, not the last upper
        // prototype floor nor a fraction of asset count. Blend high/low
        // only within a bounded local transition about true band edges.
        public Backdrop Sample(double physicalFocusY)
        {
            if(!double.IsFinite(physicalFocusY))return new(CampaignPhase.Tower,CampaignPhase.Tower,0);
            const double halfBlend=1.30;
            for(int i=1;i<bands.Length;i++)
            {
                double edge=Fall.SlabY(bands[i].First)+Fall.Spacing;
                if(physicalFocusY>edge+halfBlend)
                    return new(bands[i-1].Phase,bands[i-1].Phase,0);
                if(physicalFocusY>=edge-halfBlend)
                {
                    float t=(float)((edge+halfBlend-physicalFocusY)/(2*halfBlend));
                    return new(bands[i-1].Phase,bands[i].Phase,t*t*(3-2*t));
                }
            }
            return new(CampaignPhase.Core,CampaignPhase.Core,0);
        }
        public static string Label(CampaignPhase phase)=>phase switch
        {
            CampaignPhase.Tower=>"Věž",
            CampaignPhase.Ground=>"Přízemí",
            CampaignPhase.Garage=>"Garáže",
            CampaignPhase.Archive=>"Archiv",
            CampaignPhase.Plant=>"Technika",
            CampaignPhase.Shallow=>"Kořeny",
            CampaignPhase.Cavern=>"Jeskyně",
            CampaignPhase.Deep=>"Hlubiny",
            CampaignPhase.Mantle=>"Plášť",
            _=>"Jádro"
        };
    }

    public enum TowerRecipe { OfficeLed, HotelLed, MixedResidential, CampaignSlice, FirstMilestoneTrial, UpperRoutesTrial, CampaignRelay }
    public enum RoomShell { Executive, ExecutiveKit, Office, Workbench, Dispatch, Meeting, CopyRoom, HotelRoom, HotelTwin, Bistro, Breakfast, Apartment }
    public enum FloorRole { Leadership, Meeting, Workplace, Service, Lounge, Guest, Dining, Arrival, Residential }
    public enum FloorMaterial { Plaster, Braced, Terminal }
    public enum FloorSection { None, Business, Hospitality, Homes, Events, Service, Catch }
    public enum FloorFixture { None, Desk, ExecutiveDesk, Conference, Bistro, RootShelf }

    public readonly struct FloorModule
    {
        public readonly RoomShell Shell;
        public readonly FloorRole Role;
        public readonly FloorMaterial Material;
        public readonly FloorFixture Fixture;
        public readonly FloorSection Section;
        // zero is the default imported arrangement. Variants are validated by the content pack.
        public readonly byte Style;
        public readonly double FixtureX, FixtureResistance, Strong, Weak;
        public readonly double WeakShift;
        // Actual elevation of the bed relative to its nominal survey rank (steps of 25 cm).
        internal readonly sbyte LiftQuarters;
        internal double BedY(int rank)=>Fall.SlabY(rank)+LiftQuarters*.25;
        internal FloorModule Raised(sbyte quarters)=>new(Shell,Role,Material,Fixture,FixtureX,FixtureResistance,
            Strong,Weak,WeakMask,SupportLane,Section,Style,WeakShift,quarters);
        public readonly int SupportLane;
        public double SupportX=>Supported?TowerStack.LaneX(SupportLane):0;
        public readonly int WeakMask;
        public bool Supported=>SupportLane>=0;
        internal FloorModule(RoomShell shell,FloorRole role,FloorMaterial material,FloorFixture fixture,
            double fixtureX,double fixtureResistance,double strong,double weak,int weakMask,int supportLane,
            FloorSection section=FloorSection.None,byte style=0,double weakShift=0,sbyte liftQuarters=0)
        {
            Shell=shell;Role=role;Material=material;Fixture=fixture;
            Section=section;Style=style;
            FixtureX=fixtureX;FixtureResistance=fixtureResistance;Strong=strong;Weak=weak;WeakShift=weakShift;
            WeakMask=weakMask;SupportLane=supportLane;LiftQuarters=liftQuarters;
        }
        public bool HasWeakLane(int lane)=>(WeakMask&(1<<lane))!=0;
        public double WeakX(int lane)=>TowerStack.LaneX(lane)+WeakShift;
        public bool AtSeam(double x)
        {
            for(int i=0;i<TowerStack.Lanes;i++)
                if(HasWeakLane(i)&&Math.Abs(x-WeakX(i))<=TowerStack.SeamHalfWidth)return true;
            return false;
        }
        public bool AtSupport(double x)=>Supported&&Math.Abs(x-SupportX)<=.57;
        public double Resistance(double x)=>AtSeam(x)?Weak:Strong+(AtSupport(x)?12:0);
        // The root shelf's contact lip is flat across this full half-width at Fall.Desk.
        // Match the footprint already used by the washer on the curved core.
        internal const double RootHalfWidth=.75;
        public double FixtureReach=>Fixture switch
        {
            FloorFixture.RootShelf=>RootHalfWidth+CampaignCoreShape.WasherHalfWidth,
            FloorFixture.Conference or FloorFixture.Bistro=>1.95,
            _=>Fall.Edge
        };
        public bool TouchesFixture(double x)=>Fixture!=FloorFixture.None&&Math.Abs(x-FixtureX)<FixtureReach;
    }

    public readonly struct FloorDressing
    {
        public readonly int SlotA, SlotB;
        internal FloorDressing(int a,int b){SlotA=a;SlotB=b;}
        public double OffsetA=>(SlotA-2)*.34;
        public double OffsetB=>(SlotB-2)*.27;
    }

    // The test rail announces two starting lanes rather than showing a
    // hidden oracle winning path. These are geometry/socket inputs, not rewards.
    internal readonly struct ForkLessonPlan
    {
        public readonly int Gate,SafeStop,TimedStop,Direction;
        public readonly double SafeX,RiskyX;
        public readonly bool IsShort;
        public bool Enabled=>IsShort||Gate>=2;
        public int WarmupSlabs=>IsShort?1:2;
        public double WorldY=>Fall.SlabY(Gate)+5;
        public double SweepY=>WorldY-Fall.BodyHalfHeight;
        public const double Reach=.15;
        internal ForkLessonPlan(int gate,int direction,double safe,double risky)
        {
            Gate=gate;SafeStop=gate+2;TimedStop=gate+4;
            Direction=direction;SafeX=safe;RiskyX=risky;IsShort=false;
        }
        ForkLessonPlan(int direction,double safe,double risky)
        {
            Gate=1;SafeStop=TimedStop=2;
            Direction=direction;SafeX=safe;RiskyX=risky;IsShort=true;
        }
        internal static ForkLessonPlan ThreeFloors(int direction,double safe,double risky)=>new(direction,safe,risky);
        public double Pick(double x)=>Math.Abs(SafeX-x)<=Math.Abs(RiskyX-x)?SafeX:RiskyX;
        public bool InSocket(double x)=>Enabled&&Math.Abs(x-RiskyX)<=Reach;
    }

    public sealed partial class TowerStack
    {
        public const int Lanes=5;
        public const double SeamHalfWidth=.43;
        public static double LaneX(int lane)=>(lane-2)*1.20;
        public static ulong ShellBit(RoomShell id)=>1UL<<(int)id;
        public static bool Has(ulong mask,RoomShell id)=>(mask&ShellBit(id))!=0;
        // Legacy short-recipe catalogue, including the optional HotelTwin.
        // Mixed24 checks the apartment binding separately and keeps these IDs.
        public const ulong AllShells=(1UL<<11)-1;
        public static bool HasHotel(ulong mask)=>Has(mask,RoomShell.HotelRoom)&&Has(mask,RoomShell.Bistro);

        readonly FloorModule[] floors;
        MassPickup? oldPickup, campaignRaz;
        internal MassPickup CampaignRaz=>campaignRaz??=MassPickup.ChooseCampaign(this);
        SupportSockets? support;
        internal SupportSockets LegacySupport => new SupportSockets(oldPickup??=MassPickup.Choose(this),default);
        internal SupportSockets Support => Recipe==TowerRecipe.MixedResidential
            ?support??=MassPickup.ChooseMixed(this):LegacySupport;
        public MassPickup Pickup=>Support.First;
        public readonly uint Seed;
        public readonly TowerRecipe Recipe;
        public readonly ulong Fingerprint, SequenceKey, RouteKey;
        public readonly double CertifiedX;
        internal readonly ForkLessonPlan Fork;
        internal readonly CampaignPlan Campaign;
        internal readonly bool IsRazShortPractice, IsServiceShortPractice, HasUnevenBeds;
        public int FloorCount=>floors.Length;
        public int LowestAuthoredFloor=>floors.Length-1;
        public FloorModule this[int index]=>floors[index];

        struct Pick
        {
            uint state;
            public Pick(uint seed) { state=seed^0x7f4a7c15u; }
            public uint Next()
            {
                uint x=unchecked(state+=0x9E3779B9u);
                x=unchecked((x^(x>>16))*0x21f0aaadu);
                x=unchecked((x^(x>>15))*0x735a2d97u);
                return x^(x>>15);
            }
            public int OneOf(int count)=>(int)(Next()%(uint)count);
        }
        readonly struct Slot
        {
            public readonly RoomShell Shell;
            public readonly FloorRole Role;
            public readonly FloorFixture Fixture;
            public readonly int Gate;
            public Slot(RoomShell shell,FloorRole role,FloorFixture fixture=FloorFixture.None,int gate=0)
            {Shell=shell;Role=role;Fixture=fixture;Gate=gate;}
        }
        static RoomShell Prefer(ulong available,RoomShell first,RoomShell reserve)
            => Has(available,first)?first:reserve;

        public static TowerStack FromSeed(uint seed,ulong available=AllShells)
        {
            var rng=new Pick(seed);
            bool hotel=(seed&1)!=0&&HasHotel(available);
            var recipe=hotel?TowerRecipe.HotelLed:TowerRecipe.OfficeLed;
            var leadership=Prefer(available,rng.OneOf(2)==0?RoomShell.Executive:RoomShell.ExecutiveKit,RoomShell.Executive);
            var meeting=Prefer(available,RoomShell.Meeting,RoomShell.Office);
            var workA=Prefer(available,RoomShell.Workbench,RoomShell.Office);
            var workB=Prefer(available,RoomShell.Dispatch,RoomShell.Office);
            if(rng.OneOf(2)==0){var swap=workA;workA=workB;workB=swap;}
            var service=Prefer(available,RoomShell.CopyRoom,RoomShell.Office);
            var slots=new List<Slot>();
            if(hotel)
            {
                // Hospitality: furnished lounge, a guest block, meeting/event
                // space, then dining and reception. Never a shuffled office.
                slots.Add(new Slot(leadership,FloorRole.Lounge,FloorFixture.ExecutiveDesk));
                slots.Add(new Slot(RoomShell.HotelRoom,FloorRole.Guest));
                if(Has(available,RoomShell.HotelTwin))slots.Add(new Slot(RoomShell.HotelTwin,FloorRole.Guest));
                slots.Add(new Slot(meeting,FloorRole.Meeting,FloorFixture.Conference,1));
                slots.Add(new Slot(Prefer(available,rng.OneOf(3)==0?RoomShell.Breakfast:RoomShell.Bistro,RoomShell.Bistro),
                    FloorRole.Dining,FloorFixture.Bistro,2));
                slots.Add(new Slot(service,FloorRole.Service)); // hotel operations below the restaurant
                slots.Add(new Slot(meeting,FloorRole.Arrival));
            }
            else
            {
                // Offices: leadership and collaboration lead into the two
                // different working bays, then support and the arrival floor.
                slots.Add(new Slot(leadership,FloorRole.Leadership,FloorFixture.ExecutiveDesk));
                slots.Add(new Slot(meeting,FloorRole.Meeting,FloorFixture.Conference));
                slots.Add(new Slot(workA,FloorRole.Workplace,FloorFixture.Desk,1));
                slots.Add(new Slot(workB,FloorRole.Workplace,FloorFixture.None,2));
                slots.Add(new Slot(service,FloorRole.Service,rng.OneOf(2)==0?FloorFixture.Conference:FloorFixture.None));
                slots.Add(new Slot(meeting,FloorRole.Arrival));
            }

            // Protect one alignment through both structural gates. A different
            // lane clears only the first gate, so retrying the same seed offers
            // at least three outcomes without lateral steering or hidden locks.
            int through=rng.OneOf(Lanes);
            int halfway=(through+1+rng.OneOf(Lanes-1))%Lanes;
            int alternateChoice=rng.OneOf(Lanes-2),alternate=0;
            for(int i=0;i<Lanes;i++)
            {
                if(i==through||i==halfway)continue;
                if(alternateChoice--==0){alternate=i;break;}
            }
            var floors=new FloorModule[slots.Count];
            int gateSeen=0;
            for(int i=0;i<slots.Count;i++)
            {
                var slot=slots[i];
                bool terminal=i==slots.Count-1;
                if(slot.Gate==2)gateSeen=2;
                int mask=slot.Gate==1?(1<<through)|(1<<halfway):
                    slot.Gate==2?(1<<through)|(1<<alternate):
                    terminal||i<2?0:1<<rng.OneOf(Lanes);
                int support=-1;
                if(!terminal&&i>=2)
                {
                    int start=rng.OneOf(Lanes);
                    for(int j=0;j<Lanes;j++)
                    {
                        int n=(start+j)%Lanes;
                        if(n==through||(n==halfway&&gateSeen<2)||(mask&(1<<n))!=0)continue;
                        support=n;break;
                    }
                }
                var material=terminal?FloorMaterial.Terminal:slot.Gate!=0?FloorMaterial.Braced:FloorMaterial.Plaster;
                double r=terminal?38:slot.Gate!=0?33+rng.OneOf(3):12+rng.OneOf(3);
                double w=Math.Min(r-1,10+rng.OneOf(5));
                double x=(rng.OneOf(3)-1)*(i==0?.52:1.2);
                // No support on the lowest stop slab; the outer silhouette is
                // solid in normal and DEV. Furniture costs are small but real.
                double cost=slot.Fixture==FloorFixture.None?0:2+.5*rng.OneOf(4);
                floors[i]=new FloorModule(slot.Shell,slot.Role,material,slot.Fixture,x,cost,r,w,mask,
                    support);
            }
            var stack=new TowerStack(seed,recipe,floors,LaneX(through));
            stack.Validate();
            return stack;
        }

        internal static TowerStack ComposeForDryRun(uint seed,TowerRecipe recipe,FloorModule[] floors,double certifiedX)
            => Compose(seed,recipe,floors,certifiedX);
        internal static TowerStack Compose(uint seed,TowerRecipe recipe,FloorModule[] floors,double certifiedX,
            ForkLessonPlan fork=default,CampaignPlan campaign=null)
        {
            if(recipe==TowerRecipe.CampaignRelay||(recipe==TowerRecipe.CampaignSlice)!=(campaign!=null)||
               (campaign!=null&&(campaign.Count!=floors.Length||fork.Enabled)))
                throw new ArgumentException("Campaign phase manifest and physical storeys do not agree.");
            var tower=new TowerStack(seed,recipe,(FloorModule[])floors.Clone(),certifiedX,fork,campaign);
            tower.Validate();
            return tower;
        }
        // A private physical stage with two non-overlapping static seams.
        // Ordinary recipe validation (including its straight line) is unchanged.
        internal const int MilestoneDecks=10,MilestoneEntry=2,MilestoneTransition=5,MilestoneReceiving=7;
        internal static TowerStack ComposeFirstMilestone(uint seed, FloorModule[] floors,double approach)
        {
            static bool RealBrace(FloorModule f)=>f.Material==FloorMaterial.Braced&&
                f.Strong>.5*Fall.Limit*Fall.Limit&&f.WeakMask!=0&&f.Weak<.5*Fall.Limit*Fall.Limit;
            if(floors.Length!=MilestoneDecks||
                floors[0].Material!=FloorMaterial.Plaster||floors[1].Material!=FloorMaterial.Plaster||
                !RealBrace(floors[MilestoneEntry])||!RealBrace(floors[MilestoneTransition])||
                !RealBrace(floors[MilestoneReceiving])||floors[floors.Length-1].Material!=FloorMaterial.Terminal)
                throw new ArgumentException("Only a real isolated milestone deck may use this constructor.");
            var t=new TowerStack(seed,TowerRecipe.FirstMilestoneTrial,(FloorModule[])floors.Clone(),approach);
            if(t.PredictStopFloor(approach)!=MilestoneTransition||
                t.PredictStopFloor(approach+Math.Sign(-approach)*Fall.SideTravel)!=MilestoneEntry)
                throw new InvalidOperationException("No meaningful staged choice.");
            return t;
        }
        // A fenced authored course with the original physical tail. Its unique
        // recipe is not a campaign receipt even though it has real phase data.
        internal const int UpperRouteSplit=8,UpperRouteMerge=12,UpperRouteReceiving=14;
        internal static TowerStack ComposeUpperRoutes(TowerStack stock,FloorModule[] floors,double approach)
        {
            var phase=stock?.Campaign;
            if(stock?.Recipe!=TowerRecipe.CampaignSlice||phase?.DetachedCore!=true||
                floors==null||floors.Length!=CampaignFull.FloorCount||phase.Count!=floors.Length||
                !phase.IsUpper(UpperRouteReceiving)||
                floors[UpperRouteSplit].Material!=FloorMaterial.Braced||
                floors[UpperRouteMerge].Material!=FloorMaterial.Braced||
                floors[UpperRouteReceiving].Material!=FloorMaterial.Braced||
                floors[UpperRouteReceiving].Strong<=.5*Fall.Limit*Fall.Limit||
                !floors[phase.Core].Equals(stock[phase.Core]))
                throw new ArgumentException("Upper route preview must be an isolated physical course.");
            return new TowerStack(stock.Seed,TowerRecipe.UpperRoutesTrial,(FloorModule[])floors.Clone(),approach,campaign:phase);
        }
        // A sandbox-only interstitial with its own narrow invariant, not
        // a relaxed normal recipe or a truncated campaign save.
        internal static TowerStack ComposePractice(uint seed,FloorModule[] floors,double certifiedX,ForkLessonPlan fork)
        {
            if(floors.Length!=3||!fork.IsShort||floors[0].Material!=FloorMaterial.Plaster||
                floors[0].Fixture!=FloorFixture.None||floors[1].Material!=FloorMaterial.Braced||
                floors[1].Fixture!=FloorFixture.None||floors[2].Material!=FloorMaterial.Terminal||
                floors[2].Strong<=.5*Fall.Limit*Fall.Limit||floors[2].WeakMask!=0||
                floors[2].FixtureResistance<=.5*Fall.Limit*Fall.Limit||!floors[2].TouchesFixture(fork.SafeX)||
                floors[2].TouchesFixture(fork.RiskyX+fork.Direction*Fall.SideTravel))
                throw new InvalidOperationException("Bad isolated three-floor practice.");
            var t=new TowerStack(seed,TowerRecipe.MixedResidential,(FloorModule[])floors.Clone(),certifiedX,fork);
            if(t.PredictStopFloor(certifiedX-.14)!=2||t.PredictStopFloor(certifiedX+.14)!=2||
                t.PredictStopFloor(fork.SafeX)!=2||t.PredictStopFloor(fork.RiskyX)!=1||
                t.PredictStopFloor(fork.RiskyX+fork.Direction*Fall.SideTravel)!=2)
                throw new InvalidOperationException("No distinct physical paths in the practice.");
            return t;
        }
        // A separate three-slab course mechanically never part of a live deck.
        internal static TowerStack ComposeRazShortPractice()
        {
            var floors=new[] {
                new FloorModule(RoomShell.Dispatch, FloorRole.Service, FloorMaterial.Plaster,
                    FloorFixture.None,0,0,10,9,0,-1),
                new FloorModule(RoomShell.Workbench, FloorRole.Workplace, FloorMaterial.Braced,
                    FloorFixture.None,0,0,33,20,1<<3,-1),
                new FloorModule(RoomShell.Meeting, FloorRole.Arrival, FloorMaterial.Terminal,
                    FloorFixture.None,0,0,48,48,0,-1)
            };
            const double clearSeam=1.2;
            var t=new TowerStack(0x52415A33u,TowerRecipe.OfficeLed,floors,clearSeam,razShortPractice:true);
            if(t.PredictStopFloor(0)!=1||t.PredictStopFloor(clearSeam-.14)!=2||
                t.PredictStopFloor(clearSeam+.14)!=2)
                throw new InvalidOperationException("Bad isolated three-floor counterweight practice.");
            return t;
        }
        internal static TowerStack ComposeServiceShortPractice()
        {
            var floors=new[] {
                new FloorModule(RoomShell.Dispatch,FloorRole.Service,FloorMaterial.Plaster,
                    FloorFixture.None,0,0,10,9,0,-1),
                new FloorModule(RoomShell.Workbench,FloorRole.Workplace,FloorMaterial.Braced,
                    FloorFixture.None,0,0,34,20,1<<3,-1),
                new FloorModule(RoomShell.Meeting,FloorRole.Arrival,FloorMaterial.Terminal,
                    FloorFixture.None,0,0,48,48,0,-1,FloorSection.Catch)
            };
            var t=new TowerStack(0x53564333u,TowerRecipe.OfficeLed,floors,LaneX(3),serviceShortPractice:true);
            if(t.PredictStopFloor(0)!=1||t.PredictStopFloor(t.CertifiedX)!=2)
                throw new InvalidOperationException("Bad isolated service practice.");
            return t;
        }
        TowerStack(uint seed,TowerRecipe recipe,FloorModule[] floors,double certifiedX,ForkLessonPlan fork=default,
            CampaignPlan campaign=null,bool razShortPractice=false,bool serviceShortPractice=false)
        {
            Seed=seed;Recipe=recipe;this.floors=floors;CertifiedX=certifiedX;Fork=fork;Campaign=campaign;IsRazShortPractice=razShortPractice;
            IsServiceShortPractice=serviceShortPractice;
            ulong hash=14695981039346656037UL;
            ulong seq=hash;
            ulong Mix(ulong data,ulong n)=>unchecked((data^n)*1099511628211UL);
            foreach(var f in floors)
            {
                seq=Mix(Mix(seq,(uint)f.Shell),(uint)f.Role);
                hash=Mix(hash,(uint)f.Shell); hash=Mix(hash,(uint)f.Role);hash=Mix(hash,(uint)f.Material);
                hash=Mix(hash,(uint)f.Fixture);hash=Mix(hash,(uint)f.WeakMask);
                hash=Mix(hash,(uint)f.Strong);hash=Mix(hash,(uint)f.Weak);
                hash=Mix(hash,(uint)((f.FixtureX+3)*100));hash=Mix(hash,(uint)(f.FixtureResistance*2));
                hash=Mix(hash,f.Supported?(uint)((f.SupportX+3)*100):999u);
                if(f.WeakShift!=0)hash=Mix(hash,unchecked((ulong)BitConverter.DoubleToInt64Bits(f.WeakShift)));
                if(f.LiftQuarters!=0){HasUnevenBeds=true;hash=Mix(hash,unchecked((uint)f.LiftQuarters));}
                if(f.Section!=FloorSection.None||f.Style!=0)
                {
                    seq=Mix(seq,(uint)f.Section);
                    hash=Mix(Mix(hash,(uint)f.Section),f.Style);
                }
            }
            Fingerprint=Mix(hash,(uint)recipe);SequenceKey=Mix(seq,(uint)recipe);
            ulong route=(uint)floors.Length;
            for(int i=0;i<Lanes;i++)route=Mix(route,(uint)PredictStopFloor(LaneX(i))+1u);
            // Staggered courses can deliberately have the same roof stops.
            // Their actual lane choices, not a reskin, distinguish rerolls.
            if(recipe==TowerRecipe.CampaignRelay)
                for(int i=2;i<floors.Length;i++)
                    if(floors[i].Material==FloorMaterial.Braced)
                        route=Mix(Mix(route,(uint)i),(uint)floors[i].WeakMask);
            RouteKey=route;
        }

        public FloorDressing Dressing(int floor,uint? decorationSeed=null)
        {
            // Independent random stream: adding, moving or choosing a prop
            // cannot move a seam or change a contact threshold.
            var deco=new Pick((decorationSeed??Seed)^unchecked(0xd0c3f122u+(uint)floor*0x85ebca6bu));
            return new FloorDressing(deco.OneOf(5),deco.OneOf(5));
        }

        // Analytic energy check at real colliders, independent of fixed-step
        // scheduling. The released player still uses the normal swept solver.
        internal double BedY(int rank)=>floors[rank].BedY(rank);
        internal double BayHeight(int rank)=>(rank==0?Fall.Start:BedY(rank-1))-BedY(rank);
        internal double SurfaceY(int i,double x)=>floors[i].LiftQuarters!=0?BedY(i):Campaign?.SurfaceY(i,x)??Fall.SlabY(i);
        public int PredictStopFloor(double x)
        {
            int stop=PredictThrough(x,floors.Length);
            if(stop==floors.Length)throw new InvalidOperationException("The terminal floor is not solid.");
            return stop;
        }
        // Exclusive ceiling for route study. Reading an explored prefix must not
        // inspect or reveal the next unseen floor's geometry or rewards.
        internal int PredictThrough(double x,int exclusive)
        {
            double e=0,from=Fall.Start;
            for(int i=0;i<exclusive;i++)
            {
                var f=floors[i];double y=SurfaceY(i,x);
                if(f.TouchesFixture(x))
                {
                    double surface=y+Fall.Desk;
                    e=Math.Min(.5*Fall.Limit*Fall.Limit,e+Fall.G*(from-surface));
                    if(e+1e-8<f.FixtureResistance)return i;
                    e-=f.FixtureResistance;from=surface;
                }
                e=Math.Min(.5*Fall.Limit*Fall.Limit,e+Fall.G*(from-y));
                if(e+1e-8<f.Resistance(x))return i;
                e-=f.Resistance(x);from=y;
            }
            return exclusive;
        }
        void Validate()
        {
            if(floors.Length<4||floors[LowestAuthoredFloor].Material!=FloorMaterial.Terminal)
                throw new InvalidOperationException("The authored recipe exceeds the solver bounds.");
            if(Campaign?.DetachedCore==true&&(floors[Campaign.CoreCeiling].Material!=FloorMaterial.Plaster||
                floors[Campaign.CoreCeiling].Fixture!=FloorFixture.None||floors[Campaign.CoreCeiling].WeakMask!=0||
                floors[Campaign.CoreCeiling].Supported||floors[Campaign.CoreCeiling].Strong!=CampaignCoreShape.CapResistance||
                floors[Campaign.Core].Fixture!=FloorFixture.None||floors[Campaign.Core].WeakMask!=0||
                floors[Campaign.Core].Supported||floors[Campaign.Core].Strong<=.5*Fall.Limit*Fall.Limit))
                throw new InvalidOperationException("Missing breakable ceiling or real curved target.");
            if(PredictStopFloor(CertifiedX-.14)!=LowestAuthoredFloor||PredictStopFloor(CertifiedX+.14)!=LowestAuthoredFloor)
                throw new InvalidOperationException("No fair corridor in authored recipe "+Seed);
            var levels=new HashSet<int>();
            for(int i=0;i<Lanes;i++)
            {
                int stop=PredictStopFloor(LaneX(i));
                if(stop<2)throw new InvalidOperationException("The warm-up floors must always break.");
                levels.Add(stop);
            }
            if(levels.Count<3)
                throw new InvalidOperationException("The recipe doesn't offer enough meaningful outcomes.");
        }
    }

    public sealed class StackDeck
    {
        readonly ulong available;
        readonly ulong[] recent=new ulong[4],recentRoutes=new ulong[4];
        int cursor;
        uint state;
        ulong previousSequence;
        public StackDeck(uint entropy,ulong available=TowerStack.AllShells)
        {state=entropy;this.available=available;}
        public TowerStack First(uint seed)
        {
            if(previousSequence!=0)throw new InvalidOperationException("The stack deck is already live.");
            return Remember(TowerStack.FromSeed(seed,available));
        }
        public TowerStack Next()
        {
            TowerStack fallback=null;
            for(int i=0;i<256;i++)
            {
                state=unchecked(state*1664525u+1013904223u);
                var stack=TowerStack.FromSeed(state,available);
                if(Array.IndexOf(recent,stack.Fingerprint)>=0||Array.IndexOf(recentRoutes,stack.RouteKey)>=0)continue;
                if(stack.SequenceKey!=previousSequence)return Remember(stack);
                if(fallback==null)fallback=stack;
                // With one available shell sequence, the route still has to
                // change. Do not retry endlessly just to change the decor.
                if(i>=23)break;
            }
            if(fallback!=null)return Remember(fallback);
            throw new InvalidOperationException("No different authored stack available.");
        }
        TowerStack Remember(TowerStack stack)
        {
            recent[cursor]=stack.Fingerprint;
            recentRoutes[cursor]=stack.RouteKey;
            cursor=(cursor+1)%recent.Length;
            previousSequence=stack.SequenceKey;
            return stack;
        }
    }
}

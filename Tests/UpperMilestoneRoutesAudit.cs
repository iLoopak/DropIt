using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using DropIt;

// Linked into this test executable only, never the Unity runtime or a wallet.
namespace DropIt
{
    public sealed partial class Fall
    {
        internal bool RoutedAuditRelease(double initialSpeed,bool earned)
        {
            if(Stack?.Recipe!=TowerRecipe.FirstMilestoneTrial||Stack.Campaign?.DetachedCore!=true||
                Stack.FloorCount!=CampaignFull.FloorCount||State!=Phase.Aiming||DeveloperMass||
                !double.IsFinite(initialSpeed)||initialSpeed<0||initialSpeed>=Limit)return false;
            SetMilestoneSideFlag(Stack,earned);
            if(!Release())return false;
            Velocity=initialSpeed;
            return true;
        }
        internal bool RoutedAuditSteer(int direction,double peakDeltaV)
        {
            if(Stack?.Recipe!=TowerRecipe.FirstMilestoneTrial||Stack.Campaign?.DetachedCore!=true||
                State!=Phase.Falling||!sideLoan||OpenedCount<2||Stack.Fork.Enabled||PickupCount!=0||
                DeveloperMass||!double.IsFinite(peakDeltaV)||peakDeltaV<=0||(direction!=1&&direction!=-1)||
                sideMoved&&Time<sideStart+SideDuration)return false;
            // Same solver curve and real swept contact, re-armed only for this
            // test's already-swept next pickup. Never alter vertical velocity.
            sideMoved=false;
            if(!TryPushSide(direction))return false;
            sideEnd=Math.Clamp(sideOrigin+direction*peakDeltaV*SideDuration*.75,-AimLimit,AimLimit);
            return true;
        }
    }
}

internal static class UpperMilestoneRoutesAudit
{
    // Zero-based floor index. All depths from the existing Fall solver.
    const int Split=8, Crate=9, Look=Crate, Merge=12, Receiving=14;
    const double Reach=FirstMilestone.Tolerance, Window=FirstMilestone.Window, AuthoredSplitMarker=.62;
    static double Peak(double travel)=>travel*4/(3*Fall.SideDuration);
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static double D(int i)=>Fall.DepthAt(Fall.SlabY(i));
    static double[] Pad={Fall.BottomAt(FirstMilestone.MarkerDepth),Fall.SlabY(FirstMilestone.Transition)-.30,Fall.SlabY(Look)-2.40};
    static int[] Previous={FirstMilestone.Entry,FirstMilestone.Transition,Look};
    static int[] Rates={15,24,60,144};
    static long checks;
    static void Check(bool yes,string fact){checks++;if(!yes)throw new InvalidOperationException(fact);}
    static readonly ConstructorInfo IsolatedConstructor=typeof(TowerStack).GetConstructor(
        BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(uint),typeof(TowerRecipe),typeof(FloorModule[]),
        typeof(double),typeof(ForkLessonPlan),typeof(CampaignPlan),typeof(bool),typeof(bool)},null);

    sealed record Tuning(double Brace,double SplitTravel,double MergeTravel,double Mass=1,double V0=0)
    {
        internal double[] Peaks=>new[]{Peak(Fall.SideTravel),Peak(SplitTravel),Peak(MergeTravel)};
    }
    static readonly Tuning Proposal=new(36,AuthoredSplitMarker,.34);

    sealed class Site
    {
        internal readonly TowerStack Deck, Stock;
        internal readonly FirstMilestone Original;
        internal readonly double Centre;
        internal readonly Tuning Knobs;
        internal int Direction=>Original.Direction;
        internal double Approach=>Original.Approach;
        internal readonly bool Earned;
        internal readonly double WarmupSeconds, WarmupStop;
        internal Site(TowerStack stock,Tuning tuning)
        {
            Knobs=tuning;Stock=stock;Original=FirstMilestone.Open(true,stock);
            Check(Original!=null&&stock.Campaign.DetachedCore,"exact authored original required");
            Centre=Approach+Direction*Fall.SideTravel;
            var early=new FloorModule[stock.FloorCount];
            for(int i=0;i<early.Length;i++)early[i]=i<FirstMilestone.Receiving?Original.Deck[i]:stock[i];
            // Weak centres ±.60, edges ±.17 from the incoming centre. No
            // constant X or an unearned quarter-metre slide can impersonate
            // the two generous alignments we chose to support.
            int a=Direction>0?1:2,b=a+1;
            early[Split]=Gate(early[Split],tuning.Brace,10,(1<<a)|(1<<b),Centre-(TowerStack.LaneX(a)+TowerStack.LaneX(b))*.5);
            early[Merge]=Gate(early[Merge],tuning.Brace,10,1<<2,Centre);
            // Real backup receiving floor, not terminal/course length cap.
            // Every one of the original 382 storeys (including the ground/core)
            // stays in this research world and could be evaluated by the same solver.
            early[Receiving]=Gate(early[Receiving],44,0,0,0);
            // The risk line has a real crushable service trolley (using the
            // stock desk collision). Same layout both choices; x chooses hit/miss.
            var f=early[Crate];
            early[Crate]=new FloorModule(f.Shell,f.Role,f.Material,FloorFixture.Desk,Centre+Direction*Fall.Edge,3,
                f.Strong,f.Weak,f.WeakMask,f.SupportLane,f.Section,f.Style,f.WeakShift);
            for(int i=0;i<=Receiving;i++)
            {
                var m=early[i];
                Check(!m.Supported,"this energy-equivalent test may not scale the fixed +12 support segment");
                if(tuning.Mass!=1)
                    early[i]=new FloorModule(m.Shell,m.Role,m.Material,m.Fixture,m.FixtureX,m.FixtureResistance/tuning.Mass,
                        m.Strong/tuning.Mass,m.Weak/tuning.Mass,m.WeakMask,m.SupportLane,m.Section,m.Style,m.WeakShift);
            }
            // Invoke the unmodified solver's immutable constructor only in
            // Tests. The normal builder must keep its v2 straight-corridor
            // contract. The original phase/curved path data remain present, but
            // the private Recipe deliberately fails public campaign evidence.
            Deck=(TowerStack)IsolatedConstructor.Invoke(new object[]{stock.Seed,TowerRecipe.FirstMilestoneTrial,
                early,Approach,default(ForkLessonPlan),stock.Campaign,false,false});
            var starter=new Trial(this,0,false);
            starter.Drive(0,0,false,60,Array.Empty<int>());
            Earned=starter.Body.IsOpen(0)&&starter.Body.IsOpen(1)&&starter.Body.State==Fall.Phase.Stopped&&
                !starter.Body.Events[starter.Body.Count-1].Open&&!starter.Body.Events[starter.Body.Count-1].Bypassed;
            WarmupSeconds=starter.Body.Events.First(e=>e.Floor==1).Time;
            WarmupStop=starter.Body.Depth;
        }
        static FloorModule Gate(FloorModule f,double strong,double weak,int mask,double shift)=>new(f.Shell,f.Role,
            FloorMaterial.Braced,f.Fixture,f.FixtureX,f.FixtureResistance,strong,weak,mask,-1,f.Section,f.Style,shift);
        internal Trial Run(double x,double delay,int rate,bool hitch,params int[] actions)
        {
            Check(Earned,"no loan granted without a completed genuine earlier fall");
            var t=new Trial(this,x,Earned);
            t.Drive(delay,x,hitch,rate,actions);
            return t;
        }
        internal Trial Stagger(double x,int hz,bool hitch,double[] cueDelays,params int[] actions)
        {
            Check(Earned&&cueDelays.Length==3,"staggered response belongs to the earned course");
            var t=new Trial(this,x,Earned);
            t.Drive(0,x,hitch,hz,actions,cueDelays);
            return t;
        }
        internal Trial Cold(double x)
        {
            var t=new Trial(this,x,false);
            t.Drive(0,x,false,60,Array.Empty<int>());
            return t;
        }
    }
    sealed class Trial
    {
        internal readonly Fall Body=new();
        internal readonly int[] Input=new int[3];
        internal readonly double[] CueTime={-1,-1,-1}, CueX=new double[3], Delay={-1,-1,-1}, Speed=new double[3];
        internal double Depth=>Body.Depth;
        internal bool TrolleyHit=>Body.Events.Take(Body.Count).Any(e=>e.IsFixture&&e.Storey==Crate&&e.Open);
        internal int Offers=>CueTime.Count(t=>t>=0);
        internal double Seconds=>Body.Time;
        internal double LeadAt(int i,int rank)=>CueTime[i]<0?-1:
            Body.Events.Take(Body.Count).FirstOrDefault(e=>e.Floor==rank).Time-CueTime[i];
        readonly Site site;
        readonly bool earned;
        readonly double[] peaks;
        readonly bool[] seen=new bool[3], sent=new bool[3];
        readonly int[] pause=new int[3];
        double previous=Fall.Start;
        int offer=-1,previousKey;
        double age;
        internal Trial(Site course,double x,bool starterDone)
        {
            site=course;earned=starterDone;peaks=site.Knobs.Peaks;
            Check(Body.SetStack(site.Deck),"fresh candidate body");Body.Aim(x);
            Check(Body.RoutedAuditRelease(site.Knobs.V0,starterDone),"genuine roof release");
            Body.Position+=Position;
        }
        void Position(double time,double y)
        {
            for(int i=0;i<seen.Length;i++)
            {
                if(seen[i]||previous<Pad[i]||y>Pad[i])continue;
                seen[i]=true;
                if(!earned||!Body.IsOpen(Previous[i]))continue;
                double x=Body.X;
                double marker=i==0?site.Approach:i==1?site.Centre:site.Centre+Math.Sign(x-site.Centre)*AuthoredSplitMarker;
                if(Math.Abs(marker-x)>Reach+1e-10)continue;
                // The horizontal pulse has finished before the next physical
                // plane, so X is constant in this swept substep. Keep exact
                // case X and step time; no synthetic contact or snap.
                CueTime[i]=time;CueX[i]=x;offer=i;age=0;
            }
            previous=y;
        }
        internal void Drive(double intended,double aimed,bool hitch,int hz,int[] actions,double[] cueDelays=null)
        {
            for(int frame=0;Body.State==Fall.Phase.Falling&&frame<120*hz;frame++)
            {
                int p=offer;
                bool pending=p>=0&&age<Window-1e-10&&Input[p]==0;
                int key=0;
                double dt=1d/hz;
                if(hitch&&frame%83==61)dt=.183;
                // Deliberately put a pair of bad frames close to a normal
                // 1.20s decision; keep the two budgets independent per cue.
                if(hitch&&pending&&pause[p]<2&&age>=.92+pause[p]*.180)
                {
                    dt=.183;pause[p]++;
                }
                if(pending&&!sent[p]&&age+1e-10>=(cueDelays==null?intended:cueDelays[p])&&p<actions.Length)
                {
                    sent[p]=true;key=actions[p];
                }
                if(pending&&key!=0&&previousKey==0)
                {
                    double v=Body.Velocity, y=Body.Bottom;
                    if(Body.RoutedAuditSteer(key,peaks[p]))
                    {
                        Check(Body.Velocity==v&&Body.Bottom==y,"side action never adds vertical speed or moves the body instantly");
                        Input[p]=key;Delay[p]=age;Speed[p]=peaks[p];
                    }
                }
                previousKey=key;
                Body.Tick(dt);
                if(offer==p&&offer>=0)age+=dt;
            }
            Check(Body.State==Fall.Phase.Stopped,$"expected physical stop at seed {site.Stock.Seed}, x {aimed:R}");
            Check(!CampaignCredits.IsFull(Body)&&!CampaignCredits.Evidence(Body,out _,out _)&&
                !CampaignWalletEntry.Allows(new[]{"DropIt","-campaignSlice",CampaignWalletEntry.Flag},true,true,false,Body),
                "private recipe cannot produce a wallet receipt");
            Check(Body.Count>0&&Body.Events.Take(Body.Count).All(e=>!e.Bypassed&&!e.Boosted&&double.IsFinite(e.Energy)),
                "no bypass, boost or manufactured impact");
        }
    }
    static IEnumerable<double> ColdBreakpoints(TowerStack deck)
    {
        var b=new SortedSet<double>{-Fall.AimLimit,Fall.AimLimit,0};
        void Add(double x)
        {
            if(x< -Fall.AimLimit||x>Fall.AimLimit)return;
            b.Add(x);
            if(x> -Fall.AimLimit)b.Add(Math.BitDecrement(x));
            if(x<Fall.AimLimit)b.Add(Math.BitIncrement(x));
        }
        for(int i=0;i<=Receiving;i++)
        {
            var f=deck[i];
            for(int j=0;j<TowerStack.Lanes;j++)if(f.HasWeakLane(j))
            {
                Add(f.WeakX(j)-TowerStack.SeamHalfWidth);Add(f.WeakX(j)+TowerStack.SeamHalfWidth);
            }
            if(f.Supported){Add(f.SupportX-.57);Add(f.SupportX+.57);}
            if(f.Fixture!=FloorFixture.None)
            {
                double w=(f.Fixture is FloorFixture.Bistro or FloorFixture.Conference)?1.95:Fall.Edge;
                Add(f.FixtureX-w);Add(f.FixtureX+w);
            }
        }
        double[] a=b.ToArray();
        for(int i=0;i<a.Length;i++)
        {
            yield return a[i];
            if(i+1<a.Length)yield return (a[i]+a[i+1])*.5;
        }
    }
    static double[] Offsets={-.105,-.0525,0,.0525,.105};
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static uint[] Seeds(uint x,int n)
    {
        var a=new uint[n];
        for(int i=0;i<n;i++)a[i]=x=unchecked(x*1664525u+1013904223u);
        Check(a.Distinct().Count()==n,"unique seed cohort");return a;
    }
    static bool Correct(Trial r,int d,int side)=>r.Body.StopFloor==Receiving&&r.Offers==3&&
        r.Input[0]==d&&r.Input[1]==side&&r.Input[2]==-side&&r.Body.IsOpen(Split)&&r.Body.IsOpen(Merge)&&!r.Body.IsOpen(Receiving);
    static void Variants()
    {
        var train=Enumerable.Range(0,48).Select(n=>Stock((uint)n)).ToArray();
        foreach(double brace in new[]{34d,36d})
        foreach(double shove in new[]{.50,.54,.58,.60,.62,.66})
        foreach(double steer in new[]{.25,.30,.34,.38})
        {
            int opens=0,two=0,automatic=0,bad=0,all=0;
            foreach(var stock in train)
            {
                var site=new Site(stock,new Tuning(brace,shove,steer));
                foreach(double off in Offsets)foreach(int side in new[]{-1,1})
                {
                    int hz=Rates[(int)(stock.Seed+(uint)(side+1))%4];
                    var idle=site.Run(site.Approach+off,1.20,hz,true,site.Direction,side,0);
                    var full=site.Run(site.Approach+off,1.20,hz,true,site.Direction,side,-side);
                    opens+=idle.Body.IsOpen(Split)?1:0;automatic+=idle.Body.IsOpen(Merge)?1:0;
                    two+=Correct(full,site.Direction,side)&&idle.Body.StopFloor==Merge?1:0;
                    bad+=full.Depth>=D(stock.Campaign.Ground)?1:0;all++;
                }
            }
            Console.WriteLine(FormattableString.Invariant($"fit,R{brace},split={shove:0.00},merge={steer:0.00},n={all},fork={opens},distinctFull={two},unaskedMerge={automatic},ground={bad}"));
        }
    }
    static void Holdout()
    {
        var train=Enumerable.Range(0,48).Select(i=>(uint)i).ToHashSet();
        var hold=Seeds(0x9a87fa12,512);
        Check(hold.All(x=>!train.Contains(x)),"holdout is disjoint from tuning seeds");
        int cold=0,complete=0,both=0,staticRejected=0,late=0, fixtures=0;
        double maxTwo=0,maxStarter=0,delayMin=9,delayMax=0,slowGap=10,slowReturn=10;
        foreach(uint seed in hold)
        {
            var site=new Site(Stock(seed),Proposal);
            Check(site.Deck.FloorCount==CampaignFull.FloorCount&&site.Deck.Campaign==site.Stock.Campaign&&
                site.Original.Deck[0].Equals(site.Deck[0])&&site.Original.Deck[1].Equals(site.Deck[1])&&
                site.Deck[site.Stock.Campaign.Core].Equals(site.Stock[site.Stock.Campaign.Core]),"original warmup and physical campaign tail exact");
            maxTwo=Math.Max(maxTwo,site.WarmupSeconds);
            Check(site.Earned&&site.WarmupStop==18,"center 18m starter still genuine");
            foreach(double x in ColdBreakpoints(site.Deck))
            {
                var no=site.Cold(x);
                Check(no.Offers==0&&no.Body.OpenedCount>=2&&no.Depth<=36&&no.Depth<D(site.Deck.Campaign.Ground),"untuned cold cap never crosses disjoint entry case");
                maxStarter=Math.Max(maxStarter,no.Seconds);cold++;
            }
            var n=site.Run(site.Approach,1.20,60,true,site.Direction,0);
            Check(n.Depth==54&&n.Input[1]==0&&n.Body.StopFloor==Split,"ordinary run-up adds one deck before the new fork");
            var branches=0;
            foreach(int side in new[]{-1,1})
            {
                for(int j=0;j<Offsets.Length;j++)
                {
                    var off=Offsets[j]; var hz=Rates[((int)(seed&3)+j+(side>0?2:0))%4];
                    var idle=site.Run(site.Approach+off,1.20,hz,true,site.Direction,side,0);
                    var good=site.Run(site.Approach+off,1.20,hz,true,site.Direction,side,-side);
                    Check(idle.Depth==78&&!idle.Body.IsOpen(Merge)&&idle.Offers==3&&idle.Input[2]==0&&
                        Correct(good,site.Direction,side)&&good.Depth==90,
                        $"held-out real timings seed={seed}, hz={hz}, x={site.Approach+off:R}:{idle.Depth}/{good.Depth}; offers={good.Offers}; inputs={string.Join("/",good.Input)}");
                    Check(good.TrolleyHit==(side==site.Direction),"the two routes differ by a genuine fixture strike versus clean lane");
                    fixtures+=good.TrolleyHit?1:0;
                    delayMin=Math.Min(delayMin,Math.Min(good.Delay[1],good.Delay[2]));
                    delayMax=Math.Max(delayMax,Math.Max(good.Delay[1],good.Delay[2]));
                    slowGap=Math.Min(slowGap,good.LeadAt(1,Split));slowReturn=Math.Min(slowReturn,good.LeadAt(2,Merge));
                    complete++;
                }
                double temptingRoof=site.Centre+side*site.Knobs.SplitTravel;
                Check(site.Cold(temptingRoof).Depth<=36,"pre-aiming at the second seam never substitutes for the physical first direction");staticRejected++;
                var wrong=site.Run(site.Approach,1.20,24,true,site.Direction,side,side);
                var deferred=site.Run(site.Approach,1.46,60,false,site.Direction,side,-side);
                var lateFork=site.Stagger(site.Approach,24,true,new[]{1.20,1.46,1.20},site.Direction,side,-side);
                var lateReturn=site.Stagger(site.Approach,24,true,new[]{1.20,1.20,1.46},site.Direction,side,-side);
                Check(wrong.Depth==78&&wrong.Input[2]==side&&deferred.Depth==36&&deferred.Input[0]==0&&
                    lateFork.Depth==54&&lateFork.Input[0]==site.Direction&&lateFork.Input[1]==0&&
                    lateReturn.Depth==78&&lateReturn.Input[1]==side&&lateReturn.Input[2]==0,
                    "wrong side stops physically; every genuinely expired pickup loses only its own move");late+=4;
                branches++;
            }
            if(branches==2)both++;
        }
        Console.WriteLine(FormattableString.Invariant($"HOLDOUT: 512 seeds, {both} with both genuine no-buy routes; {cold} cold boundary/interval casts ≤36m, 0 to ground/core; {staticRejected} chosen future-x roof passes rejected; {late} wrong/late checks; {complete} active paths 54→78→90m, {fixtures} genuine trolley strikes. Fast two floors ≤{maxTwo:0.000}s, full ordinary stops ≤{maxStarter:0.000}s. New pulses accepted at {delayMin:0.000}..{delayMax:0.000}s, minimum genuine marker→next contact model time {slowGap:0.000}/{slowReturn:0.000}s."));
    }
    static void Sensitivity()
    {
        var settings=new (string, Tuning)[]{("control",Proposal),
            ("mass+2.42%",Proposal with{Mass=1.0242}),("mass+3.51%",Proposal with{Mass=1.0351}),
            ("mass+4.0%",Proposal with{Mass=1.04}),("mass+6.25%",Proposal with{Mass=1.0625}),
            ("roof+0.630m/s",Proposal with{V0=.630}),("roof+0.977m/s",Proposal with{V0=.977}),
            ("roof+1.167m/s",Proposal with{V0=1.167}),("split Δv low",Proposal with{SplitTravel=.50}),
            ("split Δv high",Proposal with{SplitTravel=.68}),("merge Δv low",Proposal with{MergeTravel=.25}),
            ("merge Δv high",Proposal with{MergeTravel=.40}),
            ("R34 control for +6.25%",Proposal with{Mass=1.0625,Brace=34})};
        var cohort=Seeds(0x9df32d7b,128).Select(Stock).ToArray();
        foreach(var (label,k) in settings)
        {
            int coldChanged=0,coldCount=0,coldGround=0,coldCore=0,coldPast36=0,active=0,automatic=0,correct=0,late=0;
            double furthest=0;
            foreach(var stock in cohort)
            {
                var site=new Site(stock,k);var control=new Site(stock,Proposal);
                foreach(double x in new[]{-3,-2.4,-1.2,-.71,0,.71,1.2,2.4,3})
                {
                    var before=control.Cold(x);var after=site.Cold(x);
                    coldChanged+=before.Depth!=after.Depth?1:0;coldCount++;
                    coldPast36+=after.Depth>36?1:0;coldGround+=after.Body.StopFloor>=stock.Campaign.Ground?1:0;
                    coldCore+=after.Body.StopFloor>=stock.Campaign.Core?1:0;furthest=Math.Max(furthest,after.Depth);
                }
                foreach(int side in new[]{-1,1})foreach(double ex in new[]{-.105,0,.105})
                {
                    var t=site.Run(site.Approach+ex,1.20,24,true,site.Direction,side,-side);
                    var no=site.Run(site.Approach+ex,1.20,24,true,site.Direction,side,0);
                    correct+=Correct(t,site.Direction,side)?1:0;automatic+=no.Body.IsOpen(Merge)?1:0;
                    late+=t.Body.StopFloor==Split?1:0;active++;
                }
            }
            Console.WriteLine(FormattableString.Invariant($"sensitivity,{label},m={k.Mass:0.0000},v0={k.V0:0.000},splitPeak={Peak(k.SplitTravel):0.000},mergePeak={Peak(k.MergeTravel):0.000},coldN={coldCount},coldDepthChanged={coldChanged},coldPast36={coldPast36},coldMax={furthest:0.00},ground={coldGround},core={coldCore},activeN={active},valid90={correct},autoMerge={automatic},stuck54={late}"));
        }
    }
    static void Example(uint seed)
    {
        var s=new Site(Stock(seed),Proposal);
        Console.WriteLine(FormattableString.Invariant($"Seed {seed}. Roof x {s.Approach:0.00}. c={s.Centre:0.00}. Training only (no saves or money)."));
        foreach(var (index,label) in new[]{(Split,"Rozbočovač"),(Merge,"Svod"),(Receiving,"Pevný strop")})
        {
            var section=s.Deck[index];
            var cells=Enumerable.Range(0,61).Select(i=>section.AtSeam(-3+i*.10)?'·':'█').ToArray();
            Console.WriteLine(FormattableString.Invariant($"{D(index):0}m {new string(cells)} {label}, {section.Shell}, R{section.Strong:0.00}"));
        }
        foreach(var (name,actions) in new[]{("Jen první impuls",new[]{s.Direction}),
            ("Vlevo, nevracet",new[]{s.Direction,-1,0}),("Vpravo, nevracet",new[]{s.Direction,1,0}),
            ("Vlevo + dovnitř",new[]{s.Direction,-1,1}),("Vpravo + dovnitř",new[]{s.Direction,1,-1})})
        {
            var t=s.Run(s.Approach,1.20,60,true,actions);
            Console.WriteLine(FormattableString.Invariant($"{name}: {t.Depth:0}m, {t.Seconds:0.000}s physical time, real trolley hit={t.TrolleyHit}, buttons [{string.Join(",",t.Input)}], contacts {t.Body.Count}"));
        }
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=Inv;
        Check(IsolatedConstructor!=null,"exact pinned stock constructor required");
        if(args.Length==0){Holdout();Sensitivity();}
        else if(args.SequenceEqual(new[]{"--variants"}))Variants();
        else if(args.Length==2&&args[0]=="--seed"&&uint.TryParse(args[1],NumberStyles.None,Inv,out uint seed))Example(seed);
        else throw new ArgumentException("use empty, --variants or --seed 162");
        Console.WriteLine($"PASS {checks} assertions; exact f9 solver, no Unity build or persistence.");
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DropIt;

internal static class UpperMilestoneRoutesAudit
{
    // Zero-based floor index. All depths from the existing Fall solver.
    const int Split=UpperMilestoneRoutes.Split,Merge=UpperMilestoneRoutes.Merge,Receiving=UpperMilestoneRoutes.Receiving;
    const double Window=UpperMilestoneRoutes.Window;
    static double Peak(double travel)=>UpperMilestoneRoutes.HorizontalPeak(travel);
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static double D(int i)=>Fall.DepthAt(Fall.SlabY(i));
    static int[] Rates={15,24,60,144};
    static long checks;
    static void Check(bool yes,string fact){checks++;if(!yes)throw new InvalidOperationException(fact);}
    sealed record Tuning(double Brace,double SplitTravel,double MergeTravel,double Mass=1,double V0=0)
    {
        internal UpperMilestoneRoutes.Tune Runtime=>new UpperMilestoneRoutes.Tune(Brace,SplitTravel,MergeTravel,Mass,V0);
    }
    static readonly Tuning Proposal=new(36,UpperMilestoneRoutes.AuthoredSplitMarker,.34);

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
        internal readonly UpperMilestoneRoutes Plan;
        internal Site(TowerStack stock,Tuning tuning)
        {
            Knobs=tuning;Stock=stock;Plan=UpperMilestoneRoutes.Study(true,stock,tuning.Runtime);
            Check(Plan!=null&&!ReferenceEquals(Plan.Deck,stock)&&!ReferenceEquals(Plan.Deck,Plan.Original.Deck),"isolated canonical authored route");
            Original=Plan.Original;Centre=Plan.Centre;Deck=Plan.Deck;
            var starter=new Trial(this,0,false);
            starter.Drive(0,0,false,60,Array.Empty<int>());
            Earned=starter.State.StarterDone;
            WarmupSeconds=starter.Body.Events.First(e=>e.Floor==1).Time;
            WarmupStop=starter.Body.Depth;
        }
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
        internal readonly UpperMilestoneRoutes.Session State;
        internal Fall Body=>State.Body;
        internal int[] Input=>new[]{State.Used(0),State.Used(1),State.Used(2)};
        internal double[] Delay=>new[]{State.Accepted(0),State.Accepted(1),State.Accepted(2)};
        internal double Depth=>Body.Depth;
        internal bool TrolleyHit=>State.CartHit;
        internal int Offers=>State.Offers;
        internal double Seconds=>Body.Time;
        internal double LeadAt(int i,int rank)=>State.LeadAt(i,rank);
        readonly Site site;
        readonly bool[] sent=new bool[3];
        readonly int[] pause=new int[3];
        internal Trial(Site course,double x,bool starterDone)
        {
            site=course;State=site.Plan.NewSession();
            if(starterDone)
            {
                Check(State.Release(),"genuine starter release to earn repeat access");
                for(int i=0;i<7200&&Body.State==Fall.Phase.Falling;i++)State.Frame(1d/60,0);
                Check(Body.State==Fall.Phase.Stopped&&State.StarterDone&&State.Offers==0,"ordinary earned starter without an injected grant");
            }
            Check(State.Aim(x)&&State.Release(),"genuine roof release of measured run");
        }
        internal void Drive(double intended,double aimed,bool hitch,int hz,int[] actions,double[] cueDelays=null)
        {
            for(int frame=0;Body.State==Fall.Phase.Falling&&frame<120*hz;frame++)
            {
                int p=State.CurrentOffer;
                double age=p>=0?Window-State.Remaining:0;
                int key=0;
                double dt=1d/hz;
                if(hitch&&frame%83==61)dt=.183;
                if(hitch&&p>=0&&pause[p]<2&&age>=.92+pause[p]*.180)
                {dt=.183;pause[p]++;}
                if(p>=0&&!sent[p]&&age+1e-10>=(cueDelays==null?intended:cueDelays[p])&&p<actions.Length)
                {sent[p]=true;key=actions[p];}
                State.Frame(dt,key);
            }
            Check(Body.State==Fall.Phase.Stopped,$"expected physical stop at seed {site.Stock.Seed}, x {aimed:R}");
            Check(!CampaignCredits.IsFull(Body)&&!CampaignCredits.Evidence(Body,out _,out _)&&
                !CampaignWalletEntry.Allows(new[]{"DropIt","-campaignSlice",CampaignWalletEntry.Flag},true,true,false,Body),
                "private recipe cannot produce a wallet receipt");
            Check(Body.Count>0&&Body.Events.Take(Body.Count).All(e=>!e.Bypassed&&!e.Boosted&&double.IsFinite(e.Energy)),
                "no bypass, boost or manufactured impact");
            Check(TrolleyHit==Body.Events.Take(Body.Count).Any(e=>e.IsFixture&&e.Storey==UpperMilestoneRoutes.Cart&&e.Open),
                "render authority reads the actual cart contact only");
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
    static bool Correct(Trial r,int d,int side)=>r.State.CurrentFinish&&r.Body.StopFloor==Receiving&&r.Offers==3&&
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
        if(args.Length==0){Holdout();Sensitivity();}
        else if(args.SequenceEqual(new[]{"--variants"}))Variants();
        else if(args.Length==2&&args[0]=="--seed"&&uint.TryParse(args[1],NumberStyles.None,Inv,out uint seed))Example(seed);
        else throw new ArgumentException("use empty, --variants or --seed 162");
        Console.WriteLine($"PASS {checks} assertions; exact f9 solver via the shared player route engine, no Unity build or persistence.");
    }
}

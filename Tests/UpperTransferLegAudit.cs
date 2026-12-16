using System;
using System.Globalization;
using System.Linq;
using DropIt;

internal static class UpperTransferLegAudit
{
    const int C=UpperTransferLeg.Cue,G=UpperTransferLeg.Gate,L=UpperTransferLeg.Lip,T=UpperTransferLeg.Stop;
    const int R=UpperMilestoneRoutes.Receiving;
    static readonly int[] Rates={15,24,60,144};
    static readonly double[] Offsets={-.105,-.0525,0,.0525,.105};
    static long checks;
    static void Check(bool yes,string fact)
    {checks++;if(!yes)throw new InvalidOperationException(fact);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static double Depth(int i)=>Fall.DepthAt(Fall.SlabY(i));
    static Fall.Impact Slab(Fall f,int rank)=>f.Events.Take(f.Count).Single(h=>h.Floor==rank);
    static void Stop(UpperMilestoneRoutes.Session run)
    {
        for(int i=0;i<4800&&run.Body.State==Fall.Phase.Falling;i++)run.Frame(1d/60,0);
        Check(run.Body.State==Fall.Phase.Stopped,"bounded genuine physical stop");
    }
    static void Deck(UpperMilestoneRoutes old,UpperMilestoneRoutes newer)
    {
        Check(old.CueCount==3&&!old.Onward&&newer.CueCount==4&&newer.Onward,"separate course selects its own fourth cue");
        Check(newer.Deck.FloorCount==CampaignFull.FloorCount&&newer.Deck.Campaign==newer.Stock.Campaign&&
            newer.Deck.Campaign.Ground==150&&newer.Deck.Campaign.Core==381,
            "381 real breakable slabs remain, plus the stock detached core target");
        for(int i=0;i<newer.Deck.FloorCount;i++)
        {
            if(i!=R&&i!=G&&i!=L&&i!=T)
            {Check(old.Deck[i].Equals(newer.Deck[i]),"only the four opt-in structural patches differ: "+i);continue;}
            var a=old.Deck[i];var b=newer.Deck[i];
            Check(a.Shell==b.Shell&&a.Role==b.Role&&a.Section==b.Section&&a.Style==b.Style&&
                a.Fixture==b.Fixture&&a.FixtureX==b.FixtureX&&a.FixtureResistance==b.FixtureResistance,
                "every real shell and fixture is kept in the extended course");
        }
        Check(old.Deck[R].WeakMask==0&&newer.Deck[R].AtSeam(newer.Centre)&&newer.Deck[T].WeakMask==0&&
            newer.Deck[T].Strong>.5*Fall.Limit*Fall.Limit,"real receiving seam and distinct physical cap");
        Check(!newer.Deck[G].AtSeam(newer.Centre)&&newer.Deck[G].AtSeam(newer.Centre-1.2)&&
            newer.Deck[G].AtSeam(newer.Centre+1.2),"two physical outboard exits, closed at centre");
    }
    // A real warm-up precedes every measured attempt; nothing mutates model state for a fixture or command.
    static UpperMilestoneRoutes.Session Run(UpperMilestoneRoutes course,double x,int side,int hz,
        double response,int lastChoice,bool cold=false,double prefixDelay=1.20,int? returnChoice=null)
    {
        var run=course.NewSession();
        if(!cold)
        {
            Check(run.Release(),"ordinary first drop");Stop(run);
            Check(run.StarterDone&&run.Body.Depth==18&&run.Offers==0,"authentic warm-up");
        }
        Check(run.Aim(x)&&run.Release(),"explicit aim then drop");
        var sent=new bool[course.CueCount];var pauses=new int[course.CueCount];
        for(int frame=0;run.Body.State==Fall.Phase.Falling&&frame<90*hz;frame++)
        {
            double dt=1d/hz;int p=run.CurrentOffer,key=0;
            if(frame%83==61)dt=.183;
            if(p>=0)
            {
                double age=run.OfferWindow-run.Remaining;
                double mark= p==C ? (pauses[p]==0?1.12:1.55): .90+pauses[p]*.18;
                if(pauses[p]<2&&age>=mark){dt=.183;pauses[p]++;}
                double ready=p==C?response:prefixDelay;
                if(!sent[p]&&age+1e-10>=ready)
                {
                    key=p switch {0=>course.Direction,1=>side,2=>returnChoice??-side,_=>lastChoice};
                    sent[p]=true;
                }
            }
            run.Frame(dt,key);
        }
        var body=run.Body;
        Check(body.State==Fall.Phase.Stopped&&body.Count>0,"normal stop did not require a solver injection");
        Check(body.Events.Take(body.Count).All(e=>!e.Bypassed&&!e.Boosted&&double.IsFinite(e.Energy)),
            "no manufactured stop, boost or missed gate bypass");
        Check(!CampaignCredits.IsFull(body)&&!CampaignCredits.Evidence(body,out _,out _)&&
            !CampaignWalletEntry.Allows(new[]{"DropIt","-campaignSlice",CampaignWalletEntry.Flag},true,true,false,body),
            "this is never a paid DropIt receipt");
        return run;
    }
    static void Prefix(UpperMilestoneRoutes.Session old,UpperMilestoneRoutes.Session next)
    {
        Check(old.CurrentFinish&&old.Body.StopFloor==R&&old.Body.Depth==90&&old.Offers==3,"existing 90 m route unchanged");
        var before=old.Body.Events.Take(old.Body.Count).Where(h=>h.Floor<R&&(h.Storey<R||h.IsFixture)).ToArray();
        var after=next.Body.Events.Take(next.Body.Count).Where(h=>h.Floor<R&&(h.Storey<R||h.IsFixture)&&h.Storey<=R).ToArray();
        Check(before.SequenceEqual(after)&&old.CartHit==next.CartHit,"same exact contacts and coordinates before former cap");
        var a=Slab(old.Body,R);var b=Slab(next.Body,R);
        Check(!a.Open&&b.Open&&a.Time==b.Time&&a.Speed==b.Speed&&a.X==b.X,
            "extension starts at the same actual 90 m contact, now with a seam");
    }
    static void Fourth(UpperMilestoneRoutes course,UpperMilestoneRoutes.Session run,int side,int expected)
    {
        var s=run.Body;
        Check(s.IsOpen(R)&&run.Offers==4&&run.Collected(C)&&run.OutboundDirection==side,
            "fourth cue iff same real lane continued from the genuine 90 m opening");
        Check(run.CueTime(C)>Slab(s,R).Time&&Math.Sign(run.CueX(C)-course.Centre)==side,
            "position witness actually lies below the 90 m contact and on the chosen side");
        Check(run.CartHit==(side==course.CartSide),"the original two lanes preserve their real cart distinction");
        Check(run.Used(C)==expected,"fourth direction must match the genuine renewed arrow, not an earlier command");
        if(expected==side)
        {
            var a=Slab(s,G);var b=Slab(s,L);
            Check(run.CurrentFinish&&s.Depth==126&&s.StopFloor==T&&!s.IsOpen(T)&&!Slab(s,T).Open,
                $"expected actual 126m cap: seed {course.Stock.Seed}, side {side}, x {s.AimX:R}, stop {s.Depth:R}, cue {run.Accepted(C):R}");
            Check(a.Open&&b.Open&&s.IsOpen(G)&&s.IsOpen(L)&&a.Resistance==s.Stack[G].Weak&&b.Resistance==s.Stack[L].Weak&&
                Math.Sign(a.X-course.Centre)==side&&Math.Sign(b.X-course.Centre)==side,
                "both real same-side relief slats opened at their weak resistance");
            Check((a.X-run.CueX(C))*side>=.60,"not a stationary victory or an automatic crossing");
        }
        else
        {
            var h=Slab(s,G);
            Check(!run.CurrentFinish&&s.Depth==108&&s.StopFloor==G&&!s.IsOpen(G)&&!h.Open&&h.Resistance==s.Stack[G].Strong,
                "idle, wrong direction and expiry all hit the new physical plate");
        }
    }
    static void Main(string[] args)
    {
        Check(args.Length==0||args.SequenceEqual(new[]{"--example"}),"optional single published seed");
        bool example=args.Length==1;int seedCount=example?1:512;
        Check(UpperMilestoneRoutes.OpenOnward(false,Stock(162))==null&&
            UpperMilestoneRoutes.OpenOnward(true,TowerStack.FromSeed(162))==null,
            "explicit transfer course and full physical campaign source required");
        uint seed=0x5ca92aa1;
        double minLead=double.MaxValue,minResponse=double.MaxValue,maxResponse=0,minMargin=double.MaxValue;
        int runs=0,negative=0,coldCount=0,pairs=0,trolley=0;
        for(int n=0;n<seedCount;n++)
        {
            seed=example?162:unchecked(seed*1664525u+1013904223u);
            var stock=Stock(seed);var course=UpperMilestoneRoutes.OpenOnward(true,stock);
            var old=UpperMilestoneRoutes.Open(true,stock);
            Deck(old,course);
            foreach(double x in new[]{-3,-2.4,-1.2,0,1.2,2.4,3,course.Centre-1.2,course.Centre+1.2,course.Approach})
            {
                var cold=Run(course,x,1,60,1.70,1,true);
                Check(!cold.CurrentFinish&&cold.Body.Depth<=36&&cold.Offers==0,"roof aim never replaces a real preceding choice");
                coldCount++;
            }
            foreach(int side in new[]{-1,1})
            {
                var before=Run(old,old.Approach,side,60,1.70,side);
                var idle=Run(course,course.Approach,side,60,0,0);
                Prefix(before,idle);pairs++;Fourth(course,idle,side,0);negative++;
                Fourth(course,Run(course,course.Approach,side,24,1.70,-side),side,-side);negative++;
                Fourth(course,Run(course,course.Approach,side,15,2.02,side),side,0);negative++;
                var miss=Run(course,course.Approach,side,24,1.67,side,prefixDelay:1.46);
                Check(miss.Body.Depth==36&&miss.Offers==1&&!miss.Collected(C)&&!miss.Body.IsOpen(R),
                    "late early command cannot earn a remote fourth cue");negative++;
                var wrongReturn=Run(course,course.Approach,side,60,1.67,side,returnChoice:side);
                Check(wrongReturn.Body.Depth==78&&wrongReturn.Offers==3&&!wrongReturn.Collected(C)&&!wrongReturn.Body.IsOpen(R),
                    "an outward move before 90 m is not an implicit transfer later");negative++;
                for(int j=0;j<Offsets.Length;j++)
                {
                    // In addition to variation across offsets, fixed scenario near expiry is run for every held-out count.
                    double x=course.Approach+Offsets[j];
                    int hz=Rates[(n+(side>0?2:0)+j)%Rates.Length];
                    const double target=1.69;
                    var good=Run(course,x,side,hz,target,side);
                    Fourth(course,good,side,side);
                    double lead=good.LeadAt(C,G);
                    var hit=Slab(good.Body,G);
                    minLead=Math.Min(minLead,lead);minResponse=Math.Min(minResponse,good.Accepted(C));
                    maxResponse=Math.Max(maxResponse,good.Accepted(C));
                    minMargin=Math.Min(minMargin,TowerStack.SeamHalfWidth-Math.Abs(hit.X-(course.Centre+side*1.2)));
                    Check(lead>2.19&&good.Accepted(C)>=target-1e-10&&good.Accepted(C)<UpperTransferLeg.Window,
                        "response remains generous with 183ms hitches, before a genuine plate");
                    runs++;trolley+=good.CartHit?1:0;
                }
            }
        }
        Console.WriteLine(FormattableString.Invariant($"TRANSFER: {seedCount} seeds, {pairs} identical valid 90m prefixes, {runs} both-side outward passes 108→126m, {trolley} real original trolley hits, {negative} idle/wrong/late rejections, {coldCount} cold aims ≤36m."));
        Console.WriteLine(FormattableString.Invariant($"Actual fourth pulse age {minResponse:F3}–{maxResponse:F3}s, window {UpperTransferLeg.Window:F2}s. Min marker→physical gate lead {minLead:F3}s, smallest seam margin {minMargin:F3}m. 15/24/60/144Hz + 183ms hitches. Not a rendered test."));
        Console.WriteLine($"PASS {checks} exact physical and persistence-isolation checks.");
    }
}

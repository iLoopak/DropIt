using System;
using System.Globalization;
using System.Linq;
using DropIt;
using P=DropIt.UpperSpringLeg.Power;

internal static class UpperSpringLegAudit
{
    const int E=UpperSpringLeg.Entry,F=UpperSpringLeg.Fork,S=UpperSpringLeg.Shelf,R=UpperSpringLeg.Rail,T=UpperSpringLeg.Stop;
    static readonly int[] Rates={15,24,60,144};
    static readonly double[] Offsets={-.105,-.0525,0,.0525,.105};
    static long checks;
    enum Gesture { Coast, ReleaseFull, ReleaseShort, HoldPastDeadline, HeldBefore, IncorrectTransfer }
    static void Check(bool yes,string fact){checks++;if(!yes)throw new InvalidOperationException(fact);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static Fall.Impact Contact(Fall body,int i)=>body.Events.Take(body.Count).Single(h=>h.Floor==i);
    static double Depth(int i)=>Fall.DepthAt(Fall.SlabY(i));
    static int[] Prefix(UpperMilestoneRoutes c,int side)=>new[]{c.Direction,side,-side,side};
    static void Settle(UpperMilestoneRoutes.Session t)
    {
        for(int i=0;i<2000&&t.Body.State==Fall.Phase.Falling;i++)t.Frame(1d/60,0);
        Check(t.Body.State==Fall.Phase.Stopped,"expected real stop");
    }
    static UpperMilestoneRoutes.Session Run(UpperMilestoneRoutes course,int side,double off,int hz,Gesture gesture,
        double response=1.08,bool cold=false,double holdUntil=0)
    {
        var t=course.NewSession();
        if(!cold)
        {
            Check(t.Release(),"true starter release");
            Settle(t);
            Check(t.StarterDone&&t.Body.Depth==18&&t.Offers==0,"earned first stage");
        }
        Check(t.Aim(course.Approach+off)&&t.Release(),"explicit aim and release");
        var plan=Prefix(course,side);if(gesture==Gesture.IncorrectTransfer)plan[3]=-side;
        var sent=new bool[4];var hitches=new int[4];
        bool holding=false,started=false,released=false,ready=false;
        double heldSince=-1;
        for(int frame=0;frame<60*hz&&t.Body.State==Fall.Phase.Falling;frame++)
        {
            int p=t.CurrentOffer,key=0;
            double dt=frame%83==61?.183:1d/hz;
            if(p>=0)
            {
                double age=t.OfferWindow-t.Remaining;
                double mark=p==3?(hitches[p]==0?1.12:1.55):.90+hitches[p]*.18;
                if(hitches[p]<2&&age>=mark){dt=.183;hitches[p]++;}
                if(!sent[p]&&age+1e-10>=(p==3?1.69:1.20))
                {sent[p]=true;key=plan[p];}
            }
            var spring=t.Spring;
            bool springKey=gesture==Gesture.HeldBefore || gesture==Gesture.IncorrectTransfer;
            if(spring?.Available==true&&gesture is Gesture.ReleaseFull or Gesture.ReleaseShort or Gesture.HoldPastDeadline)
            {
                double age=UpperSpringLeg.Window-spring.Remaining;
                if(!started&&age+1e-10>=response){holding=started=true;heldSince=age;}
                if(holding&&gesture==Gesture.ReleaseFull&&spring.Loaded&&age+1e-10>=holdUntil)
                {holding=false;released=true;ready=true;}
                if(holding&&gesture==Gesture.ReleaseShort&&age-heldSince>=.24)
                {Check(!spring.Loaded,"short release is genuinely under the load threshold");holding=false;released=true;}
                springKey=holding;
            }
            else if(started&&gesture==Gesture.HoldPastDeadline)
                springKey=false; // even releasing after a full but expired load cannot launch.
            t.Frame(dt,key,springKey:springKey);
        }
        Check(t.Body.State==Fall.Phase.Stopped&&t.Body.Count>0,"all runs end on a real obstruction");
        if(gesture==Gesture.ReleaseFull)Check(ready&&released,"held to the visible ready state then released");
        if(gesture==Gesture.ReleaseShort)Check(released&&!ready,"released before load");
        if(course.Spring&&gesture!=Gesture.IncorrectTransfer&&!cold)
            Check(t.Spring.Granted&&t.Spring.CueTime>Contact(t.Body,E).Time&&t.Body.IsOpen(E),"real 126m contact earns the choice");
        Check(!CampaignCredits.IsFull(t.Body)&&!CampaignCredits.Evidence(t.Body,out _,out _)&&
            !CampaignWalletEntry.Allows(new[]{"DropIt","-campaignSlice",CampaignWalletEntry.Flag},true,true,false,t.Body)&&
            t.Body.Events.Take(t.Body.Count).All(e=>!e.Bypassed&&!e.Boosted&&double.IsFinite(e.Energy)),
            "no fake impact, boost, save authority or campaign receipt");
        return t;
    }
    static void Deck(UpperMilestoneRoutes legacy,UpperMilestoneRoutes c)
    {
        Check(legacy.Onward&&!legacy.Spring&&c.Onward&&c.Spring&&legacy.CueCount==4&&c.CueCount==4,
            "spring is not an extra ring and old course is a different opt-in");
        Check(c.Deck.FloorCount==CampaignFull.FloorCount&&c.Deck.Campaign==c.Stock.Campaign&&
            c.Deck.Campaign.Ground==150&&c.Deck.Campaign.Core==381,"stock 381 slabs plus detached core preserved");
        for(int j=0;j<c.Deck.FloorCount;j++)
        {
            var a=legacy.Deck[j];var b=c.Deck[j];
            if(j!=E&&j!=F&&j!=S&&j!=R&&j!=T)
            {Check(a.Equals(b),"unmodified prefix or tail: "+j);continue;}
            Check(a.Shell==b.Shell&&a.Role==b.Role&&a.Section==b.Section&&a.Style==b.Style&&
                a.Fixture==b.Fixture&&a.FixtureX==b.FixtureX&&a.FixtureResistance==b.FixtureResistance,"authored seams keep original rooms and fixtures");
        }
        var aRoom=c.Deck[S];var bRoom=c.Deck[R];
        double narrow=Math.Min(aRoom.WeakX(2),bRoom.WeakX(2))+TowerStack.SeamHalfWidth-
            (Math.Max(aRoom.WeakX(2),bRoom.WeakX(2))-TowerStack.SeamHalfWidth);
        Check(Math.Abs(narrow-.58)<1e-10&&aRoom.Weak==24&&bRoom.Weak==18,"narrower overlapping real slots with different resistance");
        Check(c.Deck[T].WeakMask==0&&c.Deck[T].Strong>32&&c.Deck[F].HasWeakLane(1)&&c.Deck[F].HasWeakLane(2)&&c.Deck[F].HasWeakLane(3),
            "risky fork has three real slots and an immovable final bracket");
    }
    static void SamePrefix(UpperMilestoneRoutes.Session before,UpperMilestoneRoutes.Session now)
    {
        var a=before.Body;var b=now.Body;
        Check(before.CurrentFinish&&a.Depth==126&&a.StopFloor==E&&before.Spring==null,"legacy 126m completion exact");
        var first=a.Events.Take(a.Count-1).ToArray();
        Check(first.SequenceEqual(b.Events.Take(first.Length))&&before.CartHit==now.CartHit,"all earlier physical events are bitwise-equivalent");
        var old=Contact(a,E);var newer=Contact(b,E);
        Check(!old.Open&&newer.Open&&old.X==newer.X&&old.Speed==newer.Speed&&old.Time==newer.Time,
            "same physical arrival, only a new receiving seam");
    }
    static void Coast(UpperMilestoneRoutes.Session t,int side)
    {
        var b=t.Body;var p=Contact(b,S);
        Check(t.CurrentFinish&&t.CoastFinish&&!t.SpringFinish&&t.Spring.Spent==P.None&&b.Depth==156&&b.IsOpen(F)&&
            !b.IsOpen(S)&&!p.Open&&Math.Sign(p.X-b.Stack[S].WeakShift)==side,
            "safe coast is a real 156m finish in the outer shaft, not a miss");
        Check(Math.Abs(p.X-t.Spring.CueX)<1e-10,"coasted without a hidden side correction");
    }
    static void Short(UpperMilestoneRoutes.Session t,int side)
    {
        var b=t.Body;var f=Contact(b,F);
        Check(!t.CurrentFinish&&t.Spring.Spent==P.Short&&b.Depth==150&&!f.Open&&!b.IsOpen(F)&&f.Resistance==36,
            "real short spring lands on the material between good lanes");
        Check(Math.Abs((t.Spring.CueX-f.X)*side-UpperSpringLeg.Short)<1e-10,"partial spring actually moved, without opening a wrong lane");
    }
    static double Full(UpperMilestoneRoutes.Session t,int side,UpperMilestoneRoutes c)
    {
        var b=t.Body;var s=Contact(b,S);var r=Contact(b,R);
        Check(t.CurrentFinish&&t.SpringFinish&&!t.CoastFinish&&t.Spring.Spent==P.Full&&b.Depth==174&&b.StopFloor==T&&
            b.IsOpen(E)&&b.IsOpen(F)&&b.IsOpen(S)&&b.IsOpen(R)&&!b.IsOpen(T)&&!Contact(b,T).Open,
            $"true 174m stop after entry and both dense slabs: seed {c.Stock.Seed}, side {side}, x {b.X:R}, depth {b.Depth:R}");
        Check(s.Open&&s.Resistance==24&&r.Open&&r.Resistance==18&&!s.Boosted&&!r.Boosted,"both dense slots are actual unboosted collisions");
        Check(Math.Abs((t.Spring.CueX-r.X)*side-UpperSpringLeg.Full)<1e-10,"charged spring actually crossed toward the service shaft");
        return Math.Min(TowerStack.SeamHalfWidth-Math.Abs(s.X-b.Stack[S].WeakX(2)),
            TowerStack.SeamHalfWidth-Math.Abs(r.X-b.Stack[R].WeakX(2)));
    }
    static void Main(string[] args)
    {
        Check(args.Length==0||args.SequenceEqual(new[]{"--example"}),"optional representative seed");
        bool example=args.Length==1;int seedCount=example?1:512;
        Check(UpperMilestoneRoutes.OpenSpring(false,Stock(162))==null&&
            UpperMilestoneRoutes.OpenSpring(true,TowerStack.FromSeed(162))==null,"no default launch or short recipe");
        int good=0,bad=0,safe=0,matched=0,coldCount=0,held=0,expired=0,wrongFourth=0;
        double margin=1,cueLead=99,minAccepted=99,maxAccepted=0;
        uint seed=0x44faa901;
        for(int i=0;i<seedCount;i++)
        {
            seed=example?162:unchecked(seed*1664525u+1013904223u);
            var stock=Stock(seed);var course=UpperMilestoneRoutes.OpenSpring(true,stock);
            var legacy=UpperMilestoneRoutes.OpenOnward(true,stock);
            Deck(legacy,course);
            foreach(int side in new[]{-1,1})
            {
                var old=Run(legacy,side,0,60,Gesture.Coast);
                var coast=Run(course,side,0,60,Gesture.Coast);
                SamePrefix(old,coast);matched++;Coast(coast,side);
                Coast(Run(course,side,0,24,Gesture.HeldBefore),side);held++;
                Coast(Run(course,side,0,15,Gesture.HoldPastDeadline),side);expired++;
                var wrong=Run(course,side,0,24,Gesture.IncorrectTransfer);
                Check(!wrong.Spring.Granted&&wrong.Spring.Spent==P.None&&wrong.Body.Depth==108&&!wrong.Body.IsOpen(E),
                    "no E bypass after incorrect upper transfer");wrongFourth++;
                for(int j=0;j<Offsets.Length;j++)
                {
                    int hz=Rates[(i+j+(side>0?2:0))%4];
                    double off=Offsets[j];
                    Coast(Run(course,side,off,hz,Gesture.Coast),side);safe++;
                    Short(Run(course,side,off,hz,Gesture.ReleaseShort),side);bad++;
                    var charged=Run(course,side,off,hz,Gesture.ReleaseFull,response:1.12,holdUntil:j%2==0?0:2.44);
                    margin=Math.Min(margin,Full(charged,side,course));good++;
                    double lead=Contact(charged.Body,F).Time-charged.Spring.CueTime;
                    cueLead=Math.Min(cueLead,lead);minAccepted=Math.Min(minAccepted,charged.Spring.TriggerAge);
                    maxAccepted=Math.Max(maxAccepted,charged.Spring.TriggerAge);
                    Check(charged.Spring.TriggerAge>=1.12+UpperSpringLeg.LoadTime-1e-10&&
                        charged.Spring.TriggerAge<UpperSpringLeg.Window&&lead>=2.95,"real time for human decision and loading");
                }
            }
            foreach(double x in new[]{-3,-1.2,0,1.2,3,course.Centre})
            {
                var cold=Run(course,1,x-course.Approach,60,Gesture.HeldBefore,cold:true);
                Check(cold.Body.Depth<=36&&!cold.Spring.Granted&&cold.Offers==0&&!cold.CurrentFinish,"roof or E alone doesn't reach this branch");
                coldCount++;
            }
        }
        Console.WriteLine(FormattableString.Invariant($"SPRING {seedCount} seeds, {matched} exact 126m histories; {good} real 174m full releases, {safe} safe 156m coasts, {bad} short 150m stops, {held} held-before and {expired} held-past-deadline idle coasts, {wrongFourth} bad fourth arrows refused, {coldCount} cold aims ≤36m."));
        Console.WriteLine(FormattableString.Invariant($"Load {UpperSpringLeg.LoadTime:F2}s, release window {UpperSpringLeg.Window:F2}s; actual released {minAccepted:F3}–{maxAccepted:F3}s after cue. Physical gate lead ≥{cueLead:F3}s, narrow seam margin ≥{margin:F3}m. 15/24/60/144Hz + 183ms hitches, not a native frame test."));
        Console.WriteLine($"PASS {checks} exact physical and isolation checks.");
    }
}

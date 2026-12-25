using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using DropIt;
using View=DropIt.FirstMilestone.Caption;

internal static class FirstMilestoneAudit
{
    static int checks, cold, forks;
    static double slowestWarmup;
    static void Check(bool yes,string msg){checks++;if(!yes)throw new InvalidOperationException(msg);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    enum Choice { Idle, Success, Wrong, Held, Late, Refocus }
    static void Drive(FirstMilestone.Session s,int dir,Choice choice,double delay,int hz,bool hitch)
    {
        int lost=0;
        bool sent=false;
        double wait=0,wall=0,warm=-1;
        Check(s.Body.State==Fall.Phase.Falling,"test starts with a real release");
        for(int i=0;s.Body.State==Fall.Phase.Falling&&i<16*hz;i++)
        {
            double dt=hitch&&(i%43 is 29 or 30) ? .183 : 1d/hz;
            bool focus=true;
            int k=0;
            if(choice==Choice.Held)k=dir;
            else if(choice==Choice.Late&&s.Collected&&s.Remaining<=0)k=dir;
            else if(choice==Choice.Refocus&&s.Collected&&wait>=delay)
            {
                lost++;
                focus=lost>2;
                k=lost<5||lost==6?dir:0;
                if(lost is 3 or 4)Check(s.DirectionTaken==0,"a refocused held arrow must not spend");
            }
            else if((choice is Choice.Success or Choice.Wrong)&&s.Collected&&wait>=delay&&!sent)
            {sent=true;k=choice==Choice.Wrong?-dir:dir;}
            bool wasOffered=s.Collected;
            s.Frame(dt,k,focus);
            if(focus)
            {
                wall+=dt;
                if(wasOffered)wait+=dt;
                if(warm<0&&s.Body.OpenedCount>=2)warm=wall;
            }
        }
        Check(s.Body.State==Fall.Phase.Stopped&&warm>0,"not a real starter stop");
        slowestWarmup=Math.Max(slowestWarmup,warm);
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
        for(int i=0;i<=FirstMilestone.Transition;i++)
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
    static void Proof(uint seed,int index)
    {
        var stock=Stock(seed);
        Check(FirstMilestone.Open(false,stock)==null&&FirstMilestone.Open(true,TowerStack.FromSeed(seed))==null,
            "off and older layouts must not open the preview");
        var map=FirstMilestone.Open(true,stock);
        Check(map!=null&&map.Deck.Recipe==TowerRecipe.FirstMilestoneTrial&&map.Deck.Campaign==null&&
            map.Deck[0].Equals(stock[0])&&map.Deck[1].Equals(stock[1])&&map.EntryBarrier.Rank==2,"ordinary warmups unchanged");
        // R34 is beyond 32 J max ordinary kinetic energy. With disjoint
        // physical intervals, constant X cannot clear both beams anywhere,
        // not just at the initial center or under the recommended route.
        var left=map.EntryBarrier;var right=map.TransitionBarrier;
        Check(left.SeamTo<right.SeamFrom||right.SeamTo<left.SeamFrom,"published cold limit must be physical");
        foreach(double x in ColdBreakpoints(map.Deck))
        {
            var s=map.NewSession();
            Check(s.Aim(x)&&s.Release(),"cold roof input");
            Check(!CampaignWalletEntry.Allows(new[]{"DropIt","-campaignSlice",CampaignWalletEntry.Flag},true,true,false,s.Body)&&
                !CampaignCredits.IsFull(s.Body),"neither normal wallet gate nor provider geometry accepts the preview");
            Drive(s,map.Direction,Choice.Held,0,60,false);
            Check(s.StarterCompleted&&!s.Collected&&!s.MilestoneReached&&s.DirectionTaken==0&&
                (s.Body.StopFloor is 2 or 5)&&s.Body.OpenedCount<=5&&s.Body.Depth<=36&&s.View==View.Earned,
                "cold must settle no farther than the visible milestone entry");
            cold++;
        }
        for(int j=0;j<=4;j++)
        {
            double x=map.Approach-FirstMilestone.Tolerance+j*.5*FirstMilestone.Tolerance;
            int hz=new[]{15,24,60,144}[(index+j)%4];
            var s=map.NewSession();
            Check(s.Align()&&s.Body.State==Fall.Phase.Aiming&&s.View==View.Aligned&&s.Release(),
                "explicit alignment does not launch");
            Drive(s,map.Direction,Choice.Success,0,hz,true);
            Check(s.Body.Depth==36&&s.StarterCompleted&&!s.Collected,"authentic finished starter, not entitlement from alignment");
            Check(s.Aim(x)&&s.Release(),"post-starter shared stage");
            Drive(s,map.Direction,Choice.Success,1.20,hz,true);
            Check(s.Collected&&s.DirectionTaken==map.Direction&&s.MilestoneReached&&s.View==View.Handoff&&s.FirstCueEvent>=3&&
                s.Body.Depth==48&&s.Body.StopFloor==FirstMilestone.Receiving&&s.Body.IsOpen(5)&&!s.Body.IsOpen(7)&&
                s.Body.Events.Take(s.Body.Count).All(e=>!e.Bypassed&&!e.Boosted)&&
                !CampaignCredits.Evidence(s.Body,out _,out _),
                $"verified two decks: seed={seed}, hz={hz}, x={x}, cue={s.Collected}, dir={s.DirectionTaken}, end={s.Body.Depth}, milestone={s.MilestoneReached}");
            Check(s.Retry(),"a stage handoff is not a permanent Game Over");
            s.Abort();
            Check(s.MilestoneReached&&s.Body.State==Fall.Phase.Aiming,"aborting a retake cannot reset the milestone memory");
            forks++;
        }
        if(index%8!=0)return;
        foreach(var intent in new[]{Choice.Idle,Choice.Wrong,Choice.Held,Choice.Late,Choice.Refocus})
        {
            var s=map.NewSession();
            Check(s.Release(),"cold center cast");
            Drive(s,map.Direction,Choice.Success,0,60,false);
            Check(s.Body.Depth==18&&s.StarterCompleted&&s.Align()&&s.Release(),"starter floor, then the player aligns");
            Drive(s,map.Direction,intent,.20,60,true);
            Check(s.Collected&&s.MilestoneReached==(intent==Choice.Refocus)&&s.Body.Depth==(intent==Choice.Refocus?48:36),
                "unused, wrong, held, late or focus return");
        }
        var abort=map.NewSession();
        Check(abort.Align()&&abort.Release(),"begin partial warmup");
        for(int i=0;i<60*4&&abort.Body.State==Fall.Phase.Falling;i++)abort.Frame(1d/60,0);
        Check(abort.Body.OpenedCount>=2&&abort.Body.State==Fall.Phase.Falling,"aborted run crossed physical warmup");
        abort.Abort();
        Check(!abort.StarterCompleted&&!abort.Collected&&abort.Body.State==Fall.Phase.Aiming,"an incomplete starter may not grant support");
    }

    static void Finish(FirstMilestone.Session s)
    {
        for(int i=0;i<1_000&&s.Body.State==Fall.Phase.Falling;i++)s.Frame(1d/60,0);
        Check(s.Body.State==Fall.Phase.Stopped,"real stop required");
        string result=s.View switch{
            View.Handoff=>"PRŮCHOD HOTOV! Obě desky otevřené, další kapitola je mimo náhled.",
            View.Wrong=>"Jiný směr. Zkus ještě jeden pád.",
            _=>s.StarterCompleted?"Podpora připravená na příští pád.":"Obyčejný konec pádu."};
        Console.WriteLine($"{s.Body.Depth:0.0} m. {result} Bez Cr a bez uložení.");
    }
    static void Draw(FirstMilestone.Barrier b,string label)
    {
        const double left=-3, right=3;
        var samples=Enumerable.Range(0,51).Select(i=>left+(right-left)*i/50);
        string section=new(samples.Select(x=>x>=b.SeamFrom&&x<=b.SeamTo?'·':'█').ToArray());
        Console.WriteLine($"{Fall.DepthAt(Fall.SlabY(b.Rank)),2:0} m {section}  {label} · {b.Shell}");
    }

    static int Play(uint seed)
    {
        if(Console.IsInputRedirected||Console.IsOutputRedirected)throw new InvalidOperationException("Potřebuji interaktivní terminál.");
        var m=FirstMilestone.Open(true,Stock(seed));
        var s=m.NewSession();
        Console.WriteLine($"První přechod · seed {seed} · {m.EntryBarrier.Shell} → {m.TransitionBarrier.Shell} · marker {FirstMilestone.MarkerDepth:0.00} m");
        Console.WriteLine("Řez průchodem: █ výztuha R34, · viditelná spára.");
        Draw(m.EntryBarrier,"vstup");
        Draw(m.TransitionBarrier,"příčná výztuha");
        Draw(m.ReceivingBarrier,"práh další zóny");
        while(true)
        {
            Console.WriteLine("S = označený nájezd; Enter = pustit; Esc = skončit. První skutečný stop vyslouží jeden boční impuls při sběru.");
            while(true)
            {
                var key=Console.ReadKey(true).Key;
                if(key==ConsoleKey.Escape)return 0;
                if(key==ConsoleKey.S){s.Align();Console.WriteLine("Zarovnáno, pračka stojí. Enter spustí.");}
                if(key==ConsoleKey.Enter)
                {
                    if(s.Body.State==Fall.Phase.Stopped)s.Aim(s.Body.AimX);
                    Check(s.Release(),"real explicit launch");
                    break;
                }
            }
            for(int i=0;i<1_000&&s.Body.State==Fall.Phase.Falling&&!s.Pending;i++)s.Frame(1d/60,0);
            if(s.Pending)
            {
                while(Console.KeyAvailable)Console.ReadKey(true);
                Console.WriteLine($"IMPULS! Spára {(m.Direction>0?"vpravo →":"vlevo ←")} ({FirstMilestone.Window:0.00} s).");
                var watch=Stopwatch.StartNew();
                double prev=0;
                while(s.Pending)
                {
                    Thread.Sleep(8);
                    double now=watch.Elapsed.TotalSeconds;
                    int move=0;
                    while(Console.KeyAvailable)
                    {
                        var key=Console.ReadKey(true).Key;
                        if(key==ConsoleKey.Escape)return 0;
                        move=key switch{ConsoleKey.LeftArrow=>-1,ConsoleKey.RightArrow=>1,_=>0};
                        if(move!=0)break;
                    }
                    if(now>=FirstMilestone.Window)move=0;
                    s.Frame(now-prev,move);prev=now;
                }
            }
            Finish(s);
        }
    }

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.Length==2&&args[0]=="--play")return Play(uint.Parse(args[1]));
        if(args.Any(x=>x!="--smoke"))throw new ArgumentException("Expected --smoke or --play seed.");
        int n=args.Length==1?4:256;
        uint state=0x5a17e673u;
        for(int i=0;i<n;i++)
        {
            Proof((uint)i,i);
            state^=state<<13;state^=state>>17;state^=state<<5;
            Proof(state,n+i);
        }
        Console.WriteLine($"PASS {checks} checks · {2*n} seeds · {cold} cold boundary/interval falls · {forks} earned forks over 21cm.");
        Console.WriteLine($"Worst sampled two-deck solver warmup: {slowestWarmup:0.00}s; cold ≤36m, earned route 48m. No file, Cr, campaign host or GameOver.");
        return 0;
    }
}

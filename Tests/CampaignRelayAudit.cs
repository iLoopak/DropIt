using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DropIt;

internal static class CampaignRelayAudit
{
    static int checks,cold,stockAttempts,stockGround,stockCore,sweep,complete,manual,wrong,bonus,miss;
    static double firstTwo,minLead=double.MaxValue,minResponse=double.MaxValue,maxResponse;
    static readonly int[] Rates={15,24,60,144};
    static readonly double[] Offsets={-.105,-.050,0,.050,.105};
    static void Check(bool t,string why){checks++;if(!t)throw new InvalidOperationException(why);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);

    static IEnumerable<uint> LegacySeeds()
    {
        for(uint i=0;i<128;i++)yield return i;
        uint x=0x582dcc3e;
        for(int i=0;i<128;i++){yield return x;x^=x<<13;x^=x>>17;x^=x<<5;}
    }
    static void Legacy()
    {
        var attempts=new List<int>();
        foreach(uint seed in LegacySeeds())
        {
            var tower=Stock(seed);var sim=new Fall();
            Check(sim.SetStack(tower),"original deck");
            int count=0;
            foreach(double x in new[]{0d,-3,-2.4,-1.2,0,1.2,2.4})
            {
                sim.Aim(x);Check(sim.Release(),"original release");
                sim.Tick(900);stockAttempts++;count++;
                Check(sim.State==Fall.Phase.Stopped&&!sim.DeveloperMass&&sim.PickupCount==0,"original cannot be boosted");
                if(count==1)
                {
                    if(sim.IsOpen(tower.Campaign.Ground))stockGround++;
                    if(sim.StopFloor==tower.Campaign.Core)stockCore++;
                }
                else if(sim.IsOpen(tower.Campaign.Ground)){attempts.Add(count-1);sweep++;break;}
            }
        }
        attempts.Sort();
        Check(stockAttempts==887&&stockGround==145&&stockCore==51&&sweep==256&&attempts[127]==2&&attempts[255]==4,
            "original 256-seed bypass must remain independently reproducible");
    }
    static void Inspect(CampaignRelayCourse plan,TowerStack stock)
    {
        var tower=plan.Deck;
        Check(tower.FloorCount==382&&tower.Campaign==stock.Campaign&&tower.Recipe==TowerRecipe.CampaignRelay&&
            tower.Fingerprint!=stock.Fingerprint&&tower.RouteKey==new CampaignRelayCourse(stock).Deck.RouteKey,"stable active route");
        for(int i=0;i<382;i++)
        {
            var f=tower[i];var old=stock[i];
            Check(f.Shell==old.Shell&&f.Role==old.Role&&f.Section==old.Section&&f.Style==old.Style&&
                f.Fixture==old.Fixture&&f.FixtureResistance==old.FixtureResistance&&f.FixtureX==old.FixtureX,
                "same authored rooms and physical obstacles");
            if(i<2||i==150||i>=380)Check(f.Equals(old),"warmups, ground, ceiling and curved target identical");
            if(f.Material==FloorMaterial.Braced)
                Check(f.Strong>Fall.Limit*Fall.Limit*.5&&f.WeakMask!=0&&f.Weak>0&&f.Weak<32,"no solid scripted ceiling");
        }
        int last=2;
        for(int i=0;i<plan.Count;i++)
        {
            var step=plan[i];
            Check(step.Before>=last&&step.Plane<Fall.SlabY(step.Before)&&
                tower[step.Rank].Material==FloorMaterial.Braced,"actual approach bay");
            foreach(double d in Offsets)
                foreach(double x in new[]{step.FromLeft+d,step.FromRight+d})
                {
                    Check(step.LinesUp(x)&&!tower[step.Rank].AtSeam(x),"coasting alone cannot solve the next choice");
                    int hint=step.Hint(x);
                    foreach(int k in new[]{-1,1})
                    {
                        double goal=Math.Clamp(x+k*step.Travel(x,k),-Fall.AimLimit,Fall.AimLimit);
                        Check(tower[step.Rank].AtSeam(goal)==(hint==0||k==hint),"advertised direction == real seam");
                    }
                }
            last=step.Rank;
        }
        var shells=new int[UpperPoolDemand.Kinds];var fixtures=new int[UpperPoolDemand.Fixtures];
        UpperPoolDemand.Read(tower,shells,fixtures);UpperPoolDemand.Validate(shells,fixtures);
    }
    static void Cold(CampaignRelayCourse plan)
    {
        var tower=plan.Deck;
        // Exact endpoints, neighbouring doubles, all intervening intervals,
        // both sides of fixture contacts and the usual roof-lane sweep.
        var cuts=new SortedSet<double>{-3,-2.4,-1.2,0,1.2,2.4,3,plan.Approach};
        void Cut(double x)
        {
            if(Math.Abs(x)>Fall.AimLimit)return;
            cuts.Add(x);cuts.Add(Math.BitDecrement(x));cuts.Add(Math.BitIncrement(x));
        }
        for(int rank=0;rank<=5;rank++)
        {
            var f=tower[rank];
            if(f.Fixture!=FloorFixture.None)
            {
                double d=f.Fixture==FloorFixture.Conference||f.Fixture==FloorFixture.Bistro?1.95:Fall.Edge;
                Cut(f.FixtureX-d);Cut(f.FixtureX+d);
            }
            for(int lane=0;lane<5;lane++)if(f.HasWeakLane(lane))
            {Cut(f.WeakX(lane)-TowerStack.SeamHalfWidth);Cut(f.WeakX(lane)+TowerStack.SeamHalfWidth);}
        }
        double[] all=cuts.ToArray();
        for(int i=0;i+1<all.Length;i++)cuts.Add((all[i]+all[i+1])*.5);
        var body=new Fall();Check(body.SetStack(tower),"cold deck");
        foreach(double x in cuts)
        {
            body.Aim(x);Check(body.Release(),"cold drop");
            using var run=new Fall.RelayFlight(body,plan,0);
            for(int frame=0;frame<100&&body.State==Fall.Phase.Falling;frame++)
                run.Frame(.2,frame%3-1);
            Check(body.State==Fall.Phase.Stopped&&body.StopFloor is 2 or 5&&
                body.StopFloor==tower.PredictStopFloor(x)&&body.Depth<=36&&body.IsOpen(0)&&body.IsOpen(1)&&
                !body.IsOpen(tower.Campaign.Ground)&&!body.IsOpen(tower.Campaign.CoreCeiling),"no cold route to ground");
            Check(run.Spent==0&&!CampaignCredits.Evidence(body,out _,out _),"no charge; stock wallet cannot pay");
            foreach(var h in body.Events.Take(body.Count))if(h.Floor==1)firstTwo=Math.Max(firstTwo,h.Time);
            cold++;
        }
    }

    // The full-capacity case tests reachability, not actual paid progression.
    static void Drive(CampaignRelayCourse course,double offset,int side,int hz,int fail=-1,bool noKey=false,int open=380)
    {
        var body=new Fall{HitPause=hz!=24};
        Check(body.SetStack(course.Deck),"bind");
        body.Aim(course.Approach+offset);Check(body.Release(),"manual release");
        using var run=new Fall.RelayFlight(body,course,open);
        var cues=new double[course.Count];int old=-1,lag=0;
        for(int frame=0;frame<500*hz&&body.State==Fall.Phase.Falling;frame++)
        {
            int k=0,i=run.Offer;double dt=1d/hz;
            if(i>=0)
            {
                var t=course[i];double elapsed=CampaignRelayCourse.Window-run.Remaining;
                if(old!=i){old=i;lag=0;cues[i]=run.LastCue;}
                if(lag<2&&elapsed>=.90+lag*.18){dt=.183;lag++;}
                if(elapsed+1e-10>=1.20)
                {
                    k=t.Split?side:t.Hint(body.X);
                    if(fail==i)k=noKey?0:-k;
                }
            }
            run.Frame(dt,k);
            if(k!=0)
            {
                Check(run.Spent==i+1&&run.LastPress>=1.20-1e-9&&run.LastPress<CampaignRelayCourse.Window,
                    "fresh input accepted after 1.20s despite two stalls");
                minResponse=Math.Min(minResponse,run.LastPress);maxResponse=Math.Max(maxResponse,run.LastPress);
                manual++;
            }
        }
        Check(body.State==Fall.Phase.Stopped&&run.Prove(body,open),"replay every impact");
        Check(!CampaignCredits.Evidence(body,out _,out _),"legacy evidence remains fenced");
        if(fail>=0)
        {
            Check(body.StopFloor==course[fail].Rank,"miss meets the indicated physical brace");
            if(noKey)miss++;else wrong++;
        }
        else if(open==380)
        {
            Check(body.StopFloor==381&&body.IsOpen(380)&&body.Events[body.Count-1].IsCoreTarget&&
                body.OpenedCount==381&&run.Spent==course.Count,"all 381 slabs, then a real separate core");
            int n=0;
            for(int j=0;j<body.Count&&n<course.Count;j++)
                if(body.Events[j].Floor==course[n].Rank)
                {
                    Check(body.Events[j].Open&&cues[n]>0,"every turn was collected and crossed");
                    minLead=Math.Min(minLead,body.Events[j].Time-cues[n++]);
                }
            Check(n==course.Count,"all marker-to-contact times");complete++;
        }
        else
        {
            Check(run.Refilled&&run.Spent==run.Capacity+1&&body.StopFloor==course[run.Available].Rank,
                "one extra swept turn for a real fixture");
            bonus++;
        }
        int changed=body.Count-2;
        var h=body.Events[changed];
        body.Events[changed]=new Fall.Impact(h.Floor,h.X+.1,h.Time,h.Speed,h.NominalResistance,storey:h.Storey);
        Check(!run.Prove(body,open),"a rewritten contact cannot be paid");
        body.Events[changed]=h;
        Check(!run.Prove(body,open==0?1:open-1),"wrong paid prefix");
    }
    static void Negative(CampaignRelayCourse c)
    {
        var b=new Fall();Check(b.SetStack(c.Deck),"focus deck");
        b.Aim(c.Approach);Check(b.Release(),"focus release");
        using var r=new Fall.RelayFlight(b,c,2);
        while(b.State==Fall.Phase.Falling&&r.Offer<0)r.Frame(.05,0);
        Check(r.Offer==0,"first cue");double t=b.Time;
        r.Frame(99,0,false);Check(b.Time==t&&r.Offer==0,"focus pause");
        r.Frame(.15,c.Mirror);r.Frame(.10,2);
        Check(r.Spent==0&&!b.TryPushSide(c.Mirror),"held, simultaneous and foreign input refused");
        r.Frame(.10,0);r.Frame(.10,c.Mirror);
        while(b.State==Fall.Phase.Falling)r.Frame(.13,0);
        Check(b.StopFloor==8&&r.Spent==1&&r.Prove(b,2),"one slot opens one gate");
    }
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        bool all=args.SequenceEqual(new[]{"--holdout"});
        Check(all||args.Length==0,"optional --holdout");
        int count=all?512:4;
        Legacy();
        var used=LegacySeeds().ToHashSet();
        uint seed=0x7f17a62d;
        var routes=new HashSet<ulong>();
        for(int n=0;n<count;n++)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            Check(used.Add(seed),"disjoint seed");
            var stock=Stock(seed);var c=new CampaignRelayCourse(stock);
            Inspect(c,stock);Cold(c);routes.Add(c.Deck.RouteKey);
            int hz=Rates[n%4];
            foreach(int side in new[]{-1,1})foreach(double d in Offsets)Drive(c,d,side,hz);
            Drive(c,0,-1,hz,0);Drive(c,0,1,hz,1,true);
            int f=2+n%(c.Count-2);if(c[f].Split)f--;
            Drive(c,.105,-1,hz,f);Drive(c,-.105,1,hz,f,true);
            for(int i=1;i<c.Count-2;i++)
            {
                if(c[i].BonusSide==0)continue;
                Drive(c,0,c[i].BonusSide,hz,open:c[i].Rank);
                break;
            }
            Negative(c);
        }
        Check(routes.Count==count&&firstTwo<3.25&&minLead>2.20,"different routes, real warmups, physical reaction time");
        Console.WriteLine($"Legacy: {stockAttempts} drops, centre {stockGround}/256 ground, {stockCore}/256 core; fixed sweep {sweep}/256 ground.");
        Console.WriteLine($"Relay: {count} seeds, {cold} cold casts <=36m, 0 to ground or core. Two decks by {firstTwo:F3}s.");
        Console.WriteLine($"Full rack: {complete} proven core routes, {wrong} wrong, {miss} missed; {bonus} fixture shortcuts.");
        Console.WriteLine($"21 cm band, 15/24/60/144Hz; {manual} fresh decisions {minResponse:F3}–{maxResponse:F3}s. Shortest physical lead {minLead:F3}s.");
        Console.WriteLine($"PASS {checks} checks. No human timing, no production account, no Unity.");
        return 0;
    }
}

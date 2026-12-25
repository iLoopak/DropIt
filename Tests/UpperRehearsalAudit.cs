using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DropIt;
using Change=DropIt.UpperRoutesInput.Change;
using Intent=DropIt.FirstMilestoneLaunch.Intent;

internal static class UpperRehearsalAudit
{
    const double Dt=1d/60;
    const int Budget=20;
    static readonly int[] Depths={48,90,126,156,174};
    static readonly int[] Rates={15,24,60,144};
    static int checks;
    static void Check(bool yes,string fact){checks++;if(!yes)throw new InvalidOperationException(fact);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static UpperMilestoneRoutes Course(uint seed)=>UpperMilestoneRoutes.OpenRehearsal(true,Stock(seed));
    static FirstMilestoneKeys Drop()=>new FirstMilestoneKeys(drop:true,held:true);
    static FirstMilestoneKeys Aim()=>new FirstMilestoneKeys(align:true,held:true);
    static FirstMilestoneKeys Retry()=>new FirstMilestoneKeys(retry:true,held:true);
    static FirstMilestoneKeys Arrow(int d)=>new FirstMilestoneKeys(arrow:d,held:d!=0);
    static Change Step(UpperRoutesInput i,FirstMilestoneKeys k=default,double dt=Dt,bool e=false,bool t=false,bool focused=true)
        =>i.Step(dt,focused,false,k,e,t);
    static void Until(UpperRoutesInput i,Func<UpperMilestoneRoutes.Session,bool> done)
    {
        for(int j=0;j<6000&&i.Session.Body.State==Fall.Phase.Falling&&!done(i.Session);j++)Step(i);
        Check(done(i.Session),"expected actual event through user input adapter");
    }
    static UpperRoutesInput Warm(UpperMilestoneRoutes c)
    {
        var i=new UpperRoutesInput(c);var s=i.Session;
        Check(i.Step(Dt,true,true,Drop())==Change.None&&s.Body.State==Fall.Phase.Aiming,"splash hasn't released");
        Step(i);Check(Step(i,Drop())==Change.Drop,"explicit roof release");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.StarterDone&&s.Body.Depth==18,"warmup actual");
        Step(i);Check(Step(i,t:true)==Change.None,"just T before any proved input never starts");
        return i;
    }
    static void AssertNoReceipt(Fall b)
    {
        Check(!CampaignCredits.IsFull(b)&&!CampaignCredits.Evidence(b,out _,out _)&&
            !CampaignWalletEntry.Allows(new[]{"DropIt","-campaignSlice",CampaignWalletEntry.Flag},true,true,false,b),
            "rehearsal cannot mint credit or attach to a wallet");
    }
    static void LaunchPolicy()
    {
        string f=UpperRoutesLaunch.RehearsalFlag;
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",f,"-reducedMotion","-screen-width","498"},true)==Intent.Open&&
            UpperRoutesLaunch.WantsRehearsal(new[]{"DropIt",f})&&
            !UpperRoutesLaunch.WantsRehearsal(new[]{"DropIt",UpperRoutesLaunch.SpringFlag})&&
            UpperRoutesLaunch.Select(Array.Empty<string>(),true)==Intent.Off,"exact standalone desktop and safe default");
        foreach(string other in new[]{f,UpperRoutesLaunch.Flag,UpperRoutesLaunch.TransferFlag,UpperRoutesLaunch.SpringFlag,
            FirstMilestoneLaunch.Flag,"-campaignWalletPilot","-campaignSlice","-layoutSeed"})
            Check(UpperRoutesLaunch.Select(new[]{"DropIt",f,other},true)==Intent.Refuse,"not combinable");
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",f+"=1"},true)==Intent.Refuse&&
            UpperRoutesLaunch.Select(new[]{"DropIt",f},false)==Intent.Refuse&&
            UpperMilestoneRoutes.OpenRehearsal(false,Stock(162))==null&&
            UpperMilestoneRoutes.OpenRehearsal(true,TowerStack.FromSeed(162))==null,"not available by implied opt-in or invalid deck");
    }
    static void Start(UpperRoutesInput i)
    {
        Check(Step(i,Aim())==Change.Aim,"manual trial still uses S");
        Step(i);Check(Step(i,Drop())==Change.Drop,"explicit second drop");
    }
    static void Manual(UpperRoutesInput i,int p,int d,double delay=.32)
    {
        Until(i,t=>t.CurrentOffer==p);
        while(i.Session.OfferWindow-i.Session.Remaining+1e-10<delay)Step(i);
        Step(i,Arrow(d));Step(i);
    }
    static void Proof(uint seed,int side)
    {
        var c=Course(seed);var i=Warm(c);var s=i.Session;
        var legacy=UpperMilestoneRoutes.OpenSpring(true,c.Stock);
        Check(legacy.NewSession().Memory==null&&c.Deck.Fingerprint==legacy.Deck.Fingerprint&&
            c.Deck.RouteKey==legacy.Deck.RouteKey&&c.Deck.FloorCount==CampaignFull.FloorCount,
            "no new contact geometry, no memory in the old 174m option");
        Start(i);
        Manual(i,0,c.Direction);
        Check(s.Memory.Learned==0,"accepted command alone is not certified");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==54&&s.Memory.Learned==1,"only the genuinely cleared first gate learned");
        var first=s.Body.Events.Take(s.Body.Count).Where(h=>h.Storey<=FirstMilestone.Transition).ToArray();
        Check(Step(i,t:true)==Change.Drop&&s.Body.Depth==0&&s.Body.Count==0&&s.Memory.Playing,
            "T restarts from the actual roof, and only by explicit request");
        Until(i,t=>t.CurrentOffer==1);
        Check(s.Memory.UsedReplay(0)&&s.Used(0)==c.Direction&&s.Body.Events.Take(first.Length).SequenceEqual(first),
            "replayed actual contacts match the original successful 48m crossing");
        Step(i);
        Check(!s.Memory.Playing&&s.Memory.HandedBack&&s.Used(1)==0,"handoff before the first unproven input");
        Manual(i,1,side);
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==78&&s.Memory.Learned==2&&s.Used(2)==0,"real second route learned at next structural stop, no invented third action");
        Check(Step(i,Retry())==Change.Drop&&!s.Memory.Playing,"R remains fully manual even with a learned path");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==36&&s.Memory.Learned==2&&s.Used(0)==0&&!s.Memory.UsedReplay(0),
            "manual miss is physical and doesn't overwrite learned route");
        Check(Step(i,t:true)==Change.Drop,"can explicitly rehearse again");
        Until(i,t=>t.CurrentOffer==0);
        double rem=s.Remaining;Step(i,focused:false);
        Check(s.Remaining==rem&&s.Used(0)==0,"focus pause introduces no replay or advance");
        Step(i,Arrow(2));Step(i,Arrow(c.Direction));Step(i);
        Check(!s.Memory.Playing&&s.Memory.TookOver&&s.Used(0)==0,"real input takes over, held chord isn't a fresh arrow");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==36,"no hidden automatic fallback after takeover");
        Check(Step(i,t:true)==Change.Drop,"new explicit replay after stop");
        Until(i,t=>t.CurrentOffer==2);
        Manual(i,2,-side);
        Manual(i,3,side,1.20);
        Until(i,t=>t.Spring.Granted);
        Check(s.Memory.UsedReplay(0)&&s.Memory.UsedReplay(1)&&!s.Memory.UsedReplay(2)&&!s.Memory.UsedReplay(3)&&
            s.Memory.Learned==2&&s.Spring.Spent==UpperSpringLeg.Power.None,"only two earned cues auto-replayed; no spring automation");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.CoastFinish&&s.Body.Depth==156&&s.Memory.Learned==4,"a real fresh 126m approach earns the complete earlier prefix");
        AssertNoReceipt(s.Body);
        Check(Step(i,t:true)==Change.Drop,"learned full prefix can be replayed");
        Until(i,t=>t.Spring.Granted);
        Check(s.Spring.Available&&!s.Spring.Loading&&s.Spring.Spent==UpperSpringLeg.Power.None&&
            !s.Memory.Playing&&s.Memory.HandedBack,"even a full replay hands back at the actual service decision");
        for(int j=0;j<54;j++)Step(i,e:true);
        Check(s.Spring.Loaded,"E loads through the shared real input adapter");
        Step(i);Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.SpringFinish&&s.Body.Depth==174&&s.Memory.Learned==4,"real optional 174m route still requires manual spring release");
        AssertNoReceipt(s.Body);
        var fresh=Warm(c);
        Check(fresh.Session.Memory.Learned==0&&Step(fresh,t:true)==Change.None,"no previously learned route in a new player session");
    }

    // Pair keyed decisions on seed, offset, attempt and cue, not on how many
    // calls either arm performs. These explicit toy distributions are not
    // measured players or RDP data; model output is conditional on them.
    sealed record Player(string Name,double Reaction,double Spread,double ViewDelay,double Miss,double Wrong,double AimMiss,double Short,double SpringSkip);
    static readonly Player[] Players={
        new("steady",.22,.84,.05,.07,.07,.04,.10,.10),
        new("learning",.40,1.04,.10,.15,.13,.11,.21,.21),
        new("slow link, synthetic",.57,1.17,.23,.13,.12,.08,.23,.20)
    };
    sealed class Results
    {
        public readonly int[] First=new int[Depths.Length], Stopped=new int[29], RepeatedKeys=new int[4];
        public readonly double[] FirstTime=new double[Depths.Length];
        public int Attempts,ReplayAttempts,Auto,Manual,UnrehearsedLoss,SpringStops,FocusHitches;
    }
    static double U(uint seed,int attempt,int cue,int tag)
    {
        ulong z=(ulong)seed|((ulong)(uint)attempt<<32);
        z=unchecked(z+((ulong)(cue+13)*0x9E3779B97F4A7C15UL)+((ulong)tag*0xD1B54A32D192ED03UL));
        z=unchecked((z^(z>>30))*0xBF58476D1CE4E5B9UL);
        z=unchecked((z^(z>>27))*0x94D049BB133111EBUL);
        return ((z^(z>>31))>>11)*(1d/(1UL<<53));
    }
    static Results Played(uint seed,Player p,bool assisted,double replayShare=1)
    {
        var c=Course(seed);var i=Warm(c);var s=i.Session;var r=new Results();
        double time=s.Body.Time;
        int previous=0;
        for(int attempt=1;attempt<=Budget;attempt++)
        {
            int hz=Rates[(int)(unchecked(seed+(uint)attempt)%(uint)Rates.Length)];
            double d=1d/hz;
            bool replay=assisted&&s.Memory.Learned>0&&U(seed,attempt,0,12)<replayShare;
            int already=s.Memory.Learned;
            if(replay)
            {
                Check(Step(i,dt:d,t:true)==Change.Drop&&s.Body.Depth==0,"ordinary T entry, not injected");
                r.ReplayAttempts++;
            }
            else
            {
                Check(Step(i,Aim(),d)==Change.Aim,"ordinary S entry");
                Step(i,dt:d);
                if(U(seed,attempt,0,9)<p.AimMiss)
                {
                    var nudge=new FirstMilestoneKeys(aimAxis:U(seed,attempt,0,10)<.5?-1:1,held:true);
                    Step(i,nudge,.055);
                    Step(i,dt:d);
                }
                Check(Step(i,Drop(),d)==Change.Drop,"ordinary Space entry");
            }
            time+=1.75; // explicit assumed restart/decision overhead, not a human measurement
            var fired=new bool[4];var arrived=new double[4];Array.Fill(arrived,-1);
            double frameAge=0, springSeen=-1,springSince=-1;
            bool springStarted=false,springFinished=false;
            for(int frame=0;frame<60*hz&&s.Body.State==Fall.Phase.Falling;frame++)
            {
                double dt=(frame+attempt*7)%167==63?.183:d;
                if(dt==.183)r.FocusHitches++;
                int cue=s.CurrentOffer,key=0;
                if(cue>=0)
                {
                    if(arrived[cue]<0)arrived[cue]=frameAge;
                    bool automatic=s.Memory.Borrows(cue);
                    double lag=p.Reaction+p.ViewDelay+U(seed,attempt,cue,1)*p.Spread;
                    if(!automatic&&!fired[cue]&&frameAge-arrived[cue]>=lag)
                    {
                        fired[cue]=true;
                        if(U(seed,attempt,cue,2)>=p.Miss)
                        {
                            int split=U(seed,0,1,4)<.5?-1:1;
                            key=cue switch {0=>c.Direction,1=>split,2=>s.ReturnDirection,_=>s.OutboundDirection};
                            if(U(seed,attempt,cue,3)<p.Wrong&&cue!=1)key=-key;
                            if(key!=0){r.Manual++;if(cue<already)r.RepeatedKeys[cue]++;}
                        }
                    }
                }
                var e=s.Spring;
                bool spring=false;
                if(e.Available)
                {
                    if(springSeen<0)springSeen=frameAge;
                    double lag=p.Reaction*.8+p.ViewDelay+U(seed,attempt,4,1)*p.Spread*.70;
                    if(!springStarted&&frameAge-springSeen>=lag&&U(seed,attempt,4,2)>=p.SpringSkip)
                    {springStarted=true;springSince=frameAge;}
                    if(springStarted&&!springFinished)
                    {
                        bool shortEarly=U(seed,attempt,4,3)<p.Short;
                        if(shortEarly&&frameAge-springSince>.30||!shortEarly&&e.Loaded&&frameAge-springSince>.88)
                            springFinished=true;
                        spring=!springFinished;
                    }
                }
                Step(i,Arrow(key),dt,spring);
                frameAge+=dt;
            }
            Check(s.Body.State==Fall.Phase.Stopped&&s.Body.Depth<=174,"bounded attempt in actual solver");
            time+=frameAge;
            r.Attempts++;
            r.Stopped[s.Body.StopFloor]++;
            for(int j=0;j<4;j++)if(s.Memory.UsedReplay(j))r.Auto++;
            if(s.Body.Depth<=78&&already>0&&s.Memory.Learned==previous)r.UnrehearsedLoss++;
            if(s.Body.Depth==150)r.SpringStops++;
            previous=s.Memory.Learned;
            for(int q=0;q<Depths.Length;q++)
                if(r.First[q]==0&&s.Body.Depth>=Depths[q])
                {r.First[q]=attempt;r.FirstTime[q]=time;}
            if(r.First[^1]>0)break;
            Step(i,dt:d);
        }
        AssertNoReceipt(s.Body);
        return r;
    }
    static uint[] Seeds(uint x,int n)
    {
        var a=new uint[n];for(int i=0;i<n;i++)a[i]=x=unchecked(x*1664525u+1013904223u);
        return a;
    }
    static string Percentile(IEnumerable<int> xs,double fraction)
    {
        var a=xs.OrderBy(x=>x==0?int.MaxValue:x).ToArray();int value=a[(int)Math.Ceiling(a.Length*fraction)-1];
        return value==0?">"+Budget:value.ToString(CultureInfo.InvariantCulture);
    }
    static string MedianTime(IEnumerable<double> xs)
    {
        var a=xs.Where(t=>t>0).OrderBy(t=>t).ToArray();
        return a.Length==0?"—":a[a.Length/2].ToString("F1",CultureInfo.InvariantCulture);
    }
    static void Report(Results[] a,string label)
    {
        foreach(var (depth,j) in Depths.Select((x,i)=>(x,i)))
            Console.WriteLine($"{label},{depth}m,reach={a.Count(x=>x.First[j]>0)}/{a.Length},attemptP50={Percentile(a.Select(x=>x.First[j]),.5)},"+
                $"attemptP90={Percentile(a.Select(x=>x.First[j]),.9)},reachedOnlyModelSecondsP50={MedianTime(a.Select(x=>x.FirstTime[j]))}");
        var repeated=string.Join("/",Enumerable.Range(0,4).Select(k=>a.Sum(x=>x.RepeatedKeys[k])));
        var stops=string.Join("/",new[]{2,5,8,12,17,24,25,28}.Select(k=>$"{Fall.DepthAt(Fall.SlabY(k)):0}m:{a.Sum(x=>x.Stopped[k])}"));
        Console.WriteLine($"{label},attempts={a.Sum(x=>x.Attempts)},T={a.Sum(x=>x.ReplayAttempts)},auto={a.Sum(x=>x.Auto)},manual={a.Sum(x=>x.Manual)},"+
            $"already-learned manual presses by cue={repeated},repeated early failures={a.Sum(x=>x.UnrehearsedLoss)},stops={stops}");
    }
    static void Cohort(string label,uint start,int count)
    {
        uint[] seeds=Seeds(start,count);
        foreach(var p in Players)
        {
            var a=seeds.Select(s=>Played(s,p,false)).ToArray();
            var b=seeds.Select(s=>Played(s,p,true)).ToArray();
            string name=label+" "+p.Name;
            Report(a,name+" manual");Report(b,name+" T replay");
            Check(a.Select(x=>x.First[0]).SequenceEqual(b.Select(x=>x.First[0])),
                "first 48m result must be identical without an already witnessed 48m prefix");
            Check(b.Count(x=>x.First[^1]>0)>=a.Count(x=>x.First[^1]>0)&&b.Sum(x=>x.Auto)>0&&
                b.Sum(x=>x.RepeatedKeys.Sum())<a.Sum(x=>x.RepeatedKeys.Sum()),
                "tested improvement must not hide a regression in the declared population");
        }
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Check(args.Length==0||args.SequenceEqual(new[]{"--holdout"}),"optional bench");
        LaunchPolicy();
        foreach(uint s in new[]{162u,163u,0xa48bf7a3u,0xaa2e1544u})
            foreach(int side in new[]{-1,1})Proof(s,side);
        Console.WriteLine("Fixed model: 20-attempt cap, 1.75s assumed restart think time, shadow input delays only, not human or RDP data.");
        foreach(var p in Players)Console.WriteLine(FormattableString.Invariant($"PROFILE {p.Name}: response={p.Reaction}+U*{p.Spread}s; display={p.ViewDelay}s; omit={p.Miss:P0}; wrong={p.Wrong:P0}; misalign={p.AimMiss:P0}; short E={p.Short:P0}; skip E={p.SpringSkip:P0}."));
        if(args.Length>0)
        {
            Cohort("holdout",0x8946dea5u,192);
            var fixedAim=Players[1] with{Name="learning, no aim misses",AimMiss=0};
            var seeds=Seeds(0x753acf46u,96);
            var a=seeds.Select(s=>Played(s,fixedAim,false)).ToArray();
            var b=seeds.Select(s=>Played(s,fixedAim,true,replayShare:.50)).ToArray();
            Report(a,"sensitivity always S, manual");
            Report(b,"sensitivity always S, T on half of eligible attempts");
            Check(b.Count(x=>x.First[^1]>0)>=a.Count(x=>x.First[^1]>0)&&b.Sum(x=>x.Attempts)<a.Sum(x=>x.Attempts),
                "advantage persists with no roof mistakes and partial uptake in the declared sensitivity sample");
        }
        else Cohort("check",0xacc631b3u,48);
        Console.WriteLine($"PASS {checks} exact physical/user ingress/pacing checks.");
    }
}

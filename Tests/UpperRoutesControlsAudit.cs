using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using DropIt;
using Change=DropIt.UpperRoutesInput.Change;
using Loaded=DropIt.FirstMilestoneLaunch.Intent;

internal static class UpperRoutesControlsAudit
{
    const double Dt=1d/60;
    static int checks;
    static void Check(bool yes,string fact){checks++;if(!yes)throw new InvalidOperationException(fact);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static UpperMilestoneRoutes Course(uint seed)=>UpperMilestoneRoutes.Open(true,Stock(seed));
    static FirstMilestoneKeys Drop()=>new FirstMilestoneKeys(drop:true,held:true);
    static FirstMilestoneKeys Align()=>new FirstMilestoneKeys(align:true,held:true);
    static FirstMilestoneKeys Retry()=>new FirstMilestoneKeys(retry:true,held:true);
    static FirstMilestoneKeys Arrow(int d)=>new FirstMilestoneKeys(held:d!=0,arrow:d);
    static void Step(UpperRoutesInput input,FirstMilestoneKeys keys=default,double dt=Dt,bool focus=true)=>input.Step(dt,focus,false,keys);
    static void Until(UpperRoutesInput input,Func<UpperMilestoneRoutes.Session,bool> stop,FirstMilestoneKeys during=default)
    {
        var state=input.Session;
        for(int i=0;i<2000&&state.Body.State==Fall.Phase.Falling&&!stop(state);i++)Step(input,during);
        Check(stop(state),"native ingress reached its expected true cue or floor contact");
    }
    static void Flags()
    {
        string up=UpperRoutesLaunch.Flag,old=FirstMilestoneLaunch.Flag;
        Check(UpperRoutesLaunch.Select(null,true)==Loaded.Off,"unknown args disabled");
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",old},true)==Loaded.Off&&
            FirstMilestoneLaunch.Select(new[]{"DropIt",old},true)==Loaded.Open,"old launch kept");
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",up},true)==Loaded.Open&&
            FirstMilestoneLaunch.Select(new[]{"DropIt",up},true)==Loaded.Off,"new launch has its own opt-in");
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",up,"-screen-width","498","-screen-height","366","-noShake","-reducedMotion"},true)==Loaded.Open,"ordinary compact and access flags");
        foreach(string conflict in new[]{old,old+"=1",up,"-campaignWalletPilot","-campaignCore51PublicPilot","-campaignSlice",
            "-campaignServicePilot","-campaignRazPilot","-campaignServicePractice","-layoutSeed","-devInfiniteMass","-inkStoryPrelude"})
            Check(UpperRoutesLaunch.Select(new[]{"DropIt",up,conflict},true)==Loaded.Refuse,"no flags can cross between profiles: "+conflict);
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",up},false)==Loaded.Refuse,"development run isn't a release opt-in");
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",up+"=1"},true)==Loaded.Refuse,"explicit only");
        Check(UpperMilestoneRoutes.Open(false,Stock(162))==null&&
            UpperMilestoneRoutes.Open(true,TowerStack.FromSeed(162))==null,"can't get recipe without approval or correct physical map");
    }
    static UpperRoutesInput Warm(uint seed)
    {
        var course=Course(seed);
        var poolShells=new int[UpperPoolDemand.Kinds];var poolFixtures=new int[UpperPoolDemand.Fixtures];
        UpperPoolDemand.Read(course.Deck,poolShells,poolFixtures);UpperPoolDemand.Validate(poolShells,poolFixtures);
        Check(poolShells.Sum()>0&&poolFixtures.Sum()>0,"actual streamed art pool request fits budgets");
        var input=new UpperRoutesInput(course);var s=input.Session;
        Check(input.Step(Dt,true,true,Drop())==Change.None&&s.Body.State==Fall.Phase.Aiming,"title never launches the washer");
        Check(input.Step(Dt,true,false,Drop())==Change.None&&s.Body.State==Fall.Phase.Aiming,"held splash key cannot carry through");
        Step(input);Check(input.Step(Dt,true,false,Drop())==Change.Drop,"separate drop command");
        Until(input,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==18&&s.StarterDone&&s.Body.OpenedCount==2&&s.Offers==0,"completed warmup has no ring or instant gift");
        var together=new FirstMilestoneKeys(align:true,drop:true,held:true);
        Check(input.Step(Dt,true,false,together)==Change.Aim&&s.Body.State==Fall.Phase.Aiming&&s.Body.Time==0,"alignment cannot launch");
        Step(input);Check(input.Step(Dt,true,false,Drop())==Change.Drop,"explicit second launch after S");
        return input;
    }
    static void Proof(uint seed,int choose)
    {
        var course=Course(seed);var i=Warm(seed);var s=i.Session;
        Until(i,t=>t.CurrentOffer==0);Step(i,Arrow(course.Direction));Step(i);
        Until(i,t=>t.CurrentOffer==1);
        double remain=s.Remaining;
        Step(i,Arrow(choose),.183,false);
        Check(s.Remaining==remain&&s.Used(1)==0,"Focus loss cannot spend a pickup or run out its clock");
        Step(i,Arrow(choose));Step(i,Arrow(2));Step(i,Arrow(choose));
        Check(s.Used(1)==0,"held arrow or multi-key state is not a new command");
        Step(i);Step(i,Arrow(choose));Step(i);
        Until(i,t=>t.CurrentOffer==2);
        Check(s.Used(1)==choose&&s.ReturnDirection==-choose&&s.CartHit==(choose==course.CartSide),"test reached correct physical fork and cart state");
        Step(i,Arrow(-choose));Step(i);Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.CurrentFinish&&s.Body.Depth==90&&s.Offers==3&&s.Used(2)==-choose&&s.Body.IsOpen(UpperMilestoneRoutes.Merge)&&
            !s.Body.IsOpen(UpperMilestoneRoutes.Receiving),"two fresh choices make a real bounded handoff");
        Check(!CampaignCredits.IsFull(s.Body)&&!CampaignCredits.Evidence(s.Body,out _,out _),"successful run still cannot mint a receipt");
        bool done=s.CartHit;Check(inputCart(s)==done,"actual prior contact controls the cart presentation readout");
        Check(i.Step(Dt,true,false,Retry())==Change.Drop&&!s.CartHit&&!s.CurrentFinish,"retry clears previous contact and handoff");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==36&&s.Offers==1&&!s.CurrentFinish,"left alone, the repeat stops on the original first transition");
        Check(i.Step(Dt,true,false,Drop())==Change.Aim&&s.Body.State==Fall.Phase.Aiming,"stop space withdraws first, no instant launch");
        var leave=new FirstMilestoneKeys(exit:true,held:true);
        Check(i.Step(Dt,true,false,leave)==Change.Exit&&s.StarterDone&&!s.CartHit&&!s.CurrentFinish,"leave only abandons isolated state");
    }
    static bool inputCart(UpperMilestoneRoutes.Session s)=>s.Body.Events.Take(s.Body.Count).Any(e=>e.IsFixture&&e.Storey==UpperMilestoneRoutes.Cart&&e.Open);
    static int Play(uint seed)
    {
        if(Console.IsInputRedirected||Console.IsOutputRedirected)throw new InvalidOperationException("Spusť v interaktivním terminálu.");
        var course=Course(seed);var i=new UpperRoutesInput(course);var s=i.Session;
        Console.WriteLine("Zkouška tras · skutečný průlet. Mezerník/Enter = pustit, S = zarovnat, R = znovu, Esc = konec.");
        Console.WriteLine("54 m rozbočovač · 78 m svod · 90 m pevný strop. Bez odměn a bez ukládání.");
        Step(i);
        while(true)
        {
            Console.WriteLine(s.StarterDone?"STŘECHA · S zarovná, Enter pustí.":"STŘECHA · Pusť pračku, první dvě patra jsou průjezdná.");
            while(s.Body.State!=Fall.Phase.Falling)
            {
                var key=Console.ReadKey(true).Key;
                if(key==ConsoleKey.Escape)return 0;
                if(key==ConsoleKey.S){Step(i,Align());Console.WriteLine("ZAROVNÁNO · pračka zatím visí.");}
                if(key==ConsoleKey.R)Step(i,Retry());
                if(key is ConsoleKey.Spacebar or ConsoleKey.Enter)Step(i,Drop());
                Step(i);
            }
            var clock=Stopwatch.StartNew();double prior=0;
            int last=-1;
            while(s.Body.State==Fall.Phase.Falling)
            {
                int p=s.CurrentOffer;
                if(p>=0&&p!=last)
                {
                    while(Console.KeyAvailable)Console.ReadKey(true);
                    if(p==0)Console.WriteLine(course.Direction>0?"IMPULS! RIGHT":"IMPULS! LEFT");
                    if(p==1)Console.WriteLine(course.CartSide>0?"ROZBOČOVAČ! LEFT čistá cesta / RIGHT vozík":"ROZBOČOVAČ! LEFT vozík / RIGHT čistá cesta");
                    if(p==2)Console.WriteLine(s.ReturnDirection>0?"SVOD! RIGHT dovnitř":"SVOD! LEFT dovnitř");
                    last=p;
                }
                int direction=0;
                while(Console.KeyAvailable)
                {
                    var key=Console.ReadKey(true).Key;
                    if(key==ConsoleKey.Escape)return 0;
                    if(key==ConsoleKey.LeftArrow)direction=-1;
                    if(key==ConsoleKey.RightArrow)direction=1;
                }
                Thread.Sleep(9);
                double now=clock.Elapsed.TotalSeconds;
                Step(i,Arrow(direction),now-prior);prior=now;
            }
            Console.WriteLine(FormattableString.Invariant($"{s.Body.Depth:0} m · {(s.CurrentFinish?"PRŮJEZD HOTOV!":"Skutečné zastavení.")} {(s.CartHit?"Vozík zasažen.":"Bez zásahu vozíku.")}"));
        }
    }
    static void Main(string[] args)
    {
        if(args.Length==2&&args[0]=="--play"&&uint.TryParse(args[1],NumberStyles.None,CultureInfo.InvariantCulture,out uint seed))
        {Environment.ExitCode=Play(seed);return;}
        Check(args.Length==0,"unknown argument");Flags();
        foreach(uint s in new[]{162u,163u,0x927ee819u,0xa0e905e2u})foreach(int side in new[]{-1,1})Proof(s,side);
        Console.WriteLine($"PASS {checks} exact ingress assertions over both branches, focus/held keys, actual cart and streamed art bounds. No Unity launch or save.");
    }
}

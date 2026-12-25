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
    static void Step(UpperRoutesInput input,FirstMilestoneKeys keys=default,double dt=Dt,bool focus=true,bool spring=false)=>
        input.Step(dt,focus,false,keys,spring);
    static void Until(UpperRoutesInput input,Func<UpperMilestoneRoutes.Session,bool> stop,FirstMilestoneKeys during=default)
    {
        var state=input.Session;
        for(int i=0;i<2000&&state.Body.State==Fall.Phase.Falling&&!stop(state);i++)Step(input,during);
        Check(stop(state),"native ingress reached its expected true cue or floor contact");
    }
    static void Flags()
    {
        string up=UpperRoutesLaunch.Flag,old=FirstMilestoneLaunch.Flag,transfer=UpperRoutesLaunch.TransferFlag,spring=UpperRoutesLaunch.SpringFlag;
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
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",transfer,"-reducedMotion","-screen-width","498"},true)==Loaded.Open&&
            UpperRoutesLaunch.WantsTransfer(new[]{"DropIt",transfer})&&!UpperRoutesLaunch.WantsTransfer(new[]{"DropIt",up})&&
            !UpperRoutesLaunch.WantsTransfer(Array.Empty<string>()),"transfer only under its standalone exact flag");
        foreach(string conflict in new[]{old,up,transfer,transfer+"=1","-campaignSlice","-campaignWalletPilot","-campaignServicePractice"})
            Check(UpperRoutesLaunch.Select(new[]{"DropIt",transfer,conflict},true)==Loaded.Refuse,"transfer cannot be layered: "+conflict);
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",transfer+"=1"},true)==Loaded.Refuse&&
            UpperRoutesLaunch.Select(new[]{"DropIt",transfer},false)==Loaded.Refuse,"no invalid or nonrelease transfer");
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",spring,"-reducedMotion","-screen-height","366"},true)==Loaded.Open&&
            UpperRoutesLaunch.WantsSpring(new[]{"DropIt",spring})&&!UpperRoutesLaunch.WantsSpring(new[]{"DropIt",transfer})&&
            !UpperRoutesLaunch.WantsSpring(Array.Empty<string>()),"private spring only under explicit exact flag");
        foreach(string other in new[]{old,up,transfer,spring,spring+"=yes","-campaignSlice","-campaignWalletPilot","-campaignServicePilot"})
            Check(UpperRoutesLaunch.Select(new[]{"DropIt",spring,other},true)==Loaded.Refuse,"spring and other modes may not stack: "+other);
        Check(UpperRoutesLaunch.Select(new[]{"DropIt",spring+"=1"},true)==Loaded.Refuse&&
            UpperRoutesLaunch.Select(new[]{"DropIt",spring},false)==Loaded.Refuse,"invalid or debug spring refused");
        Check(UpperMilestoneRoutes.Open(false,Stock(162))==null&&
            UpperMilestoneRoutes.Open(true,TowerStack.FromSeed(162))==null,"can't get recipe without approval or correct physical map");
    }
    static UpperRoutesInput Warm(uint seed,bool transfer=false,bool spring=false)
    {
        var course=spring?UpperMilestoneRoutes.OpenSpring(true,Stock(seed)):
            transfer?UpperMilestoneRoutes.OpenOnward(true,Stock(seed)):Course(seed);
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
        var waiting=UpperRoutesStamp.Read(s);
        Check(waiting.Pending&&waiting.Number==2&&waiting.Outcome==null,"focus or held arrow never fakes an accepted stamp");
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
    // Exercise the same label projection the IMGUI repaint uses. These are
    // requested text states, NOT measured rendered frames or RDP response.
    static void CheckStamps()
    {
        int runs=0,commands=0,expired=0;
        double minEcho=double.PositiveInfinity,minExpiry=double.PositiveInfinity;
        Check(!UpperRoutesStamp.Read(null).Visible,"no stamp on refusal");
        foreach(uint seed in new[]{162u,163u})
        foreach(int side in new[]{-1,1})
        foreach(int hz in new[]{15,24,60,144})
        foreach(double delay in new[]{0,1.20})
        foreach(int skip in new[]{-1,0,1,2})
        {
            var input=Warm(seed);var run=input.Session;
            int[] arrows={Course(seed).Direction,side,-side};
            double dt=1d/hz,echo=0;int last=0;
            Check(!UpperRoutesStamp.Read(run).Visible,"no advance credit on release");
            for(int frame=0;frame<60*hz&&run.Body.State==Fall.Phase.Falling;frame++)
            {
                int p=run.CurrentOffer;
                bool send=p>=0&&p!=skip&&UpperMilestoneRoutes.Window-run.Remaining+1e-10>=delay;
                Step(input,send?Arrow(arrows[p]):default,dt);
                var stamp=UpperRoutesStamp.Read(run);
                if(last!=0&&(stamp.Number!=last||!stamp.Visible))
                {
                    if(last==skip+1)minExpiry=Math.Min(minExpiry,echo);
                    else minEcho=Math.Min(minEcho,echo);
                    last=0;echo=0;
                }
                if(run.Body.State!=Fall.Phase.Falling||run.Offers==0)
                {
                    Check(!stamp.Visible&&stamp.Title==null&&stamp.Outcome==null,"no carry to stop or a new attempt");
                    continue;
                }
                Check(stamp.Visible&&stamp.Number==run.Offers&&stamp.Title.Contains($"SEBRÁNO {run.Offers}/3"),
                    "only the latest genuine pickup is acknowledged");
                Check(stamp.Pending==(run.CurrentOffer>=0),"tracking the active prompt, not ring animation");
                if(stamp.Pending)
                {
                    Check(stamp.Outcome==null&&!stamp.Expired&&stamp.Used==0,"a pickup is not a command");
                    continue;
                }
                int slot=stamp.Number-1;
                if(slot==skip)
                {
                    if(last==0)expired++;
                    Check(stamp.Expired&&stamp.Used==0&&stamp.Outcome.Contains("vypršel"),"timeout is not a positive input");
                }
                else
                {
                    if(last==0)commands++;
                    Check(!stamp.Expired&&stamp.Used==arrows[slot]&&run.Used(slot)==arrows[slot]&&
                        stamp.Outcome==(arrows[slot]<0?"Impuls vyslán vlevo.":"Impuls vyslán vpravo."),
                        "even a one-frame press retains exactly its accepted direction");
                }
                last=stamp.Number;echo+=dt;
            }
            Check(run.Body.State==Fall.Phase.Stopped&&run.Body.Depth==(skip==-1?90:skip==0?36:skip==1?54:78),
                "pickup display never changes the real stop");
            Check(input.Step(dt,true,false,Retry())==Change.Drop&&!UpperRoutesStamp.Read(run).Visible,"retry clears the stamp");
            runs++;
        }
        Check(commands==192&&expired==96&&double.IsFinite(minEcho)&&double.IsFinite(minExpiry)&&
            minEcho>=.60&&minExpiry>=.30,"all command and expiry intervals observed");
        Console.WriteLine(FormattableString.Invariant($"STAMP {runs} runs · {commands} accepted · {expired} expired · shortest simulated echo {minEcho:F3}s, expiry {minExpiry:F3}s (not render time)."));
    }
    static void TransferIngress(uint seed,int choose)
    {
        var i=Warm(seed,transfer:true);var s=i.Session;
        Check(s.CueCount==4&&s.Offers==0,"separate fourth stage without free pickup");
        int[] seq={Course(seed).Direction,choose,-choose};
        for(int p=0;p<seq.Length;p++)
        {
            int target=p;
            Until(i,t=>t.CurrentOffer==target);
            Check(UpperRoutesStamp.Read(s).Title.Contains($"SEBRÁNO {p+1}/4")&&s.OfferWindow==1.44,
                "three carried-over cues remain physically timed and acknowledges correct total only");
            Step(i,Arrow(seq[p]));Step(i);
        }
        Until(i,t=>t.CurrentOffer==UpperTransferLeg.Cue);
        var ready=UpperRoutesStamp.Read(s);
        Check(ready.Number==4&&ready.Total==4&&ready.Pending&&ready.Title=="VÝHYBKA!  ·  SEBRÁNO 4/4"&&
            s.OutboundDirection==choose&&s.Body.IsOpen(UpperMilestoneRoutes.Receiving)&&s.OfferWindow==1.95,
            "cap really opened and the fourth cue and window are distinct");
        double remaining=s.Remaining;Step(i,Arrow(choose),.183,false);
        Check(s.Remaining==remaining&&s.Used(3)==0,"losing focus doesn't use or time out the visible fourth stamp");
        Step(i,Arrow(choose));Step(i,Arrow(2));Step(i,Arrow(choose));
        Check(UpperRoutesStamp.Read(s).Pending&&s.Used(3)==0,"a held key or chord doesn't stand for a new fourth command");
        while(s.OfferWindow-s.Remaining<1.69)Step(i);
        Step(i,Arrow(choose));var sent=UpperRoutesStamp.Read(s);
        Check(sent.Number==4&&sent.Total==4&&sent.Used==choose&&!sent.Pending&&sent.Outcome.Contains("vyslán"),
            "same explicit result stamp appears after a late, real single input");
        Step(i);Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==126&&s.CurrentFinish&&!UpperRoutesStamp.Read(s).Visible&&!CampaignCredits.IsFull(s.Body),
            "physical 126m result replaces confirmation, never shows a credit");
        Check(i.Step(Dt,true,false,Retry())==Change.Drop&&!UpperRoutesStamp.Read(s).Visible&&s.Offers==0&&!s.CurrentFinish,
            "retry resets the fourth stamp and finish");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==36&&!s.Collected(3),"fourth cue is not retained after retry");
    }
    static void SpringIngress(uint seed,int choose)
    {
        var i=Warm(seed,spring:true);var s=i.Session;
        bool Enabled()=>UpperSpringCard.Read(s).Active;
        Check(s.Spring!=null&&!Enabled(),"no spring in the warm-up");
        int[] seq={Course(seed).Direction,choose,-choose,choose};
        for(int p=0;p<seq.Length;p++)
        {
            int target=p;
            Until(i,t=>t.CurrentOffer==target);
            Check(!Enabled()&&!s.Spring.Granted,"arrows and earlier rings cannot pre-earn this choice");
            Step(i,Arrow(seq[p]));Step(i);
        }
        Until(i,t=>t.Spring.Granted);
        var ready=UpperSpringCard.Read(s);
        Check(ready.Current==UpperSpringCard.Stage.Choice&&ready.Time==1&&ready.Load==0&&
            ready.Instruction.Contains("Drž E")&&UpperSpringCard.Choices.Contains("156")&&UpperSpringCard.Choices.Contains("174")&&
            s.Body.IsOpen(UpperSpringLeg.Entry),"choice reads actual 126m finish event, not an earlier ring");
        for(int j=0;j<20;j++)Step(i,spring:true);
        double remain=s.Spring.Remaining;
        Check(UpperSpringCard.Read(s).Current==UpperSpringCard.Stage.Loading&&UpperSpringCard.Read(s).Load>0&&
            s.Spring.Spent==UpperSpringLeg.Power.None,"holding loads visibly without any shove");
        Step(i,dt:.183,focus:false,spring:true);
        Check(s.Spring.Remaining==remain&&UpperSpringCard.Read(s).Current==UpperSpringCard.Stage.Choice&&
            s.Spring.Ratio==0,"focus loss pauses the decision, cancels the draw without spending it");
        Step(i,dt:.183,spring:true);Step(i,spring:true);Step(i);
        Check(s.Spring.Spent==UpperSpringLeg.Power.None&&!s.Spring.Loading,"held E after focus followed by release does not launch");
        for(int j=0;j<53;j++)Step(i,spring:true);
        var charged=UpperSpringCard.Read(s);
        Check(charged.Current==UpperSpringCard.Stage.Loaded&&charged.Load==1&&charged.Time>0&&
            charged.Title=="NABITO! PUSŤ E"&&s.Spring.Spent==UpperSpringLeg.Power.None,
            "saturated, explicit charge, still no release");
        for(int j=0;j<18;j++)Step(i,spring:true);
        Check(s.Spring.Loaded&&s.Spring.Spent==UpperSpringLeg.Power.None,"steady ready, no exact instant or auto-fire");
        Step(i);var full=UpperSpringCard.Read(s);
        Check(full.Current==UpperSpringCard.Stage.Full&&full.Visible&&!full.Active&&!s.CurrentFinish,
            "actual release confirmation is not yet a physical finish");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.SpringFinish&&s.Body.Depth==174&&!UpperSpringCard.Read(s).Visible&&!CampaignCredits.IsFull(s.Body),
            "real 174m result hides the earlier choice; no wallet");
        Check(i.Step(Dt,true,false,Retry())==Change.Drop&&!Enabled()&&!s.Spring.Granted&&!s.CurrentFinish&&
            s.Spring.Spent==UpperSpringLeg.Power.None,"new run cannot carry a charge");
        Until(i,t=>t.Body.State==Fall.Phase.Stopped);
        Check(s.Body.Depth==36&&!s.Spring.Granted,"retry without the four choices stops at the original 36m slab");
    }
    static int Play(uint seed,bool transfer=false,bool rehearsal=false)
    {
        if(Console.IsInputRedirected||Console.IsOutputRedirected)throw new InvalidOperationException("Spusť v interaktivním terminálu.");
        var course=rehearsal?UpperMilestoneRoutes.OpenRehearsal(true,Stock(seed)):
            transfer?UpperMilestoneRoutes.OpenOnward(true,Stock(seed)):Course(seed);
        var i=new UpperRoutesInput(course);var s=i.Session;
        Console.WriteLine("Zkouška tras · skutečný průlet. Mezerník/Enter = pustit, S = zarovnat, R = znovu, Esc = konec.");
        Console.WriteLine(transfer?"90 m průraz · 108 m výhybka · 126 m pevný strop. Bez odměn a bez ukládání.":
            "54 m rozbočovač · 78 m svod · 90 m pevný strop. Bez odměn a bez ukládání.");
        if(rehearsal)Console.WriteLine("Cvičení trasy. R ručně, T opakuje naučený začátek. V terminálu u pružiny jen volný pád.");
        Step(i);
        while(true)
        {
            Console.WriteLine(s.StarterDone?"STŘECHA · S zarovná, Enter pustí.":"STŘECHA · Pusť pračku, první dvě patra jsou průjezdná.");
            if(rehearsal&&s.Memory.Learned>0)Console.WriteLine($"T · naučené {s.Memory.Learned}/4  |  R · ručně");
            while(s.Body.State!=Fall.Phase.Falling)
            {
                var key=Console.ReadKey(true).Key;
                if(key==ConsoleKey.Escape)return 0;
                if(key==ConsoleKey.S){Step(i,Align());Console.WriteLine("ZAROVNÁNO · pračka zatím visí.");}
                if(key==ConsoleKey.R)Step(i,Retry());
                if(rehearsal&&key==ConsoleKey.T)i.Step(Dt,true,false,default,rehearse:true);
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
                    if(s.Memory?.Borrows(p)==true)Console.WriteLine($"OPAKUJI NAUČENÝ IMPULS {p+1}/4");
                    else
                    {
                        if(p==0)Console.WriteLine(course.Direction>0?"IMPULS! RIGHT":"IMPULS! LEFT");
                        if(p==1)Console.WriteLine(course.CartSide>0?"ROZBOČOVAČ! LEFT čistá cesta / RIGHT vozík":"ROZBOČOVAČ! LEFT vozík / RIGHT čistá cesta");
                        if(p==2)Console.WriteLine(s.ReturnDirection>0?"SVOD! RIGHT dovnitř":"SVOD! LEFT dovnitř");
                        if(p==UpperTransferLeg.Cue)Console.WriteLine(s.OutboundDirection>0?"VÝHYBKA! RIGHT ven":"VÝHYBKA! LEFT ven");
                    }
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
        if(args.Length==2&&(args[0] is "--play" or "--play-transfer" or "--play-rehearsal")&&
            uint.TryParse(args[1],NumberStyles.None,CultureInfo.InvariantCulture,out uint seed))
        {Environment.ExitCode=Play(seed,transfer:args[0]!="--play",rehearsal:args[0]=="--play-rehearsal");return;}
        Check(args.Length==0,"unknown argument");Flags();CheckStamps();
        foreach(uint s in new[]{162u,163u,0x927ee819u,0xa0e905e2u})foreach(int side in new[]{-1,1})Proof(s,side);
        foreach(uint s in new[]{162u,163u})foreach(int side in new[]{-1,1})
        {TransferIngress(s,side);SpringIngress(s,side);}
        Console.WriteLine($"PASS {checks} exact ingress assertions over both branches, focus/held keys, actual cart and streamed art bounds. No Unity launch or save.");
    }
}

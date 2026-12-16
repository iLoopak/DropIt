using System;
using System.Linq;
using DropIt;
using Lesson = DropIt.Fall.ServicePracticeSession;
using Stage = DropIt.Fall.ServicePracticeSession.Stage;

internal static class ServicePracticeAuditAudit
{
    static int checks, falls, held, through, clear;
    static void Check(bool yes, string label)
    {
        checks++;
        if (!yes) throw new InvalidOperationException(label);
    }

    sealed class Memory : ICampaignWalletStore
    {
        internal CampaignWalletState State;
        internal int Writes;
        public bool TryLoad(out CampaignWalletState s) { s = State; return true; }
        public bool TryCommit(in CampaignWalletState old, in CampaignWalletState next)
        {
            if (!old.Same(State) || !next.Valid) return false;
            State = next; Writes++; return true;
        }
    }

    static long Bits(double n) => BitConverter.DoubleToInt64Bits(n);
    static string Tape(Fall s) => string.Join("/", s.Events.Take(s.Count).Select(h =>
        $"{h.Floor}:{h.Storey}:{Bits(h.X)}:{Bits(h.Time)}:{Bits(h.Speed)}:{Bits(h.Energy)}:" +
        $"{Bits(h.NominalResistance)}:{Bits(h.Resistance)}:{h.Open}:{h.IsCoreTarget}:{h.Bypassed}:{h.Boosted}"));
    static string Snapshot(Fall s) =>
        $"{s.Stack.Fingerprint}|{s.State}:{Bits(s.Time)}:{Bits(s.Bottom)}:{Bits(s.Velocity)}:" +
        $"{Bits(s.X)}:{Bits(s.AimX)}:{s.StopFloor}:{s.OpenMask}:{s.OpenedCount}:{s.Charge}:" +
        $"{s.SpentCampaignRaz}:{s.PickupCount}:{s.Count}|{Tape(s)}";

    static void Boot(Lesson l,bool seam)
    {
        Check(l.Open()&&!l.Open()&&l.State==Stage.Aiming&&l.Sim.State==Fall.Phase.Aiming&&
            !l.Sim.ForcePickupForProof(0),"opening never launches; no stock injection");
        if(seam)
        {
            Check(l.Start(),"start comparison setup");
            AtImpact(l,120,false);
            Check(l.State==Stage.Held&&l.Choose(2)&&l.ComparingSeam,"comparison requires a completed attempt");
        }
        Check(l.Start()&&!l.Start()&&!l.Choose(1),"start once; cannot select mid-flight");
    }

    static string Baseline(bool seam)
    {
        // Direct stock solver at the same X on the same rail. No lesson
        // timer, callbacks or post-stop logic are part of this control.
        var s=new Lesson(loan:false).Sim;
        s.Aim(seam?s.Stack.CertifiedX:0);
        Check(s.Release(),"ordinary solver release");
        s.Tick(20);
        Check(s.State==Fall.Phase.Stopped&&s.Depth==(seam?18:12),"ordinary solver control stop");
        return Snapshot(s);
    }

    static void AtImpact(Lesson l, int hz, bool jitter, bool key = false)
    {
        int contacts = 0;
        l.Sim.Contact += hit => contacts++;
        for (int i = 0; i < 10 * hz && l.State == Stage.Dropping; i++)
            l.Step(jitter && i % 11 == 3 ? .183 : 1d / hz, key);
        Check(l.Sim.Stack.FloorCount == 3 && !l.Sim.DeveloperMass && l.Sim.Charge == Fall.ChargePhase.Off &&
            l.Sim.PickupCount == 0 && !l.Sim.ExtendedSupport && !l.Sim.ForkStock && !l.Sim.Bounced &&
            !l.Sim.ArmCharge() && !l.Sim.TryPushSide(1) && contacts == l.Sim.Count, "no borrowed pilot or spare collision");
        Check(!l.Spent && l.Sim.State == Fall.Phase.Stopped, "no automatic help");
        if (l.State == Stage.Clear) return;
        var h = l.Sim.Events[1];
        Check(contacts == 2 && h.Floor == 1 && !h.Open && !h.Boosted && !h.Bypassed &&
              !h.IsFixture && h.Resistance == 34 && Math.Abs(h.Energy - 26) < 1e-8 &&
              l.Sim.OpenedCount == 1 && l.Sim.StopFloor == 1 && l.Sim.Depth == 12,
            "swept failure at R34, not a hint or threshold");
    }

    enum Input { NoLoan, Ignore, Seam, HeldKey, Key, Click, LastMoment, Expired, Stall, Refocus, DragIn, Cancel }
    static void Trial(Lesson l, Input input, int hz, bool jitter, string control, string free)
    {
        Boot(l,input==Input.Seam);
        falls++;
        AtImpact(l, hz, jitter, input == Input.HeldKey);
        if (input == Input.Seam)
        {
            Check(l.State == Stage.Clear && l.Remaining == 0 && l.Sim.Events[1].Open &&
                Snapshot(l.Sim) == free, "ordinary seam never offers the latch");
            clear++;
            return;
        }
        Check(Snapshot(l.Sim) == control, "identical failed impact before rescue");
        if (input == Input.NoLoan)
        {
            l.Step(1d / hz, key: true);
            Check(l.State == Stage.Held && !l.Spent && Snapshot(l.Sim) == control, "no loan, no prompt");
            held++;
            return;
        }
        Check(l.State == Stage.Prompt && l.Remaining == 1 && !l.Start(),
            "cue only follows a real failure; contact-frame input not accepted");
        if (input == Input.Cancel)
        {
            var original = l.Sim;
            l.Leave(); l.Step(.01, true);
            Check(l.State == Stage.Closed && l.Sim==original && !l.Spent && l.Sim.Count==0 && l.Sim.State==Fall.Phase.Aiming,
                "cancel during prompt is inert");
            return;
        }
        double dt = 1d / hz;
        switch (input)
        {
            case Input.Ignore:
            case Input.HeldKey:
                double wall = 0;
                for (int i = 0; i < 3 * hz && l.State == Stage.Prompt; i++)
                {
                    l.Step(dt, key: input == Input.HeldKey);
                    wall += dt;
                }
                Check(wall + 1e-9 >= Lesson.WallLimit && wall < Lesson.WallLimit + dt + 1e-9,
                    "half-speed teaching window survives frame quantization");
                break;
            case Input.Key:
            case Input.Click:
                l.Step(1.11);
                Check(l.State == Stage.Prompt && l.Remaining > 0 && l.Remaining < .25,
                    "generous wall interval, no solver drift");
                l.Step(dt, key: input == Input.Key, pointer: input == Input.Click, onButton: true);
                break;
            case Input.LastMoment:
                l.Step(Lesson.WallLimit - .0001, true, true, true);
                break;
            case Input.Expired:
                l.Step(Lesson.WallLimit, true);
                break;
            case Input.Stall:
                l.Step(2, pointer: true, onButton: true);
                break;
            case Input.DragIn:
                l.Step(dt,pointer:true,onButton:false);
                l.Step(dt,pointer:true,onButton:true);
                Check(!l.Spent&&l.State==Stage.Prompt,"dragging a held click into the action is inert");
                l.Step(dt);
                l.Step(dt,pointer:true,onButton:true);
                break;
            case Input.Refocus:
                l.Step(double.NaN, true);
                l.Step(8, true, true, focused: false);
                Check(l.Remaining == 1, "invalid and unfocused frames do not burn the lesson");
                l.Step(dt, true, true, true);
                Check(!l.Spent && l.State == Stage.Prompt, "refocus cannot auto-confirm");
                l.Step(dt);
                l.Step(dt, true);
                break;
        }
        if (input is Input.Ignore or Input.HeldKey or Input.Expired or Input.Stall)
        {
            l.Step(dt); l.Step(dt, true, true);
            Check(l.State == Stage.Held && !l.Spent && Snapshot(l.Sim) == control,
                "skip, held, exact deadline and late edges leave the control untouched");
            held++;
            return;
        }
        var s = l.Sim;
        var collision = s.Events[1];
        Check(l.State == Stage.Released && l.Spent && s.Count == 2 && !collision.Open &&
            s.IsOpen(1) && s.Depth == 12 && s.Velocity == 0 && s.Time == collision.Time &&
            s.X == collision.X && s.State == Fall.Phase.Falling && !l.Start(),
            "one latch opened from rest; no rewritten event, teleport or bonus velocity");
        int extra = 0;
        s.Contact += h => extra++;
        double previous = s.Bottom;
        s.Position += (_, bottom) => {
            if (bottom > previous || previous - bottom > Fall.Limit * Fall.Step + 1e-9)
                throw new InvalidOperationException("discontinuous post-service sweep");
            previous = bottom;
        };
        for (int i = 0; i < hz * 5 && !l.Finished; i++)
            l.Step(jitter && i % 7 == 1 ? .183 : dt, i % 2 == 0, i % 2 != 0);
        Check(l.State == Stage.Through && extra == 1 && s.Count == 3 && s.StopFloor == 2 &&
            s.OpenedCount == 2 && !s.IsOpen(2) && s.Depth == 18 && !s.Events[1].Open &&
            s.Events[2].Resistance == 48 && !s.Events[2].Open && Math.Abs(s.Events[2].Energy - 18) < 1e-8 &&
            Math.Abs((s.Time - collision.Time) - 2) < 1e-8 && s.Charge == Fall.ChargePhase.Off,
            "one genuine next 6 m sweep and one terminal impact after two physical seconds");
        string result = Snapshot(s);
        l.Step(dt); l.Step(dt, true);
        Check(Snapshot(s) == result && l.Spent, "no second use");
        through++;
    }

    static void VerifyRenderPool()
    {
        var practice=TowerStack.ComposeServiceShortPractice();
        var shells=new int[UpperPoolDemand.Kinds];
        var fixtures=new int[UpperPoolDemand.Fixtures];
        UpperPoolDemand.Read(practice,shells,fixtures);
        UpperPoolDemand.Validate(shells,fixtures);
        Check(shells.Sum()==3&&fixtures.Sum()==0&&
            shells[(int)RoomShell.Dispatch]==1&&shells[(int)RoomShell.Workbench]==1&&
            shells[(int)RoomShell.Meeting]==1,"only the three authored Service rooms prewarm");
        bool rejected=false;
        try { UpperPoolDemand.Read(TowerStack.FromSeed(42),shells,fixtures); }
        catch(ArgumentException) { rejected=true; }
        Check(rejected,"ordinary short recipes must not become isolated practices");
    }

    static void Main()
    {
        VerifyRenderPool();
        var account = new Memory();
        var wallet = new CampaignWallet(account, razPilot: true);
        var flow = new EconomyFlow(wallet);
        var host = new Fall();
        Check(host.SetStack(CampaignFull.Build(41, 3839, true, true, true, true)), "real campaign");
        void Run(double x, bool raz)
        {
            host.Aim(x);
            Check(host.BindCampaignRaz(raz) == raz && host.Release(), "real campaign boot");
            flow.Begin(host);
            host.Tick(500);
            Check(host.State == Fall.Phase.Stopped && flow.Finish(host) == EconomyFinish.Paid, "real receipt");
        }
        Run(-2.4, false);
        Run(host.Stack.CampaignRaz.X, true);
        Check(host.Depth == 120 && host.Charge == Fall.ChargePhase.Ready && flow.CanCampaignPractice,
            "charged campaign at actual receipt");
        var old = account.State;
        int writes = account.Writes;
        var oldHost = Snapshot(host);
        string Actions() {
            var tree = new WorkshopTreeContext(flow.Profile, flow.Available, flow.CanBuy, true,
                WorkshopReached.None, campaignPractice: true, razTrial: true);
            Check(tree.For("strike.timed") == WorkshopIntent.None &&
                  tree.For("strike.coupler") == WorkshopIntent.Practice, "no new shop action");
            return string.Join(";", WorkshopSkillCatalog.All.ToArray().Select(n => n.Id + ":" + tree.For(n.Id)));
        }
        var actions = Actions();
        string control = Baseline(false), free = Baseline(true);
        var l = new Lesson();
        foreach (int hz in new[] { 15, 20, 30, 60, 120, 144, 240 })
        foreach (bool jitter in new[] { false, true })
        foreach (var input in Enum.GetValues<Input>())
        {
            l=input is Input.NoLoan or Input.Seam?new Lesson(loan:false):new Lesson();
            Trial(l, input, hz, jitter, control, free);
            if (l.Active)
                Check(!CampaignCredits.Evidence(l.Sim, out _, out _, allowRaz: true) &&
                    !CampaignCredits.IsFull(l.Sim) && flow.Finish(l.Sim) == EconomyFinish.None,
                    "no campaign receipt for a lesson");
            Check(old.Same(account.State) && writes == account.Writes && oldHost == Snapshot(host) &&
                actions == Actions(), "unchanged account, held charge, fall and workshop");
        }
        l.Leave();
        Check(l.Open()&&l.Start()&&wallet.Begin(l.Sim)==0,"campaign authority cannot bind rehearsal even at release");
        var nonPractice=new Fall();
        Check(!nonPractice.SetStack(l.Sim.Stack)&&!nonPractice.SetRazShortPractice(l.Sim.Stack),
            "ordinary and Ráz installations reject the service geometry");
        l.Leave();
        Check(!l.Active&&l.Sim.Count==0&&account.Writes==writes&&old.Same(account.State),"abort on approach");

        // A routed Intro authorizes the lesson button, never ownership or payment.
        foreach(var phase in Enum.GetValues<Fall.Phase>())
        foreach(bool flag in new[]{false,true})
        foreach(bool actual in new[]{false,true})
        foreach(bool intro in new[]{false,true})
            Check(CampaignWorkshopPracticeGate.Offer(flag,actual,intro,phase)==
                (flag&&actual&&intro&&phase!=Fall.Phase.Falling),"opt in, real host, durable intro, at rest");
        var args=new[]{"dropit","-campaignSlice",CampaignWalletEntry.Flag};
        Check(CampaignWalletEntry.Allows(args,true,true,false,host)&&
            CampaignWalletEntry.Allows(args.Append(Lesson.Flag).ToArray(),true,true,false,host)&&
            !CampaignWalletEntry.Allows(new[]{"dropit",Lesson.Flag},true,true,false,host),
            "the optional lesson is never permission to start a wallet");

        Check(l.Open()&&l.Start(),"edge proof");
        for(int i=0;i<900&&l.State==Stage.Dropping&&
            (l.Sim.OpenedCount<1||l.Sim.Bottom-l.Sim.NextSurface>.04);i++)l.Step(Fall.Step);
        Check(l.State==Stage.Dropping,"approach before contact");
        l.Step(.08,true,true,true);
        Check(l.State==Stage.Prompt&&!l.Spent,"the new edge on the collision frame is too early");
        l.Step(.08,true,true,true);
        Check(l.State==Stage.Prompt&&!l.Spent,"unchanged held input on first visible prompt");
        l.Leave();
        Check(l.Open()&&l.Start(),"reset from earlier abort");
        AtImpact(l,120,false);
        l.Step(.72,true);
        for(int i=0;i<900&&!l.Finished;i++)l.Step(Fall.Step);
        Check(l.State==Stage.Through&&l.Spent,"first completed service");
        Check(l.Start()&&!l.Spent&&l.Sim.Count==0&&l.Sim.OpenedCount==0,
            "a fresh attempt restores closed practice geometry and borrows just one new latch");
        AtImpact(l,120,false,key:true);
        l.Step(Lesson.WallLimit,key:true);
        Check(l.State==Stage.Held&&Snapshot(l.Sim)==control,"retry with a held input matches the untouched fall");
        l.Leave();

        // A mistaken Begin from an isolated scene must not cancel an in-flight
        // live receipt or bind the older economy contract to this lesson.
        host.Aim(host.Stack.CampaignRaz.X);
        Check(host.BindCampaignRaz(true)&&host.Release(),"real retry before isolated edge");
        flow.Begin(host);
        Check(l.Open()&&l.Start(),"isolated release while wallet test runs");
        flow.Begin(l.Sim);
        host.Tick(500);
        Check(flow.Finish(host)==EconomyFinish.Paid&&flow.Profile.Receipt.Total==0&&account.Writes==writes+1,
            "practice Begin never cancelled the authentic host attempt");
        var legacy=new EconomyFlow(new MemoryEconomyStore());
        legacy.Begin(l.Sim);
        AtImpact(l,120,false);
        l.Step(.72,true);
        for(int i=0;i<900&&!l.Finished;i++)l.Step(Fall.Step);
        Check(l.State==Stage.Through&&legacy.Finish(l.Sim)==EconomyFinish.None&&legacy.Profile.Receipt.Attempt==0,
            "older economy cannot issue a lesson receipt");
        Console.WriteLine($"PASS {checks} checks; {falls} completed or interrupted lesson runs, " +
            $"{through} rescued 12 -> 18 m, {held} held at 12 m, {clear} natural seam, " +
            $"{falls - through - held - clear} cancelled; 0 wallet writes during practice.");
    }
}

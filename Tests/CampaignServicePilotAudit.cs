using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DropIt;
using Pulse=DropIt.Fall.CampaignServiceRun.TickResult;
internal static class CampaignServicePilotAudit
{
    static int checks;
    static void Check(bool yes,string label){checks++;if(!yes)throw new InvalidOperationException(label);}
    sealed class Memory : ICampaignServiceStore
    {
        internal CampaignServiceState State;
        internal int Writes;
        public bool Read(out CampaignServiceState state){state=State;return true;}
        public bool Commit(in CampaignServiceState a,in CampaignServiceState b)
        {
            if(!State.Same(a)||!b.Follows(a))return false;
            State=b;Writes++;return true;
        }
    }
    sealed class Stock : ICampaignWalletStore
    {
        internal CampaignWalletState State;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState a,in CampaignWalletState b)
        {
            if(!a.Same(State)||!b.Valid||b.Revision!=a.Revision+1)return false;
            State=b;return true;
        }
    }
    static TowerStack Course(uint seed=42)=>CampaignFull.Build(seed,3839,true,true,true,true);
    static Fall Aim(TowerStack c,double x)
    {
        var f=new Fall();Check(f.SetStack(c),"unmodified stock layout");f.Aim(x);return f;
    }
    static long Bits(double n)=>BitConverter.DoubleToInt64Bits(n);
    static string Tape(Fall f)=>$"{f.Stack.Fingerprint}|{f.State}:{f.StopFloor}:{Bits(f.Time)}:{Bits(f.Bottom)}:{f.OpenedCount}:"+
        $"{f.Charge}:{f.HasCampaignRaz}|" + string.Join(";",f.Events.Take(f.Count).Select(h=>
            $"{h.Floor}:{h.Storey}:{Bits(h.Time)}:{Bits(h.X)}:{Bits(h.Speed)}:{Bits(h.Energy)}:{Bits(h.Resistance)}:{Bits(h.NominalResistance)}:"+
            $"{h.Open}:{h.IsCoreTarget}:{h.Boosted}:{h.Bypassed}"));
    static void Drop(Fall f,int hz=120)
    {
        for(int i=0;i<800*hz&&f.State==Fall.Phase.Falling;i++)f.Tick(i%47==11?.183:1d/hz);
        Check(f.State==Fall.Phase.Stopped,"physical stop");
    }
    static void Guards(TowerStack t)
    {
        var f=Aim(t,CampaignServiceEntry.X);
        var args=new[]{"dropit","-campaignSlice",CampaignWalletEntry.Flag,CampaignServiceEntry.Flag};
        Check(CampaignServiceEntry.Allows(args,true,true,false,f),"desktop, full campaign and explicit private scope");
        for(int i=1;i<args.Length;i++)
            Check(!CampaignServiceEntry.Allows(args.Where((_,j)=>i!=j).ToArray(),true,true,false,f),"flags required");
        foreach(var blocked in new[]{"-layoutSeed","-layoutSeed=42","-campaignCore51Preview","-campaignCore51Pilot",
            "-campaignCore51CopyV1","-campaignRazPilot","-shortTower","-campaignMicro","-devInfiniteMass",
            "-economyBandsPilot","-campaignProof","-rewind","-replay",CampaignServiceEntry.Flag,CampaignWalletEntry.Flag})
            Check(!CampaignServiceEntry.Allows(args.Append(blocked).ToArray(),true,true,false,f),"mixed authority rejected "+blocked);
        Check(!CampaignServiceEntry.Allows(args,false,true,false,f)&&!CampaignServiceEntry.Allows(args,true,true,true,f)&&
            !CampaignServiceEntry.Allows(args,true,false,false,f)&&!CampaignServiceEntry.Allows(args,true,true,false,Aim(Course(41),0)),
            "no editor, diagnostic, unsupported seed or mode");
        var old=new EconomyFlow(new CampaignWallet(new Stock()));
        Check(!old.ServiceOffer.Available&&old.ServiceOffer.Cost==0&&old.BuyService()==EconomyPurchase.Unavailable,
            "stock ledgers expose neither service price nor purchase");
    }
    static long Start(EconomyFlow w,Fall f,double x)
    {
        f.Aim(x);Check(f.Release(),"player releases");
        w.Begin(f);return w.Profile.Receipt.Attempt;
    }
    static string Intro(CampaignServicePilot p,EconomyFlow w,Fall f)
    {
        Check(w.ServiceOffer.Available&&!w.ServiceOffer.CanBuy&&!w.ServiceOffer.Owned&&w.BuyService()==EconomyPurchase.NotReady,
            "unowned and no phantom credit");
        Start(w,f,CampaignServiceEntry.X);Check(p.Run==null,"no loan before purchase");
        Drop(f);
        Check(f.Depth==18&&w.Finish(f)==EconomyFinish.Paid&&w.Profile.Receipt.Total==8&&w.Profile.Balance==8&&w.ServiceOffer.CanBuy,
            "real 18m +8 introductory receipt can cover the isolated test price");
        return Tape(f);
    }
    enum Choice { Try, Idle, ExactLate, Hitch, Held, Refocus }
    static int Lesson(EconomyFlow w,CampaignServicePilot p,Fall f,double x,Choice choice,int hz,string stock)
    {
        long before=Start(w,f,x);
        var s=p.Run;Check(s!=null&&w.BuyService()==EconomyPurchase.Owned&&w.BuyInsight()==EconomyPurchase.NotReady,
            "owned before release and no additional buy in flight");
        Check(!s.ObserveStop(false)&&s.Tick(.1,true,true)==Pulse.None&&!s.Spent,"early input inert");
        Drop(f,hz);
        Check(Tape(f)==stock&&f.Depth==18&&s.ObserveStop(choice==Choice.Held)&&!s.ObserveStop(false)&&
            s.Remaining==1&&!s.Spent,"first real R34 stop only");
        Check(w.Finish(f)==EconomyFinish.None&&w.Profile.Receipt.Attempt==before,"no early interrupted receipt");
        bool hit=choice is Choice.Try or Choice.Refocus;
        Pulse got;
        if(choice==Choice.Idle)
        {
            got=Pulse.None;
            for(int i=0;i<3*hz&&s.Pending;i++)got=s.Tick(1d/hz,false,true);
        }
        else if(choice==Choice.Refocus)
        {
            Check(s.Tick(5,true,false)==Pulse.None&&s.Remaining==1&&s.Tick(.10,true,true)==Pulse.None,
                "regaining focus with held key cannot service the latch");
            s.Tick(.1,false,true);got=s.Tick(.25,true,true);
        }
        else if(choice==Choice.Held)
        {
            Check(s.Tick(.8,true,true)==Pulse.None,"held since impact is not an edge");
            got=s.Tick(.70,true,true);
        }
        else if(choice==Choice.ExactLate)got=s.Tick(Fall.CampaignServiceRun.Window,true,true);
        else if(choice==Choice.Hitch)got=s.Tick(2,true,true);
        else got=s.Tick(1.40,true,true);
        if(hit)
        {
            var jam=f.Events[f.Count-1];
            Check(got==Pulse.Released&&s.Spent&&f.IsOpen(2)&&!jam.Open&&f.Depth==18&&Bits(f.Time)==Bits(jam.Time)&&
                f.Velocity==0&&f.State==Fall.Phase.Falling&&s.Tick(.02,true,true)==Pulse.None,"one genuine latch; no boost/rewrite");
            Drop(f,hz);
            Check(f.Depth==120&&f.StopFloor==19&&f.OpenedCount==19&&
                !CampaignCredits.Evidence(f,out _,out _)&&CampaignCredits.Evidence(f,out int opened,out _,serviceOpening:s.Proves)&&
                opened==19&&!s.ObserveStop(false),"natural lower contact; existing ledger cannot accept this assisted fall");
        }
        else
            Check(got==Pulse.Expired&&!s.Pending&&!s.Spent&&Tape(f)==stock&&s.Tick(.1,true,true)==Pulse.None,
                "missing or late input leaves all physical evidence stock");
        Check(w.Finish(f)==EconomyFinish.Paid&&w.Finish(f)==EconomyFinish.None&&p.Run==null,
            "one durable settlement at the actual final stop");
        return w.Profile.Receipt.Total;
    }
    static IEnumerable<double> Boundaries(TowerStack t)
    {
        // With X fixed and no kick, the stock solver is piecewise constant
        // between these genuine seam/support/fixture thresholds.
        const double left=CampaignServiceEntry.X-CampaignServiceEntry.HalfWidth;
        const double right=CampaignServiceEntry.X+CampaignServiceEntry.HalfWidth;
        var points=new SortedSet<double>{left,right};
        void Add(double x){if(x>left&&x<right)points.Add(x);}
        for(int i=0;i<=19;i++)
        {
            var f=t[i];
            for(int lane=0;lane<TowerStack.Lanes;lane++)if(f.HasWeakLane(lane))
            {Add(f.WeakX(lane)-TowerStack.SeamHalfWidth);Add(f.WeakX(lane)+TowerStack.SeamHalfWidth);}
            if(f.Supported){Add(f.SupportX-.57);Add(f.SupportX+.57);}
            if(f.Fixture!=FloorFixture.None)
            {
                double reach=f.Fixture is FloorFixture.Conference or FloorFixture.Bistro?1.95:Fall.Edge;
                Add(f.FixtureX-reach);Add(f.FixtureX+reach);
            }
        }
        var a=points.ToArray();
        for(int i=0;i<a.Length;i++)
        {
            yield return a[i];
            if(i+1<a.Length)
            {
                yield return (a[i]+a[i+1])*.5;
                yield return Math.BitIncrement(a[i]);
                yield return Math.BitDecrement(a[i+1]);
            }
        }
    }
    static void FileAudit(TowerStack t)
    {
        string root=Directory.CreateTempSubdirectory("dropit-service-audit-").FullName;
        try
        {
            var stock=new CampaignWalletFile(root);
            var baseline=new EconomyFlow(new CampaignWallet(stock));
            var f=Aim(t,CampaignServiceEntry.X);Start(baseline,f,CampaignServiceEntry.X);Drop(f);
            Check(baseline.Finish(f)==EconomyFinish.Paid,"actual V1 file");
            string old=Path.Combine(root,CampaignWalletFile.Namespace,CampaignWalletFile.Filename);
            byte[] baselineBytes=File.ReadAllBytes(old);
            string raz=Path.Combine(root,CampaignWalletFile.RazNamespace,CampaignWalletFile.Filename);
            Directory.CreateDirectory(Path.GetDirectoryName(raz));File.WriteAllText(raz,"unused raz sentinel");
            var store=new CampaignServiceFile(root);
            string file=Path.Combine(root,CampaignServiceFile.Namespace,CampaignServiceFile.Filename);
            var p=new CampaignServicePilot(store);var w=new EconomyFlow(p);
            Check(p.Available&&!File.Exists(file)&&w.Profile.Balance==0&&!w.ServiceOffer.Owned,"no V1 copy or write on open");
            string stockTape=Intro(p,w,f);
            var stale=new EconomyFlow(new CampaignServicePilot(store));
            Check(w.BuyService()==EconomyPurchase.Bought&&w.Profile.Balance==0&&stale.BuyService()==EconomyPurchase.Unavailable,
                "only one concurrent test debit");
            p=new CampaignServicePilot(store);w=new EconomyFlow(p);
            Check(w.ServiceOffer.Owned&&w.Profile.Balance==0&&w.BuyInsight()==EconomyPurchase.NotEnough,
                "new process restored ownership and recovers no extra CR");
            int paid=Lesson(w,p,f,CampaignServiceEntry.X,Choice.Try,60,stockTape);
            Check(paid>0&&Lesson(w,p,f,CampaignServiceEntry.X,Choice.Try,15,stockTape)==0,"genuine new damage, repeat zero");
            Check(File.ReadAllBytes(old).SequenceEqual(baselineBytes)&&File.ReadAllText(raz)=="unused raz sentinel",
                "existing V1 and Ráz files unchanged");
            string payload=File.ReadAllText(file);
            Check(CampaignServiceFile.Decode(payload,out var ledger)&&ledger.Owned&&ledger.Balance==paid,
                "own exact versioned settlement reads back");
            File.WriteAllText(file,payload+"x");
            Check(!new CampaignServicePilot(store).Available&&File.ReadAllText(file)==payload+"x","invalid file fails closed");
            Console.WriteLine($"seed=42 fingerprint={t.Fingerprint:x16}; X={CampaignServiceEntry.X:0.00}; " +
                $"18m +8 intro; closed pilot debit 8; 120m +{paid} first assist then +0.");
        }
        finally {Directory.Delete(root,true);}
    }
    static void Main()
    {
        var t=Course();
        Guards(t);
        var stock=new Stock();
        var plain=new EconomyFlow(new CampaignWallet(stock));
        var sf=Aim(t,CampaignServiceEntry.X);
        Start(plain,sf,CampaignServiceEntry.X);Drop(sf);
        Check(plain.Finish(sf)==EconomyFinish.Paid,"plain reference receipt");
        var pairedLedger=new Memory();var paired=new CampaignServicePilot(pairedLedger);var withPilot=new EconomyFlow(paired);
        var f=Aim(t,CampaignServiceEntry.X);
        string first=Intro(paired,withPilot,f);
        Check(Tape(sf)==first&&stock.State.Same(pairedLedger.State.Gross)&&
            CampaignWalletFile.Encode(stock.State)==CampaignWalletFile.Encode(pairedLedger.State.Gross),
            "opt-out and unowned pilot have identical tape and gross ledger bytes");
        int endpoints=0,successful=0;
        var points=Boundaries(t).Concat(Enumerable.Range(0,73).Select(i=>CampaignServiceEntry.X-.18+i*.005)).Distinct();
        foreach(double x in points)
        {
            foreach(var input in Enum.GetValues<Choice>())
            {
                var old=Aim(t,x);Check(old.Release(),"same-X stock");Drop(old);
                var store=new Memory();var p=new CampaignServicePilot(store);var flow=new EconomyFlow(p);
                Intro(p,flow,f);
                Check(flow.BuyService()==EconomyPurchase.Bought&&flow.BuyService()==EconomyPurchase.Owned&&
                    flow.Profile.Balance==0&&store.Writes==2,"once and only once");
                var total=Lesson(flow,p,f,x,input,endpoints%2==0?15:144,Tape(old));
                bool used=input is Choice.Try or Choice.Refocus;
                Check(used?(total>=10&&total<=13&&p.Profile.Balance==total):(total==0&&p.Profile.Balance==0),
                    "no reward for the prompt itself and no ignored-input drift");
                if(used)successful++;
            }
            endpoints++;
        }
        FileAudit(t);
        Console.WriteLine($"PASS {checks} checks; {endpoints} sampled/branch-boundary releases, {successful} real assisted falls. " +
            "Campaign scope only, fresh-timing and exact no-input parity, no user ledger touched.");
    }
}

using System;
using System.IO;
using DropIt;

internal static class EconomyTests
{
    const EconomySurface Slab=EconomySurface.Slab,Fixture=EconomySurface.Fixture,Target=EconomySurface.Catch;
    static int checks;
    static void Check(bool success,string detail)
    {
        checks++;
        if(!success)throw new InvalidOperationException(detail);
    }
    static void Short(RunEconomy a,long run,int gate=2)
    {
        a.Observe(run,0,Fixture,true,false); // warm-up furniture is always unpaid
        a.Observe(run,0,Slab,true,false);
        a.Observe(run,1,Slab,true,false);
        a.Observe(run,gate,Slab,false,false);
    }
    static void Core(IEconomyStore store)
    {
        var a=new RunEconomy(store);
        Check(a.Available&&a.Profile.Balance==0&&!a.CanBuy,"empty profile");
        Check(a.BuyInsight()==EconomyPurchase.NotReady,"buy before receipt");
        long token=a.Begin(11,2);
        Short(a,token);
        Check(a.Profile.Balance==0&&!a.Profile.Warmup,"uncommitted rewards");
        Check(a.Finish(token,2,Fixture)==EconomyFinish.None,"wrong sort of terminal");
        Check(a.Finish(token,2,Slab)==EconomyFinish.Paid,"short finish");
        Check(a.Profile.Balance==8&&a.Profile.Receipt.Warmup==8&&a.Profile.Receipt.Bonus==8&&a.CanBuy,"first warm-up");
        Check(a.Finish(token,2,Slab)==EconomyFinish.Duplicate&&a.Profile.Balance==8,"short finish twice");
        Check(a.BuyInsight()==EconomyPurchase.Bought&&a.Profile.Balance==0&&a.Profile.Insight,"8 Cr purchase");
        Check(a.BuyInsight()==EconomyPurchase.Owned&&a.Profile.Balance==0,"duplicate purchase");
        var reopened=new RunEconomy(store);
        Check(reopened.Profile.Insight&&reopened.Profile.Warmup&&reopened.Profile.Balance==0&&
            reopened.Profile.Receipt.Attempt==token,"reopen and already-owned receipt");
        Check(reopened.Finish(token,2,Slab)==EconomyFinish.Duplicate,"duplicate after restart");
        a=reopened;
        token=a.Begin(11,2);
        Short(a,token);
        a.Observe(token,3,Fixture,true,false); // late rubble callback after natural stop, ignored
        Check(a.Finish(token,2,Slab)==EconomyFinish.Paid&&a.Profile.Receipt.Credited==0,"repeat warm-up");
        token=a.Begin(11,2);
        a.Observe(token,2,Fixture,true,false);
        a.Observe(token,2,Fixture,true,false);
        a.Observe(token,2,Slab,true,false);
        a.Observe(token,2,Slab,true,false);
        a.Observe(token,3,EconomySurface.UnpaidFixture,true,false);
        a.Observe(token,3,Fixture,false,false);
        Check(a.Finish(token,3,Fixture)==EconomyFinish.Paid,"stop on furniture");
        Check(a.Profile.Balance==12&&a.Profile.Receipt.Slabs==4&&a.Profile.Receipt.Fixtures==2&&
            a.Profile.Receipt.Risk==6,"12 Cr actual first gate");
        long stale=token;
        token=a.Begin(11,3);
        a.Observe(stale,4,Slab,true,false);
        a.Observe(token,2,Fixture,true,false);
        a.Observe(token,3,Slab,true,false);
        a.Observe(token,11,Slab,true,false); // terminal slab can never pay 4
        a.Observe(token,11,Target,false,false);
        Check(a.Finish(token,11,Target)==EconomyFinish.Paid,"target finish");
        Check(a.Profile.Balance==24&&a.Profile.Receipt.Catch==6&&a.Profile.Receipt.Risk==0,"catch only once");
        token=a.Begin(11,3);
        a.Observe(token,3,Slab,true,false);
        a.Observe(token,11,Target,false,false);
        Check(a.Finish(token,11,Target)==EconomyFinish.Paid&&a.Profile.Balance==28&&
            a.Profile.Receipt.Catch==0,"no target farm");
        token=a.Begin(11,2);
        a.Observe(token,4,Slab,true,false);
        a.Cancel();
        Check(a.Finish(token,4,Slab)==EconomyFinish.None&&a.Profile.Balance==28,"cancel after breaking");
        token=a.Begin(11,2);
        a.Observe(token,3,Slab,true,true);
        a.Observe(token,11,Target,false,false);
        Check(a.Finish(token,11,Target)==EconomyFinish.None&&a.Profile.Balance==28,"dev bypass excluded");
        Check(a.Begin(2,2)==0&&a.Begin(1024,2)==0&&a.Begin(7,7)==0,"reject unsupported trial");
    }
    static void Boundaries()
    {
        var mem=new MemoryEconomyStore();
        var a=new RunEconomy(mem);
        var token=a.Begin(11,2);
        Check(a.BuyInsight()==EconomyPurchase.NotReady,"no buy during drop");
        a.Observe(token,0,Fixture,false,false);
        a.Finish(token,0,Fixture);
        Check(a.BuyInsight()==EconomyPurchase.NotEnough,"not enough Cr");
        var b=new RunEconomy(mem);
        var old=a.Profile;
        token=a.Begin(11,2);
        Short(a,token);
        a.Finish(token,2,Slab);
        token=b.Begin(11,2);
        Short(b,token);
        Check(b.Finish(token,2,Slab)==EconomyFinish.Unavailable&&!b.Available&&b.Profile.Revision==old.Revision&&
             b.Profile.Balance==old.Balance,"stale writer grants nothing");
        Check(new RunEconomy(mem).Profile.Balance==8,"stale writer didn't overwrite correct account");
        mem=new MemoryEconomyStore();
        mem.TryCommit(default,new EconomyProfile(1,RunEconomy.BalanceLimit-1,true,false,false,false,
            new EconomyReceipt(1,0,0,8,0,0,8)));
        a=new RunEconomy(mem);
        token=a.Begin(11,2);
        a.Observe(token,2,Slab,true,false);
        a.Observe(token,3,Slab,false,false);
        Check(a.Finish(token,3,Slab)==EconomyFinish.Paid&&a.Profile.Receipt.Total==10&&
            a.Profile.Balance==RunEconomy.BalanceLimit&&a.Profile.Receipt.Credited==1,"saturates payout");
    }
    static void Disk()
    {
        var path=Path.Combine(Path.GetTempPath(),"dropit-ledger-proof-"+Guid.NewGuid().ToString("N"));
        try
        {
            var a=Path.Combine(path,"A");
            var b=Path.Combine(path,"B");
            var filename=Path.Combine(a,EconomyFile.Filename);
            Core(new EconomyFile(a));
            Check(new RunEconomy(new EconomyFile(b)).Profile.Balance==0&&!Directory.Exists(b),"B isolation");
            Check(new RunEconomy(new EconomyFile(a)).Profile.Balance==28,"profile reload replaces rather than append");
            var stale=new RunEconomy(new EconomyFile(a)); // open a second window
            var head=new RunEconomy(new EconomyFile(a));
            long token=head.Begin(11,2);
            Short(head,token);
            Check(head.Finish(token,2,Slab)==EconomyFinish.Paid,"new writer");
            token=stale.Begin(11,2);
            Short(stale,token);
            Check(stale.Finish(token,2,Slab)==EconomyFinish.Unavailable,"stale handle can't clobber");
            File.WriteAllText(filename,"DROPIT-ECO-9|future");
            var broken=new RunEconomy(new EconomyFile(a));
            Check(!broken.Available&&broken.Begin(11,2)==0&&broken.BuyInsight()==EconomyPurchase.Unavailable&&
                File.ReadAllText(filename)=="DROPIT-ECO-9|future","unknown schema refuses destructive reset");
            File.WriteAllText(filename,new string('X',257));
            Check(!new RunEconomy(new EconomyFile(a)).Available,"oversized corrupt data read");
            a=Path.Combine(path,"not-a-folder");
            File.WriteAllText(a,"keep");
            var unwritable=new RunEconomy(new EconomyFile(a));
            if(unwritable.Available)
            {
                token=unwritable.Begin(11,2); Short(unwritable,token);
                Check(unwritable.Finish(token,2,Slab)==EconomyFinish.Unavailable,"denied write didn't fail closed");
            }
            Check(unwritable.Profile.Balance==0&&File.ReadAllText(a)=="keep","unwritable path stable");
        }
        finally { if(Directory.Exists(path))Directory.Delete(path,true); }
    }
    static Fall Run(TowerStack tower,double x,EconomyFlow flow,bool dev=false,bool abort=false)
    {
        var sim=new Fall();
        sim.SetStack(tower,dev,allowPickup:true);
        sim.Aim(x);
        if(flow!=null)
            sim.Contact+=i=>flow.Contact(sim,i);
        sim.Release();
        flow?.Begin(sim);
        var insight=InsightGates.Read(tower);
        Check(insight.First>=2&&insight.Second>insight.First,"two meaningful gates");
        var seen=insight.Alignment(tower,x);
        Check((seen&1)==(tower[insight.First].AtSeam(x)?1:0),"first gate mask");
        Check((seen&2)==(tower[insight.Second].AtSeam(x)?2:0),"second gate mask");
        if(abort)
        {
            for(int t=0;t<1200&&sim.State==Fall.Phase.Falling&&sim.OpenedCount<2;t++)sim.Tick(1d/120);
            Check(sim.State==Fall.Phase.Falling&&sim.OpenedCount>=2,"abort actually in flight");
            flow?.Cancel();
        }
        sim.Tick(20);
        Check(sim.State==Fall.Phase.Stopped,"stop");
        flow?.Finish(sim);
        return sim;
    }
    static void Same(Fall a,Fall b)
    {
        Check(a.Count==b.Count&&a.StopFloor==b.StopFloor&&a.X==b.X&&a.Bottom==b.Bottom&&a.Time==b.Time&&
            a.Pickup.X==b.Pickup.X&&a.Charge==b.Charge,"intact route, clock and charge");
        for(int i=0;i<a.Count;i++)
        {
            var c=a.Events[i];var d=b.Events[i];
            Check(c.X==d.X&&c.Floor==d.Floor&&c.Storey==d.Storey&&c.Open==d.Open&&c.Speed==d.Speed&&
                c.Resistance==d.Resistance&&c.Time==d.Time&&c.Boosted==d.Boosted&&c.Bypassed==d.Bypassed,
                "same impact tuples");
        }
    }
    static void Trajectories()
    {
        for(uint seed=0;seed<256;seed++)
        {
#if UPPER_PROOF
            var tower=UpperTower.Compose(seed,UpperProfile.Trial12,1791,true,true,true,true);
#else
            var tower=TowerStack.FromSeed(seed,1791);
#endif
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                double x=TowerStack.LaneX(lane);
                var a=new EconomyFlow(new MemoryEconomyStore());
                var normal=Run(tower,x,null);
                var shortRun=Run(tower,x,a);
                Same(normal,shortRun);
                Check(a.Profile.Receipt.Warmup==8,"all real seeds have warm-up for Průsvit");
                var first=a.Profile.Receipt;
                Check(a.BuyInsight()==EconomyPurchase.Bought,"can buy after two guaranteed floors");
                var next=Run(tower,x,a);
                Same(normal,next);
                Check(a.Profile.Receipt.Warmup==0&&a.Profile.Receipt.Risk==0&&a.Profile.Receipt.Catch==0&&
                    a.Profile.Receipt.Total==first.Slabs+first.Fixtures&&
                    a.Profile.Receipt.Attempt==first.Attempt+1,"real return plays only repeatable Cr");
            }
            var control=new EconomyFlow(new MemoryEconomyStore());
            Run(tower,tower.CertifiedX,control,dev:true);
            Check(control.Profile.Revision==0,"normal DEV predicate never writes");
            Run(tower,tower.CertifiedX,control,abort:true);
            Check(control.Profile.Revision==0,"aborted test never writes");
        }
    }
    static void Entrypoints()
    {
        Check(EconomyEntry.Choose(false,false,false,true,true)==EconomyMode.Off,"default hidden");
        Check(EconomyEntry.Choose(true,false,false,true,true)==EconomyMode.LocalPilot,"opt-in only");
        Check(EconomyEntry.Choose(true,false,true,true,true)==EconomyMode.Off,"explicit seed/DEV/proof");
        Check(EconomyEntry.Choose(true,false,false,false,true)==EconomyMode.Off,"editor/batch");
        Check(EconomyEntry.Choose(true,false,false,true,false)==EconomyMode.Off,"fallback tower");
        Check(EconomyEntry.Choose(true,true,false,false,true)==EconomyMode.TestMemory,"test isolation");
        Check(EconomyEntry.Choose(true,true,true,false,true)==EconomyMode.Off,"even test protects DEV");
    }
    static void Main()
    {
        Core(new MemoryEconomyStore());
        Boundaries(); Disk(); Entrypoints(); Trajectories();
#if UPPER_PROOF
        const string recipe="Trial12";
#else
        const string recipe="Wave 0.8 six-floor";
#endif
        Console.WriteLine($"PASS {checks} economy assertions; {recipe}, 256 real seeds, 1280 lanes, 4352 swept falls.");
    }
}

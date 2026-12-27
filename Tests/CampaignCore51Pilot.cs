using System;
using System.IO;
using System.Linq;
using DropIt;

internal static class CampaignCore51Pilot
{
    const ulong Shells=3839;
    // Test tokens in a disposable ledger, not the campaign's price/configuration.
    const string fixture="DROPIT-OFFLINE-CORE51-1:17";
    static readonly string[] Args={"DropIt","-campaignSlice",CampaignWalletEntry.Flag,Core51Policy.Flag};
    static int checks, fullFalls, partialFalls;
    static void Check(bool yes,string issue){checks++;if(!yes)throw new InvalidOperationException(issue);}
    static TowerStack Whole(uint seed=41)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static Fall Aim(TowerStack map,double x=0,bool dev=false)
    {
        var f=new Fall();Check(f.SetStack(map,dev),"real solver stack");f.Aim(x);return f;
    }
    static CampaignCoreHit? PhysicallyFinish(Fall f,bool excluded=false,Action<Fall> gap=null)
    {
        var run=new CampaignRun();run.Begin(f,excluded);
        bool gapSeen=false;
        int steps=0;
        while(f.State==Fall.Phase.Falling&&steps++<14000)
        {
            f.Tick(1d/30);run.Observe(f);
            if(gap!=null&&!gapSeen&&f.IsOpen(f.Stack.Campaign.CoreCeiling)&&f.State==Fall.Phase.Falling)
            {gapSeen=true;gap(f);}
        }
        Check(f.State==Fall.Phase.Stopped,"authentic physical finish");
        if(run.TakeCore(out var hit))
        {fullFalls++;Check(!run.TakeCore(out _),"physical dispatcher is one-shot");return hit;}
        partialFalls++;return null;
    }
    static Core51Pilot Open(ICore51Store s,Fall sim,string policy=fixture)
        =>Core51Policy.Open(Args,true,true,false,sim,()=>policy,()=>s);
    static void Start(EconomyFlow w,Fall f,double x,bool retry=false)
    {
        if(!retry)f.Aim(x);
        Check(retry?f.Retry():f.Release(),"genuine new roof launch");
        w.Begin(f);
    }
    static EconomyReceipt Legacy(EconomyFlow w,Fall f,double x)
    {
        Start(w,f,x);PhysicallyFinish(f);
        Check(w.Finish(f)==EconomyFinish.Paid,"authoritative v1 receipt");return w.Profile.Receipt;
    }

    sealed class Memory : ICore51Store
    {
        public Core51State State=Core51State.FromV1(default);
        public int Reads,Writes;
        public bool Refuse;
        public bool TryReadOrImport(out Core51State s){Reads++;s=State;return s.Valid;}
        public bool Commit(in Core51State previous,in Core51State next)
        {if(Refuse||!previous.Same(State)||!next.CanFollow(previous))return false;State=next;Writes++;return true;}
    }
    static void NoActivation()
    {
        var store=new Memory();var baseSim=Aim(Whole());
        string Setup()=>throw new InvalidOperationException("diagnostic mode touched private configuration");
        foreach(string flag in new[]{"-campaignMicro","-devInfiniteMass","-layoutSeed","-campaignProof","-economyFlat24Pilot","-batchmode","-replay","-rewind",Core51Policy.Flag})
            Check(Core51Policy.Open(Args.Append(flag).ToArray(),true,true,false,baseSim,Setup,()=>store)==null,"excluded by flag: "+flag);
        Check(Core51Policy.Open(Args,true,true,true,baseSim,Setup,()=>store)==null&&
            Core51Policy.Open(Args,false,true,false,baseSim,Setup,()=>store)==null&&
            Core51Policy.Open(Args,true,false,false,baseSim,Setup,()=>store)==null&&
            Core51Policy.Open(Args,true,true,false,Aim(Whole(),dev:true),Setup,()=>store)==null&&
            Core51Policy.Open(Args,true,true,false,Aim(CampaignComposer.Build(41,Shells,true,true,true,true)),Setup,()=>store)==null&&
            Core51Policy.Open(Args,true,true,false,Aim(UpperTower.Compose(41,UpperProfile.Mixed24,Shells,true,true,true,true)),Setup,()=>store)==null,
            "diagnostics/mini/released 24/editor never opens this account");
        Check(Core51Policy.Open(Args.Where(x=>x!=CampaignWalletEntry.Flag).ToArray(),true,true,false,baseSim,Setup,()=>store)==null&&
            Core51Policy.Open(Args.Where(x=>x!=Core51Policy.Flag).ToArray(),true,true,false,baseSim,Setup,()=>store)==null,"pilot must explicitly opt in twice");
        foreach(string fake in new[]{null,"","17","DROPIT-OFFLINE-CORE51-1:0","DROPIT-OFFLINE-CORE51-1:-1","DROPIT-OFFLINE-CORE51-1: 17",fixture+" bad"})
            Check(Open(store,baseSim,fake)==null,"missing/corrupt configuraton opened storage or sale");
        Check(store.Reads==0&&store.Writes==0,"ordinary/default and invalid flags don't even read pilot storage");
    }

    static void DiskAndNormalGame()
    {
        string tmp=Directory.CreateTempSubdirectory("dropit-core51-disposable-").FullName;
        try
        {
            var t=Whole();var f=Aim(t);
            const string nonce="b6fcc37f6bed4435bacf63c26190db72";
            Check(Core51OfflineRoot.Open(tmp,nonce)==null&&Core51OfflineRoot.Open("/tmp",nonce)==null,
                "native pilot will not open a wallet outside its acknowledged disposable root");
            File.WriteAllText(Path.Combine(tmp,"qa.cookie"),nonce+"\n");
            Check(Core51OfflineRoot.Open(tmp,"11111111111111111111111111111111")==null&&
                Core51OfflineRoot.Open(tmp,nonce)!=null,"one exact cookie gates the native profile");
            Directory.CreateSymbolicLink(Path.Combine(tmp,Core51File.Namespace),tmp);
            Check(Core51OfflineRoot.Open(tmp,nonce)==null,"disposable native resolver rejects redirected account namespace");
            Directory.Delete(Path.Combine(tmp,Core51File.Namespace));
            var previous=new CampaignWalletFile(tmp);var source=new EconomyFlow(new CampaignWallet(previous));
            string oldPath=Path.Combine(tmp,CampaignWalletFile.Namespace,CampaignWalletFile.Filename);
            string newPath=Path.Combine(tmp,Core51File.Namespace,Core51File.Filename);
            Check(Legacy(source,f,-2.4).Total==8&&source.BuyInsight()==EconomyPurchase.Bought&&source.Profile.Balance==0,
                "real existing file with already owned insight");
            Check(!Directory.Exists(Path.GetDirectoryName(newPath)),"default world created optional #51 namespace");
            var raw=File.ReadAllText(oldPath);Check(previous.TryLoad(out var before),"known exact v1 source payload");
            var storage=new Core51File(tmp);
            Check(storage.TryReadOrImport(out var imported)&&imported.Earned.Same(before)&&!imported.Seen&&
                !imported.Owned&&!imported.Won&&File.ReadAllText(oldPath)==raw,"singleton atomic copy of v1, no inferred unlock/win");
            string pinned=File.ReadAllText(newPath);
            Check(storage.TryReadOrImport(out var same)&&same.Same(imported)&&File.ReadAllText(newPath)==pinned,"reopen does not rewrite the import");
            Check(Legacy(source,f,2.4).Total==121&&source.Profile.Balance==121,"default wallet stays usable externally");
            var legacyLater=File.ReadAllText(oldPath);
            Check(storage.TryReadOrImport(out same)&&same.Same(imported)&&File.ReadAllText(newPath)==pinned,"no later v1 synchronization");

            var pilot=Open(storage,f);var w=new EconomyFlow(pilot);
            Check(pilot.Available&&w.Profile.Insight&&w.Profile.Balance==0&&w.CanCampaignPractice&&
                !pilot.Seen&&pilot.Quote==0&&pilot.BuyCore()==EconomyPurchase.NotReady,"legacy owner preserved, secret stays hidden");
            Start(w,f,-2.4);
            Check(!PhysicallyFinish(f).HasValue&&w.Finish(f)==EconomyFinish.Paid&&w.Profile.Receipt.Total==0&&
                !pilot.Seen&&pilot.TakeOutcome()==Core51Outcome.None,"genuine shallow repeat pays no duplicate/secret grant");

            Start(w,f,2.4);
            var ticket=pilot.ActiveRun;
            var hit=PhysicallyFinish(f,gap:fall=>
            {
                var invalid=new CampaignCoreHit(t.Seed,t.Campaign.Core,fall.X,fall.Depth,false);
                Check(!pilot.AttachCore(ticket,fall,invalid)&&pilot.Quote==0&&!pilot.Seen&&
                    pilot.BuyCore()==EconomyPurchase.NotReady,"broken ceiling and in-flight buy never unlock");
            });
            Check(hit.HasValue&&pilot.AttachCore(ticket,f,hit.Value)&&!pilot.AttachCore(ticket,f,hit.Value),"one authentic source event binds to current run");
            Check(storage.TryReadOrImport(out var pre)&&!pre.Seen&&pre.ActiveRun==ticket,"no reveal before receipt commit");
            Check(w.Finish(f)==EconomyFinish.Paid&&pilot.TakeOutcome()==Core51Outcome.Reveal&&pilot.TakeOutcome()==Core51Outcome.None&&
                pilot.CanBuyCore&&!pilot.Won&&pilot.Quote>0&&w.Profile.Receipt.Total==121&&w.Profile.Balance==121,"first hit pays only ordinary credits and reveals #51");
            Check(storage.TryReadOrImport(out var after)&&after.Revision==pre.Revision+1&&after.FirstCoreRun==ticket&&
                after.Earned.Receipt.Attempt==ticket&&after.Earned.Receipt.Total==121,"receipt/reveal was exactly one combined write");
            string immutableReceipt=File.ReadAllText(newPath);
            Check(pilot.Finish(ticket,f)==EconomyFinish.Duplicate&&!pilot.AttachCore(ticket,f,hit.Value)&&
                File.ReadAllText(newPath)==immutableReceipt,"stale result no extra reveal or credit");
            var resumed=Open(storage,f);var w2=new EconomyFlow(resumed);
            Check(resumed.Seen&&!resumed.Won&&w2.CanCampaignPractice&&w2.BuyInsight()==EconomyPurchase.Owned,
                "real closed/reopened save retained offer, practice and initial paid upgrade");
            int debit=resumed.Quote;
            Check(resumed.BuyCore()==EconomyPurchase.Bought&&resumed.Owned&&resumed.Equipped&&!resumed.Won&&
                w2.Profile.Balance==121-debit&&resumed.BuyCore()==EconomyPurchase.Owned,"one atomic #51 debit+receipt+equip");
            Start(w2,f,2.4,retry:true);var nextTicket=resumed.ActiveRun;
            var later=PhysicallyFinish(f);
            Check(nextTicket!=ticket&&later.HasValue&&!resumed.AttachCore(ticket,f,hit.Value)&&resumed.AttachCore(nextTicket,f,later.Value)&&
                !resumed.Won,"same seed and same trajectory with independently authenticated attempt");
            Check(w2.Finish(f)==EconomyFinish.Paid&&resumed.TakeOutcome()==Core51Outcome.Win&&resumed.Won&&
                resumed.TakeOutcome()==Core51Outcome.None&&w2.Profile.Receipt.Total==0&&w2.Profile.Balance==121-debit,"true second core wins once, no new reward");
            var final=Open(storage,f);var w3=new EconomyFlow(final);
            Check(final.Won&&final.Equipped&&w3.Profile.Balance==121-debit&&w3.CanCampaignPractice,"won and original free lesson durable");
            Start(w3,f,2.4,retry:true);
            var again=PhysicallyFinish(f);
            Check(again.HasValue&&final.AttachCore(final.ActiveRun,f,again.Value)&&w3.Finish(f)==EconomyFinish.Paid&&
                final.TakeOutcome()==Core51Outcome.AlreadyWon&&w3.Profile.Receipt.Total==0,"post-win real drop never replays conquest");
            Check(File.ReadAllText(oldPath)==legacyLater,"new transactions never write legacy bytes");

            File.WriteAllText(newPath,"unknown schema or torn payload");
            var broken=Open(storage,f);
            Check(!broken.Available&&!broken.Seen&&broken.BuyCore()==EconomyPurchase.Unavailable&&
                File.ReadAllText(newPath)=="unknown schema or torn payload"&&File.ReadAllText(oldPath)==legacyLater,
                "no repair/reimport of a future or malformed optional save");
        }
        finally {Directory.Delete(tmp,true);}
    }

    static void NegativeAndRace()
    {
        var store=new Memory();var f=Aim(Whole(42));var pilot=Open(store,f);var w=new EconomyFlow(pilot);
        Start(w,f,0);
        var snapshot=store.State.Earned;
        w.Cancel();PhysicallyFinish(f);
        Check(w.Finish(f)==EconomyFinish.None&&store.State.Earned.Same(snapshot)&&!pilot.Seen,"aborted physics pays nothing even after future physical stop");
        Start(w,f,f.Stack.CertifiedX);
        var qa=PhysicallyFinish(f,excluded:true);
        Check(qa.HasValue&&!pilot.AttachCore(pilot.ActiveRun,f,qa.Value)&&w.Finish(f)==EconomyFinish.None&&!pilot.Seen&&
            store.State.Earned.Same(snapshot),"proof-tagged geometric core cannot pay, reveal or blow up");
        Start(w,f,f.Stack.CertifiedX);
        var h=PhysicallyFinish(f);var rs=pilot.ActiveRun;
        Check(h.HasValue&&pilot.AttachCore(rs,f,h.Value),"real core for stale lease and commit refusal");
        store.Refuse=true;
        Check(w.Finish(f)==EconomyFinish.Unavailable&&!pilot.Seen&&!pilot.Won&&pilot.TakeOutcome()==Core51Outcome.None&&
            store.State.Earned.Same(snapshot),"no first reveal or Cr before successful atomic commit");
        store.Refuse=false;
        var second=Open(store,f,"DROPIT-OFFLINE-CORE51-1:99999");var w2=new EconomyFlow(second);
        Start(w2,f,f.Stack.CertifiedX);
        var h2=PhysicallyFinish(f);
        Check(h2.HasValue&&second.AttachCore(second.ActiveRun,f,h2.Value)&&w2.Finish(f)==EconomyFinish.Paid&&
            second.TakeOutcome()==Core51Outcome.Reveal&&!second.CanBuyCore&&second.BuyCore()==EconomyPurchase.NotEnough&&!second.Won,
            "insufficient real fixture funds never spend or play ending");
        var funded=Open(store,f);var wf=new EconomyFlow(funded);Check(funded.BuyCore()==EconomyPurchase.Bought,"pay after real discovery");
        Start(wf,f,f.Stack.CertifiedX);
        var oldTicket=funded.ActiveRun;var oldSession=store.State.Session;
        var newcomer=Open(store,f);
        Check(newcomer.Available&&store.State.Session!=oldSession,"new process invalidates older unfinished lease");
        var late=PhysicallyFinish(f);
        Check(late.HasValue&&funded.AttachCore(oldTicket,f,late.Value),"new process race keeps valid old local evidence");
        int saves=store.Writes;
        Check(wf.Finish(f)==EconomyFinish.Unavailable&&!funded.Won&&store.Writes==saves&&
            funded.TakeOutcome()==Core51Outcome.None,"valid but stale process cannot claim/detonate");
        var wc=new EconomyFlow(newcomer);Start(wc,f,f.Stack.CertifiedX);
        var after=PhysicallyFinish(f);
        Check(after.HasValue&&newcomer.AttachCore(newcomer.ActiveRun,f,after.Value),"next bound genuine event");
        store.Refuse=true;var prev=store.State;
        Check(wc.Finish(f)==EconomyFinish.Unavailable&&!newcomer.Won&&newcomer.TakeOutcome()==Core51Outcome.None&&
            prev.Same(store.State)&&!store.State.Won,"failed winning persistence does not play explosion or charge again");
    }
    static void Main()
    {
        NoActivation();DiskAndNormalGame();NegativeAndRace();
        Console.WriteLine($"PASS {checks} checks, {fullFalls} genuine 381-slab+core runs and {partialFalls} shallow runs; exact physical CoreHit, distinct persisted attempts, disposable atomic v1→v2 copy and replay. No native launch, real profile, or released price.");
    }
}

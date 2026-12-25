using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static class CampaignWalletPilot
{
    const ulong Shells=3839;
    static int checks, sweeps;
    static void Check(bool yes,string tag){checks++;if(!yes)throw new InvalidOperationException(tag);}
    sealed class Memory : ICampaignWalletStore
    {
        internal CampaignWalletState State;
        internal bool Refuse;
        internal int Writes;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState old,in CampaignWalletState next)
        {
            if(Refuse||!old.Same(State)||!next.Valid||next.Revision!=old.Revision+1)return false;
            State=next;Writes++;return true;
        }
    }
    static TowerStack Full(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static Fall Aim(TowerStack map,double x,bool dev=false)
    {
        var f=new Fall();
        Check(f.SetStack(map,developerMass:dev),"mount physical layout");
        f.Aim(x);return f;
    }
    static void Stop(Fall s,int hz=30)
    {
        for(int i=0;i<hz*350&&s.State==Fall.Phase.Falling;i++)s.Tick(1d/hz);
        Check(s.State==Fall.Phase.Stopped&&s.Count>0,"real stop");sweeps++;
    }
    static EconomyReceipt Pay(EconomyFlow w,Fall f,double x)
    {
        f.Aim(x);
        Check(f.Release(),"actual roof release");
        w.Begin(f);Stop(f);
        Check(w.Finish(f)==EconomyFinish.Paid&&w.LastFinish==EconomyFinish.Paid&&w.Finish(f)==EconomyFinish.None,
            "a unique real stopped attempt settles once through EconomyFlow");
        return w.Profile.Receipt;
    }
    static void GateTests()
    {
        string flag=CampaignWalletEntry.Flag;
        var sim=Aim(Full(41),0);
        string[] live={"dropit","-campaignSlice",flag};
        Check(CampaignWalletEntry.Allows(live,true,true,false,sim),"entered only explicit release full campaign");
        Check(!CampaignWalletEntry.Allows(live,false,true,false,sim)&&
            !CampaignWalletEntry.Allows(live,true,false,false,sim)&&
            !CampaignWalletEntry.Allows(live,true,true,true,sim),"batch/editor/diagnostics denied");
        Check(!CampaignWalletEntry.Allows(new[]{"-campaignSlice"},true,true,false,sim)&&
            !CampaignWalletEntry.Allows(new[]{flag},true,true,false,sim),"no implicit profile or implicit campaign");
        foreach(var extra in new[]{flag,"-campaignMicro","-campaignProof","-campaignWalletProof","-layoutSeed","-layoutSeed=bad",
            "-devInfiniteMass","-devBoard","-belowDeckShowroom","-sixFloorTower","-shortTower","-sideForkLesson","-sideImpulsePilot",
            "-economyPilot","-economyFlat24Pilot","-economyBands24Pilot","-economyBandsPilot","-fastStartPilot","-spinVisualPilot","-batchmode"})
            Check(!CampaignWalletEntry.Allows(live.Append(extra).ToArray(),true,true,false,sim),extra+" must deny campaign wallet");
        Check(!CampaignWalletEntry.Allows(live,true,true,false,Aim(Full(41),0,true)),"DEV full actual body excluded");
        Check(!CampaignWalletEntry.Allows(live,true,true,false,Aim(CampaignComposer.Build(41,Shells,true,true,true,true),0)),
            "micro 38 not eligible despite quoted flag");
        Check(!CampaignWalletEntry.Allows(live,true,true,false,Aim(UpperTower.Compose(41,UpperProfile.Mixed24,Shells,true,true,true,true),0)),
            "fallback/24 separate");
    }
    static void Witness()
    {
        var t=Full(41);var f=Aim(t,-2.4);
        var m=new Memory();var candidate=new CampaignWallet(m);
        var w=new EconomyFlow(candidate);
        Check(w.IsCampaignWallet&&!w.CanCampaignPractice&&!w.CanBuy&&w.BuyInsight()==EconomyPurchase.NotReady,
            "empty profile and no CTA/in-air purchase");
        Check(f.Release(),"first ordinary launch");
        w.Begin(f);Check(w.Finish(f)==EconomyFinish.None&&!w.CanBuy,"no early settlement");
        Stop(f,20);Check(f.Depth==18&&w.Finish(f)==EconomyFinish.Paid&&w.Profile.Balance==8&&
            w.Profile.Receipt.Total==8&&w.Profile.Receipt.Slabs==0&&w.Profile.Receipt.Fixtures==0&&
            w.CanBuy&&w.CanCampaignPractice&&w.Profile.Warmup,"exact offline shallow +8 at 18 m");
        Check(w.BuyInsight()==EconomyPurchase.Bought&&w.Profile.Balance==0&&w.Profile.Insight&&
            w.BuyInsight()==EconomyPurchase.Owned&&w.CanCampaignPractice,"single atomic -8, practice independent of balance");
        long old=w.Profile.Receipt.Attempt;
        Check(f.Retry(),"same route retry");w.Begin(f);Stop(f,60);
        Check(w.Finish(f)==EconomyFinish.Paid&&w.Profile.Receipt.Total==0&&w.Profile.Balance==0&&
            w.Profile.Receipt.Attempt>old&&w.CanCampaignPractice,"same real attempt restarted has 0 Cr, actual receipt");

        f.Aim(t.CertifiedX);Check(f.Release(),"interrupted natural route begins");
        var aborted=candidate.Begin(f);Check(aborted>0,"aborted lease");
        while(f.Count<12)f.Tick(1d/30);
        candidate.Cancel();
        Stop(f,30);
        Check(candidate.Finish(aborted,f)==EconomyFinish.None&&m.Writes==3&&w.Profile.Balance==0,
            "aborted attempt ignored even after actual physically complete body");

        Check(f.Retry(),"deep again");long deep=candidate.Begin(f);Stop(f);
        Check(Math.Round(f.Depth)==2290&&f.Depth==Fall.DepthAt(t.SurfaceY(t.Campaign.Core,f.X))&&
            f.OpenedCount==381&&f.IsOpen(t.Campaign.CoreCeiling)&&f.Events[f.Count-1].IsCoreTarget&&
            candidate.Finish(aborted,f)==EconomyFinish.None,"real curved contact, same stale token guard");
        Check(candidate.Finish(deep,f)==EconomyFinish.Paid&&w.Profile.Receipt.Total==121&&w.Profile.Receipt.Slabs==94&&
            w.Profile.Receipt.Fixtures==13&&w.Profile.Receipt.Risk==6&&w.Profile.Receipt.Catch==8&&
            w.Profile.Balance==121&&w.Profile.Risk&&w.Profile.Catch,"exact offline real deep payout, ground award (not old core)");
        Check(candidate.Finish(deep,f)==EconomyFinish.Duplicate&&m.Writes==4,"deeper event atomically duplicate rejected");
        var after=Pay(w,f,t.CertifiedX);
        Check(after.Total==0&&w.Profile.Balance==121&&m.Writes==5,"same physical deep retry can't farm");
        Check(new EconomyFlow(new CampaignWallet(m)).Profile.Insight,"read-owned from exact committed state");

        // Confirm by observing authentic stock aim readout; it predicts
        // physical surfaces only, and the same aim reaches the same contacts.
        var other=Aim(t,t.CertifiedX);
        var gates=InsightGates.Read(t);var at=gates.Alignment(t,other.X);
        Check(at==3&&other.Release(),"known certified X has two true readouts");
        Stop(other);
        Check(CampaignCredits.Evidence(other,out int n,out ulong cabinets)&&n==380&&cabinets==m.State.Cabinets&&
            f.Count==other.Count&&Enumerable.Range(0,f.Count).All(i=>f.Events[i].X==other.Events[i].X&&
            f.Events[i].Time==other.Events[i].Time&&f.Events[i].Energy==other.Events[i].Energy),"readout never changes game");
        var h=other.Events[other.Count-1];
        other.Events[other.Count-1]=new Fall.Impact(h.Floor,h.X,h.Time,h.Speed,h.NominalResistance,storey:h.Storey);
        Check(!CampaignCredits.Evidence(other,out _,out _),"obsolete flat terminal event cannot pay in curved target build");
        other.Events[other.Count-1]=h;
        Console.WriteLine("EXACT 41 x=-2.4 → +8/0, buy 8 once; x=+2.4 → +121/+0 at ~2290 m; same accounting, no cap/core award.");
    }
    static void ActualWorkshopContract()
    {
        var mem=new Memory();var w=new EconomyFlow(new CampaignWallet(mem));
        var board=new WorkshopDagFocus();
        int prusvit=Enumerable.Range(0,WorkshopDagChart.Count).Single(i=>WorkshopDagChart.Node(i).Id=="read.prusvit");
        WorkshopTreeContext View(EconomyFlow f)=>new(f?.Profile??default,f?.Available==true,f?.CanBuy==true,
            false,WorkshopReached.None);
        Check(board.Input(WorkshopCommand.None,prusvit,false,false,View(null))==WorkshopIntent.None&&board.Pinned&&
            board.Input(WorkshopCommand.Confirm,-1,false,false,View(null))==WorkshopIntent.None,"unchanged read-only shop");
        Check(board.Input(WorkshopCommand.Confirm,-1,false,false,View(w))==WorkshopIntent.None,"pilot not available before valid drop");
        var f=Aim(Full(41),-2.4);Pay(w,f,-2.4);
        board.Reset();
        var context=View(w);
        foreach(int i in Enumerable.Range(0,WorkshopDagChart.Count))
            Check(context.For(WorkshopDagChart.Node(i).Id)==(i==prusvit?WorkshopIntent.Buy:WorkshopIntent.None),
                "only live paid card in actual 50-node map");
        Check(board.Input(WorkshopCommand.None,prusvit,false,false,context)==WorkshopIntent.None&&
            board.Pinned&&mem.Writes==1&&w.Profile.Balance==8,"pinning bought nothing");
        Check(board.Input(WorkshopCommand.None,-1,false,true,context)==WorkshopIntent.Buy&&
            w.BuyInsight()==EconomyPurchase.Bought&&w.Profile.Balance==0&&mem.Writes==2,
            "actual map's separate CTA buys paid Insight once");
        Check(board.Input(WorkshopCommand.Confirm,-1,false,false,View(w))==WorkshopIntent.None&&w.Profile.Insight&&
            w.CanCampaignPractice,"owned node isn't offered a second payment");
    }
    static void FailureAndPacing()
    {
        var t=Full(41);var f=Aim(t,-2.4);
        var m=new Memory();var w=new EconomyFlow(new CampaignWallet(m));
        Pay(w,f,0);
        Check(f.Depth==468&&w.Profile.Receipt.Total==42&&w.Profile.Receipt.Fixtures==10&&w.Profile.Balance==42,
            "exact default published campaigns 41 x0 witness");
        m.Refuse=true;
        Check(w.BuyInsight()==EconomyPurchase.Unavailable&&!w.Available&&!w.Profile.Insight&&
            w.Profile.Balance==42&&m.Writes==1,"failed debit is not ownership");
        m.Refuse=false;
        var good=new EconomyFlow(new CampaignWallet(m));
        Check(good.BuyInsight()==EconomyPurchase.Bought&&good.Profile.Balance==34,"reopened valid -8");
        Check(f.Retry(),"same verified paid mode replay");good.Begin(f);Stop(f);m.Refuse=true;
        Check(good.Finish(f)==EconomyFinish.Unavailable&&!good.Available&&m.Writes==2&&good.Profile.Balance==34,
            "failed zero receipt keeps persisted old balance and disables writing");
        Check(good.Finish(f)==EconomyFinish.None&&!good.CanCampaignPractice,"failed outcome not fresh demo is launched");
        m.Refuse=false;

        var bad=new CampaignWallet(m);
        var invalid=Aim(t,t.CertifiedX);
        Check(invalid.Release(),"invalid evidence witness starts legitimately");long id=bad.Begin(invalid);
        Stop(invalid);var e=invalid.Events[1];invalid.Events[1]=default;
        Check(bad.Finish(id,invalid)==EconomyFinish.None&&m.Writes==2,"corrupted chronological evidence denied");
        bad.Cancel();invalid.Events[1]=e;
        var deepOther=Aim(Full(42),0);
        var secondMemory=new Memory();var w42=new EconomyFlow(new CampaignWallet(secondMemory));
        var rec=Pay(w42,deepOther,0);
        Check(rec.Total==126&&rec.Slabs==85&&rec.Fixtures==19&&deepOther.Depth==2076&&
            Pay(w42,deepOther,0).Total==0,"exact unrelated seed42 X0 not slow presentation or copied mixed24");
    }

    static int ChildRace(string directory)
    {
        var store=new CampaignWalletFile(directory);
        if(!store.TryLoad(out var current)||current.Insight||current.Balance<8)return 0;
        var edited=new CampaignWalletState(current.Revision+1,current.Balance-8,current.DeepestOpen,current.Cabinets,true,current.Receipt);
        return store.TryCommit(current,edited)?7:0;
    }
    static Process Child(string driver,string dir)
    {
        var start=new ProcessStartInfo(driver){UseShellExecute=false};
        if(Path.GetFileNameWithoutExtension(driver)=="dotnet")
            start.ArgumentList.Add(typeof(CampaignWalletPilot).Assembly.Location);
        start.ArgumentList.Add("--race");start.ArgumentList.Add(dir);
        return Process.Start(start)??throw new InvalidOperationException("test child unavailable");
    }
    static void IsolatedDisk()
    {
        string dir=Directory.CreateTempSubdirectory("dropit-campaign-proof-").FullName;
        try
        {
            string path=Path.Combine(dir,CampaignWalletFile.Namespace,CampaignWalletFile.Filename);
            string[] old={
                EconomyFile.Filename,EconomyFile.Trial12BandsFilename,EconomyFile.Mixed24FlatFilename,EconomyFile.Mixed24BandsFilename,
                "dropit-depth.json"
            };
            foreach(string name in old)File.WriteAllText(Path.Combine(dir,name),"old sentinel "+name);
            var store=new CampaignWalletFile(dir);
            var w=new EconomyFlow(new CampaignWallet(store));
            Check(w.Available&&!Directory.Exists(Path.GetDirectoryName(path)),"no file or folder before authentic receipt");
            var f=Aim(Full(41),-2.4);
            Check(Pay(w,f,-2.4).Total==8&&File.Exists(path),"isolated path created only after actual first receipt");
            var bytes=File.ReadAllBytes(path);
            Check(store.TryLoad(out var row)&&row.Valid&&row.Balance==8,"checksum round-trip");
            using(var blocker=new FileStream(path+".lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            {
                var contention=new EconomyFlow(new CampaignWallet(new CampaignWalletFile(dir)));
                Check(contention.BuyInsight()==EconomyPurchase.Unavailable&&!contention.Profile.Insight&&
                    File.ReadAllBytes(path).SequenceEqual(bytes),"contended transaction fails closed");
            }
            var replay=new EconomyFlow(new CampaignWallet(store));
            var lagged=new EconomyFlow(new CampaignWallet(store));
            using var one=Child(Environment.ProcessPath,dir);using var two=Child(Environment.ProcessPath,dir);
            bool joined=one.WaitForExit(5000)&&two.WaitForExit(5000);
            Check(joined&&new[]{one.ExitCode,two.ExitCode}.OrderBy(x=>x).SequenceEqual(new[]{0,7}),
                "two genuine processes claim one atomic local purchase");
            Check(replay.BuyInsight()==EconomyPurchase.Unavailable&&lagged.BuyInsight()==EconomyPurchase.Unavailable&&
                store.TryLoad(out var single)&&single.Insight&&single.Balance==0&&single.Revision==2,
                "stale windows can't overwrite or repeat peer purchase");
            var resumed=new EconomyFlow(new CampaignWallet(store));
            Check(resumed.Available&&resumed.Profile.Insight&&resumed.CanCampaignPractice,"fresh process sees genuine purchase");
            Check(Pay(resumed,f,-2.4).Total==0,"same receipt zero after process restart");
            Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path),"*.stage").Any(),"no orphan after ordinary writes");
            bytes=File.ReadAllBytes(path);
            File.WriteAllText(path,"truncated partial file");
            var broken=new EconomyFlow(new CampaignWallet(store));
            Check(!broken.Available&&!broken.CanBuy&&broken.BuyInsight()==EconomyPurchase.Unavailable&&
                File.ReadAllText(path)=="truncated partial file","no fallback or silent repair for corrupt profile");
            File.WriteAllBytes(path,bytes);
            Check(store.TryLoad(out var restored)&&restored.Valid,"known test receipt can be restored by harness, not by player");
            foreach(string name in old)Check(File.ReadAllText(Path.Combine(dir,name))=="old sentinel "+name,
                "legacy account or PB touched "+name);
        }
        finally {Directory.Delete(dir,true);} // only this freshly created temporary proof root
    }

    static void CompareOffline(string path)
    {
        int compared=0;
        foreach(string row in File.ReadLines(path).Skip(1))
        {
            string[] cells=row.Split(',');
            var t=Full(uint.Parse(cells[0],CultureInfo.InvariantCulture));
            double mx=double.Parse(cells[1],CultureInfo.InvariantCulture),dx=double.Parse(cells[6],CultureInfo.InvariantCulture);
            var f=Aim(t,mx);
            var mem=new Memory();var w=new EconomyFlow(new CampaignWallet(mem));
            Pay(w,f,mx);
            var b=Pay(w,f,mx);
            var d=Pay(w,f,dx);
            Check(b.Total==int.Parse(cells[5],CultureInfo.InvariantCulture)&&d.Total==int.Parse(cells[10],CultureInfo.InvariantCulture),
                "production receipts must exactly equal prior independently generated frozen offline CSV");
            compared++;
        }
        Check(compared==512,"both independent frozen batches checked");
        Console.WriteLine($"MATCH 512/512 prior independent offline paired normal/replay/deep exact receipts.");
    }

    public static int Main(string[] args)
    {
        if(args.Length==2&&args[0]=="--race")return ChildRace(args[1]);
        GateTests();Witness();ActualWorkshopContract();FailureAndPacing();IsolatedDisk();
        if(args.Length==1)CompareOffline(args[0]);
        Console.WriteLine($"PASS {checks} campaign wallet controls, {sweeps} real solver sweeps. No user profile, no Player, no automatic price activation.");
        return 0;
    }
}

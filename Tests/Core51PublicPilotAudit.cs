using System;
using System.IO;
using System.Linq;
using DropIt;

internal static class Core51PublicPilotAudit
{
    const ulong Shells=3839;
    static readonly string[] OptIn={"DropIt","-campaignSlice",CampaignWalletEntry.Flag,Core51PublicEntry.Flag,
        "-campaignRazPractice","-campaignWorkshopPractice"};
    const string Contract="Game/Assets/DropIt/Resources/DropIt/Core51/PublicPlaytest-v1.txt";
    static int checks;
    static void Check(bool yes,string reason){checks++;if(!yes)throw new InvalidOperationException(reason);}
    static string Quote=>File.ReadAllText(Contract);
    static string PublicPath(string d)=>Path.Combine(d,Core51PublicEntry.Namespace,Core51File.Filename);
    static string LegacyPath(string d)=>Path.Combine(d,CampaignWalletFile.Namespace,CampaignWalletFile.Filename);
    static Core51PublicResult Open(string dir,Fall f,bool authorize=false)
        =>Core51PublicEntry.Open(authorize?OptIn.Append(Core51PublicEntry.CopyFlag).ToArray():OptIn,true,true,false,f,()=>Quote,()=>dir);
    static TowerStack Tower(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    static Fall Aim(TowerStack map,double x=0,bool dev=false)
    {var f=new Fall();Check(f.SetStack(map,dev),"real solver");f.Aim(x);return f;}
    static CampaignCoreHit? Run(Fall f,int rate=30)
    {
        var r=new CampaignRun();r.Begin(f,false);
        int n=0;
        while(f.State==Fall.Phase.Falling&&n++<rate*420){f.Tick(1d/rate);r.Observe(f);}
        Check(f.State==Fall.Phase.Stopped,"actual natural stop");
        return r.TakeCore(out var hit)?hit:null;
    }
    static void Start(Fall f,EconomyFlow w,double x)
    {f.Aim(x);Check(f.Release(),"new organic roof launch");w.Begin(f);}
    static Core51State Profile(string d)
    {
        Check(Core51File.Decode(File.ReadAllText(PublicPath(d)),out var s,Core51PublicEntry.StoreSchema),"public profile and pinned format decode");
        return s;
    }
    static CampaignWalletFile SeedRealV1(string d, bool insight)
    {
        var f=Aim(Tower(41));var old=new CampaignWalletFile(d);var w=new EconomyFlow(new CampaignWallet(old));
        Start(f,w,-2.4);Check(Run(f)==null&&f.Depth==18&&w.Finish(f)==EconomyFinish.Paid&&w.Profile.Receipt.Credited==8,
            "legacy campaign is created by a real unforced 18m +8 run, not a balance injection");
        if(insight)Check(w.BuyInsight()==EconomyPurchase.Bought&&w.Profile.Balance==0,
            "real already owned Průsvit for import compatibility");
        return old;
    }
    static void Gates(string dir)
    {
        var map=Tower(41);var f=Aim(map);
        string ShouldNotRead()=>throw new InvalidOperationException("inactive public gate accessed a config or path");
        foreach(string flag in new[]{"-campaignMicro","-devInfiniteMass","-layoutSeed","-campaignProof","-economyFlat24Pilot","-batchmode"})
            Check(Core51PublicEntry.Open(OptIn.Append(flag).ToArray(),true,true,false,f,ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.Off,
                "disabled by diagnostic "+flag);
        foreach(string flag in new[]{Core51PublicEntry.Flag,Core51Policy.Flag,"-rewind","-replay"})
            Check(Core51PublicEntry.Open(OptIn.Append(flag).ToArray(),true,true,false,f,ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.AccountUnavailable,
                "conflict does not touch either scope "+flag);
        foreach(string missing in new[]{Core51PublicEntry.Flag,CampaignWalletEntry.Flag,"-campaignSlice"})
            Check(Core51PublicEntry.Open(OptIn.Where(a=>a!=missing).Append(Core51PublicEntry.CopyFlag).ToArray(),true,true,false,f,ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.Off,
                "single flag never starts economic pilot "+missing);
        Check(Core51PublicEntry.Open(OptIn,true,true,true,f,ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.Off&&
            Core51PublicEntry.Open(OptIn,false,true,false,f,ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.Off&&
            Core51PublicEntry.Open(OptIn,true,true,false,Aim(map,0,true),ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.Off&&
            Core51PublicEntry.Open(OptIn,true,true,false,Aim(UpperTower.Compose(41,UpperProfile.Mixed24,Shells,true,true,true,true)),ShouldNotRead,ShouldNotRead).Status==Core51PublicStatus.Off,
            "diagnostics/editor/default mixed/DEV never opens scope");
        foreach(string bad in new[]{null,"","48","DROPIT-CORE51-QUOTE-1|playtest-2|campaign-full-v2|48",
            "DROPIT-CORE51-QUOTE-1|playtest-1|campaign-full-v2|0","DROPIT-CORE51-QUOTE-1|playtest-1|campaign-full-v2|048",Quote+"extra"})
        {
            var r=Core51PublicEntry.Open(OptIn.Append(Core51PublicEntry.CopyFlag).ToArray(),true,true,false,f,()=>bad,ShouldNotRead);
            Check(r.Status==Core51PublicStatus.PriceUnavailable&&r.Pilot!=null&&!r.Pilot.Available&&r.Pilot.Quote==0,
                "invalid price never opens storage, quotes, or legacy alternate path");
        }
        Check(Core51PublicEntry.ReadPrice(Quote,out var quoted)&&quoted==48,"actual tracked versioned provisional playtest data");
        foreach(string meta in new[]{Contract+".meta",Path.GetDirectoryName(Contract)+".meta",
            "Game/Assets/DropIt/Runtime/CampaignCore51Public.cs.meta"})
            Check(File.ReadAllLines(meta).Any(l=>System.Text.RegularExpressions.Regex.IsMatch(l,"^guid: [0-9a-f]{32}$")),
                "Unity metadata must contain the actual 128-bit GUID of the public resource path: "+meta);
        var none=Open(dir,f);
        Check(none.Status==Core51PublicStatus.NeedsCopy&&!none.Pilot.Available&&none.Pilot.Quote==0&&!Directory.Exists(dir),
            "initial public flag alone never even creates app directory");
        var fresh=Core51PublicEntry.Open(OptIn.Concat(new[]{Core51PublicEntry.CopyFlag,"-campaignCore51Price","0","-price","-5"}).ToArray(),
            true,true,false,f,()=>Quote,()=>dir);
        Check(fresh.Status==Core51PublicStatus.StartedEmpty&&fresh.Pilot.Available&&fresh.Pilot.Profile.Balance==0&&!File.Exists(LegacyPath(dir))&&
            !File.Exists(Path.Combine(dir,Core51File.Namespace,Core51File.Filename))&&Profile(dir).Earned.Revision==0,
            "confirmed absent V1 starts visibly empty, prior V1/offline with no writes");
        var flow=new EconomyFlow(fresh.Pilot);Start(f,flow,2.4);var hit=Run(f);
        Check(hit.HasValue&&fresh.Pilot.AttachCore(fresh.Pilot.ActiveRun,f,hit.Value)&&flow.Finish(f)==EconomyFinish.Paid&&
            fresh.Pilot.TakeOutcome()==Core51Outcome.Reveal&&fresh.Pilot.Quote==48&&fresh.Pilot.CanBuyCore,
            "real reveal and 48 quote ignored invalid arbitrary CLI prices");
        Check(fresh.Pilot.BuyCore()==EconomyPurchase.Bought&&Profile(dir).Debit==48&&Profile(dir).Equipped,
            "same versioned 48 debit in freshly authorized pilot");
    }
    static void CopyAndEnd(string dir)
    {
        var old=SeedRealV1(dir,true);
        string v1=LegacyPath(dir);string raw=File.ReadAllText(v1);
        Check(old.TryLoad(out var baseline)&&baseline.Insight&&baseline.Balance==0,"valid historic profile");
        var f=Aim(Tower(41));
        Check(Open(dir,f).Status==Core51PublicStatus.NeedsCopy&&!Directory.Exists(Path.GetDirectoryName(PublicPath(dir)))&&
            File.ReadAllText(v1)==raw,"copy must have a separate explicit authorization even with valid existing V1");
        var opened=Open(dir,f,true);var copied=Profile(dir);
        Check(opened.Status==Core51PublicStatus.CopiedExisting&&opened.Pilot.Available&&opened.Pilot.CanPractice&&
            copied.Earned.Same(baseline)&&!copied.Seen&&!copied.Owned&&!copied.Won&&File.ReadAllText(v1)==raw,
            "exact validated snapshot: legitimate old receipt, real ownership, no v1 write and no inferred win");
        // Next genuine activity deliberately changes the old account. No
        // subsequent public launch can copy it again, even with auth repeated.
        var legacy=new EconomyFlow(new CampaignWallet(old));Start(f,legacy,2.4);Check(Run(f).HasValue&&legacy.Finish(f)==EconomyFinish.Paid,
            "ordinary campaign stays usable in its own schema after copy");
        string changed=File.ReadAllText(v1);Check(changed!=raw,"old wallet actually moved independently");
        var live=Open(dir,f,true);
        Check(live.Status==Core51PublicStatus.Ready&&Profile(dir).Earned.Same(baseline),"same explicit flag does not synchronize or reimport old changes");
        var flow=new EconomyFlow(live.Pilot);
        Start(f,flow,2.4);var hit=Run(f,20);var first=live.Pilot.ActiveRun;
        Check(hit.HasValue&&live.Pilot.AttachCore(first,f,hit.Value)&&flow.Finish(f)==EconomyFinish.Paid&&
            live.Pilot.TakeOutcome()==Core51Outcome.Reveal&&live.Pilot.Quote==48&&live.Pilot.Profile.Balance==121,
            "first verified 381-slab hit, 121 normal earned Cr, reveal only");
        Check(live.Pilot.BuyCore()==EconomyPurchase.Bought&&live.Pilot.BuyCore()==EconomyPurchase.Owned&&
            live.Pilot.Profile.Balance==73&&File.ReadAllText(v1)==changed,"48 debited once in the public v2 namespace only");
        var repeat=Open(dir,f);
        Check(repeat.Status==Core51PublicStatus.Ready&&repeat.Pilot.Equipped&&repeat.Pilot.Quote==0&&repeat.Pilot.Profile.Balance==73,
            "no further authorization needed to read the accepted branch after restart");
        var next=new EconomyFlow(repeat.Pilot);
        Start(f,next,2.4);var hit2=Run(f,60);
        Check(hit2.HasValue&&hit2.Value.DepthMetres==hit.Value.DepthMetres&&repeat.Pilot.ActiveRun>first&&
            repeat.Pilot.AttachCore(repeat.Pilot.ActiveRun,f,hit2.Value)&&next.Finish(f)==EconomyFinish.Paid&&
            repeat.Pilot.TakeOutcome()==Core51Outcome.Win&&next.Profile.Receipt.Credited==0&&Profile(dir).Won&&File.ReadAllText(v1)==changed,
            "second paid-equipped true CoreHit wins, unchanged depth, no repeat credits, v1 still byte-identical");
        Check(!File.Exists(Path.Combine(dir,Core51File.Namespace,Core51File.Filename)),"never used the old private QA namespace");
        File.WriteAllText(PublicPath(dir),"UNKNOWN-PUBLIC-WALLET");
        var bad=Open(dir,f,true);
        Check(!bad.Pilot.Available&&bad.Status==Core51PublicStatus.AccountUnavailable&&File.ReadAllText(PublicPath(dir))=="UNKNOWN-PUBLIC-WALLET"&&
            File.ReadAllText(v1)==changed,"unknown existing V2 is never reinitialized by retrying the opt-in flag");
    }
    static void Unsafe(string parent)
    {
        var f=Aim(Tower(41));
        foreach(var label in new[]{"invalid-v1","file-v1-parent","linked-v1","broken-v1","unreadable-v1","linked-v2","linked-root"})
        {
            string d=Path.Combine(parent,label);Directory.CreateDirectory(d);
            string v1=LegacyPath(d), v2=PublicPath(d);string v1f=Path.GetDirectoryName(v1);
            switch(label)
            {
                case "invalid-v1":Directory.CreateDirectory(v1f);File.WriteAllText(v1,"not-a-wallet");break;
                case "file-v1-parent":File.WriteAllText(v1f,"occupied");break;
                case "linked-v1":Directory.CreateDirectory(v1f);File.CreateSymbolicLink(v1,Path.Combine(parent,"victim-file"));break;
                case "broken-v1":Directory.CreateSymbolicLink(v1f,Path.Combine(parent,"not-a-folder"));break;
                case "linked-v2":Directory.CreateSymbolicLink(Path.GetDirectoryName(v2),Path.Combine(parent,"victim-dir"));break;
                case "linked-root":d+="-redirect";Directory.CreateSymbolicLink(d,Path.Combine(parent,label));break;
                case "unreadable-v1":
                    if(!OperatingSystem.IsMacOS()&&!OperatingSystem.IsLinux())continue;
                    SeedRealV1(d,false);File.SetUnixFileMode(v1,UnixFileMode.None);break;
            }
            try
            {
                var r=Open(d,f,true);
                Check(r.Status==Core51PublicStatus.AccountUnavailable&&r.Pilot?.Available==false&&r.Pilot.Quote==0&&!File.Exists(v2),
                    "unknown, wrong type, denied or redirected account is not silently treated as missing: "+label);
            }
            finally
            {
                if(label=="unreadable-v1"&&(OperatingSystem.IsMacOS()||OperatingSystem.IsLinux()))
                    File.SetUnixFileMode(v1,UnixFileMode.UserRead|UnixFileMode.UserWrite);
            }
        }
        Check(File.ReadAllText(Path.Combine(parent,"victim-file"))=="untouched"&&
            Directory.GetFileSystemEntries(Path.Combine(parent,"victim-dir")).Length==0,"links left destination intact");
    }
    static void Affordability()
    {
        int hits=0, below=0, worlds=0,total=0,min=int.MaxValue,max=0;
        for(uint i=0;i<128;i++)
        {
            var map=Tower(unchecked(0x3627632au+i*0x9e3779b9u));bool deep=false;
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                var f=Aim(map,TowerStack.LaneX(lane));
                Check(f.Release(),"holdout dry true release");total++;
                if(!Run(f,20).HasValue)continue;
                Check(CampaignCredits.Evidence(f,out var open,out var cabinet),"holdout receipt from physical collision sequence");
                int spendable=CampaignCredits.Settle(default,1,open,cabinet).Balance-RunEconomy.InsightCost;
                min=Math.Min(min,spendable);max=Math.Max(max,spendable);
                if(spendable<48)below++;
                deep=true;hits++;
            }
            if(deep)worlds++;
        }
        Check(worlds==128&&below==0,"a conditional affordability check only; not human timing or a completion claim about all input");
        Console.WriteLine($"HOLDOUT: {total} genuine casts across {worlds} fresh seeds, first-Core organic {hits}; {min}..{max} Cr after hypothetically owning pilot Průsvit, below 48 Cr = {below}. Conditional on actual core-reaching lane, not reach rate or human time.");
    }
    public static void Main()
    {
        string parent=Directory.CreateTempSubdirectory("dropit-core51-public-audit-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(parent,"victim-file"),"untouched");Directory.CreateDirectory(Path.Combine(parent,"victim-dir"));
            Gates(Path.Combine(parent,"new-account"));CopyAndEnd(Path.Combine(parent,"copy-and-end"));Unsafe(parent);Affordability();
            Console.WriteLine($"PASS {checks} exact public Core51 checks, quote from versioned resource, separate authorized import and actual terminal/restart paths. No Unity, user save or release.");
        }
        finally {Directory.Delete(parent,true);}
    }
}

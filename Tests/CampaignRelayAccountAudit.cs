using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;
using Intent=DropIt.FirstMilestoneLaunch.Intent;
using InputIntent=DropIt.CampaignRelayControls.Intent;

internal static partial class CampaignRelayAccountAudit
{
    const string QuoteFile="Game/Assets/DropIt/Resources/DropIt/Core51/PublicPlaytest-v1.txt";
    static string quote;
    static int checks,paid,absorbed,won,repeatZero,failures,echoIncome;
    static double minTime=double.MaxValue,maxTime;
    static void Check(bool t,string why){checks++;if(!t)throw new InvalidOperationException(why);}
    static TowerStack Stock(uint seed)=>CampaignFull.Build(seed,3839,true,true,true,true);
    sealed class Memory : ICore51Store,IRelayLedger
    {
        public Core51State Stored=Core51State.FromV1(default);
        public bool RelayOnly {get;set;}=true;
        public bool Lock;
        public int Reads;
        public bool TryReadOrImport(out Core51State state){Reads++;state=Stored;return true;}
        public bool Commit(in Core51State expected,in Core51State next)
        {
            if(Lock||!Stored.Same(expected)||!next.CanFollow(expected))return false;
            Stored=next;return true;
        }
    }

    sealed class Player
    {
        public readonly CampaignRelayAccount Mode;
        public readonly EconomyFlow Economy;
        public readonly Fall Body=new Fall();
        public readonly CampaignRun Journey=new CampaignRun();
        public Core51Pilot Ledger=>Mode.Ledger;
        public CampaignRelayCourse Plan=>Mode.Course;
        public int Attempts,Skipped,Turns,Automatic;
        public double Wall,Ground,Plant;
        public bool HoldT {get;set;}
        public double FirstCue,LastFast,TwoDecks;
        public int Hz;
        public bool TakeBistro;
        public int ManualLimit=int.MaxValue;
        public Player(CampaignRelayAccount mode,uint seed,int hz=24)
        {
            Mode=mode;Hz=hz;
            Economy=new EconomyFlow(Ledger);Body.Contact+=h=>Economy.Contact(Body,h);
            Change(seed);
        }
        public void Change(uint seed)=>Check(Body.SetStack(Mode.Install(Stock(seed))),"full playable deck");
        public void Start(double aim,bool echo)
        {
            Check(Body.State!=Fall.Phase.Falling,"previous run finished");
            Economy.Cancel();Journey.Clear();
            var action=CampaignRelayControls.Select(Mode,Body,true,false,!echo&&aim==Plan.Approach,echo);
            if(echo)Check(action==InputIntent.Repeat,"T replays earned inputs");
            if(!echo&&aim==Plan.Approach)Check(action==InputIntent.Align,"S accepted after paid intro");
            Body.Aim(action==InputIntent.Repeat?Mode.Notes.Aim:action==InputIntent.Align?Plan.Approach:aim);
            var card=CampaignRelayCard.Project(Mode,Body);
            Check(!card.Prompt&&(Mode.Capacity==0||card.Charges==Mode.Capacity),"readable aim, no early key request");
            if(echo)Check(Mode.Repeat(Body),"rehearse a proved prefix only");
            Check(Body.Release(),"real release");
            Economy.Begin(Body);Journey.Begin(Body,false);
            Check(Ledger.ActiveRun>0&&Mode.Flight!=null&&Mode.Flight.Capacity==Mode.Capacity,"authoritative rack at release");
            Check(!Ledger.CanBuy&&!Ledger.CanBuyCore,"no shopping in flight");
            Attempts++;
        }
        public void Drive(bool manual,bool risk=false,bool fumble=false)
        {
            var r=Mode.Flight;
            int playerKey=0,stalls=0,last=-1,cap=Mode.Capacity;
            double started=Wall;
            FirstCue=LastFast=TwoDecks=0;
            bool failed=false;
            for(int frame=0;frame<500*Hz&&Body.State==Fall.Phase.Falling;frame++)
            {
                double dt=1d/Hz;int k=0,i=r.Offer;
                if(i>=0&&!r.Borrowing&&manual&&i<ManualLimit)
                {
                    if(last!=i){last=i;stalls=0;}
                    double age=CampaignRelayCourse.Window-r.Remaining;
                    if(stalls<2&&age>=.90+.18*stalls){stalls++;dt=.183;}
                    if(age>=1.20-1e-10)
                    {
                        if(fumble)failed=true;
                        else
                        {
                            // Choose only from the same cue shown by the player.
                            var card=CampaignRelayCard.Project(Mode,Body);
                            Check(card.Prompt&&card.Meter>0&&card.Meter<=1&&card.Charges==r.Available-i&&
                                card.Heading.Length>0&&card.Detail.Length>0,"visible directions and charge");
                            int choice=Mode.PlayerMode&&i==5&&TakeBistro?Plan.Mirror:card.Direction!=0?card.Direction:card.Bonus==0?(Plan.Mirror==1?-1:1):
                                risk?card.Bonus:-card.Bonus;
                            k=CampaignRelayControls.Arrows(choice<0,choice>0);
                            playerKey++;
                        }
                    }
                }
                r.Frame(dt,k,holdT:HoldT);Journey.Observe(Body);Wall+=dt;
                if(r.Fast)
                {
                    if(TwoDecks==0||!r.Repeating||k!=0||FirstCue>0)throw new InvalidOperationException("unsafe acceleration");
                    LastFast=Wall-started;
                }
                if(TwoDecks==0&&Body.IsOpen(1))TwoDecks=Wall-started;
                if(FirstCue==0&&r.Offer>=0&&!r.Borrowing)
                {
                    FirstCue=Wall-started;
                    if(r.Remaining!=CampaignRelayCourse.Window)throw new InvalidOperationException("shortened cue");
                }
                if(k!=0)
                {
                    Check(r.Spent==i+1&&r.LastPress>=1.20-1e-9&&r.LastPress<CampaignRelayCourse.Window,
                        "late fresh choice, no lost manual turn");
                    minTime=Math.Min(minTime,r.LastPress);maxTime=Math.Max(maxTime,r.LastPress);
                }
                if(Ground==0&&Body.IsOpen(150))Ground=Wall;
                if(Plant==0&&Body.IsOpen(222))Plant=Wall;
            }
            Check(Body.State==Fall.Phase.Stopped&&cap==Mode.Capacity,"nothing earned just for passing an earlier point");
            Check(!CampaignCredits.Evidence(Body,out _,out _),"not payable into stock account");
            Check(r.Spent==r.AutoMoves+playerKey,"no other input path");
            Automatic+=r.AutoMoves;Turns+=playerKey;
            if(r.Refilled){Skipped++;absorbed++;}
            if(failed)failures++;
        }
        public Core51Outcome Settle(bool noIncome=false)
        {
            long id=Ledger.ActiveRun;
            bool terminal=Body.StopFloor==Plan.Deck.Campaign.Core;
            bool hit=Journey.TakeCore(out var h);
            Check(hit==terminal,"only actual core can offer a verdict");
            if(hit)Check(Ledger.AttachCore(id,Body,h),"authentic core proof");
            var before=Ledger.Profile;
            int cap=Mode.Capacity;
            Check(Economy.Finish(Body)==EconomyFinish.Paid&&Mode.Flight==null&&Ledger.ActiveRun==0,"one committed physical stop");
            var p=Ledger.Profile;
            Check(p.Receipt.Attempt==id&&p.Receipt.Credited==p.Balance-before.Balance&&
                p.Receipt.Credited==p.Receipt.Total&&Mode.Capacity>=cap,"one exact payout and permanent rack");
            if(noIncome)
            {
                Check(p.Receipt.Credited==0&&Mode.Capacity==cap,"same route: no money, no extra slots");
                repeatZero++;
            }
            Check(Ledger.Finish(id,Body)==EconomyFinish.Duplicate&&!Journey.TakeCore(out _),"no second settlement");
            paid++;
            return Ledger.TakeOutcome();
        }
        public Core51Outcome Try(double aim,bool echo=false,bool manual=true,bool risk=false,bool fumble=false,bool noIncome=false)
        {
            Start(aim,echo);Drive(manual,risk,fumble);return Settle(noIncome);
        }
    }
    static void Policy()
    {
        var seed=new[]{"DropIt","-campaignSlice",CampaignRelayEntry.Flag};
        Check(CampaignRelayEntry.Select(seed,true)==Intent.Open,"desktop campaign");
        Check(CampaignRelayEntry.Select(seed,false)==Intent.Refuse&&
              CampaignRelayEntry.Select(new[]{"DropIt",CampaignRelayEntry.Flag},true)==Intent.Refuse&&
              CampaignRelayEntry.Select(new[]{"DropIt","-campaignSlice"},true)==Intent.Off,"no fallback");
        Check(CampaignRelayEntry.Select(seed.Concat(new[]{"-campaignArtPilot","-screen-width","498","-screen-height","366",
            "-screen-fullscreen","0","-noShake","-reducedMotion","-logFile","relay.log"}).ToArray(),true)==Intent.Open,
            "harmless display options");
        Check(CampaignRelayEntry.Select(new[]{"DropIt","-logFile","-campaignSlice","file.log",CampaignRelayEntry.Flag},true)==Intent.Refuse&&
            CampaignRelayEntry.Select(seed.Concat(new[]{"-screen-height","-campaignArtPilot","600"}).ToArray(),true)==Intent.Refuse,
            "do not swallow a missing argument");
        foreach(string bad in new[]{"-campaignSlice",CampaignRelayEntry.Flag,CampaignRelayEntry.Flag+"=true","-campaignRelay",
            "-campaignWalletPilot","-campaignServicePilot","-campaignRazPilot","-campaignCore51Preview","-campaignCore51Pilot",
            "-campaignCore51CopyV1","-campaignUpperRoutesPreview","-campaignUpperProgressPreview","-campaignUpperSpringPreview",
            "-campaignFirstMilestonePreview","-batchmode","-nographics","-layoutSeed","-devInfiniteMass","-replay",
            "-campaignProof","-economyProof","-campaignMicro","-screen-height","-rewind","-shortTower","-fastStartPilot",
            "-campaignWorkshopPractice","-campaignServicePractice","-belowDeckShowroom"})
            Check(CampaignRelayEntry.Select(seed.Append(bad).ToArray(),true)==Intent.Refuse,"conflict escaped: "+bad);
        Check(CampaignRelayControls.Arrows(false,false)==0&&CampaignRelayControls.Arrows(true,true)==2&&
            CampaignRelayControls.Arrows(true,false)==-1&&CampaignRelayControls.Arrows(false,true)==1,"one fresh arrow");
        var normal=new Memory{RelayOnly=false};var special=new Memory();
        Check(!new CampaignRelayAccount(normal,48).Ledger.Available&&normal.Reads==0,"new route cannot read old ledger");
        Check(!new Core51Pilot(special,48).Available&&special.Reads==0,"old route cannot read new ledger");
        var mode=new CampaignRelayAccount(special,48);
        var old=new Core51Pilot(normal,48);
        var body=new Fall();body.SetStack(Stock(41));body.Release();
        Check(mode.Ledger.Begin(body)==0&&mode.Flight==null,"ordinary bypass refused");
        var relay=mode.Install(Stock(41));
        foreach(bool dev in new[]{true,false})
        {
            body=new Fall();body.SetStack(relay,dev);
            if(!dev)Check(body.ForcePickupForProof(0),"forced proof socket");
            body.Release();
            Check(mode.Ledger.Begin(body)==0&&old.Begin(body)==0,"developer and synthetic excluded");
        }
        body=new Fall();body.SetStack(relay);body.Release();
        Check(old.Begin(body)==0,"stock authority cannot pay a relay");
        var foreign=new Fall();foreign.SetStack(new CampaignRelayCourse(Stock(41)).Deck);foreign.Release();
        Check(mode.Ledger.Begin(foreign)==0,"foreign deck with same seed");
    }

    static void Negative()
    {
        var file=new Memory();
        var p=new Player(new CampaignRelayAccount(file,48),41);
        Check(CampaignRelayControls.Select(p.Mode,p.Body,true,false,true,false)==InputIntent.None&&
            CampaignRelayControls.Select(p.Mode,p.Body,true,false,false,true)==InputIntent.None,"no unearned alignment or replay");
        p.Start(0,false);p.Drive(false);
        var h=p.Body.Events[0];
        p.Body.Events[0]=new Fall.Impact(h.Floor,h.X+.1,h.Time,h.Speed,h.NominalResistance,storey:h.Storey);
        Check(p.Economy.Finish(p.Body)==EconomyFinish.None&&p.Mode.Capacity==0&&p.Ledger.Profile.Balance==0,
            "rewritten transcript grants neither Cr nor impulses");
        p.Try(0,manual:false);
        Check(p.Mode.Capacity==1&&!p.Mode.CanRepeat,"only actual paid recovery");
        p.Start(p.Plan.Approach,false);p.Drive(true);
        var serial=p.Ledger.ActiveRun;
        Check(p.Ledger.Finish(serial+1,p.Body)==EconomyFinish.None,"wrong serial");
        p.Economy.Cancel();
        Check(p.Mode.Capacity==1&&p.Mode.Flight==null&&!p.Mode.CanRepeat,"cancelled proof grants no memory");
        p.Start(p.Plan.Approach,false);p.Drive(true);
        file.Lock=true;
        Check(p.Economy.Finish(p.Body)==EconomyFinish.Unavailable&&p.Mode.Flight==null&&
            !p.Mode.CanRepeat&&file.Stored.Earned.DeepestOpen==2,"failed commit grants no movement");
        file.Lock=false;
        var q=new Player(new CampaignRelayAccount(file,48),41);
        Check(q.Mode.Capacity==1&&q.Ledger.Profile.Balance==8,"abandoned reservation recovered");
        q.Try(q.Plan.Approach);
        Check(q.Mode.Capacity==2&&q.Mode.CanRepeat,"ground truth earned");
        foreach(bool align in new[]{true,false})
        {
            Check(CampaignRelayControls.Select(q.Mode,q.Body,false,false,align,!align)==InputIntent.None&&
                CampaignRelayControls.Select(q.Mode,q.Body,true,true,align,!align)==InputIntent.None&&
                CampaignRelayControls.Select(q.Mode,q.Body,true,false,true,true)==InputIntent.None,
                "modal, focus and ambiguous input");
        }
        q.Start(0,true);
        Check(CampaignRelayControls.Select(q.Mode,q.Body,true,false,true,false)==InputIntent.None,"no alignment during flight");
        var flight=q.Mode.Flight;
        flight.Frame(.1,0);flight.Frame(.1,1);
        Check(!flight.Repeating,"arrow cancels autopilot before a cue");
        while(flight.Offer<0&&flight.Live)flight.Frame(.1,1);
        Check(flight.Offer==0&&flight.Spent==0,"early held arrow cannot commit");
        var then=flight.Body.Time;
        flight.Frame(50,1,false);
        Check(flight.Remaining==CampaignRelayCourse.Window&&then==flight.Body.Time,"lost focus does not drain the cue");
        flight.Frame(.1,1);flight.Frame(.1,0);flight.Frame(.1,2);
        Check(flight.Spent==0&&flight.Offer==0,"both directions rejected");
        flight.Frame(.1,0);
        int right=CampaignRelayCard.Project(q.Mode,q.Body).Direction;
        flight.Frame(.1,right);
        Check(flight.Spent==1&&flight.AutoMoves==0,"fresh manual choice after focus");
        q.Economy.Cancel();
        var next=new CampaignDeck(163,v=>q.Mode.Install(Stock(v)));
        var played=new Queue<ulong>();
        for(int i=0;i<32;i++)
        {
            var tower=next.Next();
            Check(q.Mode.Capacity==2&&!q.Mode.CanRepeat&&q.Mode.Course.Deck==tower&&!played.Contains(tower.RouteKey),
                "another layout keeps rack, not keys or a recently played route");
            played.Enqueue(tower.RouteKey);
            if(played.Count>4)played.Dequeue();
        }
    }

    static void Files()
    {
        string root=Directory.CreateTempSubdirectory("dropit-relay-account-").FullName;
        try
        {
            string path=Path.Combine(root,Core51File.RelayNamespace,Core51File.Filename);
            var prior=new[]{(CampaignWalletFile.Namespace,CampaignWalletFile.Filename),
                (CampaignWalletFile.RazNamespace,CampaignWalletFile.Filename),
                (Core51PublicEntry.Namespace,Core51File.Filename),(Core51File.Namespace,Core51File.Filename)};
            foreach(var pair in prior)File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(root,pair.Item1)).FullName,pair.Item2),"sentinel");
            Check(CampaignRelayAccount.Open(root,"48")==null&&!File.Exists(path),"invalid unversioned quote cannot open any profile");
            var first=new Player(CampaignRelayAccount.Open(root,quote),41);
            first.Try(0,manual:false);first.Try(first.Plan.Approach);
            Check(first.Economy.BuyInsight()==EconomyPurchase.Bought,"real Průsvit");
            int balance=first.Ledger.Profile.Balance;
            byte[] data=File.ReadAllBytes(path);
            Check(!Core51File.Decode(File.ReadAllText(path),out _,Core51PublicEntry.StoreSchema),"separate schema");
            var second=new Player(CampaignRelayAccount.Open(root,quote),41);
            Check(second.Mode.Capacity==2&&second.Ledger.Profile.Insight&&second.Ledger.Profile.Balance==balance,
                "restart retains confirmed rack and purchase");
            Check(first.Ledger.Begin(Released(first.Plan.Deck))==0&&!first.Ledger.Available,"old instance cannot overwrite a newer lease");
            second.Start(second.Plan.Approach,false);second.Drive(true);second.Settle();
            Check(second.Mode.Capacity>=3,"new lease can earn");
            File.WriteAllText(path,"unknown");
            Check(CampaignRelayAccount.Open(root,quote)==null&&File.ReadAllText(path)=="unknown","corrupt means no overwrite");
            foreach(var pair in prior)Check(File.ReadAllText(Path.Combine(root,pair.Item1,pair.Item2))=="sentinel","old profile untouched");
            Check(data.Length>0,"new dedicated file");
        }
        finally {Directory.Delete(root,true);}
        static Fall Released(TowerStack tower)
        {
            var f=new Fall();f.SetStack(tower);f.Release();return f;
        }
    }

    static void ExactPrefix()
    {
        int n=0;
        var rates=new[]{15,24,60,144};
        foreach(int learn in rates)foreach(int replay in rates)foreach(bool pause in new[]{true,false})
        {
            var p=new Player(new CampaignRelayAccount(new Memory(),48),41,learn);
            p.Body.HitPause=pause;
            p.Try(0,manual:false);
            p.Body.Aim(p.Plan.Approach);
            Check(CampaignRelayControls.Lens(p.Mode,p.Body)==null,"no paid lens hint before purchase");
            Check(p.Economy.BuyInsight()==EconomyPurchase.Bought&&CampaignRelayControls.Lens(p.Mode,p.Body)=="Impuls vlevo",
                "earned insight predicts the first correction, not a second impossible static opening");
            p.Try(p.Plan.Approach);
            for(int i=0;i<5;i++)p.Try(0,true);
            var events=p.Body.Events.Take(p.Body.Count).ToArray();
            int learned=p.Mode.Notes.Learned;
            p.Hz=replay;p.Body.HitPause=!pause;
            p.Try(0,true,manual:false,noIncome:true);
            Check(p.Mode.Notes.Learned==learned&&p.Body.Count==events.Length&&
                p.Body.Events.Take(p.Body.Count).SequenceEqual(events),"T keeps all contacts across frame rate / F2 changes");
            n++;
        }
        Console.WriteLine($"PASS {n} exact learned prefixes with a frame-rate change and/or swapped F2 setting.");
    }

    static void PlayerModeIntegration()
    {
        quote=File.ReadAllText(QuoteFile);
        var normal=new[]{"DropIt"};
        Check(DropItModeMenu.Available(normal,true)&&!DropItModeMenu.Relay(normal,true,false)&&
            DropItModeMenu.Relay(normal,true,true)&&!DropItModeMenu.Relay(normal,false,true),"normal entry and back");
        var framed=new[]{"DropIt","-force-metal","-screen-width","498","-screen-height","366",
            "-screen-fullscreen","0","-logFile","relay player.log"};
        Check(DropItModeMenu.Available(framed,true)&&DropItModeMenu.Relay(framed,true,true)&&
            !DropItModeMenu.Relay(framed,true,false)&&!DropItModeMenu.Available(framed,false),"framed real launch");
        foreach(var invalid in new[]{new[]{"-logFile","-layoutSeed"},new[]{"-logFile"," "},new[]{"-logFile"},
            new[]{"-screen-width","498","-devInfiniteMass"},new[]{"-screen-height","0"},
            new[]{"-screen-width","99999"},new[]{"-screen-fullscreen","2"},new[]{"-screen-width","498.5"},
            new[]{"-screen-height","-campaignSlice"}})
            Check(!DropItModeMenu.Available(normal.Concat(invalid).ToArray(),true),"invalid display option escaped");
        foreach(var f in new[]{"-layoutSeed","-campaignSlice","-campaignRelayPilot","-campaignProof","-devInfiniteMass","-economyFlat24Pilot"})
            Check(!DropItModeMenu.Available(new[]{"DropIt",f},true),"flag entered game menu");
        for(uint i=0;i<64;i++)
        {
            uint seed=41+i*67301;
            var dir=Directory.CreateTempSubdirectory("dropit-mode-check-");
            try
            {
                string root=dir.FullName;
                var wallet=new CampaignWalletFile(root);
                Check(wallet.TryCommit(default,CampaignCredits.Settle(default,1,2,0)),"valid legacy account");
                var unrelated=new EconomyFile(root,EconomyPricing.Mixed24FlatV3);
                var oldMixed=new EconomyProfile(1,RunEconomy.WarmupReward,true,false,false,false,
                    new EconomyReceipt(1,0,0,RunEconomy.WarmupReward,0,0,RunEconomy.WarmupReward));
                Check(unrelated.TryCommit(default,oldMixed)&&unrelated.TryLoad(out var beforeMix)&&beforeMix.Equals(oldMixed),"valid Mixed24 account");
                string[] before=Directory.GetFiles(root,"*",SearchOption.AllDirectories);
                var oldFiles=before.ToDictionary(n=>n,n=>File.ReadAllBytes(n));
                var a=new Player(CampaignRelayAccount.Open(root,quote,true),seed,24);
                a.Try(0,manual:false);a.Try(0,manual:false);
                Check(a.Body.Depth==18&&CampaignRelayCard.Project(a.Mode,a.Body).Heading=="KROUŽEK MINUT","first ring hint");
                a.Try(a.Plan.Approach,manual:false);
                Check(a.Body.Depth==36&&a.Mode.Capacity==1&&CampaignRelayCard.Project(a.Mode,a.Body).Heading=="CHYBĚLA ŠIPKA","miss");
                a.Try(a.Plan.Approach);
                Check(a.Body.Depth==54&&a.Mode.Capacity==2&&CampaignRelayCard.Project(a.Mode,a.Body).Heading=="DRUHÝ IMPULS","paid breakthrough");
                a.Try(0,true,manual:false,noIncome:true);
                Check(a.Body.Depth==54&&CampaignRelayCard.Project(a.Mode,a.Body).Heading!="DRUHÝ IMPULS","silent repeat");
                a.Economy.Cancel();
                var legacy=new Player(CampaignRelayAccount.Open(root,quote),seed,24);
                Check(legacy.Mode.Capacity==2&&!legacy.Mode.CanRepeat&&legacy.Ledger.Profile.Balance==a.Ledger.Profile.Balance&&legacy.Ledger.DeepestOpen==a.Ledger.DeepestOpen,"existing CLI account reads same player data");
                legacy.Economy.Cancel();
                var b=new Player(CampaignRelayAccount.Open(root,quote,true),seed,24);
                Check(b.Mode.Capacity==2&&!b.Mode.CanRepeat&&b.Plan[1].BonusRank==9,"same account and real fork across reload");
                b.Try(b.Plan.Approach);
                Check(b.Body.Depth==78&&!b.Mode.LastRefill,"manual clear branch");
                b.Economy.Cancel();
                Check(unrelated.TryLoad(out var returned)&&returned.Equals(oldMixed),"return to untouched Mixed24");
                Check(oldFiles.All(x=>File.ReadAllBytes(x.Key).SequenceEqual(x.Value)),"unrelated profiles mutated");
            }
            finally { dir.Delete(true); }
            var other=Directory.CreateTempSubdirectory("dropit-mode-risk-");
            try
            {
                var risk=new Player(CampaignRelayAccount.Open(other.FullName,quote,true),seed,24);
                risk.Try(0,manual:false);risk.Try(risk.Plan.Approach);
                risk.Try(0,true,risk:true);
                Check(risk.Body.Depth==108&&risk.Mode.LastRefill&&risk.Body.Events.Take(risk.Body.Count)
                    .Any(x=>x.Storey==9&&x.IsFixture&&x.Open),"real fork hit, refill and fresh stroke");
                risk.Try(0,true,manual:false,noIncome:true);
                Check(!risk.Mode.LastRefill,"no reused refill");
            }
            finally { other.Delete(true); }
        }
        for(uint i=0;i<64;i++)
        {
            uint seed=127u+i*93697;
            var dir=Directory.CreateTempSubdirectory("dropit-conference-fork-");
            try
            {
                Player Walk(string name)
                {
                    string root=Directory.CreateDirectory(Path.Combine(dir.FullName,name)).FullName;
                    var p=new Player(CampaignRelayAccount.Open(root,quote,true),seed,new[]{15,24,60,144}[i%4]);
                    p.Try(0,manual:false);
                    p.Try(p.Plan.Approach);
                    p.Try(p.Plan.Approach,risk:false);
                    p.Try(p.Plan.Approach,risk:false);
                    Check(p.Body.Depth==108&&p.Mode.Capacity==4,"prepaid progression to second fork");
                    Check(p.Plan[3].BonusRank==19&&p.Plan[3].BonusSide==p.Plan.Mirror&&
                        p.Plan.Deck[19].Fixture==FloorFixture.Conference,"real mirrored conference receiver");
                    var shells=new int[UpperPoolDemand.Kinds];var fixtures=new int[UpperPoolDemand.Fixtures];
                    UpperPoolDemand.Read(p.Plan.Deck,shells,fixtures);UpperPoolDemand.Validate(shells,fixtures);
                    return p;
                }
                var bypass=Walk("clear");var strike=Walk("conference");var miss=Walk("unused");
                bool Broke(Player p)=>p.Body.Events.Take(p.Body.Count).Any(x=>x.Storey==19&&x.IsFixture&&x.Open);
                bypass.Try(0,true,risk:false);
                strike.Try(0,true,risk:true);
                miss.ManualLimit=4;miss.Try(0,true,risk:true);
                Check(bypass.Body.Depth==138&&!bypass.Body.Events.Take(bypass.Body.Count).Any(x=>x.Storey==19&&x.IsFixture)&&!bypass.Mode.LastRefill,"clear path survives but does not refill");
                Check(strike.Body.Depth==156&&Broke(strike)&&strike.Mode.LastRefill,"conference breaks, refills and allows a new stroke");
                Check(CampaignRelayCard.Project(bypass.Mode,bypass.Body).Heading=="ČISTÝ PRŮLET"&&
                    CampaignRelayCard.Project(strike.Mode,strike.Body).Heading=="STŮL ROZBITÝ"&&
                    miss.Body.Depth==138&&Broke(miss)&&miss.Mode.LastRefill&&
                    CampaignRelayCard.Project(miss.Mode,miss.Body).Heading=="STŮL DOBIL IMPULS","distinct outcomes from real falls");
                strike.Try(0,true,manual:false,noIncome:true);
                Check(!strike.Mode.LastRefill&&strike.Mode.SecondForkResult==CampaignRelayAccount.ConferenceResult.None&&strike.Ledger.Profile.Receipt.Credited==0,"repeat cannot farm conference");
            }
            finally { dir.Delete(true); }
        }
        Console.WriteLine("PASS 64 second forks: 138m clean or 156m after physically breaking conference table and using a fresh stroke; no repeat reward.");

        for(uint i=0;i<64;i++)
        {
            uint seed=347u+i*56393;
            var dir=Directory.CreateTempSubdirectory("dropit-bistro-fork-");
            try
            {
                Player Walk(string name,bool bistro)
                {
                    string root=Directory.CreateDirectory(Path.Combine(dir.FullName,name)).FullName;
                    var p=new Player(CampaignRelayAccount.Open(root,quote,true),seed,new[]{15,24,60,144}[i%4]);
                    p.Try(0,manual:false);p.Try(p.Plan.Approach);
                    for(int step=0;step<4;step++)p.Try(p.Plan.Approach,risk:false);
                    Check(p.Body.Depth==156&&p.Mode.Capacity==6,"sixth ring actually earned");
                    Check(p.Plan[5].Split&&p.Plan[5].BonusSide==0&&p.Plan.Deck[26].Fixture==FloorFixture.Bistro&&
                        p.Plan.Deck[26].Shell==RoomShell.Bistro,"real bistro not a hidden extra recharge");
                    var shells=new int[UpperPoolDemand.Kinds];var fixtures=new int[UpperPoolDemand.Fixtures];
                    UpperPoolDemand.Read(p.Plan.Deck,shells,fixtures);UpperPoolDemand.Validate(shells,fixtures);
                    p.TakeBistro=bistro;p.Try(0,true);
                    Check(p.Body.Depth==180&&!p.Mode.LastRefill,"both routes reach shared next seam with no refill");
                    return p;
                }
                var bypass=Walk("clear",false);var strike=Walk("bistro",true);
                var a=bypass.Body.Events.Take(bypass.Body.Count).ToArray();
                var b=strike.Body.Events.Take(strike.Body.Count).ToArray();
                Check(!a.Any(x=>x.Storey==26&&x.IsFixture)&&b.Count(x=>x.Storey==26&&x.IsFixture&&x.Open)==1,
                    "real counter break and real clear line");
                var counter=b.Single(x=>x.Storey==26&&x.IsFixture&&x.Open);
                Check(!counter.Bypassed&&counter.Energy-counter.Left==9&&
                    strike.Ledger.Profile.Receipt.Fixtures==bypass.Ledger.Profile.Receipt.Fixtures+1,
                    "real resistance and one earned cabinet credit on previously undiscovered zone");
                strike.Try(0,true,manual:false,noIncome:true);
                Check(!strike.Mode.LastRefill&&strike.Ledger.Profile.Receipt.Credited==0,"no point farming");
            }
            finally { dir.Delete(true); }
        }
        Console.WriteLine("PASS 64 post-156m forks: genuine café break vs no-contact bypass, 180m shared, one earned cabinet Cr vs none, replay +0.");

        for(uint i=0;i<4;i++)
        {
            var dir=Directory.CreateTempSubdirectory("dropit-mode-core-");
            try
            {
                Campaign(0x1eabd874u+i*67301,24,i%2==0,false,dir.FullName);
                Check(CampaignRelayAccount.Open(dir.FullName,quote,true).Ledger.Won,"saved win after physical second hit");
            }
            finally { dir.Delete(true); }
        }
        Console.WriteLine("PASS four full selected-mode campaigns: locked cap, first contact, real purchase, second impact, reopened win.");
        Console.WriteLine("PASS 64 seeds: normal selection, diagnostic isolation, disk reopen in either Relay entry, 36/54/78/108, repeat +0.");
    }

    static (double,double,double,int,int,int) Campaign(uint seed,int hz,bool risk,bool errors,string playerRoot=null)
    {
        var mem=new Memory();
        Check(Core51PublicEntry.ReadPrice(quote,out int price)&&price==48,"original price resource");
        var p=new Player(playerRoot==null?new CampaignRelayAccount(mem,price):
            CampaignRelayAccount.Open(playerRoot,quote,true),seed,hz);
        Check(p.Mode.Capacity==0&&!p.Mode.CanRepeat&&p.Ledger.Profile.Balance==0,"empty start");
        p.Try(0,manual:false);
        var intro=p.Ledger.Profile.Receipt;
        Check(p.Body.Depth==18&&intro.Warmup==8&&intro.Credited==8+intro.Fixtures&&p.Mode.Capacity==1&&p.Mode.Gained,
            $"two warmups worth 8 Cr plus actual fixtures: {p.Body.Depth}m, {p.Ledger.Profile.Balance}Cr, {p.Mode.Capacity} slots");
        Check(p.Economy.BuyInsight()==EconomyPurchase.Bought&&p.Ledger.Profile.Balance==intro.Fixtures&&
            p.Economy.BuyInsight()==EconomyPurchase.Owned,"same price, once");
        p.Try(0,manual:false,noIncome:true);
        p.Try(p.Plan.Approach);
        Check(p.Body.Depth==54&&p.Mode.Capacity==2&&p.Mode.CanRepeat,"real second impulse");
        p.Try(p.Plan.Approach,manual:false,noIncome:true);
        Check(p.Body.Depth==36&&p.Mode.Capacity==2,"manual R never inherits steering");
        uint x=seed^0xa37e950b;
        int guard=0;
        while(!p.Ledger.Seen&&++guard<220)
        {
            int old=p.Mode.Capacity;
            x=unchecked(x*1664525u+1013904223u);
            bool error=errors&&x>>30==0;
            var outcome=p.Try(0,true,risk:risk,fumble:error);
            if(error)
            {
                if(p.Ledger.Profile.Receipt.Credited>0)echoIncome++;
                Check(p.Mode.Capacity==old&&p.Ledger.Profile.Receipt.Credited==0,
                    "no slot or cabinet drift for missing the new turn");
            }
            else Check(p.Mode.Capacity>old||p.Ledger.Seen,"advance through a real seam");
            Check(outcome==(p.Ledger.Seen?Core51Outcome.Reveal:Core51Outcome.None)&&!p.Ledger.Won,"first hit is never a win");
        }
        Check(p.Ledger.Seen&&p.Ledger.CanBuyCore&&p.Ledger.Profile.Balance>=price&&p.Ledger.Quote==price&&
            p.Journey.Milestones.HasReached(CampaignPhase.Ground)&&p.Journey.Milestones.PreCore,"real cap and first contact");
        int before=p.Ledger.Profile.Balance;
        Check(p.Ledger.BuyCore()==EconomyPurchase.Bought&&p.Ledger.Equipped&&p.Ledger.Profile.Balance==before-price,
            "single purchase and equip");
        int learned=p.Mode.Notes.Learned;
        Check(learned==p.Plan.Count-1,"last crossing is not automated");
        Check(p.Try(0,true,risk:risk)==Core51Outcome.Win&&p.Ledger.Won&&p.Body.StopFloor==381,"real second hit wins");
        won++;
        return (p.Ground,p.Plant-p.Ground,p.Wall-p.Plant,p.Attempts,p.Skipped,p.Automatic);
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.SequenceEqual(new[]{"--player-mode"})){PlayerModeIntegration();return;}
        bool tempo=args.Length>0&&args[0]=="--tempo";
        bool cue=args.Length>0&&args[0]=="--cue";
        if(tempo||cue)args=args.Skip(1).ToArray();
        bool all=args.SequenceEqual(new[]{"--holdout"});
        Check(all||args.Length==0,"optional --tempo or --cue, then --holdout");
        quote=File.ReadAllText(QuoteFile);
        if(tempo){Tempo(all?512:4);return;}
        if(cue){Cue(all);return;}
        Policy();Negative();Files();ExactPrefix();
        // Keep integration and adverse-path samples out of campaign totals.
        paid=absorbed=won=repeatZero=failures=echoIncome=0;
        minTime=double.MaxValue;maxTime=0;
        var times=new List<(double upper,double plant,double deep,int runs,int skips,int auto)>();
        uint seed=0x1eabd874;
        int n=all?512:4;
        var seen=new HashSet<uint>();
        uint physics=0x7f17a62d;
        for(int i=0;i<512;i++){physics=unchecked(physics*1664525u+1013904223u);seen.Add(physics);}
        for(int i=0;i<n;i++)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            Check(seen.Add(seed),"disjoint account holdout");
            times.Add(Campaign(seed,new[]{15,24,60,144}[(i+i/4)%4],i%2==0,i%4>=2));
        }
        double Median(IEnumerable<double> numbers){var a=numbers.OrderBy(t=>t).ToArray();return (a[a.Length/2]+a[(a.Length-1)/2])*.5;}
        Console.WriteLine($"Actual releases: {n} fresh campaigns, {paid} committed receipts, {repeatZero} same-route zeros; {absorbed} refills, {won} second-hit wins.");
        Console.WriteLine($"Rollbacks, stale reservations, invalid accounts, tampering, foreign layouts, false starts and mixed flags refused. {failures} missed turns.");
        Console.WriteLine($"Recorded prefix on a missed new turn: {echoIncome} nonzero receipts.");
        Console.WriteLine($"Manual responses {minTime:F3}–{maxTime:F3}s. No measurements of players, rendering or network.");
        for(int i=0;i<4;i++)
        {
            var g=times.Where((t,k)=>k%4==i).ToArray();
            Console.WriteLine($"Policy {i} (prefer recharge {i%2==0}, 25% miss chance {i>=2}): medians {Median(g.Select(t=>(double)t.runs)):F1} attempts, "+
                $"{Median(g.Select(t=>t.upper/60)):F1}/{Median(g.Select(t=>t.plant/60)):F1}/{Median(g.Select(t=>t.deep/60)):F1} min; "+
                $"total {Median(g.Select(t=>(t.upper+t.plant+t.deep)/60)):F1} min, auto moves {Median(g.Select(t=>(double)t.auto)):F0}.");
        }
        Console.WriteLine($"PASS {checks} checks. Simulation, no between-attempt time, no human pacing claim.");
    }
}

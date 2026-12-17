using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using Intent=DropIt.FirstMilestoneLaunch.Intent;

internal static partial class CampaignRelayAccountAudit
{
    static int clues,splitClues,directedClues,bonusClues,finalCues,identical,paired,cueWins;
    static double minClue=1000,maxClue=0;
    static void CueFlags()
    {
        const string flag=CampaignRelayEntry.CueFlag;
        var regular=new[]{"DropIt","-campaignSlice",CampaignRelayEntry.Flag};
        var valid=regular.Append(flag).ToArray();
        Check(CampaignRelayEntry.Select(regular,true)==Intent.Open&&CampaignRelayEntry.Select(valid,true)==Intent.Open&&
            CampaignRelayEntry.Select(valid,false)==Intent.Refuse&&
            CampaignRelayEntry.Select(new[]{"DropIt",flag},true)==Intent.Refuse&&
            CampaignRelayEntry.Select(valid.Append(flag).ToArray(),true)==Intent.Refuse,"separate opt-in, real release only");
        foreach(string deny in new[]{"-layoutSeed","-devInfiniteMass","-campaignWalletPilot","-campaignProof",
            "-campaignRelayCuePreview=1","-campaignRelayArchivePreview","-campaignSmashPilot","-campaignWorkshopPractice"})
            Check(CampaignRelayEntry.Select(valid.Append(deny).ToArray(),true)==Intent.Refuse,"reject "+deny);
        Check(CampaignRelayEntry.Select(regular.Append("-logFile").Append(flag).ToArray(),true)==Intent.Refuse,
            "a flag cannot take the place of a log path");
        Check(CampaignRelayAccount.PreviewCue("bad quote")==null,"no invented prices");
    }

    static void SameCard(in CampaignRelayCard a,in CampaignRelayCard b)
    {
        Check(a.Prompt==b.Prompt&&a.Tone==b.Tone&&a.Direction==b.Direction&&a.Bonus==b.Bonus&&
            a.Charges==b.Charges&&a.Meter==b.Meter&&a.Heading==b.Heading&&a.Detail==b.Detail,
            "actual current prompt identical, same controls and strength");
    }

    static void PairedCue(Player a,Player b,double aim,bool echo,bool hold,bool opposite,bool fumble)
    {
        a.Start(aim,echo);b.Start(aim,echo);
        var r=a.Mode.Flight;var s=b.Mode.Flight;
        double wall=0,noticedAt=0;
        var tip=default(CampaignRelayCard.Notice);
        bool hasNotice=false,compared=false,finalCaptured=false;
        int n=-1,stalls=0;
        for(int frame=0;frame<500*a.Hz&&r.Live;frame++)
        {
            double dt=1d/a.Hz;
            int k=0,i=r.Offer;
            Check(r.Offer==s.Offer&&r.Borrowing==s.Borrowing&&r.Fast==s.Fast&&
                r.AutoMoves==s.AutoMoves&&r.Remaining==s.Remaining,
                "same readiness, window, tempo and control ownership");
            if(CampaignRelayCard.TryNotice(b.Mode,b.Body,out var now))
            {
                var old=CampaignRelayCard.Project(a.Mode,a.Body);
                var card=CampaignRelayCard.Project(b.Mode,b.Body);
                Check(b.Ledger.Profile.Insight&&s.HandoffSoon&&!s.Fast&&s.SettledDirection&&s.Repeating&&
                    s.Upcoming==s.AutoMoves&&s.AutoMoves==b.Mode.Notes.Learned&&now.Next<b.Plan.Count-1&&
                    !card.Prompt&&card.Meter==0&&card.Direction==0&&card.Bonus==0&&
                    old.Heading=="PŘIPRAV SE!"&&card.Heading.StartsWith("PŘÍŠTÍ:",StringComparison.Ordinal)&&
                    card.Detail.IndexOf("kroužku",StringComparison.Ordinal)>=0,
                    "visible advice, no interactive glyph/meter/early action nor extra unlocked choice");
                if(!hasNotice)
                {
                    hasNotice=true;tip=now;noticedAt=wall;
                    clues++;
                    if(tip.Direction==0)splitClues++;else directedClues++;
                    if(tip.Bonus!=0)bonusClues++;
                }
                else Check(now.Next==tip.Next&&now.Direction==tip.Direction&&now.Bonus==tip.Bonus,"stable advice");
            }
            if(i>=0&&!r.Borrowing)
            {
                var old=CampaignRelayCard.Project(a.Mode,a.Body);
                var live=CampaignRelayCard.Project(b.Mode,b.Body);
                SameCard(old,live);
                if(i!=n)
                {
                    n=i;stalls=0;
                    Check(s.Remaining==CampaignRelayCourse.Window&&live.Meter==1,"full window after real pickup");
                    if(i==b.Plan.Count-1){Check(!hasNotice||tip.Next!=i,"no early final direction");finalCaptured=true;}
                    if(hasNotice&&!compared)
                    {
                        Check(i==tip.Next&&s.AutoMoves==i&&s.Spent==i&&!s.Fast&&!s.Repeating&&
                            live.Direction==tip.Direction&&live.Bonus==tip.Bonus,
                            "shown direction or refill corresponds exactly to the first real choice");
                        double lead=wall-noticedAt;
                        Check(lead>=.50&&lead<=4,"real and readable pre-cue period");
                        minClue=Math.Min(minClue,lead);maxClue=Math.Max(maxClue,lead);
                        compared=true;
                    }
                }
                double age=CampaignRelayCourse.Window-r.Remaining;
                if(stalls<2&&age>=.90+.18*stalls){stalls++;dt=.183;}
                if(!fumble&&age>=1.20-1e-10)
                    k=live.Direction!=0?live.Direction:live.Bonus!=0?(opposite?-live.Bonus:live.Bonus):opposite?1:-1;
            }
            else if(echo&&s.Repeating&&b.Mode.Notes.Learned==b.Plan.Count-1)
            {
                // In the last return, *every* frame before the real cue
                // is generic preparation, not a directional forecast.
                Check(!hasNotice&&!CampaignRelayCard.TryNotice(b.Mode,b.Body,out _),"no final approach notice");
            }
            r.Frame(dt,k,holdT:hold);s.Frame(dt,k,holdT:hold);
            a.Journey.Observe(a.Body);b.Journey.Observe(b.Body);
            wall+=dt;
            if(k!=0)
                Check(r.Spent==i+1&&s.Spent==i+1&&r.LastPress==s.LastPress&&s.LastPress>=1.20-1e-9&&
                    s.LastPress<CampaignRelayCourse.Window,"same late manual response, never read as early input");
        }
        Check(r.Spent==s.Spent&&r.AutoMoves==s.AutoMoves&&r.Refilled==s.Refilled&&
            a.Body.State==Fall.Phase.Stopped&&b.Body.State==Fall.Phase.Stopped&&
            a.Body.Count==b.Body.Count&&a.Body.StopFloor==b.Body.StopFloor&&a.Body.Depth==b.Body.Depth&&
            a.Body.Time==b.Body.Time&&a.Body.X==b.Body.X&&a.Body.OpenedCount==b.Body.OpenedCount&&
            a.Body.Events.Take(a.Body.Count).SequenceEqual(b.Body.Events.Take(b.Body.Count)),"no effect on physical proof");
        Check(!hasNotice||compared,"no phantom cue on uninterrupted play");
        if(finalCaptured)finalCues++;
        Check(a.Settle()==b.Settle()&&a.Ledger.Profile.Equals(b.Ledger.Profile)&&a.Ledger.Won==b.Ledger.Won&&
            a.Mode.Capacity==b.Mode.Capacity&&a.Mode.Notes.Learned==b.Mode.Notes.Learned,"same receipts and results");
        identical+=a.Body.Count;paired++;
    }

    static void OneCueCampaign(uint seed,int hz,int sample)
    {
        Check(Core51PublicEntry.ReadPrice(quote,out int price),"same published quote");
        var a=new Player(new CampaignRelayAccount(new Memory(),price),seed,hz);
        var b=new Player(CampaignRelayAccount.PreviewCue(quote),seed,hz);
        var normalIntro=CampaignRelayCard.Project(a.Mode,a.Body);
        var previewIntro=CampaignRelayCard.Project(b.Mode,b.Body);
        Check(normalIntro.Heading=="PRVNÍ PÁD"&&previewIntro.Heading=="NÁHLED BEZ ULOŽENÍ"&&
            previewIntro.Detail==normalIntro.Detail&&!previewIntro.Prompt&&previewIntro.Direction==0&&
            previewIntro.Meter==0&&previewIntro.Tone==normalIntro.Tone,
            "first playable screen identifies the temporary preview without changing release instructions");
        PairedCue(a,b,0,false,false,false,false);
        Check(a.Economy.BuyInsight()==EconomyPurchase.Bought&&b.Economy.BuyInsight()==EconomyPurchase.Bought&&
            a.Ledger.Profile.Balance==b.Ledger.Profile.Balance,"same real priced Průsvit");
        double offset=sample%3==0?0:sample%3==1?CampaignRelayCourse.Reach-1e-7:-CampaignRelayCourse.Reach+1e-7;
        PairedCue(a,b,a.Plan.Approach+offset,false,false,sample%2==0,false);
        for(int j=0;j<175&&!a.Ledger.Seen;j++)
        {
            bool risk=(sample&1)==0;
            bool miss=(sample&2)==2&&((j+sample*3)%11==0);
            bool hold=(j+sample)%3!=0;
            a.Body.HitPause=b.Body.HitPause=(j&3)!=1;
            PairedCue(a,b,0,true,hold,risk,miss);
        }
        Check(a.Ledger.Seen&&b.Ledger.Seen&&!a.Ledger.Won&&!b.Ledger.Won&&
            a.Mode.Notes.Learned==a.Plan.Count-1,"actual first core hit, no instant win");
        Check(a.Ledger.CanBuyCore&&b.Ledger.CanBuyCore&&a.Ledger.Quote==b.Ledger.Quote&&
            a.Ledger.BuyCore()==EconomyPurchase.Bought&&b.Ledger.BuyCore()==EconomyPurchase.Bought,"same purchase and equip");
        PairedCue(a,b,0,true,true,true,false);
        Check(a.Ledger.Won&&b.Ledger.Won,"both second contacts, no final-turn forecast");
        var persisted=CampaignRelayCard.Project(a.Mode,a.Body);
        var temporary=CampaignRelayCard.Project(b.Mode,b.Body);
        Check(persisted.Heading=="VÝHRA ULOŽENA"&&persisted.Detail=="Další pády už jsou jen tak."&&
            temporary.Heading=="NÁHLED DOKONČEN"&&temporary.Detail=="Výhra se v náhledu neukládá."&&
            temporary.Tone==persisted.Tone&&!temporary.Prompt&&temporary.Meter==0&&temporary.Direction==0,
            "a verified second hit may complete the memory preview but cannot promise persistence");
        cueWins++;
    }

    static void NoEarlyMove()
    {
        var unpack=CampaignRelayAccount.PreviewCue(quote);
        var p=new Player(unpack,41,15){HoldT=true};
        p.Try(0,manual:false);
        p.Try(p.Plan.Approach);
        p.Start(0,true);
        var f=p.Mode.Flight;
        for(int i=0;i<2000&&f.Repeating;i++)
        {
            Check(!CampaignRelayCard.TryNotice(p.Mode,p.Body,out _),"unowned glimpse");
            f.Frame(.067,0,holdT:true);
        }
        Check(f.Offer==1,"normal new cue without Průsvit");
        while(f.Live)f.Frame(.067,0);
        p.Settle(true);
        Check(p.Economy.BuyInsight()==EconomyPurchase.Bought,"real owned insight");
        p.Start(0,true);
        f=p.Mode.Flight;
        for(int i=0;i<2000&&!CampaignRelayCard.TryNotice(p.Mode,p.Body,out _);i++)
            f.Frame(.067,0,holdT:true);
        Check(CampaignRelayCard.TryNotice(p.Mode,p.Body,out var notice)&&notice.Next==1&&f.AutoMoves==1,
            "actual first matched notice");
        double saved=f.Body.Time;
        f.Freeze();f.Frame(3,1,false,true);
        Check(f.Body.Time==saved&&f.Spent==1,"blur freezes original clock; no performed hint");
        // Press prematurely during the hint, hold across the real cue.
        // Control still obeys the old key-edge rules, not the new copy.
        while(f.Live&&f.Offer<0)f.Frame(.05,1,holdT:true);
        Check(f.Offer==1&&f.Spent==1&&!f.Repeating&&f.Remaining==CampaignRelayCourse.Window,
            "an early held arrow must not auto-fire or lose a stroke");
        f.Frame(.04,1,holdT:true);
        Check(f.Spent==1,"held key still has no new edge");
        f.Frame(.04,0,holdT:true);f.Frame(.04,1,holdT:true);
        Check(f.Spent==2&&f.AutoMoves==1&&f.LastPress>0,"new real press only");
        while(f.Live)f.Frame(.05,0);
        p.Settle();
        var restart=CampaignRelayAccount.PreviewCue(quote);
        Check(!restart.Ledger.Profile.Insight&&!restart.Ledger.Seen&&restart.Ledger.Profile.Balance==0,
            "new preview process could never load the old progression");
    }

    static void Cue(bool holdout)
    {
        CueFlags();NoEarlyMove();
        uint seed=0xdda10f98;
        int n=holdout?512:4;
        var prior=new HashSet<uint>();
        foreach(uint origin in new[]{0x7f17a62du,0x1eabd874u,0x5ca7a9cdu,0x6ab7f21cu,0x791c5aa3u})
        {
            uint old=origin;
            for(int i=0;i<512;i++){old=unchecked(old*1664525u+1013904223u);prior.Add(old);}
            prior.Add(origin);
        }
        OneCueCampaign(41,24,0);
        for(int i=0;i<n;i++)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            Check(prior.Add(seed),"fresh holdout");
            OneCueCampaign(seed,new[]{15,24,60,144}[(i+i/4)%4],i+1);
        }
        Check(splitClues>0&&directedClues>0&&bonusClues>0&&finalCues>=2*(n+1),"real splits, deposits and terminal choices covered");
        Console.WriteLine($"{n} fresh seeded A/B pairs plus starter seed 41. {paired} same releases, {identical} exact contact comparisons.");
        Console.WriteLine($"{clues} notices, {directedClues} directions, {splitClues} splits, {bonusClues} true refill labels; no mismatches or phantom cues.");
        Console.WriteLine($"Paired visible lead {minClue:F3}–{maxClue:F3}s at 15/24/60/144Hz. Actual prompt stays {CampaignRelayCourse.Window:F2}s.");
        Console.WriteLine($"{finalCues} manual final approach cues with no early direction and {cueWins} purchased second hits per comparison.");
        Console.WriteLine($"PASS {checks} checks: account, focus & premature held arrow, conservation. Simulation, no native frames or observed latency.");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static partial class CampaignRelayAccountAudit
{
    static bool Same(in Fall.Impact a,in Fall.Impact b)=>
        a.Floor==b.Floor&&a.Storey==b.Storey&&a.Time==b.Time&&a.Speed==b.Speed&&a.X==b.X&&
        a.Resistance==b.Resistance&&a.NominalResistance==b.NominalResistance&&a.Energy==b.Energy&&
        a.Bypassed==b.Bypassed&&a.Open==b.Open&&a.Boosted==b.Boosted&&a.IsCoreTarget==b.IsCoreTarget;

    static void Tempo(int n)
    {
        int late=0,returns=0,pairs=0,contacts=0,misses=0;
        double minLead=double.MaxValue,minGain=1;
        var gains=new List<double>();
        var label=new List<(double tap,double hold)>();
        uint seed=0x5ca7a9cd;
        for(int sample=0;sample<n;sample++)
        {
            seed=unchecked(seed*1664525u+1013904223u);
            int hz=new[]{15,24,60,144}[(sample+sample/4)%4];
            Check(Core51PublicEntry.ReadPrice(quote,out int price),"quote");
            var a=new Player(new CampaignRelayAccount(new Memory(),price),seed,hz);
            var b=new Player(new CampaignRelayAccount(new Memory(),price),seed,hz){HoldT=true};
            bool risk=sample%2==0;
            void Pair(double x,bool auto,bool miss=false,bool manual=true)
            {
                int before=a.Mode.Notes.Learned;
                var first=a.Try(x,auto,manual,risk,miss);
                var second=b.Try(x,auto,manual,risk,miss);
                var left=a.Body;var right=b.Body;
                Check(first==second&&a.Ledger.Profile.Equals(b.Ledger.Profile)&&a.Ledger.Won==b.Ledger.Won&&
                    a.Mode.Capacity==b.Mode.Capacity&&a.Mode.Notes.Learned==b.Mode.Notes.Learned&&
                    a.Automatic==b.Automatic&&a.Turns==b.Turns&&a.Skipped==b.Skipped,"identical economy and choices");
                Check(left.Count==right.Count&&left.OpenedCount==right.OpenedCount&&left.StopFloor==right.StopFloor&&
                    left.Time==right.Time&&left.Bottom==right.Bottom&&left.X==right.X&&
                    a.TwoDecks>0&&Math.Abs(a.TwoDecks-b.TwoDecks)<1e-7,"two warmups 1x, same terminal state");
                for(int j=0;j<left.Count;j++)
                    if(!Same(left.Events[j],right.Events[j]))throw new InvalidOperationException("contact drift");
                contacts+=left.Count;pairs++;
                if(!auto){Check(a.LastFast==0&&b.LastFast==0,"hold has no effect on a manual launch");return;}
                Check(a.LastFast==0&&b.FirstCue>0,"new choice remains manual");
                if(miss){Check(b.Ledger.Profile.Receipt.Credited==0,"no return income");misses++;}
                if(b.LastFast>0)
                {
                    returns++;
                    double gap=b.FirstCue-b.LastFast;
                    minLead=Math.Min(minLead,gap);
                    Check(gap+1e-8>=CampaignRelayCourse.Window,"real-time handoff was too short");
                }
                if(before*2>=a.Plan.Count)
                {
                    double saved=1-b.FirstCue/a.FirstCue;
                    Check(saved>=.35,"less than 35 percent saved on late return");
                    minGain=Math.Min(minGain,saved);gains.Add(saved);late++;
                }
            }

            Pair(0,false,manual:false);
            Check(a.Economy.BuyInsight()==EconomyPurchase.Bought&&b.Economy.BuyInsight()==EconomyPurchase.Bought,
                "same purchase");
            Pair(a.Plan.Approach,false);
            Pair(a.Plan.Approach,false,manual:false); // no earned replay through R
            uint draw=seed^0xaa6233bd;
            for(int attempt=0;attempt<220&&!a.Ledger.Seen;attempt++)
            {
                draw=unchecked(draw*1664525u+1013904223u);
                Pair(0,true,sample%4>=2&&draw>>30==0);
            }
            Check(a.Ledger.Seen&&!a.Ledger.Won&&a.Ledger.BuyCore()==EconomyPurchase.Bought&&
                b.Ledger.BuyCore()==EconomyPurchase.Bought,"no instant win");
            Pair(0,true);
            Check(a.Ledger.Won&&b.Ledger.Won,"both second contacts");
            label.Add((a.Wall,b.Wall));
        }
        Check(returns>0&&late>0,"measured returns");
        Intervention();
        static double Median(IEnumerable<double> x){var a=x.OrderBy(d=>d).ToArray();return (a[a.Length/2]+a[(a.Length-1)/2])*.5;}
        Console.WriteLine($"Paired {n} fresh campaigns, {pairs} paired drops, {contacts} identical contacts and {misses} zero-income misses.");
        Console.WriteLine($"Held T: {returns} accelerated returns, minimum normal-speed lead {minLead:F3}s plus a complete {CampaignRelayCourse.Window:F2}s choice.");
        Console.WriteLine($"After half the switches: {late} returns, savings to first manual cue min {minGain:P1}, median {Median(gains):P1}.");
        Console.WriteLine($"Wall model: tap {Median(label.Select(x=>x.tap))/60:F1} vs hold {Median(label.Select(x=>x.hold))/60:F1} minutes. Not observed human time.");
        Console.WriteLine($"PASS {checks} checks (in addition to individual contact comparisons).");
    }

    static void Intervention()
    {
        var p=new Player(new CampaignRelayAccount(new Memory(),48),41,15);
        p.Try(0,manual:false);p.Try(p.Plan.Approach);
        for(int k=0;k<8;k++)p.Try(0,true);
        p.Start(0,true);
        var r=p.Mode.Flight;
        for(int i=0;i<200&&!r.Fast;i++)r.Frame(.2,0,holdT:true);
        Check(r.Fast&&r.Body.IsOpen(1),"start after warmups");
        double saved=r.Body.Time;
        r.Frame(50,0,false,true);
        Check(!r.Fast&&saved==r.Body.Time,"suspend");
        r.Frame(.2,0,true,true);
        Check(!r.Fast,"stale held T ignored until released");
        r.Frame(.2,0);r.Frame(.2,0,true,true);
        Check(r.Fast,"voluntary restart");
        r.Frame(.2,1,true,true);
        Check(!r.Repeating&&!r.Fast,"arrow beats T within same frame");
        while(r.Live)r.Frame(.2,0);
        p.Economy.Cancel();

        foreach(double dt in new[]{.20,.183,1d/15,1d/144})
        {
            // Different refresh cadence and freeze setting from training.
            p.Body.HitPause=!p.Body.HitPause;
            p.Start(0,true);
            var active=p.Mode.Flight;
            double wall=0,boostEnd=-1;
            for(int i=0;i<20000&&active.Repeating;i++)
            {
                active.Frame(dt,0,true,true);wall+=dt;
                if(active.Fast)boostEnd=wall;
            }
            Check(active.Offer==p.Mode.Notes.Learned&&active.Remaining==CampaignRelayCourse.Window&&
                boostEnd>0&&wall-boostEnd+1e-8>=CampaignRelayCourse.Window,"stalled-frame handoff");
            var card=CampaignRelayCard.Project(p.Mode,p.Body);
            Check(card.Prompt&&card.Meter==1,"full painted manual cue");
            while(active.Live)active.Frame(.2,0);
            p.Economy.Cancel();
        }
    }
}

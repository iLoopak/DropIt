using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class GarageAudit
{
    static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}

    sealed class Funds:ICampaignWalletStore
    {
        public CampaignWalletState Value;
        public bool TryLoad(out CampaignWalletState s){s=Value;return true;}
        public bool TryCommit(in CampaignWalletState old,in CampaignWalletState next)
        {if(!Value.Same(old)||!next.Valid)return false;Value=next;return true;}
    }
    sealed class Parts:ICampaignPartsStore
    {
        public int Value;
        public bool Read(out int value){value=Value;return true;}
        public bool Add(int from,int to){if(Value!=from)return false;Value=to;return true;}
    }
    static TowerStack Tower(uint seed)=>CampaignRootShelf.Install(CampaignFull.Build(seed,3839,true,true,true,true,true));
    static Fall Body(TowerStack tower)
    {var f=new Fall();Check(f.SetStack(tower),"actual full stack");return f;}
    static CampaignBench Ordinary(Fall f,Funds funds,Parts parts)
    {
        var mode=DropItModeMenu.Next(DropItModeMenu.Mode.Short,DropItModeMenu.Mode.Campaign);
        var acc=DropItModeMenu.OpenCampaign(new[]{"DropIt"},true,mode,true,f,()=>funds);
        var b=new CampaignBench(acc,parts);b.Layout(f);return b;
    }
    readonly struct Run
    {
        public readonly int Rank;public readonly double Seconds,First,Garage;public readonly bool Core;
        public Run(int rank,double seconds,double first,double garage,bool core)
        {Rank=rank;Seconds=seconds;First=first;Garage=garage;Core=core;}
    }
    static Run Cast(Fall f,CampaignBench bank,double x,CampaignSurvey survey=null,bool fast=false,int hz=30)
    {
        int origin=f.LaunchRank;var tower=f.Stack;int gate=Fall.GarageBerth(tower);
        f.Aim(x);f.BindBenchStrike(bank.RazInThisTower?bank.Target:default);
        var window=new UpperWindow(true);window.Begin(tower);window.Sync(f);
        Check(window.Cursor==origin&&window.SlotFor(origin)>=0,"wrong aiming scene");
        Check(f.OpenedCount==0&&f.Count==0&&f.Velocity==0,"placing generated an impact or energy");
        Check(f.Release()&&f.Velocity==(origin==0?0:Fall.HoistSpeed),"wrong release");
        var journey=new CampaignRun();journey.Begin(f,false);
        var flow=new EconomyFlow(bank);flow.Begin(f);
        Check(!bank.StationChoice&&!bank.ChangeStation(),"move during fall");
        bool accelerated=fast&&survey!=null&&survey.Begin(f,true);
        if(fast)Check(accelerated,"test promised trained roof route");
        double clock=0,first=-1,garage=-1;var dt=1d/hz;
        while(f.State==Fall.Phase.Falling)
        {
            if(survey?.Active==true)f.TickSurveyed(dt,survey);else f.Tick(dt);
            clock+=dt;window.Sync(f);journey.Observe(f);
            if(first<0&&f.Count>0)first=clock;
            if(garage<0&&(f.SurveyRank>=gate&&origin!=gate||origin==gate&&f.Count>0))garage=clock;
            Check(clock<415&&window.Cursor==f.SurveyRank,"solver or stream cursor");
        }
        Check(flow.Finish(f)==EconomyFinish.Paid&&flow.Finish(f)==EconomyFinish.None,"receipt");
        if(origin!=0)
        {
            Check(f.Events[0].Storey==origin&&f.OpenedCount==f.StopFloor-origin,"missing or synthetic garage contact");
            for(int i=0;i<origin;i++)Check(!f.IsOpen(i),"skipped slab marked open");
            for(int i=0;i<f.Count;i++)Check(f.Events[i].Storey>=origin&&!f.Events[i].Bypassed,"bypassed contact");
            Check(!journey.Milestones.CompletedIntro&&!journey.Milestones.FirstBraced,"invented milestones");
            Check(!CampaignCredits.Evidence(f,out _,out _),"alternate route accepted as a conventional roof fall");
            Check(bank.Profile.Receipt.Fixtures==0&&bank.Profile.Receipt.Warmup==0&&
                bank.Profile.Receipt.Risk==0&&bank.Profile.Receipt.Catch==0,"unseen room/intro paid");
            Check(!journey.Milestones.HasReached(CampaignPhase.Tower)&&!journey.Milestones.HasReached(CampaignPhase.Ground),"invented districts");
        }
        if(origin==0&&survey!=null)Check(survey.Learn(f),"roof survey not learned");
        bool core=journey.TakeCore(out var hit);
        Check(core==(f.StopFloor==tower.Campaign.Core)&&(!core||hit.Storey==tower.Campaign.Core),"real final contact");
        return new Run(f.StopFloor,clock,first,garage,core);
    }
    // Independent analytic comparison against the real contact-time solver.
    static int Forecast(TowerStack t,int origin,double x)
    {
        double energy=.5*Fall.HoistSpeed*Fall.HoistSpeed,from=t.BedY(origin)+Fall.HoistHeight;
        for(int i=origin;i<t.FloorCount;i++)
        {
            var room=t[i];double y=t.SurfaceY(i,x);
            if(room.TouchesFixture(x))
            {
                double table=y+Fall.Desk;
                energy=Math.Min(32,energy+Fall.G*(from-table));
                if(energy+1e-8<room.FixtureResistance)return i;energy-=room.FixtureResistance;from=table;
            }
            energy=Math.Min(32,energy+Fall.G*(from-y));
            double cost=room.Resistance(x);if(energy+1e-8<cost)return i;energy-=cost;from=y;
        }
        throw new Exception("missing terminal");
    }
    static void Starter()
    {
        var t=Tower(41);var f=Body(t);var w=new Funds();var p=new Parts();var b=Ordinary(f,w,p);
        Check(!b.ChangeStation()&&!b.GarageReady&&b.Berth==155,"fresh player saw the depot");
        var start=Cast(f,b,0);
        Check(start.Rank==77&&b.Profile.Balance==42&&b.BuyInsight()==EconomyPurchase.Bought&&b.Order(BenchPart.Scanner)==EconomyPurchase.Bought&&b.Fit(BenchPart.Scanner),"genuine opening");
        Check(!b.GarageReady,"buying alone unlocked the winch");
        // Crossing without settlement, abort, even a roof from another seed
        // or a new process with a deep V1 wallet cannot witness this garage.
        double x=.95;f.Aim(x);f.Release();var abort=new EconomyFlow(b);abort.Begin(f);
        while(f.SurveyRank<=b.Berth)f.Tick(.06);
        Check(!b.GarageReady,"unsettled roof pass");abort.Cancel();
        f=Body(t);b.Layout(f);
        var old=w.Value;var roof=Cast(f,b,x);Check(roof.Rank==345&&w.Value.Revision==old.Revision+1&&b.StationChoice,"visit did not commission actual same-tower garage");
        var restart=Body(t);var other=Ordinary(restart,w,p);
        Check(!other.StationChoice&&!other.ChangeStation()&&restart.SetGarageLaunch(b.Berth)&&restart.Release()&&other.Begin(restart)==0,"reopened profile granted a free berth");
        Check(new CampaignWallet(w).Begin(restart)==0,"legacy lease accepted garage");
        old=w.Value;int inventory=p.Value;Check(b.ChangeStation()&&f.State==Fall.Phase.Aiming&&f.LaunchRank==155&&f.Count==0,"toggle launched");
        Check(w.Value.Same(old)&&p.Value==inventory&&b.Equipped==BenchPart.Scanner&&!b.Signal.Found,"selection charged or applied roof tool");
        var g=new CampaignSurvey();g.Layout(t);Check(g.Ready(f)==0,"garage inherited roof accelerator");
        // Even a legitimately commissioned local fall is not billable until
        // contact/settlement. Select the same hardware on a fresh actual body.
        f.Aim(2.34);f.Release();var interrupted=new EconomyFlow(b);interrupted.Begin(f);f.Tick(.15);
        interrupted.Cancel();Check(w.Value.Same(old)&&p.Value==inventory,"cancelled local lease wrote to V1");
        f=Body(t);b.Layout(f);Check(b.ChangeStation(),"same witnessed tower lost station");
        // No move -> impact on real concrete, no payout; three visibly
        // different slots end at genuinely different ranks.
        var miss=Cast(f,b,0);Check(miss.Rank==155&&b.Profile.Receipt.Credited==0,"off seam not a miss");
        var a=Cast(f,b,-1.26,hz:15);var c=Cast(f,b,1.14,hz:60);var fin=Cast(f,b,2.34,hz:144);
        int delta=b.Profile.Receipt.Credited;
        Check(a.Rank==222&&c.Rank==345&&fin.Core&&delta==9,"starter branches/price "+a.Rank+"/"+c.Rank+"/"+fin.Rank+"/"+delta);
        int cash=b.Profile.Balance;Check(Cast(f,b,2.34).Core&&b.Profile.Balance==cash&&b.Profile.Receipt.Credited==0,"replay");
        // The garage must not translate cave/fossil callbacks by 155 floors.
        // Compare both actual swept paths with the published, measured seed-41 pair.
        foreach(double path in new[]{2.26,2.54})
        {
            f.Aim(path);
            var cave=new CaveSmashRoster(f,accent:true);var fossil=new CaveSmashRoster(f,fossil:true,accent:true);
            Cast(f,b,path);
            bool expected=path>2.5;
            Check(cave.HitAt(264).Strike.Broken==expected&&fossil.HitAt(302).Strike.Broken==expected,
                "underground props no longer hit at correct world floors: "+path);
        }
        Check(b.ChangeStation()&&f.LaunchRank==0&&f.Bottom==Fall.Start&&b.Equipped==BenchPart.Scanner,"return roof");
        Check(Cast(f,b,0).Rank==start.Rank&&b.Profile.Receipt.Credited==0,"roof physics or repeat changed");
        // A new shell replaces the actual layout; no state or certificate migrates.
        var t2=Tower(42);Check(f.SetStack(t2),"reroll");b.Layout(f);Check(!b.GarageReady&&f.LaunchRank==0,"certificate leaked to different tower");
        Console.WriteLine($"Starter: roof 78 then roof 346 (+84); own scanner + paid passage unlock 156. Ground miss {miss.Rank+1} ({miss.First:F2}s), left {a.Rank+1}, inner right {c.Rank+1}, outer right {fin.Rank+1} (+{delta} Cr), repeat +0; roof remains 78.");
    }
    static void Main()
    {
        Starter();uint seed=41;
        var stationRanks=new HashSet<int>();var patterns=new HashSet<string>();
        var ordinaryTimes=new List<double>();var fastTimes=new List<double>();var localTimes=new List<double>();
        int funded=0,multiple=0,legitAlternate=0,core=0,withMoney=0,repeat=0,synchronized=0;
        for(int n=0;n<128;n++)
        {
            var t=Tower(seed);seed=unchecked(seed*1664525u+1013904223u);
            int rank=Fall.GarageBerth(t);stationRanks.Add(rank);
            var f=Body(t);var w=new Funds();var p=new Parts();var b=Ordinary(f,w,p);
            foreach(double x in new[]{0,.95,-.95,1.5,-1.5,2.4,-2.4,.15,-.15,1.2,-1.2,.35,-.35})
            {
                Cast(f,b,x);if(b.CanBuy)b.BuyInsight();
                var part=b.CanOrder(BenchPart.Ram)?BenchPart.Ram:b.CanOrder(BenchPart.Scanner)?BenchPart.Scanner:BenchPart.None;
                if(part!=BenchPart.None){Check(b.Order(part)==EconomyPurchase.Bought,"real purchase");break;}
            }
            if(p.Value==0)continue;funded++;
            var survey=new CampaignSurvey();survey.Layout(t);
            // A real roof line that reaches but doesn't solve the whole game whenever available.
            double pass=t.CertifiedX;
            for(int k=-30;k<=30;k++){double x=k*.1;int end=t.PredictStopFloor(x);if(end>rank&&end<t.Campaign.Core-20){pass=x;break;}}
            var roof=Cast(f,b,pass,survey);
            Check(b.GarageReady,"actual paid entry not observed");
            var quick=Cast(f,b,pass,survey,true);
            // Check speed to the former origin, not whole run time: an already
            // surveyed 4x roof replay may still beat a long fresh garage descent.
            ordinaryTimes.Add(roof.Garage);fastTimes.Add(quick.Garage);
            Check(b.ChangeStation(),"garage not selectable");
            var real=new HashSet<int>();var signature=new List<int>();bool beatsRoof=false,paid=false;
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                double x=t[rank].WeakX(lane);var before=w.Value;int expected=Forecast(t,rank,x);
                var outcome=Cast(f,b,x,hz:lane%2==0?30:60);
                Check(outcome.Rank==expected&&before.Cabinets==w.Value.Cabinets&&
                    b.Profile.Receipt.Credited==CampaignCredits.Blocks(Math.Max(before.DeepestOpen,Math.Min(380,outcome.Rank)))-CampaignCredits.Blocks(before.DeepestOpen),"local trace/economy");
                real.Add(outcome.Rank);signature.Add(outcome.Rank);paid|=b.Profile.Receipt.Credited>0;
                if(outcome.Core)core++;if(lane==0)localTimes.Add(outcome.First);
                if(outcome.Rank>=rank+15&&t.PredictStopFloor(x)<rank)beatsRoof=true;
                synchronized++;
            }
            // Offsets add physically valid exploratory lanes, not extra fabricated frames.
            if(!beatsRoof)for(int k=-30;k<=30;k++){double x=k*.1;
                if(t.PredictStopFloor(x)<rank&&Forecast(t,rank,x)>=rank+15)
                {beatsRoof=Cast(f,b,x).Rank>=rank+15;break;}}
            if(beatsRoof)legitAlternate++;if(real.Count>=3)multiple++;if(paid)withMoney++;patterns.Add(rank+":"+string.Join(",",signature));
            var late=Cast(f,b,t.CertifiedX);int cash=b.Profile.Balance;
            Check(late.Core&&Cast(f,b,t.CertifiedX,hz:15).Core&&cash==b.Profile.Balance&&b.Profile.Receipt.Credited==0,"late replay minted");repeat++;
        }
        double Median(List<double> v){v.Sort();return v[v.Count/2];}
        Console.WriteLine($"128 fresh seeded towers; {funded} purchased through actual roof receipts; {synchronized} garage runs matched independent energy/concrete model; {multiple} had 3+ outcomes, {legitAlternate} reached new lanes inaccessible from the same X on the roof. {patterns.Count} different five-lane signatures / {stationRanks.Count} real garage ranks. {withMoney} improved an actual paid roof record, {core} genuine Core contacts among the five sampled lanes, {repeat} full Core replays +0.");
        Console.WriteLine($"Median until garage choice's first physical zone: normal roof {Median(ordinaryTimes):F1}s, same roof using previous voluntary 4x {Median(fastTimes):F1}s, garage's first real contact {Median(localTimes):F2}s. Times are solver wall budgets, not a Unity Player capture.");
        Check(funded>=120&&synchronized==funded*5&&multiple>=115&&legitAlternate>=104&&patterns.Count>=55&&stationRanks.Count==3&&withMoney>=40&&repeat==funded,"coverage");
    }
}
namespace DropIt {internal sealed partial class CampaignArt{readonly struct Mount{public readonly string Name;public Mount(string n,float x=0,float y=0,float z=0){Name=n;}}}}

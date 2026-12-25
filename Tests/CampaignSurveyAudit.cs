using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

// Exercise the real Release/Retry, published physics, two independent campaign
// accounts and the normal aim/receipt flow; no authored inputs or fake awards.
internal static class SurveyAudit
{
    const ulong Shells=3839;
    static readonly double[] Grid=Enumerable.Range(-15,31).Select(i=>i/5d).ToArray();
    static readonly List<double> ordinarySaved=new(),newAimSaved=new();
    static int flights,events,zero,core,choices,blocked,trainedSeeds,learnedSigns;
    static void Check(bool test,string why){if(!test)throw new InvalidOperationException(why);}
    static TowerStack Build(uint seed)=>CampaignRootShelf.Install(CampaignFull.Build(seed,Shells,true,true,true,true,true));
    sealed class Store:ICampaignWalletStore
    {
        public CampaignWalletState Value;
        public bool TryLoad(out CampaignWalletState s){s=Value;return true;}
        public bool TryCommit(in CampaignWalletState prev,in CampaignWalletState next)
        {if(!Value.Same(prev)||!next.Valid)return false;Value=next;return true;}
    }
    sealed class Desk
    {
        internal readonly Store State=new();internal readonly EconomyFlow Economy;
        internal readonly Fall Sim=new();internal readonly CampaignRun Journey=new();
        internal readonly CampaignSurvey Survey=new();
        internal Desk(TowerStack tower,bool hold)
        {
            Economy=new EconomyFlow(new CampaignWallet(State));
            Check(Sim.SetStack(tower),"install");Sim.HitPause=hold;Survey.Layout(tower);
        }
        internal void Place(double x){Sim.Aim(x);Survey.Cancel();}
        internal (double wall,double atFocus,int end,int exit,double exitTime) Run(bool request,bool retry,int hz,int stopAt,int cancel=0)
        {
            var f=Sim;int end=Survey.Ready(f);
            Check(retry?f.Retry():f.Release(),"real input refused");
            bool active=Survey.Begin(f,request);Check(active==(request&&end>0),"bad activation");
            Economy.Begin(f);Journey.Begin(f,false);double wall=0,marker=-1,exitTime=0;
            int exit=-1;double dt=1d/hz;
            while(f.State==Fall.Phase.Falling)
            {
                bool was=Survey.Active;int seen=f.Count;double h=dt,atY=f.Bottom;
                if(was&&f.OpenedCount>=2&&cancel==1)Survey.Cancel(); // same as manual G/focus loss
                if(was&&f.OpenedCount>=2&&cancel==2){h=.135;cancel=0;} // bad frame: no catch-up burst
                if(Survey.Active)f.TickSurveyed(h,Survey);else f.Tick(h);
                Check(atY-f.Bottom<=Fall.Limit*(h*(was?CampaignSurvey.Rate:1)+Fall.Step*2)+1e-6,"unintegrated displacement");
                wall+=h;Journey.Observe(f);
                if(was&&!Survey.Active){exit=f.OpenedCount;exitTime=f.Time;}
                for(int i=seen;i<f.Count;i++)if(!f.Events[i].IsFixture&&f.Events[i].Storey==stopAt)marker=wall;
                Check(wall<800,"never settled");
            }
            Check(Economy.Finish(f)==EconomyFinish.Paid&&Survey.Learn(f),"genuine stop/receipt");
            Check(Economy.Finish(f)==EconomyFinish.None,"receipt could be redeemed twice");
            bool valid=Journey.TakeCore(out var hit);
            Check(valid==(f.StopFloor==f.Stack.Campaign.Core)&&(!valid||!hit.DebugOrProof&&hit.DepthMetres==f.Depth),"actual core event");
            return (wall,marker,active?end:0,exit,exitTime);
        }
    }

    static double Pair(Desk baseline,Desk player,double x,bool request,bool retry,int hz,int focus,int cancel=0)
    {
        if(!retry){baseline.Place(x);player.Place(x);}
        var old=baseline.Run(false,retry,hz,focus);
        var now=player.Run(request,retry,hz,focus,cancel);
        var a=baseline.Sim;var b=player.Sim;
        Check(a.Count==b.Count&&a.StopFloor==b.StopFloor&&a.Bottom==b.Bottom&&a.OpenedCount==b.OpenedCount&&a.Time==b.Time,"different endpoints");
        for(int i=0;i<a.Count;i++)
            Check(FastStart.Same(a.Events[i],b.Events[i])&&a.Events[i].IsCoreTarget==b.Events[i].IsCoreTarget,"contact mismatch");
        Check(baseline.State.Value.Same(player.State.Value)&&player.State.Value.Valid,"receipt / balance mismatch");
        if(retry){Check(player.State.Value.Receipt.Credited==0,"repeat farming");zero++;}
        if(now.end>0)
        {
            Check(now.exit>=0&&(cancel!=0?now.exit<now.end:now.exit==now.end),"did not hand control back on agreed floor");
            Check(now.exit<=b.StopFloor-CampaignSurvey.Lead&&now.exitTime<b.Events[b.Count-1].Time,"sped over stop");
            Check(old.wall-now.wall>=0&&old.atFocus>=now.atFocus-.08,"wall-clock did not improve");
        }
        else Check(old.wall==now.wall,"unsolicited speed");
        events+=a.Count;flights++;if(b.StopFloor==b.Stack.Campaign.Core)core++;
        return old.wall-now.wall;
    }
    static void Seed(uint seed,int n)
    {
        var t=Build(seed);var gates=InsightGates.Read(t);var stops=Grid.Select(t.PredictStopFloor).ToArray();
        int old=-1,fresh=-1,best=0;
        for(int j=0;j<Grid.Length;j++)for(int k=0;k<Grid.Length;k++)
        {
            if(stops[j]<=gates.Second||stops[k]<=stops[j]||gates.Alignment(t,Grid[j])!=gates.Alignment(t,Grid[k]))continue;
            int safe=Math.Min(stops[j],t.Campaign.Ground);
            for(int i=0;i<safe;i++)if(t[i].TouchesFixture(Grid[k])&&!t[i].TouchesFixture(Grid[j])){safe=i;break;}
            if(safe>best){old=j;fresh=k;best=safe;}
        }
        if(seed==41){old=14;fresh=27;} // -0.20 -> +2.40; both originally said the same
        if(best<=CampaignSurvey.Minimum+CampaignSurvey.Lead&&seed!=41)
        {
            // Legitimate case: this candidate encounters something new very early.
            // Still test a stationary repeat and a Core flight for this map.
            old=Enumerable.Range(0,Grid.Length).First(i=>stops[i]>gates.Second&&stops[i]<t.Campaign.Core);
            fresh=Array.IndexOf(stops,t.Campaign.Core);
        }
        Check(old>=0&&fresh>=0,"route witness");
        int hz=new[]{15,24,30,60,144}[n%5];var a=new Desk(t,n%2==0);var b=new Desk(t,n%2==0);
        Check(b.Survey.Ready(b.Sim)==0&&b.Survey.Focus<0&&!b.Survey.Learn(b.Sim),"training came from aiming");
        Pair(a,b,Grid[old],true,false,hz,stops[old]);
        int focus=b.Survey.Focus;Check(focus==stops[old]&&b.Survey.PreviousGate>=0,"paid display must target actual blockade");
        Check(a.Economy.BuyInsight()==EconomyPurchase.Bought&&b.Economy.BuyInsight()==EconomyPurchase.Bought&&
            b.State.Value.Insight&&a.State.Value.Same(b.State.Value),"real insight purchase");
        var learned=new InsightGates(b.Survey.PreviousGate,focus);
        foreach(var x in Grid)
        {
            b.Place(x);Check(b.Survey.BeforeFocus(b.Sim)==(t.PredictStopFloor(x)<focus),"misleading earlier collision");
            if(b.Survey.BeforeFocus(b.Sim))blocked++;
            else if(t.PredictStopFloor(x)>focus)Check((learned.Alignment(t,x)&2)!=0,"claimed passed at closed seam");
        }
        b.Place(Grid[old]);a.Place(Grid[old]);
        double again=Pair(a,b,Grid[old],true,false,hz,focus);
        Check(a.State.Value.Receipt.Credited==0&&again>0,"old approach still tedious or paid");ordinarySaved.Add(again);
        a.Place(Grid[fresh]);b.Place(Grid[fresh]);int pending=b.Survey.Ready(b.Sim);
        if(pending>0)
        {
            Check(pending<=t.Campaign.Ground-CampaignSurvey.Lead,"unknown below-grade interaction skipped");
            Check(pending<=stops[old]-CampaignSurvey.Lead,"first visit sped up");
            for(int i=0;i<pending+CampaignSurvey.Lead;i++)
                Check(!t[i].TouchesFixture(Grid[fresh])||t[i].TouchesFixture(Grid[old]),"first new cabinet/post-contact raced past");
            trainedSeeds++;
        }
        bool improved=stops[fresh]>focus&&gates.Alignment(t,Grid[fresh])==gates.Alignment(t,Grid[old]);
        if(improved)choices++;
        if(improved&&learned.Alignment(t,Grid[old])!=learned.Alignment(t,Grid[fresh]))learnedSigns++;
        double saved=Pair(a,b,Grid[fresh],true,false,hz,focus);
        if(pending>0)newAimSaved.Add(saved);
        if(seed==41)Console.WriteLine($"seed 41: old aim {Grid[old]:F2} stopped at floor {focus+1}, revised aim {Grid[fresh]:F2} reached {b.Sim.StopFloor+1}. Return accelerated {pending} already visited floors; saved {saved:F2} actual modeled wall seconds.");
        Pair(a,b,Grid[fresh],true,true,hz,focus); // identical line and no additional Cr
        Pair(a,b,t.CertifiedX,false,false,hz,t.Campaign.Core); // original no-input route unaffected
        if(n<16)
        {
            Pair(a,b,t.CertifiedX,true,true,hz,t.Campaign.Core,n%2+1);
            // Branch change, reload or regeneration of the same seed cannot inherit mastery.
            var foreign=Build(seed);b.Survey.Layout(foreign);
            Check(b.Survey.Ready(b.Sim)==0&&!b.Survey.Learn(b.Sim)&&b.Survey.Focus<0,"foreign trace");
            b.Sim.SetStack(foreign);Check(b.Survey.Ready(b.Sim)==0,"new layout leaked flags");
        }
    }
    static void Main()
    {
        foreach(string flag in new[]{"-layoutSeed","-campaignRelayPilot","-campaignMicro","-campaignRazPilot","-campaignServicePilot","-campaignSmash","-campaignCaveRoster","-campaignProof","-rewind","-replay"})
            Check(!CampaignSurvey.Ordinary(new[]{"-campaignSlice",flag}),"altered special mode "+flag);
        Check(!CampaignSurvey.Ordinary(Array.Empty<string>())&&CampaignSurvey.Ordinary(new[]{"-campaignSlice"})&&
            CampaignSurvey.Ordinary(new[]{"-campaignSlice",CampaignWalletEntry.Flag,Core51PublicEntry.Flag})&&
            CampaignSurvey.Ordinary(new[]{"-campaignSlice",CampaignWalletEntry.Flag,CampaignDecor.Flag}),"entry");
        uint seed=41;for(int n=0;n<128;n++){Seed(seed,n);seed=unchecked(seed*1664525u+1013904223u);}
        ordinarySaved.Sort();newAimSaved.Sort();double median=newAimSaved[newAimSaved.Count/2];
        Check(choices>=120&&learnedSigns>=120&&trainedSeeds>=120&&blocked>800&&median>65&&core>=128&&zero>=128,"weak/absent decision");
        Console.WriteLine($"PASS 128 seeds; {choices} former identical-lens decisions with different real stops, {learnedSigns} distinguished by the learned gate; {trainedSeeds} with voluntary fast return on a changed line. {flights} paired complete falls, {events} identical contacts and {flights} matched receipts, {zero} explicit repeats +0, {core} Core contacts. Median saving for revised approaches: {median:F2} s, unchanged-line {ordinarySaved[64]:F2} s. Normal 1x, 15–144Hz, input/stall cancellation, untrained and foreign layouts checked. No Unity Player.");
    }
}
namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        readonly struct Mount {public readonly string Name;public Mount(string name,float x=0,float y=0,float z=0){Name=name;}}
    }
}

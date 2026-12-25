using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DropIt;

internal static partial class StrataAudit
{
    static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
    sealed class Funds:ICampaignWalletStore
    {
        public CampaignWalletState Value;
        public bool TryLoad(out CampaignWalletState value){value=Value;return true;}
        public bool TryCommit(in CampaignWalletState a,in CampaignWalletState b)
        {if(!Value.Same(a)||!b.Valid)return false;Value=b;return true;}
    }
    sealed class Equipment:ICampaignPartsStore
    {
        public int Value;public bool Read(out int v){v=Value;return true;}
        public bool Add(int from,int to){if(Value!=from)return false;Value=to;return true;}
    }
    sealed class Pieces:IStrataStore
    {
        public int Bits=-1;public bool Fail=false;
        public bool Read(out int bits){bits=Bits;return true;}
        public bool Save(int old,int next){if(Fail||Bits!=old||next<0||old>=0&&(next&old)!=old)return false;Bits=next;return true;}
    }
    static TowerStack Tower(uint seed)=>CampaignRootShelf.Install(CampaignFull.Build(seed,3839,true,true,true,true,true));
    static Fall Body(TowerStack t){var f=new Fall();Check(f.SetStack(t),"full stack");return f;}
    static CampaignBench Ordinary(Fall f,ICampaignWalletStore funds,ICampaignPartsStore parts,IStrataStore beds)
    {
        var mode=DropItModeMenu.Next(DropItModeMenu.Mode.Short,DropItModeMenu.Mode.Campaign);
        var wallet=DropItModeMenu.OpenCampaign(new[]{"DropIt"},true,mode,true,f,()=>funds);
        var account=new CampaignBench(wallet,parts,beds);account.Layout(f);return account;
    }
    readonly struct Result
    {
        public readonly double Seconds; public readonly int Rank,New,Credits;public readonly bool Won;
        public Result(double sec,int rank,int bits,int credits,bool won){Seconds=sec;Rank=rank;New=bits;Credits=credits;Won=won;}
    }
    static Result Drop(Fall f,CampaignBench bank,CampaignSurvey survey,double x,bool quick=true,int hz=30,bool active=true,Action<Fall> sample=null)
    {
        double seconds=0,dt=1d/hz;var old=bank.Layers?.Initial??0;int origin=f.LaunchRank;
        f.Aim(x);f.BindBenchStrike(bank.RazInThisTower?bank.Target:default);f.BindRotor(bank.RotorInThisTower,bank.AnchorInThisTower);f.BindExcursion(bank.ExcursionInThisTower?bank.OutsideCourse:null);f.BindPad(bank.PadInThisTower);f.BindTimed(bank.TimedInThisTower,bank.TimedStopAt(f.X));bank.BindLayers(f);Check(f.Release(),"actual release");
        var journey=new CampaignRun();journey.Begin(f,false);var money=new EconomyFlow(bank);money.Begin(f);
        Check(bank.Available,"unavailable at start on seed "+f.Stack.Seed);
        if(quick)survey.Begin(f,true);
        while(f.State==Fall.Phase.Falling)
        {
            if(active&&f.CanPulseStrata)Check(f.PulseStrata(),"physically arm latch");
            if(f.CanQueueBenchStrike)f.ArmCharge();
            if(survey.Active)f.TickSurveyed(dt,survey);else f.Tick(dt);
            journey.Observe(f);sample?.Invoke(f);seconds+=dt;Check(seconds<445,"fall timeout");
        }
        survey.Learn(f);
        int observed=0;
        for(int i=0;i<f.Count;i++)
        {
            var h=f.Events[i];Check(h.Storey>=origin&&!h.Bypassed,"artificial hit");
            if(h.StrataBit!=0)
            {
                Check(h.IsFixture&&!h.Boosted&&(old&h.StrataBit)==0&&(observed&h.StrataBit)==0,"repeated/synthetic structural hit");
                if(h.Open)observed|=h.StrataBit;
            }
        }
        Check(observed==f.NewStrata,"reported break without contact");
        var paid=money.Finish(f);Check(paid==EconomyFinish.Paid&&money.Finish(f)==EconomyFinish.None,"receipt refused "+f.Stack.Seed+"/"+f.StopFloor+"/"+f.Count+"/"+f.NewStrata+"/"+paid);
        Check(bank.Layers==null||bank.Layers.Initial==(old|observed),"incorrect persisted pieces");
        bool won=journey.TakeCore(out var hit);
        Check(!won||bank.Layers==null||bank.Layers.Map.First(bank.Layers.Initial)<0,"early core above unfinished material");
        if(TraceEnabled)TraceFall(f,bank.Profile.Receipt,seconds,won);
        return new Result(seconds,f.StopFloor,observed,bank.Profile.Receipt.Credited,won);
    }
    static double LensAim(Fall f,CampaignSurvey s,List<double> tried)
    {
        double[] order={0,1.2,-1.2,2.4,-2.4,.95,-.95,2.15,-2.15,.18,-.18,.34,-.34};
        var pair=s.Lens(f.Stack,out _);
        foreach(var x in order){if(tried.Contains(x))continue;f.Aim(x);if((pair.Alignment(f.Stack,x)&3)==3&&!s.BeforeFocus(f))return x;}
        foreach(var x in order)if(!tried.Contains(x))return x;
        return f.Stack.CertifiedX;
    }
    static double Follow(CampaignBench b,Fall f,double from,bool active)
    {
        // Only use the live left/right/ready readout: no hidden final lane.
        double x=from;f.Aim(x);b.BindLayers(f);
        // Actual aim card and Tab cycling, including switching off a timed approach.
        for(int i=0;i<350;i++)
        {
            int pin=b.GuidedPin(x,out int dir);Check(pin>=0,"no marked piece");
            if(!active&&b.SeenFormation.RequiresPulse(b.Layers.Initial,pin)){Check(b.CyclePin(),"no untimed alternative");continue;}
            if(dir==0)return x;x+=dir*.0275;f.Aim(x);
        }
        throw new Exception("inaccessible marker");
    }
    static (double time,int drops,int first,int saving) Play(TowerStack t,bool formed,bool garage,bool expert,bool verbose,bool active=true,bool quick=true)
    {
        var f=Body(t);var w=new Funds();var p=new Equipment();var beds=formed?new Pieces():null;
        var b=Ordinary(f,w,p,beds);var s=new CampaignSurvey();s.Layout(t);
        Check(b.Available,"bad generated course "+t.Seed);double time=0;int opened=0,first=-1,spare=0;var tried=new List<double>();
        for(int r=0;r<55;r++)
        {
            if(r>0&&garage&&b.GarageReady&&f.LaunchRank==0)Check(b.ChangeStation(),"move garage");
            double x;
            if(formed&&b.SawFormation)x=Follow(b,f,f.AimX,active);
            else if(expert)x=t.CertifiedX;
            else if(r==0)x=0;
            else if(r==1&&b.Has(BenchPart.Scanner)&&b.Signal.Found)x=b.Signal.X;
            else if(f.LaunchRank!=0){int l=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(opened++%3);x=t[f.LaunchRank].WeakX(l);}
            else x=LensAim(f,s,tried);
            tried.Add(x);
            var shot=Drop(f,b,s,x,quick:quick,active:active);
            if(first<0)first=shot.Rank;time+=shot.Seconds;
            if(shot.New!=0&&shot.Credits==0)spare++;
            if(verbose)Console.WriteLine($"  {r+1}: loc {f.LaunchRank} X {x:F3}, stop {shot.Rank+1}, bits {shot.New:X6}, +{shot.Credits}, {time/60:F1} min");
            if(shot.Won)
            {
                if(formed)
                {
                    var bits=b.Layers.Initial;int balance=b.Profile.Balance;
                    var repeat=Drop(f,b,s,x,active:false);
                    Check(repeat.Won&&repeat.New==0&&repeat.Credits==0&&b.Layers.Initial==bits&&b.Profile.Balance==balance,"real Core retry paid or reconsolidated");
                }
                return (time,r+1,first,spare);
            }
            if(b.CanBuy)b.BuyInsight();
            if(!b.Has(BenchPart.Scanner)&&b.CanOrder(BenchPart.Scanner)){b.Order(BenchPart.Scanner);if(r==0)b.Fit(BenchPart.Scanner);}
            else if(!b.Has(BenchPart.Ram)&&b.CanOrder(BenchPart.Ram))b.Order(BenchPart.Ram);
        }
        throw new Exception("55-run stall seed "+t.Seed+" origin "+f.LaunchRank+" gate "+(b.Layers==null?-2:b.Layers.Map.First(b.Layers.Initial))+" seen "+b.SawFormation+" rank "+f.StopFloor);
    }
    static void Main(string[] args)
    {
#if TRYOUT_UI
        if(args.Length>0&&args[0]=="tryout-ui"){RunTryoutUi(args);return;}
#endif
        if(args.Length>0&&args[0]=="tryout"){TryoutAudit(args);return;}
        if(args.Length>0&&args[0]=="turnout-pace"){TurnoutPacing(args);return;}
        if(args.Length>0&&args[0]=="turnout"){TurnoutAudit(args);return;}
        if(args.Length>0&&args[0]=="momentum-pace"){MomentumPacing(args);return;}
        if(args.Length>0&&args[0]=="momentum"){MomentumAudit(args);return;}
        if(args.Length>0&&args[0]=="outside"){TraceEnabled=args.Contains("--trace");OutsideAudit(args);if(TraceEnabled)FinishTrace();return;}
        if(args.Length>0&&args[0]=="pad-pace"){PadPacing(args);return;}
        if(args.Length>0&&args[0]=="timed"){TimedAudit(args);return;}
        if(args.Length>0&&args[0]=="timed-pace"){TimedPacing(args);return;}
        if(args.Length>0&&args[0]=="pad"){PadAudit(args);return;}
        if(args.Length>0&&args[0]=="anchor"){AnchorAudit(args);return;}
        if(args.Length>0&&args[0]=="rotor"){RotorAudit(args);return;}
        if(args.Length>0&&args[0]=="landmarks"){Landmarks(args);return;}
        if(args.Length>0&&args[0]=="sea"){Sea(args);return;}
        int count=args.Length==0?128:int.Parse(args[0]);uint seed=41;
        IndependentAudit(args.Length>1?args[1]:null);
        var times=new List<double>();var runs=new List<int>();var roof=new List<double>();var untreated=new List<double>();var passive=new List<double>();var fast=new List<double>();var old=new List<double>();var maps=new HashSet<string>();
        int noFirst=0,zeroPaid=0;
        for(int n=0;n<count;n++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var map=new StrataMap(t);Check(map.Complete,"incomplete "+seed);
            maps.Add(string.Join(",",map.Gates.Select(g=>g.Rank+":"+g.Left+":"+g.Right)));
            var prior=Play(t,false,false,true,false);Check(prior.drops==1,"old optimum not legal");old.Add(prior.time);
            var a=Play(t,true,true,false,n==0);times.Add(a.time);runs.Add(a.drops);zeroPaid+=a.saving;
            var z=Play(t,true,false,true,false);roof.Add(z.time);
            var e=Play(t,true,true,true,false);fast.Add(e.time);var manual=Play(t,true,false,false,false,false,false);untreated.Add(manual.time);var h=Play(t,true,true,false,false,false);passive.Add(h.time);
            if(a.first<t.Campaign.Core&&e.first<t.Campaign.Core)noFirst++;
        }
        double P(List<double> l,double p){l.Sort();return l[(int)((l.Count-1)*p)]/60;}
        runs.Sort();Console.WriteLine($"ORDINARY {count}: previous optimal {P(old,.5):F2} min; formation runner with garage Q1/median/Q3 {P(times,.25):F2}/{P(times,.5):F2}/{P(times,.75):F2} min; range {P(times,0):F2}–{P(times,1):F2}; median {runs[runs.Count/2]} releases. No timed presses/garage {P(passive,.5):F2} min; unhurried roof without acceleration/active latches {P(untreated,.5):F2} min; experienced/garage {P(fast,.5):F2} min; experienced/roof+G {P(roof,.5):F2} min. No free first Core {noFirst}; unique layouts {maps.Count}; distinct progress on zero-credit receipts {zeroPaid}.");
    }
}
namespace DropIt {internal sealed partial class CampaignArt{readonly struct Mount{public readonly string Name;public Mount(string n,float x=0,float y=0,float z=0){Name=n;}}}}

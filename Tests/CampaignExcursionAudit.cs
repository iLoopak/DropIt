using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DropIt;

internal static partial class StrataAudit
{
    static (Funds w,Equipment parts,Pieces pieces) TravelFunds(TowerStack t)
    {
        var f=Body(t);var w=new Funds();var p=new Equipment();var beds=new Pieces();var b=Ordinary(f,w,p,beds);var s=new CampaignSurvey();s.Layout(t);
        Check(b.OutsideCourse!=null&&b.OutsideCourse.Covered<CampaignCredits.Ground&&!b.CanOrder(BenchPart.Excursion),"unknown geometry or premature item");
        Drop(f,b,s,t.CertifiedX,false,60,false);Check(b.BuyInsight()==EconomyPurchase.Bought,"real intro");
        for(int i=0;i<10&&!b.CanOrder(BenchPart.Excursion);i++)Drop(f,b,s,b.SawFormation?Follow(b,f,f.AimX,true):t.CertifiedX);
        int old=b.Profile.Balance;
        var nav=new WorkshopDagFocus();var ctx=new WorkshopTreeContext(b.Profile,b.Available,false,false,WorkshopReached.None,false,false,b.Intent);
        Check(b.CanOrder(BenchPart.Excursion)&&nav.Inspect(CampaignBench.ExcursionId)&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.BuyExcursion&&
            b.Order(BenchPart.Excursion)==EconomyPurchase.Bought&&b.Order(BenchPart.Excursion)==EconomyPurchase.Owned&&b.Equipped==BenchPart.None&&
            b.Profile.Balance==old-CampaignBench.ExcursionCost&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.FitExcursion&&
            b.Fit(BenchPart.Excursion),"explicit paid stock and separate fit");
        return (w,p,beds);
    }
    static (Fall f,CampaignBench b,CampaignSurvey s,Funds w) TravelBody(TowerStack t,(Funds w,Equipment parts,Pieces pieces) s)
    {
        var f=Body(t);var funds=new Funds{Value=s.w.Value};var b=Ordinary(f,funds,new Equipment{Value=s.parts.Value},new Pieces{Bits=s.pieces.Bits});
        Check(b.Available&&b.Equipped==BenchPart.None&&b.Fit(BenchPart.Excursion),"reload stock");
        var survey=new CampaignSurvey();survey.Layout(t);return (f,b,survey,funds);
    }
    static (Result result,bool flight,double speed,int depart,int land,int trim) TakeFlight(
        (Fall f,CampaignBench b,CampaignSurvey s,Funds w) a,double x,int direction,int trim,int hz,string path=null)
    {
        var f=a.f;var c=a.b.OutsideCourse;var old=a.w.Value;bool launch=false,steered=false;
        var trace=path==null?null:new List<string>{"time\tworldX\tbottom\tvelocity\trank\tflight\tgap"};
        var result=Drop(f,a.b,a.s,x,false,hz,false,sample:z=>
        {
            trace?.Add(FormattableString.Invariant($"{z.Time:R}\t{z.WorldX:R}\t{z.Bottom:R}\t{z.Velocity:R}\t{z.SurveyRank}\t{z.InExcursion}\t{z.ExcursionGap}"));
            if(direction==0||z.State!=Fall.Phase.Falling)return;
            if(!launch&&z.CanExcursion(direction))
            {
                double oldX=z.WorldX,y=z.Bottom,v=z.Velocity,t=z.Time;int hits=z.Count;
                Check(z.ExcursionWindow&&!a.b.UseExcursion(z,direction,false)&&a.b.UseExcursion(z,direction,true)&&
                    z.WorldX==oldX&&z.Bottom==y&&z.Velocity==v&&z.Time==t&&z.Count==hits&&z.InExcursion,"powerup rewrote launch");
                launch=true;Check(!a.b.Fit(BenchPart.Excursion),"swap in flight");
            }
            if(launch&&!steered&&trim!=0&&z.InExcursion&&z.CanExcursion(trim))
            {Check(a.b.UseExcursion(z,trim,true)&&!a.b.UseExcursion(z,-trim,true),"one trim only");steered=true;}
        });
        Check(a.f.ProvesExcursion(),"whole excursion witness");
        int landing=a.f.ExcursionArrival;double impact=0;
        if(launch)
        {
            var flight=f.OutsideFlight;Check(flight.Direction==direction&&f.ExcursionGap==flight.Rank-c.Door&&
                f.ExcursionGap>0&&old.DeepestOpen>=flight.Rank&&f.ExcursionGap==landing-c.Door&&steered==(trim!=0&&direction>0),"bad actual landing");
            var end=flight.At(flight.Duration);
            Check(Math.Abs(end.X-(flight.Offset+flight.LocalArrival))<1e-8&&Math.Abs(end.Y-flight.EndY)<1e-8,"trajectory snapped to roof");
            var contact=f.Events.Take(f.Count).First(h=>h.Storey==landing);
            Check(!contact.IsFixture&&contact.X==flight.LocalArrival&&Math.Abs(contact.Speed-end.VY)<1e-8&&
                Math.Abs(contact.Time-(flight.Start+flight.Duration))<1e-8,"arrival didn't carry physical velocity");
            impact=contact.Speed;
            Check(f.StopFloor>=landing&&Math.Abs(impact)>Fall.Limit&&impact<=16,"outside kinetic speed outside physical bounds");
            for(int i=c.Door;i<landing;i++)Check(!f.IsOpen(i)&&!f.Events.Take(f.Count).Any(h=>h.Storey==i),"invented skipped slab");
            for(int i=0;i<=500;i++)
            {
                double time=flight.Duration*i/500;var p=flight.At(time);
                Check(double.IsFinite(p.X)&&double.IsFinite(p.Y)&&p.VY>=0&&p.VY<=16,"unbounded motion");
                if(direction<0&&p.X<=ExcursionCourse.RampStart&&p.X>=c.RampEnd)
                    Check(p.Y>=c.RampY(p.X)-1e-7,"terrain penetration");
                if(direction>0&&p.X>=ExcursionCourse.Right-ExcursionCourse.WallClear)
                    Check(p.Y>=c.EastRoof-1e-7,"receiver wall clipped");
                if(Math.Abs(p.X)<=ExcursionCourse.WallClear)Check(p.Y>c.DoorY+.199,"source floor clipped");
            }
            int expected=Math.Max(old.DeepestOpen,Math.Min(f.StopFloor,CampaignCredits.Terminal));
            Check(a.w.Value.DeepestOpen==expected&&a.w.Value.Receipt.Slabs==CampaignCredits.Blocks(expected)-CampaignCredits.Blocks(old.DeepestOpen),"skipped floors paid");
        }
        else Check(f.ExcursionGap==0&&f.WorldX==x,"decline changed straight path");
        if(trace!=null)
        {
            File.WriteAllLines(path,trace);
            File.WriteAllLines(path+".hits",f.Events.Take(f.Count).Select(h=>FormattableString.Invariant(
                $"{h.Storey+1}\t{h.Time:R}\t{h.X:R}\t{h.Open}\t{h.Energy:R}\t{h.Resistance:R}")));
        }
        return (result,launch,impact,c.Door,landing,f.OutsideFlight?.TrimDirection??0);
    }
    static void VerifyOutsideGuard(TowerStack t,(Funds w,Equipment parts,Pieces pieces) prior)
    {
        var a=TravelBody(t,prior);a.f.Aim(t.CertifiedX);a.b.BindLayers(a.f);
        Check(a.f.BindExcursion(a.b.OutsideCourse)&&a.f.Release(),"guard release");
        var old=new CampaignWallet(prior.w);
        Check(old.Begin(a.f)==0&&old.BeginForStrata(a.f,a.b.Layers,false)==0,"old account accepted exterior flight");
        var naked=Ordinary(Body(t),prior.w,new Equipment(),new Pieces{Bits=prior.pieces.Bits});
        naked.Layout(a.f);Check(naked.Begin(a.f)==0&&!naked.UseExcursion(a.f,1,true),"unowned item worked");
        Check(!a.f.CanExcursion(1)&&!a.f.FlyOutside(0),"throw without aperture");
        var dev=new Fall();dev.SetStack(t,true);Check(!dev.BindExcursion(a.b.OutsideCourse),"debug stock");
        var b=TravelBody(t,prior);var result=TakeFlight(b,t.CertifiedX,1,1,60);Check(result.flight,"positive witness");
        int idx=Array.FindIndex(b.f.Events,0,b.f.Count,h=>h.Storey==result.land);
        Check(idx>=0,"arrival missing");var h=b.f.Events[idx];b.f.Events[idx]=new Fall.Impact(h.Floor,h.X+.03,h.Time,h.Speed+1,h.NominalResistance,false,h.Storey);
        Check(!b.f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(b.f,b.f.Strata,prior.w.Value.DeepestOpen,out _,out _),"fabricated rooftop witness");
        b.f.Events[idx]=h;Check(b.f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(b.f,b.f.Strata,result.land-1,out _,out _),"unknown interval paid");
        string temp=Path.Combine(Path.GetTempPath(),"dropit-outside-"+Guid.NewGuid().ToString("N"));
        try
        {
            var disk=new CampaignPartsFile(temp);Check(disk.Add(0,4)&&disk.Add(4,12)&&disk.Read(out int oldMask)&&oldMask==12&&
                disk.Add(12,28)&&disk.Read(out int all)&&all==28&&!disk.Add(12,28)&&!disk.Add(28,12),"inventory roundtrip old/new");
        }
        finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    static (double minutes,int commands) FinishOutside(TowerStack t,bool use)
    {
        var f=Body(t);var w=new Funds();var parts=new Equipment();var b=Ordinary(f,w,parts,new Pieces());var s=new CampaignSurvey();s.Layout(t);
        var tried=new List<double>();int pick=0,commands=0,excursionAttempts=0;double seconds=0;
        for(int i=0;i<65;i++)
        {
            if(b.GarageReady&&f.LaunchRank==0&&(!b.Has(BenchPart.Excursion)||excursionAttempts>=2||i>11))
            {
                if(b.Equipped==BenchPart.Excursion)b.Fit(BenchPart.Excursion);
                Check(b.ChangeStation(),"ordinary garage");
            }
            bool known=b.SawFormation;double x;
            if(known)x=Follow(b,f,f.AimX,true);
            else if(i==0)x=0;
            else if(i==1&&b.Has(BenchPart.Scanner)&&b.Signal.Found)x=b.Signal.X;
            else if(f.LaunchRank!=0)
            {
                int lane=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(pick++%3);
                x=t[f.LaunchRank].WeakX(lane);
            }
            else x=LensAim(f,s,tried);
            tried.Add(x);bool moved=false;
            var res=Drop(f,b,s,x,sample:z=>
            {
                if(!use||!z.ExcursionFitted||moved||commands>0||!z.ExcursionWindow)return;
                int key=commands%2==0?1:-1;
                if(z.CanExcursion(key)){Check(b.UseExcursion(z,key,true),"manual live excursion");commands++;moved=true;s.Cancel();}
            });
            seconds+=res.Seconds;if(f.ExcursionFitted)excursionAttempts++;
            if(res.Won)
            {
                Check(b.Has(BenchPart.Excursion),"ordinary shop not reached");
                int balance=b.Profile.Balance;var replay=Drop(f,b,s,x,active:false);
                Check(replay.Won&&balance==b.Profile.Balance&&replay.Credits==0,"Core paid twice");
                return (seconds/60,commands);
            }
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"lens");
            if(b.CanOrder(BenchPart.Excursion)){Check(b.Order(BenchPart.Excursion)==EconomyPurchase.Bought&&b.Fit(BenchPart.Excursion),"funded exterior item");}
            else if(b.CanOrder(BenchPart.Scanner))b.Order(BenchPart.Scanner);
            else if(b.CanOrder(BenchPart.Ram))b.Order(BenchPart.Ram);
        }
        throw new Exception("ordinary exterior campaign stalled on "+t.Seed);
    }

    static void OutsideAudit(string[] args)
    {
        int n=args.Length>1?int.Parse(args[1]):64;string dir=args.Length>2?args[2]:null;if(dir!=null)Directory.CreateDirectory(dir);
        uint seed=41;int east=0,west=0,up=0,down=0,trimChanged=0,retries=0,newMoney=0,examples=0;
        double min=99,max=0;int delta=0,pairs=0,rescues=0,novelDepth=0,commands=0;bool gotRescue=false;
        var activeTimes=new List<double>();var passiveTimes=new List<double>();
        for(int i=0;i<n;i++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var p=TravelFunds(t);if(i==0)VerifyOutsideGuard(t,p);double x=t.CertifiedX;int hz=new[]{30,60,144,15}[i%4];
            var neutral=TakeFlight(TravelBody(t,p),x,0,0,hz);
            foreach(int d in new[]{-1,1})
            {
                var a=TravelBody(t,p);var next=TakeFlight(a,x,d,0,hz);
                if(!next.flight){Console.WriteLine($"NO LAUNCH {seed} d={d} aim={x} door={a.b.OutsideCourse.Door} stop={next.result.Rank}");continue;}
                if(d<0)west++;else east++;
                min=Math.Min(min,next.speed);max=Math.Max(max,next.speed);
                if(next.result.Rank>neutral.result.Rank){up++;delta=Math.Max(delta,next.result.Rank-neutral.result.Rank);}else if(next.result.Rank<neutral.result.Rank)down++;
                if(next.result.Credits>0)newMoney++;
                if(next.result.Rank>p.w.Value.DeepestOpen)novelDepth++;
                int balance=a.b.Profile.Balance;
                var again=TakeFlight(a,x,d,0,hz);Check(again.result.Rank==next.result.Rank&&again.result.Credits==0&&a.b.Profile.Balance==balance,"outside retry paid");
                retries++;
                if(d>0)
                {
                    var q=TakeFlight(TravelBody(t,p),x,d,1,hz);var z=TakeFlight(TravelBody(t,p),x,d,-1,hz);
                    if(q.result.Rank!=z.result.Rank)trimChanged++;
                    if(Math.Max(q.result.Rank,z.result.Rank)>p.w.Value.DeepestOpen)novelDepth++;
                }
                if(dir!=null&&(examples&(d<0?1:2))==0)
                {
                    TakeFlight(TravelBody(t,p),x,d,d>0?1:0,hz,Path.Combine(dir,d<0?"svah.tsv":"vez.tsv"));
                    examples|=d<0?1:2;
                }
                if(i==0)Console.WriteLine(FormattableString.Invariant($"seed {seed}, dir {d}, x={x}, neutral {neutral.result.Rank+1}, door {next.depart+1} => roof {next.land+1}, stop {next.result.Rank+1}, incoming {next.speed:F3}m/s, receipt +{next.result.Credits}"));
            }
            // Other legal lines reaching the aperture: one choice may avoid
            // an actual braced deck that stops the unchanged approach.
            foreach(double lane in new[]{-2.4,-1.2,0,1.2,2.4})
            {
                if(lane==x)continue;
                var baseline=TakeFlight(TravelBody(t,p),lane,0,0,hz);if(baseline.result.Rank<=baseline.depart)continue;
                var a=TakeFlight(TravelBody(t,p),lane,1,1,hz);var b=TakeFlight(TravelBody(t,p),lane,1,-1,hz);
                if(!a.flight||!b.flight)continue;
                pairs++;int best=Math.Max(a.result.Rank,b.result.Rank);
                if(best>baseline.result.Rank)
                {
                    rescues++;delta=Math.Max(delta,best-baseline.result.Rank);
                    if(!gotRescue&&best-baseline.result.Rank>=70&&dir!=null)
                    {
                        gotRescue=true;int chosen=a.result.Rank>=b.result.Rank?1:-1;
                        TakeFlight(TravelBody(t,p),lane,0,0,hz,Path.Combine(dir,"zmena-stop-prima.tsv"));
                        var moved=TakeFlight(TravelBody(t,p),lane,1,chosen,hz,Path.Combine(dir,"zmena-stop-prelet.tsv"));
                        Console.WriteLine(FormattableString.Invariant($"REAL RESCUE seed {seed}, X={lane}, saved {p.w.Value.DeepestOpen}, straight floor {baseline.result.Rank+1}, east then {chosen} => floor {moved.result.Rank+1}, roof {moved.land+1}, speed {moved.speed:F3}m/s, receipt +{moved.result.Credits}"));
                    }
                }
                if(best>p.w.Value.DeepestOpen)novelDepth++;
            }
            var with=FinishOutside(t,true);var without=FinishOutside(t,false);
            activeTimes.Add(with.minutes);passiveTimes.Add(without.minutes);commands+=with.commands;
        }
        activeTimes.Sort();passiveTimes.Sort();
        Console.WriteLine(FormattableString.Invariant($"ADDITIONAL {pairs} legal approach pairs; {rescues} reached deeper, max +{delta} floors over straight; {novelDepth} runs genuinely exceeded saved depth. {n}/{n} paired full campaigns, {commands} hand-chosen launches; median {activeTimes[(n-1)/2]:F2} vs {passiveTimes[(n-1)/2]:F2} minutes, same purchase policy. Core repeats +0."));
        Console.WriteLine(FormattableString.Invariant($"OUTSIDE {n} actual K towers, west {west}, east {east}, deeper {up} (max +{delta}), shallower {down}; {trimChanged} opposite trims changed stop. {newMoney} positive physical receipts; {retries} retries +0 Cr. Landing impact {min:F2}–{max:F2} m/s vs indoor cap {Fall.Limit}."));
        Check(east>=n*.8&&west>=n*.8&&trimChanged>0&&up>0&&down>0,"not enough live choices");
    }
}

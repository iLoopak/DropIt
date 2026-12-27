using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DropIt;

internal static partial class StrataAudit
{
    enum TurnoutCommand { None, Take, TakeLate, Expired }
    readonly struct TurnoutResult
    {
        internal readonly Result Drop;
        internal readonly Fall Body;
        internal readonly CampaignWalletState Old,New;
        internal readonly int RoofIndex;
        internal readonly ExcursionPilot.TurnoutSurvey Survey;
        internal readonly double Choice,First,Last;
        internal TurnoutResult(Result drop,Fall body,CampaignWalletState old,CampaignWalletState newer,int roof,double choice,double first,double last,ExcursionPilot.TurnoutSurvey survey)
        {Drop=drop;Body=body;Old=old;New=newer;RoofIndex=roof;Choice=choice;First=first;Last=last;Survey=survey;}
        internal Fall.Impact Roof=>Body.Events[RoofIndex];
    }
    // These are normal, leased releases of the paid and fitted route, not a
    // construction of a flight or a manipulated wallet. Each pair starts in
    // the same rented tower, aim lane and exact real earned state.
    static TurnoutResult TurnoutDrop((Fall f,CampaignBench b,CampaignSurvey s,Funds w) a,double x,TurnoutCommand command,int hz,bool matched=false,bool stalls=false)
    {
        var f=a.f;var c=a.b.OutsideCourse;var old=a.w.Value;
        bool launched=false,completed=false,visited=false,closed=false;
        double first=-1,last=-1,choice=-1;ExcursionPilot.TurnoutSurvey survey=default;
        void Input(Fall z)
        {
            if(z.State!=Fall.Phase.Falling)return;
            if(!launched&&z.CanExcursion(-1))
            {
                Check(z.ExcursionWindow&&!a.b.UseExcursion(z,-1,false)&&a.b.UseExcursion(z,-1,true),"west launch was not a focused aperture input");
                launched=true;return;
            }
            if(!launched||!z.InExcursion)return;
            var v=z.OutsideFlight;double age=z.Time-v.Start;
            Check(v.TurnoutAvailable&&z.CanExcursionTurnout==z.CanExcursion(-1),"solver/command predicate mismatch");
            if(completed)
            {Check(v.TurnoutSelected&&!z.CanExcursionMomentum&&!a.b.UseExcursionMomentum(z,true)&&!z.TryExcursionMomentum()&&!z.CanExcursion(-1),"late charge or action stacked after selected turnout");return;}
            Check(!z.CanExcursion(1)&&!a.b.UseExcursion(z,1,true)&&!a.b.UseExcursion(z,0,true),"west wrong or simultaneous direction accepted");
            if(z.CanExcursion(-1))
            {
                visited=true;
                if(first<0)
                {
                    first=age;survey=ExcursionPilot.ReadTurnoutSurvey(v);var visible=ExcursionPilot.Read(z);
                    Check(visible.Phase==ExcursionPilot.Stage.TurnoutReady&&visible.Choices&&visible.Left&&!visible.Right&&visible.LeftCue==survey.Hop&&visible.RightCue==survey.Stay&&survey.Rank>=v.Rank&&survey.Rank<=v.Rank+2,"displayed predecision survey differs");
                }
                last=age;
                if(command==TurnoutCommand.Take||command==TurnoutCommand.TakeLate&&age>=v.TurnoutWindowEnd-.10)
                {
                    var pos=v.At(age);var y=z.Bottom;var world=z.WorldX;var speed=z.Velocity;var hits=z.Count;
                    Check(!a.b.UseExcursion(z,-1,false),"unfocused choice accepted");
                    if(f.Stack.Seed==41&&!matched)
                    {
                        var foreign=Body(f.Stack);var unowned=Ordinary(foreign,new Funds{Value=old},new Equipment(),new Pieces{Bits=a.b.Layers?.Initial??-1});
                        foreign.Aim(x);unowned.BindLayers(foreign);Check(foreign.Release()&&unowned.Begin(foreign)!=0,"unowned real K lease fixture");
                        Check(!unowned.UseExcursion(z,-1,true)&&!unowned.UseExcursion(foreign,-1,true)&&!a.b.UseExcursion(foreign,-1,true),"unowned/foreign turnout enabled");
                    }
                    Check(a.b.UseExcursion(z,-1,true)&&v.TurnoutSelected&&v.TurnoutAt==age&&v.TurnoutAt>=v.TurnoutWindowStart&&v.TurnoutAt<=v.TurnoutWindowEnd,"live turnout rejected or no legal timing witness");
                    var after=v.At(age);
                    Check(pos.X==after.X&&pos.Y==after.Y&&pos.VX==after.VX&&pos.VY==after.VY&&y==z.Bottom&&world==z.WorldX&&speed==z.Velocity&&hits==z.Count,"choice instantly rewrote body");
                    Check(!z.CanExcursion(-1)&&!a.b.UseExcursion(z,-1,true)&&!a.b.UseExcursion(z,1,true)&&!a.b.Fit(BenchPart.Excursion)&&!z.CanExcursionMomentum,"turnout could be stacked, reversed or unequipped in flight");
                    choice=age;completed=true;
                }
            }
            else if(!visited)Check(!a.b.UseExcursion(z,-1,true),"early turnout accepted");
            else if(command==TurnoutCommand.Expired&&!closed)
            {Check(!a.b.UseExcursion(z,-1,true),"expired turnout accepted");closed=true;}
        }
        Result result;
        if(!matched)result=Drop(f,a.b,a.s,x,false,hz,false,sample:Input);
        else
        {
            f.Aim(x);Check(f.BindExcursion(c)&&a.b.BindLayers(f)&&f.Release(),"matched release");
            var journey=new CampaignRun();journey.Begin(f,false);var money=new EconomyFlow(a.b);money.Begin(f);
            double total=0;int frame=0;int previous=a.b.Layers?.Initial??0;
            while(f.State==Fall.Phase.Falling)
            {
                double left=(stalls&&++frame%19==0?.183:1d/hz);total+=left;
                while(left>1e-12&&f.State==Fall.Phase.Falling)
                {
                    double boundary=f.BudgetToStep,step=Math.Min(left,Math.Max(boundary,1e-11));
                    f.Tick(step);left-=step;journey.Observe(f);Input(f);
                }
                Check(total<445,"matched timeout");
            }
            a.s.Learn(f);Check(money.Finish(f)==EconomyFinish.Paid&&money.Finish(f)==EconomyFinish.None,"matched payout");
            Check(a.b.Layers==null||a.b.Layers.Initial==(previous|f.NewStrata),"matched layers");
            result=new Result(total,f.StopFloor,f.NewStrata,a.b.Profile.Receipt.Credited,journey.TakeCore(out _));
        }
        Check(launched&&visited&&f.ProvesExcursion(),"turnout did not reach actual opportunity or prove complete witness, seed "+f.Stack.Seed);
        bool switched=command is TurnoutCommand.Take or TurnoutCommand.TakeLate;
        Check(completed==switched&&(command!=TurnoutCommand.Expired||closed),"command never exercised");
        var flight=f.OutsideFlight;Check(flight.Direction==-1&&flight.Rank==c.West&&f.ExcursionGap==c.West-c.Door&&old.DeepestOpen>=c.West,"route invented skip or rank");
        int roof=Array.FindIndex(f.Events,0,f.Count,h=>h.Storey==flight.Rank);
        Check(roof>=0,"receiving contact missing");var h=f.Events[roof];var end=flight.At(flight.Duration);
        Check(!h.IsFixture&&!h.Boosted&&!h.Bypassed&&h.X==flight.LocalArrival&&Math.Abs(h.Time-flight.Start-flight.Duration)<1e-8,"not a physical roof witness");
        Check(Math.Abs(flight.LocalArrival-(switched?-1.2:1.2))<1e-8&&Math.Abs(end.X-(flight.LocalArrival+flight.Offset))<1e-8&&Math.Abs(end.Y-flight.EndY)<1e-8,"different lane failed or snapped origin");
        Check(Math.Abs(h.Speed-end.VY)<1e-8&&h.Speed>0&&h.Speed<=16&&!flight.MomentumLocked&&!f.MomentumCarryUsed&&!f.MomentumReserveUsed,"hop invented momentum/energy");
        Check(flight.TurnoutSelected==switched&&flight.ValidTurnoutWitness&&flight.TurnoutAvailable&&flight.TurnoutWindowEnd-flight.TurnoutWindowStart>=.55,"bad turnout witness or insufficient legal window");
        if(switched)
        {
            Check(flight.TurnoutAt==choice&&Math.Abs(h.Speed-flight.TurnoutImpactSpeed)<1e-8,"stored choice and roof speed disagree");
            double lipAge=flight.TurnoutLipAge,eps=1e-7;var before=flight.At(lipAge-eps);var lip=flight.At(lipAge);double hopTime=flight.Duration-lipAge;
            Check(Math.Abs(lip.X-flight.TurnoutLipX)<1e-8&&Math.Abs(lip.Y-c.RampY(lip.X))<1e-8&&Math.Abs(lip.X-before.X)<2e-6&&Math.Abs(lip.Y-before.Y)<2e-6&&lip.VX<0&&lip.VY>=0&&hopTime>.1,"discontinuous deflector lip");
            Check(lip.VX*lip.VX+lip.VY*lip.VY<=before.VX*before.VX+before.VY*before.VY+1e-5,"deflector invented kinetic energy");
            for(int i=0;i<=200;i++)
            {
                double d=hopTime*i/200;var pos=flight.At(lipAge+d);
                Check(flight.TurnoutAirborne(lipAge+d)&&Math.Abs(pos.X-(lip.X+lip.VX*d))<1e-7&&Math.Abs(pos.Y-(lip.Y-lip.VY*d-.5*Fall.G*d*d))<1e-7&&Math.Abs(pos.VY-(lip.VY+Fall.G*d))<1e-7&&Math.Abs(pos.VX-lip.VX)<1e-7,"hop was not ballistically integrated");
                if(pos.X>=c.RampEnd)Check(pos.Y>=c.RampY(pos.X)-1e-7,"hop penetrated stock chute");
            }
        }
        else Check(flight.TurnoutAt==-1&&!flight.TurnoutAirborne(flight.Duration),"ignored choice changed stock route");
        for(int i=c.Door;i<flight.Rank;i++)Check(!f.IsOpen(i)&&!f.Events.Take(f.Count).Any(hit=>hit.Storey==i),"skipped floor invented");
        int expectedOpen=Math.Max(old.DeepestOpen,Math.Min(f.StopFloor,CampaignCredits.Terminal));
        Check(a.w.Value.DeepestOpen==expectedOpen&&a.w.Value.Receipt.Slabs==CampaignCredits.Blocks(expectedOpen)-CampaignCredits.Blocks(old.DeepestOpen),"repaid skipped slab");
        Check(!f.CanExcursion(-1)&&!a.b.UseExcursion(f,-1,true)&&!a.b.UseExcursionMomentum(f,true),"stopped body could accept action");
        return new TurnoutResult(result,f,old,a.w.Value,roof,choice,first,last,survey);
    }
    static void SameTurnout(TurnoutResult a,TurnoutResult b,bool sameChoice=true)
    {
        var f=a.Body;var g=b.Body;
        Check((!sameChoice||a.Choice==b.Choice)&&f.Time==g.Time&&f.StopFloor==g.StopFloor&&f.NewStrata==g.NewStrata&&f.Count==g.Count&&f.X==g.X&&f.Bottom==g.Bottom&&a.New.Same(b.New),"matched-clock state/receipt differs");
        for(int i=0;i<f.Count;i++)
        {
            var x=f.Events[i];var y=g.Events[i];Check(x.Time==y.Time&&x.Speed==y.Speed&&x.X==y.X&&x.Storey==y.Storey&&x.Floor==y.Floor&&x.Energy==y.Energy&&x.Resistance==y.Resistance&&x.Open==y.Open&&x.StrataBit==y.StrataBit,"matched-clock contact differs");
        }
    }
    static void TurnoutContactGuard(TurnoutResult r)
    {
        var f=r.Body;var h=r.Roof;var v=f.OutsideFlight;
        var timestamp=typeof(ExcursionCourse.Flight).GetField("turnoutAt",BindingFlags.NonPublic|BindingFlags.Instance);
        Check(timestamp!=null&&v.TurnoutSelected,"turnout timestamp fixture missing");double genuine=v.TurnoutAt;
        foreach(double fake in new[]{double.NaN,-2,-1,v.TurnoutWindowStart-.1,v.TurnoutWindowEnd+.05})
        {
            timestamp.SetValue(v,fake);Check(!f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,r.Old.DeepestOpen,out _,out _),"fabricated turnout timing accepted");
        }
        timestamp.SetValue(v,genuine);Check(f.ProvesExcursion(),"restored timestamp rejected");
        f.Events[r.RoofIndex]=new Fall.Impact(h.Floor,-h.X,h.Time,h.Speed,h.NominalResistance,false,h.Storey,h.Boosted,h.IsCoreTarget,h.StrataBit);
        Check(!f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,r.Old.DeepestOpen,out _,out _),"fabricated opposite lane accepted");
        f.Events[r.RoofIndex]=new Fall.Impact(h.Floor,h.X,h.Time,h.Speed+.01,h.NominalResistance,false,h.Storey,h.Boosted,h.IsCoreTarget,h.StrataBit);
        Check(!f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,r.Old.DeepestOpen,out _,out _),"fabricated hop energy accepted");
        f.Events[r.RoofIndex]=h;Check(f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,f.ExcursionArrival-1,out _,out _),"restored proof/unknown interval rejected");
    }
    static void DumpTurnout(string folder,string label,TurnoutResult stock,TurnoutResult turned)
    {
        foreach(var entry in new[]{(name:"normal",body:stock.Body),(name:"hop",body:turned.Body)})
        {
            var f=entry.body;var v=f.OutsideFlight;var points=new List<string>{"age\tworldX\tbottY\tVX\tVY"};
            for(int i=0;i<=600;i++){double age=v.Duration*i/600;var p=v.At(age);points.Add(FormattableString.Invariant($"{age:R}\t{p.X:R}\t{p.Y:R}\t{p.VX:R}\t{p.VY:R}"));}
            File.WriteAllLines(Path.Combine(folder,label+"-"+entry.name+".tsv"),points);
            File.WriteAllLines(Path.Combine(folder,label+"-"+entry.name+".hits.tsv"),new[]{"floor\ttime\tlocalX\topened\tenergy\tresistance"}.Concat(f.Events.Take(f.Count).Select(h=>FormattableString.Invariant($"{h.Storey+1}\t{h.Time:R}\t{h.X:R}\t{h.Open}\t{h.Energy:R}\t{h.Resistance:R}"))));
        }
    }
    static void TurnoutAudit(string[] args)
    {
        int count=args.Length>1?int.Parse(args[1]):128;string folder=args.Length>2?args[2]:null;if(folder!=null)Directory.CreateDirectory(folder);
        uint seed=41;int better=0,worse=0,same=0,alsoBetterLock=0,alsoWorseLock=0,retries=0,novel=0,newMoney=0,matched=0,best=0,worst=0;bool gotGain=false,gotLoss=false;
        double minWindow=99,minSpeed=99,maxSpeed=0;
        int late=0,distinguished=0,unclassified=0,inconclusive=0,cueAgree=0,cueOppose=0,cueTie=0,cueOpenWin=0,cueOpenLoss=0;
        bool showedCueHop=false,showedCueStay=false;
        var cueRows=new List<string>{"seed\tsurvey_floor\thop_cue\tstay_cue\tpredecision_hint\tstock_resistance_at_survey\thop_resistance_at_survey\tresult"};
        var rows=new List<string>{"seed\tsaved_floor\tapproach_x\troof\tstock_lane\thop_lane\tstock_speed\thop_speed\tlock_speed\tstock_stop\thop_stop\tlock_stop\tstock_cr\thop_cr\tlock_cr\tfirst_legal_s\tlast_legal_s\tchoice_s\tstock_duration\thop_duration"};
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var p=TravelFunds(t);double x=t.CertifiedX;int hz=new[]{30,60,144,15}[k%4];
            var stock=TurnoutDrop(TravelBody(t,p),x,TurnoutCommand.None,hz);
            var a=TravelBody(t,p);var turn=TurnoutDrop(a,x,TurnoutCommand.Take,hz);
            var locked=MomentumDrop(TravelBody(t,p),x,-1,MomentumCommand.Perfect,hz);
            var v=turn.Body.OutsideFlight;var n=stock.Body.OutsideFlight;
            Check(v.Start==n.Start&&v.Rank==n.Rank&&v.Y0==n.Y0&&v.V0==n.V0&&v.X0==n.X0,"different release/rank selected");
            for(int i=0;i<=100;i++)
            {double age=turn.Choice*i/100;var q=v.At(age);var basePos=n.At(age);Check(q.X==basePos.X&&q.Y==basePos.Y&&q.VX==basePos.VX&&q.VY==basePos.VY,"before action trajectory changed");}
            // Only the two labels from the live card, captured before any
            // route choice, determine a simple local hint. The subsequent
            // contacts are used solely to evaluate that hint, never to choose it.
            var scan=stock.Survey;Check(scan.Rank==turn.Survey.Rank&&scan.Hop==turn.Survey.Hop&&scan.Stay==turn.Survey.Stay,"predecision survey changed across same offer");
            int Prefer(string hop,string stay)
            {
                if(hop==stay)return 0;
                if(hop=="Překážka"||stay=="Překážka")return hop=="Překážka"?1:-1;
                if(hop=="Spára"||stay=="Spára")return hop=="Spára"?-1:1;
                if(hop=="Deska"||stay=="Deska")return hop=="Deska"?-1:1;
                return 0; // Do not rank support vs reinforced slab without known resistance.
            }
            int hint=Prefer(scan.Hop,scan.Stay);string evaluation;
            var stockHits=stock.Body.Events.Take(stock.Body.Count).Where(h=>h.Storey==scan.Rank).ToArray();
            var hopHits=turn.Body.Events.Take(turn.Body.Count).Where(h=>h.Storey==scan.Rank).ToArray();
            double stockResistance=stockHits.Sum(h=>h.Resistance),hopResistance=hopHits.Sum(h=>h.Resistance);
            bool stockOpen=stockHits.Any(h=>!h.IsFixture&&h.Open),hopOpen=hopHits.Any(h=>!h.IsFixture&&h.Open);
            if(scan.Hop==scan.Stay)evaluation="same labels";
            else if(hint==0){distinguished++;unclassified++;evaluation="different labels, no safe ordering";}
            else
            {
                distinguished++;
                if(stockHits.Length==0||hopHits.Length==0){inconclusive++;evaluation="survey slab not reached on both lanes";}
                else
                {
                    double localDelta=(hopResistance-stockResistance)*hint;
                    if(Math.Abs(localDelta)<1e-8){cueTie++;evaluation="actual local resistance tied";}
                    else if(localDelta>0){cueAgree++;evaluation="preferred lane lower actual local resistance";}
                    else {cueOppose++;evaluation="preferred lane higher actual local resistance";}
                    if(stockOpen!=hopOpen)
                    {
                        bool won=hint<0?hopOpen:stockOpen;if(won)cueOpenWin++;else cueOpenLoss++;
                        if(won&&(hint<0&&!showedCueHop||hint>0&&!showedCueStay))
                        {
                            showedCueHop|=hint<0;showedCueStay|=hint>0;
                            Console.WriteLine(FormattableString.Invariant($"LOCAL CUE EXAMPLE {seed}: before choice, floor {scan.Rank+1}, hop {scan.Hop}, stay {scan.Stay}. Actual local contacts stock R={stockResistance:R} (slab opens {stockOpen}), hop R={hopResistance:R} (slab opens {hopOpen}); hint {(hint<0?"hop":"stay")}."));
                        }
                    }
                }
            }
            cueRows.Add(FormattableString.Invariant($"{seed}\t{scan.Rank+1}\t{scan.Hop}\t{scan.Stay}\t{(hint<0?"hop":hint>0?"stay":"none")}\t{(stockHits.Length>0?stockResistance.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"-")}\t{(hopHits.Length>0?hopResistance.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"-")}\t{evaluation}"));
            double span=stock.Last-stock.First;minWindow=Math.Min(minWindow,span);Check(span>=.40,"insufficient input window at tested frame rate");
            int gain=turn.Drop.Rank-stock.Drop.Rank;if(gain>0){better++;best=Math.Max(best,gain);}else if(gain<0){worse++;worst=Math.Min(worst,gain);}else same++;
            int againstLock=turn.Drop.Rank-locked.Drop.Rank;if(againstLock>0)alsoBetterLock++;else if(againstLock<0)alsoWorseLock++;
            minSpeed=Math.Min(minSpeed,turn.Roof.Speed);maxSpeed=Math.Max(maxSpeed,turn.Roof.Speed);
            if(turn.Drop.Credits>0)newMoney++;if(turn.Drop.Rank>turn.Old.DeepestOpen)novel++;
            var again=TurnoutDrop(a,x,TurnoutCommand.Take,hz);
            Check(again.Drop.Rank==turn.Drop.Rank&&again.Drop.Credits==0&&again.New.Balance==turn.New.Balance,"same turn replay paid twice");retries++;
            if(k<8)
            {
                var expired=TurnoutDrop(TravelBody(t,p),x,TurnoutCommand.Expired,hz);SameTurnout(stock,expired);
                var at15=TurnoutDrop(TravelBody(t,p),x,TurnoutCommand.Take,15,true,true);var at144=TurnoutDrop(TravelBody(t,p),x,TurnoutCommand.Take,144,true,false);SameTurnout(at15,at144);matched++;
                var nearEnd=TurnoutDrop(TravelBody(t,p),x,TurnoutCommand.TakeLate,15,true,true);
                Check(nearEnd.Choice>at15.Choice+.5&&nearEnd.Body.OutsideFlight.TurnoutWindowEnd-nearEnd.Choice<=.1000001,"near-end accepted command not genuinely late");
                SameTurnout(at15,nearEnd,false);late++;
                TurnoutContactGuard(turn);
            }
            if(gain>0&&!gotGain||gain<0&&!gotLoss||k==0)
            {
                var label=k==0?"seed-41":gain>0?"gain-"+seed:"loss-"+seed;
                Console.WriteLine(FormattableString.Invariant($"EXAMPLE {seed}, same departure aiming X={x}, saved floor {turn.Old.DeepestOpen+1}, roof {turn.Roof.Storey+1}, stock {stock.Roof.X:F1}m/{stock.Roof.Speed:F3}m/s to floor {stock.Drop.Rank+1} (+{stock.Drop.Credits} Cr); hop {turn.Roof.X:F1}m/{turn.Roof.Speed:F3}m/s to floor {turn.Drop.Rank+1} (+{turn.Drop.Credits} Cr); old lock floor {locked.Drop.Rank+1} (+{locked.Drop.Credits} Cr)."));
                if(folder!=null)DumpTurnout(folder,label,stock,turn);
                gotGain|=gain>0;gotLoss|=gain<0;
            }
            rows.Add(FormattableString.Invariant($"{seed}\t{turn.Old.DeepestOpen+1}\t{x:R}\t{turn.Roof.Storey+1}\t{stock.Roof.X:R}\t{turn.Roof.X:R}\t{stock.Roof.Speed:R}\t{turn.Roof.Speed:R}\t{locked.Roof.Speed:R}\t{stock.Drop.Rank+1}\t{turn.Drop.Rank+1}\t{locked.Drop.Rank+1}\t{stock.Drop.Credits}\t{turn.Drop.Credits}\t{locked.Drop.Credits}\t{stock.First:R}\t{stock.Last:R}\t{turn.Choice:R}\t{n.Duration:R}\t{v.Duration:R}"));
            if((k+1)%16==0)Console.WriteLine($"turnout {k+1}/{count} seeds, {better}/{worse}/{same} deeper/shallower/tied, {retries} repeats +0 Cr");
        }
        if(folder!=null){File.WriteAllLines(Path.Combine(folder,"turnout.tsv"),rows);File.WriteAllLines(Path.Combine(folder,"cue-local.tsv"),cueRows);}
        Console.WriteLine(FormattableString.Invariant($"LOCAL CUE ONLY (roof plus next two real decks): {distinguished}/{count} offers distinguish lanes, {count-distinguished} identical labels, {unclassified} differing labels without ordering. Label-only heuristic compared to actual contacts at the shown rank: {cueAgree} lower, {cueOppose} higher, {cueTie} tied local resistance; {inconclusive} one or both lanes never reached the shown rank. Actual differential slab openings among those compared: preferred {cueOpenWin}, other {cueOpenLoss}. This is a local material hint, not a forecast of the run's stop, reward or energy. {late} first-vs-legal-near-end pairs identical actual contacts and receipt."));
        Check(retries==count&&(count<16||better>0&&worse>0&&alsoBetterLock>0&&alsoWorseLock>0),"turnout lacks real alternative stakes");
        Console.WriteLine(FormattableString.Invariant($"TURNOUT: {count} paired ordinary K seeds, {better}/{worse}/{same} deeper/shallower/tied vs stock (best +{best}, worst {worst}), {alsoBetterLock}/{alsoWorseLock} deeper/shallower vs lock, {novel} beyond saved depth, {newMoney} positive physical receipts; {retries} replays +0 Cr, {matched} paired matched-clock at 15/144 Hz incl stalls, measured input span ≥{minWindow:F3}s; physical impact {minSpeed:F3}–{maxSpeed:F3}m/s; focus, lease, replay, forged timestamp/lane/energy, ballistic model and old lock exclusion PASS."));
    }
    static (double minutes,int commands,int hops,int drops) FinishTurnout(TowerStack t,bool skill)
    {
        var f=Body(t);var w=new Funds();var parts=new Equipment();var b=Ordinary(f,w,parts,new Pieces());var survey=new CampaignSurvey();survey.Layout(t);
        var tried=new List<double>();int pick=0,commands=0,hops=0,excursionAttempts=0;double seconds=0;
        for(int i=0;i<65;i++)
        {
            if(b.GarageReady&&f.LaunchRank==0&&(!b.Has(BenchPart.Excursion)||excursionAttempts>=2||i>11))
            {if(b.Equipped==BenchPart.Excursion)b.Fit(BenchPart.Excursion);Check(b.ChangeStation(),"turnout ordinary garage");}
            bool known=b.SawFormation;double x;
            if(known)x=Follow(b,f,f.AimX,true);else if(i==0)x=0;else if(i==1&&b.Has(BenchPart.Scanner)&&b.Signal.Found)x=b.Signal.X;
            else if(f.LaunchRank!=0)
            {int lane=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(pick++%3);x=t[f.LaunchRank].WeakX(lane);}
            else x=LensAim(f,survey,tried);
            tried.Add(x);bool moved=false,took=false;
            var res=Drop(f,b,survey,x,sample:z=>
            {
                if(!z.ExcursionFitted||z.State!=Fall.Phase.Falling)return;
                if(!moved&&commands==0&&z.ExcursionWindow&&z.CanExcursion(-1))
                {Check(b.UseExcursion(z,-1,true),"manual live west excursion");commands++;moved=true;survey.Cancel();}
                else if(skill&&moved&&!took&&z.InExcursion&&z.CanExcursion(-1))
                {Check(b.UseExcursion(z,-1,true),"manual live turnout");hops++;took=true;}
            });
            seconds+=res.Seconds;if(f.ExcursionFitted)excursionAttempts++;
            if(res.Won)
            {
                Check(b.Has(BenchPart.Excursion),"ordinary shop not reached");int balance=b.Profile.Balance;var replay=Drop(f,b,survey,x,active:false);
                Check(replay.Won&&balance==b.Profile.Balance&&replay.Credits==0,"ordinary Core replay paid");return (seconds/60,commands,hops,i+1);
            }
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"lens");
            if(b.CanOrder(BenchPart.Excursion)){Check(b.Order(BenchPart.Excursion)==EconomyPurchase.Bought&&b.Fit(BenchPart.Excursion),"funded exterior item");}
            else if(b.CanOrder(BenchPart.Scanner))b.Order(BenchPart.Scanner);else if(b.CanOrder(BenchPart.Ram))b.Order(BenchPart.Ram);
        }
        throw new Exception("turnout ordinary campaign stalled on "+t.Seed);
    }
    static void TurnoutPacing(string[] args)
    {
        int count=args.Length>1?int.Parse(args[1]):32,total=0,hops=0,better=0,worse=0;uint seed=41;string output=args.Length>2?args[2]:null;
        var stock=new List<double>();var skilled=new List<double>();var rows=new List<string>{"seed\tstock_minutes\thop_minutes\tstock_runs\thop_runs\taccepted"};
        for(int i=0;i<count;i++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var a=FinishTurnout(t,false);var b=FinishTurnout(t,true);Check(a.commands==b.commands&&b.hops==b.commands,"full campaign choice not accepted");
            stock.Add(a.minutes);skilled.Add(b.minutes);total+=b.commands;hops+=b.hops;if(b.minutes<a.minutes-.0001)better++;if(b.minutes>a.minutes+.0001)worse++;
            rows.Add(FormattableString.Invariant($"{seed}\t{a.minutes:F4}\t{b.minutes:F4}\t{a.drops}\t{b.drops}\t{b.hops}"));
            if((i+1)%8==0)Console.WriteLine($"turnout pace {i+1}/{count} paired full K campaigns, {hops} accepted");
        }
        if(output!=null)File.WriteAllLines(output,rows);stock.Sort();skilled.Sort();Check(hops>0&&hops==total,"full campaign hop inactive");
        Console.WriteLine(FormattableString.Invariant($"TURNOUT PACE: {count}/{count} pairs of real K campaigns reached the physical Core with identical purchase policy; {hops} accepted choices; stock median {stock[count/2]:F2} minutes, hop {skilled[count/2]:F2}, {better}/{worse} faster/slower; all Core repeats +0 Cr. Simulation times, not human playtimes."));
    }
}

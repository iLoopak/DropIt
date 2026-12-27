using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static partial class StrataAudit
{
    static (Funds w,Equipment p,Pieces beds) AnchorFunds(TowerStack tower)
    {
        var prior=StartRotor(tower);
        // Keep the *same* production bench and its earned funds during the two
        // confirmations. Selecting a graph node alone must never buy or fit it.
        var f=Body(tower);var b=Ordinary(f,prior.w,prior.p,prior.beds);
        var s=new CampaignSurvey();s.Layout(tower);
        if(!b.CanOrder(BenchPart.Anchor))
        {
            // Hand-follow a known real fault if the seed doesn't pay enough
            // on its first certified descent; no deposits or simulated unlocks.
            for(int i=0;i<15&&!b.CanOrder(BenchPart.Anchor);i++)
                Drop(f,b,s,b.SawFormation?Follow(b,f,f.AimX,true):tower.CertifiedX);
        }
        Check(b.Has(BenchPart.Rotor)&&!b.Has(BenchPart.Anchor)&&!b.CanFit(BenchPart.Anchor)&&
            b.HasJob(BenchPart.Anchor)&&b.CanOrder(BenchPart.Anchor),"no honest K -> P -> 4 purchase on "+tower.Seed);
        Check(b.Fit(BenchPart.Rotor),"equip plain rotor before shopping");
        var nav=new WorkshopDagFocus();
        var ctx=new WorkshopTreeContext(b.Profile,b.Available,false,false,WorkshopReached.None,false,false,b.Intent);
        int start=b.Profile.Balance;
        Check(nav.Inspect(CampaignBench.AnchorId)&&b.Profile.Balance==start&&
            nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.BuyAnchor&&
            b.Order(BenchPart.Anchor)==EconomyPurchase.Bought&&b.Order(BenchPart.Anchor)==EconomyPurchase.Owned&&
            b.Profile.Balance==start-CampaignBench.AnchorCost&&b.Equipped==BenchPart.Rotor,"single explicit debit, not fit");
        Check(nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.FitAnchor&&
            b.Fit(BenchPart.Anchor)&&b.Equipped==BenchPart.Anchor,"explicit mount");
        return prior;
    }

    static (Fall f,CampaignBench b,CampaignSurvey s) AnchorBody(TowerStack t,(Funds w,Equipment p,Pieces beds) src,bool anchor=true)
    {
        var f=Body(t);
        var b=Ordinary(f,new Funds{Value=src.w.Value},new Equipment{Value=src.p.Value},new Pieces{Bits=src.beds.Bits});
        Check(b.Available&&b.Equipped==BenchPart.None&&b.Has(BenchPart.Anchor)&&
            b.Fit(anchor?BenchPart.Anchor:BenchPart.Rotor)&&b.AnchorInThisTower==anchor,"reopen and choose holder");
        var s=new CampaignSurvey();s.Layout(t);return (f,b,s);
    }
    readonly struct Pullback
    {
        internal readonly Result R;
        internal readonly int Out,Back,Fixtures;
        internal readonly bool Fork;
        internal readonly double OutAt,BackAt,Mark;
        internal Pullback(Result r,int outward,int back,int gear,double begin,double end,double mark,bool fork)
        {Fork=fork;R=r;Out=outward;Back=back;Fixtures=gear;OutAt=begin;BackAt=end;Mark=mark;}
    }
    static Pullback AnchorRoute((Fall f,CampaignBench b,CampaignSurvey s) a,double x,int dir,int first,
        int wait,int hz=60,string path=null,bool exactClock=false)
    {
        var z=a.f;double beg=-1,back=-1,mark=double.NaN,peak=double.NaN;
        bool fork=false;int opened=-1,returnOpen=-1,gear=0;var frames=path==null?null:new List<string>{"t\tx\ty\tvelocity\trank\tout\tback\tleft"};
        var res=Drop(z,a.b,a.s,x,false,hz,false,sample:f=>
        {
            if(frames!=null&&f.Time<22)frames.Add(FormattableString.Invariant(
                $"{f.Time:F7}\t{f.X:F6}\t{f.Bottom:F6}\t{f.Velocity:F6}\t{f.SurveyRank}\t{f.RotorSpent}\t{f.AnchorReturns}\t{f.AnchorLeft}"));
            if(f.State!=Fall.Phase.Falling||!f.RotorFitted)return;
            if(f.RotorSpent==0&&f.SurveyRank>=first&&(!exactClock||f.Time>=4.0-1e-8)&&f.CanRotor(dir))
            {
                double vx=f.Velocity,py=f.Bottom,now=f.Time;mark=f.X;peak=f.RotorDestination(dir);
                int count=f.Count;opened=f.OpenedCount;beg=f.Time;
                Check(!a.b.UseRotor(f,dir,false)&&!a.b.UseRotor(f,0,true)&&a.b.UseRotor(f,dir,true)&&
                    !a.b.UseRotor(f,-dir,true)&&f.X==mark&&f.Velocity==vx&&f.Bottom==py&&f.Time==now&&f.Count==count,
                    "outward command moved time/borrowed stock");
            }
            else if(f.RotorSpent==1&&f.AnchorLeft==0&&f.AnchorReturns==0)
            {
                Check(!f.CanRecall(-dir),"expired on fourth slab");
            }
            else if(wait>=0&&f.AnchorReturns==0&&f.RotorSpent==1&&f.OpenedCount-opened>=wait&&
                (!exactClock||f.Time>=4.5-1e-8)&&f.CanRecall(-dir))
            {
                double vx=f.Velocity,py=f.Bottom,now=f.Time;int count=f.Count,charge=f.RotorNeed;fork=f.CanRotor(dir);
                Check(!f.CanRotor(-dir),"return button advertised as another departure");
                Check(Math.Abs(f.X-peak)<1e-9&&Math.Abs(f.AnchorX-mark)<1e-9&&f.CanManoeuvre(-dir)&&
                    !f.CanRecall(dir)&&f.AnchorLeft==Fall.AnchorSpan-(f.OpenedCount-opened),"wrong aim/window");
                Check(!a.b.UseRotor(f,-dir,false)&&a.b.UseRotor(f,-dir,true)&&f.RotorSpent==1&&f.AnchorReturns==1&&
                    !f.CanRecall(dir)&&!f.CanRecall(-dir)&&f.RotorNeed==charge&&f.Velocity==vx&&f.Bottom==py&&
                    f.Time==now&&f.Count==count&&f.X==peak,"recall skipped motion or minted stock");
                back=f.Time;returnOpen=f.OpenedCount;
            }
            if(back>=0&&f.Time>=back+Fall.SideDuration)Check(f.X==mark,"missed true anchor including clamped leaves");
        });
        Check(z.ProvesRotor(),"ordered campaign trace");
        if(back>=0) Check(returnOpen>=opened&&returnOpen-opened<Fall.AnchorSpan,"out-of-range return");
        for(int i=0;i<z.Count;i++)
        {
            var h=z.Events[i];
            if(beg>=0&&h.Time>beg&&(back<0||h.Time<back+Fall.SideDuration)&&h.IsFixture&&h.Open&&h.StrataBit==0)
            {Check(z.Stack[h.Storey].TouchesFixture(h.X),"no actual object in the side lane");gear++;}
        }
        if(frames!=null)
        {
            File.WriteAllLines(path,frames);File.WriteAllLines(path+".hits",new[]{"rank\ttime\tx\tfixture\topen\tenergy\tresistance"}
                .Concat(z.Events.Take(z.Count).Select(h=>FormattableString.Invariant(
                    $"{h.Storey+1}\t{h.Time:R}\t{h.X:R}\t{h.IsFixture}\t{h.Open}\t{h.Energy:R}\t{h.Resistance:R}"))));
        }
        return new Pullback(res,z.RotorSpent,z.AnchorReturns,gear,beg,back,mark,fork);
    }

    static void CheckChainedChoice(TowerStack t,(Funds w,Equipment p,Pieces beds) saved,double x,int dir,int hz,Pullback reference)
    {
        var a=AnchorBody(t,saved);bool sent=false;double secondX=0;
        Drop(a.f,a.b,a.s,x,false,hz,false,sample:z=>
        {
            if(z.State!=Fall.Phase.Falling)return;
            if(z.RotorSpent==0&&z.Time==reference.OutAt)Check(a.b.UseRotor(z,dir,true),"matching first key");
            else if(z.RotorSpent==1&&z.Time==reference.BackAt)
            {
                secondX=z.X;
                Check(z.AnchorLeft==1&&z.RotorComboHit&&z.RotorNeed==0&&z.CanRecall(-dir)&&!z.CanRotor(-dir)&&z.CanRotor(dir)&&
                    a.b.UseRotor(z,dir,true)&&z.RotorSpent==2&&z.AnchorReturns==0&&z.AnchorX==secondX&&z.AnchorLeft==4,
                    "cannot choose new outward instead of available recall");
                sent=true;
            }
            else if(sent&&z.AnchorReturns==0&&z.CanRecall(-dir))
                Check(a.b.UseRotor(z,-dir,true)&&z.AnchorX==secondX,"recall did not bind to new stroke");
        });
        Check(sent&&a.f.ProvesRotor(),"chain not reproducible");
    }

    static int secondReturns,normalRefills,comboRefills;
    static void TwoTethers(TowerStack t,(Funds w,Equipment p,Pieces beds) saved)
    {
        var a=AnchorBody(t,saved);int outCount=0,returns=0,outFloor=0,dir=1;
        Drop(a.f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
        {
            if(z.State!=Fall.Phase.Falling)return;
            if(outCount==2)
            {
                Check(!z.CanRotor(-1)&&!z.CanRotor(1),"third outbound despite empty spool");
                if(returns==2)Check(!z.CanManoeuvre(-1)&&!z.CanManoeuvre(1),"spent thread returned again");
            }
            if(returns<outCount)
            {
                if(z.CanRecall(-dir))
                {
                    bool last=outCount==2;int charge=z.RotorNeed;
                    Check(z.AnchorMarkVisible&&a.b.UseRotor(z,-dir,true)&&z.AnchorMarkVisible&&
                        z.RotorNeed==charge&&z.RotorSpent==outCount,"recall cannot create another charge");
                    returns++;if(last)secondReturns++;
                }
                return;
            }
            if(outCount==2)return;
            if(outCount==0)dir=t.CertifiedX>0?-1:1;
            if(!z.CanRotor(dir))return;
            if(outCount>0)
            {
                int gap=z.OpenedCount-outFloor;
                Check(gap>=(z.RotorComboHit?Fall.RotorCombo:Fall.RotorPlain),"early second departure");
                if(z.RotorComboHit)comboRefills++;else normalRefills++;
            }
            int prev=z.RotorSpent;
            Check(a.b.UseRotor(z,dir,true)&&z.RotorSpent==prev+1&&z.AnchorMarkVisible&&
                z.AnchorLeft==Fall.AnchorSpan&&z.AnchorX==z.X,"no physical anchor mark on departure");
            outCount++;outFloor=z.OpenedCount;
        });
        Check(a.f.AnchorReturns==returns&&a.f.RotorSpent==outCount&&a.f.ProvesRotor()&&!a.f.AnchorMarkVisible,"full rope transaction");
    }

    static void CheckAnchorStock(TowerStack t,(Funds w,Equipment p,Pieces beds) a)
    {
        var raw=AnchorBody(t,a,false);var f=raw.f;
        f.Aim(0);raw.b.BindLayers(f);Check(f.BindRotor(true,true)&&f.Release()&&raw.b.Begin(f)==0,"plain rotor got recall lease");
        var ordinary=Body(t);var fresh=Ordinary(ordinary,new Funds(),new Equipment(),new Pieces());
        Check(!fresh.HasJob(BenchPart.Anchor)&&!fresh.CanOrder(BenchPart.Anchor)&&!fresh.CanFit(BenchPart.Anchor),"naked stock");
        var dev=new Fall();dev.SetStack(t,true);Check(!dev.BindRotor(true,true)&&!dev.AnchorFitted,"developer anchor");
        var forged=AnchorBody(t,a);
        forged.f.Aim(0);forged.b.BindLayers(forged.f);forged.f.BindRotor(true,true);forged.f.Release();
        long lease=forged.b.Begin(forged.f);Check(lease>0,"real lease");forged.f.BindRotor(true,false);forged.f.Tick(600);
        Check(forged.b.Finish(lease,forged.f)==EconomyFinish.None,"swapped head paid");
        string temp=Path.Combine(Path.GetTempPath(),"dropit-anchor-"+Guid.NewGuid().ToString("N"));
        try
        {
            var stock=new CampaignPartsFile(temp);string file=Path.Combine(temp,CampaignWalletFile.Namespace,"fitted-parts-v1.txt");
            Check(!stock.Add(0,8)&&!stock.Add(0,12)&&stock.Add(0,1)&&stock.Add(1,3)&&stock.Add(3,7),"invalid side-load");
            byte[] old=File.ReadAllBytes(file);
            Check(stock.Read(out int m)&&m==7&&old.SequenceEqual(File.ReadAllBytes(file))&&old.Last()=='7',"old stock not read-only");
            Check(stock.Add(7,15)&&!stock.Add(7,15)&&!stock.Add(15,7)&&new CampaignPartsFile(temp).Read(out m)&&m==15&&File.ReadAllText(file).EndsWith("F"),"updating old inventory");
            string header="DROPIT-WORKBENCH-1:";
            for(int value=1;value<=15;value++)
            {File.WriteAllText(file,header+value.ToString("X1",CultureInfo.InvariantCulture));
             bool ok=stock.Read(out int bits);Check(ok==CampaignPartsFile.ValidMask(value)&&(!ok||bits==value),"invalid combination");}
            File.WriteAllText(file,header+"Q");Check(!stock.Read(out _)&&!stock.Add(7,15)&&File.ReadAllText(file)==header+"Q","corrupt save overwritten");
        }
        finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }

    static (double minutes,int outCount,int backCount) EndWithAnchor(TowerStack t,bool steer)
    {
        var f=Body(t);var b=Ordinary(f,new Funds(),new Equipment(),new Pieces());var s=new CampaignSurvey();s.Layout(t);
        int shots=0,returns=0,pick=0;var lanes=new List<double>();double time=0;
        for(int i=0;i<65;i++)
        {
            if(b.GarageReady&&f.LaunchRank==0)Check(b.ChangeStation(),"ordinary garage");
            bool known=b.SawFormation;double x;
            if(known)x=Follow(b,f,f.AimX,true);
            else if(i==0)x=0;
            else if(i==1&&b.Has(BenchPart.Scanner)&&b.Signal.Found)x=b.Signal.X;
            else if(f.LaunchRank!=0)
            {
                int lane=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(pick++%3);
                x=t[f.LaunchRank].WeakX(lane);
            }
            else x=LensAim(f,s,lanes);
            lanes.Add(x);int excursion=-1,dir=0;
            var res=Drop(f,b,s,x,sample:z=>
            {
                if(!steer||known||!z.AnchorFitted||z.State!=Fall.Phase.Falling)return;
                // Only information the live HUD and scene expose. Swerve into
                // physical furnishing, then return, or thread a visible seam.
                if(excursion>=0&&z.CanRecall(-dir)&&z.OpenedCount-excursion>=1&&
                    (z.RotorComboHit||z.AnchorLeft==1||z.RotorPreview(-dir)==Fall.RotorSight.Seam))
                {Check(b.UseRotor(z,-dir,true),"return button");returns++;s.Cancel();excursion=-1;return;}
                if(z.AnchorLeft>0)return;
                var deck=t[z.SurveyRank];
                foreach(int d in new[]{-1,1})
                {
                    if(!z.CanRotor(d))continue;
                    var hint=z.RotorPreview(d);
                    if(!(hint==Fall.RotorSight.Furniture&&!deck.TouchesFixture(z.X)||
                        hint==Fall.RotorSight.Seam&&!deck.AtSeam(z.X)))continue;
                    Check(b.UseRotor(z,d,true),"normal direction");shots++;excursion=z.OpenedCount;dir=d;s.Cancel();break;
                }
            });
            time+=res.Seconds;
            if(res.Won)
            {
                Check(b.Has(BenchPart.Anchor)&&b.Equipped==BenchPart.Anchor,"no bypassed purchase");
                int balance=b.Profile.Balance;var again=Drop(f,b,s,x,active:false);
                Check(again.Won&&again.Credits==0&&balance==b.Profile.Balance,"extra core reward");
                return (time/60,shots,returns);
            }
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"paid lens");
            if(b.CanOrder(BenchPart.Rotor)){Check(b.Order(BenchPart.Rotor)==EconomyPurchase.Bought&&b.Fit(BenchPart.Rotor),"early rotor");}
            else if(b.CanOrder(BenchPart.Anchor)){Check(b.Order(BenchPart.Anchor)==EconomyPurchase.Bought&&b.Fit(BenchPart.Anchor),"real anchor");}
            else if(b.CanOrder(BenchPart.Scanner))b.Order(BenchPart.Scanner);
            else if(b.CanOrder(BenchPart.Ram))b.Order(BenchPart.Ram);
        }
        throw new Exception("K campaign stalled on "+t.Seed);
    }

    static void AnchorAudit(string[] args)
    {
        int n=args.Length>1?int.Parse(args[1]):64;string dir=args.Length>2?args[2]:null;
        if(dir!=null)Directory.CreateDirectory(dir);
        var times=new List<double>();var passive=new List<double>();int kept=0,returned=0,helps=0,hurts=0,hits=0,zero=0,expired=0,clipped=0,won=0,activeCore=0;
        int same=0,clock=0,best=0,worst=0,sideOnly=0,sideThenDeeper=0,forks=0;bool gotUp=false,gotDown=false,loggedLoot=false;
        uint seed=41;
        for(int i=0;i<n;i++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var saved=AnchorFunds(t);
            if(i==0)CheckAnchorStock(t,saved);TwoTethers(t,saved);
            foreach(double x in new[]{0.0,-1.2,1.2,-2.65,2.65})
            foreach(int d in new[]{-1,1})
            {
                int hz=new[]{30,60,144,15}[i%4];
                int first=(i%2==0?2:5);
                var hold=AnchorRoute(AnchorBody(t,saved),x,d,first,-1,hz);kept+=hold.Out;
                var original=AnchorBody(t,saved);var straight=AnchorRoute(original,x,0,first,-1,hz);
                var untouched=original.f.Events.Take(original.f.Count).Where(h=>h.IsFixture&&h.Open&&h.StrataBit==0).Select(h=>h.Storey).ToHashSet();
                foreach(int wait in new[]{0,1,2,3})
                {
                    var fork=AnchorBody(t,saved);
                    var tug=AnchorRoute(fork,x,d,first,wait,hz);
                    Check(tug.Out==hold.Out&&tug.OutAt==hold.OutAt,"A/B different release");
                    if(tug.Back==0)continue;returned++;
                    if(tug.Fork){forks++;if(forks<=10)CheckChainedChoice(t,saved,x,d,hz,tug);}
                    int change=tug.R.Rank-hold.R.Rank;
                    if(change>0){helps++;best=Math.Max(best,change);}else if(change<0){hurts++;worst=Math.Max(worst,-change);}else same++;
                    if(Math.Abs(x+d*Fall.RotorLane)>Fall.AimLimit)clipped++;
                    hits+=tug.Fixtures;
                    var side=fork.f.Events.Take(fork.f.Count).Where(h=>h.IsFixture&&h.Open&&h.StrataBit==0&&
                        h.Time>tug.OutAt&&h.Time<tug.BackAt+Fall.SideDuration&&h.Storey<straight.R.Rank&&
                        !untouched.Contains(h.Storey)&&!t[h.Storey].TouchesFixture(x)).Select(h=>h.Storey).ToList();
                    if(side.Count!=0)
                    {
                        sideOnly++;if(change>0)sideThenDeeper++;
                        if(change>0&&!loggedLoot&&dir!=null)
                        {
                            foreach(var option in new[]{("prima",0,-1),("vyjezd",d,-1),("navrat",d,wait)})
                                AnchorRoute(AnchorBody(t,saved),x,option.Item2,first,option.Item3,hz,Path.Combine(dir,"odbocka-"+option.Item1+".tsv"));
                            Console.WriteLine(FormattableString.Invariant($"odbocka: seed={seed}, aim={x}, outward={d}, first={first}, {hz}Hz, outward@{tug.OutAt:F3}s, back@{tug.BackAt:F3}s, straight={straight.R.Rank+1}, keep={hold.R.Rank+1}, recall={tug.R.Rank+1}; side-only real {t[side[0]].Fixture} on floor {side[0]+1}, absent on straight. No extra reward claim."));
                            loggedLoot=true;
                        }
                    }
                    if(wait>=1&&(change>0&&!gotUp||change<0&&!gotDown)&&dir!=null)
                    {
                        string label=change>0?"zachrana":"riziko";
                        var p=AnchorRoute(AnchorBody(t,saved),x,d,first,-1,hz,Path.Combine(dir,label+"-zustat.tsv"));
                        var q=AnchorRoute(AnchorBody(t,saved),x,d,first,wait,hz,Path.Combine(dir,label+"-vratit.tsv"));
                        Console.WriteLine(FormattableString.Invariant($"{label}: seed={seed}, aim={x}, outward={d}, first={first}, {hz}Hz, outward@{q.OutAt:F3}s, back@{q.BackAt:F3}s, keep={p.R.Rank+1}, recall={q.R.Rank+1}, furnishing={q.Fixtures}"));
                        if(change>0)gotUp=true;else gotDown=true;
                    }
                    if(wait==1&&tug.R.New==0)
                    {
                        int coins=fork.b.Profile.Balance;
                        var r=AnchorRoute(fork,x,d,first,wait,hz);
                        Check(r.R.Credits==0&&fork.b.Profile.Balance==coins&&r.OutAt==tug.OutAt&&r.BackAt==tug.BackAt&&r.R.Rank==tug.R.Rank,"duplicate payment");
                        int idx=Array.FindIndex(fork.f.Events,0,fork.f.Count,e=>e.Time>=r.OutAt);
                        Check(idx>=0,"missing moved contact");var h=fork.f.Events[idx];fork.f.Events[idx]=new Fall.Impact(h.Floor,h.X+.05,h.Time,h.Speed,h.NominalResistance,false,h.Storey);
                        Check(!fork.f.ProvesRotor(),"invented contact");zero++;
                    }
                }
                var late=AnchorRoute(AnchorBody(t,saved),x,d,first,4,hz);
                Check(late.Back==0&&late.R.Rank==hold.R.Rank,"expired recall changed path");expired+=late.Out;
            }
            if(i<8)
            {
                Fall baseline=null;
                foreach(int hz in new[]{30,60,120})
                {
                    var f=AnchorBody(t,saved);f.f.HitPause=false;var run=AnchorRoute(f,0,-1,2,0,hz,exactClock:true);
                    if(baseline==null)baseline=f.f;
                    else
                    {
                        Check(baseline.Count==f.f.Count&&baseline.Time==f.f.Time&&baseline.AnchorReturns==f.f.AnchorReturns&&Enumerable.Range(0,f.f.Count).All(k=>baseline.Events[k].X==f.f.Events[k].X&&baseline.Events[k].Time==f.f.Events[k].Time),"same timestamp changed across framerates");clock++;
                    }
                }
            }
            var yes=EndWithAnchor(t,true);var no=EndWithAnchor(t,false);times.Add(yes.minutes);passive.Add(no.minutes);won++;
            if(yes.backCount>0)activeCore++;
        }
        times.Sort();passive.Sort();Console.WriteLine(FormattableString.Invariant($"ANCHOR: {n} K towers; {returned} manual recalls on {kept} outward A/B baselines; dwell {helps} deeper (up to +{best}), {hurts} shallower (down to -{worst}), {same} same floor. {hits} furnishing contacts on excursions/recalls, {clipped} clipped-lane returns, {expired} expired-window control routes. {zero} duplicate curved receipts +0 Cr and tamper checks; {clock} exact matched-clock contact timelines. {won}/{n} paired 382-floor campaigns completed ({activeCore} with return); median {times[(n-1)/2]:F2} min vs {passive[(n-1)/2]:F2} same equipment, no commands. Core retries +0 throughout."));
        Console.WriteLine($"ACTUAL CHOICES: {sideOnly} excursions hit furniture off the original line while straight passed the same floor; {sideThenDeeper} also ended deeper than keeping the side lane. {secondReturns} legitimate final recalls with zero outward charges remaining; observed recharges {normalRefills} on slabs, {comboRefills} from furnishing. {forks} real return-vs-chain windows ({Math.Min(10,forks)} deliberate outward choices replayed).");
        Check(secondReturns>0&&(n<16||sideThenDeeper>0&&normalRefills>0&&comboRefills>0&&forks>0),"multi-use and side-object proof");
        Check(won==n&&returned>0&&helps>0&&hurts>0&&hits>0&&clipped>0&&zero>0&&(n<16||activeCore>0),"no consequential steering alternatives");
    }
}

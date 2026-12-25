using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using DropIt;

internal static partial class StrataAudit
{
    static (Funds w,Equipment p,Pieces beds) EarnTimed(TowerStack t)
    {
        var w=new Funds();var p=new Equipment();var beds=new Pieces();var f=Body(t);
        var b=Ordinary(f,w,p,beds);var s=new CampaignSurvey();s.Layout(t);
        Check(!b.HasSlot&&!b.HasJob(BenchPart.Timed)&&!b.Fit(BenchPart.Timed),"no free timed tool");
        // A fresh K game actually starts on this tower. Some random
        // towers correctly have no coupler job. Own it once, legitimately,
        // then carry the V1 inventory to subsequent redrawn towers.
        Check(t.Seed==CampaignComposer.StarterSeed,"normal first tower");
        Drop(f,b,s,0,false,30,false);
        Check(b.BuyInsight()==EconomyPurchase.Bought&&!b.HasJob(BenchPart.Timed),"no coupler bypass");
        Check(b.CanOrder(BenchPart.Ram)&&b.Order(BenchPart.Ram)==EconomyPurchase.Bought,"real centre-lane coupler job");
        Check(b.CanOrder(BenchPart.Timed),"timed availability "+t.Seed+"/"+b.Profile.Balance);
        var nav=new WorkshopDagFocus();var ctx=new WorkshopTreeContext(b.Profile,b.Available,false,false,WorkshopReached.None,false,false,b.Intent);
        Check(nav.Inspect(CampaignBench.TimedId)&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.BuyTimed,"real workshop action");
        int start=b.Profile.Balance;Check(b.Order(BenchPart.Timed)==EconomyPurchase.Bought&&b.Profile.Balance==start-CampaignBench.TimedCost&&b.Equipped==BenchPart.None,"manual debit");
        Check(b.Order(BenchPart.Timed)==EconomyPurchase.Owned&&b.Profile.Balance==start-CampaignBench.TimedCost&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.FitTimed&&b.Fit(BenchPart.Timed),"manual equip");
        Check(b.TimedStopAt(0)==f.StopFloor&&b.TimedStopAt(.5)<0,"do not project a remembered mark onto a different line");
        return(w,p,beds);
    }
    static (Fall f,CampaignBench b,CampaignSurvey s) TimedBranch(TowerStack t,(Funds w,Equipment p,Pieces beds) save,bool fit=true)
    {
        var f=Body(t);var b=Ordinary(f,new Funds{Value=save.w.Value},new Equipment{Value=save.p.Value},new Pieces{Bits=save.beds.Bits});var s=new CampaignSurvey();s.Layout(t);
        Check(b.Available&&b.Has(BenchPart.Timed)&&b.Equipped==BenchPart.None&&(!fit||b.Fit(BenchPart.Timed)),"reload does not fit");return(f,b,s);
    }
    static Fall.SpringRead lastTimedRead;static double lastTimedBite;
    static Result TimedTake((Fall f,CampaignBench b,CampaignSurvey s) d,double x,int pump,int discharge,int hz=30,string trace=null)
    {
        var f=d.f;var rows=trace==null?null:new List<string>{"time,rank,bottom,speed,stored,keys,pending,sight,lead"};
        double expectK=0,expectAdded=0;bool saw=false;Fall.SpringRead readout=Fall.SpringRead.None;
        var rr=Drop(f,d.b,d.s,x,false,hz,false,sample:z=>{
            int n=z.Count,j=z.OpenedCount;double y=z.Bottom,v=z.Velocity,stock=z.TimedStored;
            int rank=z.TimedSight;if(rank>=0&&pump>=0&&((z.TimedKeys==0&&rank>=pump)||(z.TimedKeys==1&&discharge!=0&&(discharge==1||z.TimedLead<=(discharge==2?.39:.13)))))
            {
                if(z.TimedKeys==1){readout=z.TimedRead(out expectK,out double p,out _);expectAdded=p*Fall.TimedBite(z.TimedLead);saw=true;Check(readout!=Fall.SpringRead.None,"no guessed target");}
                Check(!d.b.UseTimed(z,false)&&d.b.UseTimed(z,true)&&!d.b.UseTimed(z,true),"focus, no double press");
                Check(n==z.Count&&j==z.OpenedCount&&y==z.Bottom&&v==z.Velocity&&stock==z.TimedStored&&z.TimedPending==rank,"input changes no physics/economy before contact");
            }
            if(rows!=null)rows.Add(FormattableString.Invariant($"{z.Time:R},{z.SurveyRank},{z.Bottom:R},{z.Velocity:R},{z.TimedStored:R},{z.TimedKeys},{z.TimedPending},{rank},{z.TimedLead:R}"));
        });
        Check(!f.TimedFitted||f.ProvesTimed(),"trace rejected");
        if(f.TimedPump>=0) {
            var h=f.Events[f.TimedPump];Check(!h.IsFixture&&f.Stack[h.Storey].Material!=FloorMaterial.Braced&&f.TimedDraw>=0&&f.TimedDraw<=h.Left&&f.TimedDraw<=Fall.TimedCapacity,"bank input must come out of residual after real fracture");
        }
        if(f.TimedStrike>=0) {
            var h=f.Events[f.TimedStrike];
            Check(saw&&Math.Abs(.5*f.TimedContactV*f.TimedContactV-expectK)<1e-7&&Math.Abs(f.TimedReturn-expectAdded)<1e-7&&
                (readout!=Fall.SpringRead.AlreadyOpen||h.Open)&&(readout!=Fall.SpringRead.TooHard||!h.Open),"physical HUD prediction missed actual impact");
            Check(h.Storey>f.Events[f.TimedPump].Storey&&!h.IsFixture&&f.Stack[h.Storey].Material==FloorMaterial.Braced&&
                h.Storey<=f.Events[f.TimedPump].Storey+Fall.TimedHold&&f.TimedWork>=0&&f.TimedWork<=Fall.TimedTether*Fall.TimedDrag+1e-8&&f.TimedReturn<=Math.Min(Fall.TimedCapacity,f.TimedDraw+f.TimedWork)*Fall.TimedEfficiency+1e-8&&
                Math.Abs(h.Energy-.5*f.TimedContactV*f.TimedContactV-f.TimedReturn)<1e-8,"release energy ledger");
        }
        if(trace!=null) {
            File.WriteAllLines(trace,rows);
            File.WriteAllLines(trace+".beds",new[]{"rank,worldY,shell,material,seam,support,fixture,fixtureX,fixtureHalf,localResistance"}.Concat(
                Enumerable.Range(0,Math.Min(f.Stack.FloorCount,f.StopFloor+5)).Select(r=>{
                    var m=f.Stack[r];return FormattableString.Invariant($"{r},{f.Stack.SurfaceY(r,x):R},{m.Shell},{m.Material},{m.AtSeam(x)},{m.AtSupport(x)},{m.Fixture},{m.FixtureX:R},{m.FixtureReach-CampaignCoreShape.WasherHalfWidth:R},{m.Resistance(x):R}");
                })));

            File.WriteAllLines(trace+".hits",new[]{"rank,time,x,energy,resistance,open,fixture,material,pump,strike"}.Concat(f.Events.Take(f.Count).Select((h,i)=>FormattableString.Invariant($"{h.Storey},{h.Time:R},{h.X:R},{h.Energy:R},{h.Resistance:R},{h.Open},{h.IsFixture},{f.Stack[h.Storey].Material},{i==f.TimedPump},{i==f.TimedStrike}"))));
        }
        lastTimedRead=readout;lastTimedBite=f.TimedGain;return rr;
    }
    static (double min,int runs,int fires) FinishTimed(TowerStack t,bool use)
    {
        var first=Tower(CampaignComposer.StarterSeed);var f=Body(first);var b=Ordinary(f,new Funds(),new Equipment(),new Pieces());var s=new CampaignSurvey();s.Layout(first);
        var warm=Drop(f,b,s,0);Check(b.BuyInsight()==EconomyPurchase.Bought&&b.Order(BenchPart.Ram)==EconomyPurchase.Bought&&b.Order(BenchPart.Timed)==EconomyPurchase.Bought&&b.Fit(BenchPart.Timed),"normal centre-lane first purchase: Průsvit, coupler, timed tool");
        if(t.Seed!=first.Seed){Check(f.SetStack(t),"ordinary changed tower");b.Layout(f);s.Layout(t);}else t=first;
        // Play the same centre line with the fitted device idle. The player
        // now knows the beds actually reached, not a simulator prediction.
        var seen=new HashSet<int>();var probe=Drop(f,b,s,0,sample:z=>{int r=z.TimedSight;if(r>=0)seen.Add(r);});
        var choice=(from h in f.Events.Take(f.Count) where !h.IsFixture&&t[h.Storey].Material==FloorMaterial.Braced
                    from r in seen where r<h.Storey&&h.Storey-r<=Fall.TimedHold
                    orderby h.Open?1:0,h.Left,Math.Abs((h.Storey-r)-3),h.Storey select (r,h.Storey)).First();
        var tried=new List<double>();int pick=0,best=-1,uses=0,offers=0;double remembered=0,seconds=warm.Seconds+probe.Seconds;
        for(int run=0;run<85;run++)
        {
            bool trial=b.Equipped==BenchPart.Timed&&offers==0;
            if(!trial&&offers>0&&b.GarageReady&&f.LaunchRank==0)Check(b.ChangeStation(),"ordinary garage");
            double x;
            if(trial)x=remembered;
            else if(b.SawFormation&&offers>0)x=Follow(b,f,f.AimX,true);
            else if(run==0)x=0;
            else if(f.LaunchRank!=0){
                int lane=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(pick++%3);x=t[f.LaunchRank].WeakX(lane);
            } else x=LensAim(f,s,tried);
            tried.Add(x);bool chose=false;
            var res=Drop(f,b,s,x,sample:z=>{
                if(!trial||z.TimedSight<0)return;
                if(z.TimedKeys==0&&!chose&&z.TimedSight==choice.r){chose=true;if(use)Check(b.UseTimed(z,true),"real compression");}
                else if(use&&z.TimedKeys==1&&z.TimedSight==choice.Storey&&z.TimedLead<=.38)Check(b.UseTimed(z,true),"real discharge");
            });
            seconds+=res.Seconds;uses+=f.TimedStrike>=0?1:0;
            if(f.LaunchRank==0&&f.OpenedCount>best){best=f.OpenedCount;remembered=x;}
            if(trial&&chose){offers++;Check(b.Fit(BenchPart.Timed)&&b.Equipped==BenchPart.None,"stow manually");}
            if(res.Won){
                int bal=b.Profile.Balance;var same=Drop(f,b,s,x,active:false);
                Check(same.Won&&same.Credits==0&&bal==b.Profile.Balance&&b.Has(BenchPart.Timed)&&offers==1,"full K reached Core without real ownership/choice/zero repeat");
                return(seconds/60,run+3,uses);
            }
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"earned insight");
            if(b.CanOrder(BenchPart.Timed))Check(b.Order(BenchPart.Timed)==EconomyPurchase.Bought&&b.Fit(BenchPart.Timed),"purchase is voluntary");
            else if(b.CanOrder(BenchPart.Ram))Check(b.Order(BenchPart.Ram)==EconomyPurchase.Bought,"earned prerequisite");
            else if(offers>0&&b.CanOrder(BenchPart.Scanner))b.Order(BenchPart.Scanner);
        }
        throw new Exception($"end-to-end stalled: {t.Seed} best={best} CR={b.Profile.Balance} offers={offers} ram={b.Has(BenchPart.Ram)} zone={f.StopFloor}");
    }
    static void TimedPacing(string[] args)
    {
        int count=args.Length>1?int.Parse(args[1]):64;string dest=args.Length>2?args[2]:null;
        var a=new List<double>();var b=new List<double>();var rows=new List<string>{"seed,declineMinutes,engageMinutes,declineDrops,engageDrops,fired"};
        uint seed=41;int fired=0,fast=0,slow=0;
        for(int i=0;i<count;i++,seed=unchecked(seed*1664525u+1013904223u)){
            var t=Tower(seed);var u=FinishTimed(t,false);var v=FinishTimed(t,true);fired+=v.fires;
            a.Add(u.min);b.Add(v.min);if(v.min<u.min-.0001)fast++;if(v.min>u.min+.0001)slow++;
            rows.Add(FormattableString.Invariant($"{seed},{u.min:R},{v.min:R},{u.runs},{v.runs},{v.fires}"));
        }
        if(dest!=null)File.WriteAllLines(dest,rows);a.Sort();b.Sort();
        double Med(List<double> d)=>(d[(d.Count-1)/2]+d[d.Count/2])*.5;
        Console.WriteLine(FormattableString.Invariant($"TIMED PACE: {count} paired complete K campaigns from empty save to physical Core; {count} manually banked versus decline, {fired} returned, {2*count} Core repeats +0 Cr. Median {Med(a):F2}/{Med(b):F2} simulated minutes; {fast} faster, {slow} slower."));
    }
    static void TimedAudit(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;int count=args.Length>1?int.Parse(args[1]):128;string folder=args.Length>2?args[2]:Path.Combine(Path.GetTempPath(),"dropit-timed");
        Directory.CreateDirectory(folder);
        string fileRoot=Path.Combine(folder,"roundtrip-"+Guid.NewGuid().ToString("N"));var pf=new CampaignPartsFile(fileRoot);
        Check(!pf.Add(0,64)&&pf.Add(0,2)&&pf.Add(2,66)&&pf.Read(out int mask)&&mask==66&&!pf.Add(66,66),"real V1 coupler/timed purchase round-trip");
        Directory.Delete(fileRoot,true);
        var rows=new List<string>{"seed,aim,pump,mode,baseStop,timedStop,bankFloor,strikeFloor,draw,returned,baseCr,timedCr,readout,bite"};uint seed=41;
        int n=0,idle=0,deeper=0,sooner=0,same=0,banked=0,strikes=0,maxUp=0,maxDown=0,repeat=0;bool gotPlus=false,gotMinus=false;
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var save=EarnTimed(Tower(CampaignComposer.StarterSeed));
            if(k==0){
                var g=TimedBranch(t,save);g.f.Aim(t.CertifiedX);g.b.BindLayers(g.f);
                Check(g.f.BindTimed(true)&&!g.f.BindPad(true)&&!g.f.BindRotor(true)&&g.f.Release()&&!g.f.KeyTimed(),"no stacking or premature input");
                var standard=new CampaignWallet(save.w);Check(standard.Begin(g.f)==0&&standard.BeginForStrata(g.f,g.b.Layers,false)==0,"stock ledger rejects unlicensed tool");
                var other=Ordinary(Body(t),save.w,new Equipment(),new Pieces{Bits=save.beds.Bits});other.Layout(g.f);Check(other.Begin(g.f)==0,"no unfunded lease");
                Check(!CampaignPartsFile.ValidMask(64)&&CampaignPartsFile.ValidMask(66)&&!CampaignPartsFile.ValidMask(255),"legacy parts guard");
            }
            foreach(double x in new[]{0,-1.2,1.2,-2.4,2.4,t.CertifiedX}.Distinct())
            {
                var off=TimedBranch(t,save,false);var old=TimedTake(off,x,-1,0);var passive=TimedBranch(t,save);var baseline=TimedTake(passive,x,-1,0);
                Check(old.Rank==baseline.Rank&&off.f.Time==passive.f.Time&&off.f.Count==passive.f.Count&&old.Credits==baseline.Credits&&off.f.Events.Take(off.f.Count).SequenceEqual(passive.f.Events.Take(passive.f.Count)),"unpressed parity");idle++;
                // All marks below come from the already played, fully observed
                // stock run. No unseen levels or predicted payouts choose a target.
                var at=passive.f.Events.Take(passive.f.Count).Where(h=>!h.IsFixture&&h.Storey>3&&t[h.Storey].Material==FloorMaterial.Braced)
                    .OrderBy(h=>h.Left).ThenBy(h=>h.Storey).Select(h=>h.Storey).Take(2).ToArray();
                var pumps=new[]{1,3,Math.Max(1,baseline.Rank-3),Math.Max(1,baseline.Rank-1)}.Concat(at.SelectMany(r=>new[]{r-3,r-1})).Distinct();
                foreach(int pump in pumps)foreach(int mode in new[]{0,1,2}) {
                    var q=TimedBranch(t,save);var active=TimedTake(q,x,pump,mode);var f=q.f;int diff=active.Rank-baseline.Rank;
                    if(f.TimedPump<0){Check(diff==0&&active.Credits==baseline.Credits,"no phantom");continue;}
                    n++;if(f.TimedDraw>0)banked++;if(f.TimedStrike>=0)strikes++;
                    if(diff>0){deeper++;maxUp=Math.Max(maxUp,diff);}else if(diff<0){sooner++;maxDown=Math.Max(maxDown,-diff);}else same++;
                    int pr=f.Events[f.TimedPump].Storey,sr=f.TimedStrike>=0?f.Events[f.TimedStrike].Storey:-1;
                    rows.Add(FormattableString.Invariant($"{seed},{x:R},{pump},{mode},{baseline.Rank},{active.Rank},{pr},{sr},{f.TimedDraw:R},{f.TimedReturn:R},{baseline.Credits},{active.Credits},{lastTimedRead},{lastTimedBite:R}"));
                    if(diff>=1&&!gotPlus||diff<=-1&&!gotMinus) {
                        string c=diff>0?"gain":"loss";if(diff>0)gotPlus=true;else gotMinus=true;
                        TimedTake(TimedBranch(t,save),x,-1,0,30,Path.Combine(folder,c+"-base.csv"));
                        TimedTake(TimedBranch(t,save),x,pump,mode,30,Path.Combine(folder,c+"-timed.csv"));
                        File.WriteAllText(Path.Combine(folder,c+".txt"),rows[rows.Count-1]);
                    }
                    if(pr>=0&&mode==2&&pump==1) {
                        int balance=q.b.Profile.Balance;var replay=TimedTake(q,x,pump,mode);Check(replay.Credits==0&&q.b.Profile.Balance==balance,"replaying an earned drop pays +0");repeat++;
                    }
                }
            }
        }
        File.WriteAllLines(Path.Combine(folder,"pairs.csv"),rows);
        Console.WriteLine($"TIMED: {count} seeds; {idle} untouched contact streams identical; {n} paid-kit A/B trials ({banked} banked, {strikes} discharged); {deeper} deeper up to +{maxUp}, {sooner} shorter down to -{maxDown}, {same} unchanged; {repeat} full physical replays +0 Cr.");
        if(count>=32) {
            Check(gotPlus&&gotMinus&&strikes>0,"both meaningful outcomes required");
            var tower=Tower(41);var save=EarnTimed(tower);Fall.Impact? previous=null;
            foreach(int hz in new[]{15,30,60,144}){
                var d=TimedBranch(tower,save);var v=TimedTake(d,0,74,2,hz);var f=d.f;
                Check(f.TimedStrike>=0&&v.Rank==84&&lastTimedRead==Fall.SpringRead.InRange,"readable real opening across display rates");
                var h=f.Events[f.TimedStrike];Check(h.Open&&(previous==null||Math.Abs(previous.Value.Energy-h.Energy)<1e-8),"rate-independent bite in the full clutch window");previous=h;
                f.Events[f.TimedStrike]=new Fall.Impact(h.Floor,h.X,h.Time,h.Speed+1,h.NominalResistance,false,h.Storey);
                Check(!f.ProvesTimed()&&!CampaignCredits.TimedEvidence(f,f.Strata,0,200,out _,out _),"refused modified load-bearing contact");
            }
        }
    }
}

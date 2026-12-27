using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DropIt;
internal static class BenchAudit
{
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 sealed class Funds:ICampaignWalletStore {public CampaignWalletState Value;public int Writes;public bool TryLoad(out CampaignWalletState s){s=Value;return true;} public bool TryCommit(in CampaignWalletState a,in CampaignWalletState b){if(!Value.Same(a)||!b.Valid)return false;Value=b;Writes++;return true;}}
 sealed class Parts:ICampaignPartsStore {public int Value,Writes;public bool Read(out int v){v=Value;return true;}public bool Add(int from,int to){if(Value!=from)return false;Value=to;Writes++;return true;}}
 static TowerStack Build(uint seed)=>CampaignRootShelf.Install(CampaignFull.Build(seed,3839,true,true,true,true,true));
 static Fall Body(TowerStack tower){var b=new Fall();Check(b.SetStack(tower),"actual full campaign");b.HitPause=true;return b;}
 static (double seconds,int rank,int opened,int paid,int armed) Drop(Fall b,CampaignBench bank,double x,bool e=false,int hz=30)
 {
  b.Aim(x);b.BindBenchStrike(bank.RazInThisTower?bank.Target:default);Check(b.Release(),"legitimate release");
  var money=new EconomyFlow(bank);money.Begin(b);
  double clock=0,after=0;int arm=0;
  while(b.State==Fall.Phase.Falling){if(e&&b.CanQueueBenchStrike){if(b.ArmCharge())arm++;}else if(e&&b.Charge==Fall.ChargePhase.Ready){if(after>=.22&&b.ArmCharge())arm++;after+=1d/hz;}b.Tick(1d/hz);clock+=1d/hz;Check(clock<420,"stuck");}
  Check(money.Finish(b)==EconomyFinish.Paid&&money.Finish(b)==EconomyFinish.None,"actual receipt once");return(clock,b.StopFloor,b.OpenedCount,bank.Profile.Receipt.Credited,arm);
 }
 // Displayed lamp pair only: no ideal route or target coordinate.
 static double Lamp(Fall b,CampaignSurvey survey,int direction)
 {
  var g=survey.Lens(b.Stack,out _);
  for(int j=0;j<=60;j++){double x=(j%2==0?1:-1)*direction*((j+1)/2)*.1;b.Aim(x);if((g.Alignment(b.Stack,x)&3)==3&&!survey.BeforeFocus(b))return x;}
  return 0;
 }
 static void DifferentAims()
 {
  int both=0,moreCashScanner=0,moreCashRam=0,draw=0,differentSides=0,fixtureWithoutDepth=0,combinedBeat=0;
  uint seed=93;var sTimes=new List<double>();var rTimes=new List<double>();
  for(int n=0;n<128;n++)
  {
   seed=unchecked(seed*1664525u+1013904223u);var tower=Build(seed);
   double initial=(n%9-4)*.48;var a=Body(tower);var bankA=new CampaignBench(new CampaignWallet(new Funds()),new Parts());bankA.Layout(a);
   var init=Drop(a,bankA,initial);bankA.BuyInsight();
   if(!bankA.CanOrder(BenchPart.Scanner))continue;
   var sig=bankA.Signal;bool testRam=bankA.CanOrder(BenchPart.Ram);var slot=bankA.Target;
   bankA.Order(BenchPart.Scanner);bankA.Fit(BenchPart.Scanner);
   // Follow the displayed arrow from the player's actual starting line, not
   // the internal band centre. No hidden target depth or winning lane is read.
   double tx=initial;for(int tries=0;tries<130&&sig.Direction(tx)!=0;tries++)tx+=sig.Direction(tx)*.05;
   Check(sig.Direction(tx)==0,"visible arrow failed");var s=Drop(a,bankA,tx);
   Check(s.opened>sig.Rank&&bankA.Profile.Receipt.Fixtures>0,"new layout paid phantom furniture");
   if(s.rank<=init.rank)fixtureWithoutDepth++;
   if(!testRam)continue;
   var b=Body(tower);var bankB=new CampaignBench(new CampaignWallet(new Funds()),new Parts());bankB.Layout(b);Drop(b,bankB,initial);bankB.BuyInsight();
   bankB.Order(BenchPart.Ram);bankB.Fit(BenchPart.Ram);var r=Drop(b,bankB,slot.X,true);Check(r.armed==1&&r.rank>init.rank,"learned gate stayed shut");
   both++;if(s.paid>r.paid)moreCashScanner++;else if(r.paid>s.paid)moreCashRam++;else draw++;
   if(Math.Abs(tx-slot.X)>.3)differentSides++;sTimes.Add(s.seconds);rTimes.Add(r.seconds);
   if(s.rank<=init.rank&&r.rank>init.rank)combinedBeat++;
  }
  sTimes.Sort();rTimes.Sort();
  Check(both>=10&&differentSides>=8&&moreCashRam>0&&moreCashScanner>0&&fixtureWithoutDepth>0,"not enough contrasting real jobs");
  Console.WriteLine($"128 additional off-centre starts: {both} offered both live jobs after Průsvit, {differentSides} had >30cm between targets. Gross receipt wins scanner/ram/tie: {moreCashScanner}/{moreCashRam}/{draw}. {fixtureWithoutDepth} truly new furniture receipts without a new depth record, {combinedBeat} with both tools available. Median duration of those options: furniture {sTimes[sTimes.Count/2]:F1}s, ram {rTimes[rTimes.Count/2]:F1}s.");
 }
 static void DiskAndModal()
 {
  string dir=Path.Combine(Path.GetTempPath(),"dropit-bench-test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try
  {
   var tower=Build(41);var f=Body(tower);var choice=DropItModeMenu.Next(DropItModeMenu.Mode.Short,DropItModeMenu.Mode.Campaign);
   var plain=DropItModeMenu.OpenCampaign(new[]{"DropIt"},true,choice,true,f,()=>new CampaignWalletFile(dir));
   var store=new CampaignPartsFile(dir);var b=new CampaignBench(plain,store);b.Layout(f);
   string v1=Path.Combine(dir,CampaignWalletFile.Namespace,CampaignWalletFile.Filename), side=Path.Combine(Path.GetDirectoryName(v1),"fitted-parts-v1.txt");
   string relay=Path.Combine(dir,"other-mode.sentinel");File.WriteAllText(relay,"leave alone");
   Check(b.Available&&!File.Exists(v1)&&!File.Exists(side)&&b.Order(BenchPart.Ram)==EconomyPurchase.NotReady,"open/first use wrote or bought");
   Check(Drop(f,b,0).paid==42&&b.BuyInsight()==EconomyPurchase.Bought&&b.Profile.Balance==34,"starter credit");
   var original=File.ReadAllBytes(v1);var secondBody=Body(tower);
   var second=new CampaignBench(new CampaignWallet(new CampaignWalletFile(dir)),new CampaignPartsFile(dir));second.Layout(secondBody);
   // Both windows see the old balance and empty equipment state before the first purchase.
   var graph=new WorkshopDagFocus();
   WorkshopTreeContext View()=>new(b.Profile,b.Available,b.CanBuy,false,WorkshopReached.CompletedIntro,true,false,b.Intent);
   graph.Reset();Check(graph.Inspect(CampaignBench.ScannerId)&&graph.Pinned&&graph.ItemId==CampaignBench.ScannerId,"inspect by shortcut");
   Check(b.Profile.Balance==34&&!File.Exists(side),"inspect purchased");
   Check(graph.Input(WorkshopCommand.Back,-1,false,false,View())==WorkshopIntent.None&&!graph.Pinned&&b.Profile.Balance==34,"back purchased");
   Check(graph.Inspect(CampaignBench.ScannerId)&&graph.Input(WorkshopCommand.Confirm,-1,false,false,View())==WorkshopIntent.BuyScanner,"two-edge order");
   Check(b.Order(BenchPart.Scanner)==EconomyPurchase.Bought&&b.Profile.Balance==6&&b.Equipped==BenchPart.None&&File.Exists(side),"order debited wrong or auto fitted");
   Check(original.SequenceEqual(File.ReadAllBytes(v1)),"equipment changed original V1");
   Check(second.Order(BenchPart.Scanner)==EconomyPurchase.Unavailable&&second.Profile.Balance==6&&second.Order(BenchPart.Scanner)==EconomyPurchase.Owned,"stale receipt debited twice");
   Check(b.Order(BenchPart.Ram)==EconomyPurchase.NotEnough&&!b.Fit(BenchPart.Ram)&&b.Goal()=="Ráz: chybí 10 Cr.","no valid distinct next goal");
   Check(graph.Input(WorkshopCommand.Confirm,-1,false,false,View())==WorkshopIntent.FitScanner&&b.Fit(BenchPart.Scanner),"manual fit");
   var saved=File.ReadAllBytes(side);var next=Body(tower);var again=new CampaignBench(new CampaignWallet(new CampaignWalletFile(dir)),new CampaignPartsFile(dir));again.Layout(next);
   Check(again.Available&&again.Has(BenchPart.Scanner)&&again.Profile.Balance==6&&again.Equipped==BenchPart.None&&saved.SequenceEqual(File.ReadAllBytes(side)),"reopened profile");
   var before=File.ReadAllBytes(v1);var cash=new EconomyFlow(again);next.Aim(.2);next.Release();cash.Begin(next);
   for(int k=0;k<120;k++)next.Tick(1d/30);
   cash.Cancel();Check(before.SequenceEqual(File.ReadAllBytes(v1))&&saved.SequenceEqual(File.ReadAllBytes(side)),"abort wrote");
   File.WriteAllText(side,"broken");var rejected=new CampaignBench(new CampaignWallet(new CampaignWalletFile(dir)),new CampaignPartsFile(dir));
   Check(!rejected.Available&&!rejected.CanBuy&&rejected.Order(BenchPart.Ram)==EconomyPurchase.Unavailable&&File.ReadAllText(side)=="broken"&&File.ReadAllText(relay)=="leave alone"&&before.SequenceEqual(File.ReadAllBytes(v1)),"corrupt ledger fell back to free stock");
  }
  finally {Directory.Delete(dir,true);}
 }
 static void InputEdges()
 {
  var t=Build(41);var w=new Funds();var parts=new Parts();var f=Body(t);var b=new CampaignBench(new CampaignWallet(w),parts);b.Layout(f);
  var first=Drop(f,b,0);b.BuyInsight();var spot=b.Target;Check(spot.Enabled&&spot.Storey==first.rank,"not last real impact");
  f.Aim(spot.X);f.BindBenchStrike(spot);f.Release();Check(b.Begin(f)==0,"unowned boost accepted");
  f=Body(t);b.Layout(f);Check(b.Order(BenchPart.Ram)==EconomyPurchase.Bought&&b.Fit(BenchPart.Ram),"paid slot");
  // Early press, fresh real input in the window, focus loss and a completely
  // neutral fall, then the same window and an actual charge on the next run.
  f.Aim(spot.X);f.BindBenchStrike(spot);f.Release();var flow=new EconomyFlow(b);flow.Begin(f);
  Check(!f.ArmCharge()&&b.Order(BenchPart.Scanner)==EconomyPurchase.NotReady&&!b.Fit(BenchPart.Ram),"early or in-flight order accepted");
  double live=0,window=0;bool pressed=false;
  while(f.State==Fall.Phase.Falling){if(!pressed&&f.CanQueueBenchStrike){Check(f.ArmCharge()&&!f.ArmCharge(),"prearm re-fired");f.CancelBenchInput();pressed=true;}
    if(f.CanQueueBenchStrike||f.CanArm)window+=1d/60;f.Tick(1d/60);live+=1d/60;Check(live<400,"hang");}
  Check(pressed&&window>=1.2&&!f.SpentCampaignRaz&&f.StopFloor==first.rank&&flow.Finish(f)==EconomyFinish.Paid&&b.Profile.Receipt.Credited==0,"focus loss fabricated gain");
  var edge=Drop(f,b,spot.X+spot.HalfWidth-.001,true,15);Check(edge.armed==1&&f.SpentCampaignRaz&&edge.rank>first.rank,"inside usable width failed");
  var outside=Drop(f,b,spot.X+spot.HalfWidth+.01,true,144);Check(outside.armed==0&&!f.SpentCampaignRaz,"outside ring armed");
  // Real old ledger remains unable to settle this specialised strike.
  var bad=Body(t);bad.Aim(spot.X);bad.BindBenchStrike(spot);bad.Release();var old=new CampaignWallet(w);
  Check(old.Begin(bad)==0,"ordinary legacy account accepted a mounted strike");
  var other=Build(42);f=Body(other);b.Layout(f);Check(!b.Target.Enabled&&!b.RazInThisTower,"learnt gate leaked to reroll");
  Console.WriteLine($"Starter manual input window {window:F2}s; premature/held, disabled during flight, focus loss, edge, miss, old ledger and seed change verified.");
 }
 static void Main()
 {
  DiskAndModal();InputEdges();DifferentAims();
  int both=0,onlyOne=0,noFunds=0,scanJobs=0,ramJobs=0,found1=0,found2=0,scanScope=0,can1=0,can2=0,replay=0,more=0,flat=0,win=0;
  int centerGain=0,localGain=0,gUnder=0;var gainList=new List<int>();var first=new List<int>();var after=new List<int>(); var firstTimes=new List<double>();var spentTime=new List<double>();var fullLoop=new List<double>();
  uint seed=41;
  for(int n=0;n<128;n++)
  {
   var t=Build(seed);var w=new Funds();var p=new Parts();var f=Body(t);var b=new CampaignBench(new CampaignWallet(w),p);b.Layout(f);
   var pre=Drop(f,b,0);var survey=new CampaignSurvey();survey.Layout(t);survey.Learn(f);
   if(pre.rank<t.Campaign.Core&&!f.Events[f.Count-1].IsFixture&&t[pre.rank].Material==FloorMaterial.Braced)
   {
    bool got=false;
    for(int k=0;k<=24;k++)
    {
      double baseX=(k%2==0?1:-1)*((k+1)/2)*.10;
      bool Works(double x)=>t.PredictThrough(x,pre.rank+1)==pre.rank&&MassPickup.Forecast(t,x,pre.rank)>pre.rank;
      double lo=baseX-.09,hi=baseX+.09;
      if(Works(lo)&&Works(baseX)&&Works(hi))
      {if(k==0)centerGain++;int gain=MassPickup.Forecast(t,baseX,pre.rank)-pre.rank;gainList.Add(gain);if(gain<=50)gUnder++;got=true;break;}
    }
    if(got)localGain++;
   }
   first.Add(pre.paid);firstTimes.Add(pre.seconds);Check(b.BuyInsight()==EconomyPurchase.Bought,"real lamp purchase");
   bool scan=b.HasJob(BenchPart.Scanner),ram=b.HasJob(BenchPart.Ram);if(scan)scanJobs++;if(ram)ramJobs++;
   if(b.CanOrder(BenchPart.Scanner))can1++;if(b.CanOrder(BenchPart.Ram))can2++;
   if(b.CanOrder(BenchPart.Scanner)&&b.CanOrder(BenchPart.Ram)&&b.Profile.Balance<CampaignBench.ScannerCost+CampaignBench.RamCost)onlyOne++;
   if(b.Profile.Balance>=CampaignBench.ScannerCost+CampaignBench.RamCost&&scan&&ram)both++;if(!b.CanOrder(BenchPart.Scanner)&&!b.CanOrder(BenchPart.Ram))noFunds++;
   if(scan&&b.CanOrder(BenchPart.Scanner))
   {
    var old=w.Value;var signal=b.Signal;Check(b.Order(BenchPart.Scanner)==EconomyPurchase.Bought&&b.Fit(BenchPart.Scanner)&&w.Value.Same(old),"scanner buy changed V1");
    double x=0;for(int tries=0;tries<130&&signal.Direction(x)!=0;tries++)x+=signal.Direction(x)*.05;
    Check(signal.Direction(x)==0,"indicator does not lead to cabinet");
    var hit=Drop(f,b,x);int group=(signal.Rank-CampaignCredits.FirstBrace)/CampaignCredits.CabinetGroup;
    Check(hit.opened>signal.Rank&&(w.Value.Cabinets&(1UL<<group))!=0&&w.Value.Receipt.Fixtures>=1,"no new actual fixture");if(hit.rank<=pre.rank)flat++;found1++;
    Check(Drop(f,b,x).paid==0,"scanner repeat rewarded");replay++;
    if(n==0)Console.WriteLine($"Starter scanner: paid {CampaignBench.ScannerCost}, manual direction to X={x:F2} hit real furniture on floor {signal.Rank+1}, end {hit.rank+1}, +{hit.paid} Cr, repeat +0.");
   }
   if(ram&&pre.paid-8>=CampaignBench.RamCost)
   {
    var dup=new Funds{Value=new CampaignWalletState(0,0,0,0,false,default)};var c=Body(t);var sc=new Parts();var bank=new CampaignBench(new CampaignWallet(dup),sc);bank.Layout(c);
    Drop(c,bank,0);bank.BuyInsight();var spot=bank.Target;
    Check(bank.Order(BenchPart.Ram)==EconomyPurchase.Bought&&bank.Fit(BenchPart.Ram),"Ráz order");
    var unarmed=Drop(c,bank,spot.X);var a=Drop(c,bank,spot.X,true);Check(a.armed==1&&c.SpentCampaignRaz&&a.opened>unarmed.opened,"not a real blow");found2++;if(a.paid>0)more++;
    Check(Drop(c,bank,spot.X,true).paid==0,"charged replay payout");replay++;
    if(n==0)Console.WriteLine($"Starter ram: paid {CampaignBench.RamCost}; X={spot.X:F2}, no E {unarmed.rank+1}, deliberate E {a.rank+1}, +{a.paid} Cr, repeat +0.");
   }
   if(n==0)Console.WriteLine($"seed {seed}: initial +{pre.paid}, {pre.seconds:F1}s / floor {pre.rank+1}, after Průsvit {pre.paid-8}; scanner {scan}, charge {ram}");
   // The following branch is a fresh baseline with the actual lamp readout.
   var d=Body(t);var wb=new Funds();var bb=new CampaignBench(new CampaignWallet(wb),new Parts());bb.Layout(d);
   var one=Drop(d,bb,0);bb.BuyInsight();var history=new CampaignSurvey();history.Layout(t);history.Learn(d);d.Aim(0);
   double planned=Lamp(d,history,1);
   var two=Drop(d,bb,planned);spentTime.Add(one.seconds+two.seconds);after.Add(bb.Profile.Balance);
   if(bb.CanOrder(BenchPart.Scanner))scanScope++; if(t.Campaign.IsCoreTarget(two.rank))win++;
   double elapsed=one.seconds+two.seconds;
   if(bb.CanOrder(BenchPart.Scanner)&&(!bb.CanOrder(BenchPart.Ram)||n%2==0))
   {
    var sig=bb.Signal;bb.Order(BenchPart.Scanner);bb.Fit(BenchPart.Scanner);elapsed+=Drop(d,bb,sig.X).seconds;
   }
   else if(bb.CanOrder(BenchPart.Ram))
   {
    var mark=bb.Target;bb.Order(BenchPart.Ram);bb.Fit(BenchPart.Ram);elapsed+=Drop(d,bb,mark.X,true).seconds;
   }
   else elapsed+=Drop(d,bb,planned).seconds;
   fullLoop.Add(elapsed);
   seed=unchecked(seed*1664525u+1013904223u);
  }
  gainList.Sort(); Console.WriteLine($"Actual centred fail +30%: original aim works for {centerGain}/128, within 1.2m for {localGain}, of which {gUnder} gained <=50 slabs (median {(gainList.Count==0?0:gainList[gainList.Count/2])}).");
  first.Sort();after.Sort();firstTimes.Sort();spentTime.Sort();fullLoop.Sort();
  Check(found1>=25&&found2>=64&&more>=58&&onlyOne>=16&&replay==found1+found2&&win>=48,"insufficient branch evidence");
  Console.WriteLine($"3 real drops from cold through the chosen equipment or replay: median {fullLoop[64]:F1}s, upper quartile {fullLoop[96]:F1}s; includes travel and hit-stop, excludes reading/menu time.");
  Console.WriteLine($"128 fresh V1 campaigns: first payouts median {first[64]}, span {first[0]}..{first[127]}; post-lamp with revised drop median wallet {after[64]} and time {spentTime[64]:F1}s. After first: scan/ram opportunities {scanJobs}/{ramJobs}, affordable {can1}/{can2}, both but only one affordable {onlyOne}, can afford both {both}, neither {noFunds}. After second: {scanScope} affordable scanner. Checked real new cabinet {found1} ({flat} without improving depth), true harder floor {found2} ({more} net new payouts), nonfarming repeats {replay}, normal Core {win}.");
 }
}
namespace DropIt {internal sealed partial class CampaignArt{readonly struct Mount{public readonly string Name;public Mount(string n,float x=0,float y=0,float z=0){Name=n;}}}}

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using DropIt;

internal static partial class StrataAudit
{
    static (Funds w,Equipment p,Pieces beds) EarnPad(TowerStack t)
    {
        var w=new Funds();var p=new Equipment();var beds=new Pieces();var f=Body(t);
        var b=Ordinary(f,w,p,beds);var s=new CampaignSurvey();s.Layout(t);
        Check(!b.HasSlot&&!b.HasJob(BenchPart.Pad)&&!b.Fit(BenchPart.Pad),"pad unavailable without progress");
        Drop(f,b,s,t.CertifiedX,false,30,false);
        Check(b.BuyInsight()==EconomyPurchase.Bought&&b.HasJob(BenchPart.Pad),"purchase follows earned 12-deck history");
        var nav=new WorkshopDagFocus();var ctx=new WorkshopTreeContext(b.Profile,b.Available,false,false,WorkshopReached.None,false,false,b.Intent);
        int start=b.Profile.Balance;Check(nav.Inspect(CampaignBench.PadId)&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.BuyPad,"actual tree purchase intent");
        Check(b.Order(BenchPart.Pad)==EconomyPurchase.Bought&&b.Profile.Balance==start-CampaignBench.PadCost&&b.Equipped==BenchPart.None,"purchase is charged but not auto-fitted");
        Check(b.Order(BenchPart.Pad)==EconomyPurchase.Owned&&b.Profile.Balance==start-CampaignBench.PadCost&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.FitPad&&b.Fit(BenchPart.Pad),"manual fit");
        return(w,p,beds);
    }
    static (Fall f,CampaignBench b,CampaignSurvey s) PadBranch(TowerStack t,(Funds w,Equipment p,Pieces beds) save,bool fit=true)
    {
        var f=Body(t);var b=Ordinary(f,new Funds{Value=save.w.Value},new Equipment{Value=save.p.Value},new Pieces{Bits=save.beds.Bits});
        var s=new CampaignSurvey();s.Layout(t);Check(b.Available&&b.Has(BenchPart.Pad)&&b.Equipped==BenchPart.None&&(!fit||b.Fit(BenchPart.Pad)),"reload does not equip");return(f,b,s);
    }
    static int cueChecks;static double minReadWindow=double.PositiveInfinity;
    static int padChecks,padCharges,padSecond,padRepeat,padPlus,padMinus,padFlat,maxPlus,maxMinus,exactNoInput;
    static readonly HashSet<uint> plusSeeds=new(),minusSeeds=new();
    static Result PadTake((Fall f,CampaignBench b,CampaignSurvey s) d,double aim,int dir,int first=0,int limit=1,string path=null,int hz=30)
    {
        var f=d.f;var log=path!=null?new List<string>{"time\tx\ty\tspeedDown\trank\tarmed\tspends\tinArc\topened"}:null;
        var result=Drop(f,d.b,d.s,aim,false,hz,false,sample:z=>
        {
            if(log!=null)log.Add(FormattableString.Invariant($"{z.Time:R}\t{z.X:R}\t{z.Bottom:R}\t{z.Velocity:R}\t{z.SurveyRank}\t{z.PadArmedSide}\t{z.PadSpent}\t{(z.InPadArc?1:0)}\t{z.OpenedCount}"));
            if(z.State!=Fall.Phase.Falling||dir==0||z.PadSpent>=limit||first>z.PadSight)return;
            int side=z.PadSpent%2==0?dir:-dir;if(!z.CanPad(side))return;
            foreach(int k in new[]{-1,1})
            {
                var m=z.Stack[z.PadSight];double ground=z.PadTarget(k);
                var actual=!z.CanPad(k)?Fall.PadGround.Edge:m.AtSeam(ground)?Fall.PadGround.Seam:m.AtSupport(ground)?Fall.PadGround.Support:Fall.PadGround.Slab;
                Check(z.PadPreview(k)==actual,"HUD describes only the real local landing material");cueChecks++;
            }
            int n=z.Count,op=z.OpenedCount,sp=z.PadSpent;double x=z.X,y=z.Bottom,v=z.Velocity;
            Check(!d.b.UsePad(z,side,false)&&!d.b.UsePad(z,0,true)&&d.b.UsePad(z,side,true)&&!d.b.UsePad(z,-side,true),"focus, explicit choice and double press guard");
            Check(z.X==x&&z.Bottom==y&&z.Velocity==v&&z.Count==n&&z.OpenedCount==op&&z.PadSpent==sp&&z.PadArmedSide==side,"arming creates no movement/event/reward");
        });
        Check(!f.PadFitted||f.ProvesPad(),"unreproducible pad action");
        for(int j=0;j<f.PadSpent;j++)
        {
            var a=f.PadAt(j);minReadWindow=Math.Min(minReadWindow,a.Time-a.Selected);var deck=f.Stack[a.Rank];var contact=f.Events.Take(f.Count).Single(h=>h.Storey==a.Rank&&!h.IsFixture);
            Check(a.Selected<=a.Time&&a.Duration>0&&a.Up>0&&a.Run*a.Run+a.Up*a.Up<=a.Incoming*a.Incoming*Fall.PadEfficiency+1e-8,"no energy from nothing");
            Check(Math.Abs(f.Stack.SurfaceY(a.Rank,a.StartX)-a.Y)<1e-8&&Math.Abs(a.YAt(a.Duration)-a.Y)<1e-8&&Math.Abs(contact.Time-(a.Time+a.Duration))<1e-7&&Math.Abs(contact.X-a.EndX)<1e-8&&Math.Abs(contact.Speed-a.Up)<1e-7,"case must strike same intact slab after actual arc");
            Check(a.Apex+2*Fall.BodyHalfHeight<=f.Stack.BedY(a.Rank-1)-Fall.PadCeilingClearance+1e-7&&Math.Abs(a.StartX-a.EndX)<=Fall.PadPitch+1e-8&&a.StartX!=a.EndX&&contact.NominalResistance==deck.Resistance(a.EndX),"clear headroom and actual lane resistance");
            Check(a.Opened>=(j==0?2:f.PadAt(j-1).Opened+Fall.PadReload),"material recharge");padChecks++;if(j>0)padSecond++;
        }
        if(path!=null)
        {
            File.WriteAllLines(path,log);
            File.WriteAllLines(path+".hits",f.Events.Take(f.Count).Select(h=>FormattableString.Invariant($"{h.Storey}\t{h.Time:R}\t{h.X:R}\t{h.IsFixture}\t{h.Open}\t{h.Speed:R}\t{h.Resistance:R}")));
            File.WriteAllLines(path+".pad",Enumerable.Range(0,f.PadSpent).Select(i=>{var a=f.PadAt(i);return FormattableString.Invariant($"{a.Rank}\t{a.Dir}\t{a.Selected:R}\t{a.Time:R}\t{a.StartX:R}\t{a.EndX:R}\t{a.Y:R}\t{a.Incoming:R}\t{a.Up:R}\t{a.Duration:R}\t{a.Apex:R}\t{a.Run:R}");}));
            int n=f.PadSpent>0?f.PadAt(0).Rank:Math.Min(6,f.StopFloor);
            File.WriteAllLines(path+".floors",Enumerable.Range(Math.Max(0,n-2),Math.Min(f.Stack.FloorCount-1,n+2)-Math.Max(0,n-2)+1).Select(i=>{var m=f.Stack[i];return FormattableString.Invariant($"{i}\t{f.Stack.BedY(i):R}\t{m.Material}\t{m.WeakMask}\t{m.WeakShift:R}\t{m.Weak:R}\t{m.Strong:R}\t{m.Fixture}");}));
        }
        return result;
    }
    static void PadFileGuard(string folder)
    {
        string root=Path.Combine(folder,"parts-fixture-"+Guid.NewGuid().ToString("N"));
        string p=Path.Combine(root,CampaignWalletFile.Namespace,"fitted-parts-v1.txt");var af=new CampaignPartsFile(root);Check(af.Read(out int v)&&v==0,"empty tool stock");
        Check(af.Add(0,4)&&af.Read(out v)&&v==4,"legacy rotor");string old=File.ReadAllText(p);
        Check(!old.Contains('#')&&af.Add(4,4|32)&&af.Read(out v)&&v==36,"keep previously bought parts");
        string fresh=File.ReadAllText(p);Check(fresh.EndsWith("#24"),"canonical extended save");
        foreach(var bad in new[]{"#04","#ff","#40","#08","#2Z","#24junk","#a4"}){File.WriteAllText(p,fresh[..^3]+bad);Check(!af.Read(out _),"rejected malformed "+bad);}
        File.WriteAllText(p,old);Check(af.Read(out v)&&v==4,"old save unchanged/readable");Directory.Delete(root,true);
    }
    // From empty K save through the actual Core: copy the first hand-aimed
    // roof line which already opened twelve decks (no certified oracle).
    // Both arms buy/equip the same tool. One declines and one reads the
    // left/right material on the first marked plate, then both carry on.
    static (double minutes,int runs,int offers,int used) FinishPad(TowerStack t,bool press)
    {
        var f=Body(t);var b=Ordinary(f,new Funds(),new Equipment(),new Pieces());var s=new CampaignSurvey();s.Layout(t);
        var tried=new List<double>();int pick=0,offers=0,used=0;double remembered=0,seconds=0;
        for(int i=0;i<65;i++)
        {
            bool decision=b.Equipped==BenchPart.Pad&&offers==0;
            if(b.GarageReady&&f.LaunchRank==0&&!decision)Check(b.ChangeStation(),"ordinary garage");
            double x;
            if(decision)x=remembered;else if(b.SawFormation)x=Follow(b,f,f.AimX,true);else if(i==0)x=0;
            else if(i==1&&b.Has(BenchPart.Scanner)&&b.Signal.Found)x=b.Signal.X;
            else if(f.LaunchRank!=0)
            {int lane=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(pick++%3);x=t[f.LaunchRank].WeakX(lane);}
            else x=LensAim(f,s,tried);
            tried.Add(x);bool chose=false;
            var res=Drop(f,b,s,x,sample:z=>{
                if(!decision||chose||z.PadSight<0)return;
                int Score(int d)=>z.PadPreview(d) switch {Fall.PadGround.Seam=>3,Fall.PadGround.Slab=>2,Fall.PadGround.Support=>1,_=>0};
                int left=Score(-1),right=Score(1);
                if(left==0&&right==0)return;int dir=left>right?-1:right>left?1:z.X>0?-1:1;
                if(press)Check(b.UsePad(z,dir,true),"normal game input lost");offers++;chose=true;
            });
            seconds+=res.Seconds;used+=f.PadSpent;
            if(f.LaunchRank==0&&f.OpenedCount>=12)remembered=x;
            if(res.Won)
            {
                int before=b.Profile.Balance;var same=Drop(f,b,s,x,active:false);
                Check(same.Won&&same.Credits==0&&before==b.Profile.Balance&&b.Has(BenchPart.Pad)&&offers==1&&used==(press?1:0),"unearned/unfinished full K");return(seconds/60,i+1,offers,used);
            }
            if(chose)Check(b.Fit(BenchPart.Pad)&&b.Equipped==BenchPart.None,"manual stow after sample");
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"ordinary insight");
            if(b.CanOrder(BenchPart.Pad))Check(b.Order(BenchPart.Pad)==EconomyPurchase.Bought&&b.Fit(BenchPart.Pad),"ordinary K honest pad order");
            else if(b.CanOrder(BenchPart.Scanner))b.Order(BenchPart.Scanner);else if(b.CanOrder(BenchPart.Ram))b.Order(BenchPart.Ram);
        }
        throw new Exception("pad campaign stalled: "+t.Seed);
    }
    static void PadPacing(string[] args)
    {
        int count=args.Length>1?int.Parse(args[1]):64;string dest=args.Length>2?args[2]:null;var a=new List<double>();var b=new List<double>();
        var rows=new List<string>{"seed\tdeclineMinutes\tuseMinutes\tdeclineDrops\tuseDrops"};uint seed=41;int faster=0,slower=0;
        for(int i=0;i<count;i++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var tower=Tower(seed);var u=FinishPad(tower,false);var v=FinishPad(tower,true);
            a.Add(u.minutes);b.Add(v.minutes);if(v.minutes<u.minutes-.0001)faster++;if(v.minutes>u.minutes+.0001)slower++;
            rows.Add(FormattableString.Invariant($"{seed}\t{u.minutes:R}\t{v.minutes:R}\t{u.runs}\t{v.runs}"));
        }
        if(dest!=null)File.WriteAllLines(dest,rows);a.Sort();b.Sort();
        Console.WriteLine(FormattableString.Invariant($"PAD PACE: {count} paired complete K campaigns from empty save to physical Core; {count} manual uses vs decline, {2*count} Core repeats +0 Cr. Median {a[count/2]:F2} vs {b[count/2]:F2} simulated minutes; {faster}/{slower} faster/slower. No human Player timings."));
    }
    static void PadAudit(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;int count=args.Length>1?int.Parse(args[1]):128;
        string folder=args.Length>2?args[2]:Path.Combine(Path.GetTempPath(),"dropit-pad-audit");Directory.CreateDirectory(folder);
        PadFileGuard(folder);var rows=new List<string>{"seed\taim\tfirstRank\tdirection\tbaseStop\tpadStop\tpadUses\tbaseCredit\tpadCredit"};
        var choices=new List<string>{"class\tseed\taim\tdir\tfirst\tbaseStop\tpadStop"};uint seed=41;bool gotPlus=false,gotMinus=false;
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var save=EarnPad(t);
            if(k==0){
                var g=PadBranch(t,save);g.f.Aim(t.CertifiedX);g.b.BindLayers(g.f);Check(g.f.BindPad(true)&&g.f.Release()&&!g.f.CanPad(1)&&!g.f.ArmPad(0),"gate before charge");
                var standard=new CampaignWallet(save.w);Check(standard.Begin(g.f)==0&&standard.BeginForStrata(g.f,g.b.Layers,false)==0,"stock lease refuses fitted pad");
                var other=Ordinary(Body(t),save.w,new Equipment(),new Pieces{Bits=save.beds.Bits});other.Layout(g.f);Check(other.Begin(g.f)==0,"unowned fit invalid");
            }
            double[] aims={0,-1.2,1.2,-2.4,2.4,t.CertifiedX};
            foreach(var aim in aims.Distinct())
            {
                var off=PadBranch(t,save,false);var offResult=PadTake(off,aim,0);
                var idle=PadBranch(t,save);var baseline=PadTake(idle,aim,0);
                Check(baseline.Rank==offResult.Rank&&idle.f.Time==off.f.Time&&idle.f.Count==off.f.Count&&offResult.Credits==baseline.Credits&&idle.f.OpenedCount==off.f.OpenedCount,"no-input parity");exactNoInput++;
                foreach(int dir in new[]{-1,1})
                {
                    var p=PadBranch(t,save);var active=PadTake(p,aim,dir);int diff=active.Rank-baseline.Rank;
                    if(p.f.PadSpent==0){Check(active.Rank==baseline.Rank&&active.Credits==baseline.Credits,"unspent cannot change depth/economy");continue;}
                    padCharges++;if(diff>0){padPlus++;maxPlus=Math.Max(maxPlus,diff);plusSeeds.Add(seed);}else if(diff<0){padMinus++;maxMinus=Math.Max(maxMinus,-diff);minusSeeds.Add(seed);}else padFlat++;
                    rows.Add(FormattableString.Invariant($"{seed}\t{aim:R}\t0\t{dir}\t{baseline.Rank}\t{active.Rank}\t{p.f.PadSpent}\t{baseline.Credits}\t{active.Credits}"));
                    if(diff>=5&&!gotPlus||diff<=-5&&!gotMinus)
                    {
                        string c=diff>0?"gain":"loss";if(diff>0)gotPlus=true;else gotMinus=true;
                        choices.Add(FormattableString.Invariant($"{c}\t{seed}\t{aim:R}\t{dir}\t0\t{baseline.Rank}\t{active.Rank}"));
                        PadTake(PadBranch(t,save),aim,0,0,1,Path.Combine(folder,c+"-straight.tsv"),60);
                        PadTake(PadBranch(t,save),aim,dir,0,1,Path.Combine(folder,c+"-spring.tsv"),60);
                        var h=PadBranch(t,save);var test=PadTake(h,aim,dir,0,1,null,144);
                        Check(test.Rank==active.Rank&&h.f.PadSpent==p.f.PadSpent&&h.f.PadAt(0).Y==p.f.PadAt(0).Y&&h.f.PadAt(0).EndX==p.f.PadAt(0).EndX,"same action at 30/60/144Hz");
                        var old=p.f.Events[0];var next=p.f.Events[1];p.f.Events[0]=next;Check(!p.f.ProvesPad(),"reject corrupted trace");p.f.Events[0]=old;
                    }
                    if(active.New==0&&padRepeat<2*(k+1))
                    {var twice=PadTake(p,aim,dir);Check(twice.Credits==0&&twice.Rank==active.Rank&&twice.New==0,"identical trained repeat minted money");padRepeat++;}
                }
            }
            var two=PadBranch(t,save);PadTake(two,t.CertifiedX,k%2==0?-1:1,0,2);
        }
        File.WriteAllLines(Path.Combine(folder,"paired.tsv"),rows);File.WriteAllLines(Path.Combine(folder,"examples.tsv"),choices);
        Console.WriteLine($"PAD: {count} normal K saves; {exactNoInput} fitted-idle vs stock exact outcomes; {padCharges} one-use pairs: {padPlus} deeper (up to +{maxPlus}, {plusSeeds.Count} distinct seeds), {padMinus} shallower (up to -{maxMinus}, {minusSeeds.Count} seeds), {padFlat} equal; {padChecks} verified same-deck arcs; {padSecond} two-use recharges; {padRepeat} identical repeat receipts +0 Cr. {cueChecks} material readouts matched; minimum measured lead {minReadWindow:F3}s.");
        if(count>=16)Check(gotPlus&&gotMinus&&padSecond>0&&plusSeeds.Count>=4&&minusSeeds.Count>=4&&padRepeat>=count,"insufficient play evidence");
    }
}

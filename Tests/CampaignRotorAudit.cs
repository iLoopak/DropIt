using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static partial class StrataAudit
{
    static int moves,combos,ceilings,steerWin,steerLoss,changedContacts,sweptFixtures;
    static int maxReach,seedWins,seedLosses,coreWins,activeWins,repeats,checkedExamples,timedPairs,trialPairs;
    static readonly HashSet<int> cooldowns=new();
    static (Funds w,Equipment p,Pieces beds) StartRotor(TowerStack tower)
    {
        var w=new Funds();var p=new Equipment();var beds=new Pieces();var f=Body(tower);
        var b=Ordinary(f,w,p,beds);var survey=new CampaignSurvey();survey.Layout(tower);
        Check(!b.HasSlot&&!b.CanOrder(BenchPart.Rotor)&&!b.Fit(BenchPart.Rotor),"unearned rotor");
        Drop(f,b,survey,tower.CertifiedX,quick:false,active:false);
        Check(b.BuyInsight()==EconomyPurchase.Bought&&b.HasJob(BenchPart.Rotor)&&b.CanOrder(BenchPart.Rotor),"honest rotor funding");
        int before=b.Profile.Balance;
        var nav=new WorkshopDagFocus();
        var ctx=new WorkshopTreeContext(b.Profile,b.Available,false,false,WorkshopReached.None,false,false,b.Intent);
        Check(nav.Inspect(CampaignBench.RotorId)&&nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.BuyRotor,"missing tree purchase");
        Check(b.Order(BenchPart.Rotor)==EconomyPurchase.Bought&&b.Profile.Balance==before-CampaignBench.RotorCost&&b.Equipped==BenchPart.None,"charge on explicit purchase, no auto-fit");
        Check(b.Order(BenchPart.Rotor)==EconomyPurchase.Owned&&b.Profile.Balance==before-CampaignBench.RotorCost,"repeat debit");
        Check(nav.Input(WorkshopCommand.Confirm,-1,false,false,ctx)==WorkshopIntent.FitRotor&&b.Fit(BenchPart.Rotor),"manual fit");
        return (w,p,beds);
    }

    // Exactly the state an independently reopened window would see. There are
    // no fabricated balances: each starting receipt was physically earned.
    static (Fall f,CampaignBench b,CampaignSurvey s) ForkFunds(TowerStack t,(Funds w,Equipment p,Pieces beds) prior)
    {
        var f=Body(t);var b=Ordinary(f,new Funds{Value=prior.w.Value},new Equipment{Value=prior.p.Value},new Pieces{Bits=prior.beds.Bits});
        Check(b.Available&&b.Has(BenchPart.Rotor)&&b.Equipped==BenchPart.None&&b.Fit(BenchPart.Rotor),"reload purchased tool");
        var s=new CampaignSurvey();s.Layout(t);return (f,b,s);
    }
    static void CheckFire(Fall f,CampaignBench bank,int dir)
    {
        Check(f.CanRotor(dir),"impossible stroke");
        int count=f.Count,opened=f.OpenedCount,previous=f.RotorSpent;
        double x=f.X,v=f.Velocity,y=f.Bottom,t=f.Time;
        bool shortCharge=f.RotorComboHit;
        int edge=CampaignBench.RotorEdge(dir<0,dir>0);
        Check(edge==dir&&!bank.UseRotor(f,edge,false)&&!bank.UseRotor(f,CampaignBench.RotorEdge(true,true),true)&&
            bank.UseRotor(f,edge,true)&&!bank.UseRotor(f,-dir,true)&&f.RotorSpent==previous+1,"focus, double/held or key edge");
        Check(x==f.X&&v==f.Velocity&&y==f.Bottom&&t==f.Time&&count==f.Count&&opened==f.OpenedCount,"command teleported/invented contact");
        moves++;if(previous>0){if(shortCharge)combos++;else ceilings++;}
    }
    static (Result shot,List<(int dir,double time,int rank)> keys) Take(
        (Fall f,CampaignBench b,CampaignSurvey s) a,double aim,int first,int dir,int variant,int hz=60,string path=null,int limit=Fall.RotorMax)
    {
        var f=a.f;var keys=new List<(int,double,int)>();int before=0;var frames=new List<string>();
        var shot=Drop(f,a.b,a.s,aim,false,hz,false,sample:z=>
        {
            if(path!=null&&z.Time<12)frames.Add(FormattableString.Invariant($"{z.Time:F6}\t{z.X:F6}\t{z.Bottom:F6}\t{z.Velocity:F6}\t{z.SurveyRank}\t{z.RotorSpent}"));
            if(z.State!=Fall.Phase.Falling||dir==0)return;
            if(z.RotorSpent>=Fall.RotorMax){Check(!z.CanRotor(-1)&&!z.CanRotor(1),"ignores max");return;}
            if(z.RotorSpent>=limit)return;
            int now=z.SurveyRank;
            int d=z.RotorSpent==0?dir:z.RotorSpent%2==1?-dir:dir;
            if(z.RotorSpent==0?(now<first||variant!=0&&z.Bottom-z.Stack.BedY(now)>variant*.65):z.RotorNeed>0)return;
            if(!z.CanRotor(d))return;
            if(z.RotorSpent>0)
            {
                int gap=z.OpenedCount-before;cooldowns.Add(gap);
                Check(gap>=(z.RotorComboHit?Fall.RotorCombo:Fall.RotorPlain),"recharge without real work");
            }
            before=z.OpenedCount;keys.Add((d,z.Time,now));CheckFire(z,a.b,d);
            Check(!a.b.Fit(BenchPart.Rotor)&&!a.b.CanOrder(BenchPart.Scanner),"changed stock in flight");
        });
        if(path!=null)
        {
            File.WriteAllLines(path,frames);
            File.WriteAllLines(path+".hits",f.Events.Take(f.Count).Select(h=>FormattableString.Invariant(
                $"{h.Storey}\t{h.Time:R}\t{h.X:R}\t{h.IsFixture}\t{h.Open}\t{h.Energy:R}\t{h.Resistance:R}")));
            File.WriteAllLines(path+".floors",Enumerable.Range(0,8).Select(i=>{
                var room=f.Stack[i];return FormattableString.Invariant(
                    $"{i}\t{f.Stack.BedY(i):R}\t{room.Material}\t{room.WeakMask}\t{room.WeakShift:R}\t{room.Fixture}\t{room.FixtureX:R}\t{room.FixtureReach:R}");}));
        }
        Check(f.RotorFitted&&f.ProvesRotor()&&f.RotorSpent==keys.Count,"genuine run did not reproduce");
        for(int i=0;i<f.Count;i++)if(f.Events[i].IsFixture&&f.Events[i].StrataBit==0)
        {
            var h=f.Events[i];Check(f.Stack[h.Storey].TouchesFixture(h.X),"miss reported as a physical hit");
            if(keys.Any(k=>h.Time>k.Item2&&h.Time<k.Item2+Fall.SideDuration))sweptFixtures++;
        }
        maxReach=Math.Max(maxReach,shot.Rank);return (shot,keys);
    }

    static void RotorGuards(TowerStack t,(Funds w,Equipment p,Pieces beds) prior)
    {
        var a=ForkFunds(t,prior);
        var f=a.f;f.Aim(t.CertifiedX);a.b.BindLayers(f);Check(f.BindRotor(true)&&f.Release(),"guard release");
        var legacy=new CampaignWallet(prior.w);
        Check(legacy.Begin(f)==0&&legacy.BeginForStrata(f,a.b.Layers,false)==0,"legacy lease accepted the part");
        var naked=Ordinary(Body(t),prior.w,new Equipment(),new Pieces{Bits=prior.beds.Bits});naked.Layout(f);
        Check(naked.Begin(f)==0,"unowned part got a lease");
        Check(!f.CanRotor(-1)&&!f.FireRotor(1)&&!f.FireRotor(0),"input before two openings");
        var d=ForkFunds(t,prior);d.f.Aim(3);d.b.BindLayers(d.f);d.f.BindRotor(true);d.f.Release();
        while(d.f.State==Fall.Phase.Falling&&d.f.OpenedCount<2)d.f.Tick(.01);
        Check(!d.f.CanRotor(1),"right wall spent token");
        var dev=new Fall();dev.SetStack(t,true);Check(!dev.BindRotor(true),"developer mass fitted part");
        var paid=ForkFunds(t,prior);var sh=Take(paid,t.CertifiedX,2,1,0);
        Check(sh.keys.Count>0,"positive guard");
        var value=paid.f.Events[0];paid.f.Events[0]=new Fall.Impact(value.Floor,value.X+.16,value.Time,value.Speed,value.NominalResistance,false,value.Storey);
        Check(!paid.f.ProvesRotor(),"altered event accepted");paid.f.Events[0]=value;
        Check(paid.f.ProvesRotor(),"restored evidence failed");
        int old=paid.b.Profile.Balance;var replay=Take(paid,t.CertifiedX,2,1,0);
        Check(replay.shot.Credits==0&&paid.b.Profile.Balance==old&&
            sh.keys.SequenceEqual(replay.keys)&&sh.shot.Rank==replay.shot.Rank,"same curved route paid twice");repeats++;
        string temp=Path.Combine(Path.GetTempPath(),"dropit-rotor-"+Guid.NewGuid().ToString("N"));
        try
        {
            var disk=new CampaignPartsFile(temp);Check(disk.Read(out int none)&&none==0&&disk.Add(0,1)&&disk.Add(1,3),"old part flags");
            Check(disk.Read(out int oldMask)&&oldMask==3&&disk.Add(3,7)&&!disk.Add(3,7),"upgrade old v1 inventory once");
            Check(new CampaignPartsFile(temp).Read(out int all)&&all==7&&!disk.Add(7,3)&&!disk.Add(1,7),"no lost purchase or compound debit");
        }
        finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    // Fork a genuinely earned saved state at a real, still locked formation.
    // Resume from the physical garage. Start one lane from its marked pin,
    // move into its line in flight, then hit E for the real latch.
    static void CheckTimedJoin(TowerStack t,(Funds w,Equipment p,Pieces beds) prior,StrataMap.Gate gate,int pin)
    {
        double target=gate.Aim(pin);
        foreach(int direction in new[]{-1,1})
        {
            double enter=target-direction*Fall.RotorLane;
            if(Math.Abs(enter)>Fall.AimLimit)continue;
            var a=ForkFunds(t,prior);
            Drop(a.f,a.b,a.s,t.CertifiedX,true,30,false);
            if(!a.b.GarageReady||!a.b.ChangeStation()||!t[a.f.LaunchRank].AtSeam(enter)||
               !gate.RequiresPulse(a.b.Layers.Initial,pin)||(gate.Remaining(a.b.Layers.Initial)&(1<<pin))==0)continue;
            int bit=1<<(3*gate.Id+pin);trialPairs++;
            var hit=Drop(a.f,a.b,a.s,enter,false,60,true,sample:z=>
            {
                if(z.RotorSpent==0&&z.CanRotor(direction)){CheckFire(z,a.b,direction);}
            });
            bool proved=a.f.Events.Take(a.f.Count).Any(h=>h.IsFixture&&h.Open&&h.StrataBit==bit&&a.f.ProvesPulse(bit,h.Time));
            if(proved&&a.f.RotorSpent==1&&(hit.New&bit)!=0&&a.f.ProvesRotor()){timedPairs++;return;}
        }
    }

    // Human-available policy: move only if one currently displayed button
    // points at a real seam and the present line would hit solid material.
    // A formation with already learned pins is followed without interference.
    static double CampaignWithRotor(TowerStack t,bool garage,bool steer)
    {
        var f=Body(t);var w=new Funds();var equipment=new Equipment();var beds=new Pieces();var b=Ordinary(f,w,equipment,beds);
        var s=new CampaignSurvey();s.Layout(t);
        var tried=new List<double>();var examined=new HashSet<(int,int)>();int pick=0,commands=0;double seconds=0;
        for(int i=0;i<60;i++)
        {
            if(garage&&b.GarageReady&&f.LaunchRank==0)Check(b.ChangeStation(),"garage");
            bool known=b.SawFormation;
            if(steer&&known&&timedPairs<10&&b.RotorInThisTower&&b.GarageReady)
            {
                var g=b.SeenFormation;int bits=b.Layers.Initial;
                for(int pin=0;pin<3;pin++)
                    if((g.Remaining(bits)&(1<<pin))!=0&&g.RequiresPulse(bits,pin)&&examined.Add((g.Id,pin)))
                        CheckTimedJoin(t,(w,equipment,beds),g,pin);
            }
            double x;
            if(known)x=Follow(b,f,f.AimX,true);
            else if(i==0)x=0;
            else if(i==1&&b.Has(BenchPart.Scanner)&&b.Signal.Found)x=b.Signal.X;
            else if(f.LaunchRank!=0)
            {
                int lane=Enumerable.Range(0,5).Where(t[f.LaunchRank].HasWeakLane).OrderBy(l=>Math.Abs(TowerStack.LaneX(l))).ElementAt(pick++%3);
                x=t[f.LaunchRank].WeakX(lane);
            }
            else x=LensAim(f,s,tried);
            tried.Add(x);
            var hit=Drop(f,b,s,x,sample:z=>
            {
                if(!steer||known||!z.RotorFitted||z.State!=Fall.Phase.Falling)return;
                var room=t[z.SurveyRank];
                if(room.Material!=FloorMaterial.Braced||room.AtSeam(z.X))return;
                foreach(int dir in new[]{-1,1})if(z.RotorPreview(dir)==Fall.RotorSight.Seam)
                {CheckFire(z,b,dir);commands++;s.Cancel();break;}
            });seconds+=hit.Seconds;
            if(hit.Won)
            {
                int funds=b.Profile.Balance;var again=Drop(f,b,s,x,active:false);
                Check(again.Won&&again.Credits==0&&funds==b.Profile.Balance,"defeated Core paid again");
                if(steer){coreWins++;if(commands!=0)activeWins++;}repeats++;return seconds/60;
            }
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"prerequisite");
            if(b.CanOrder(BenchPart.Rotor)){Check(b.Order(BenchPart.Rotor)==EconomyPurchase.Bought&&b.Fit(BenchPart.Rotor),"campaign fit");}
            else if(b.CanOrder(BenchPart.Scanner)){Check(b.Order(BenchPart.Scanner)==EconomyPurchase.Bought,"scanner order");}
            else if(b.CanOrder(BenchPart.Ram)){Check(b.Order(BenchPart.Ram)==EconomyPurchase.Bought,"coupler order");}
        }
        throw new Exception("campaign stalled on "+t.Seed);
    }
    static void RotorAudit(string[] args)
    {
        int n=args.Length>1?int.Parse(args[1]):64;string outDir=args.Length>2?args[2]:null;
        if(outDir!=null)Directory.CreateDirectory(outDir);
        uint seed=41;var times=new List<double>();var neutral=new List<double>();int rescue=0,loss=0;
        for(int i=0;i<n;i++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var p=StartRotor(t);if(i==0)RotorGuards(t,p);
            bool better=false,worse=false;
            foreach(double x in new[]{-1.2,0,1.2})foreach(int first in new[]{2,5,11})foreach(int d in new[]{-1,1})
            {
                int hz=new[]{15,30,60,144}[(i+first)%4];int late=(i+first)%4;
                var before=ForkFunds(t,p);var old=Take(before,x,first,0,late,hz);
                var after=ForkFunds(t,p);var next=Take(after,x,first,d,late,hz);
                if(next.keys.Count==0)continue;
                if(old.shot.Rank!=next.shot.Rank||old.shot.New!=next.shot.New||old.shot.Credits!=next.shot.Credits)changedContacts++;
                if(old.shot.Rank<next.shot.Rank){steerWin++;better=true;rescue=Math.Max(rescue,next.shot.Rank-old.shot.Rank);}
                if(old.shot.Rank>next.shot.Rank){steerLoss++;worse=true;loss=Math.Max(loss,old.shot.Rank-next.shot.Rank);}
                int example=next.shot.Rank>old.shot.Rank?1:next.shot.Rank<old.shot.Rank?2:0;
                if(example!=0&&outDir!=null&&(checkedExamples&example)==0)
                {
                    string tag=example==1?"rescue":"risk";
                    var single=Take(ForkFunds(t,p),x,first,d,late,hz,limit:1);
                    int count=(single.shot.Rank-old.shot.Rank)*(double)(next.shot.Rank-old.shot.Rank)>0?1:Fall.RotorMax;
                    var a=Take(ForkFunds(t,p),x,first,0,late,hz,Path.Combine(outDir,tag+"-before.tsv"));
                    var z=Take(ForkFunds(t,p),x,first,d,late,hz,Path.Combine(outDir,tag+"-after.tsv"),limit:count);
                    Console.WriteLine(FormattableString.Invariant($"{tag}: seed {seed}, X={x}, action={d}, first={first}, {hz}Hz, stops {a.shot.Rank+1} vs {z.shot.Rank+1}, input {z.keys[0].time:F3}s, {z.keys.Count} moves"));
                    checkedExamples|=example;
                }
                // Settling a duplicate may commit a fresh empty receipt, not more funds.
                if(next.shot.New==0&&first==2)
                {
                    int money=after.b.Profile.Balance;var again=Take(after,x,first,d,late,hz);
                    Check(again.shot.Credits==0&&again.shot.Rank==next.shot.Rank&&again.keys.SequenceEqual(next.keys)&&after.b.Profile.Balance==money,"repeated curved fall paid");repeats++;
                }
            }
            if(better)seedWins++;if(worse)seedLosses++;
            times.Add(CampaignWithRotor(t,true,true));neutral.Add(CampaignWithRotor(t,true,false));
        }
        neutral.Sort();Console.WriteLine(FormattableString.Invariant($"Same shop/garage decisions, no steering used: {neutral[(n-1)/2]:F2} minutes median. Timed latches genuinely opened with a curved + E route: {timedPairs}/{trialPairs} tested reachable approaches."));
        times.Sort();Console.WriteLine(FormattableString.Invariant($"ROTOR: {n} real K towers, {moves} accepted impulses, {ceilings} slab refills, {combos} furniture refills, {sweptFixtures} physical furnishing contacts DURING motion. {changedContacts} routes changed their stop/piece/receipt; {steerWin} deeper ({seedWins} seeds, max +{rescue} floors), {steerLoss} shallower ({seedLosses} seeds, max -{loss}). {repeats} zero-paid retries, {coreWins}/{n} ordinary full 382-floor campaigns completed ({activeWins} using a shot), Q1/median/Q3 {times[(n-1)/4]:F2}/{times[(n-1)/2]:F2}/{times[(n-1)*3/4]:F2} minutes. Shortest refill {cooldowns.Min()} slabs."));
        Check(seedWins>=n*.5&&seedLosses>=n*.5&&combos>0&&ceilings>0&&sweptFixtures>0&&coreWins==n&&activeWins>0&&(n<16||timedPairs>0),"insufficient physical alternatives");
    }
}

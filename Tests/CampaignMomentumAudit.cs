using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DropIt;

internal static partial class StrataAudit
{
    enum MomentumCommand { None, Perfect, Weak, Expired, TrimLeft, TrimRight }
    readonly struct MomentumResult
    {
        public readonly Result Drop;
        public readonly Fall Body;
        public readonly CampaignWalletState Old,New;
        public readonly int RoofIndex;
        public MomentumResult(Result drop,Fall body,CampaignWalletState old,CampaignWalletState newer,int roof)
        {Drop=drop;Body=body;Old=old;New=newer;RoofIndex=roof;}
        public Fall.Impact Roof=>Body.Events[RoofIndex];
    }
    // Use real K purchase, bind, release, ledger, fixed-step solver, and
    // focused controls. The matched-clock branch splits wall budgets at the
    // real solver boundary, so the accepted command tick can be paired
    // across different render rates and 183ms stalls without forging input.
    static MomentumResult MomentumDrop((Fall f,CampaignBench b,CampaignSurvey s,Funds w) a,double x,int dir,MomentumCommand command,int hz,bool matched=false,bool stalls=false)
    {
        var f=a.f;var c=a.b.OutsideCourse;var old=a.w.Value;bool launch=false,action=false,denied=false;
        void Input(Fall z)
        {
            if(z.State!=Fall.Phase.Falling)return;
            if(!launch&&z.CanExcursion(dir))
            {
                var t=z.Time;var y=z.Bottom;var lane=z.WorldX;var speed=z.Velocity;int hits=z.Count;
                Check(!z.CanExcursionMomentum&&!a.b.UseExcursionMomentum(z,true),"momentum without actual flight");
                Check(!a.b.UseExcursion(z,dir,false)&&a.b.UseExcursion(z,dir,true)&&z.InExcursion,"focused departure");
                Check(z.Time==t&&z.Bottom==y&&z.WorldX==lane&&z.Velocity==speed&&z.Count==hits,"departure altered body");
                launch=true;return;
            }
            if(!launch||!z.InExcursion||action)return;
            var v=z.OutsideFlight;double age=z.Time-v.Start;
            if(age<v.MomentumWindowStart)
            {
                Check(!z.CanExcursionMomentum,"early lock availability");
                if(!denied){Check(!a.b.UseExcursionMomentum(z,true)&&!v.MomentumLocked,"early lock consumed stock");denied=true;}
            }
            if(command==MomentumCommand.None)return;
            if(command is MomentumCommand.TrimLeft or MomentumCommand.TrimRight)
            {
                int d=command==MomentumCommand.TrimLeft?-1:1;
                if(z.CanExcursion(d))
                {
                    Check(a.b.UseExcursion(z,d,true),"east trim rejected");
                    Check(!z.CanExcursionMomentum&&!a.b.UseExcursionMomentum(z,true)&&!v.MomentumLocked,"trim and momentum combined");action=true;
                }
                return;
            }
            double goal=command==MomentumCommand.Perfect?(v.MomentumPerfectStart+v.MomentumPerfectEnd)/2-.035:
                command==MomentumCommand.Weak?v.MomentumWindowStart:v.MomentumWindowEnd+.06;
            if(age<goal)return;
            if(command==MomentumCommand.Expired)
            {
                Check(!z.CanExcursionMomentum&&!a.b.UseExcursionMomentum(z,true)&&!v.MomentumLocked,"late lock consumed");action=true;return;
            }
            if(!z.CanExcursionMomentum)return;
            var t0=z.Time;var y0=z.Bottom;var x0=z.WorldX;var speed0=z.Velocity;int count=z.Count;
            Check(!a.b.UseExcursionMomentum(z,false)&&!v.MomentumLocked,"unfocused momentum accepted");
            if(f.Stack.Seed==41&&command==MomentumCommand.Perfect&&!matched)
            {
                var foreign=Body(f.Stack);var unowned=Ordinary(foreign,new Funds{Value=old},new Equipment(),new Pieces{Bits=a.b.Layers?.Initial??-1});
                foreign.Aim(x);unowned.BindLayers(foreign);Check(foreign.Release()&&unowned.Begin(foreign)!=0,"real unowned ordinary lease");
                Check(!unowned.UseExcursionMomentum(z,true)&&!unowned.UseExcursionMomentum(foreign,true)&&!a.b.UseExcursionMomentum(foreign,true),"unowned/foreign body command accepted");
            }
            Check(a.b.UseExcursionMomentum(z,true)&&v.MomentumLocked&&v.MomentumAt==age,"live momentum not recorded");
            Check(z.Time==t0&&z.Bottom==y0&&z.WorldX==x0&&z.Velocity==speed0&&z.Count==count,"lock changed flying trajectory");
            Check(!z.CanExcursionMomentum&&!a.b.UseExcursionMomentum(z,true)&&!z.TryExcursionMomentum(),"repeated charge");
            Check(!z.CanExcursion(1)&&!z.CanExcursion(-1),"trim after committed lock");
            action=true;
        }
        Result result;
        if(!matched){result=Drop(f,a.b,a.s,x,false,hz,false,sample:Input);}
        else
        {
            f.Aim(x);Check(f.BindExcursion(a.b.OutsideCourse)&&a.b.BindLayers(f)&&f.Release(),"matched release");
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
        Check(launch&&f.ProvesExcursion(),"momentum full solver witness");
        if(command!=MomentumCommand.None)Check(action,"command never reached actual timing window "+command+" seed "+f.Stack.Seed);
        var flight=f.OutsideFlight;Check(flight.Direction==dir&&f.ExcursionGap==flight.Rank-c.Door&&old.DeepestOpen>=flight.Rank,"unearned gap");
        int roof=Array.FindIndex(f.Events,0,f.Count,h=>h.Storey==flight.Rank);
        Check(roof>=0,"receiving contact missing");var hit=f.Events[roof];var end=flight.At(flight.Duration);
        bool used=command is MomentumCommand.Perfect or MomentumCommand.Weak;
        Check(flight.MomentumLocked==used&&flight.ValidMomentumWitness,"bad lock stock");
        Check(!hit.IsFixture&&!hit.Boosted&&!hit.Bypassed&&hit.X==flight.LocalArrival&&Math.Abs(hit.Time-(flight.Start+flight.Duration))<1e-8,"fake roof witness");
        Check(Math.Abs(end.Y-flight.EndY)<1e-8&&Math.Abs(end.X-(flight.LocalArrival+flight.Offset))<1e-8,"flight snapped world path");
        double q=flight.MomentumQuality,need=flight.MomentumImpactSpeed;
        Check((q>.55||flight.MomentumReserveEnergy==0)&&q>=0&&q<=1&&Math.Abs(hit.Speed-need)<1e-8&&hit.Speed<=16&&hit.Speed>=end.VY,"impact speed cap or mismatch");
        if(!used)Check(hit.Speed==end.VY&&flight.MomentumAt==-1&&!f.MomentumCarryUsed&&f.MomentumCarryLaunchSpeed==0&&!f.MomentumReserveUsed&&f.MomentumReserveStored==0,"ordinary flight changed");
        else
        {
            double trueVx=Math.Abs(dir<0?end.VX:flight.At(flight.MomentumAt).VX),cap=dir<0?16:13.6,eff=dir<0?.82:.20;
            double expected=Math.Min(cap,Math.Sqrt(end.VY*end.VY+q*Math.Min(eff*trueVx*trueVx,Math.Max(0,cap*cap-end.VY*end.VY))));
            Check(flight.MomentumCapturedHorizontalSpeed==trueVx&&Math.Abs(hit.Speed-expected)<1e-8&&hit.Speed*hit.Speed<=end.VY*end.VY+trueVx*trueVx+1e-8,"created kinetic energy");
            if(dir>0)Check(flight.TrimDirection==0&&Math.Abs(flight.LocalArrival+1.2)<1e-8,"east lane not neutral");
            if(hit.Open)
            {
                double residual=Math.Sqrt(2*hit.Left),retained=q>0&&residual>Fall.Limit?Math.Min(residual,Fall.Limit+q*(residual-Fall.Limit)):0;
                if(retained>Fall.Limit)
                {
                    Check(f.MomentumCarryLaunchSpeed==retained&&f.MomentumCarryUsed&&f.MomentumCarryContact==roof+1&&f.Count>roof+1,"carry did not begin at actual next contact");
                    int observed=0;double capNow=retained;
                    for(int i=roof+1;i<f.Count;i++)
                    {
                        var next=f.Events[i];
                        if(capNow>Fall.Limit&&observed<Fall.MomentumMaxCarryContacts)
                        {
                            Check(Math.Abs(next.Speed-(i==f.MomentumReserveContact?Math.Sqrt(capNow*capNow+2*f.MomentumReserveUsedEnergy):capNow))<1e-8&&next.Speed>Fall.Limit&&!next.Boosted&&!next.Bypassed,"carry gained energy or missed genuine contact");
                            observed++;capNow=next.Open?Math.Sqrt(2*next.Left):0;
                        }
                        else Check(next.Speed<=Fall.Limit+1e-8||i==f.MomentumReserveContact&&next.Speed<=13.6,"momentum exceeded actual carry limit");
                    }
                    Check(observed==f.MomentumCarryContacts&&observed>0&&observed<=Fall.MomentumMaxCarryContacts,"wrong carry contact count");
                }
                else Check(!f.MomentumCarryUsed&&f.MomentumCarryLaunchSpeed==0,"spent sub-cap carry");
            }
            else Check(!f.MomentumCarryUsed&&f.MomentumCarryLaunchSpeed==0,"carry through stopped roof");
            double roofExtra=.5*(hit.Speed*hit.Speed-end.VY*end.VY);
            Check(roofExtra+f.MomentumReserveUsedEnergy<=flight.MomentumCapturedEnergy+1e-8&&
                f.MomentumReserveStored>=0&&f.MomentumReserveStored+roofExtra<=flight.MomentumCapturedEnergy+1e-8,"same captured kinetic energy was spent twice");
            if(f.MomentumReserveUsed)
            {
                int i=f.MomentumReserveContact;var h=f.Events[i];
                Check(dir>0&&i>roof&&i-roof<=Fall.MomentumMaxReserveContacts&&!h.IsFixture&&f.Stack[h.Storey].Material==FloorMaterial.Braced&&
                    flight.EndY-f.Stack.BedY(h.Storey)<=Fall.MomentumMaxReserveDrop+1e-8&&.5*f.MomentumReserveBaseSpeed*f.MomentumReserveBaseSpeed<h.Resistance&&
                    f.MomentumReserveUsedEnergy>0&&f.MomentumReserveUsedEnergy<=f.MomentumReserveStored+1e-8&&
                    Math.Abs(h.Speed*h.Speed-f.MomentumReserveBaseSpeed*f.MomentumReserveBaseSpeed-2*f.MomentumReserveUsedEnergy)<1e-8&&h.Speed<=13.6,
                    "reserve released without actual finite braced contact or extra energy");
                for(int j=roof+1;j<i;j++)if(!f.Events[j].IsFixture&&f.Stack[f.Events[j].Storey].Material==FloorMaterial.Braced)
                    Check(f.Events[j].Energy+1e-8>=f.Events[j].Resistance,"skipped genuinely resisting brace");
            }
            else Check(f.MomentumReserveUsedEnergy==0&&f.MomentumReserveContact==-1,"phantom reserve discharge");
            Check(f.MomentumReserveRemainingEnergy==0&&f.MomentumReserveContacts<=Fall.MomentumMaxReserveContacts,"reserve persisted after stop");
        }
        Check(!f.MomentumCarryPending&&!f.CanExcursionMomentum&&!a.b.UseExcursionMomentum(f,true),"stopped command still available");
        for(int i=c.Door;i<flight.Rank;i++)Check(!f.IsOpen(i)&&!f.Events.Take(f.Count).Any(h=>h.Storey==i),"skipped floor invented");
        int expectedOpen=Math.Max(old.DeepestOpen,Math.Min(f.StopFloor,CampaignCredits.Terminal));
        Check(a.w.Value.DeepestOpen==expectedOpen&&a.w.Value.Receipt.Slabs==CampaignCredits.Blocks(expectedOpen)-CampaignCredits.Blocks(old.DeepestOpen),"repaid skipped slab");
        return new MomentumResult(result,f,old,a.w.Value,roof);
    }
    static void SameMomentum(MomentumResult a,MomentumResult b)
    {
        var f=a.Body;var g=b.Body;
        Check(f.Time==g.Time&&f.StopFloor==g.StopFloor&&f.Count==g.Count&&f.NewStrata==g.NewStrata&&
            f.OutsideFlight.MomentumAt==g.OutsideFlight.MomentumAt&&f.MomentumCarryContact==g.MomentumCarryContact&&f.MomentumCarryContacts==g.MomentumCarryContacts&&f.MomentumCarryLaunchSpeed==g.MomentumCarryLaunchSpeed&&f.MomentumReserveContact==g.MomentumReserveContact&&f.MomentumReserveUsedEnergy==g.MomentumReserveUsedEnergy&&a.New.Same(b.New),"matched-clock state/receipt differs");
        for(int i=0;i<f.Count;i++)
        {
            var x=f.Events[i];var y=g.Events[i];Check(x.Time==y.Time&&x.Speed==y.Speed&&x.X==y.X&&x.Storey==y.Storey&&x.Floor==y.Floor&&x.Energy==y.Energy&&x.Resistance==y.Resistance&&x.Open==y.Open&&x.StrataBit==y.StrataBit,"matched-clock contact differs");
        }
    }
    static void MomentumTamper(MomentumResult r)
    {
        var f=r.Body;var v=f.OutsideFlight;var field=typeof(ExcursionCourse.Flight).GetField("momentumAt",BindingFlags.NonPublic|BindingFlags.Instance);
        Check(field!=null&&v.MomentumLocked,"tamper fixture missing");double genuine=v.MomentumAt;
        foreach(double fake in new[]{double.NaN,-2,-1,v.MomentumWindowEnd+.05,v.MomentumWindowStart})
        {
            field.SetValue(v,fake);Check(!f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,r.Old.DeepestOpen,out _,out _),"forged lock timestamp accepted");
        }
        field.SetValue(v,genuine);Check(f.ProvesExcursion(),"restore lock witness");
        foreach(int i in new[]{r.RoofIndex,f.MomentumCarryContact,f.MomentumReserveContact}.Distinct().Where(x=>x>=0))
        {
            var h=f.Events[i];f.Events[i]=new Fall.Impact(h.Floor,h.X,h.Time,h.Speed+.01,h.NominalResistance,false,h.Storey,h.Boosted,h.IsCoreTarget,h.StrataBit);
            Check(!f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,r.Old.DeepestOpen,out _,out _),"forged impact accepted");f.Events[i]=h;
        }
        if(f.MomentumReserveUsed)
        {
            var index=typeof(Fall).GetField("<MomentumReserveContact>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance);
            var energy=typeof(Fall).GetField("<MomentumReserveUsedEnergy>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance);
            Check(index!=null&&energy!=null,"reserve proof fields missing");int original=f.MomentumReserveContact;double joules=f.MomentumReserveUsedEnergy;
            index.SetValue(f,original-1);Check(!f.ProvesExcursion(),"forged reserve contact accepted");index.SetValue(f,original);
            energy.SetValue(f,joules+.05);Check(!f.ProvesExcursion(),"forged reserve energy accepted");energy.SetValue(f,joules);
        }
        Check(f.ProvesExcursion()&&!CampaignCredits.ExcursionEvidence(f,f.Strata,v.Rank-1,out _,out _),"unearned gap guard");
    }
    static (double minutes,int commands,int locks,int drops) FinishMomentum(TowerStack t,bool skill,int preferredDirection)
    {
        var f=Body(t);var w=new Funds();var parts=new Equipment();var b=Ordinary(f,w,parts,new Pieces());var survey=new CampaignSurvey();survey.Layout(t);
        var tried=new List<double>();int pick=0,commands=0,locks=0,excursionAttempts=0;double seconds=0;
        for(int i=0;i<65;i++)
        {
            if(b.GarageReady&&f.LaunchRank==0&&(!b.Has(BenchPart.Excursion)||excursionAttempts>=2||i>11))
            {
                if(b.Equipped==BenchPart.Excursion)b.Fit(BenchPart.Excursion);
                Check(b.ChangeStation(),"momentum ordinary garage");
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
            else x=LensAim(f,survey,tried);
            tried.Add(x);bool moved=false;
            var res=Drop(f,b,survey,x,sample:z=>
            {
                if(!z.ExcursionFitted||z.State!=Fall.Phase.Falling)return;
                if(!moved&&commands==0&&z.ExcursionWindow)
                {
                    int d=z.CanExcursion(preferredDirection)?preferredDirection:-preferredDirection;
                    if(z.CanExcursion(d)){Check(b.UseExcursion(z,d,true),"manual live excursion");commands++;moved=true;survey.Cancel();}
                }
                if(!skill||!moved||!z.CanExcursionMomentum)return;
                var v=z.OutsideFlight;double age=z.Time-v.Start;
                if(age>=(v.MomentumPerfectStart+v.MomentumPerfectEnd)/2-.035)
                {Check(b.UseExcursionMomentum(z,true)&&v.MomentumQuality>=.8,"pacing timed lock");locks++;}
            });
            seconds+=res.Seconds;if(f.ExcursionFitted)excursionAttempts++;
            if(res.Won)
            {
                Check(b.Has(BenchPart.Excursion),"ordinary shop not reached");
                int balance=b.Profile.Balance;var replay=Drop(f,b,survey,x,active:false);
                Check(replay.Won&&balance==b.Profile.Balance&&replay.Credits==0,"ordinary Core replay paid");
                return (seconds/60,commands,locks,i+1);
            }
            if(b.CanBuy)Check(b.BuyInsight()==EconomyPurchase.Bought,"lens");
            if(b.CanOrder(BenchPart.Excursion)){Check(b.Order(BenchPart.Excursion)==EconomyPurchase.Bought&&b.Fit(BenchPart.Excursion),"funded exterior item");}
            else if(b.CanOrder(BenchPart.Scanner))b.Order(BenchPart.Scanner);
            else if(b.CanOrder(BenchPart.Ram))b.Order(BenchPart.Ram);
        }
        throw new Exception("momentum ordinary campaign stalled on "+t.Seed);
    }
    static void MomentumPacing(string[] args)
    {
        uint seed=41;int count=args.Length>1?int.Parse(args[1]):64,locks=0,commands=0,better=0,worse=0;string output=args.Length>2?args[2]:null;
        var neutral=new List<double>();var skilled=new List<double>();var notes=new List<string>{"seed\troute\tplain_minutes\tlock_minutes\tplain_runs\tlock_runs\taccepted"};
        for(int i=0;i<count;i++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);int direction=i%2==0?-1:1;
            var a=FinishMomentum(t,false,direction);var b=FinishMomentum(t,true,direction);
            neutral.Add(a.minutes);skilled.Add(b.minutes);commands+=b.commands;locks+=b.locks;
            if(b.minutes<a.minutes-.0001)better++;if(b.minutes>a.minutes+.0001)worse++;
            notes.Add(FormattableString.Invariant($"{seed}\t{direction}\t{a.minutes:F4}\t{b.minutes:F4}\t{a.drops}\t{b.drops}\t{b.locks}"));
            if((i+1)%16==0)Console.WriteLine($"pacing {i+1}/{count} paired complete campaigns; {locks} real locks, {better}/{worse} faster/slower");
        }
        if(output!=null)File.WriteAllLines(output,notes);
        neutral.Sort();skilled.Sort();Check(locks>0&&commands==locks,"ordinary real commands not latched");
        Console.WriteLine($"PACE {count}/{count} paired ordinary K campaigns through physical Core; {locks} real locks, stock route median {neutral[count/2]:F2} min; locked route {skilled[count/2]:F2} min, {better}/{worse} faster/slower; all Core repeats +0 Cr.");
    }
    static void MomentumAudit(string[] args)
    {
        int count=args.Length>1?int.Parse(args[1]):128;string output=args.Length>2?args[2]:null;uint seed=41;
        bool testedReserveTamper=false;int routes=0,carry=0,carryContacts=0,reserve=0,reserveDeeper=0,deeper=0,shallower=0,novel=0,positive=0,repeat=0,good=0,weak=0,trimWins=0,lockWins=0,changed=0,match=0,maxGain=0;
        double minSpeed=16,maxSpeed=0;var data=new List<string>{"seed\troute\tbaseline_stop\tlock_stop\tweak_stop\tlock_q\tweak_q\troof_speed\tcarry_speed\tcarry_contact\tcarry_count\treserve_contact\treserve_energy\tnew_cr\ttrim_best"};
        for(int k=0;k<count;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var p=TravelFunds(t);double x=t.CertifiedX;int hz=new[]{30,60,144,15}[k%4];
            foreach(int dir in new[]{-1,1})
            {
                var n=MomentumDrop(TravelBody(t,p),x,dir,MomentumCommand.None,hz);
                var a=TravelBody(t,p);var m=MomentumDrop(a,x,dir,MomentumCommand.Perfect,hz);
                var w=MomentumDrop(TravelBody(t,p),x,dir,MomentumCommand.Weak,hz);
                var v=m.Body.OutsideFlight;var baseline=n.Body.OutsideFlight;
                Check(v.Start==baseline.Start&&v.Duration==baseline.Duration&&v.LocalArrival==baseline.LocalArrival,"momentum changed flight length/lane");
                foreach(double phase in new[]{0.0,.07,.31,.52,.71,.83,.97,1.0})
                {var y=v.At(phase*v.Duration);var z=baseline.At(phase*baseline.Duration);Check(y.X==z.X&&y.Y==z.Y&&y.VX==z.VX&&y.VY==z.VY,"momentum changed actual air path");}
                Check(v.MomentumQuality>=.80&&w.Body.OutsideFlight.MomentumQuality<v.MomentumQuality&&m.Roof.Speed>=w.Roof.Speed,"timing quality does not matter");good++;weak++;
                Check(n.Roof.X==m.Roof.X&&n.Roof.Time==m.Roof.Time&&m.Roof.Speed>n.Roof.Speed,"no real strengthened roof impact");
                routes++;minSpeed=Math.Min(minSpeed,m.Roof.Speed);maxSpeed=Math.Max(maxSpeed,m.Roof.Speed);
                carry+=m.Body.MomentumCarryUsed?1:0;carryContacts+=m.Body.MomentumCarryContacts;if(m.Body.MomentumReserveUsed){reserve++;if(m.Drop.Rank>n.Drop.Rank)reserveDeeper++;}int gain=m.Drop.Rank-n.Drop.Rank;if(gain>0){deeper++;maxGain=Math.Max(maxGain,gain);}if(gain<0)shallower++;
                if(m.Drop.Rank>p.w.Value.DeepestOpen)novel++;if(m.Drop.Credits>0)positive++;
                if(m.Drop.Rank!=n.Drop.Rank||m.Drop.Rank!=w.Drop.Rank)changed++;
                var again=MomentumDrop(a,x,dir,MomentumCommand.Perfect,hz);
                Check(again.Drop.Rank==m.Drop.Rank&&again.Drop.Credits==0&&again.New.Balance==m.New.Balance,"momentum repeat paid");repeat++;
                if(m.Body.MomentumReserveUsed&&!testedReserveTamper){MomentumTamper(m);testedReserveTamper=true;}
                int trim=-1;
                if(dir>0)
                {
                    var l=MomentumDrop(TravelBody(t,p),x,1,MomentumCommand.TrimLeft,hz);var r=MomentumDrop(TravelBody(t,p),x,1,MomentumCommand.TrimRight,hz);
                    trim=Math.Max(l.Drop.Rank,r.Drop.Rank);if(trim>m.Drop.Rank)trimWins++;if(trim<m.Drop.Rank)lockWins++;
                }
                if(k<8)
                {
                    var e=MomentumDrop(TravelBody(t,p),x,dir,MomentumCommand.Expired,hz);Check(e.Drop.Rank==n.Drop.Rank&&e.Roof.Speed==n.Roof.Speed,"expired stock changed route");
                    var at15=MomentumDrop(TravelBody(t,p),x,dir,MomentumCommand.Perfect,15,true,true);
                    var at144=MomentumDrop(TravelBody(t,p),x,dir,MomentumCommand.Perfect,144,true,false);
                    SameMomentum(at15,at144);match++;
                    if(k<2)MomentumTamper(m);
                }
                data.Add(FormattableString.Invariant($"{seed}\t{dir}\t{n.Drop.Rank+1}\t{m.Drop.Rank+1}\t{w.Drop.Rank+1}\t{v.MomentumQuality:F4}\t{w.Body.OutsideFlight.MomentumQuality:F4}\t{m.Roof.Speed:F6}\t{m.Body.MomentumCarryLaunchSpeed:F6}\t{m.Body.MomentumCarryContact}\t{m.Body.MomentumCarryContacts}\t{m.Body.MomentumReserveContact}\t{m.Body.MomentumReserveUsedEnergy:F6}\t{m.Drop.Credits}\t{(trim<0?"-":(trim+1).ToString())}"));
            }
            if((k+1)%16==0)Console.WriteLine($"momentum {k+1}/{count} seeds; {deeper} real deeper routes, {carry} carry contacts, {trimWins}/{lockWins} east trim/lock wins");
        }
        if(output!=null)File.WriteAllLines(output,data);
        Check(routes==2*count&&good==routes&&weak==routes&&repeat==routes&&carry>count/2&&(count<16||deeper>0&&trimWins>0&&lockWins>0)&&(count<64||reserveDeeper>0&&testedReserveTamper),"no meaningful physical benefit/risk");
        Console.WriteLine($"MOMENTUM {count} ordinary K seeds, {routes} focused perfect/weak real handoffs, {carry} retained-contact cases ({carryContacts} real contacts), {reserve} real reserve releases ({reserveDeeper} deeper), {deeper} deeper vs same route(no-lock), {shallower} shallower, best delta +{maxGain} floors, {changed} changed vs no/weak, {novel} beyond saved depth, {positive} new actual receipts; {trimWins}/{lockWins} east better trim/lock, {repeat} replay +0 Cr, {match} paired matched-clock 15/144 Hz incl stalls, {minSpeed:F3}–{maxSpeed:F3}m/s bounded, tamper guards PASS.");
    }
}

using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using DropIt;

internal static partial class StrataAudit
{
    static void TryoutAudit(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string dir=args.Length>1?args[1]:Path.Combine(Path.GetTempPath(),"dropit-stolice");Directory.CreateDirectory(dir);
        var rows=new List<string>{"tool,speed,hz,aim,input,stockStop,activeStop,readableWall,fullWall,chosenLead,returned"};
        var frame=new List<string>{"case,wall,sim,floor,bodyX,bottom,targetY,lead,advice,banked,armed,keys,arc,stockStop,activeStop,status"};
        bool F(bool x,bool y,bool z,BenchPart p)=>SkillTryout.Offered(x,y,z,p);
        foreach(BenchPart p in Enum.GetValues<BenchPart>())foreach(bool x in new[]{true,false})foreach(bool y in new[]{true,false})foreach(bool z in new[]{true,false})
            Check(F(x,y,z,p)==(x&&y&&z&&(p==BenchPart.Pad||p==BenchPart.Timed)),"bad entry or borrowed skill");
        var game=Body(Tower(41));var w=new Funds();var e=new Equipment();var beds=new Pieces();var bank=Ordinary(game,w,e,beds);var survey=new CampaignSurvey();survey.Layout(game.Stack);
        var first=Drop(game,bank,survey,0,false,30,false);Check(first.Credits==42&&first.Rank==77,"ordinary unpaid starter recipe");
        var before=w.Value;int bits=beds.Bits,parts=e.Value,n=game.Count;double clock=game.Time;
        int trials=0,parity=0,cost=0;double cueNative=0,guideNative=0;
        foreach(var part in new[]{BenchPart.Timed,BenchPart.Pad})foreach(int speed in new[]{1,2})foreach(int hz in new[]{20,30,60,120}){
            var s=SkillTryout.Open(part);Check(s!=null,"could not find real trial entry");if(speed==1)s.ToggleSpeed();
            foreach(bool lane in part==BenchPart.Pad?new[]{false,true}:new[]{false}){
                if(lane)Check(s.ToggleLane(),"switch real starting X");
                foreach(var mode in part==BenchPart.Pad?new[]{"no","left","right"}:new[]{"no","bank","early","full","late"}){
                    Check(s.Reset()&&s.State==SkillTryout.Stage.Ready&&s.AtEntry&&!s.ShowStroke&&s.ChosenLead==-1&&s.StrokeHint()=="","reset before input must clear the previous mark");var f=s.Body;
                    Check(!s.Press(part==BenchPart.Timed?0:-1,true)&&f.PadSpent==0&&f.TimedKeys==0,"opening the exercise spent its key");
                    Check(s.Start()&&!s.Start(),"explicit start");double wall=0,visible=0,full=0;bool pressed=false,readyShot=false;
                    double t=f.Time;s.Tick(.231,false);s.Tick(double.NaN,true);Check(f.Time==t&&!s.Press(0,false)&&!s.ToggleLane(),"blur/UI gating");
                    bool trace=hz==60&&speed==1&&(mode=="full"||mode=="left"||mode=="no"&&!lane);
                    string slug=part+"-"+(lane?"edge":"centre")+"-"+mode;
                    while(s.State==SkillTryout.Stage.Running){var dial=PressureDial.For(f);
                        if(dial.Visible&&dial.Useful)visible+=1d/hz;if(dial.Full&&dial.Useful)full+=1d/hz;
                        if(trace){int rank=s.Target;frame.Add(FormattableString.Invariant($"{slug},{wall:F6},{f.Time:F7},{rank+1},{f.X:F6},{f.Bottom:F6},{f.Stack.SurfaceY(rank,f.X):F6},{(dial.Visible?dial.Lead:-1):F6},{dial.Read},{f.TimedStored:F4},{f.PadArmedSide},{f.TimedKeys},{f.InPadArc},{s.StockStop+1},,{s.State}"));}
                        if(part==BenchPart.Timed&&mode!="no") {
                            if(f.TimedKeys==0&&f.TimedSight==SkillTryout.Pump){Check(s.Press(0,true)&&!s.Press(0,true)&&!s.Press(-1,true),"single physical first key");}
                            else if(!pressed&&dial.Useful&&mode!="bank"&&(mode=="early"||mode=="full"&&dial.Full||mode=="late"&&dial.Lead<.12)){
                                Check(s.Press(0,true)&&!s.Press(0,true),"second edge");pressed=true;}
                        }else if(part==BenchPart.Pad&&!pressed&&mode!="no"&&f.PadSight==SkillTryout.Pad){int dx=mode=="left"?-1:1;
                            Check(!s.Press(0,true)&&!s.Press(dx,false)&&s.Press(dx,true)&&!s.Press(dx,true),"one directional edge");pressed=true;}
                        if(dial.Full)readyShot=true;
                        s.Tick(1d/hz,true);wall+=1d/hz;Check(wall<24,"trial stuck");
                    }
                    if(trace)frame.Add(FormattableString.Invariant($"{slug},{wall:F6},{f.Time:F7},{s.Target+1},{f.X:F6},{f.Bottom:F6},{f.Stack.SurfaceY(s.Target,f.X):F6},-1,None,0,0,{f.TimedKeys},False,{s.StockStop+1},{f.StopFloor+1},{s.State}"));
                    Check(!s.Press(0,true)&&(s.Timed?f.ProvesTimed():f.ProvesPad()),"full resolution/replay");
                    bool hit=s.Timed&&(mode=="early"||mode=="full"||mode=="late");
                    Check(s.ShowStroke==hit,"stale/missing result stroke");
                    if(hit){var hint=s.StrokeHint();Check(s.LastStroke.Visible&&s.LastStroke.Useful&&s.LastStroke.Lead==s.ChosenLead&&s.StrokeAtHalfSpeed==(speed==2),"wrong frozen state");
                        Check(hint.Contains(mode=="early"?"později":mode=="late"?"dřív":"plný účinek"),"wrong coaching direction");
                        if(mode!="full"){int ms=(int)Math.Round(Math.Abs(s.ChosenLead-.30)*(speed==2?2:1)*100,MidpointRounding.AwayFromZero)*10;Check(hint.Contains($"{ms} ms"),"physical time mislabeled as wall time");}
                        s.ToggleSpeed();Check(hint==s.StrokeHint(),"changing tempo retroactively changed advice");s.ToggleSpeed();
                    }else Check(s.StrokeHint()==""&&!s.LastStroke.Visible,"fabricated a result for a withheld input");
                    if(mode=="no"){Check(s.StockStop==f.StopFloor,"passive mismatch");parity++;}
                    if(s.Timed&&mode=="full")Check(readyShot&&pressed&&f.TimedReturn>16.5&&f.StopFloor==84&&s.StockStop==77,"75/78->85 outcome");
                    if(part==BenchPart.Pad&&mode=="left")Check(f.PadSpent==1&&(lane?s.StockStop==171&&f.StopFloor==2:s.StockStop==77&&f.StopFloor==171),$"two left conditions: lane={lane} stock={s.StockStop} stop={f.StopFloor} spent={f.PadSpent} have={f.NewStrata}");
                    if(mode=="bank"&&part==BenchPart.Timed&&hz==120&&speed==1){cueNative=visible;guideNative=full;}
                    rows.Add(FormattableString.Invariant($"{part},{(speed==2?.5:1):F1},{hz},{s.X:F2},{mode},{s.StockStop+1},{f.StopFloor+1},{visible:F4},{full:F4},{s.ChosenLead:F5},{f.TimedReturn:F5}"));trials++;
                    Check(before.Same(w.Value)&&game.State==Fall.Phase.Stopped&&game.Time==clock&&game.Count==n&&bits==beds.Bits&&parts==e.Value&&!bank.Has(BenchPart.Timed)&&!bank.Has(BenchPart.Pad),"exercise touched original run, wallet, inventory, layers or receipt");cost++;
                }
            }
        }
        var redo=Drop(game,bank,survey,0,false,30,false);Check(redo.Credits==0&&redo.Rank==77&&bank.Profile.Balance==42,"campaign continued with phantom credit");
        Check(bank.BuyInsight()==EconomyPurchase.Bought&&bank.Order(BenchPart.Ram)==EconomyPurchase.Bought&&bank.Order(BenchPart.Timed)==EconomyPurchase.Bought&&bank.Fit(BenchPart.Timed)&&bank.Profile.Balance==0,"actual shop changed after samples");
        var real=TimedTake((game,bank,survey),0,74,2);var realRepeat=TimedTake((game,bank,survey),0,74,2);
        Check(real.Rank==84&&real.Credits==3&&realRepeat.Credits==0&&bank.Profile.Balance==3,"true 78->85 first +3/retry +0");
        // The older pad showcase ran its opening certified lane before measuring.
        // Isolate only its persisted geology bit(s), holding all other inputs fixed.
        var oldTower=Tower(41);var established=EarnPad(oldTower);var used=PadTake(PadBranch(oldTower,established),0,-1);
        var fresh=PadTake(PadBranch(oldTower,(established.w,established.p,new Pieces{Bits=0})),0,-1);
        Check(established.beds.Bits!=0&&used.Rank==182&&fresh.Rank==171,"the propped/clean examples must differ only in saved layers");
        File.WriteAllText(Path.Combine(dir,"reference-state.txt"),$"Věž 41, střed, jeden odraz vlevo. Stejná výbava a věž; čisté poškození 0: {fresh.Rank+1}. patro, předchozí doklad se stavem {established.beds.Bits}: {used.Rank+1}. patro.\n");
        File.WriteAllLines(Path.Combine(dir,"samples.csv"),rows);File.WriteAllLines(Path.Combine(dir,"frames.csv"),frame);
        Console.WriteLine($"PASS {trials} isolated workshop falls, {parity} no-input matches and {cost} live-account snapshots unchanged; readout at 120 Hz {cueNative:F3}s, full band {guideNative:F3}s (without discharge); regular K 42→0, 78→85, +3 then +0 Cr. No native input/display tested.");
    }
}

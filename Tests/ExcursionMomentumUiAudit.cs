using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DropIt;
using UnityEngine;
internal static partial class StrataAudit
{
    // Real K save, unlock and fit are exercised by TravelFunds/TravelBody;
    // sample actual input authority only at 60 Hz and preserve regular wallet.
    static void MomentumUiAudit(string path,int n)
    {
        uint seed=41;long checks=0,ready=0,carry=0,contact=0,reserve=0,reserveContact=0,perfect=0,pings=0;int enabled=0,maxMarks=0;var stages=new HashSet<ExcursionPilot.MomentumStage>();
        var marks=new List<ExcursionCueGeometry.Stroke>();var quiet=new List<ExcursionCueGeometry.Stroke>();
        for(int k=0;k<n;k++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var t=Tower(seed);var funds=TravelFunds(t);
            foreach(int direction in new[]{-1,1})
            {
                var a=TravelBody(t,funds);var view=new ExcursionView(new Material(null));activeView=view;
                bool launch=false,locked=false,expectedLock=false;var seen=new HashSet<string>();
                // Keep one exact real West and East screenshot export per phase,
                // including solver quality and actual receiver after contact.
                string key=direction<0?"west":"east";
                void Save(string phase,Fall z)
                {
                    bool meaningful=(seed==1715740974u&&direction<0)||(seed==1581162562u&&direction>0);
                    if((k==0||meaningful)&&seen.Add(phase))CueSnapshot(path,(k==0?key:seed+"-"+key)+"-"+phase,z,view,marks);
                }
                Drop(a.f,a.b,a.s,t.CertifiedX,false,60,false,sample:z=>
                {
                    var m=ExcursionPilot.ReadMomentum(z);checks++;stages.Add(m.Phase);
                    Check(m.Actionable==z.CanExcursionMomentum,"momentum UI diverged from actual input");
                    Check(!m.Actionable||m.Visible&&m.Meter&&z.InExcursion,"actionable lock hidden or without meter");
                    if(m.Meter)Check(m.Progress>=0&&m.Progress<=1&&m.PerfectFrom>=0&&m.PerfectTo<=1&&m.PerfectFrom<=m.PerfectTo,"invalid timing band");
                    if(!launch&&z.CanExcursion(direction)){Check(a.b.UseExcursion(z,direction,true),"start real launch");launch=true;}
                    if(z.OutsideFlight==null)return;
                    var flight=z.OutsideFlight;
                    CheckFrames(z,0);
                    ExcursionCueGeometry.Read(z,0,false,marks);ExcursionCueGeometry.Read(z,0,true,quiet);
                    maxMarks=Math.Max(maxMarks,marks.Count);Check(marks.Count<=32,"cue draw budget");
                    Check(quiet.All(x=>x.Kind is ExcursionCueGeometry.Mark.Portal or ExcursionCueGeometry.Mark.Destination),"reduced motion lock effect remained");
                    if(marks.Exists(x=>x.Kind==ExcursionCueGeometry.Mark.MomentumLock))
                    {Check(flight.MomentumLocked&&z.InExcursion&&z.Time-flight.Start-flight.MomentumAt>=0,"fake lock artwork");pings++;Save("clasp",z);}
                    if(marks.Exists(x=>x.Kind==ExcursionCueGeometry.Mark.SpringContact))
                    {Check(z.MomentumReserveUsed&&z.MomentumReserveContact<z.Count&&!z.Events[z.MomentumReserveContact].IsFixture,"fake spring artwork");Save("spring-impact",z);}
                    if(m.Actionable)
                    {
                        ready++;expectedLock=true;
                        Check(Math.Abs(m.Quality-flight.MomentumQualityAt(z.Time-flight.Start))<1e-5,"shown quality not real");
                        Check(!a.b.UseExcursionMomentum(z,false),"unfocused E accepted");
                        if(m.Quality>.995f&&!locked)
                        {
                            perfect++;Save("perfect",z);double x=z.WorldX,y=z.Bottom,time=z.Time;int hits=z.Count;
                            Check(a.b.UseExcursionMomentum(z,true)&&flight.MomentumLocked&&!a.b.UseExcursionMomentum(z,true),"1 genuine E accepted once");
                            Check(z.WorldX==x&&z.Bottom==y&&z.Time==time&&z.Count==hits,"UI lock teleported body or made ghost contact");
                            Check(!z.CanExcursion(-1)&&!z.CanExcursion(1),"dual trim and lock became actionable");locked=true;enabled++;
                        }
                    }
                    if(m.Phase==ExcursionPilot.MomentumStage.Carry){carry++;Check(z.MomentumCarryPending&&z.MomentumCarrySpeed>8&&z.MomentumCarryRemaining>0,"fake physical reserve");Save("carry",z);}
                    if(m.Phase==ExcursionPilot.MomentumStage.Contact){contact++;Check(z.MomentumCarryUsed&&z.MomentumCarryContacts>0,"result unrelated to real extra contact");Save("contact",z);}
                    if(m.Phase==ExcursionPilot.MomentumStage.Reserve){reserve++;Check(z.MomentumReserveRemainingEnergy>0&&z.MomentumReserveRemainingContacts>0,"fabricated spring charge");Save("spring",z);}
                    if(m.Phase==ExcursionPilot.MomentumStage.ReserveContact){reserveContact++;Check(z.MomentumReserveUsed&&z.MomentumReserveContact>=0&&z.MomentumReserveContact<z.Count&&z.MomentumReserveUsedEnergy>0,"spring result not real contact");Save("spring-hit",z);}
                });
                Check(launch&&a.f.ProvesExcursion()&&(!expectedLock||locked),"missing actual lock witness");
                view.Dispose();GameObject.All.Clear();
            }
        }
        Check(enabled>=n&&carry>0&&contact>0&&perfect==enabled&&pings>0,"did not exercise a real skill");
        Check(CardBlocked==0,"momentum card obscured actual washer");
        Console.WriteLine($"MOMENTUM UI: {n} actual K seeds, {enabled} locks via authority, {checks} solver/UI checks, {ready} legal windows, {perfect} perfect presses, {carry} carry frames, {contact} actual contact feedback, {reserve} stored reserve frames, {reserveContact} real reserve-hit feedback; {pings} real accepted effect frames, max {maxMarks}/32 strokes, {CardFrames} card projections / {CardBlocked} washer overlaps; visible states {string.Join(", ",stages)}. No Player pixels claimed.");
    }
}

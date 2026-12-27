using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;
using DropIt;

internal static partial class StrataAudit
{
    static void IndependentAudit(string export)
    {
        var t=Tower(41);var m=new StrataMap(t);Persistence(t,m);PulseChecks(t,m);
        int examined=0;uint seed=41;var maps=new HashSet<string>();
        for(int n=0;n<1024;n++,seed=unchecked(seed*1664525u+1013904223u))
        {
            var tower=Tower(seed);var plan=new StrataMap(tower);Check(plan.Complete,"incomplete generated map "+seed);
            maps.Add(string.Join(",",plan.Gates.Select(g=>g.Rank+":"+g.Left+":"+g.Right)));
            int prev=Fall.GarageBerth(tower);
            foreach(var g in plan.Gates)
            {
                Check(g.Rank>prev&&tower[g.Rank].Fixture==FloorFixture.None&&tower[g.Rank].Material==FloorMaterial.Plaster,
                    "bad arresting bed "+seed+"/"+g.Id);prev=g.Rank;
                Check(g.PinX(0)<g.PinX(1)&&g.PinX(1)<g.PinX(2),"stacked pins");
                for(int p=0;p<3;p++)for(int s=-2;s<=2;s++)Check(tower.PredictThrough(g.Aim(p)+s*.0225,g.Rank)>=g.Rank,"ready aim struck earlier roof bed");
                int pre=(1<<(3*g.Id))-1;
                Check(plan.Consistent(pre)&&!plan.Consistent(g.Id==0?(1<<4):1<<(3*g.Id)),"unreachable state accepted");
                for(int s=0;s<8;s++)
                {
                    if(!plan.Consistent(pre|(s<<(3*g.Id))))continue;
                    int bits=pre|(s<<(3*g.Id));int remain=g.Remaining(bits);
                    if(remain!=0)
                    {
                        bool passive=false;
                        for(int k=0;k<3;k++)if((remain&(1<<k))!=0)
                        {
                            Check(g.Select(g.Aim(k),bits,out int p)&&p==k&&Math.Abs(g.Aim(k))<=Fall.AimLimit,"unreachable physical lug");
                            if(!g.RequiresPulse(bits,k))passive=true;
                        }
                        Check(passive,"timing gate with no passive solution");
                    }
                    if(n==0)CheckDesign(g,bits,export!=null&&s==0?export:null);
                }
                examined++;
            }
        }
        Check(maps.Count==1024,"signature repetitions");Console.WriteLine($"1024 distinct layouts; {examined} bare physically backed chambers, reachable lugs, valid passive alternatives, all design states and 4 true input rates checked.");
    }
    static void CheckDesign(StrataMap.Gate g,int state,string export)
    {
        var rods=new List<StrataDesign.Stroke>();StrataDesign.Emit(g,state,rods.Add);
        int mask=g.Remaining(state);if(mask==0){Check(rods.Count==0,"solid cage remained after opening");return;}
        Check(rods.Count>=12&&rods.Count<90,"geometry budget");
        foreach(var rod in rods)
        {
            var d=Math.Abs(rod.Ax-rod.Bx)+Math.Abs(rod.Ay-rod.By)+Math.Abs(rod.Az-rod.Bz);
            Check(d>.006&&rod.From>0&&rod.To>0&&rod.N>=4&&rod.N<=10&&rod.Mat>=0&&rod.Mat<4&&
                rod.Ay>=0&&rod.By>=0&&Math.Max(rod.Ay,rod.By)<=Fall.Desk+1e-5,"degenerate mesh");
        }
        for(int k=0;k<3;k++)
        {
            bool at=rods.Any(r=>r.Mat==3&&Math.Abs(r.Bx-g.PinX(k))<1e-4&&Math.Abs(r.By-Fall.Desk)<1e-5&&r.Bz==0);
            Check(at==((mask&(1<<k))!=0),"visible cap and physical state disagree "+g.Shape+"/"+k);
        }
        if(export==null)return;
        var lines=rods.Select(s=>string.Join("\t",new float[]{s.Mat,s.N,s.Ax,s.Ay,s.Az,s.Bx,s.By,s.Bz,s.From,s.To}.Select(x=>x.ToString("R",CultureInfo.InvariantCulture))));
        File.WriteAllLines(Path.Combine(export,"geometry-"+g.Id+".tsv"),lines);
    }
    static void Persistence(TowerStack tower,StrataMap plan)
    {
        string path=Path.Combine(Path.GetTempPath(),"dropit-strata-"+Guid.NewGuid().ToString("N"));
        try
        {
            var v1=new CampaignWalletFile(path);var stock=new CampaignPartsFile(path);var strata=new StrataFile(path);
            var f=Body(tower);var bank=Ordinary(f,v1,stock,strata);var g=plan.Gates[0];
            Check(bank.Available&&bank.Layers.Initial==0&&!Directory.Exists(path),"opening wrote profile");
            var survey=new CampaignSurvey();survey.Layout(tower);
            f.Aim(g.Left);bank.BindLayers(f);Check(f.Release(),"aborted release");long id=bank.Begin(f);Check(id>0,"lease missing");
            while(f.State==Fall.Phase.Falling&&f.NewStrata==0)f.Tick(1d/30);
            Check(f.NewStrata!=0,"physical break before cancel missing");bank.Cancel();
            Check(strata.Read(out int staged)&&staged==0&&v1.TryLoad(out var noPay)&&noPay.Revision==0,"aborted run permanently cut a lug or paid");
            f=Body(tower);bank=Ordinary(f,v1,stock,strata);
            var legit=Drop(f,bank,survey,g.Left);Check(legit.New==1&&strata.Read(out int disk)&&disk==1,"lost first disk fragment");
            Check(!bank.CyclePin(),"cycled inside a stopped state");f.Aim(g.Left);Check(bank.GuidedPin(g.Left,out int dir)==2&&dir==1,"unbroken opposite lug not indicated");
            var sibling=new StrataFile(path);Check(!sibling.Save(0,4)&&!sibling.Save(1,0),"stale writer/undo");
            var round=Body(Tower(922));var after=Ordinary(round,v1,stock,new StrataFile(path));
            Check(after.Available&&after.Layers.Initial==1&&!after.SawFormation,"partial formation forgotten on reseed");
            string wallet=Path.Combine(path,CampaignWalletFile.Namespace,CampaignWalletFile.Filename),state=Path.Combine(path,CampaignWalletFile.Namespace,"formations-v1.txt");
            var old=File.ReadAllBytes(wallet);var side=File.ReadAllBytes(state);
            File.WriteAllText(state,"DROPIT-FORMATIONS-1:04000000"); // syntactically valid but physically unreachable
            var bad=Ordinary(Body(tower),v1,stock,new StrataFile(path));Check(!bad.Available&&!bad.AllSettled,"impossible later progress accepted");
            File.WriteAllText(state,"trunc");bad=Ordinary(Body(tower),v1,stock,new StrataFile(path));
            Check(!bad.Available&&!bad.AllSettled&&File.ReadAllBytes(wallet).SequenceEqual(old),"bad sidecar modified V1");
            File.WriteAllBytes(state,side);
            string legacy=Path.Combine(path,"legacy");var v0=new CampaignWalletFile(legacy);var prev=Body(tower);var oldBank=Ordinary(prev,v0,new CampaignPartsFile(legacy),null);
            var s0=new CampaignSurvey();s0.Layout(tower);
            Check(Drop(prev,oldBank,s0,.95).Rank>plan.Gates[4].Rank,"old progress sample");
            Check(v0.TryLoad(out var history),"legacy read");int keep=plan.PreserveOldDepth(history.DeepestOpen);
            byte[] root=File.ReadAllBytes(Path.Combine(legacy,CampaignWalletFile.Namespace,CampaignWalletFile.Filename));
            var converted=Body(tower);var convertedBank=Ordinary(converted,v0,new CampaignPartsFile(legacy),new StrataFile(legacy));
            Check(keep!=0&&keep!=StrataMap.AllBits&&convertedBank.Layers.Initial==keep&&new StrataFile(legacy).Read(out int empty)&&empty==-1,"migration lost/created material");
            Check(File.ReadAllBytes(Path.Combine(legacy,CampaignWalletFile.Namespace,CampaignWalletFile.Filename)).SequenceEqual(root),"merely browsing rewrote old save");
            Drop(converted,convertedBank,s0,0);Check(new StrataFile(legacy).Read(out int migrated)&&migrated==keep,"migration was not durably captured at actual play");
            // Downstream I/O failure: no early finale and no unsaved ledger retry.
            var badFunds=new Funds();var failing=new Pieces();var bf=Body(tower);
            var bb=Ordinary(bf,badFunds,new Equipment(),failing);bf.Aim(g.Left);bb.BindLayers(bf);bf.Release();long session=bb.Begin(bf);
            while(bf.State==Fall.Phase.Falling)bf.Tick(1d/30);
            Check(!CampaignCredits.Evidence(bf,out _,out _),"structural contact accepted as old plain evidence");failing.Fail=true;
            Check(bb.Finish(session,bf)==EconomyFinish.Unavailable&&!bb.Available&&!bb.AllSettled&&failing.Bits==0,"write failure silently committed");
            var test=Body(tower);var neutral=Ordinary(test,new Funds(),new Equipment(),new Pieces());
            var sg=new CampaignSurvey();sg.Layout(tower);var pick=Drop(test,neutral,sg,.95);
            Check(pick.Rank==g.Rank&&neutral.SawFormation,"seed41 must reveal both real pins");
            Drop(test,neutral,sg,0);Check(neutral.SawFormation,"off-line miss erased a mapped chamber");test.Aim(.95);var initial=neutral.GuidedPin(test.AimX,out _);Check(neutral.CyclePin()&&neutral.GuidedPin(test.AimX,out _)!=initial&&neutral.CyclePin()&&neutral.GuidedPin(test.AimX,out _)==initial,"manual alternate not selectable");
        }
        finally{if(Directory.Exists(path))Directory.Delete(path,true);}
    }
    static void PulseChecks(TowerStack t,StrataMap plan)
    {
        int id=5,pre=(1<<(3*id))-1;var g=plan.Gates[id];int target=2<<(3*id);
        double lo=1000,hi=0;
        foreach(int hz in new[]{15,30,60,144})for(int mode=0;mode<3;mode++)
        {
            var f=Body(t);var s=new Pieces{Bits=pre};var b=Ordinary(f,new Funds(),new Equipment(),s);
            f.Aim(g.Centre);b.BindLayers(f);Check(!f.PulseStrata()&&f.Release()&&!f.PulseStrata(),"held/too early latch");
            long run=b.Begin(f);bool touched=false;double available=-1,impact=-1;
            while(f.State==Fall.Phase.Falling)
            {
                if(!touched&&f.CanPulseStrata)
                {
                    touched=true;available=f.Time;
                    if(mode!=0)
                    {
                        Check(f.PulseStrata()&&f.PendingStrata&&!f.PulseStrata(),"fresh pulse incorrectly consumed");
                        if(mode==2){f.CancelBenchInput();Check(!f.PendingStrata,"lost focus kept pending charge");}
                    }
                }
                f.Tick(1d/hz);
            }
            Check(touched,"window missing");int n=f.Count;
            for(int i=0;i<n;i++)if(f.Events[i].Storey==g.Rank)
            {if(impact<0)impact=f.Events[i].Time;if(f.Events[i].StrataBit==target)Check(f.Events[i].Open&&mode==1,"forged pulse break");}
            Check(impact-available>1.2&&impact-available<3,"actuation window "+(impact-available));lo=Math.Min(lo,impact-available);hi=Math.Max(hi,impact-available);
            Check((f.NewStrata&target)!=0== (mode==1),"pulse not tied to timely contact "+mode);
            Check(b.Finish(run,f)==EconomyFinish.Paid,"evidence lost frame independence");
        }
        Console.WriteLine($"Seed 41 actual pulse-to-bed window {lo:F2}–{hi:F2}s; unpressed, armed, focus-cancelled × 15/30/60/144Hz.");
    }
}

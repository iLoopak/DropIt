using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DropIt;
using Mode=DropIt.DropItModeMenu.Mode;
using Card=DropIt.CampaignOpening.AimCard;

// Drive the same clean-start decision, wallet mount, real release/receipt,
// two-step workshop confirmation and manually surveyed second aim as in play.
internal static class OpeningAudit
{
    static readonly string[] Bare={"DropIt"},ScreenFlags={"DropIt","-reducedMotion","-force-metal","-screen-width","640","-screen-height","480"};
    static int flights,matches,unchanged,late,offers,openedBrace,secondSeam,tips,core,consumed,avoided,switches,further,alreadyCore;
    static readonly List<double> firstTimes=new(),lessonTimes=new(),repeatTimes=new(),pendingTimes=new();
    static int oldMenuOverlaps;
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
    static TowerStack Build(uint seed)=>CampaignRootShelf.Install(CampaignFull.Build(seed,3839,true,true,true,true,true));
    static Fall Body(TowerStack tower)
    {
        var b=new Fall();Check(b.SetStack(tower),"install full");b.HitPause=true;return b;
    }
    sealed class Memory:ICampaignWalletStore
    {
        internal CampaignWalletState Data;internal int Writes;
        public bool TryLoad(out CampaignWalletState value){value=Data;return true;}
        public bool TryCommit(in CampaignWalletState current,in CampaignWalletState next)
        {if(!Data.Same(current)||!next.Valid)return false;Data=next;Writes++;return true;}
    }
    static EconomyFlow Door(Fall body,ICampaignWalletStore store)
    {
        int n=0;var chosen=DropItModeMenu.Next(Mode.Short,Mode.Campaign);
        var account=DropItModeMenu.OpenCampaign(Bare,true,chosen,true,body,()=>{n++;return store;});
        Check(n==1&&account?.Available==true,"real menu mount");return new EconomyFlow(account);
    }
    static (double seconds,int rank,string material) Fly(Fall body,EconomyFlow flow,bool retry,int hz)
    {
        bool first=!flow.Profile.Warmup;int balance=flow.Profile.Balance;
        Check(retry?body.Retry():body.Release(),"normal input");
        Check(CampaignOpening.Flight(body,flow)==null,"no active first-run receipt");
        flow.Begin(body);var run=new CampaignRun();run.Begin(body,false);
        Check(!flow.CanBuy&&CampaignOpening.Material(body)==null&&CampaignOpening.Aim(body,flow.Profile,true,flow.CanBuy)==Card.None,"offer in flight");
        double t=0,pending=-1;int observed=-1;
        while(body.State==Fall.Phase.Falling)
        {
            if(body.OpenedCount!=observed)
            {
                observed=body.OpenedCount;
                string stamp=CampaignOpening.Flight(body,flow);
                if(!first||observed>=7)Check(stamp==null,"replaying an earned intro or covering the depth meter");
                else if(observed==0)Check(stamp=="Proražené stropy: 0/2","zero incorrectly reported");
                else if(observed==1)Check(stamp=="Proražené stropy: 1/2"&&!body.IsOpen(1),"phantom second slab");
                else
                {
                    Check(stamp=="2/2 · prémie 8 Cr po dopadu"&&body.IsOpen(0)&&body.IsOpen(1)&&flow.Profile.Balance==balance,"paid before landing");
                    if(pending<0){pending=t;pendingTimes.Add(t);}
                }
            }
            body.Tick(1d/hz);run.Observe(body);t+=1d/hz;Check(t<420,"stuck");
        }
        Check(!first||pending>=0&&pending<t,"no early physical acknowledgement");
        Check(flow.Finish(body)==EconomyFinish.Paid&&flow.Finish(body)==EconomyFinish.None,"wrong settlement");
        var end=body.Events[body.Count-1];string kind=CampaignOpening.Material(body);
        var floor=body.Stack[end.Storey];string fixtureName=floor.Fixture switch{FloorFixture.RootShelf=>"KOŘENY",FloorFixture.Bistro=>"BUFET",FloorFixture.None=>"VYBAVENÍ",_=>"STŮL"};
        Check(kind==(end.IsCoreTarget?"JÁDRO":end.IsFixture?fixtureName:floor.Material==FloorMaterial.Braced?"VÝZTUHA":"DESKA"),"false impact report");
        Check(run.TakeCore(out var hit)==end.IsCoreTarget&&(!end.IsCoreTarget||hit.DepthMetres==body.Depth&&!hit.DebugOrProof),"physical endpoint");
        if(end.IsCoreTarget)core++;flights++;return(t,body.StopFloor,kind);
    }
    static void Same(Fall a,Fall b,EconomyFlow paid,EconomyFlow legacy)
    {
        Check(a.Count==b.Count&&a.Bottom==b.Bottom&&a.StopFloor==b.StopFloor&&a.Time==b.Time&&a.OpenedCount==b.OpenedCount,"different physical campaign");
        for(int i=0;i<a.Count;i++)Check(FastStart.Same(a.Events[i],b.Events[i])&&a.Events[i].IsCoreTarget==b.Events[i].IsCoreTarget,"physical event changed");
        var x=paid.Profile;var y=legacy.Profile;var r=x.Receipt;var s=y.Receipt;
        Check(x.Balance==y.Balance&&x.Insight==y.Insight&&r.Attempt==s.Attempt&&r.Slabs==s.Slabs&&r.Fixtures==s.Fixtures&&r.Warmup==s.Warmup&&r.Catch==s.Catch&&r.Risk==s.Risk&&r.Credited==s.Credited,"different payment");
        matches++;consumed+=a.Count;
    }
    static double FindByLens(Fall body,CampaignSurvey survey,int mirror)
    {
        // This player can inspect only the same two lamp states shown while
        // moving A/D. No certified X, prediction or unreached material lookup.
        var deck=body.Stack;var gates=survey.Lens(deck,out bool learned);double single=double.NaN,closing=double.NaN;
        for(int d=0;d<=30;d++)for(int s=-1;s<=1;s+=2)
        {
            double x=mirror*s*d*.1;body.Aim(x);
            if(learned&&survey.BeforeFocus(body))continue;
            int lamp=gates.Alignment(deck,x);
            if(lamp==3){secondSeam++;return x;}
            if((lamp&2)==2&&double.IsNaN(closing))closing=x;
            if((lamp&1)==1&&double.IsNaN(single))single=x;
        }
        if(!double.IsNaN(closing))return closing;
        Check(!double.IsNaN(single),"no reachable surveyed seam");return single;
    }
    static void Seed(uint seed,int n)
    {
        int hz=new[]{24,30,60,144}[n%4];var t=Build(seed);
        var a=Body(t);var b=Body(t);var sa=new Memory();var sb=new Memory();
        var menu=Door(a,sa);var old=new EconomyFlow(new CampaignWallet(sb));var study=new CampaignSurvey();study.Layout(t);
        Check(sa.Writes==0&&menu.CanBuy==false&&CampaignOpening.Aim(a,menu.Profile,true,false)==Card.FirstFall,"no pre-paid hint");
        var f=Fly(a,menu,false,hz);Fly(b,old,false,hz);Same(a,b,menu,old);
        Check(study.Learn(a),"true stop evidence");firstTimes.Add(f.seconds);if(f.rank==CampaignCredits.FirstBrace)late++;
        if(f.rank==t.Campaign.Core)alreadyCore++;
        Check(f.rank>=2&&menu.Profile.Receipt.Warmup==8&&menu.CanBuy&&!menu.Profile.Insight,"initial 8 are earned, not gifted at entry");
        var tip=CampaignOpening.ReceiptTip(a,menu.Profile,menu.CanBuy);
        if(tip!=null){Check(tip=="P: Průsvit za 8 Cr.","unearned offer");tips++;}
        int firstPay=menu.Profile.Balance;
        var replay=Fly(a,menu,true,hz);Fly(b,old,true,hz);Same(a,b,menu,old);
        Check(replay.rank==f.rank&&menu.Profile.Receipt.Credited==0&&menu.Profile.Balance==firstPay&&CampaignOpening.ReceiptTip(a,menu.Profile,menu.CanBuy)==null,"paid duplicate or nag");unchanged++;
        a.Aim(a.AimX);b.Aim(b.AimX);
        var c=CampaignOpening.Aim(a,menu.Profile,true,menu.CanBuy);Check(c==Card.OptionalPart,"wrong part offer");if(c==Card.OptionalPart)offers++;
        var graph=new WorkshopDagFocus();graph.Reset();Check(graph.ItemId=="read.prusvit","first selection is not the offered part");
        var v=new WorkshopTreeContext(menu.Profile,true,menu.CanBuy,false,WorkshopReached.CompletedIntro,true);
        Check(graph.Input(WorkshopCommand.Confirm,-1,false,false,v)==WorkshopIntent.None&&graph.Pinned&&menu.Profile.Balance==firstPay,"view/first Enter bought something");
        if(n%4==0)
        {
            Check(graph.Input(WorkshopCommand.Back,-1,false,false,v)==WorkshopIntent.None&&!graph.Pinned&&menu.Profile.Balance==firstPay,"back bought part");
            Check(graph.Input(WorkshopCommand.Confirm,-1,false,false,v)==WorkshopIntent.None,"second preview");avoided++;
        }
        Check(graph.Input(WorkshopCommand.Confirm,-1,false,false,v)==WorkshopIntent.Buy&&menu.BuyInsight()==EconomyPurchase.Bought&&old.BuyInsight()==EconomyPurchase.Bought,"explicit buy");
        Check(menu.Profile.Balance==firstPay-8&&menu.Profile.Insight&&menu.BuyInsight()==EconomyPurchase.Owned,"double charge");
        Check(CampaignOpening.Aim(a,menu.Profile,true,menu.CanBuy)==Card.None,"repeat tutorial after purchase");
        var x=FindByLens(a,study,n%2==0?1:-1);
        a.Aim(x);b.Aim(x);var better=Fly(a,menu,false,hz);Fly(b,old,false,hz);Same(a,b,menu,old);
        if(better.rank>CampaignCredits.FirstBrace)openedBrace++;if(better.rank>f.rank)further++;
        if(f.rank==CampaignCredits.FirstBrace)Check(better.rank>f.rank&&menu.Profile.Receipt.Risk==6,"manual first brace failed");
        int secondPaid=menu.Profile.Receipt.Credited;
        var note=CampaignOpening.ReceiptTip(a,menu.Profile,menu.CanBuy);
        if(note!=null)Check(menu.Profile.Receipt.Risk==6&&note=="Nová čtveřice desek: 1 Cr.","wrong earning principle");
        double clock=f.seconds+replay.seconds+better.seconds;lessonTimes.Add(clock);repeatTimes.Add(replay.seconds);
        Check(clock<18*60,"first loop exceeds budget even before human decisions");
        if(n%8==0){a.Aim(t.CertifiedX);b.Aim(t.CertifiedX);Fly(a,menu,false,hz);Fly(b,old,false,hz);Same(a,b,menu,old);}
        if(seed==41)Console.WriteLine($"seed 41: first receipt in {f.seconds:F2}s at {(f.rank+1)} / {f.material}, +{firstPay} Cr. Same release +0. Explicit Průsvit -8. Manually picked X={x:F2} from the two real lamp states; next stop {(better.rank+1)}, +{secondPaid} Cr.");
    }
    static void EntryAndFiles()
    {
        var t=Build(41);var f=Body(t);int touch=0;ICampaignWalletStore S(){touch++;return new Memory();}
        Check(DropItModeMenu.Select(Bare,true,default)==Mode.Short,"silent campaign default");
        foreach(Mode now in Enum.GetValues<Mode>())foreach(Mode button in new[]{Mode.Relay,Mode.Campaign})
        {var v=DropItModeMenu.Next(now,button);Check(v==(now==button?Mode.Short:button),"transition");switches++;}
        foreach(var flags in new[]{new[]{"DropIt","-campaignSlice"},new[]{"DropIt","-campaignWalletPilot"},new[]{"DropIt","-campaignRelayPilot"},new[]{"DropIt","-campaignRazPilot"},new[]{"DropIt","-campaignServicePilot"},new[]{"DropIt","-campaignCore51CopyV1"},new[]{"DropIt","-batchmode"},new[]{"DropIt","-layoutSeed","41"},new[]{"DropIt","-devInfiniteMass"},new[]{"DropIt","-screen-width","-campaignSlice"},new[]{"DropIt","-logFile"},new[]{"DropIt","-screen-fullscreen","2"}})
            Check(DropItModeMenu.OpenCampaign(flags,true,Mode.Campaign,true,f,S)==null,"diagnostic opt-in leak");
        Check(DropItModeMenu.OpenCampaign(Bare,true,Mode.Short,true,f,S)==null&&DropItModeMenu.OpenCampaign(Bare,true,Mode.Relay,true,f,S)==null&&
            DropItModeMenu.OpenCampaign(Bare,false,Mode.Campaign,true,f,S)==null&&DropItModeMenu.OpenCampaign(Bare,true,Mode.Campaign,false,f,S)==null&&
            DropItModeMenu.OpenCampaign(Bare,true,Mode.Campaign,true,new Fall(),S)==null&&touch==0,"unselected/private/incomplete build touched wallet");
        Check(DropItModeMenu.Select(ScreenFlags,true,Mode.Campaign)==Mode.Campaign&&DropItModeMenu.Select(ScreenFlags,true,Mode.Relay)==Mode.Relay,"allowlisted presentation flags");
        var canceledBody=Body(t);var abandoned=new Memory();var canceled=Door(canceledBody,abandoned);
        Check(canceledBody.Release(),"start abort");canceled.Begin(canceledBody);
        while(canceledBody.OpenedCount<2)canceledBody.Tick(1d/60);
        Check(CampaignOpening.Flight(canceledBody,canceled)=="2/2 · prémie 8 Cr po dopadu","actual pending");
        canceled.Cancel();
        while(canceledBody.State==Fall.Phase.Falling)canceledBody.Tick(1d/60);
        Check(canceled.Finish(canceledBody)==EconomyFinish.None&&abandoned.Writes==0&&abandoned.Data.Balance==0,"pending leaked on cancel");
        string scratch=Path.Combine(Path.GetTempPath(),"dropit-opening-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(scratch);
        try
        {
            var isolated=Path.Combine(scratch,Core51File.RelayNamespace);Directory.CreateDirectory(isolated);
            var sentinel=Path.Combine(isolated,Core51File.Filename);File.WriteAllText(sentinel,"other-mode-fixture");
            var v1=new CampaignWalletFile(scratch);var game=Door(f,v1);Check(!Directory.Exists(Path.Combine(scratch,CampaignWalletFile.Namespace)),"menu created a paid file");
            Fly(f,game,false,60);Check(game.BuyInsight()==EconomyPurchase.Bought,"real V1 buy");
            Check(v1.TryLoad(out var persisted),"save");f=Body(t);
            var reopened=Door(f,new CampaignWalletFile(scratch));var cli=new CampaignWallet(new CampaignWalletFile(scratch));
            Check(reopened.Profile.Insight&&reopened.Profile.Balance==persisted.Balance&&cli.Profile.Insight&&cli.Profile.Revision==reopened.Profile.Revision,"menu stranded previous campaign or did not reopen");
            Check(File.ReadAllText(sentinel)=="other-mode-fixture","touched other mode");
            var file=Path.Combine(scratch,CampaignWalletFile.Namespace,CampaignWalletFile.Filename);
            File.WriteAllText(file,"broken-fixture");Check(DropItModeMenu.OpenCampaign(Bare,true,Mode.Campaign,true,f,()=>new CampaignWalletFile(scratch))==null&&File.ReadAllText(file)=="broken-fixture","repaired corrupt account");
        }finally{Directory.Delete(scratch,true);}
    }
    static void Rectangles()
    {
        foreach(var (w,h) in new[]{(320,568),(498,366),(640,480),(800,600),(1280,720),(1440,900),(1920,1080),(2560,720),(3440,1440)})
        {
            var s=(float)(Math.Pow(w/1440d,.6)*Math.Pow(h/900d,.4));
            var a=DropItModeMenu.Slot(w,h,s,false);var b=DropItModeMenu.Slot(w,h,s,true);
            bool Hit(DropItModeMenu.Box r,float x,float y,float width,float height)=>r.X<x+width&&r.X+r.W>x&&r.Y<y+height&&r.Y+r.H>y;
            var baseline=new DropItModeMenu.Box(12,h-47,Math.Min(156,w*.44f),34);
            if(Hit(baseline,40*s,h-169*s,220*s,125*s))oldMenuOverlaps++;
            Check(!Hit(a,b.X,b.Y,b.W,b.H),"mode slots collide");
            foreach(var r in new[]{a,b})Check(r.W>=65&&r.H>=23&&r.X>=0&&r.X+r.W<=w&&r.Y>=0&&r.Y+r.H<=h&&
                !Hit(r,40*s,h-169*s,220*s,125*s)&&!Hit(r,w-300*s,h-120*s,264*s,48*s),"menu interferes with real aim/retry/reroll "+w);
        }
    }
    static void Main()
    {
        EntryAndFiles();Rectangles();uint seed=41;
        for(int i=0;i<128;i++){Seed(seed,i);seed=unchecked(seed*1664525u+1013904223u);}
        firstTimes.Sort();lessonTimes.Sort();repeatTimes.Sort();pendingTimes.Sort();
        Console.WriteLine($"Measured cases: first brace {late}; first Core {alreadyCore}; improved manual paths {further}; double lamps {secondSeam}; tips {tips}.");
        Check(matches>=400&&unchanged==128&&openedBrace>=110&&core>=32&&tips==128&&offers==128&&further>=96,"weak opening test");
        Check(pendingTimes.Count==257&&pendingTimes[pendingTimes.Count/2]<12&&oldMenuOverlaps>0,"opening cue did not reduce wait");
        Console.WriteLine($"Pending bonus anchored to two actual open slabs after median {pendingTimes[pendingTimes.Count/2]:F2}s; median settled receipt at {firstTimes[64]:F2}s. Interrupted passage paid zero; old mode strip overlapped aim/retry controls on {oldMenuOverlaps}/9 example windows, new strip on 0/9.");
        Console.WriteLine($"PASS 128 towers; {late}/128 centred openings stopped on first brace, {offers} actual early part/reaim decisions, {openedBrace} manual lamp-guided paths cleared first brace. Median first receipt {firstTimes[64]:F2}s; median through three completed attempts {lessonTimes[64]:F2}s (solver wall time excluding reading). {matches} paired runs, {consumed} identical contacts/payments against existing explicit campaign. {unchanged} retries +0; {avoided} avoided accidental buys, {core} Core contacts. Six mode transitions plus V1 disk reopen, isolation, bad save, 9 displays. No native Player.");
    }
}
namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        readonly struct Mount {public readonly string Name;public Mount(string name,float x=0,float y=0,float z=0){Name=name;}}
    }
}

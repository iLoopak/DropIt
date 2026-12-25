using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static class CoreFirstContactPreviewAudit
{
    const ulong Shells=3839;
    static readonly string[] Args={"DropIt","-campaignSlice",CampaignWalletEntry.Flag,
        Core51PublicEntry.Flag,Core51PublicEntry.CopyFlag,CoreFirstContactGate.Flag};
    static readonly string[] NoArt=Args.Where(arg=>arg!=CoreFirstContactGate.Flag).ToArray();
    const string Quote="Game/Assets/DropIt/Resources/DropIt/Core51/PublicPlaytest-v1.txt";
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new InvalidOperationException(message);}
    static TowerStack Tower()=>CampaignFull.Build(41,Shells,true,true,true,true);

    static Core51Outcome Play(Fall f,Core51Pilot pilot,EconomyFlow w,double x,
        out CampaignCoreHit? actual,out EconomyFinish finished)
    {
        f.Aim(x);Check(f.Release(),"real ordinary release");
        w.Begin(f);var journal=new CampaignRun();journal.Begin(f,false);
        for(int tick=0;f.State==Fall.Phase.Falling&&tick<60*700;tick++)
        {f.Tick(1d/60);journal.Observe(f);}
        Check(f.State==Fall.Phase.Stopped,"authentic stop");
        actual=journal.TakeCore(out var hit)?hit:null;
        if(actual.HasValue)Check(pilot.AttachCore(pilot.ActiveRun,f,hit),"resolved by public authority");
        finished=w.Finish(f);
        return pilot.TakeOutcome();
    }
    static string Snapshot(Fall f,Core51Pilot pilot,EconomyFlow flow,Core51Outcome result,EconomyFinish finish)
    {
        var c=flow.Profile.Receipt;
        var line=FormattableString.Invariant(
            $"rank={f.StopFloor};x={f.X:F3};depth={f.Depth:F8};opens={f.OpenedCount};contacts={f.Count};credit={c.Credited};credits={flow.Profile.Balance};quote={pilot.Quote};seen={pilot.Seen};owned={pilot.Owned};equipped={pilot.Equipped};win={pilot.Won};outcome={result};finish={finish}");
        // Include actual route/times, not only the endpoint, when comparing variants.
        return line+"|"+string.Join(",",f.Events.Take(f.Count).Select(h=>FormattableString.Invariant(
            $"{h.Storey}/{h.X:R}/{h.Time:R}/{h.Open}/{h.Bypassed}/{h.IsCoreTarget}")));
    }
    static List<string> Trace(string path,string[] arg,bool validatesArt)
    {
        var tower=Tower();var f=new Fall();
        Check(f.SetStack(tower,false),"actual campaign");
        var pilot=Core51PublicEntry.Open(arg,true,true,false,f,()=>File.ReadAllText(Quote),()=>path).Pilot;
        Check(pilot!=null&&pilot.Available&&!pilot.Owned,"independent authorized empty public pilot");
        var w=new EconomyFlow(pilot);
        var gate=CoreFirstContactGate.Requested(arg,pilot.Available,true,false)&&validatesArt?
            new CoreFirstContactGate():null;
        var list=new List<string>();
        var shallow=Play(f,pilot,w,-2.4,out var noHit,out var finish);
        Check(!noHit.HasValue&&shallow==Core51Outcome.None&&f.Depth==18&&!pilot.Seen,"intro is not reveal");
        Check(gate?.AtContact(f,w.Profile.Receipt.Attempt)!=true,"no art after above-ground stop");
        list.Add(Snapshot(f,pilot,w,shallow,finish));

        var first=Play(f,pilot,w,tower.CertifiedX,out var hit,out finish);
        var plan=tower.Campaign;
        Check(hit.HasValue&&first==Core51Outcome.Reveal&&pilot.Seen&&!pilot.Owned&&!pilot.Won&&
            f.Events[f.Count-2].Storey==plan.CoreCeiling&&f.Events[f.Count-2].Open&&
            f.IsOpen(plan.CoreCeiling)&&!f.IsOpen(plan.Core)&&f.Events[f.Count-1].IsCoreTarget&&
            f.Bottom==plan.SurfaceY(plan.Core,f.X)&&Math.Abs(f.Depth-2290.048274400)<.00001,"physical cap and locked first contact");
        if(gate!=null)
        {
            var h=hit.Value;
            long attempt=w.Profile.Receipt.Attempt;
            var inaccurate=new CampaignCoreHit(h.Seed,h.Storey,h.X+.03,h.DepthMetres,false);
            var untrusted=new CampaignCoreHit(h.Seed,h.Storey,h.X,h.DepthMetres,true);
            Check(!gate.Accept(first,f,inaccurate,attempt)&&!gate.Accept(first,f,untrusted,attempt),"wrong lane/proof never plays");
            foreach(var verdict in new[]{Core51Outcome.None,Core51Outcome.Remind,Core51Outcome.Win,Core51Outcome.AlreadyWon})
                Check(!gate.Accept(verdict,f,h,attempt),"non-Reveal result is never a presentation mark");
            Check(!gate.Accept(first,f,h,0)&&gate.Accept(first,f,h,attempt)&&gate.Rank==381&&gate.AtContact(f,attempt),"first committed reveal arms only now");
            Check(!gate.Settled(f,0,attempt)&&!gate.Settled(f,.459,attempt)&&gate.Settled(f,.46,attempt)&&gate.Settled(f,3.8,attempt)&&
                !gate.Settled(f,double.NaN,attempt)&&!gate.Settled(f,double.PositiveInfinity,attempt),"settled static print, not a blocking timer");
            Check(!gate.Accept(first,f,h,attempt),"no repeated gate calls in same slot");
            var other=new Fall();Check(other.SetStack(Tower(),false)&&!gate.AtContact(other,attempt),"other plan/case absent");
        }
        list.Add(Snapshot(f,pilot,w,first,finish));

        var repeat=Play(f,pilot,w,tower.CertifiedX,out hit,out finish);
        Check(hit.HasValue&&repeat==Core51Outcome.Remind&&!pilot.Owned&&!pilot.Won&&w.Profile.Receipt.Credited==0,
            "unbought repeat has no cue/no extra credit");
        if(gate!=null)
        { Check(!gate.AtContact(f,w.Profile.Receipt.Attempt)&&!gate.Accept(repeat,f,hit.Value,w.Profile.Receipt.Attempt),"old stop can't leak to new attempt");gate.Clear(); }
        list.Add(Snapshot(f,pilot,w,repeat,finish));
        Check(pilot.BuyCore()==EconomyPurchase.Bought&&pilot.Equipped,"actual #51 purchase unchanged");
        var win=Play(f,pilot,w,tower.CertifiedX,out hit,out finish);
        Check(hit.HasValue&&win==Core51Outcome.Win&&pilot.Won&&w.Profile.Receipt.Credited==0,
            "owned/active real second endpoint wins exactly once");
        Check(gate==null||!gate.Accept(win,f,hit.Value,w.Profile.Receipt.Attempt),"winning cutscene kept, presentation not armed");
        list.Add(Snapshot(f,pilot,w,win,finish));
        var after=Play(f,pilot,w,tower.CertifiedX,out hit,out finish);
        Check(after==Core51Outcome.AlreadyWon&&hit.HasValue&&w.Profile.Receipt.Credited==0&&
            (gate==null||!gate.Accept(after,f,hit.Value,w.Profile.Receipt.Attempt)),"post-win attempts stay stock");
        list.Add(Snapshot(f,pilot,w,after,finish));
        return list;
    }
    static bool ExactViewport(double aspect,double extraPan=0)
    {
        // Eight corners of the measured CT_Core art envelope in the unchanged
        // Miniature.Track(.46 s) lens, exact seed 41 stop and yaw/pitch.
        double az=9*Math.PI/180,p=4*Math.PI/180;
        double rx=Math.Cos(az),rz=Math.Sin(az),ux=-Math.Sin(az)*Math.Sin(p),
            uy=Math.Cos(p),uz=Math.Cos(az)*Math.Sin(p);
        double h=Math.Max(6.65,7.4/Math.Max(.85,aspect)),w=aspect*h;
        double focus=1.9517255997975553-.70+3.7+extraPan;
        double my=(CampaignCoreShape.CentreY-focus)*uy;
        double ex=rx*CampaignCoreShape.RadiusX+rz*CampaignCoreShape.RadiusZ;
        double ey=Math.Abs(ux)*CampaignCoreShape.RadiusX+uy*CampaignCoreShape.RadiusY+uz*CampaignCoreShape.RadiusZ;
        return CoreFirstContactGate.Fits(aspect,.5-ex/(2*w),.5+(my-ey)/(2*h),.5+ex/(2*w),.5+(my+ey)/(2*h));
    }
    static void Main()
    {
        Check(CoreFirstContactGate.Requested(Args,true,true,false),"explicit active real campaign scope");
        Check(!CoreFirstContactGate.Requested(NoArt,true,true,false)&&
            !CoreFirstContactGate.Requested(Args,false,true,false)&&
            !CoreFirstContactGate.Requested(Args,true,false,false)&&
            !CoreFirstContactGate.Requested(Args,true,true,true)&&
            !CoreFirstContactGate.Requested(null,true,true,false),"off, absent scope, regular, Service/DEV/proof, absent args");
        Check(CoreFirstContactGate.Fits(16.0/9,.30,.12,.70,.38)&&CoreFirstContactGate.Fits(4.0/3,.21,.10,.79,.38)&&
            CoreFirstContactGate.Fits(21.0/9,.36,.12,.64,.42),"safe standard/square-ish/ultrawide viewport projections");
        Check(!CoreFirstContactGate.Fits(.7,.30,.12,.70,.38)&&!CoreFirstContactGate.Fits(2.76,.30,.12,.70,.38)&&
            !CoreFirstContactGate.Fits(16.0/9,.030,.12,.63,.38)&&
            !CoreFirstContactGate.Fits(16.0/9,.30,.009,.70,.38)&&
            !CoreFirstContactGate.Fits(16.0/9,.30,.12,.98,.38)&&
            !CoreFirstContactGate.Fits(16.0/9,double.NaN,.12,.70,.38),"unsafe edges, aspect/NaN retain stock");
        Check(ExactViewport(16.0/9)&&ExactViewport(4.0/3)&&ExactViewport(21.0/9),
            "actual eight-corner settled core fits standard desktop lenses without panning");
        Check(!ExactViewport(16.0/9,.3)&&!ExactViewport(.62)&&!ExactViewport(3.1),
            "unsafe cropped monitor and independent lens pan fall back to stock");
        var d=Path.Combine(Path.GetTempPath(),"dropit-core-art-audit-"+Guid.NewGuid().ToString("N"));
        try
        {
            var a=Trace(Path.Combine(d,"A-no-flag"),NoArt,true);
            var b=Trace(Path.Combine(d,"B-art"),Args,true);
            var fallback=Trace(Path.Combine(d,"C-missing-art"),Args,false);
            Check(a.SequenceEqual(b)&&b.SequenceEqual(fallback),"exact route, receipt, debit and authority identical in A/B/fallback");
            foreach(var take in b)Console.WriteLine(take.Split('|')[0]);
        }
        finally{if(Directory.Exists(d))Directory.Delete(d,true);}
        Console.WriteLine($"PASS CoreFirstContact {checks} checks (real offline solver/public ledger, no Unity renderer)");
    }
}

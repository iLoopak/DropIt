using System;
using System.Linq;
using DropIt;

internal static class CampaignMantleContactAudit
{
    static double minLead=1,maxLead=0;
    static int checks,flights,contacts,receipts,openCore;
    static void Check(bool yes,string what){checks++;if(!yes)throw new InvalidOperationException(what);}
    static void Geometry(MantleContactPreview.Room r)
    {
        var b=r.Part(0);var c=r.Part(1);
        Check(Math.Abs(b.Inner(r.Side)-r.Side*r.Seam-MantleContactPreview.HalfWasher)<1e-10,"not same mesh plane");
        Check(b.Top==c.Top&&Math.Abs(Math.Abs(b.X-c.X)-b.W)<1e-10,
            "fracture halves must touch intact");
        Check(Math.Abs(b.Top-(r.Form==0?1.92:1.68))<1e-10,"wrong layout");
        for(int p=0;p<4;p++)
        for(int tick=0;tick<=24;tick++)
        {
            double age=tick==0?-1:tick/48d;
            var pose=r.Pose(p,age,out double angle);
            double a=angle*Math.PI/180;
            double rx=(Math.Abs(Math.Cos(a))*pose.W+Math.Abs(Math.Sin(a))*pose.H)*.5;
            double ry=(Math.Abs(Math.Sin(a))*pose.W+Math.Abs(Math.Cos(a))*pose.H)*.5;
            Check(Math.Abs(pose.X)+rx<=5.4&&pose.Y-ry>.009&&pose.Y+ry<3.4&&
                pose.Z-pose.D*.5>-1.30&&pose.Z+pose.D*.5<1.24,"escaped bay or entered rear mounts");
            if(p>=2)
                Check(!pose.Touches(r.HitAim)&&!pose.Touches(r.ClearAim),"frame became phantom contact");
        }
        Check(r.Pose(1,.48,out var roll).Z-r.Pose(0,.48,out _).Z>=1.2&&Math.Abs(roll)==72,
            "split not visible in pose");
    }

    static void Fly(TowerStack tower,MantleContactPreview.Room[] plan,double x,bool hit,double dt,bool repeat)
    {
        var a=new Fall();var b=new Fall();
        var coreA=new CampaignRun();var coreB=new CampaignRun();
        Check(a.SetStack(tower)&&b.SetStack(tower),"live stack");
        var watcher=new MantleContactPreview(b);
        var wallet=new CampaignWalletState();var ordinary=new CampaignWalletState();
        for(int n=0;n<(repeat?2:1);n++)
        {
            if(n==0){a.Aim(x);b.Aim(x);}
            Check(n==0?a.Release()&&b.Release():a.Retry()&&b.Retry(),"launch");
            watcher.Begin();coreA.Begin(a,false);coreB.Begin(b,false);
            Check(plan.All(r=>watcher.Hit(r.Rank)<0),"stale hit on reuse");
            for(int i=0;i<150000&&a.State!=Fall.Phase.Stopped;i++){double step=i%19==0?.183:dt;a.Tick(step);b.Tick(step);coreA.Observe(a);coreB.Observe(b);}
            Check(a.State==Fall.Phase.Stopped&&a.State==b.State&&a.StopFloor==b.StopFloor&&
                a.Count==b.Count&&a.Time==b.Time&&a.Bottom==b.Bottom&&a.X==b.X&&a.OpenedCount==b.OpenedCount&&
                a.Charge==b.Charge&&CampaignDecor.Signature(a)==CampaignDecor.Signature(b),"stock solver changed");
            for(int i=0;i<a.Count;i++)Check(a.Events[i].Equals(b.Events[i]),"individual impacts changed");
            foreach(var r in plan)
            {
                double time=watcher.Hit(r.Rank);
                var slab=b.Events.Take(b.Count).Single(e=>e.Storey==r.Rank&&!e.IsFixture);
                Check(slab.Open&&(time>=0)==hit&&(!hit||time<slab.Time),"wrong frozen hit or phantom hit");
                if(hit&&r.Form==1)
                {minLead=Math.Min(minLead,slab.Time-time);maxLead=Math.Max(maxLead,slab.Time-time);
                    Check((slab.Time-time)>=.20&&(slab.Time-time)<=.25,
                        $"raised lip outside sweep lead target: {slab.Time-time:R}");
                }
            }
            Check(CampaignCredits.Evidence(a,out var ar,out var money),"stock evidence");
            Check(CampaignCredits.Evidence(b,out var br,out var moneyB)&&ar==br&&money==moneyB,"evidence changed");
            ordinary=CampaignCredits.Settle(ordinary,(uint)n+1,ar,money);
            wallet=CampaignCredits.Settle(wallet,(uint)n+1,br,moneyB);
            Check(wallet.Valid&&wallet.Same(ordinary)&&(n==0||wallet.Receipt.Credited==0),"settlement or repeat changed");
            flights++;contacts+=a.Count;receipts+=2;
            bool reached=coreA.TakeCore(out var ha);
            Check(reached==coreB.TakeCore(out var hb)&&ha.Equals(hb),"actual native-independent Core witness changed");
            if(reached)openCore++;
        }
    }

    public static void Main()
    {

        Check(MantleContactPreview.Enabled(true,false,false,false,false,TowerRecipe.CampaignSlice,false),"campaign default off");
        Check(!MantleContactPreview.Enabled(false,false,false,false,false,TowerRecipe.MixedResidential,false),"Mixed24 changed");
        Check(!MantleContactPreview.Enabled(true,false,false,false,false,TowerRecipe.CampaignRelay,true),"Relay inherited straight lane planner");
        Check(!MantleContactPreview.Enabled(true,true,false,false,false,TowerRecipe.CampaignSlice,true),"micro inherited");
        Check(!MantleContactPreview.Enabled(true,false,true,true,false,TowerRecipe.CampaignSlice,true),"proof inherited");
        Check(!MantleContactPreview.Enabled(true,false,true,false,false,TowerRecipe.CampaignSlice,false)&&
            MantleContactPreview.Enabled(true,false,true,false,false,TowerRecipe.CampaignSlice,true),"diagnostic flags");
        const ulong shells=3839;
        var micro=CampaignComposer.Build(42,shells,true,true,true,true);
        Check(MantleContactPreview.Plan(null).Length==0&&MantleContactPreview.Plan(micro).Length==0,"micro inherited");
        int eligible=0,eligibleNegative=0;
        for(int i=0;i<512;i++)
        {
            uint seed=i==0?CampaignComposer.StarterSeed:unchecked(0x129faf3du+2654435761u*(uint)i);
            var t=CampaignFull.Build(seed,shells,true,true,true,true);
            var plan=MantleContactPreview.Plan(t);
            if(plan.Length==0)continue;
            eligible++;if(plan[0].Side<0)eligibleNegative++;
            Check(plan.Length==2&&plan[0].Rank+3<=plan[1].Rank&&
                plan[0].HitAim==plan[1].HitAim&&plan[0].ClearAim==plan[1].ClearAim,"pacing");
            foreach(var r in plan)Geometry(r);
            double dt=1d/new[]{15,20,60,144}[i%4];
            foreach(double drift in new[]{-MantleContactPreview.Margin,0,MantleContactPreview.Margin})
            {
                Fly(t,plan,plan[0].HitAim+drift,true,dt,i%8==0&&drift==0);
                Fly(t,plan,plan[0].ClearAim+drift,false,dt,i%8==0&&drift==0);
            }
            if(i<10)Console.WriteLine(FormattableString.Invariant(
                $"seed={seed} ranks={plan[0].Rank}/{plan[1].Rank} hit={plan[0].HitAim:F3} clear={plan[0].ClearAim:F3}"));
        }
        Check(eligible>=350&&eligibleNegative>0&&eligibleNegative<eligible&&openCore>0,"not enough witnessed variants");
        Console.WriteLine($"Actual sweep lead: {minLead:F6}s to {maxLead:F6}s");
        Console.WriteLine($"PASS {eligible}/512 seeded runs offered both layouts, {eligibleNegative} mirrored; {flights} real solver A/B flights, {contacts} exact impacts, {receipts} receipts, {openCore} matched actual Core witnesses, {checks} assertions. No Unity rendering.");
    }
}

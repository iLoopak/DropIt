using System;
using DropIt;

internal static class RevizorDebriefAudit
{
    static int checks, shown, hidden;
    static void Check(bool good,string label){checks++;if(!good)throw new InvalidOperationException(label);}
    static bool Close(float a,float b)=>Math.Abs(a-b)<.003f;
    static float Scale(float width,float height)=>(float)(Math.Pow(width/1440,.6)*Math.Pow(height/900,.4));
    static DebriefScreenRect Paper(in DebriefScreenRect c,float h,float scale)
        =>new(c.Right-384*scale,c.Top-(186+h)*scale,c.Right-36*scale,c.Top-186*scale);

    static bool Fit(in DebriefScreenRect canvas,in DebriefScreenRect safe,float h,out DebriefScreenRect p)
        =>DebriefArtPolicy.TryPlace(canvas,safe,Paper(canvas,h,Scale(canvas.Width,canvas.Height)),
            Scale(canvas.Width,canvas.Height),out p);

    static void Layout()
    {
        var c=new DebriefScreenRect(0,0,1440,900);
        Check(Fit(c,c,279,out var p)&&Close(p.Left,1141.2857f)&&Close(p.Right,1318.7143f)&&
            Close(p.Bottom,216)&&Close(p.Top,423),"1440×900 stock, two-line genuine receipt");
        Print("1440×900 / compact positive",p);
        Check(Fit(c,c,303,out p)&&Close(p.Left,1151.5714f)&&Close(p.Right,1308.4286f)&&
            Close(p.Bottom,216)&&Close(p.Top,399),"zero Cr exception row makes art shorter, not invisible");
        Print("1440×900 / genuine +0 Cr",p);
        Check(!p.Overlaps(Paper(c,303,1))&&!p.Overlaps(new DebriefScreenRect(1140,143,1404,200))&&
            !p.Overlaps(new DebriefScreenRect(200,218,1035,710)),
            "no paper, spent-charge card, or exact reserved landing corridor overlap");
        Check(!Fit(c,c,357,out _),"tall receipt takes precedence");
        Check(!Fit(c,new DebriefScreenRect(80,0,1390,900),279,out _),"unsafe receipt on right inset");
        Check(!Fit(c,new DebriefScreenRect(0,300,1440,900),279,out _),"bottom cut cannot cover control reserve");
        var c2=new DebriefScreenRect(0,0,1920,1080);
        Check(Fit(c2,c2,303,out p),"full-HD landscape genuine +0 Cr fits");
        Print("1920×1080 / genuine +0 Cr",p);
        var c3=new DebriefScreenRect(0,0,1280,720);
        Check(!Fit(c3,c3,303,out _)&&!Fit(c3,c3,279,out _),"720p too tight; preserve live receipt untouched");
        var c4=new DebriefScreenRect(0,0,640,480);
        Check(!Fit(c4,c4,279,out _),"compact viewport hides art");
        var nan=new DebriefScreenRect(0,0,float.NaN,900);
        Check(!DebriefArtPolicy.TryPlace(nan,c,Paper(c,279,1),1,out _)&&
            !DebriefArtPolicy.TryPlace(c,c,Paper(c,279,1),float.PositiveInfinity,out _),"invalid surface/scale fail closed");
        var shifted=new DebriefScreenRect(91,34,1531,934);
        Check(Fit(shifted,shifted,303,out p)&&Close(p.Left,1242.5714f)&&Close(p.Bottom,250),
            "camera viewport offset uses its actual screen rectangle");

        var random=new Random(867);
        for(int i=0;i<1300;i++)
        {
            int w=random.Next(440,3600),h=random.Next(420,2100),x=random.Next(0,90),y=random.Next(0,90);
            c=new DebriefScreenRect(x,y,x+w,y+h);
            var safe=new DebriefScreenRect(x+random.Next(0,110),y+random.Next(0,110),x+w-random.Next(0,75),y+h-random.Next(0,85));
            float k=Scale(w,h);
            var ledger=Paper(c,random.Next(279,382),k);
            if(!DebriefArtPolicy.TryPlace(c,safe,ledger,k,out p)){hidden++;continue;}
            shown++;
            var (artWidth,artHeight)=(p.Width,p.Height);
            double frameRight=Math.Min(x+w*.840,c.Right-405*k); // LandingFrame's reserved corridor
            Check(c.Contains(p)&&safe.Contains(p)&&ledger.Left<=p.Left&&p.Right<=ledger.Right&&
                p.Left>frameRight&&p.Top<ledger.Bottom&&!p.Overlaps(ledger)&&p.Bottom>=c.Bottom+216*k-.001f&&
                Close(artWidth/artHeight,DebriefArtPolicy.Aspect),"safe and undeformed across active viewports");
        }
        Check(shown>75&&hidden>400,"exercise both placement and intentional fallback");
    }

    static void Print(string title,in DebriefScreenRect r)
        =>Console.WriteLine($"{title}: x={r.Left:0.0}..{r.Right:0.0}, y={r.Bottom:0.0}..{r.Top:0.0} bottom-origin");

    sealed class Memory : ICampaignWalletStore
    {
        public CampaignWalletState State;
        public int Writes;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState old,in CampaignWalletState next)
        {
            if(!old.Same(State)||!next.Valid||next.Revision!=old.Revision+1)return false;
            State=next;Writes++;return true;
        }
    }

    static void Stop(Fall f)
    {
        for(int i=0;i<18000&&f.State==Fall.Phase.Falling;i++)f.Tick(1d/30);
        Check(f.State==Fall.Phase.Stopped&&f.Count>0,"physical collision stream, not a forged receipt");
    }

    static void LiveReceipt()
    {
        string flag=DebriefArtPolicy.Flag;
        Check(DebriefArtPolicy.Requested(true,new[]{flag})&&!DebriefArtPolicy.Requested(false,new[]{flag})&&
            !DebriefArtPolicy.Requested(true,new[]{flag+"=true","-campaignSlice"})&&
            !DebriefArtPolicy.Requested(true,null),"explicit standalone campaign art only");
        var f=new Fall();
        Check(f.SetStack(CampaignFull.Build(41,3839,true,true,true,true)),"actual campaign stack");
        string[] live={"dropit","-campaignSlice",CampaignWalletEntry.Flag,flag};
        Check(CampaignWalletEntry.Allows(live,true,true,false,f)&&
            !CampaignWalletEntry.Allows(live,false,true,false,f)&&
            !CampaignWalletEntry.Allows(live,true,true,true,f)&&
            !CampaignWalletEntry.Allows(new[]{"-campaignSlice",flag},true,true,false,f),"real existing wallet entry stays authoritative");
        var mem=new Memory();var money=new EconomyFlow(new CampaignWallet(mem));
        f.Aim(-2.4);Check(f.Release(),"actual roof release");
        money.Begin(f);
        Check(!DebriefArtPolicy.Eligible(money.Profile.Receipt,money.Profile.Warmup)&&money.LastFinish==EconomyFinish.None,
            "no art from initialization or in-flight state");
        Stop(f);
        Check(money.Finish(f)==EconomyFinish.Paid&&money.Profile.Receipt.Credited==8&&money.Profile.Warmup&&
            !DebriefArtPolicy.Eligible(money.Profile.Receipt,money.Profile.Warmup),"actual introductory +8 receipt left untouched");
        Check(f.Retry(),"launch real retry");
        money.Begin(f);Stop(f);
        Check(money.Finish(f)==EconomyFinish.Paid,"ordinary settled retry");
        var receipt=money.Profile.Receipt;
        Check(receipt.Total==0&&receipt.Credited==0&&mem.Writes==2&&
            DebriefArtPolicy.Eligible(receipt,money.Profile.Warmup),"genuine ordinary +0 should show art");
        Check(!DebriefArtPolicy.Eligible(receipt,false)&&!DebriefArtPolicy.Eligible(default,true),
            "no before-intro or missing serial");
        Check(money.Finish(f)==EconomyFinish.None&&mem.Writes==2,"no duplicate settlement or presenter side effect");

        Check(f.Retry(),"actual third release");money.Begin(f);money.Cancel();Stop(f);
        Check(money.Finish(f)==EconomyFinish.None&&money.LastFinish==EconomyFinish.None&&
            money.Profile.Receipt.Attempt==receipt.Attempt&&mem.Writes==2,
            "abort preserves historical receipt but current LastFinish never presents it");
        var restarted=new EconomyFlow(new CampaignWallet(mem));
        Check(restarted.Profile.Receipt.Attempt==receipt.Attempt&&restarted.LastFinish==EconomyFinish.None,
            "loading historical receipt must not show it");
    }

    static void Motion()
    {
        var reveal=new DebriefArtReveal();
        Check(reveal.Show(0,7,false)==0,"missing attempt not staged");
        Check(Close(reveal.Show(3,8,false),.42f)&&Close(reveal.Show(3,8.08,false),.71f)&&
            Close(reveal.Show(3,8.18,false),1),"short linear opacity, no delay/transform");
        reveal.Hide();Check(reveal.Show(3,10,false)==1,"reopen same settled attempt without fade replay");
        Check(Close(reveal.Show(4,11,false),.42f),"next genuine receipt gets a reveal");
        reveal.Hide();Check(reveal.Show(4,11.02,false)==1,"dismiss mid-fade resumes settled");
        Check(reveal.Show(5,12,true)==1&&reveal.Show(5,12.01,false)==1,"reduced motion is a direct cut");
        Check(reveal.Show(4,12.02,false)==0&&reveal.Show(6,double.NaN,false)==0,"stale/broken clock does not cue");
    }

    public static void Main()
    {
        Layout();LiveReceipt();Motion();
        Console.WriteLine($"PASS Revizor debrief: {checks} assertions; {shown} fit / {hidden} deliberately hidden samples; no Unity.");
    }
}

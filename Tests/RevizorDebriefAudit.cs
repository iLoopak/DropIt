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

    static bool Peek(in DebriefScreenRect canvas,in DebriefScreenRect safe,float h,out DebriefScreenRect stock,
        out DebriefScreenRect art,out float move,float slide=0)
    {
        float k=Scale(canvas.Width,canvas.Height);
        stock=Paper(canvas,h,k).Move(0,slide*k);
        return DebriefArtPolicy.TryPeek(canvas,safe,stock,k,out art,out move);
    }

    static void CheckPeek(in DebriefScreenRect canvas,in DebriefScreenRect safe,
        in DebriefScreenRect stock,in DebriefScreenRect art,float move)
    {
        float k=Scale(canvas.Width,canvas.Height);
        var paper=stock.Move(0,-move);
        var shadow=paper.Move(3*k,-4*k);
        var header=new DebriefScreenRect(stock.Left,canvas.Top-174*k,stock.Right,canvas.Top-121*k);
        var toggles=new DebriefScreenRect(canvas.Right-271*k,canvas.Top-110*k,canvas.Right-36*k,canvas.Top-31*k);
        var charge=new DebriefScreenRect(canvas.Right-300*k,canvas.Bottom+143*k,stock.Right,canvas.Bottom+200*k);
        var retry=new DebriefScreenRect(charge.Left,canvas.Bottom+72*k,charge.Right,canvas.Bottom+120*k);
        var usable=canvas.Intersect(safe);
        // Actual issuer starts at 14pt; # serial and depth at 80pt; live totals,
        // amount rows and total stamp occupy the rest without resizing.
        var body=new DebriefScreenRect(paper.Left+20*k,paper.Bottom+6*k,paper.Right-20*k,paper.Top-14*k);
        var serial=new DebriefScreenRect(body.Left,paper.Top-104*k,body.Right,paper.Top-80*k);
        var plan=LandingFrame.Choose(2,381,1,5,false,Fall.SlabY(2),Fall.Spacing,canvas.Width/canvas.Height);
        float squeeze=MathF.Min(.84f,1-405*k/canvas.Width);
        float right=canvas.Left+canvas.Width*(plan.Valid?(float)plan.SafeRight:squeeze);
        Check(usable.Contains(paper)&&usable.Contains(shadow)&&usable.Contains(art)&&
            paper.Contains(body)&&paper.Contains(serial)&&!art.Overlaps(body)&&!art.Overlaps(serial)&&
            MathF.Abs(paper.Width-stock.Width)<.002f&&MathF.Abs(paper.Height-stock.Height)<.002f,
            "issuer, case/number, depth, lines and totals stay fully within the actual unchanged sheet");
        Check(art.Overlaps(paper)&&Close(paper.Top-art.Bottom,9*k)&&
            Close(art.Width/art.Height,DebriefArtPolicy.Aspect*DebriefArtPolicy.PeekWidth/DebriefArtPolicy.PeekHeight),
            "crop is undeformed and joins the real jagged paper before ink starts");
        Check(!paper.Overlaps(charge)&&!shadow.Overlaps(charge)&&!paper.Overlaps(retry)&&!art.Overlaps(header)&&
            !art.Overlaps(toggles)&&!paper.Overlaps(header)&&art.Left>right&&art.Left>=paper.Left&&art.Right<=paper.Right&&
            move>=112&&move<=140&&shadow.Bottom>=canvas.Bottom+216*k-.001f,
            "fixed F1/F2 / yellow Dílna / bottom controls and real landing corridor all clear");
    }

    static void PeekLayout()
    {
        var c=new DebriefScreenRect(0,0,1440,900);
        Check(Peek(c,c,303,out var stock,out var art,out float move)&&Close(move,122)&&Close(art.Top,714)&&
            Close(art.Bottom,583),"signed 1440×900 zero-Cr witness layout translated precisely");
        Print("1440×900 / peek crop",art);Print("1440×900 / ink stock",stock.Move(0,-move));
        CheckPeek(c,c,stock,art,move);
        Check(Peek(c,c,303,out stock,out art,out move,7)&&Close(art.Top,721),"first 7pt receipt feed below Dílna");
        CheckPeek(c,c,stock,art,move);
        // Largest real ordinary campaign positive receipt has four rows, 331 units.
        Check(Peek(c,c,331,out stock,out art,out move),"risk + ground and standard item rows all fit");
        CheckPeek(c,c,stock,art,move);
        Check(Peek(c,c,357,out stock,out art,out move),"extra positive row still safe");
        CheckPeek(c,c,stock,art,move);
        Check(!Peek(c,c,383,out _,out _,out float emptyShift)&&emptyShift==0&&!Fit(c,c,383,out _),
            "maximum possible stock and bottom controls get priority over art");
        var fhd=new DebriefScreenRect(0,0,1920,1080);
        Check(Peek(fhd,fhd,303,out stock,out art,out move)&&Close(move,140),"Full HD cap is in physical pixels");
        Print("1920×1080 / peek crop",art);Print("1920×1080 / ink stock",stock.Move(0,-move));
        CheckPeek(fhd,fhd,stock,art,move);
        Check(Peek(fhd,fhd,331,out stock,out art,out move)&&move<140&&move>=112,"Full HD tall detail shrinks just enough");
        CheckPeek(fhd,fhd,stock,art,move);
        var inset=new DebriefScreenRect(44,14,1414,858);
        Check(Peek(c,inset,303,out stock,out art,out move),"safe device inset leaves room");
        CheckPeek(c,inset,stock,art,move);
        var divider=new DebriefScreenRect(137,58,1577,958);
        Check(Peek(divider,divider,303,out stock,out art,out move)&&Close(art.Top,772),
            "a nonzero viewport/divider origin moves both pieces equally");
        CheckPeek(divider,divider,stock,art,move);
        Check(!Peek(c,new DebriefScreenRect(0,0,1406,900),303,out _,out _,out _)&&
            Fit(c,new DebriefScreenRect(0,0,1406,900),303,out _),"if shadow exceeds safe right the old below layout survives");
        Check(!Peek(c,new DebriefScreenRect(0,0,1440,708),303,out _,out _,out _)&&
            !Fit(c,new DebriefScreenRect(0,0,1440,708),303,out _),"safe top excludes both, only stock is untouched");
        var p720=new DebriefScreenRect(0,0,1280,720);
        Check(!Peek(p720,p720,303,out _,out _,out move)&&move==0&&!Fit(p720,p720,303,out _),"720p keeps clean paper-only");
        var p480=new DebriefScreenRect(0,0,640,480);
        Check(!Peek(p480,p480,303,out _,out _,out move)&&move==0,"compact leaves receipt unchanged");
        Check(!DebriefArtPolicy.TryPeek(c,c,Paper(c,303,1),float.NaN,out _,out _),"invalid scale fails closed");

        var random=new Random(187059);
        int accepted=0,below=0,neither=0;
        for(int i=0;i<1600;i++)
        {
            int w=random.Next(440,3400),h=random.Next(420,1980),x=random.Next(0,97),y=random.Next(0,89);
            c=new DebriefScreenRect(x,y,x+w,y+h);
            float railInset=i%5==0?35*Scale(w,h):random.Next(0,58); // paper fits; its 3pt shadow may not
            var usable=new DebriefScreenRect(x+random.Next(0,90),y+random.Next(0,85),x+w-railInset,y+h-random.Next(0,64));
            int paperH=random.Next(278,386);
            if(Peek(c,usable,paperH,out stock,out art,out move,random.Next(0,8)))
            {accepted++;CheckPeek(c,usable,stock,art,move);}
            else if(Fit(c,usable,paperH,out _)){below++;Check(move==0,"fallback never moves stock");}
            else {neither++;Check(move==0,"no displaced paper on failure");}
        }
        Console.WriteLine($"PEEK {accepted} above, {below} below (no movement), {neither} hidden across resize/notch/control probes.");
        Check(accepted>150&&below>30&&neither>500,"exercise peek, safe old version, and hidden");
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
        Layout();PeekLayout();LiveReceipt();Motion();
        Console.WriteLine($"PASS Revizor debrief: {checks} assertions; {shown} fit / {hidden} deliberately hidden samples; no Unity.");
    }
}

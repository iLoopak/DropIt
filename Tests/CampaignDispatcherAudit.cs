using System;
using DropIt;

internal static class CampaignDispatcherAudit
{
    const ulong Shells=3839;
    static int checks,falls,entries;
    static void Check(bool yes,string msg)
    {checks++;if(!yes)throw new InvalidOperationException(msg);}

    static void Scope()
    {
        bool Requested(params string[] args)=>CampaignDispatcherCue.Requested(args,false,false);
        const string flag=CampaignDispatcherCue.Flag;
        Check(!Requested("-campaignSlice")&&!Requested(flag)&&!Requested("-campaignSlice",flag+"=true"),
            "absent or lookalike switch shouldn't install");
        Check(Requested("-campaignSlice",flag)&&Requested("-campaignSlice","-campaignWalletPilot",flag),
            "normal full opt-in refused");
        foreach(var bad in new[]{"-layoutSeed","-campaignMicro","-devInfiniteMass","-devBoard","-campaignProof",
            CampaignDispatcherCue.WitnessFlag})
            Check(!Requested("-campaignSlice",flag,bad),"excluded launch: "+bad);
        Check(!CampaignDispatcherCue.Requested(new[]{"-campaignSlice",flag},true,false)&&
            !CampaignDispatcherCue.Requested(new[]{"-campaignSlice",flag},false,true),"no ordinary editor/batch show");
        Check(CampaignDispatcherCue.LineOne+" "+CampaignDispatcherCue.LineTwo==
            "Reklamace věčnosti. Váš pád evidujeme.","caption changed");
    }

    static void Threshold(TowerStack tower)
    {
        var plan=tower.Campaign;
        int n=CampaignDispatcherCue.Room(plan);
        Check(n==345&&CampaignDispatcherCue.Room(null)==-1&&
            CampaignDispatcherCue.Room(CampaignComposer.Build(41,Shells,true,true,true,true).Campaign)==-1,
            "known full bay, no micro furniture cue");
        var longer=new CampaignPlan(new[]{150,1,22,22,28,32,42,55,34,2},2,true);
        Check(CampaignDispatcherCue.Room(longer)==n+6,"absolute floor disguised as authored room lookup");

        double top=Fall.SlabY(n-1),bottom=Fall.SlabY(n);
        bool Cross(double a,double b,bool open=true,double before=1,double after=1.008)=>
            CampaignDispatcherCue.Crossing(n,before,a,after,b,open);
        Check(!Cross(top+.1,top)&&!Cross(top,top)&&!Cross(top+.1,top-.01,false),"touch/closed slab admitted");
        Check(Cross(top,top-.001)&&Cross(top+.1,top-.01),"valid opening is read on a true step");
        Check(!Cross(top-.1,top-.2)&&!Cross(top-.1,top+.1)&&!Cross(top,bottom),"inside/up/other bay");
        Check(!Cross(top,top-.1,before:2,after:1)&&!Cross(top,top-.1,before:2,after:2)&&
            !Cross(double.NaN,top-.1)&&!Cross(top,double.NegativeInfinity),"invalid time or position");
        var tracker=new CampaignDispatcherSweep();
        Check(!tracker.Sample(tower,n,1,top+.01,true),"first sample isn't an arrival");
        var other=CampaignFull.Build(42,Shells,true,true,true,true);
        Check(!tracker.Sample(other,n,1.008,top-.01,true),"layout inheritance");
        Check(!tracker.Sample(other,n,2,top+.01,true)&&!tracker.Sample(other,n,1,top-.01,true),
            "new clock inherits previous run");
    }

    static void Fit()
    {
        Check(CampaignDispatcherCue.Fit(1440,900,0,0,1440,900,308,out var main)&&main.Left==24&&
            main.Width==268&&main.Left+main.Width+16<=308&&main.Bottom>300,"wide safe composition");
        Check(!CampaignDispatcherCue.Fit(640,480,0,0,640,480,118,out _)&&
            !CampaignDispatcherCue.Fit(900,900,0,0,900,900,66,out _),"compact/world crop shouldn't squeeze text");
        Check(!CampaignDispatcherCue.Fit(1440,900,50,0,1440,900,308,out _)&&
            !CampaignDispatcherCue.Fit(1440,900,0,0,1440,900,double.NaN,out _)&&
            !CampaignDispatcherCue.Fit(1440,900,0,0,1450,900,590,out _),"respect safe area and reject invalid projection");
        for(int w=640;w<=2500;w+=31)
        for(int h=480;h<=1620;h+=83)
        for(int left=0;left<=80;left+=20)
        {
            // Orthographic reference incl. different yaw/shake and window cuts.
            double edge=.5*w-((6.83+left*.012)*h/14.88);
            if(!CampaignDispatcherCue.Fit(w,h,left,12,w-4,h-26,edge,out var p))continue;
            Check(p.Left>=left+24&&p.Left+p.Width+16<=edge&&p.Bottom>=36&&
                p.Bottom+p.Height+6<=h-26-95&&p.Width is >=232 and <=268&&p.Width-31>=201,
                "variant overlays shaft or clips text");
        }
    }

    static (ulong trace,int stop,int viewed) Cast(TowerStack tower,double aim,int hz,bool track,bool dev,bool mounted,bool again)
    {
        var f=new Fall();
        Check(f.SetStack(tower,developerMass:dev,allowPickup:false),"course");
        f.Aim(aim);
        int room=CampaignDispatcherCue.Room(tower.Campaign),viewed=0;
        var observer=new CampaignDispatcherSweep();
        bool consumed=false;
        if(track)f.Position+=(time,y)=>
        {
            if(dev||consumed||!observer.Sample(tower,room,time,y,f.IsOpen(room-1))||!mounted)return;
            Check(f.State==Fall.Phase.Falling&&f.IsOpen(room-1)&&!f.IsOpen(room)&&
                Fall.SlabY(room)<y&&y<Fall.SlabY(room-1),"display after real entry but before next slab");
            consumed=true;viewed++;entries++;
        };
        Check(f.Release(),"roof release");
        End();
        int stop=f.StopFloor;
        ulong trace=Signature(f);
        Check(viewed==(track&&!dev&&mounted&&stop>=room?1:0),"unexpected or absent office entry");
        if(again)
        {
            Check(f.Retry(),"real Retry");
            End();
            Check(trace==Signature(f)&&viewed==(track&&!dev&&mounted&&stop>=room?1:0),"retry repeated cue or moved the washer");
        }
        return(trace,stop,viewed);

        void End()
        {
            falls++;
            for(int i=0;i<Math.Ceiling((40+f.MaxDepth*.35)*hz)&&f.State==Fall.Phase.Falling;i++)
                f.Tick(i%83==82?.183:1d/hz);
            Check(f.State==Fall.Phase.Stopped,"physical path didn't end");
        }
    }

    static ulong Signature(Fall f)
    {
        ulong h=0x5eed64666c34dbb7UL;
        void Add(ulong x)=>h=unchecked((h^x)*1099511628211);
        void Number(double a)=>Add((ulong)BitConverter.DoubleToInt64Bits(a));
        Number(f.Depth);Number(f.Time);Number(f.X);Add((uint)f.StopFloor);Add((uint)f.OpenedCount);Add((uint)f.Count);
        for(int i=0;i<f.Count;i++)
        {
            var a=f.Events[i];
            Number(a.Time);Number(a.X);Number(a.Speed);Number(a.Resistance);Number(a.NominalResistance);
            Add((uint)(a.Storey*32+(a.Open?1:0)+(a.IsFixture?2:0)+(a.Bypassed?4:0)+(a.IsCoreTarget?8:0)+(a.Boosted?16:0)));
        }
        return h;
    }

    public static void Main()
    {
        Scope();Fit();
        var witness=CampaignFull.Build(41,Shells,true,true,true,true);
        Threshold(witness);
        var dev=Cast(witness,witness.CertifiedX,60,true,true,true,false);
        var noArt=Cast(witness,witness.CertifiedX,60,true,false,false,false);
        var accepted=Cast(witness,witness.CertifiedX,60,true,false,true,true);
        Check(accepted.viewed==1&&accepted.stop==witness.Campaign.Core&&
            noArt.trace==accepted.trace&&dev.viewed==0&&noArt.viewed==0,"deep run or safe negatives");
        foreach(int hz in new[]{15,30,60,144})
        for(uint seed=41;seed<49;seed++)
        {
            var course=CampaignFull.Build(seed,Shells,true,true,true,true);
            for(int l=0;l<TowerStack.Lanes;l++)
            {
                double x=TowerStack.LaneX(l);
                var plain=Cast(course,x,hz,false,false,true,false);
                var with=Cast(course,x,hz,true,false,true,false);
                Check(plain.trace==with.trace&&plain.stop==with.stop,"observer changed contact sequence");
            }
        }
        Console.WriteLine($"PASS campaign dispatcher {checks} assertions, {falls} actual drops, {entries} authenticated boundary observations. Seed 41 hashes {accepted.trace:x16}.");
    }
}

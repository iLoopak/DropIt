using System;
using System.IO;
using System.Security.Cryptography;
using DropIt;
using S=DropIt.StoryVoiceSurface;
using V=DropIt.StoryVoiceBeat;
using B=DropIt.StoryVoiceBlock;

internal static class StoryVoicePolicyAudit
{
    const ulong Shells=3839;
    static int checks,falls;
    static void Check(bool yes,string msg)
    {checks++;if(!yes)throw new InvalidOperationException(msg);}
    static StoryVoiceWindow At(S s,double now=0,double time=5,long epoch=1,long attempt=1,
        B block=B.None,bool cap=true,bool clip=true,bool reduced=false)=>
        new(s,epoch,attempt,block,now,time,cap,clip,reduced);
    static void Is(StoryVoiceCommand d,V play=V.None,bool stop=false)
        =>Check(d.Play==play&&d.Stop==stop,$"expected {play}/{stop}; got {d.Play}/{d.Stop}");

    static void Gates()
    {
        const string flag=StoryVoicePolicy.Flag;
        Check(StoryVoicePolicy.OptIn(new[]{flag,"-campaignSlice"},true,false,false),"exact opt-in");
        Check(!StoryVoicePolicy.OptIn(new[]{"-campaignSlice"},true,false,false)&&
            !StoryVoicePolicy.OptIn(new[]{flag},true,false,false)&&
            !StoryVoicePolicy.OptIn(new[]{flag,"-campaignSlice"},false,false,false)&&
            !StoryVoicePolicy.OptIn(new[]{flag,"-campaignSlice"},true,true,false)&&
            !StoryVoicePolicy.OptIn(new[]{flag,"-campaignSlice"},true,false,true),"flag cannot create a campaign or proof voice");
        foreach(string deny in new[]{"-campaignMicro","-layoutSeed","-campaignProof","-devInfiniteMass","-devBoard"})
            Check(!StoryVoicePolicy.OptIn(new[]{flag,"-campaignSlice",deny},true,false,false),deny);
        var callum=StoryVoiceClip.For(V.DispatcherEntry);
        var first=StoryVoiceClip.For(V.InspectorFirstReceipt);
        var last=StoryVoiceClip.For(V.InspectorWin);
        Check(callum.Seconds==3.840&&first.Seconds==3.120&&last.Seconds==2.960&&
            callum.Caption=="Reklamace věčnosti. Váš pád evidujeme."&&
            first.Caption=="Ponožku vám neuznám. Kancelář ano."&&last.Caption=="Zboží v pořádku. Obal na odpis.",
            "exact record timing and Czech captions");
        const string root="DropIt/StoryVoice/Infinity/";
        Check(callum.Resource==root+"dispecer_prichod"&&first.Resource==root+"revizor_prvni_uctenka"&&
            last.Resource==root+"revizor_konec","closed local resource list");
    }

    static void ReadAssets()
    {
        const string root="Game/Assets/DropIt/Resources/";
        int found=Directory.GetFiles(root+"DropIt/StoryVoice/Infinity","*.wav").Length;
        Check(found==3,"only the three approved role WAV assets");
        foreach(var cue in new[]{V.DispatcherEntry,V.InspectorFirstReceipt,V.InspectorWin})
        {
            var approved=StoryVoiceClip.For(cue);
            string wave=root+approved.Resource+".wav";
            byte[] data=File.ReadAllBytes(wave);
            Check(Convert.ToHexString(SHA256.HashData(data)).Equals(approved.Sha256,StringComparison.OrdinalIgnoreCase),
                "approved Infinity asset byte drift");
            using var inFile=new BinaryReader(new MemoryStream(data));
            string Tag()=>new string(inFile.ReadChars(4));
            Check(Tag()=="RIFF"&&inFile.ReadUInt32()==data.Length-8&&Tag()=="WAVE","RIFF header");
            bool pcm=false,frames=false;
            while(inFile.BaseStream.Position+8<=data.Length)
            {
                string kind=Tag();uint n=inFile.ReadUInt32();
                long end=inFile.BaseStream.Position+n+(n%2);
                Check(end<=data.Length,"wave chunk in bounds");
                if(kind=="fmt ")
                    pcm=n>=16&&inFile.ReadUInt16()==1&&inFile.ReadUInt16()==1&&inFile.ReadUInt32()==48000&&
                        inFile.ReadUInt32()==96000&&inFile.ReadUInt16()==2&&inFile.ReadUInt16()==16;
                if(kind=="data")frames=n==2*approved.Frames;
                inFile.BaseStream.Position=end;
            }
            Check(pcm&&frames,"mono 48k s16 PCM and exact samples");
            string importer=File.ReadAllText(wave+".meta");
            Check(importer.Contains("normalize: 0")&&importer.Contains("sampleRateSetting: 0")&&
                importer.Contains("compressionFormat: 0"),"import preserves authored recording");
        }
    }

    static void SubtitleBounds()
    {
        Check(StorySubtitleFit.Try(S.Warmup,1440,900,0,0,1440,900,54,459,232,70,out var warm)&&
            warm.X==54&&warm.Y==536&&warm.Width==229,"warmup note aligns with the authenticated left print");
        Check(!StorySubtitleFit.Try(S.Warmup,640,480,0,0,640,480,0,0,0,0,out _)&&
            !StorySubtitleFit.Try(S.EndingWin,640,820,0,0,640,820,0,0,0,0,out _)&&
            !StorySubtitleFit.Try(S.Hell,1440,900,0,0,1440,900,0,0,0,0,out _),"missing source fit or portrait fail closed");
        foreach(var (w,h) in new[]{(640,480),(1440,900),(1920,1080),(2560,1440)})
        for(int inset=0;inset<=60;inset+=12)
            if(StorySubtitleFit.Try(S.EndingWin,w,h,inset,10,w-10,h-10,0,0,0,0,out var win))
                Check(win.X>=inset+6&&win.Y>.66*h&&win.Y+StorySubtitleFit.Height+6<=h-10&&
                    win.X+win.Width+4<=w-10,"title, continue button and display edge remain clear");
    }

    static void Boundaries()
    {
        var p=new StoryVoicePolicy();
        Is(p.Present(At(S.Hell),V.DispatcherEntry,false));
        Is(p.Present(At(S.Hell, .02),V.DispatcherEntry,true),V.DispatcherEntry);
        Is(p.Present(At(S.Hell,.04),V.DispatcherEntry,true));
        Is(p.Present(At(S.Hell,.06,block:B.InputPriority)),stop:true);
        Is(p.Present(At(S.Hell,.08),V.DispatcherEntry,true));
        Is(p.Present(At(S.Warmup,1,3.8,epoch:2,attempt:4),V.InspectorFirstReceipt,true),V.InspectorFirstReceipt);
        Is(p.Present(At(S.None,1.1,epoch:3)),stop:true);
        Is(p.Present(At(S.Warmup,1.2,attempt:4),V.InspectorFirstReceipt,true));
        Is(p.Present(At(S.EndingWin,1.4,attempt:11),V.InspectorWin,true)); // painter cannot offer an ending
        Is(p.Interrupt());

        // Short / absent art / missing audio are consumption, never deferral.
        foreach(var impossible in new[]{At(S.Hell,time:3.10),At(S.Hell,cap:false),At(S.Hell,clip:false),
            At(S.Hell,time:double.NaN),At(S.Hell,time:double.PositiveInfinity)})
        {
            var a=new StoryVoicePolicy();
            Is(a.Present(impossible,V.DispatcherEntry,true));
            Is(a.Present(At(S.Hell,.017,4.07),V.DispatcherEntry,true));
        }
        foreach(B deny in new[]{B.NotLive,B.VoiceOff,B.Mute,B.Unfocused,B.Paused,B.Guide,B.InputPriority,B.Covered,B.Skipped})
        foreach(bool quiet in new[]{false,true})
        {
            var a=new StoryVoicePolicy();
            Is(a.Present(At(S.Hell,block:deny,reduced:quiet),V.DispatcherEntry,true));
            Is(a.Present(At(S.Hell,.1,reduced:quiet),V.DispatcherEntry,true));
            Is(a.Present(At(S.Warmup,.2,3.8,epoch:2,reduced:quiet),V.InspectorFirstReceipt,true),V.InspectorFirstReceipt);
            Is(a.Present(At(S.Warmup,.3,epoch:2,block:deny,reduced:quiet)),stop:true);
            Is(a.Present(At(S.Warmup,.4,epoch:2,reduced:quiet),V.InspectorFirstReceipt,true));
        }
        var cropped=new StoryVoicePolicy();
        Is(cropped.Present(At(S.Hell,1,4.05),V.DispatcherEntry,true),V.DispatcherEntry);
        Is(cropped.Present(At(S.Hell,1.1,cap:false)),stop:true);
        Is(cropped.Present(At(S.Hell,1.2),V.DispatcherEntry,true));
        var reroute=new StoryVoicePolicy();
        Is(reroute.Present(At(S.Warmup,1,3.8),V.InspectorFirstReceipt,true),V.InspectorFirstReceipt);
        Is(reroute.Present(At(S.Hell,1.1,4.05,epoch:2),V.DispatcherEntry,true),stop:true);
        Is(reroute.Present(At(S.Hell,2,4.05,epoch:2),V.DispatcherEntry,true));
        var backwards=new StoryVoicePolicy();
        Is(backwards.Present(At(S.Hell,10,5),V.DispatcherEntry,true),V.DispatcherEntry);
        Is(backwards.Present(At(S.Hell,.4)),stop:true);
        Is(backwards.Present(At(S.Hell,10.03),V.DispatcherEntry,true));
        var expiry=new StoryVoicePolicy();
        Is(expiry.Present(At(S.Warmup,10,3.8),V.InspectorFirstReceipt,true),V.InspectorFirstReceipt);
        Is(expiry.Present(At(S.Warmup,14)),stop:true);
        Is(expiry.Present(At(S.Warmup,14.4),V.InspectorFirstReceipt,true));
    }

    static void Finale()
    {
        foreach(bool quiet in new[]{false,true})
        {
            var lib=new StoryVoicePolicy();
            var speed=new CampaignEndingTiming(quiet);
            Check(speed.Begin(),"actual unmodified ending presentation");
            var approach=At(S.EndingApproach,1,0,epoch:18,attempt:9,cap:false,reduced:quiet);
            lib.ObserveWin(true,true,approach);
            Is(lib.Present(approach));
            Is(lib.Present(At(S.EndingApproach,1.01,epoch:18,attempt:9,cap:false,reduced:quiet)));
            for(int i=0;i<200&&speed.Phase==EndingPhase.Approach;i++)
                speed.Advance(.024,true,false);
            Check(speed.Phase==EndingPhase.Victory&&!speed.WasSkipped,"stock quiet and normal both reach the same still");
            var win=At(S.EndingWin,4.2,double.PositiveInfinity,epoch:18,attempt:9,reduced:quiet);
            Is(lib.Present(win),V.InspectorWin);
            Is(lib.Present(win));
            speed.Advance(.018,true,true,confirm:true);
            Check(speed.Phase==EndingPhase.Release,"confirmation consumed by existing ending, not the audio");
            Is(lib.Present(At(S.None,4.31,epoch:18,attempt:9)),stop:true);
            Is(lib.Present(At(S.EndingWin,4.6,double.PositiveInfinity,epoch:18,attempt:9)));
        }

        foreach(B stop in new[]{B.Mute,B.Unfocused,B.Paused,B.Guide,B.InputPriority,B.Covered,B.Skipped})
        {
            var p=new StoryVoicePolicy();
            p.ObserveWin(true,true,At(S.EndingApproach,1));
            Is(p.Present(At(S.EndingApproach,1.2,block:stop)));
            Is(p.Present(At(S.EndingWin,3.7,double.PositiveInfinity)));
        }
        var skipped=new StoryVoicePolicy();
        var clock=new CampaignEndingTiming(false);Check(clock.Begin(),"skip test begins existing animation");
        skipped.ObserveWin(true,true,At(S.EndingApproach));
        clock.Advance(.016,true,false);
        clock.Advance(.016,true,true,skip:true);
        Check(clock.Phase==EndingPhase.Victory&&clock.WasSkipped,"existing cut instantly jumps to victory");
        Is(skipped.Present(At(S.EndingWin, .03,double.PositiveInfinity,block:B.Skipped)));
        Is(skipped.Present(At(S.EndingWin, .07,double.PositiveInfinity)));

        foreach(var turn in new[]{At(S.EndingWin,3.2,epoch:2,attempt:1),At(S.EndingWin,3.2,attempt:2),
            At(S.EndingWin,3.2,cap:false),At(S.EndingWin,3.2,clip:false)})
        {
            var p=new StoryVoicePolicy();
            p.ObserveWin(true,true,At(S.EndingApproach,1));
            Is(p.Present(turn));
            Is(p.Present(At(S.EndingWin,3.3)));
        }
        var restored=new StoryVoicePolicy(true);
        restored.ObserveWin(true,true,At(S.EndingApproach,1));
        Is(restored.Present(At(S.EndingWin,3.7)));
        var fake=new StoryVoicePolicy();
        fake.ObserveWin(true,false,At(S.EndingApproach,1));
        Is(fake.Present(At(S.EndingWin,3.7)));
        var over=new StoryVoicePolicy();
        over.ObserveWin(true,true,At(S.EndingWin,1));
        Is(over.Present(At(S.EndingWin,3.7))); // no already-visible fallback
    }

    sealed class Memory : ICore51Store
    {
        internal Core51State Current=Core51State.FromV1(default);
        internal int Writes;
        internal bool RejectWin;
        public bool TryReadOrImport(out Core51State state){state=Current;return true;}
        public bool Commit(in Core51State expected,in Core51State next)
        {
            if(!expected.Same(Current)||!next.CanFollow(Current)||RejectWin&&next.Won&&!Current.Won)return false;
            Current=next;Writes++;return true;
        }
    }

    static (Core51Outcome outcome,EconomyFinish paid,CampaignCoreHit? core,bool hell) Cast(
        TowerStack course,Fall f,Core51Pilot pilot,EconomyFlow flow,double x)
    {
        Check(f.SetStack(course,allowPickup:false),"physical campaign mount");
        int hell=course.Campaign.At(CampaignPhase.Deep).Last;
        double previous=f.Bottom;bool entered=false;
        void Observe(double time,double y)
        {
            if(f.State==Fall.Phase.Falling&&f.IsOpen(hell-1)&&
               previous>=Fall.SlabY(hell-1)&&y<Fall.SlabY(hell-1)&&y>Fall.SlabY(hell))entered=true;
            previous=y;
        }
        f.Position+=Observe;
        f.Aim(x);Check(f.Release(),"actual roof release");flow.Begin(f);
        var j=new CampaignRun();j.Begin(f,false);
        for(int i=0;i<32000&&f.State==Fall.Phase.Falling;i++)
        {f.Tick(1d/60);j.Observe(f);}
        Check(f.State==Fall.Phase.Stopped&&f.Count>0,"authentic terminal sweep");
        falls++;
        f.Position-=Observe;
        CampaignCoreHit? hit=null;
        if(j.TakeCore(out var h))
        {
            hit=h;
            Check(Core51Evidence.Matches(f,course,h)&&pilot.AttachCore(pilot.ActiveRun,f,h),
                "real core, actual distinct last slab and target");
        }
        var paid=flow.Finish(f);
        return (pilot.TakeOutcome(),paid,hit,entered); // only mimics the existing gameplay owner, never the audio
    }

    static void RealRun()
    {
        var t=CampaignFull.Build(41,Shells,true,true,true,true);
        var store=new Memory();var authority=new Core51Pilot(store,48);var flow=new EconomyFlow(authority);
        var f=new Fall();
        var voice=new StoryVoicePolicy(authority.Won);
        var intro=Cast(t,f,authority,flow,-2.4);
        var receipt=flow.Profile.Receipt;
        var first=At(S.Warmup,0,3.8,epoch:11,attempt:receipt.Attempt);
        Check(intro.paid==EconomyFinish.Paid&&intro.core==null&&receipt.Warmup==8&&receipt.Credited==8&&
            f.IsOpen(0)&&f.IsOpen(1)&&!intro.hell,"genuine first 18 m warm-up");
        var remembered=store.Current;int writes=store.Writes;
        Is(voice.Present(first,V.InspectorFirstReceipt,true),V.InspectorFirstReceipt);
        Is(voice.Interrupt(),stop:true);
        Check(store.Current.Same(remembered)&&store.Writes==writes,"cosmetics don't mutate store");
        Cast(t,f,authority,flow,-2.4);
        Check(flow.Profile.Receipt.Credited==0&&flow.Profile.Receipt.Warmup==0,"actual +0 early retry");
        Is(voice.Present(At(S.Warmup,10,3.8,epoch:12,attempt:flow.Profile.Receipt.Attempt),V.InspectorFirstReceipt,
            flow.Profile.Receipt.Warmup>0));

        var reveal=Cast(t,f,authority,flow,t.CertifiedX);
        Check(reveal.core.HasValue&&reveal.hell&&authority.Seen&&!authority.Won&&reveal.outcome==Core51Outcome.Reveal&&
            reveal.paid==EconomyFinish.Paid&&reveal.core.Value.DebugOrProof==false,"real Hell and first core reveal, not a win");
        Is(voice.Present(At(S.Hell,11,4.07,epoch:13,attempt:0),V.DispatcherEntry,reveal.hell),V.DispatcherEntry);
        Is(voice.Interrupt(),stop:true);
        voice.ObserveWin(authority.Won,reveal.outcome==Core51Outcome.Win,At(S.EndingApproach,12,epoch:14,
            attempt:flow.Profile.Receipt.Attempt));
        Is(voice.Present(At(S.EndingWin,15.2,double.PositiveInfinity,epoch:14,attempt:flow.Profile.Receipt.Attempt)));
        Check(authority.BuyCore()==EconomyPurchase.Bought&&authority.Equipped&&!authority.Won,"purchased vs won");

        var next=Cast(t,f,authority,flow,t.CertifiedX);
        var p=flow.Profile.Receipt.Attempt;
        Check(next.core.HasValue&&next.paid==EconomyFinish.Paid&&next.outcome==Core51Outcome.Win&&
            authority.Won&&store.Current.WinningRun==p,"actual equipped paying attempt committed");
        voice.ObserveWin(authority.Won,true,At(S.EndingApproach,17,epoch:15,attempt:p));
        Is(voice.Present(At(S.EndingApproach,17.1,epoch:15,attempt:p)));
        Is(voice.Present(At(S.EndingWin,20.2,double.PositiveInfinity,epoch:15,attempt:p)),V.InspectorWin);
        Is(voice.Interrupt(),stop:true);
        var repeat=Cast(t,f,authority,flow,t.CertifiedX);
        p=flow.Profile.Receipt.Attempt;
        Check(repeat.outcome==Core51Outcome.AlreadyWon&&flow.Profile.Receipt.Credited==0&&
            store.Current.WinningRun<p,"valid retry not a new win");
        voice.ObserveWin(authority.Won,true,At(S.EndingApproach,25,epoch:16,attempt:p));
        Is(voice.Present(At(S.EndingWin,28.2,double.PositiveInfinity,epoch:16,attempt:p)));

        var denied=new Memory();var locked=new Core51Pilot(denied,48);var w=new EconomyFlow(locked);
        var body=new Fall();var firstReach=Cast(t,body,locked,w,t.CertifiedX);
        Check(firstReach.outcome==Core51Outcome.Reveal&&locked.BuyCore()==EconomyPurchase.Bought,"failure test equipped in real profile");
        denied.RejectWin=true;
        var terminal=Cast(t,body,locked,w,t.CertifiedX);
        Check(terminal.core.HasValue&&terminal.paid==EconomyFinish.Unavailable&&!denied.Current.Won&&!locked.Won,
            "a detected physical hit with failed atomic save isn't permission");
        var mute=new StoryVoicePolicy();
        mute.ObserveWin(locked.Won,false,At(S.EndingApproach,0,epoch:9,attempt:w.Profile.Receipt.Attempt));
        Is(mute.Present(At(S.EndingWin,3.2,epoch:9,attempt:w.Profile.Receipt.Attempt)));
    }

    public static void Main()
    {
        Gates();ReadAssets();SubtitleBounds();Boundaries();Finale();RealRun();
        Console.WriteLine($"PASS offline story voice {checks} assertions, {falls} actual full-course falls, natural first paid win and all skip/mute/controls/Guide negatives.");
    }
}

using System;
using System.Linq;
using DropIt;
using Action=DropIt.FirstMilestonePreviewInput.Change;
using Launch=DropIt.FirstMilestoneLaunch.Intent;

internal static class FirstMilestonePreviewInputAudit
{
    static int checks;
    static void Check(bool yes,string msg){checks++;if(!yes)throw new InvalidOperationException(msg);}
    static string[] Args(params string[] rest)=>new[]{"DropIt"}.Concat(rest).ToArray();
    static FirstMilestone Course(uint seed)=>FirstMilestone.Open(true,CampaignFull.Build(seed,3839,true,true,true,true));

    static void Flags()
    {
        const string flag=FirstMilestoneLaunch.Flag;
        Check(FirstMilestoneLaunch.Select(Args(),true)==Launch.Off,"ordinary launch remains entirely outside preview");
        Check(FirstMilestoneLaunch.Select(Args("-campaignSlice","-campaignWalletPilot","-campaignCore51Preview"),true)==Launch.Off,
            "other modes continue independently without opt-in");
        Check(FirstMilestoneLaunch.Select(Args(flag),true)==Launch.Open&&
            FirstMilestoneLaunch.Select(Args("-popupwindow",flag,"-reducedMotion","-screen-width","640",
                "-screen-height","480","-screen-fullscreen","0","-psn_0_47","-logFile","isolated.log"),true)==Launch.Open,"normal desktop options");
        foreach(string deny in new[]{"-campaignSlice","-campaignWalletPilot","-campaignServicePilot","-campaignRazPilot",
            "-campaignCore51Preview","-campaignServicePractice","-campaignRazPractice","-campaignWorkshopPractice",
            "-sideForkLesson","-sixFloorTower","-layoutSeed","-devInfiniteMass","-belowDeckShowroom",
            "-campaignProof","-batchmode","-nographics","-campaignStoryPrelude","-campaignInfernalBackdropPreview",
            "-campaignMicro","-economyFlat24Pilot","-psn_test_5",flag,"-anUnrecognisedMode","-screen-width","-logFile"})
            Check(FirstMilestoneLaunch.Select(Args(flag,deny),true)==Launch.Refuse,"mixed or malformed modes must not open another app: "+deny);
        Check(FirstMilestoneLaunch.Select(Args(flag+"=true"),true)==Launch.Refuse&&
            FirstMilestoneLaunch.Select(Args(flag),false)==Launch.Refuse,"a malformed/editor/debug request must fail closed");
        Check(FirstMilestoneLaunch.Select(Args(flag,"-screen-width","-1"),true)==Launch.Refuse&&
            FirstMilestoneLaunch.Select(Args(flag,"-screen-fullscreen","2"),true)==Launch.Refuse&&
            FirstMilestoneLaunch.Select(Args(flag,"-logFile","-campaignWalletPilot"),true)==Launch.Refuse,
            "options cannot swallow other game flags");
    }

    static void Begin(FirstMilestonePreviewInput d,int dir,double frame)
    {
        var held=new FirstMilestoneKeys(drop:true,held:true,arrow:dir);
        Check(d.Step(frame,true,true,held)==Action.None&&d.Step(frame,true,false,held)==Action.None&&
            d.Step(frame,true,false,held)==Action.None&&d.Session.Body.State==Fall.Phase.Aiming&&d.Readout.Contacts==0,
            "splash button never opens or queues an attempt");
        Check(d.Step(frame,true,false,default)==Action.None&&d.Session.Body.State==Fall.Phase.Aiming,
            "neutral frame after splash");
        Check(d.Step(frame,true,false,new(align:true,drop:true,held:true))==Action.Aim&&
            d.Session.Body.State==Fall.Phase.Aiming&&d.Readout.Contacts==0,"alignment plus press is still just alignment");
        d.Step(frame,true,false,default);
        Check(d.Step(frame,true,false,held)==Action.Drop,"fresh launch only");
    }
    static void FallTo(FirstMilestonePreviewInput d,double frame,int dir=0,bool cue=false)
    {
        for(int i=0;i<1200&&d.Session.Body.State==Fall.Phase.Falling&&!(cue&&d.Readout.Cue);i++)
            d.Step(i%47==11?.183:frame,true,false,new(arrow:dir,held:dir!=0));
        Check(cue?d.Readout.Cue:d.Session.Body.State==Fall.Phase.Stopped,
            "visible cue or real physical stop expected");
    }
    static void Body(uint seed,int hz)
    {
        var course=Course(seed);var d=new FirstMilestonePreviewInput(course);int dir=course.Direction;
        double dt=1d/hz;
        Begin(d,dir,dt);
        FallTo(d,dt,dir);
        Check(!d.Readout.Collected&&d.Readout.StarterDone&&!d.Readout.Handoff&&d.Readout.Depth==36&&
            d.Readout.Used==0&&d.Readout.Stop==5,"first fall must earn support, not borrow it before landing");
        Check(d.Step(dt,true,false,new(retry:true,held:true))==Action.Drop,"R genuinely releases at the same aim");
        FallTo(d,dt,dir,cue:true);
        Check(d.Readout.Collected&&d.Readout.Cue&&d.Readout.Opened==3&&d.Readout.Seed==seed&&
            Math.Abs(d.Readout.RightEdge-d.Readout.LeftEdge-.21)<1e-10&&
            Math.Abs(d.Readout.ReactionSeconds-1.44)<1e-10,"only a real crossing yields the readable promise");
        d.Step(.6,false,false,new(arrow:dir,held:true));
        Check(d.Readout.ReactionSeconds==1.44&&d.Readout.Used==0,"unfocused game never consumes a cue");
        d.Step(dt,true,false,new(arrow:dir,held:true));
        Check(d.Readout.Used==0,"held input cannot turn into a fresh arrow on focus");
        d.Step(dt,true,false,new(arrow:2,held:true));
        d.Step(dt,true,false,new(arrow:dir,held:true));
        Check(d.Readout.Used==0,"releasing one of two held arrows is not a new press");
        while(d.Readout.Cue&&d.Readout.ReactionSeconds>.24)d.Step(dt,true,false,default);
        Check(d.Readout.Cue&&d.Readout.ReactionSeconds<=.24,"controller admits a real late reaction");
        d.Step(dt,true,false,new(arrow:dir,held:true));
        d.Step(dt,true,false,new(arrow:-dir,held:true));
        FallTo(d,dt);
        Check(d.Readout.Used==dir&&d.Readout.Handoff&&d.Readout.Depth==48&&d.Readout.Opened==7&&
            d.Readout.Stop==7&&d.Readout.CueModelSeconds>0&&d.Readout.AcceptedDelay>=1.2&&
            d.Readout.AcceptedDelay<1.44&&!CampaignCredits.Evidence(d.Session.Body,out _,out _),
            "genuine two extra decks and single action, not an existing wallet result");
        if(hz==24)
        {
            Check(d.Step(dt,true,false,new(align:true,held:true))==Action.Aim&&!d.Readout.Collected&&
                !d.Readout.Handoff&&d.Session.MilestoneReached,"fresh alignment hides previous token/result, not the earned support");
            Check(d.Step(dt,true,false,new(drop:true,held:true))==Action.Drop,"explicit new launch after align");
        }
        else Check(d.Step(dt,true,false,new(retry:true,held:true))==Action.Drop,"new attempt from handoff still available");
        FallTo(d,dt);
        Check(!d.Readout.Handoff&&d.Session.MilestoneReached&&d.Readout.Depth==36,
            "later miss neither fakes the latest result nor erases the completed local milestone");
        Check(d.Step(dt,true,false,new(drop:true,held:true))==Action.Aim&&d.Session.Body.State==Fall.Phase.Aiming,
            "Space after stop returns to aim without an automatic new release");
        Check(d.Step(dt,true,false,new(exit:true))==Action.Exit&&d.Session.Body.Count==0,"escape is local and clean");
    }
    static void Main()
    {
        Flags();
        foreach(uint seed in new[]{162u,163u})
          foreach(int hz in new[]{15,24,60,144})Body(seed,hz);
        Console.WriteLine($"PASS {checks} exact player controls · 8 mirrored/framerate scenarios · display-independent proof readout.");
    }
}

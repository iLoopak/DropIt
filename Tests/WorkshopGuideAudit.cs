using System;
using System.Collections.Generic;
using DropIt;
using S=DropIt.WorkshopGuideSurface;
using C=DropIt.WorkshopGuideCue;

internal static class WorkshopGuideAudit
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new InvalidOperationException(message);}
    static void Lifecycle()
    {
        var g=new WorkshopGuideState();
        Check(!WorkshopGuideState.Allowed(false,true,false,false)&&!WorkshopGuideState.Allowed(true,false,false,false)&&
            !WorkshopGuideState.Allowed(true,true,true,false)&&!WorkshopGuideState.Allowed(true,true,false,true)&&
            WorkshopGuideState.Allowed(true,true,false,false),"mode gate");
        Check(WorkshopGuideState.PanelClear(true,false,false)&&!WorkshopGuideState.PanelClear(false,false,false)&&
            !WorkshopGuideState.PanelClear(true,true,false)&&!WorkshopGuideState.PanelClear(true,false,true),
            "guidance may obscure a core sheet or a genuine Service quote");
        Check(g.Present(S.Covered,C.Insight)==C.None,"animation / secret");
        Check(g.Present(S.Map,C.Insight,true,true)==C.Intro,"opener edge consumed the intro");
        Check(g.Present(S.Map,C.Insight)==C.Intro,"stationary default fell through");
        Check(g.Present(S.Map,C.Insight,dismiss:true)==C.None,"explicit dismiss double as selection");
        Check(g.Present(S.Map,C.Insight,navigate:true)==C.Insight,"readable hovered selection");
        Check(g.Present(S.Map,C.PreviewImpulse,navigate:true)==C.PreviewImpulse,"keyboard / tap preview");
        Check(g.Present(S.Practice,C.ServiceNow)==C.ServiceNow&&g.Present(S.Practice,C.ServiceBreak)==C.ServiceBreak,
            "practice advances immediately to actual cue");
        Check(g.Present(S.Covered,C.PreviewRaz)==C.None,"guide over secret tab or practice transition");
        Check(g.Present(S.Map,C.PreviewRaz)==C.PreviewRaz,"guide lost same selected card after practice");
        Check(g.Present(S.Map,C.None,navigate:true)==C.None,"stickily labeling planned node");
        Check(g.Present(S.Closed,C.Insight)==C.None&&g.Present(S.Map,C.Insight)==C.None&&
            g.Present(S.Map,C.Insight,navigate:true)==C.Insight,"intro replayed or shown unsolicited on future visit");
        var skip=new WorkshopGuideState();
        Check(skip.Present(S.Map,C.Insight)==C.Intro&&skip.Present(S.Map,C.PreviewImpulse,navigate:true)==C.PreviewImpulse,
            "keyboard movement was blocked by the first-visit intro");
        var leave=new WorkshopGuideState();
        Check(leave.Present(S.Map,C.Insight)==C.Intro&&leave.Present(S.Closed,C.Insight)==C.None&&
            leave.Present(S.Map,C.Insight)==C.None,"leaving during intro caused repeat");
    }
    static void Catalogue()
    {
        var keys=new HashSet<string>();
        foreach(C cue in Enum.GetValues(typeof(C)))
        {
            string body=WorkshopGuideState.Line(cue),key=WorkshopGuideState.Voice(cue);
            Check(cue==C.None?body=="":body.Length is >0 and <=70,"unexpected long or missing bubble");
            Check(!body.Contains(" Cr",StringComparison.Ordinal)&&!body.Contains("Koup",StringComparison.Ordinal),
                "bubble added purchase or invented pricing");
            if(key!=null)Check(keys.Add(key),"nonunique audio event");
        }
        Check(keys.SetEquals(new[]{"guide_intro","service_ready","service_break","raz_ready","impulse_ready"}),
            "creative content generated a voice event that wasn't explicitly selected");
        foreach(string fake in new[]{"strike.timed","strike.mass_frame","secret.core_spin","cross.soft","service.latch",""})
            Check(WorkshopGuideState.Map(fake,true,true)==C.None,"future item presented as a live power");
        Check(WorkshopGuideState.Map("read.prusvit",false,false)==C.Insight&&
            WorkshopGuideState.Map("steer.impulse",false,true)==C.None&&
            WorkshopGuideState.Map("strike.coupler",true,false)==C.None&&
            WorkshopGuideState.Map("steer.impulse",true,false)==C.PreviewImpulse&&
            WorkshopGuideState.Map("strike.coupler",false,true)==C.PreviewRaz,
            "trial gating disconnected from existing offers");
        Check(WorkshopGuideState.Line(C.ServicePrepare).Contains("E.")&&
            WorkshopGuideState.Line(C.ServiceBreak).StartsWith("Třes se, betone!")&&
            !WorkshopGuideState.Line(C.ServiceSafe).Contains(" E",StringComparison.Ordinal),"service copy repeats an action on the bypass");
        Check(WorkshopGuideState.ParagraphHeight(12,75,81)==67&&WorkshopGuideState.ParagraphHeight(12,62,74)==60&&
            WorkshopGuideState.ParagraphHeight(12,62,10)==0&&WorkshopGuideState.ParagraphHeight(float.NaN,62,74)==0,
            "guide card can overlap an action or show during invalid layout");
    }
    static void Voice()
    {
        var v=new WorkshopGuideVoiceState();
        Check(v.Follow(S.Map,C.Intro,true)==(true,"guide_intro"),"one scoped intro voice");
        Check(v.Follow(S.Covered,C.None,true)==(true,null)&&v.Follow(S.Map,C.Intro,true)==(true,null),
            "closing a temporarily opened live quote replayed the intro voice");
        Check(v.Follow(S.Map,C.Insight,true)==(true,null)&&v.Follow(S.Map,C.PreviewImpulse,true)==(true,null)&&
            v.Follow(S.Map,C.PreviewRaz,true)==(true,null)&&v.Follow(S.Map,C.PreviewService,true)==(true,null),"speech on a transient preview");
        Check(v.Follow(S.Practice,C.ServicePrepare,true)==(true,"service_ready")&&
            v.Follow(S.Practice,C.ServiceDrop,true)==(false,null),"preflight prematurely interrupted");
        Check(v.Follow(S.Practice,C.ServiceNow,true)==(true,null),"actual timed prompt spoke over input");
        Check(v.Follow(S.Practice,C.ServiceBreak,true)==(true,"service_break")&&
            v.Follow(S.Practice,C.ServiceThrough,true)==(false,null),"success repeats or is silenced early");
        Check(v.Follow(S.Practice,C.ServicePrepare,true)==(false,null),"same practice replayed the primer");
        Check(v.Follow(S.Covered,C.None,false)==(true,null),"closing or mute didn't cancel");
        Check(v.Follow(S.Practice,C.RazPrepare,true)==(true,"raz_ready")&&
            v.Follow(S.Practice,C.RazWait,true)==(false,null)&&
            v.Follow(S.Practice,C.RazReady,true)==(true,null),"Ráz speaks at a timed E instead of beforehand");
        Check(v.Follow(S.Practice,C.RazReady,false)==(true,null)&&
            v.Follow(S.Practice,C.RazReady,true)==(false,null),"focus recovery replayed a cue");
        Check(v.Follow(S.Map,C.None,true)==(true,null)&&
            v.Follow(S.Practice,C.ImpulsePrepare,true)==(true,"impulse_ready")&&

            v.Follow(S.Practice,C.ImpulseReady,true)==(true,null),"Boční preflight or timed onset ordering");
        Check(v.Follow(S.Practice,C.ImpulseReadyNoMarker,true)==(true,null)&&
            v.Follow(S.Practice,C.None,true)==(true,null)&&
            v.Follow(S.Practice,C.ImpulsePrepare,true)==(false,null),
            "quiet or unpainted practice state reset voice or played over a known action");
        Check(v.Follow(S.Closed,C.None,true)==(true,null)&&v.Follow(S.Map,C.Intro,false)==(true,null)&&
            v.Follow(S.Map,C.Intro,true)==(false,null),"unfocused narration resumed as an autoplay");
    }
    static void RealPractices()
    {
        const double step=1d/60;
        var service=new DropIt.Fall.ServicePracticeSession();
        Check(WorkshopGuideObservation.Read(null,null,service)==C.None,"inactive workshop spoke");
        Check(service.Open()&&WorkshopGuideObservation.Read(null,null,service)==C.ServicePrepare,"genuine service preflight");
        Check(service.Start()&&WorkshopGuideObservation.Read(null,null,service)==C.ServiceDrop,"no pre-impact service success");
        for(int i=0;i<1000&&service.State==DropIt.Fall.ServicePracticeSession.Stage.Dropping;i++)service.Step(step);
        Check(service.Sim.Depth==12&&WorkshopGuideObservation.Read(null,null,service)==C.ServiceNow,"actual prompt before 12 m");
        Check(WorkshopGuideState.Voice(WorkshopGuideObservation.Read(null,null,service))==null,"dialogue competed with service window");
        service.Step(step,key:true);
        Check(service.Spent&&service.Sim.Depth==12&&WorkshopGuideObservation.Read(null,null,service)==C.ServiceBreak,
            "Třes se betone was detached from a true release");
        for(int i=0;i<1000&&!service.Finished;i++)service.Step(step);
        Check(service.Sim.Depth==18&&WorkshopGuideObservation.Read(null,null,service)==C.ServiceThrough,"actual service third deck");
        Check(service.Choose(2)&&WorkshopGuideObservation.Read(null,null,service)==C.ServiceSafe&&service.Start(),"seam preview");
        while(!service.Finished)service.Step(step);
        Check(!service.Spent&&WorkshopGuideObservation.Read(null,null,service)==C.ServiceSeam,"spára claimed latch");
        Check(service.Choose(1)&&service.Start(),"fresh stationary attempt");
        while(!service.Finished)
        {
            service.Step(step);
            Check(WorkshopGuideObservation.Read(null,null,service)!=C.ServiceBreak,"expired reply falsely claimed release");
        }
        Check(WorkshopGuideObservation.Read(null,null,service)==C.ServiceHeld,"expiry did not keep actual held state");
        service.Leave();

        var raz=new DropIt.RazPracticeSession();
        Check(raz.Open()&&WorkshopGuideObservation.Read(null,raz,null)==C.RazPrepare,"actual Ráz armed lesson offer");
        Check(raz.Start()&&WorkshopGuideObservation.Read(null,raz,null)==C.RazWait,"before real collection");
        for(int i=0;i<1000&&!raz.Ready&&raz.Sim.State==DropIt.Fall.Phase.Falling;i++)raz.Step(step);
        Check(raz.Ready&&WorkshopGuideObservation.Read(null,raz,null)==C.RazReady&&
            WorkshopGuideState.Voice(WorkshopGuideObservation.Read(null,raz,null))==null,"Ráz timed cue not silent");
        Check(raz.PressE()&&WorkshopGuideObservation.Read(null,raz,null)==C.RazArmed,"Ráz advice not tied to charge state");
        for(int i=0;i<1000&&raz.Sim.State==DropIt.Fall.Phase.Falling;i++)raz.Step(step);
        Check(raz.Sim.Depth==18&&WorkshopGuideObservation.Read(null,raz,null)==C.RazThrough,"Ráz hardware proof");
        raz.Leave(false);

        var seed=DropIt.UpperTower.Compose(41,DropIt.UpperProfile.Mixed24,3839,true,true,true,true);
        var fork=new DropIt.WorkshopForkSession(DropIt.ForkLessonProfile.ThreeFloors(seed));
        Check(fork.Open()&&WorkshopGuideObservation.Read(fork,null,null)==C.ImpulseSafe,"safe side primer spoke");
        Check(fork.Choose(2)&&WorkshopGuideObservation.Read(fork,null,null)==C.ImpulsePrepare&&fork.Start(false),
            "risky primer absent before real drop");
        for(int i=0;i<1000&&!fork.Sim.ForkStock&&fork.Sim.State==DropIt.Fall.Phase.Falling;i++)fork.Step(step);
        int target=DropIt.ForkPracticeFeedback.SeamArrow(fork.Sim);
        Check(target!=0&&WorkshopGuideObservation.Read(fork,null,null)==C.ImpulseReady&&
            WorkshopGuideState.Voice(WorkshopGuideObservation.Read(fork,null,null))==null,
            "timed side cue reported without actual mark or spoke during timing");
        Check(fork.Press(target)&&WorkshopGuideObservation.Read(fork,null,null)==C.ImpulseSpent,"real nudge not observed");
        for(int i=0;i<1000&&fork.Sim.State==DropIt.Fall.Phase.Falling;i++)fork.Step(step);
        Check(WorkshopGuideObservation.Read(fork,null,null)==C.ImpulseClear,"shaft result mislabeled");
        fork.Leave(false);
        Check(WorkshopGuideObservation.Read(fork,raz,service)==C.None,"closed exercises still paint speech");
    }
    static void Main()
    {
        Lifecycle();Catalogue();Voice();RealPractices();
        Console.WriteLine($"PASS {checks} guide gates, actual preview IDs and stable optional voice/speech. No Unity, saves or prices.");
    }
}

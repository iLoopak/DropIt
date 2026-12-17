using System;
using DropIt;

internal static class CampaignEndingAudit
{
    static readonly double[] Aspects={.55,.65,.76,.83,.9,1,1.15,1.24,1.28,640d/480,1.6,2.4,4};
    static int checks;
    static void Check(bool yes,string what){checks++;if(!yes)throw new Exception(what);}
    static void Eq(double a,double b,string what)=>Check(Math.Abs(a-b)<1e-10,what);
    static void FinalCard(CampaignEndingTiming ending)
    {
        var f=ending.Frame;
        Check(f.Beat==EndingBeat.Win,"same win for normal, quiet and skip");
        Eq(f.Curtain,1,"full redraw masks restored camera");Eq(f.Planet,1,"static full-stroke space art");
        Eq(f.Copy,1,"readable title");Eq(f.Impact,0,"no continuing flash");Eq(f.Blast,1,"already broken static result");
    }
    static void FullOrbit(in EndingFrame frame)
    {
        Eq(frame.Flight,1,"ejection completes before hold");Eq(frame.Pullback,1,"pullback completes before hold");
        Eq(frame.Blast,0,"whole globe still intact");Eq(frame.Planet,1,"whole artwork at visible contrast");
        Eq(frame.Copy,0,"wide composition unobstructed by results");
        foreach(double aspect in Aspects)
        {
            var p=CampaignEndingTiming.Compose(in frame,aspect);
            double dx=(p.WasherX-p.PlanetX)*aspect,dy=p.WasherY-p.PlanetY;
            double outer=p.Radius*1.012;
            double wash=p.WasherSize*Math.Sqrt(.5); // worst possible spun square bounds
            Check(p.PlanetX-outer/aspect>.015&&p.PlanetX+outer/aspect<.985&&
                p.PlanetY-outer>.015&&p.PlanetY+outer<.985,"whole globe on-screen at "+aspect);
            Check(p.WasherX-wash/aspect>.008&&p.WasherX+wash/aspect<.992&&
                p.WasherY-wash>.008&&p.WasherY+wash<.992,"entire washer outside and on-screen at "+aspect);
            Check(Math.Sqrt(dx*dx+dy*dy)-wash-outer>.055,"obvious negative space between washer and globe at "+aspect);
        }
        var tiny=CampaignEndingTiming.Compose(in frame,640d/480);
        Check(2*tiny.Radius*480>=276,"640 whole planet is visible, not a dot");
        Check(tiny.WasherSize*480>82,"640 escaped washer plate is identifiable, not a debris dot");
    }
    static void Approach(int rate,bool skip,int blocked,bool reduced)
    {
        var ending=new CampaignEndingTiming(reduced);
        Check(!ending.Advance(100,true,false)&&!ending.Blocking,"no terminal receipt, no ending");
        Check(ending.Begin()&&ending.Blocking&&!ending.Begin(),"only one animation per attempt");
        Eq(ending.Frame.Focus,0,"opening begins from live true camera");
        for(int i=0;i<blocked;i++)
        {
            Check(ending.Advance(.005,false,true,confirm:true,skip:true),"blurred frames consumed");
            Eq(ending.Frame.Focus,0,"focus loss pauses reveal");
            Check(ending.Phase==EndingPhase.Approach,"no background skip");
        }
        Check(ending.Advance(0,true,true,skip:true)&&ending.Phase==EndingPhase.Approach,"held action on entry can't skip");
        Check(ending.Advance(0,true,false),"neutral reacquisition frame consumed");
        if(skip)
        {
            Check(ending.Advance(0,true,true,skip:true)&&ending.Phase==EndingPhase.Victory,
                "skip reveals same static ending, not a quit or a reward");
            Check(!ending.Ready,"same held Escape won't close static ending");
            Check(ending.Advance(0,true,true,skip:true)&&ending.Phase==EndingPhase.Victory,"repeated skip gated");
        }
        else
        {
            double previousFocus=0,previousCurtain=0,previousPlanet=0,previousCopy=0,peak=0;
            double previousFlight=0,previousPullback=0,previousBlast=0;
            EndingBeat stage=EndingBeat.Contact;
            var visited=new int[5];
            int steps=0;
            double dt=1d/rate;
            while(ending.Phase==EndingPhase.Approach&&steps++<5*rate)
            {
                Check(ending.Advance(dt,true,false),"each reveal sample traps gameplay");
                var f=ending.Frame;
                visited[(int)f.Beat]++;
                Check((int)f.Beat>=(int)stage,"chronology can't show a subsequent unbroken planet");
                Check(f.Focus>=previousFocus-1e-10&&f.Focus<=1,"monotone camera approach");
                Check(f.Curtain>=previousCurtain-1e-10&&f.Curtain<=1,"monotone single wipe");
                Check(f.Planet>=previousPlanet-1e-10&&f.Planet<=1,"monotone globe reveal");
                Check(f.Flight>=previousFlight-1e-10&&f.Flight<=1,"monotone washer ascent");
                Check(f.Pullback>=previousPullback-1e-10&&f.Pullback<=1,"monotone pullback");
                Check(f.Blast>=previousBlast-1e-10&&f.Blast<=1,"one-shot blast");
                Check(f.Copy>=previousCopy-1e-10&&f.Copy<=1,"monotone title entrance");
                Check(f.Impact>=0&&f.Impact<=1,"one bounded impact sample");
                if(f.Flight>0)Eq(f.Curtain,1,"virtual washer doesn't replace the live washer until the full cover");
                if(f.Beat==EndingBeat.OrbitHold)FullOrbit(in f);
                if(f.Blast>0)Check(visited[(int)EndingBeat.OrbitHold]*dt>=.5,"whole undamaged globe and escaped washer held before blast");
                if(reduced)
                {
                    Eq(f.Focus,0,"quiet camera always stationary");Eq(f.Impact,0,"quiet never flashes");
                    Check(f.Curtain==0||f.Curtain==1,"quiet: stills only, no animated wipe");
                    Check(f.Planet==0||f.Planet==1,"quiet: stills only, no animated reveal");
                    Check(f.Flight==0||f.Flight==1,"quiet: no ejection path motion");
                    Check(f.Blast==0||f.Blast==1,"quiet: no radial blast motion");
                    if(f.Beat==stage)
                    {
                        Eq(f.Planet,previousPlanet,"no interpolation inside quiet beat");
                        Eq(f.Flight,previousFlight,"no washer animation inside quiet beat");
                    }
                }
                stage=f.Beat;
                previousFocus=f.Focus;previousCurtain=f.Curtain;previousPlanet=f.Planet;previousCopy=f.Copy;
                previousFlight=f.Flight;previousPullback=f.Pullback;previousBlast=f.Blast;
                peak=Math.Max(peak,f.Impact);
            }
            double duration=reduced?CampaignEndingTiming.QuietSeconds:CampaignEndingTiming.Seconds;
            Check(steps*dt>=duration-1e-10&&steps*dt<duration+dt+1e-10,"framerate-independent settlement");
            Check(visited[(int)EndingBeat.Contact]*dt>=.54,"contact has real reading time");
            Check(visited[(int)EndingBeat.OrbitHold]*dt>=(reduced?.96:.5),"whole planet has real reading time");
            if(reduced)
                Check(peak==0&&visited[(int)EndingBeat.Eject]==0&&visited[(int)EndingBeat.Detonation]==0,
                    "only contact, orbit and winner stills in reduced mode");
            else
                Check(peak>.88&&visited[(int)EndingBeat.Eject]>0&&visited[(int)EndingBeat.Detonation]>0,
                    "readable one-shot impact, ejection and destruction at each supported frame rate");
        }
        FinalCard(ending);
        Continue(ending);
        Check(!ending.Begin(),"one outcome cannot reopen itself");
        ending.Reset();
        Check(!ending.Blocking&&ending.Phase==EndingPhase.Idle&&ending.Begin(),"real Retry allows a new independent hit");
    }
    static void Continue(CampaignEndingTiming ending)
    {
        Check(ending.Advance(0,true,false)&&ending.Ready,"neutral before explicit Continue");
        ending.LoseFocus();
        Check(ending.Advance(8,true,true,confirm:true)&&ending.Phase==EndingPhase.Victory,
            "return or click fresh from lost focus cannot leak");
        Check(ending.Advance(0,true,false)&&ending.Ready,"a rested visible confirmation target");
        Check(ending.Advance(0,true,true,confirm:true)&&ending.Phase==EndingPhase.Release,"explicit Continue only");
        for(int i=0;i<40;i++)Check(ending.Advance(.05,true,true)&&ending.Blocking,"held confirm cannot release the normal input map");
        Check(ending.Advance(0,false,false)&&ending.Blocking,"blurred neutral cannot reach gameplay");
        Check(ending.Advance(0,true,false)&&!ending.Blocking&&ending.Phase==EndingPhase.Done,
            "the handing-back frame cannot launch, reroll or quit");
        Check(!ending.Advance(0,true,false),"then future input can reach normal result");
    }
    static void Main()
    {
        foreach(int rate in new[]{24,30,50,59,60,90,120,144,240})
        for(int b=0;b<=100;b+=10)
        {
            Approach(rate,false,b,false);Approach(rate,true,b,false);
            Approach(rate,false,b,true);Approach(rate,true,b,true);
        }
        var invalid=new CampaignEndingTiming(false);invalid.Begin();
        invalid.Advance(double.PositiveInfinity,true,false);
        Eq(invalid.Frame.Focus,0,"infinite tick ignored");
        invalid.Advance(double.NaN,true,false);
        Eq(invalid.Frame.Focus,0,"nonfinite tick ignored");
        invalid.Advance(10,true,false);
        Check(invalid.Frame.Focus>0&&invalid.Frame.Curtain==0,"resume-after-stall is bounded, no instant punitive animation skip");
        foreach (double aspect in Aspects)
        {
            double safe=CampaignEndingTiming.SafeAspect(aspect);
            Check(safe>=.55&&safe<=4,"finite camera composition");
            Check(CampaignEndingTiming.CloseSize(aspect)*safe>2.9,"minimum horizontal live coverage");
            Check(CampaignEndingTiming.FocusX(aspect)>.5&&CampaignEndingTiming.FocusX(aspect)<=.68,"aperture excludes left copy");
        }
        Console.WriteLine($"PASS {checks} ending composition, timing and input checks; no Unity launch, no synthetic CoreHit, no human input.");
    }
}

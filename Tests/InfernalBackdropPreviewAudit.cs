using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;
using UnityEngine;

internal static class CheckInfernalBackdropPreview
{
    const ulong Rooms=3839;
    const string Preview="DropItJourneySky/HellPreview/Hell-";
    const string Deep="DropItJourneySky/Deep-Base";
    const string Mantle="DropItJourneySky/Mantle-Base";
    static int checks,uvChecks;
    static double minMargin=1024;
    static void Check(bool yes,string what){checks++;if(!yes)throw new InvalidOperationException(what);}
    static bool Close(float a,float b)=>Math.Abs(a-b)<.00001f;
    static double Low(CampaignPlan p)=>Fall.SlabY(p.At(CampaignPhase.Deep).Last);
    static double Top(CampaignPlan p)=>Low(p)+Fall.Spacing;
    static CampaignBackdropMotion.View Stock(CampaignPlan p,double y,bool quiet=false,double time=1.5,double x=.22)
        =>CampaignBackdropMotion.Read(p,y,x,quiet,true,time);
    static InfernalBackdropPreview.View Read(CampaignPlan p,double y,bool quiet=false,double time=1.5,
        bool requested=true,bool kit=true,double x=.22)
        =>InfernalBackdropPreview.Read(p,y,Stock(p,y,quiet,time,x),requested,kit,quiet);

    static void Depths(CampaignPlan p,bool single)
    {
        double top=Top(p),low=Low(p);
        foreach(var y in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity,Fall.Start,
            top+40,top+6.01,top+1e-4,top,low,low-1e-4,low-2.5,low-6,low-40,Fall.SlabY(p.Core)})
            Check(!Read(p,y).Visible,"unbroken upper slab, neighbor, core or invalid bottom exposed Hell");
        double full=top-(single?4.05:2.6);
        Check(Read(p,full).Blend==1&&Read(p,full).Slide>0,"only chamber not visible at center");
        Check(!Read(p,full,requested:false).Visible&& !Read(p,full,kit:false).Visible,"opt-in or stock chamber guard bypass");
        var toAsset=new CampaignArt(true);
        var noAsset=new CampaignArt(false);
        Check(toAsset.HasStockInfernalBackdropBay&&!noAsset.HasStockInfernalBackdropBay,"orig validation projection altered");
        Check(!Read(null,full).Visible,"legacy run has infernal preview");
        var q=Read(p,full,quiet:true);
        Check(q.Blend==1&&q.Slide==0&&Stock(p,full,quiet:true).FlowPhase==0,"reduced still scrolls or animates");
        if(single)
            Check(!Read(p,top-1).Visible&&!Read(p,top-CampaignBackdropMotion.RevealDistance).Visible,
                "one Deep bay masked stock arrival, or was not continuous");
        else
            Check(Read(p,top-.10).Blend is >0 and <.04f&&!Read(p,top+7).Visible,"placed one bay early");
        Check(Read(p,low+.10).Blend is >0 and <.04f,"outgoing fade leaked into former neighbor");
        Check(!Read(p,full,requested:false,kit:false).Visible,"double-disabled scenario");
        double tStart=single?CampaignBackdropMotion.RevealDistance:0;
        float last=-1,previousBlend=0;
        for(int i=1;i<600;i++)
        {
            double dist=i/100d;
            var v=Read(p,top-dist);
            Check(v.Visible==(dist>tStart),"hole in entitled interval");
            Check(v.Blend>=0&&v.Blend<=1&&v.Slide>=0&&v.Slide<=1,"clipped registration");
            if(v.Visible)
            {
                Check(v.Slide>last&&Math.Abs(v.Blend-previousBlend)<.03,"jerky phase-local camera/alpha");
                last=v.Slide;previousBlend=v.Blend;
            }
        }
        Check(Stock(p,low).Active==CampaignPhase.Deep&&Stock(p,low).Next==CampaignPhase.Deep,
            "stock already showing Mantle on the unbroken support");
        var below=Stock(p,low-1);
        Check(below.Active==CampaignPhase.Deep&&below.Next==CampaignPhase.Mantle&&below.Blend>0,
            "Mantle lost its untouched entry");
        Check(Stock(p,full,quiet:false,time:2).FlowPhase==Stock(p,full,quiet:false,time:16).FlowPhase,
            "phase-local band lost canonical 14 s cycle");
    }

    static void Populate(string defect=null)
    {
        Resources.Reset();Debug.Notes.Clear();
        const string prefix="DropItJourneySky/";
        Resources.Stock[prefix+"CampaignSky"]=new Shader(prefix+"CampaignSky");
        foreach(var key in new[]{"DaySky","FarHighrise","NearHighrise"})
            Add("DropItTowerSky/"+key,1024,672);
        foreach(var pack in new[]{"Podium","Garage","Archive","Plant","Shallow","Cavern","Deep","Mantle","Core"})
        foreach(var role in new[]{"Base","Far","Near"})
        {
            bool hi=pack is "Podium" or "Garage" or "Archive";
            Add(prefix+pack+"-"+role,hi?1024:768,hi?672:504);
        }
        foreach(var p in new[]{"Mantle","Core"})Add(prefix+p+"-Flow",384,252);
        foreach(var role in new[]{"Base","Far","Near","Flow"})
        {
            if(defect=="missing "+role)continue;
            bool flow=role=="Flow",wrong=defect=="bad "+role;
            Add(Preview+role,wrong?128:flow?384:1024,flow?252:672);
        }
        static void Add(string p,int w,int h)=>Resources.Stock[p]=new Texture2D(p,w,h);
    }

    static void Atlas(CampaignPlan p,bool enabled,string defect)
    {
        Populate(defect);
        var a=CampaignBackdropAtlas.Open(false);
        Check(a!=null,"missing Optional Hell made ordinary Atlas fail");
        var paint=new Material();
        int reads=Resources.Reads.Count;
        bool valid=enabled&&defect is not "missing Near" and not "bad Base";
        bool flow=valid&&defect is not "missing Flow" and not "bad Flow";
        Check(Resources.Reads.Count(s=>s.StartsWith(Preview,StringComparison.Ordinal))==
            (enabled?(valid?4:3):0),"optional textures eagerly fetched or incomplete pack enabled");
        Check(Debug.Notes.Count==(enabled&&!valid?1:0),"fallback emitted unexpected/multiple notice");
        double top=Top(p),low=Low(p);
        string first="DropItJourneySky/";
        foreach(var (y,alpha) in new[]{(top+.2,0),(top,0),(top-.55,1),(top-2.5,2),(low+.55,1),(low,0),(low-.23,3),(low-2.73,4),(top-2.5,2),(top+1.3,0)})
        {
            // Pass the active preview even in the flag-off case to verify the
            // renderer still has no optional Art when the process didn't opt in.
            var v=Read(p,y);
            a.Draw(paint,Stock(p,y),v);
            Check(Resources.Reads.Count==reads,"renderer loaded synchronous content during a fall");
            string texA=paint.ReadTexture("_DaySky"),texB=paint.ReadTexture("_NextBase");
            float mix=paint.ReadFloat("_JourneyBlend");
            if(alpha==0||(!valid&&alpha<3))
                Check(texA==Deep&&texB==Deep&&mix==0,"fallback/default Deep changed");
            else if(alpha==1)
                Check(texA==Deep&&texB==Preview+"Base"&&Close(mix,.5f),"actual texture fade didn't use Deep + Hell");
            else if(alpha==2)
                Check(texA==Preview+"Base"&&texB==texA&&mix==0,"full coverage didn't normalize the double bind");
            else if(alpha==3)
                Check(texA==Deep&&texB==Mantle&&mix>0&&mix<1,"old Mantle arrival modified");
            else if(alpha==4)
                Check(texA.StartsWith(first+"Mantle",StringComparison.Ordinal)&&texB==texA&&mix==0,"interior Mantle modified");
            var shaderFlow=paint.ReadVector("_FlowMotion");
            if(alpha==2&&valid)
            {
                Check((shaderFlow.y!=0)==flow&&
                    paint.ReadTexture("_FluidA")== (flow?Preview+"Flow":"black"),"valid base did not survive missing/wrong optional Flow");
                Check(Close(shaderFlow.x,Stock(p,y).FlowPhase),"secret wall-clock used for flow");
            }
        }
        if(valid)
        {
            var v=Read(p,top-2.5,quiet:true);
            a.Draw(paint,Stock(p,top-2.5,quiet:true),v);
            var shaderFlow=paint.ReadVector("_FlowMotion");
            var pan=paint.ReadVector("_CityPan");
            Check(shaderFlow.x==0&&pan.x==0&&pan.z==0&&Close(pan.y,-.047f)&&Close(pan.w,-.072f),"reduced mode didn't bind fixed safe registration");
            Viewports(a,p,top);
        }
        a.Dispose();
        int optional=Resources.Unloads.Count(s=>s.StartsWith(Preview,StringComparison.Ordinal));
        var need=enabled?(valid?(defect=="missing Flow"?3:4):defect=="bad Base"?3:2):0;
        Check(optional==need&&Resources.Unloads.Distinct().Count()==Resources.Unloads.Count,
            "temporary pack retained or unloaded twice");
        Check(Resources.Unloads.Count(s=>s.StartsWith("DropItTowerSky/",StringComparison.Ordinal))==0,
            "unshared tower assets removed by optional close");
    }

    static void Viewports(CampaignBackdropAtlas a,CampaignPlan p,double top)
    {
        var t=new Material();
        foreach(double d in new[]{1.1,1.9,3.3,4.9})
        foreach(float aspect in new[]{4f/3,1.6f,2.4f})
        foreach(float x in new[]{-100,0,100})
        {
            Check(TowerSkyMotion.Fits(aspect,7.44f,.1f,185f),"legacy camera opt-in bounds changed");
            a.Draw(t,Stock(p,top-d,x:x),Read(p,top-d,x:x));
            var panner=t.ReadVector("_CityPan");
            foreach(float nx in new[]{-1f,0f,1f})
            foreach(float ny in new[]{-1f,0f,1f})
            for(int j=0;j<3;j++)
            {
                var (u,v)=TowerSkyMotion.Uv(nx,ny,aspect,j==0?0:j==1?panner.x:panner.z,j==0?0:j==1?panner.y:panner.w);
                double margin=Math.Min(Math.Min(u,1-u)*1024,Math.Min(v,1-v)*672);
                Check(margin>=14,"real bound Candidate uses clamp at valid aspect");
                minMargin=Math.Min(minMargin,margin);uvChecks++;
            }
        }
        Check(!TowerSkyMotion.Fits(1.0f,7.44f,.1f,185f)&&!TowerSkyMotion.Fits(2.5f,7.44f,.1f,185f),
            "enabled outside camera support");
    }

    static string Real(TowerStack tower,int fps,bool effects)
    {
        var s=new Fall();
        Check(s.SetStack(tower,developerMass:false,allowPickup:false),"certified stack didn't load");
        s.Aim(tower.CertifiedX);Check(s.Release(),"certified start");
        double top=Top(tower.Campaign),lo=Low(tower.Campaign);
        int visible=0,frames=0;
        while(s.State==Fall.Phase.Falling&&frames++<fps*1200)
        {
            s.Tick(1d/fps);
            if(!effects)continue;
            var v=Read(tower.Campaign,s.Bottom,time:s.Time,x:s.X);
            if(v.Visible)
            {
                Check(s.Bottom<top&&s.Bottom>lo,"actual Fall escaped the IF_ chamber");
                visible++;
            }
            else if(s.Bottom>lo+.2&&s.Bottom<top-2.8)
                Check(v.Blend==0,"phase was incoherent");
        }
        Check(s.State==Fall.Phase.Stopped&&s.StopFloor==tower.Campaign.Core,$"pre-existing certified route not reaching Core (floors {tower.FloorCount}, {fps} Hz, time {s.Time}, {s.State} at {s.StopFloor}, {s.Count} contacts)");
        Check(!effects||visible>0,"canonical run never rendered preview even once");
        var now=s.Time;var held=Read(tower.Campaign,s.Bottom,time:now,x:s.X);
        for(int i=0;i<15;i++)s.Tick(1d/60);
        Check(now==s.Time&&held.Equals(Read(tower.Campaign,s.Bottom,time:s.Time,x:s.X)),"art kept animating after standstill");
        return string.Join(";",Enumerable.Range(0,s.Count).Select(i=>$"{s.Events[i].Storey}:{s.Events[i].Time:R}:{s.Events[i].Resistance:R}:{s.Events[i].Energy:R}:{s.Events[i].Open}:{s.Events[i].IsFixture}:{s.Events[i].IsCoreTarget}"));
    }

    static void Main(string[] mainArgs)
    {
        bool on=mainArgs.Contains(InfernalBackdropPreview.Argument);
        Check(InfernalBackdropPreview.LaunchRequested==on,"actual launch gating");
        Check(!InfernalBackdropPreview.RequestedBy(null)&&!InfernalBackdropPreview.RequestedBy(new[]{"-campaignSlice","-campaignInfernalBackdropPreviewfalse"}),
            "nonexistent/wrong flag treated as yes");
        var full=CampaignFull.Build(41,Rooms,true,true,true,true);
        var micro=CampaignComposer.Build(41,Rooms,true,true,true,true);
        var single=new CampaignPlan(new[]{6,1,1,1,1,1,1,1,1,1},2);
        foreach(var plan in new[]{full.Campaign,micro.Campaign,single})
            Depths(plan,plan.At(CampaignPhase.Deep).First==plan.At(CampaignPhase.Deep).Last);
        Atlas(full.Campaign,on,null);
        if(on)
            foreach(string flaw in new[]{"missing Near","bad Base","missing Flow","bad Flow"})
                Atlas(full.Campaign,true,flaw);
        foreach(var tower in new[]{full,micro})
        {
            string baseline=Real(tower,60,false);
            foreach(int fps in new[]{30,60,144})
                Check(Real(tower,fps,on)==baseline,"renderer changed contact trace at a frame rate");
        }
        string optics=uvChecks==0?"stock camera path, no Hell allocation":$"{uvChecks:N0} UV samples, margin {minMargin:F2} px";
        Console.WriteLine($"PASS {checks:N0} assertions / Hell preview process {(on?"on":"off")}; {optics}; last-Deep-only; 382 and 38-floor certified traces at 30/60/144 unchanged. Unity bindings observed with stubs, no native Unity run.");
    }
}

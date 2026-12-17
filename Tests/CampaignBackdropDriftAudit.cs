using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

internal static class CheckCampaignBackdrop
{
    const ulong Rooms=3839;
    static int checks,samples;
    static double minMargin=1000,maxGroundMotion,maxBraceX,maxMarkerX;
    static void Check(bool yes,string what){checks++;if(!yes)throw new InvalidOperationException(what);}
    static bool Close(float a,float b)=>Math.Abs(a-b)<.00005;
    static readonly CampaignPhase[] Everyone=(CampaignPhase[])Enum.GetValues(typeof(CampaignPhase));

    static (float f0,float f1,float n0,float n1,float fx,float nx) Registration(CampaignPhase key)=>key switch
    {
        CampaignPhase.Tower=>(-.024f,.09f,-.057f,.30f,.09f,.17f),
        CampaignPhase.Ground=>(-.035f,.095f,-.09f,.147f,.075f,.137f),
        CampaignPhase.Garage=>(-.04f,.071f,-.08f,.146f,.072f,.119f),
        CampaignPhase.Archive=>(-.05f,.06f,-.065f,.12f,.072f,.119f),
        _=>(-.047f,.10f,-.072f,.172f,.067f+.003f*((int)key-(int)CampaignPhase.Plant),
                              .114f+.005f*((int)key-(int)CampaignPhase.Plant))
    };
    static (float far,float near) Layers(CampaignPhase key,float slide)
    {
        var p=Registration(key);return CampaignBackdropMotion.Layers(p.f0,p.f1,p.n0,p.n1,slide);
    }

    static void Uv(CampaignPhase phase,float progress)
    {
        var reg=Registration(phase);
        var (dy0,dy1)=Layers(phase,progress);
        var res=(int)phase>=(int)CampaignPhase.Plant?(w:768,h:504):(w:1024,h:672);
        foreach(var aspect in new[]{640f/480f,1440f/900f,1440f/600f})
        foreach(float x in new[]{-1f,0,1f})
        foreach(float y in new[]{-1f,0,1f})
        foreach(float pan in new[]{-.40f,0,.40f})
        for(int pass=0;pass<3;pass++)
        {
            var (u,v)=TowerSkyMotion.Uv(x,y,aspect,pass==0?0:pan*(pass==1?reg.fx:reg.nx),pass==0?0:pass==1?dy0:dy1);
            double distance=Math.Min(Math.Min(u,1-u)*res.w,Math.Min(v,1-v)*res.h);
            Check(distance>=12,"visible gutter on art plate");minMargin=Math.Min(minMargin,distance);samples++;
        }
    }

    static void Bounds(CampaignPlan plan)
    {
        Check(CampaignBackdropMotion.Read(plan,Fall.Start,0,false,false).Active==CampaignPhase.Tower,"startup not high above street");
        if(plan.DetachedCore)
            Check(CampaignBackdropMotion.Read(plan,-144,0,false,false).Active==CampaignPhase.Tower,"used technical catch as ground");
        var bad=CampaignBackdropMotion.Read(plan,double.PositiveInfinity,double.NaN,true,true);
        Check(bad.Active==CampaignPhase.Tower&&bad.SlideA==0&&bad.Lateral==0,"invalid input not parked");
        foreach(var phase in Everyone)
        {
            double entry=CampaignBackdropMotion.Entry(plan,phase);
            double end=Fall.SlabY(plan.At(phase).Last);
            for(int i=0;i<101;i++)
            {
                float slide=i/100f;Uv(phase,slide);
                var (far0,near0)=Layers(phase,0);
                var (far,near)=Layers(phase,slide);
                Check(far<=far0&&near<=near0&&near0-near>=far0-far,"motion went upward or reversed layers");
                if(i>0)Check(near<Layers(phase,(i-1)/100f).near,"near layer stopped moving inside phase");
            }
            if(phase==CampaignPhase.Ground)
            {
                var old=Layers(phase,0);
                var shot=CampaignBackdropMotion.Read(plan,end-1e-4,0,false,false);
                var now=Layers(phase,shot.SlideA);
                maxGroundMotion=Math.Max(maxGroundMotion,(old.near-now.near)*900*.5);
            }
            if(phase==CampaignPhase.Tower)continue;
            var left=CampaignBackdropMotion.Read(plan,entry,0,false,true);
            var arrive=CampaignBackdropMotion.Read(plan,entry-.00001,0,false,true);
            var leave=CampaignBackdropMotion.Read(plan,entry-CampaignBackdropMotion.RevealDistance+.00001,0,false,true);
            var after=CampaignBackdropMotion.Read(plan,entry-CampaignBackdropMotion.RevealDistance-.00001,0,false,true);
            Check(left.Active==left.Next&&left.Blend==0,"looked through unbroken phase boundary");
            Check(left.Active==arrive.Active&&arrive.Next==phase&&arrive.Blend<.000001,"discontinuous incoming blend");
            Check(after.Active==phase&&leave.Next==phase&&leave.Blend>.999999,"discontinuous outgoing blend");
            Check(Close(leave.SlideB,after.SlideA),"incoming parallax jumped at end of fade");
            Check(Close(left.SlideA,arrive.SlideA),"outgoing parallax jumped at start of fade");
            var quiet=CampaignBackdropMotion.Read(plan,entry-1.6,3,true,true);
            var gentle=CampaignBackdropMotion.Read(plan,entry-1.6,3,false,false);
            var accent=CampaignBackdropMotion.Read(plan,entry-1.6,3,false,true);
            Check(quiet.SlideA==0&&quiet.SlideB==0&&quiet.Lateral==0&&quiet.Blend==gentle.Blend,"reduced an animated layer");
            Check(CampaignBackdropMotion.Major(phase)?accent.Blend>gentle.Blend:accent.Blend==gentle.Blend,"large versus small transition");
        }
    }

    static string Trace(Fall s)
        => string.Join(";",Enumerable.Range(0,s.Count).Select(i=>$"{s.Events[i].Storey}:{s.Events[i].Time:R}:{s.Events[i].Resistance:R}:{s.Events[i].Energy:R}:{s.Events[i].Open}:{s.Events[i].IsFixture}:{s.Events[i].IsCoreTarget}"));

    static (Fall fall,List<CampaignPhase> marks,string optical) Real(TowerStack tower,int hz,bool effects,Fall prior=null)
    {
        var s=prior??new Fall();
        if(prior==null){Check(s.SetStack(tower,developerMass:false,allowPickup:false),"route Setup");s.Aim(tower.CertifiedX);Check(s.Release(),"release");}
        else Check(s.Retry(),"retry release");
        var timeline=new CampaignPhasePopTiming();
        var pooled=new UpperWindow(true);
        var plan=tower.Campaign;
        pooled.Begin(tower);
        var phases=new List<CampaignPhase>();
        CampaignPhase visible=CampaignPhase.Tower;
        double oldBottom=s.Bottom;
        var phaseChecks=new List<string>();
        double dt=1.0/hz;
        for(int j=0;j<20_000&&s.State==Fall.Phase.Falling;j++)
        {
            s.Tick(dt);
            pooled.Sync(s);
            Check(pooled.Active<=7,"hot room window exceeded seven");
            if(!effects)continue;
            var a=CampaignBackdropMotion.Read(plan,s.Bottom,s.X,false,true,s.Time);
            bool on=timeline.Observe(plan,s.State,s.Bottom,s.Time,!plan.DetachedCore||s.IsOpen(plan.CoreCeiling),
                out var cue,out float age);
            if(on&&cue!=visible)
            {
                double entry=CampaignBackdropMotion.CueEntry(plan,cue);
                Check(age==0&&oldBottom>=entry&&s.Bottom<entry,"fake pop before downward entry");
                Check(CampaignBackdropMotion.Stamp(cue).EndsWith("!")&&CampaignBackdropMotion.Stamp(cue).Split(' ').Length<=3,"verbose stamp");
                phases.Add(cue);phaseChecks.Add($"{a.Active}/{a.Next}:{a.Blend:R}:{a.SlideA:R}:{a.SlideB:R}:{a.Lateral:R}:{a.FlowPhase:R}");
            }
            visible=on?cue:CampaignPhase.Tower;
            oldBottom=s.Bottom;
        }
        Check(s.State==Fall.Phase.Stopped&&s.StopFloor==plan.Core,"certified non-cheat route never reached core");
        Check(s.Events[s.Count-1].IsCoreTarget==plan.DetachedCore,"core contact provenance");
        if(plan.DetachedCore)
        {
            Check(s.IsOpen(plan.CoreCeiling)&&s.OpenedCount==plan.Core,"prototype ended on the cap instead of the detached core");
            Check(s.Bottom==plan.SurfaceY(plan.Core,s.X),"core result inferred at the wrong surface");
        }
        if(effects)
        {
            var held=CampaignBackdropMotion.Read(tower.Campaign,s.Bottom,s.X,false,true,s.Time);
            double timeAtStop=s.Time;
            for(int j=0;j<66;j++)
            {
                s.Tick(1d/60);
                var now=CampaignBackdropMotion.Read(tower.Campaign,s.Bottom,s.X,false,true,s.Time);
                Check(now.Equals(held)&&s.Time==timeAtStop,"post-stop moved the skyline or lava");
                Check(!timeline.Observe(plan,s.State,s.Bottom,s.Time+j,true,out _,out _),"covered ending after contact");
            }
            Check(phases.SequenceEqual(Everyone.Where(CampaignBackdropMotion.Major)),"not exactly one stamp per true gate in order");
        }
        return(s,phases,string.Join(" ",phaseChecks));
    }

    static void Notice(CampaignPlan map)
    {
        var t=new CampaignPhasePopTiming();
        double edge=CampaignBackdropMotion.Entry(map,CampaignPhase.Cavern);
        Check(!t.Observe(map,Fall.Phase.Aiming,edge-10,0,true,out _,out _),"aiming can mint text");
        Check(t.Observe(map,Fall.Phase.Falling,edge-.3,4,true,out var p,out var age)&&p==CampaignPhase.Cavern&&age==0,"fast frames replayed stale markers");
        Check(t.Observe(map,Fall.Phase.Falling,edge+.2,4.2,true,out _,out var after)&&after>.19f,"upward bounce re-fired marker");
        Check(!t.Observe(map,Fall.Phase.Falling,edge-.5,5,true,out _,out _),"camera/rerender can re-fire marker");
        t.Reset();
        Check(t.Observe(map,Fall.Phase.Falling,edge-.3,1,true,out _,out age)&&age==0,"retry kept old one-shot flags");
        if(map.DetachedCore)
        {
            var cap=CampaignBackdropMotion.CueEntry(map,CampaignPhase.Core);
            Check(cap==Fall.SlabY(map.CoreCeiling)&&cap<CampaignBackdropMotion.Entry(map,CampaignPhase.Core),"core reveal boundary didn't wait for breakable cap");
            t.Reset();
            Check(t.Observe(map,Fall.Phase.Falling,cap-1,4,false,out p,out _)&&p!=CampaignPhase.Core,"Core was announced behind an unbroken cap");
            t.Reset();
            Check(t.Observe(map,Fall.Phase.Falling,cap+1,4,false,out p,out _)&&p!=CampaignPhase.Core,"Core announced before physically crossing cap");
            Check(t.Observe(map,Fall.Phase.Falling,cap-1,4.3,true,out p,out _)&&p==CampaignPhase.Core,"physical falling entry after cap was not shown");
        }
        var quiet=CampaignPhasePopTiming.Look(0,true);
        for(int i=0;i<69;i++)Check(CampaignPhasePopTiming.Look(i*.01f,true)==quiet&&quiet==(1f,0f,0f),"quiet mode flickered/scaled");
        for(int i=0;i<69;i++)
        {
            var look=CampaignPhasePopTiming.Look(i*.01f,false);
            Check(look.opacity>=0&&look.opacity<=1&&look.slide>=0&&look.slide<=1&&look.pulse>=0&&look.pulse<=.48f,"notice bloom or underflow");
        }
        Check(CampaignPhasePopTiming.Look(.8f,true)==(0f,0f,0f),"stale quiet card");
    }

    static void SafetyRects()
    {
        // Conservative bound at the narrowest live camera. The real post-stop
        // closeup has no stamp. Allow washer and brace extremal X/Z and shake.
        // Euler yaw + small tilt only reduce X for the pure pitch axis.
        var sizes=new[]{(640,480),(1440,900),(1440,600)};
        foreach(var (w,h) in sizes)
        {
            double a=w/(double)h;
            double m=7.44*a;
            double projectedX=(2.4+.84)*Math.Cos(Math.PI/20)+2.85*Math.Sin(Math.PI/20)+.055;
            double brace=.5+.5*projectedX/m;
            maxBraceX=Math.Max(maxBraceX,brace);
            Check(brace<.770,"caption could reach support at compact aspect");
            // Live washer + upper tilt envelope; badge is always above .724.
            double machineY=.5+.5*(.70+2.10+.18+3.06*Math.Sin(4*Math.PI/180))/7.44;
            maxMarkerX=Math.Max(maxMarkerX,machineY);
            Check(machineY<.735,"caption could reach washer");
        }
    }

    static void StampType()
    {
        // Upper bounds from the assets' actual ink + advance (including Í,
        // Ř, Ě, Ž and Á). Space Mono is the installed Czech fallback face.
        var captions=new[]{
            (CampaignPhase.Ground,"PŘÍZEMÍ!",3.01f,1.112f,4.90f),
            (CampaignPhase.Garage,"DO PODZEMÍ!",4.43f,1.112f,6.74f),
            (CampaignPhase.Cavern,"JESKYNĚ!",3.11f,1.080f,4.90f),
            (CampaignPhase.Mantle,"TADY TO ŽHNE!",4.93f,1.051f,7.96f),
            (CampaignPhase.Core,"JÁDRO!",2.51f,1.112f,3.68f),
        };
        foreach(var (w,h) in new[]{(640,480),(1440,900),(1440,600)})
        {
            float wPx=w*(CampaignStampFit.BadgeRight-CampaignStampFit.BadgeLeft)*(CampaignStampFit.Right-CampaignStampFit.Left);
            float hPx=h*(CampaignStampFit.BadgeTop-CampaignStampFit.BadgeBottom)*(CampaignStampFit.Top-CampaignStampFit.Bottom);
            float scale=MathF.Pow(w/1440f,.6f)*MathF.Pow(h/900f,.4f);
            var sizes=new List<float>();
            foreach(var (phase,words,advance,ink,fallback) in captions)
            {
                Check(CampaignBackdropMotion.Stamp(phase)==words,"caption changed; remeasure bundled Czech glyphs");
                float Size(float metricWidth,float metricHeight)=>
                    CampaignStampFit.Size(wPx/scale,hPx/scale,scale,metricWidth,metricHeight,words.Length)*scale;
                float size=Size(advance,ink), substitute=Size(fallback,.924f);
                float guard=2+words.Length*.5f;
                Check(size*advance+guard<=wPx+.001&&size*ink+2<=hPx+.001,"Bangers ink clipped");
                Check(substitute*fallback+guard<=wPx+.001&&substitute*.924+2<=hPx+.001&&substitute>=10,
                    "Czech fallback clipped or unusable at compact size");
                Check(size>= (h==900?34:h==480?17:23),"undersized Czech milestone at the reference viewport");
                if(phase==CampaignPhase.Garage)Check(size*ink>= (h==900?36:h==480?19:25),"Garage returned to tiny lettering");
                sizes.Add(size);
            }
            Check(sizes.Max()-sizes.Min()<=scale+.001,"one milestone shrank relative to its neighbors despite unused space");
            Console.WriteLine($"PASS Czech stamp optical sizes at {w}x{h}: {string.Join(", ",sizes.Select(x=>x.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)))} px, longest line and fallback fit");
        }
        Check(CampaignStampFit.Size(0,20,1,3,1,8)==0&&
            CampaignStampFit.Size(100,0,1,3,1,8)==0&&
            CampaignStampFit.Size(100,20,float.NaN,3,1,8)==0,"layout used invalid geometry");
    }

    static void Main()
    {
        var full=CampaignFull.Build(41,Rooms,true,true,true,true);
        var micro=CampaignComposer.Build(41,Rooms,true,true,true,true);
        Check(full.FloorCount==CampaignFull.FloorCount&&full.Campaign.DetachedCore&&full.FloorCount==382,"full plan wrong version");
        Check(micro.FloorCount==38&&!micro.Campaign.DetachedCore,"experimental micro contract changed");
        Check(CampaignBackdropMotion.Read(null,-2265,2,false,true).Active==CampaignPhase.Tower,"legacy 24 would enter a fake campaign");
        Bounds(full.Campaign);Bounds(micro.Campaign);
        Check(maxGroundMotion<10,"single storey dragged art too fast");
        Notice(full.Campaign);SafetyRects();StampType();
        double hot=CampaignBackdropMotion.Entry(full.Campaign,CampaignPhase.Mantle)-4;
        var lavaA=CampaignBackdropMotion.Read(full.Campaign,hot,0,false,true,1);
        var lavaB=CampaignBackdropMotion.Read(full.Campaign,hot,0,false,true,3);
        var lap=CampaignBackdropMotion.Read(full.Campaign,hot,0,false,true,1+CampaignBackdropMotion.LavaLoopSeconds);
        var calm=CampaignBackdropMotion.Read(full.Campaign,hot,0,true,true,3);
        Check(lavaA.FlowPhase>0&&lavaB.FlowPhase>lavaA.FlowPhase&&lavaA.Equals(lap),"flow stalled or popped on wrap");
        Check(calm.FlowPhase==0&&calm.SlideA==0&&calm.SlideB==0&&calm.Lateral==0,"reduced lava or drift still moves");
        Check(CampaignBackdropMotion.LavaClock(double.PositiveInfinity,false)==0&&
            CampaignBackdropMotion.LavaClock(-8,false)==0,"invalid lava time");
        foreach(double sec in new[]{0d,1d,17d,19_840d})
            Check(CampaignBackdropMotion.Read(null,hot,0,false,true,sec).FlowPhase==0,"legacy 24 sampled animated lava");
        foreach(var tower in new[]{full,micro})
        foreach(int hz in new[]{30,60})
        {
            var a=Real(tower,hz,false);
            var b=Real(tower,hz,true);
            string unchanged=Trace(b.fall);
            Check(unchanged==Trace(a.fall),"cosmetic route changed a physical contact");
            var c=Real(tower,hz,true,b.fall);
            Check(c.optical==b.optical&&unchanged==Trace(c.fall),"retry changed optical/physical path");
        }
        Console.WriteLine($"PASS {checks:N0} assertions / {samples:N0} actual view UV probes; edge margin ≥{minMargin:F3}px, at 640×480 / 1440×900 / 1440×600");
        Console.WriteLine($"PASS motion > near {CampaignBackdropMotion.NearAmplitude/2*900:F1}px max, far {CampaignBackdropMotion.FarAmplitude/2*900:F1}px max; one-floor ground {maxGroundMotion:F2}px; far support x≤{maxBraceX:F4}, washer y≤{maxMarkerX:F4}, card x≥.770 y≥.735");
        Console.WriteLine("PASS 382 ordinals incl detached CoreTarget + micro 38 at 30/60; ≤7 hot bays; base/visual physical traces and Retry equal; no claim before cap or after impact; reduced pinned; no Unity");
    }
}

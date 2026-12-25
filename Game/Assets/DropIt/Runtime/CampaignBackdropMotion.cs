using System;

namespace DropIt
{
    // Pure presentation math. Bottom is the real washer position; draw camera
    // overshoot, zoom, retries, pauses and shader time cannot choose a phase.
    internal static class CampaignBackdropMotion
    {
        public const float FarAmplitude=.055f,NearAmplitude=.158f;
        const double DriftDistance=46;
        // A caught washer sits exactly on a slab. Do not mix in the art
        // below it until it has physically passed that plane.
        public const double RevealDistance=2.60;
        internal readonly struct View
        {
            public readonly CampaignPhase Active,Next;
            public readonly float Blend,SlideA,SlideB,Lateral,FlowPhase;
            public View(CampaignPhase active,CampaignPhase next,float blend,float slideA,float slideB,float lateral,float flowPhase=0)
            { Active=active;Next=next;Blend=blend;SlideA=slideA;SlideB=slideB;Lateral=lateral;FlowPhase=flowPhase; }
        }

        public static double Entry(CampaignPlan plan,CampaignPhase phase)=>
            phase==CampaignPhase.Tower?Fall.Start:Fall.SlabY(plan.At(phase).First)+Fall.Spacing;

        public static double CueEntry(CampaignPlan plan,CampaignPhase phase)=>
            phase==CampaignPhase.Core&&plan.DetachedCore?Fall.SlabY(plan.CoreCeiling):Entry(plan,phase);

        static float Slide(CampaignPlan plan,CampaignPhase phase,double bottom)
        {
            double distance=Math.Max(0,Entry(plan,phase)-bottom);
            return (float)(distance/(DriftDistance+distance));
        }

        public static View Read(CampaignPlan plan,double bottom,double x,bool reduced,bool dramatic,double attemptSeconds=0)
        {
            if(plan==null||!double.IsFinite(bottom))return new(CampaignPhase.Tower,CampaignPhase.Tower,0,0,0,0);
            var shot=SampleAfterEntry(plan,bottom);
            float blend=shot.Blend;
            if(dramatic&&!reduced&&shot.Next!=shot.Active&&Major(shot.Next))
                blend=blend*blend*(3-2*blend); // faster reveal in the middle; smooth at both ends
            float lateral=reduced||!double.IsFinite(x)?0:(float)Math.Clamp(x*(.40/Fall.AimLimit),-.40,.40);
            float a=reduced?0:Slide(plan,shot.Active,bottom);
            float b=reduced?0:Slide(plan,shot.Next,bottom);
            // The one visual clock is the advancing physical attempt. A hit,
            // landing camera or Workshop cannot keep lava moving after a stop.
            return new(shot.Active,shot.Next,blend,a,b,lateral,LavaClock(attemptSeconds,reduced));
        }

        public const double LavaLoopSeconds=14;
        public static float LavaClock(double attemptSeconds,bool reduced)=>
            reduced||!double.IsFinite(attemptSeconds)||attemptSeconds<=0?0:
                (float)((attemptSeconds%LavaLoopSeconds)/LavaLoopSeconds);

        static CampaignPlan.Backdrop SampleAfterEntry(CampaignPlan plan,double bottom)
        {
            CampaignPhase active=CampaignPhase.Tower;
            for(int i=(int)CampaignPhase.Ground;i<=(int)CampaignPhase.Core;i++)
            {
                var next=(CampaignPhase)i;
                double travel=Entry(plan,next)-bottom;
                if(travel<=0)return new(active,active,0);
                if(travel<RevealDistance)
                {
                    float t=(float)(travel/RevealDistance);
                    return new(active,next,t*t*(3-2*t));
                }
                active=next;
            }
            return new(active,active,0);
        }

        // Negative Y moves the art down on screen. Keep a phase's authored
        // registration and cap its reversed travel below the validated budget.
        // Base/sky stays put; farther ink moves at most 35% of the close ink.
        public static (float far,float near) Layers(float far0,float far1,float near0,float near1,float slide)
        {
            float n=Math.Clamp((near1-near0)*.62f,0,NearAmplitude);
            float f=Math.Clamp(n*(FarAmplitude/NearAmplitude),0,Math.Max(0,(far1-far0)*.64f));
            return (far0-f*slide,near0-n*slide);
        }

        public static bool Major(CampaignPhase phase)=>phase==CampaignPhase.Ground||phase==CampaignPhase.Garage||
            phase==CampaignPhase.Cavern||phase==CampaignPhase.Mantle||phase==CampaignPhase.Core;

        public static string Stamp(CampaignPhase phase)=>phase switch
        {
            CampaignPhase.Ground=>"PŘÍZEMÍ!",
            CampaignPhase.Garage=>"DO PODZEMÍ!",
            CampaignPhase.Cavern=>"JESKYNĚ!",
            CampaignPhase.Mantle=>"TADY TO ŽHNE!",
            CampaignPhase.Core=>"JÁDRO!",
            _=>string.Empty
        };
    }

    // One visual cue on entering a band this attempt. Not an achievement, a
    // completion event, or a modifier of the drop. Never calls back to game.
    internal sealed class CampaignPhasePopTiming
    {
        public const double Duration=.70;
        double previous=Fall.Start,since;
        uint visited;
        CampaignPhase active=CampaignPhase.Tower;
        public void Reset(){previous=Fall.Start;since=0;visited=0;active=CampaignPhase.Tower;}

        public bool Observe(CampaignPlan plan,Fall.Phase state,double bottom,double time,bool coreCeilingOpen,
            out CampaignPhase phase,out float age)
        {
            phase=CampaignPhase.Tower;age=0;
            if(state!=Fall.Phase.Falling||plan==null||!double.IsFinite(bottom)||!double.IsFinite(time)||time<0)
            {
                if(state==Fall.Phase.Aiming)Reset();
                else active=CampaignPhase.Tower;
                return false;
            }
            if(bottom<previous)
            {
                for(int i=(int)CampaignPhase.Ground;i<=(int)CampaignPhase.Core;i++)
                {
                    uint bit=1u<<i;
                    if((visited&bit)!=0||!CampaignBackdropMotion.Major((CampaignPhase)i))continue;
                    if((CampaignPhase)i==CampaignPhase.Core&&plan.DetachedCore&&!coreCeilingOpen)continue;
                    double entry=CampaignBackdropMotion.CueEntry(plan,(CampaignPhase)i);
                    if(previous>=entry&&bottom<entry)
                    {
                        // If a proof sweeps multiple bands in one update, show
                        // only the newest one rather than scheduling stale cues.
                        visited|=bit;active=(CampaignPhase)i;since=time;
                    }
                }
                previous=bottom;
            }
            double elapsed=time-since;
            if(active==CampaignPhase.Tower||elapsed<0||elapsed>=Duration)return false;
            phase=active;age=(float)elapsed;
            return true;
        }

        public static (float opacity,float slide,float pulse) Look(float age,bool quiet)
        {
            if(!float.IsFinite(age)||age<0||age>=Duration)return (0,0,0);
            if(quiet)return (1,0,0);
            float Ease(float a){ a=Math.Clamp(a,0,1);return a*a*(3-2*a); }
            float inTime=Ease(age/.12f);
            float outTime=1-Ease((age-.52f)/.18f);
            return (inTime*outTime,1-inTime,.48f*Ease(age/.115f)*(1-Ease((age-.115f)/.36f)));
        }
    }
}

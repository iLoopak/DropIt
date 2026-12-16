using System;

namespace DropIt
{
    internal enum WorkshopGuideSurface { Closed, Covered, Map, Practice }
    internal enum WorkshopGuideCue
    {
        None, Intro, Insight, PreviewImpulse, PreviewRaz, PreviewService,
        ImpulseSafe, ImpulsePrepare, ImpulseWait, ImpulseReady, ImpulseReadyNoMarker, ImpulseSpent, ImpulseClear, ImpulseRetry,
        RazSafe, RazPrepare, RazWait, RazReady, RazArmed, RazSpent, RazHeld, RazThrough, RazSeam,
        ServiceSafe, ServicePrepare, ServiceDrop, ServiceNow, ServiceBreak, ServiceHeld, ServiceThrough, ServiceSeam
    }

    // One instance per DropGame, no PlayerPrefs, saves, quotes or inferred
    // ownership. Input is observation after the original modal has acted.
    internal sealed class WorkshopGuideState
    {
        bool sawIntro, intro, explored;
        internal const string Flag="-campaignWorkshopGuide",VoiceFlag="-campaignWorkshopGuideVoice";
        internal static bool Allowed(bool flag,bool isCampaign,bool micro,bool developer)
            =>flag&&isCampaign&&!micro&&!developer;
        internal static bool PanelClear(bool fullMap,bool coreSheet,bool purchaseArmed)
            =>fullMap&&!coreSheet&&!purchaseArmed;

        internal WorkshopGuideCue Present(WorkshopGuideSurface surface,WorkshopGuideCue contextual,
            bool dismiss=false,bool navigate=false)
        {
            if(surface==WorkshopGuideSurface.Closed)
            {intro=explored=false;return WorkshopGuideCue.None;}
            if(surface==WorkshopGuideSurface.Covered)return WorkshopGuideCue.None;
            if(surface==WorkshopGuideSurface.Practice){intro=false;return contextual;}
            if(!sawIntro)
            {
                sawIntro=intro=true;
                return WorkshopGuideCue.Intro; // don't count the edge that opened the sheet
            }
            explored|=navigate;
            if(intro&&(dismiss||navigate))intro=false;
            return intro?WorkshopGuideCue.Intro:explored?contextual:WorkshopGuideCue.None;
        }

        internal static WorkshopGuideCue Map(string item,bool impulseTrial,bool razTrial)=>item switch
        {
            // A truthful description of the existing aid, not a Buy or a quote.
            "read.prusvit"=>WorkshopGuideCue.Insight,
            "steer.impulse" when impulseTrial=>WorkshopGuideCue.PreviewImpulse,
            "strike.coupler" when razTrial=>WorkshopGuideCue.PreviewRaz,
            _=>WorkshopGuideCue.None
        };

        // A voice key belongs only to a short stable gameplay event. Hover,
        // a documented eye-line/tap and directional focus have NO voice keys.
        internal static string Voice(WorkshopGuideCue cue)=>cue switch
        {
            WorkshopGuideCue.Intro=>"guide_intro",
            WorkshopGuideCue.ServicePrepare=>"service_ready",
            WorkshopGuideCue.ServiceBreak=>"service_break",
            WorkshopGuideCue.RazPrepare=>"raz_ready",
            WorkshopGuideCue.ImpulsePrepare=>"impulse_ready",
            _=>null
        };

        internal static string Line(WorkshopGuideCue cue)=>cue switch
        {
            WorkshopGuideCue.Intro=>"Jsem servisačka. Vyber díl a řeknu ti, co dělá.",
            WorkshopGuideCue.Insight=>"Průsvit při míření ukáže, kudy vedou spáry v deskách.",
            WorkshopGuideCue.PreviewImpulse=>"Ve zkoušce tě nabitý impuls jednou posune do strany.",
            WorkshopGuideCue.PreviewRaz=>"Ve zkoušce přidá závaží sílu proti následující desce.",
            WorkshopGuideCue.PreviewService=>"Klapka uvolní pračku, když ji zastaví výztuha.",
            WorkshopGuideCue.ImpulseSafe=>"Spáru projedeš rovně, bez impulzu.",
            WorkshopGuideCue.ImpulsePrepare=>"Proleť kroužkem a počkej na šipku.",
            WorkshopGuideCue.ImpulseWait=>"Kroužek teprve nabije jeden boční posun.",
            WorkshopGuideCue.ImpulseReady=>"Máš jeden posun. Vyznačený směr vede ke spáře.",
            WorkshopGuideCue.ImpulseReadyNoMarker=>"Máš nabitý boční posun.",
            WorkshopGuideCue.ImpulseSpent=>"Teď jen sleduj, kam posun pračku pošle.",
            WorkshopGuideCue.ImpulseClear=>"Tady stačil jediný posun o čtvrt metru.",
            WorkshopGuideCue.ImpulseRetry=>"Každý nový pokus začíná bez nabitého impulzu.",
            WorkshopGuideCue.RazSafe=>"Tahle dráha vede spárou i bez závaží.",
            WorkshopGuideCue.RazPrepare=>"Seber závaží. Až ho máš, stiskni E.",
            WorkshopGuideCue.RazWait=>"Počkej, až pračka sebere závaží.",
            WorkshopGuideCue.RazReady=>"Závaží pomůže s průrazem příští desky.",
            WorkshopGuideCue.RazArmed=>"Ráz je nasazený pro příští náraz.",
            WorkshopGuideCue.RazSpent=>"Pád pokračuje bez náboje.",
            WorkshopGuideCue.RazHeld=>"Bez včasného Rázu tahle výztuha drží.",
            WorkshopGuideCue.RazThrough=>"Ráz pomohl prorazit výztuhu.",
            WorkshopGuideCue.RazSeam=>"Spárou ses dostal dál bez Rázu.",
            WorkshopGuideCue.ServiceSafe=>"Spáru projedeš bez uvolnění klapky.",
            WorkshopGuideCue.ServicePrepare=>"Když tě výztuha zastaví, stiskni E.",
            WorkshopGuideCue.ServiceDrop=>"Počkej, až výztuha pračku zastaví.",
            WorkshopGuideCue.ServiceNow=>"Je tu krátká chvíle, kdy můžeš pračku uvolnit.",
            WorkshopGuideCue.ServiceBreak=>"Třes se, betone! Pračka padá o patro dál.",
            WorkshopGuideCue.ServiceHeld=>"Příště uvolni klapku hned po zastavení.",
            WorkshopGuideCue.ServiceThrough=>"Klapka ti přidala jedno patro.",
            WorkshopGuideCue.ServiceSeam=>"Pračka projela spárou bez klapky.",
            _=>""
        };

        // Authored description height cannot bleed into a later CTA. This
        // is expressed in the parent's unscaled top-left coordinate system.
        internal static float ParagraphHeight(float top,float height,float nextControlTop)
        {
            if(!float.IsFinite(top)||!float.IsFinite(height)||!float.IsFinite(nextControlTop)||height<=0)return 0;
            return Math.Max(0,Math.Min(height,nextControlTop-top-2));
        }
    }
    // One spoken lease, updated only after the actual preparation/action
    // state. Focus loss and timed-input onset cancel, never replay on resume.
    internal sealed class WorkshopGuideVoiceState
    {
        WorkshopGuideSurface previous;
        WorkshopGuideCue last;
        bool primerPlayed,seenIntroCue;
        internal (bool Stop,string Play) Follow(WorkshopGuideSurface surface,WorkshopGuideCue cue,bool audible)
        {
            bool changed=surface!=previous||cue!=last;
            bool firstIntro=cue==WorkshopGuideCue.Intro&&!seenIntroCue;
            if(cue==WorkshopGuideCue.Intro)seenIntroCue=true;
            if(previous!=surface&&(previous==WorkshopGuideSurface.Practice||surface==WorkshopGuideSurface.Practice))
                primerPlayed=false;
            previous=surface;last=cue;
            if(!audible||surface is WorkshopGuideSurface.Closed or WorkshopGuideSurface.Covered)
                return (true,null);
            if(!changed)return (false,null);

            if(cue==WorkshopGuideCue.Intro&&!firstIntro)return (true,null);
            string clip=WorkshopGuideState.Voice(cue);
            bool primer=cue is WorkshopGuideCue.ServicePrepare or WorkshopGuideCue.RazPrepare or WorkshopGuideCue.ImpulsePrepare;
            if(primer)
            {
                if(primerPlayed)return (false,null);
                primerPlayed=true;
            }
            if(clip!=null)return (true,clip);
            bool silentAction=cue is WorkshopGuideCue.ServiceNow or WorkshopGuideCue.RazReady or
                WorkshopGuideCue.ImpulseReady or WorkshopGuideCue.ImpulseReadyNoMarker or WorkshopGuideCue.RazSafe or WorkshopGuideCue.ServiceSafe or
                WorkshopGuideCue.ImpulseSafe or WorkshopGuideCue.ImpulseSpent or WorkshopGuideCue.RazArmed or
                WorkshopGuideCue.RazHeld or WorkshopGuideCue.ServiceHeld or WorkshopGuideCue.ImpulseRetry;
            return (surface==WorkshopGuideSurface.Map||cue==WorkshopGuideCue.None||silentAction,null);
        }
    }
}

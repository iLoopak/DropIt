using System;
using System.Collections.Generic;

namespace DropIt
{
    internal static class CampaignRelayEntry
    {
        internal const string Flag="-campaignRelayPilot",CueFlag="-campaignRelayCuePreview";
        // Never reinterpret a refused request as a stock wallet, a default
        // new game, a user-authorized V1 copy, a practice, or a dev run.
        internal static FirstMilestoneLaunch.Intent Select(string[] args,bool desktop)
        {
            if(args==null||args.Length<2)return FirstMilestoneLaunch.Intent.Off;
            int request=0,slice=0,art=0,cue=0;
            var narrow=new List<string>{args[0]};
            for(int i=1;i<args.Length;i++)
            {
                string a=args[i];
                if(a?.StartsWith("-campaignRelay",StringComparison.OrdinalIgnoreCase)==true)
                {
                    if(a==Flag){request++;narrow.Add(FirstMilestoneLaunch.Flag);}
                    else if(a==CueFlag){cue++;narrow.Add("-noShake");}
                    else return FirstMilestoneLaunch.Intent.Refuse;
                }
                else if(a=="-campaignSlice"||a=="-campaignArtPilot")
                {
                    if(a=="-campaignSlice")slice++;else art++;
                    // Keep the position occupied while validating arguments:
                    // "-logFile -campaignSlice file.log" is not a valid launch.
                    narrow.Add("-noShake");
                }
                else narrow.Add(a);
            }
            if(request==0&&cue==0)return FirstMilestoneLaunch.Intent.Off;
            if(request!=1||slice!=1||art>1||cue>1)return FirstMilestoneLaunch.Intent.Refuse;
            return FirstMilestoneLaunch.Select(narrow.ToArray(),desktop);
        }
    }

    // App-instance choice, never persisted into Mixed24 or a save migration.
    // Diagnostic command lines keep their existing entry contracts.
    internal static class DropItModeMenu
    {
        internal static bool Available(string[] args,bool desktop)
        {
            if(!desktop||args==null||args.Length<1)return false;
            for(int i=1;i<args.Length;i++)
            {
                string flag=args[i];
                if(flag=="-reducedMotion"||flag=="-noShake"||flag=="-force-metal")continue;
                if(flag!="-screen-width"&&flag!="-screen-height"&&flag!="-screen-fullscreen"&&flag!="-logFile")
                    return false;
                if(++i>=args.Length||string.IsNullOrEmpty(args[i])||args[i].StartsWith("-",StringComparison.Ordinal))
                    return false;
                string value=args[i];
                if(flag=="-logFile"){if(string.IsNullOrWhiteSpace(value))return false;continue;}
                if(flag=="-screen-fullscreen"){if(value!="0"&&value!="1")return false;continue;}
                if(!int.TryParse(value,System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture,out int pixels)||pixels<1||pixels>16384)return false;
            }
            return true;
        }

        internal enum Mode { Short,Relay,Campaign }
        internal static Mode Next(Mode current,Mode button)=>
            button!=Mode.Relay&&button!=Mode.Campaign||button==current?Mode.Short:button;
        internal static Mode Select(string[] args,bool desktop,Mode requested)=>
            Available(args,desktop)&&(requested==Mode.Relay||requested==Mode.Campaign)?requested:Mode.Short;
        internal static bool Relay(string[] args,bool desktop,bool selected)
            => selected&&Available(args,desktop);

        // A genuine player choice reopens the existing ordinary-campaign V1;
        // it must not imply a private pilot, a migrated save or an instant buy.
        internal static CampaignWallet OpenCampaign(string[] args,bool desktop,Mode chosen,
            bool ready,Fall body,Func<ICampaignWalletStore> stock)
        {
            if(Select(args,desktop,chosen)!=Mode.Campaign||!ready||body?.State!=Fall.Phase.Aiming||
                !CampaignCredits.IsFull(body)||body.HasCampaignRaz||body.Count!=0||stock==null)return null;
            var store=stock();if(store==null)return null;
            var account=new CampaignWallet(store);return account.Available?account:null;
        }

        // Pixel-space safe corridor between the original aim/retry and reroll
        // controls. Tiny portrait windows stack the choices instead of covering them.
        internal readonly struct Box
        {
            internal readonly float X,Y,W,H;
            internal Box(float x,float y,float width,float height){X=x;Y=y;W=width;H=height;}
        }
        internal static Box Slot(int width,int height,float ui,bool campaign)
        {
            ui=Math.Max(.01f,ui);
            float left=264*ui+6,right=width-302*ui-6;
            bool stacked=right-left<166;
            float w=Math.Max(1,Math.Min(142,stacked?right-left:(right-left-6)*.5f));
            float h=Math.Min(34,Math.Max(24,28*ui));
            float x=(left+right)*.5f;
            float y=height-Math.Min(12,Math.Max(4,8*ui))-h;
            return stacked?new Box(x-w*.5f,y-(campaign?0:h+4),w,h):
                new Box(x+(campaign?3:-w-3),y,w,h);
        }
    }

    // Mounted by the real campaign host. Same payment rules, quote, shop
    // and two-impact ending as the existing campaign, different file schema.
    internal sealed class CampaignRelayAccount : IRelayTrace
    {
        internal Core51Pilot Ledger {get;}
        internal CampaignRelayCourse Course=>Notes?.Course;
        internal CampaignRelayNotes Notes {get; private set;}
        internal Fall.RelayFlight Flight {get; private set;}
        internal int Capacity=>Course?.Capacity(Ledger.DeepestOpen)??0;
        internal bool CanRepeat=>Ledger.Available&&Flight==null&&Notes?.Learned>0;
        internal bool Gained {get; private set;}
        internal bool LastRefill {get; private set;}
        internal readonly bool CuePreview,PlayerMode;
        internal enum OpeningMiss { None, Ring, Arrow }
        internal OpeningMiss FirstMiss {get; private set;}
        internal enum ConferenceResult { None, Clear, Refilled, SpentRefill }
        internal ConferenceResult SecondForkResult {get; private set;}
        bool repeat;

        internal static CampaignRelayAccount Open(string root,string quote,bool playerMode=false)
        {
            if(!Core51PublicEntry.ReadPrice(quote,out int price)||!Core51File.TryRelay(root,out var store))return null;
            var account=new CampaignRelayAccount(store,price,false,playerMode);
            return account.Ledger.Available?account:null;
        }
        internal static CampaignRelayAccount PreviewCue(string quote)=>
            Core51PublicEntry.ReadPrice(quote,out int price)?new CampaignRelayAccount(new CueLedger(),price,true):null;
        internal CampaignRelayAccount(ICore51Store store,int price):this(store,price,false){}
        CampaignRelayAccount(ICore51Store store,int price,bool cuePreview,bool playerMode=false)
        {
            CuePreview=cuePreview;PlayerMode=playerMode;
            Ledger=new Core51Pilot(store,price,this);
        }
        // Same physical receipt and purchase contract, but the explicit
        // preview cannot read, change or import any player's account.
        sealed class CueLedger : ICore51Store,IRelayLedger
        {
            Core51State current=Core51State.FromV1(default);
            public bool RelayOnly=>true;
            public bool TryReadOrImport(out Core51State state){state=current;return true;}
            public bool Commit(in Core51State expected,in Core51State next)
            {
                if(!current.Same(expected)||!next.CanFollow(expected))return false;
                current=next;return true;
            }
        }
        internal TowerStack Install(TowerStack stock)
        {
            if(Flight!=null)throw new InvalidOperationException("Cannot replace a falling course.");
            Notes=new CampaignRelayNotes(new CampaignRelayCourse(stock,PlayerMode));
            repeat=Gained=LastRefill=false;FirstMiss=OpeningMiss.None;SecondForkResult=ConferenceResult.None;
            return Course.Deck;
        }
        internal bool Repeat(Fall body)
        {
            if(!CanRepeat||body?.Stack!=Course.Deck||body.State!=Fall.Phase.Aiming||
                body.AimX!=Notes.Aim||body.DeveloperMass)return false;
            return repeat=true;
        }
        internal void Disarm()=>repeat=false;
        bool IRelayTrace.CanArm(Fall sim)=>Fall.RelayFlight.Eligible(sim,Course)&&Flight==null&&
            (!repeat||CanRepeat&&sim.AimX==Notes.Aim&&Notes.Learned<=Course.Proven(Ledger.DeepestOpen));
        void IRelayTrace.Begin(Fall sim,int open)
        {
            Flight=new Fall.RelayFlight(sim,Course,open,repeat?Notes:null);
            repeat=Gained=LastRefill=false;FirstMiss=OpeningMiss.None;SecondForkResult=ConferenceResult.None;
        }
        bool IRelayTrace.Prove(Fall sim,int open)=>Flight?.Prove(sim,open)==true;
        void IRelayTrace.Close(bool paid)
        {
            if(Flight==null)return;
            if(paid)
            {
                if(PlayerMode&&Flight.Capacity==1&&Flight.Spent==0&&Flight.Body.StopFloor<=Course[0].Rank)
                    FirstMiss=Flight.LastCue<0?OpeningMiss.Ring:OpeningMiss.Arrow;
                Notes.Remember(Flight);
                Gained=Capacity>Flight.Capacity;
                LastRefill=Flight.Refilled;
                if(PlayerMode&&Gained&&Flight.Capacity==4&&Flight.Spent>=4&&Flight.AutoMoves<4&&
                    Flight.Body.StopFloor>=Course[4].Rank)
                    SecondForkResult=Flight.Refilled
                        ?Flight.Spent>4?ConferenceResult.SpentRefill:ConferenceResult.Refilled
                        :Flight.Turn(3)==-Course[3].BonusSide?ConferenceResult.Clear:ConferenceResult.None;

            }
            Flight.Dispose();Flight=null;repeat=false;
        }
    }
}

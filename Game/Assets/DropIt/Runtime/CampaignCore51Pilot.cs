using System;
using System.Globalization;

namespace DropIt
{
    // Explicit, locally configured development pilot. A release must omit the
    // private text asset; no quoted price is built into the source or CLI.
    internal static class Core51Policy
    {
        public const string Flag="-campaignCore51Preview", Resource="DropIt/PrivatePilots/Core51";
        public const string SkillId="secret.core_spin";
        const string Prefix="DROPIT-OFFLINE-CORE51-1:";
        public static bool Wants(string[] args)
        {
            int n=0;if(args!=null)foreach(string arg in args)if(arg==Flag)n++;
            return n==1;
        }
        public static Core51Pilot Open(string[] args,bool desktop,bool campaign,bool diagnostic,Fall sim,
            Func<string> offlineConfig,Func<ICore51Store> storage)
        {
            if(!Wants(args)||!CampaignWalletEntry.Allows(args,desktop,campaign,diagnostic,sim)||
                Array.IndexOf(args,"-rewind")>=0||Array.IndexOf(args,"-replay")>=0||
                !ReadPrice(offlineConfig?.Invoke(),out int price)||storage==null)return null;
            return new Core51Pilot(storage(),price);
        }
        public static bool ReadPrice(string content,out int price)
        {
            price=0;
            string text=content?.TrimEnd('\r','\n');
            if(text==null||text.Length>Prefix.Length+9||!text.StartsWith(Prefix,StringComparison.Ordinal))return false;
            return int.TryParse(text.Substring(Prefix.Length),NumberStyles.None,CultureInfo.InvariantCulture,out price)&&price>0;
        }
    }

    internal enum Core51Outcome { None, Reveal, Remind, Win, AlreadyWon }

    // One immutable aggregate: gross old campaign calculation, optional debit,
    // settled core milestones and the current exact attempt. Keeping v1 math
    // inside it preserves the same money across all verified gameplay paths.
    internal readonly struct Core51State
    {
        public readonly long Revision, LastRun, ActiveRun, FirstCoreRun, WinningRun;
        public readonly CampaignWalletState Earned;
        public readonly Guid Session, Purchase;
        public readonly int Debit;
        public readonly bool Equipped;
        public Core51State(long revision,CampaignWalletState earned,long last,long active=0,long first=0,long win=0,
            Guid session=default,Guid purchase=default,int debit=0,bool equipped=false)
        {Revision=revision;Earned=earned;LastRun=last;ActiveRun=active;FirstCoreRun=first;WinningRun=win;
         Session=session;Purchase=purchase;Debit=debit;Equipped=equipped;}
        public static Core51State FromV1(CampaignWalletState v1)=>new(1,v1,v1.Receipt.Attempt);
        public bool Seen=>FirstCoreRun>0;
        public bool Owned=>Purchase!=Guid.Empty;
        public bool Won=>WinningRun>0;
        public int Balance=>Earned.Balance-Debit;
        public bool Valid=>Revision>0&&Revision<long.MaxValue-1&&Earned.Valid&&
            LastRun>=Earned.Receipt.Attempt&&LastRun<long.MaxValue-1&&
            ActiveRun>=0&&(ActiveRun==0||ActiveRun==LastRun&&ActiveRun>Earned.Receipt.Attempt&&Session!=Guid.Empty)&&
            FirstCoreRun>=0&&FirstCoreRun<=Earned.Receipt.Attempt&&WinningRun>=0&&WinningRun<=Earned.Receipt.Attempt&&
            (!Won||Owned&&WinningRun>FirstCoreRun)&&(!Owned||Seen)&&(!Equipped||Owned)&&
            (Owned?Debit>0&&Debit<=Earned.Balance:Debit==0);
        public Core51State Change(CampaignWalletState? earned=null,long? last=null,long? active=null,long? first=null,
            long? win=null,Guid? session=null,Guid? purchase=null,int? debit=null,bool? equipped=null)=>
            new(Revision+1,earned??Earned,last??LastRun,active??ActiveRun,first??FirstCoreRun,win??WinningRun,
                session??Session,purchase??Purchase,debit??Debit,equipped??Equipped);
        public bool CanFollow(in Core51State prev)
        {
            if(!Valid||!prev.Valid||Revision!=prev.Revision+1||LastRun<prev.LastRun||LastRun>prev.LastRun+1||
                Earned.Revision<prev.Earned.Revision||Earned.Revision>prev.Earned.Revision+1||
                Earned.Receipt.Attempt<prev.Earned.Receipt.Attempt||Earned.DeepestOpen<prev.Earned.DeepestOpen||
                (Earned.Cabinets&prev.Earned.Cabinets)!=prev.Earned.Cabinets||prev.Earned.Insight&&!Earned.Insight||
                prev.Seen&&FirstCoreRun!=prev.FirstCoreRun||prev.Won&&WinningRun!=prev.WinningRun||
                prev.Owned&&(Purchase!=prev.Purchase||Debit!=prev.Debit||Equipped!=prev.Equipped))return false;
            if(Earned.Revision==prev.Earned.Revision&&!Earned.Same(prev.Earned))return false;
            if(Session!=prev.Session)return Session!=Guid.Empty&&ActiveRun==0&&LastRun==prev.LastRun&&
                Earned.Same(prev.Earned)&&FirstCoreRun==prev.FirstCoreRun&&WinningRun==prev.WinningRun&&Purchase==prev.Purchase;
            if(LastRun>prev.LastRun)return prev.ActiveRun==0&&ActiveRun==LastRun&&Earned.Same(prev.Earned)&&
                FirstCoreRun==prev.FirstCoreRun&&WinningRun==prev.WinningRun&&Purchase==prev.Purchase;
            if(!prev.Seen&&Seen&&(ActiveRun!=0||FirstCoreRun!=prev.ActiveRun||FirstCoreRun!=Earned.Receipt.Attempt))return false;
            if(!prev.Won&&Won&&(!prev.Equipped||ActiveRun!=0||WinningRun!=prev.ActiveRun||WinningRun!=Earned.Receipt.Attempt))return false;
            if(!prev.Owned&&Owned&&(!prev.Seen||prev.ActiveRun!=0||ActiveRun!=0||!Earned.Same(prev.Earned)||!Equipped))return false;
            return true;
        }
        public bool Same(in Core51State b)=>Revision==b.Revision&&Earned.Same(b.Earned)&&LastRun==b.LastRun&&
            ActiveRun==b.ActiveRun&&FirstCoreRun==b.FirstCoreRun&&WinningRun==b.WinningRun&&Session==b.Session&&
            Purchase==b.Purchase&&Debit==b.Debit&&Equipped==b.Equipped;
    }
    internal interface IRelayLedger
    {
        bool RelayOnly {get;}
    }
    internal interface ICore51Store
    {
        bool TryReadOrImport(out Core51State state);
        bool Commit(in Core51State expected,in Core51State next);
    }

    // Exact evidence predicate of the dormant guard, proven on the detached
    // shape. Session and serial are checked before this predicate is reached.
    internal static class Core51Evidence
    {
        public static bool Matches(Fall sim,TowerStack original,in CampaignCoreHit hit)
        {
            if(!ReferenceEquals(sim?.Stack,original)||original?.Campaign?.DetachedCore!=true||hit.DebugOrProof||
                sim.DeveloperMass||sim.State!=Fall.Phase.Stopped||sim.Count<2)return false;
            var plan=original.Campaign;
            var cap=sim.Events[sim.Count-2];var target=sim.Events[sim.Count-1];
            return hit.Seed==original.Seed&&hit.Storey==plan.Core&&hit.X==sim.X&&hit.DepthMetres==sim.Depth&&
                sim.StopFloor==plan.Core&&sim.OpenedCount==plan.Core&&sim.Bottom==plan.SurfaceY(plan.Core,sim.X)&&
                sim.IsOpen(plan.CoreCeiling)&&!sim.IsOpen(plan.Core)&&cap.Storey==plan.CoreCeiling&&cap.Open&&
                !cap.IsCoreTarget&&!cap.Bypassed&&!cap.IsFixture&&target.IsCoreTarget&&target.Storey==plan.Core&&
                !target.Open&&!target.Bypassed&&!target.Boosted&&!target.IsFixture&&target.Time>cap.Time&&target.X==hit.X;
        }
    }

    internal sealed class Core51Pilot : ICampaignEconomyFlow
    {
        readonly ICore51Store store;
        readonly IRelayTrace relay;
        internal int DeepestOpen=>Available?state.Earned.DeepestOpen:0;
        readonly int price;
        Core51State state;
        Fall body;
        TowerStack course;
        Guid equipmentAtRelease;
        CampaignCoreHit? pending;
        long pendingRun;
        Core51Outcome outcome;
        public bool Available {get; private set;}
        public EconomyProfile Profile=>new(state.Revision,state.Balance,state.Earned.VerifiedIntro,
            state.Earned.DeepestOpen>CampaignCredits.FirstBrace,state.Earned.DeepestOpen>CampaignCredits.Ground,
            state.Earned.Insight,state.Earned.Receipt);
        public bool CanBuy=>Available&&body==null&&state.Earned.VerifiedIntro&&!state.Earned.Insight&&
            state.Balance>=RunEconomy.InsightCost;
        public bool CanPractice=>Available&&body==null&&state.Earned.VerifiedIntro;
        public bool Seen=>Available&&state.Seen;
        public bool Owned=>Available&&state.Owned;
        public bool Won=>Available&&state.Won;
        public bool Equipped=>Owned&&state.Equipped;
        public int Quote=>Seen&&!Owned?price:0;
        public bool CanBuyCore=>Seen&&!Owned&&body==null&&state.ActiveRun==0&&state.Balance>=price;
        public long ActiveRun=>body!=null?state.ActiveRun:0;

        public Core51Pilot(ICore51Store store,int price):this(store,price,null){}
        internal Core51Pilot(ICore51Store store,int price,IRelayTrace relay)
        {
            this.store=store;this.price=price;this.relay=relay;
            // Do not even read or reserve the wrong wallet.
            if((store is IRelayLedger isolated&&isolated.RelayOnly)!=(relay!=null))return;
            if(price<=0||store==null||!store.TryReadOrImport(out state)||!state.Valid){state=default;return;}
            // A genuine new session invalidates abandoned reservations, not
            // paid progress. Another instance can never settle an old lease.
            Available=Save(state.Change(session:Guid.NewGuid(),active:0));
        }
        bool Save(in Core51State next)
        {
            if(!next.Valid||!store.Commit(state,next)){Available=false;return false;}
            state=next;return true;
        }
        public long Begin(Fall sim)
        {
            outcome=Core51Outcome.None;
            if(!Available||body!=null||state.ActiveRun!=0||state.LastRun>=long.MaxValue-2||
                (relay==null?!CampaignCredits.IsFull(sim):!CampaignCredits.IsRelay(sim)||!relay.CanArm(sim))||
                sim.State!=Fall.Phase.Falling||sim.Count!=0||
                sim.OpenedCount!=0||sim.Depth!=0||sim.Time!=0)return 0;
            long serial=state.LastRun+1;
            if(!Save(state.Change(last:serial,active:serial)))return 0;
            body=sim;course=sim.Stack;equipmentAtRelease=state.Equipped?state.Purchase:Guid.Empty;
            relay?.Begin(sim,state.Earned.DeepestOpen);
            return serial;
        }
        void Unbind()
        {body=null;course=null;pending=null;pendingRun=0;equipmentAtRelease=Guid.Empty;}
        public void Cancel()
        {
            if(body==null)return; // EconomyFlow also calls Cancel AFTER settlement; preserve the one true outcome
            Unbind();relay?.Close(false);outcome=Core51Outcome.None;
            if(Available&&state.ActiveRun!=0)Save(state.Change(active:0));
        }
        public bool AttachCore(long attempt,Fall sim,in CampaignCoreHit hit)
        {
            if(!Available||attempt==0||attempt!=ActiveRun||!ReferenceEquals(body,sim)||pending.HasValue||
                !Core51Evidence.Matches(sim,course,hit))return false;
            pending=hit;pendingRun=attempt;return true;
        }
        public EconomyFinish Finish(long attempt,Fall sim)
        {
            if(attempt>0&&attempt==state.Earned.Receipt.Attempt)return EconomyFinish.Duplicate;
            if(!Available||attempt==0||attempt!=ActiveRun||!ReferenceEquals(body,sim)||
                !ReferenceEquals(sim?.Stack,course))return EconomyFinish.None;
            bool verified=relay==null?CampaignCredits.Evidence(sim,out int open,out ulong cabinet):
                CampaignCredits.RelayEvidence(sim,relay,state.Earned.DeepestOpen,out open,out cabinet);
            if(!verified)return EconomyFinish.None;
            bool terminal=sim.StopFloor==course.Campaign.Core;
            bool trusted=pendingRun==attempt&&pending.HasValue&&Core51Evidence.Matches(sim,course,pending.Value);
            if(terminal!=trusted)return EconomyFinish.None; // no receipt or finale for a failed/missing core proof
            var wallet=CampaignCredits.Settle(state.Earned,attempt,open,cabinet);
            bool reveal=trusted&&!state.Seen;
            bool win=trusted&&state.Seen&&!state.Won&&attempt>state.FirstCoreRun&&equipmentAtRelease!=Guid.Empty&&
                equipmentAtRelease==state.Purchase;
            var next=state.Change(earned:wallet,active:0,first:reveal?attempt:null,win:win?attempt:null);
            Unbind();
            bool paid=Save(next);
            relay?.Close(paid);
            if(!paid)return EconomyFinish.Unavailable;
            if(trusted)outcome=reveal?Core51Outcome.Reveal:win?Core51Outcome.Win:state.Won?Core51Outcome.AlreadyWon:Core51Outcome.Remind;
            return EconomyFinish.Paid;
        }
        public Core51Outcome TakeOutcome(){var answer=outcome;outcome=Core51Outcome.None;return answer;}
        public EconomyPurchase BuyInsight()
        {
            if(!Available)return EconomyPurchase.Unavailable;
            if(state.Earned.Insight)return EconomyPurchase.Owned;
            if(body!=null||!state.Earned.VerifiedIntro||state.ActiveRun!=0)return EconomyPurchase.NotReady;
            if(!CanBuy)return EconomyPurchase.NotEnough;
            var old=state.Earned;
            var next=new CampaignWalletState(old.Revision+1,old.Balance-RunEconomy.InsightCost,old.DeepestOpen,
                old.Cabinets,true,old.Receipt);
            return Save(state.Change(earned:next))?EconomyPurchase.Bought:EconomyPurchase.Unavailable;
        }
        public EconomyPurchase BuyCore()
        {
            if(!Available)return EconomyPurchase.Unavailable;
            if(state.Owned)return EconomyPurchase.Owned;
            if(!state.Seen||body!=null||state.ActiveRun!=0)return EconomyPurchase.NotReady;
            if(!CanBuyCore)return EconomyPurchase.NotEnough;
            // Debit, lifetime receipt and explicit next-run auto-equip go in
            // the same immutable record. No time-based holds or extra skill key.
            return Save(state.Change(purchase:Guid.NewGuid(),debit:price,equipped:true))?
                EconomyPurchase.Bought:EconomyPurchase.Unavailable;
        }
    }
}

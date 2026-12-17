using System;

namespace DropIt
{
    internal static class CampaignServiceEntry
    {
        internal const string Flag="-campaignServicePilot";
        // One deterministic stock campaign lane verified end to end. Not a
        // new floor/template and not an offer across random campaign seeds.
        internal const uint Seed=42;
        internal const ulong Fingerprint=0x59c6841ad01869c5UL;
        internal const double X=-2.40, HalfWidth=.18;
        internal static bool Requested(string[] args)=>args!=null&&Array.IndexOf(args,Flag)>=0;
        internal static bool SelectCourse(string[] args,bool desktop,bool campaign,bool diagnostic)
        {
            if(args==null||!desktop||!campaign||diagnostic)return false;
            int mode=0,slice=0,wallet=0;
            foreach(string a in args)
            {
                if(a==null)continue;
                if(a==Flag)mode++;
                else if(a=="-campaignSlice")slice++;
                else if(a==CampaignWalletEntry.Flag)wallet++;
                else if(a==CampaignWalletEntry.RazFlag||a=="-rewind"||a=="-replay"||a=="-campaignMicro"||
                    a=="-batchmode"||a=="-shortTower"||a=="-sixFloorTower"||a=="-sideForkLesson"||
                    a=="-sideImpulsePilot"||a=="-belowDeckShowroom"||a=="-fastStartPilot"||a=="-spinVisualPilot"||
                    a.StartsWith("-campaignCore51",StringComparison.Ordinal)||
                    a.StartsWith("-layoutSeed",StringComparison.Ordinal)||a.StartsWith("-economy",StringComparison.Ordinal)||
                    a.StartsWith("-dev",StringComparison.Ordinal)||a.EndsWith("Proof",StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return mode==1&&slice==1&&wallet==1;
        }
        internal static bool HasCourse(Fall s)=>CampaignCredits.IsFull(s)&&s.Stack.Seed==Seed&&s.Stack.Fingerprint==Fingerprint;
        internal static bool Allows(string[] args,bool desktop,bool campaign,bool diagnostic,Fall s)=>
            SelectCourse(args,desktop,campaign,diagnostic)&&CampaignWalletEntry.Allows(args,desktop,campaign,diagnostic,s)&&HasCourse(s);
        internal static bool InLane(double x)=>Math.Abs(x-X)<=HalfWidth+1e-10;
    }

    public sealed partial class Fall
    {
        internal sealed class CampaignServiceRun
        {
            internal const int Brace=2;
            internal const double Window=1.44;
            internal enum TickResult { None, Released, Expired }
            readonly Fall sim;
            readonly TowerStack course;
            Impact contact;
            int index=-1;
            double waited;
            bool held;
            internal bool Pending {get; private set;}
            internal bool Spent {get; private set;}
            internal double Remaining=>Pending?Math.Max(0,1-waited/Window):0;

            internal CampaignServiceRun(Fall sim)
            {
                if(!CampaignServiceEntry.HasCourse(sim)||!CampaignServiceEntry.InLane(sim.AimX)||
                    sim.State!=Phase.Falling||sim.Count!=0||sim.HasCampaignRaz||sim.PickupCount!=0)
                    throw new ArgumentException("Expected a release on the marked stock service route.",nameof(sim));
                this.sim=sim;course=sim.Stack;
            }

            bool RealBlockedContact()
            {
                if(!ReferenceEquals(sim.Stack,course)||sim.DeveloperMass||sim.HasCampaignRaz||
                    sim.State!=Phase.Stopped||sim.StopFloor!=Brace||sim.stackFloor!=Brace||
                    sim.OpenedCount!=Brace||!sim.IsOpen(0)||!sim.IsOpen(1)||sim.IsOpen(Brace)||sim.Velocity!=0||
                    sim.Count<=Brace||sim.X!=sim.AimX||!CampaignServiceEntry.InLane(sim.X)||
                    sim.Bottom!=course.SurfaceY(Brace,sim.X))return false;
                var h=sim.Events[sim.Count-1];
                var plate=course[Brace];
                return h.Floor==Brace&&h.Storey==Brace&&!h.Open&&!h.Bypassed&&!h.Boosted&&!h.IsCoreTarget&&
                    h.Time==sim.Time&&h.X==sim.X&&h.Resistance==34&&h.Energy<h.Resistance&&
                    plate.Material==FloorMaterial.Braced&&!plate.AtSeam(h.X)&&plate.Resistance(h.X)==h.Resistance;
            }

            internal bool ObserveStop(bool keyAtContact)
            {
                if(index>=0||!RealBlockedContact())return false;
                index=sim.Count-1;contact=sim.Events[index];held=keyAtContact;Pending=true;
                return true;
            }
            internal void SuspendInput()=>held=true;
            internal TickResult Tick(double dt,bool key,bool focused)
            {
                if(!Pending)return TickResult.None;
                if(!focused||!double.IsFinite(dt)){SuspendInput();return TickResult.None;}
                if(dt<=0)return TickResult.None;
                waited+=dt;
                if(waited+1e-12>=Window||!RealBlockedContact()||!SameContact())
                {
                    Pending=false;
                    return TickResult.Expired;
                }
                bool edge=key&&!held;
                held=key;
                if(!edge)return TickResult.None;

                Pending=false;Spent=true;
                // Same service opening as the three-floor lesson. No event
                // rewrite, fake second hit, relaunch energy or charge award.
                sim.opened[Brace]=true;sim.OpenedCount++;
                sim.stackFloor++;sim.sweptFixture=false;
                sim.stackFixture=course[sim.stackFloor].TouchesFixture(sim.X);
                sim.Held=sim.remainder=0;
                sim.StopFloor=-1;sim.State=Phase.Falling;
                return TickResult.Released;
            }
            bool SameContact()
            {
                var h=sim.Events[index];
                return !h.Open&&!h.Bypassed&&!h.Boosted&&!h.IsCoreTarget&&h.Floor==contact.Floor&&
                    h.Storey==contact.Storey&&h.Time==contact.Time&&h.X==contact.X&&h.Speed==contact.Speed&&
                    h.Energy==contact.Energy&&h.Resistance==contact.Resistance&&h.NominalResistance==contact.NominalResistance;
            }
            internal bool Proves(int i)=>Spent&&!Pending&&index==i&&i>=Brace&&sim.Count>i+1&&
                ReferenceEquals(sim.Stack,course)&&!sim.HasCampaignRaz&&sim.IsOpen(Brace)&&SameContact()&&
                sim.Events[i+1].Storey==Brace+1&&sim.Events[i+1].Time>contact.Time;
        }
    }

    internal readonly struct CampaignServiceState
    {
        internal readonly CampaignWalletState Gross;
        internal readonly bool Owned;
        internal CampaignServiceState(in CampaignWalletState gross,bool owned){Gross=gross;Owned=owned;}
        internal int Balance=>Gross.Balance-(Owned?CampaignServicePilot.TestCost:0);
        internal bool Valid=>Gross.Valid&&(!Owned||(Gross.VerifiedIntro&&Gross.Revision>=2&&Balance>=0));
        internal bool Same(in CampaignServiceState s)=>Owned==s.Owned&&Gross.Same(s.Gross);
        internal bool Follows(in CampaignServiceState old)
        {
            if(!Valid||!old.Valid||Gross.Revision!=old.Gross.Revision+1||old.Owned&&!Owned)return false;
            var a=old.Gross;
            if(Owned!=old.Owned)
                return a.VerifiedIntro&&a.Balance>=CampaignServicePilot.TestCost&&
                    Gross.Same(new CampaignWalletState(a.Revision+1,a.Balance,a.DeepestOpen,a.Cabinets,a.Insight,a.Receipt));
            if(Gross.Receipt.Attempt==a.Receipt.Attempt)
                return !a.Insight&&Gross.Insight&&old.Balance>=RunEconomy.InsightCost&&
                    Gross.Same(new CampaignWalletState(a.Revision+1,a.Balance-RunEconomy.InsightCost,
                        a.DeepestOpen,a.Cabinets,true,a.Receipt));
            return Gross.Receipt.Attempt>a.Receipt.Attempt&&Gross.DeepestOpen>=a.DeepestOpen&&
                (Gross.Cabinets&a.Cabinets)==a.Cabinets&&
                Gross.Same(CampaignCredits.Settle(a,Gross.Receipt.Attempt,Gross.DeepestOpen,Gross.Cabinets));
        }
    }

    internal interface ICampaignServiceStore
    {
        bool Read(out CampaignServiceState state);
        bool Commit(in CampaignServiceState expected,in CampaignServiceState next);
    }

    internal sealed class CampaignServicePilot : ICampaignEconomyFlow,ICampaignServiceShop
    {
        internal const int TestCost=8; // only the isolated tester's credits
        readonly ICampaignServiceStore store;
        CampaignServiceState state;
        long serial,attempt;
        TowerStack course;
        Fall body;
        internal Fall.CampaignServiceRun Run {get; private set;}
        public CampaignServicePilot(ICampaignServiceStore store)
        {
            this.store=store??throw new ArgumentNullException(nameof(store));
            Available=store.Read(out state)&&state.Valid;
            if(!Available)state=default;
            serial=state.Gross.Receipt.Attempt;
        }
        public bool Available {get; private set;}
        public EconomyProfile Profile=>new(state.Gross.Revision,state.Balance,state.Gross.VerifiedIntro,
            state.Gross.DeepestOpen>CampaignCredits.FirstBrace,state.Gross.DeepestOpen>CampaignCredits.Ground,
            state.Gross.Insight,state.Gross.Receipt);
        public bool CanBuy=>CanPractice&&!state.Gross.Insight&&state.Balance>=RunEconomy.InsightCost;
        public bool CanPractice=>Available&&body==null&&state.Gross.VerifiedIntro;
        public bool AwaitingDecision=>Run?.Pending==true;
        public CampaignServiceOffer ServiceOffer=>new(Available,Available&&state.Owned,
            CanPractice&&!state.Owned&&state.Balance>=TestCost,Available&&!state.Owned?TestCost:0);

        public long Begin(Fall sim)
        {
            if(!Available||body!=null||!CampaignServiceEntry.HasCourse(sim)||sim.State!=Fall.Phase.Falling||
                sim.HasCampaignRaz||sim.PickupCount!=0||sim.Count!=0||sim.OpenedCount!=0||sim.Time!=0||sim.Depth!=0||serial>=long.MaxValue-2)
                return 0;
            body=sim;course=sim.Stack;attempt=++serial;
            if(state.Owned&&CampaignServiceEntry.InLane(sim.AimX))Run=new Fall.CampaignServiceRun(sim);
            return attempt;
        }
        public void Cancel(){Run=null;body=null;course=null;attempt=0;}
        public EconomyFinish Finish(long run,Fall sim)
        {
            if(run>0&&run==state.Gross.Receipt.Attempt)return EconomyFinish.Duplicate;
            if(!Available||run==0||run!=attempt||!ReferenceEquals(sim,body)||!ReferenceEquals(sim.Stack,course)||
                Run?.Pending==true)return EconomyFinish.None;
            Func<int,bool> prove=Run?.Spent==true?Run.Proves:null;
            if(!CampaignCredits.Evidence(sim,out int open,out ulong cabinet,serviceOpening:prove))return EconomyFinish.None;
            var next=new CampaignServiceState(CampaignCredits.Settle(state.Gross,run,open,cabinet),state.Owned);
            Cancel();
            return Save(next)?EconomyFinish.Paid:EconomyFinish.Unavailable;
        }
        public EconomyPurchase BuyInsight()=>Buy(service:false);
        public EconomyPurchase BuyService()=>Buy(service:true);
        EconomyPurchase Buy(bool service)
        {
            if(!Available)return EconomyPurchase.Unavailable;
            if(service?state.Owned:state.Gross.Insight)return EconomyPurchase.Owned;
            if(!CanPractice)return EconomyPurchase.NotReady;
            if(state.Balance<(service?TestCost:RunEconomy.InsightCost))return EconomyPurchase.NotEnough;
            var a=state.Gross;
            var next=new CampaignWalletState(a.Revision+1,a.Balance-(service?0:RunEconomy.InsightCost),
                a.DeepestOpen,a.Cabinets,a.Insight||!service,a.Receipt);
            return Save(new CampaignServiceState(next,state.Owned||service))?EconomyPurchase.Bought:EconomyPurchase.Unavailable;
        }
        bool Save(in CampaignServiceState next)
        {
            if(!next.Follows(state)||!store.Commit(state,next)){Available=false;Cancel();return false;}
            state=next;return true;
        }
    }
}

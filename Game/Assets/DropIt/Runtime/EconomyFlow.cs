using System;

namespace DropIt
{
    internal enum EconomyMode { Off, LocalPilot, TestMemory }
    internal static class EconomyEntry
    {
        public static EconomyMode Choose(bool askPilot,bool proofMode,bool excluded,bool desktopParticipant,bool upper)
        {
            if(excluded||!upper)return EconomyMode.Off;
            if(proofMode)return EconomyMode.TestMemory;
            return askPilot&&desktopParticipant?EconomyMode.LocalPilot:EconomyMode.Off;
        }
        public static EconomyMode ChoosePricing(bool flat,bool bands,bool proofMode,bool excluded,
            bool desktopParticipant,bool upper,bool trial12)
            =>Choose(flat||bands,proofMode,excluded||(flat&&bands)||(bands&&!trial12),desktopParticipant,upper);

        // These flags never choose a tower; accept only the unforced, actual
        // Mixed24 recipe. A 24-proof must name exactly one variant too.
        public static EconomyMode ChooseMixed24(bool flat,bool bands,bool proofMode,bool excluded,
            bool desktopParticipant,bool mixed24)
            =>Choose(flat||bands,proofMode,excluded||(flat==bands),desktopParticipant,mixed24);
    }

    // UI sees the existing receipt and purchase contract, not the campaign
    // storage. Keeps Trial12/Mixed24 pure checks independent of the pilot.
    internal interface ICampaignEconomyFlow
    {
        EconomyProfile Profile {get;}
        bool Available {get;}
        bool CanBuy {get;}
        bool CanPractice {get;}
        long Begin(Fall sim);
        void Cancel();
        EconomyFinish Finish(long attempt,Fall sim);
        EconomyPurchase BuyInsight();
    }

    internal readonly struct CampaignServiceOffer
    {
        internal readonly bool Available,Owned,CanBuy;
        internal readonly int Cost;
        internal CampaignServiceOffer(bool available,bool owned,bool canBuy,int cost)
        {Available=available;Owned=owned;CanBuy=canBuy;Cost=cost;}
    }
    internal interface ICampaignServiceShop
    {
        CampaignServiceOffer ServiceOffer {get;}
        bool AwaitingDecision {get;}
        EconomyPurchase BuyService();
    }

    internal sealed class EconomyFlow
    {
        readonly RunEconomy ledger;
        readonly ICampaignEconomyFlow campaign;
        readonly bool mixed24;
        long activeAttempt;
        Fall activeFall;
        int seenContacts;
        public EconomyProfile Profile=>campaign?.Profile??ledger.Profile;
        public bool Available=>campaign?.Available??ledger.Available;
        public bool CanBuy=>campaign?.CanBuy??ledger.CanBuy;
        public bool IsCampaignWallet=>campaign!=null;
        internal bool FirstCampaignFlight(Fall body)=>activeAttempt>0&&ReferenceEquals(activeFall,body)&&campaign!=null&&
            campaign.Available&&!campaign.Profile.Warmup;
        public bool CanCampaignPractice=>campaign?.CanPractice==true;
        public EconomyFinish LastFinish {get; private set;}

        public EconomyFlow(IEconomyStore store,EconomyPricing pricing=EconomyPricing.FlatV1)
        {
            mixed24=Mixed24Credits.IsPilot(pricing);
            ledger=new RunEconomy(store,pricing);
        }

        public EconomyFlow(ICampaignEconomyFlow wallet)
        {campaign=wallet??throw new ArgumentNullException(nameof(wallet));}

        public void Begin(Fall sim)
        {
            // A rehearsal can never mint a receipt or disturb an active attempt.
            if(sim?.Stack?.IsServiceShortPractice==true)return;
            Cancel();
            if(campaign!=null)
            {
                activeAttempt=campaign.Begin(sim);
                if(activeAttempt!=0)activeFall=sim;
                return;
            }
            if(sim.State!=Fall.Phase.Falling||sim.Count!=0||sim.DeveloperMass||sim.Stack==null||
                (mixed24&&!UpperTower.IsMixed(sim.Stack)))return;
            var gates=InsightGates.Read(sim.Stack);
            activeAttempt=ledger.Begin(sim.LowestAuthoredFloor,gates.First);
            if(activeAttempt!=0)activeFall=sim;
        }
        public void Cancel()
        {
            activeAttempt=0;
            activeFall=null;
            seenContacts=0;
            LastFinish=EconomyFinish.None;
            if(campaign!=null)campaign.Cancel();
            else ledger.Cancel();
        }
        // A notification only wakes the reader. Credits come from the
        // chronological collision stream of this fall, not a copied payload
        // (which might be duplicated, late or from a visual effect).
        public void Contact(Fall sim,Fall.Impact _)
        {if(campaign==null)ReadContacts(sim);}
        void ReadContacts(Fall sim)
        {
            if(activeAttempt==0||!ReferenceEquals(sim,activeFall)||sim.Stack==null)return;
            while(seenContacts<sim.Count)
            {
                var i=sim.Events[seenContacts++];
                if(i.Storey<0||i.Storey>sim.LowestAuthoredFloor)continue;
                bool opened=i.Open&&(i.IsFixture||sim.IsOpen(i.Storey));
                // A catch is kept closed, even if a future effect predicts it could break.
                if(i.Open&&!opened)continue;
                ledger.Observe(activeAttempt,i.Storey,Surface(sim.Stack,i),opened,i.Bypassed);
            }
        }
        public EconomyFinish Finish(Fall sim)
        {
            if(activeAttempt==0||!ReferenceEquals(sim,activeFall))return EconomyFinish.None;
            if(campaign!=null)
            {
                if(sim.State!=Fall.Phase.Stopped||(campaign as ICampaignServiceShop)?.AwaitingDecision==true)
                    return EconomyFinish.None;
                LastFinish=campaign.Finish(activeAttempt,sim);
                activeAttempt=0;activeFall=null;
                campaign.Cancel();
                return LastFinish;
            }
            if(sim.State==Fall.Phase.Stopped&&sim.StopFloor>=0&&sim.Count>0&&sim.Stack!=null)
            {
                var last=sim.Events[sim.Count-1];
                if(!last.Open&&!last.Bypassed&&last.Storey==sim.StopFloor)
                {
                    ReadContacts(sim);
                    LastFinish=ledger.Finish(activeAttempt,sim.StopFloor,Surface(sim.Stack,last));
                    activeAttempt=0;
                    activeFall=null;
                    return LastFinish;
                }
            }
            return EconomyFinish.None;
        }
        public EconomyPurchase BuyInsight()=>campaign?.BuyInsight()??ledger.BuyInsight();
        internal CampaignServiceOffer ServiceOffer=>(campaign as ICampaignServiceShop)?.ServiceOffer??default;
        internal EconomyPurchase BuyService()=>(campaign as ICampaignServiceShop)?.BuyService()??EconomyPurchase.Unavailable;

        static EconomySurface Surface(TowerStack tower,Fall.Impact i)
        {
            if(i.IsFixture)
            {
                // All four are real, modeled, large fixtures in the tower.
                // Future decorative objects are explicitly unpaid by default.
                return tower[i.Storey].Fixture switch
                {
                    FloorFixture.Desk or FloorFixture.ExecutiveDesk or FloorFixture.Conference or FloorFixture.Bistro
                        =>EconomySurface.Fixture,
                    _=>EconomySurface.UnpaidFixture
                };
            }
            return tower[i.Storey].Material==FloorMaterial.Terminal?EconomySurface.Catch:EconomySurface.Slab;
        }
    }

    // Only the two first important structural gates, not easy ceilings or
    // dressings. This is a geometric readout, NOT an energy/collision override.
    internal readonly struct InsightGates
    {
        public readonly int First, Second;
        public InsightGates(int first,int second){First=first;Second=second;}
        public static InsightGates Read(TowerStack tower)
        {
            int first=-1;
            if(tower!=null)
                for(int rank=2;rank<tower.LowestAuthoredFloor;rank++)
                {
                    var floor=tower[rank];
                    if(floor.Material!=FloorMaterial.Braced||floor.WeakMask==0)continue;
                    if(first<0)first=rank;else return new InsightGates(first,rank);
                }
            return new InsightGates(first,-1);
        }
        public int Alignment(TowerStack tower,double x) =>
            (First>=0&&tower[First].AtSeam(x)?1:0)|(Second>=0&&tower[Second].AtSeam(x)?2:0);
        public static double DepthAt(int rank)=>Fall.Start+Fall.Spacing*rank;
    }
}

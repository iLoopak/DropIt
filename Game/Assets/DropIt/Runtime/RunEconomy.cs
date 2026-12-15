using System;
using System.Collections.Generic;

namespace DropIt
{
    // An additive pilot. Neither this ledger nor its view can move the washer,
    // modify a fixture/break, or grant an extra pickup. Storeys are zero-based
    // distance ranks from the roof, so two routes can't pay for the same depth.
    internal enum EconomySurface { Slab, Fixture, UnpaidFixture, Catch }
    internal enum EconomyPurchase { Bought, NotReady, NotEnough, Owned, Unavailable }
    internal enum EconomyFinish { None, Paid, Duplicate, Unavailable }

    internal readonly struct EconomyReceipt
    {
        public readonly long Attempt;
        public readonly int Slabs, Fixtures, Warmup, Risk, Catch, Credited;
        public int Bonus=>Warmup+Risk+Catch;
        public int Total=>Slabs+Fixtures+Bonus;
        public EconomyReceipt(long attempt,int slabs,int fixtures,int warmup,int risk,int target,int credited)
        {Attempt=attempt;Slabs=slabs;Fixtures=fixtures;Warmup=warmup;Risk=risk;Catch=target;Credited=credited;}
    }
    internal readonly struct EconomyProfile
    {
        public readonly long Revision;
        public readonly int Balance;
        public readonly bool Warmup, Risk, Catch, Insight;
        public readonly EconomyReceipt Receipt;
        public EconomyProfile(long revision,int balance,bool warmup,bool risk,bool target,bool insight,EconomyReceipt receipt)
        {Revision=revision;Balance=balance;Warmup=warmup;Risk=risk;Catch=target;Insight=insight;Receipt=receipt;}
    }
    internal interface IEconomyStore
    {
        bool TryLoad(out EconomyProfile profile);
        // Compare and replace one whole profile. Never partially grant currency,
        // an unlock, or a one-time milestone.
        bool TryCommit(EconomyProfile expected,EconomyProfile replacement);
    }

    internal sealed class RunEconomy
    {
        public const int InsightCost=8, BalanceLimit=9_999_999, MaxRank=1023;
        public const int WarmupReward=8, RiskReward=6, CatchReward=6, SlabReward=4, FixtureReward=2;
        readonly IEconomyStore store;
        readonly HashSet<int> slabs=new(),fixtures=new();
        long highWater, running;
        int terminalRank, riskRank, blockedRank;
        EconomySurface blockedSurface;
        public EconomyProfile Profile {get; private set;}
        public bool Available {get; private set;}
        public bool CanBuy=>Available&&running==0&&Profile.Receipt.Attempt>0&&!Profile.Insight&&Profile.Balance>=InsightCost;

        public RunEconomy(IEconomyStore store)
        {
            this.store=store??throw new ArgumentNullException(nameof(store));
            Available=store.TryLoad(out var profile);
            Profile=profile;
            highWater=profile.Receipt.Attempt;
            blockedRank=-1;
        }
        public long Begin(int terminal,int firstBraced)
        {
            Cancel();
            // The pilot requires two warm-up floors, at least one actual gate
            // and one real protected landing surface at the end.
            if(!Available||terminal<3||terminal>MaxRank||firstBraced<2||
                firstBraced>=terminal||highWater>=long.MaxValue-1)return 0;
            terminalRank=terminal;
            riskRank=firstBraced;
            return running=++highWater;
        }
        public void Cancel()
        {
            running=0;
            blockedRank=-1;
            slabs.Clear();fixtures.Clear();
        }
        public void Observe(long token,int rank,EconomySurface surface,bool opened,bool bypassed)
        {
            if(token==0||token!=running||rank<0||rank>terminalRank||blockedRank>=0)return;
            if(bypassed){Cancel();return;}
            if((surface==EconomySurface.Catch)!=(rank==terminalRank))return;
            if(!opened)
            {
                blockedRank=rank;
                blockedSurface=surface;
                return;
            }
            if(surface==EconomySurface.Slab)slabs.Add(rank);
            else if(surface==EconomySurface.Fixture&&rank>=2)fixtures.Add(rank);
        }
        public EconomyFinish Finish(long token,int actualStopRank,EconomySurface surface)
        {
            if(token==0)return EconomyFinish.None;
            var old=Profile;
            if(token==old.Receipt.Attempt)return EconomyFinish.Duplicate;
            if(token!=running||actualStopRank<0||actualStopRank!=blockedRank||surface!=blockedSurface)
                return EconomyFinish.None;

            bool a=slabs.Contains(0),b=slabs.Contains(1);
            int slabTotal=(slabs.Count-(a?1:0)-(b?1:0))*SlabReward;
            int fixtureTotal=fixtures.Count*FixtureReward;
            int warmup=!old.Warmup&&a&&b?WarmupReward:0;
            int risk=!old.Risk&&slabs.Contains(riskRank)?RiskReward:0;
            int target=!old.Catch&&actualStopRank==terminalRank&&surface==EconomySurface.Catch?CatchReward:0;
            int credited=Math.Min(BalanceLimit-old.Balance,slabTotal+fixtureTotal+warmup+risk+target);
            var receipt=new EconomyReceipt(token,slabTotal,fixtureTotal,warmup,risk,target,credited);
            Cancel(); // Duplicate callbacks, retry, and scene exits can't award it again.
            var next=new EconomyProfile(old.Revision+1,old.Balance+credited,old.Warmup||warmup>0,
                old.Risk||risk>0,old.Catch||target>0,old.Insight,receipt);
            return Commit(next)?EconomyFinish.Paid:EconomyFinish.Unavailable;
        }
        public EconomyPurchase BuyInsight()
        {
            var old=Profile;
            if(!Available)return EconomyPurchase.Unavailable;
            if(old.Insight)return EconomyPurchase.Owned;
            if(running!=0||old.Receipt.Attempt==0)return EconomyPurchase.NotReady;
            if(!CanBuy)return EconomyPurchase.NotEnough;
            var next=new EconomyProfile(old.Revision+1,old.Balance-InsightCost,old.Warmup,old.Risk,
                old.Catch,true,old.Receipt);
            return Commit(next)?EconomyPurchase.Bought:EconomyPurchase.Unavailable;
        }
        bool Commit(EconomyProfile next)
        {
            if(next.Revision<1||!store.TryCommit(Profile,next))
            {
                // A missing disk or second window is not a blank profile.
                // Keep the last known balance, and stop writes until restart.
                Available=false;
                return false;
            }
            Profile=next;
            return true;
        }
    }

    internal sealed class MemoryEconomyStore : IEconomyStore
    {
        EconomyProfile state;
        public bool TryLoad(out EconomyProfile profile){profile=state;return true;}
        public bool TryCommit(EconomyProfile expected,EconomyProfile next)
        {
            if(expected.Revision!=state.Revision)return false;
            state=next;
            return true;
        }
    }
}

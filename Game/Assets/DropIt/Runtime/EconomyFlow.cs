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
    }

    internal sealed class EconomyFlow
    {
        readonly RunEconomy ledger;
        long activeAttempt;
        public EconomyProfile Profile=>ledger.Profile;
        public bool Available=>ledger.Available;
        public bool CanBuy=>ledger.CanBuy;
        public EconomyFinish LastFinish {get; private set;}

        public EconomyFlow(IEconomyStore store)=>ledger=new RunEconomy(store);

        public void Begin(Fall sim)
        {
            Cancel();
            if(sim.State!=Fall.Phase.Falling||sim.DeveloperMass||sim.Stack==null)return;
            var gates=InsightGates.Read(sim.Stack);
            activeAttempt=ledger.Begin(sim.LowestAuthoredFloor,gates.First);
        }
        public void Cancel()
        {
            activeAttempt=0;
            LastFinish=EconomyFinish.None;
            ledger.Cancel();
        }
        public void Contact(Fall sim,Fall.Impact i)
        {
            if(activeAttempt==0||sim.Stack==null||i.Storey<0||i.Storey>sim.LowestAuthoredFloor)return;
            bool opened=i.Open&&(i.IsFixture||sim.IsOpen(i.Storey));
            // Fall's terminal Impact must be closed. Trust actual terminal
            // state, not the hypothetical energy result at the protected catch.
            if(i.Open&&!opened)return;
            ledger.Observe(activeAttempt,i.Storey,Surface(sim.Stack,i),opened,i.Bypassed);
        }
        public EconomyFinish Finish(Fall sim)
        {
            if(activeAttempt==0)return EconomyFinish.None;
            if(sim.State==Fall.Phase.Stopped&&sim.StopFloor>=0&&sim.Count>0&&sim.Stack!=null)
            {
                var last=sim.Events[sim.Count-1];
                if(!last.Open&&!last.Bypassed&&last.Storey==sim.StopFloor)
                {
                    LastFinish=ledger.Finish(activeAttempt,sim.StopFloor,Surface(sim.Stack,last));
                    activeAttempt=0;
                    return LastFinish;
                }
            }
            return EconomyFinish.None;
        }
        public EconomyPurchase BuyInsight()=>ledger.BuyInsight();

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

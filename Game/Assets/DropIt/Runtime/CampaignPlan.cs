using System;

namespace DropIt
{
    internal static class CampaignComposer
    {
        public const int Revision=1;
        public const uint StarterSeed=41;
        // The upper slice follows the real 24-profile authored stack MINUS
        // its technical catch. These numbers specify authored payloads,
        // are not UI gates, and don't imply a completed full sized tower.
        static readonly int[] ContentLengths={23,1,2,1,2,2,2,2,2,1};
        public static TowerStack Build(uint seed,ulong rooms,bool desk,bool executive,bool conference,bool bistro)
        {
            var upper=UpperTower.Compose(seed,UpperProfile.Mixed24,rooms,desk,executive,conference,bistro);
            if(upper.LowestAuthoredFloor!=ContentLengths[0]||
                upper[upper.LowestAuthoredFloor].Material!=FloorMaterial.Terminal)
                throw new InvalidOperationException("The upper template lost its isolated catch replacement boundary.");
            int first=-1;
            for(int i=2;i<upper.LowestAuthoredFloor;i++)
                if(upper[i].Material==FloorMaterial.Braced){first=i;break;}
            var layout=new CampaignPlan(ContentLengths,first);
            var floors=new FloorModule[layout.Count];
            int[] lanes={0,1,2,3,4};
            uint random=seed^0x6a6b3443u;
            int Draw(int max)
            {
                random=unchecked(1664525u*random+1013904223u);
                return (int)((random>>15)%(uint)max);
            }
            for(int i=lanes.Length-1;i>0;i--)
            {
                int j=Draw(i+1);
                int old=lanes[i];lanes[i]=lanes[j];lanes[j]=old;
            }
            int alive=(1<<TowerStack.Lanes)-1;
            int retired=0;
            int upperGate=0;
            void Retire(){alive&=~(1<<lanes[retired++]);}
            for(int i=0;i<layout.Ground;i++)
            {
                var old=upper[i];
                int weakMask=old.WeakMask;
                if(old.Material==FloorMaterial.Braced)
                {
                    // Hold THREE genuinely playable entries to the lower
                    // half; never force all lower doors onto one lucky X.
                    if(upperGate==0||upperGate==2)Retire();
                    upperGate++;
                    weakMask=alive;
                }
                // A support from the OLD recipe might now be in one of
                // the new surviving lanes. Allow reinforcement only on a
                // deliberately retired lane, not where our route is promised.
                int support=old.Supported&&(alive&(1<<old.SupportLane))==0?old.SupportLane:-1;
                floors[i]=new FloorModule(old.Shell,old.Role,old.Material,old.Fixture,old.FixtureX,
                    old.FixtureResistance,old.Strong,
                    weakMask==0?0:Math.Clamp(old.Weak,8,11),weakMask,support,old.Section,old.Style);
            }
            for(int i=layout.Ground;i<layout.Count;i++)
            {
                var phase=layout.PhaseAt(i);
                bool terminal=i==layout.Core;
                // Two distinct decisions BELOW actual ground. Neither
                // requires a locked skill or a timed/steering assist.
                bool gate=i==layout.At(CampaignPhase.Plant).Last||i==layout.At(CampaignPhase.Deep).Last;
                if(gate)Retire();
                // Below grade all movable authored display pieces are
                // deliberately inert until a matched obstacle art contract
                // exists. Real swept blockers in this slice are slabs.
                int mask=terminal||phase==CampaignPhase.Ground?0:gate?alive:1<<Draw(TowerStack.Lanes);
                int support=gate&&retired>0?lanes[retired-1]:-1;
                // The shell key below grade isn't a render fallback. The
                // dedicated, validated phase pack owns all these real rooms.
                floors[i]=new FloorModule(RoomShell.Office,phase==CampaignPhase.Ground?FloorRole.Arrival:FloorRole.Service,
                    terminal?FloorMaterial.Terminal:gate?FloorMaterial.Braced:FloorMaterial.Plaster,
                    FloorFixture.None,0,0,terminal?48:gate?34:11+Draw(4),
                    mask==0?0:8+Draw(4),mask,support,terminal?FloorSection.Catch:FloorSection.Service,(byte)Draw(3));
            }
            return TowerStack.Compose(seed,TowerRecipe.CampaignSlice,floors,TowerStack.LaneX(lanes[4]),campaign:layout);
        }
    }

    internal sealed class CampaignDeck
    {
        readonly Func<uint,TowerStack> build;
        readonly ulong[] recent=new ulong[4];
        uint state;
        int filled;
        public CampaignDeck(uint entropy,Func<uint,TowerStack> build){state=entropy;this.build=build;}
        public TowerStack First(uint requested)=>Remember(build(requested));
        public TowerStack Next()
        {
            for(int i=0;i<64;i++)
            {
                state=unchecked(state*1664525u+1013904223u);
                var t=build(state);
                if(Array.IndexOf(recent,t.RouteKey)<0)return Remember(t);
            }
            throw new InvalidOperationException("Campaign deck could not expose a different physical route.");
        }
        TowerStack Remember(TowerStack tower)
        {
            recent[filled%recent.Length]=tower.RouteKey;
            filled++;
            return tower;
        }
    }

    internal readonly struct CampaignCoreHit
    {
        public readonly uint Seed;
        public readonly int Storey;
        public readonly double X,DepthMetres;
        public readonly bool DebugOrProof;
        public CampaignCoreHit(uint seed,int storey,double x,double metres,bool debugOrProof)
        {Seed=seed;Storey=storey;X=x;DepthMetres=metres;DebugOrProof=debugOrProof;}
    }

    internal sealed class CampaignMilestones
    {
        uint reached;
        public bool CompletedIntro {get; private set;}
        public bool FirstBraced {get; private set;}
        public bool PreCore {get; private set;}
        public bool Completed=>HasReached(CampaignPhase.Core);
        public bool HasReached(CampaignPhase phase)=>(reached&(1u<<(int)phase))!=0;
        internal void Slab(CampaignPlan layout,int rank,Fall sim)
        {
            var phase=layout.PhaseAt(rank);
            // The final cap is part of the core chamber, but puncturing it
            // alone MUST NOT be credited as a genuine core contact.
            if(phase!=CampaignPhase.Core)reached|=1u<<(int)phase;
            if(sim.IsOpen(0)&&sim.IsOpen(1))CompletedIntro=true;
            if(rank==layout.FirstBraced)FirstBraced=true;
            if(rank==layout.PreCore)PreCore=true;
        }
        internal void ClaimCore()=>reached|=1u<<(int)CampaignPhase.Core;
    }

    // One observer, no writer of saves or money, no player controls, and
    // no fabricated event derived from a view/transformation. Debug mode
    // may see the true terminal contact but never receives milestones.
    internal sealed class CampaignRun
    {
        public CampaignMilestones Milestones {get;}=new();
        Fall sim;
        TowerStack layout;
        int seen;
        bool excluded,reported;
        CampaignCoreHit? pending;
        public bool AtCore {get; private set;}
        public void Clear()
        {
            sim=null;layout=null;seen=0;excluded=true;reported=AtCore=false;pending=null;
        }
        public void Begin(Fall falling,bool proof)
        {
            Clear();
            if(falling?.Stack?.Campaign==null||falling.State!=Fall.Phase.Falling||falling.Count!=0)return;
            sim=falling;layout=falling.Stack;excluded=proof||falling.DeveloperMass;
        }
        public void Observe(Fall current)
        {
            if(!ReferenceEquals(current,sim)||sim==null||!ReferenceEquals(sim.Stack,layout))return;
            var plan=layout.Campaign;
            while(seen<sim.Count)
            {
                var hit=sim.Events[seen++];
                if(hit.Storey<0||hit.Storey>=plan.Count||hit.IsFixture)continue;
                if(hit.Open)
                {
                    if(!excluded&&!hit.Bypassed&&sim.IsOpen(hit.Storey))Milestones.Slab(plan,hit.Storey,sim);
                    continue;
                }
                if(reported||hit.Bypassed||hit.Boosted||hit.Storey!=plan.Core||sim.StopFloor!=plan.Core||
                    sim.State!=Fall.Phase.Stopped||layout[hit.Storey].Material!=FloorMaterial.Terminal||
                    hit.IsCoreTarget!=plan.DetachedCore||sim.OpenedCount!=plan.Core||
                    plan.DetachedCore&&!sim.IsOpen(plan.CoreCeiling)||
                    Math.Abs(sim.Bottom-plan.SurfaceY(plan.Core,hit.X))>1e-8)
                    continue;
                AtCore=reported=true;
                if(!excluded)Milestones.ClaimCore();
                pending=new CampaignCoreHit(layout.Seed,plan.Core,hit.X,sim.Depth,excluded);
            }
        }
        public bool TakeCore(out CampaignCoreHit hit)
        {
            hit=pending.GetValueOrDefault();
            bool was=pending.HasValue;
            pending=null;
            return was;
        }
    }
}

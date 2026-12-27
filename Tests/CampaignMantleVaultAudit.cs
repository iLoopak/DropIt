using System;
using System.Collections.Generic;
using System.Linq;
using DropIt;

/* Release entry: -campaignSlice, no seed override. Run the exact full builder and
   root bank used by that entry. Fixed-step solver, visible window, authentic wallet
   and ending are real product types. No use of developer mass or synthetic impacts. */
internal static class MantleVaultAudit
{
    const ulong Shells=3839;
    static readonly HashSet<string> profiles=new();
    static readonly HashSet<int> starts=new(),orders=new();
    static int edges,flights,receipts,core,early,alteredEner,windows,fragments,repeatZero;
    static double minInterval=99,maxInterval,largestEnergyChange;
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
    static TowerStack Build(uint seed,bool vault)=>CampaignRootShelf.Install(CampaignFull.Build(seed,Shells,true,true,true,true,vault));
    sealed class Store:ICampaignWalletStore
    {
        public CampaignWalletState State;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState was,in CampaignWalletState next)
        {if(!State.Same(was)||!next.Valid)return false;State=next;return true;}
    }

    static void Layout(TowerStack a,TowerStack b,out int first)
    {
        var changed=Enumerable.Range(0,b.FloorCount).Where(i=>b[i].LiftQuarters!=0).ToArray();
        Check(changed.Length==2&&changed[1]==changed[0]+1,"two moved physical beds");
        int k=first=changed[0];var band=b.Campaign.At(CampaignPhase.Mantle);
        Check(k>=band.First+15&&k+2<=band.Last-2&&b.Campaign.DetachedCore&&b.FloorCount==CampaignFull.FloorCount,
            "old pressure rooms and cap must not be moved");
        Check(!a.HasUnevenBeds&&b.HasUnevenBeds&&UpperWindow.StreamSlots(a)==7&&UpperWindow.StreamSlots(b)==8,"one optional prewarmed anchor");
        Check(a.RouteKey==b.RouteKey&&a.SequenceKey==b.SequenceKey&&a.Fingerprint!=b.Fingerprint,
            "new bed geometry must invalidate layout identity, not select a different rooftop route");
        double[] gaps={b.BayHeight(k),b.BayHeight(k+1),b.BayHeight(k+2)};
        int hi=Array.IndexOf(gaps,gaps.Max());
        Check(gaps.Sum()==18&&gaps[hi]>=10&&gaps[hi]<=11.25&&gaps.Count(n=>n>=3.25&&n<=4)==2,"room heights");
        profiles.Add(string.Join("/",gaps));starts.Add(k);orders.Add(hi);
        for(int i=0;i<b.FloorCount;i++)
        {
            Check(a[i].LiftQuarters==0&&a[i].Equals(b[i].Raised(0)),"incumbent deck or fixture edited");
            if(i<k||i>k+2){Check(a.BayHeight(i)==b.BayHeight(i)&&a.BedY(i)==b.BedY(i),"height leaked");continue;}
            Check(b[i].Material==FloorMaterial.Plaster&&!b[i].Supported&&b[i].Fixture==FloorFixture.None&&
                  !b.Campaign.Preview(i,b),"existing protected fixture or contact");
        }
        // Every launch interval, including exact trigger edges; no hidden retirement.
        double prev=-Fall.AimLimit;
        var bounds=CaveSmashRoster.RouteEdges(b,b.Campaign.Core-1);
        foreach(var end in bounds.GetViewBetween(-Fall.AimLimit,Fall.AimLimit).Append((double)Fall.AimLimit))
        {
            foreach(var x in new[]{prev,(prev+end)*.5,end})
            {Check(a.PredictStopFloor(x)==b.PredictStopFloor(x),"unintended new endpoint "+b.Seed+" "+x);edges++;}
            prev=end;
        }
        foreach(double x in new[]{b.CertifiedX-.14,b.CertifiedX,b.CertifiedX+.14})
            Check(b.PredictStopFloor(x)==b.Campaign.Core&&MassPickup.Forecast(b,x,-1)==b.Campaign.Core,"protected Core lane");
        for(int i=k-3;i<=k+4;i++)
        {
            var (low,high)=UpperWindow.StreamRange(i,b.FloorCount,b);
            // Covers the largest in-fall ortho half-height (7.4/.85), tracking offset,
            // camera tilt and shake. The ceiling of room low is the previous bed.
            Check(high-low+1>=7&&high-low+1<=8&&low==i-UpperWindow.StreamTrail&&
                b.BedY(low-1)-b.BedY(i-1)>10&&b.BedY(i)-b.BedY(high)>=10,
                "live cutaway leaves a hole at the edge seed="+b.Seed+" cursor="+i);
            windows++;
        }
    }

    static void Debris(TowerStack b,int first)
    {
        var world=new RubbleCourse.Surfaces();world.Reset(b.FloorCount,b);
        for(int i=first-1;i<=first+2;i++)
        {
            const float x=1.2f;
            foreach(bool trail in new[]{false,true})
            foreach(bool openBelow in new[]{false,true})
            {
                world.Reset(b.FloorCount,b);
                if(openBelow)world.Open(i+1,x,0);
                var p=new RubbleCourse.Plan(trail,1,.15f,.52f,.30f);
                var start=new RubbleCourse.Mark(x,(float)b.BedY(i)-1.2f,0,.8f,.3f,0,0,0);
                var land=RubbleCourse.Sample(world,p,start,i,x,0,20);
                int support=trail&&openBelow?i+2:i+1;
                Check(land.Resting&&land.Floor==support&&land.Y==world.BedY(support)+RubbleCourse.Clearance,
                    "rubble parked on a nominal rather than physical bed");
                for(int n=0;n<75;n++)
                {
                    var q=RubbleCourse.Sample(world,p,start,i,x,0,n/60d);
                    Check(q.Y>=world.BedY(q.Floor)+RubbleCourse.Clearance-1e-4f,"shard below its support");
                }
                fragments++;
            }
        }
        world.Reset(b.FloorCount);Check(world.BedY(first)==Fall.SlabY(first),"height leaked after pooling/reset");
    }

    static void Fly(TowerStack a,TowerStack b,int first,double x,int hz)
    {
        var old=new Fall();var now=new Fall();Check(old.SetStack(a)&&now.SetStack(b),"refused course");
        old.Aim(x);now.Aim(x);
        var oldStore=new Store();var newStore=new Store();
        var oldWallet=new CampaignWallet(oldStore);var wallet=new CampaignWallet(newStore);
        var oa=new CampaignRun();var ob=new CampaignRun();
        var visible=new UpperWindow(true);
        var contactY=new Dictionary<int,double>();
        now.Contact+=h=>{
            if(h.IsFixture||h.Storey<first-1||h.Storey>first+3)return;
            visible.Sync(now);int slot=visible.SlotFor(h.Storey);
            Check(slot>=0&&visible.TryRead(slot,out var row)&&visible.Current(row)&&row.Storey==h.Storey&&
                row.SlabY==now.Bottom&&row.SlabY==b.BedY(h.Storey),"streamed face not at actual contact");
            contactY[h.Storey]=now.Bottom;
        };
        ulong repeat=0;
        for(int run=0;run<2;run++)
        {
            contactY.Clear();visible.Begin(b);
            Check(run==0?old.Release()&&now.Release():old.Retry()&&now.Retry(),"launch");
            oa.Begin(old,false);ob.Begin(now,false);
            var oaId=oldWallet.Begin(old);var id=wallet.Begin(now);
            Check(oaId>0&&id>0,"not a real campaign lease");
            int frame=0;
            while((old.State==Fall.Phase.Falling||now.State==Fall.Phase.Falling)&&++frame<150000)
            {
                double dt=frame%91==0?.161:1d/(run==0?hz:59);
                if(old.State==Fall.Phase.Falling){old.Tick(dt);oa.Observe(old);}
                if(now.State==Fall.Phase.Falling){now.Tick(dt);ob.Observe(now);}
            }
            Check(now.State==Fall.Phase.Stopped&&old.State==now.State&&old.StopFloor==now.StopFloor&&
                  old.OpenedCount==now.OpenedCount&&now.StopFloor==b.PredictStopFloor(x)&&now.Count==old.Count,
                  "ended differently");
            Check(oldWallet.Finish(oaId,old)==EconomyFinish.Paid&&wallet.Finish(id,now)==EconomyFinish.Paid&&
                  oldStore.State.Valid&&newStore.State.Valid&&oldStore.State.Same(newStore.State)&&
                  wallet.Finish(id,now)==EconomyFinish.Duplicate,"settlement drift or duplicate paid");
            if(run==1){Check(newStore.State.Receipt.Credited==0,"repeat farm");repeatZero++;}
            bool oldCore=oa.TakeCore(out var ah),newCore=ob.TakeCore(out var bh);
            Check(oldCore==newCore&&ah.Equals(bh)&&!ob.TakeCore(out _)&&newCore==(now.StopFloor==b.Campaign.Core),
                "Core not same real event");
            if(newCore)core++;else if(now.StopFloor<first)early++;
            for(int j=0;j<now.Count;j++)
            {
                var before=old.Events[j];var hit=now.Events[j];
                if(hit.Storey<first)Check(before.Equals(hit),"prefix changed");
                Check(before.Storey==hit.Storey&&before.Floor==hit.Floor&&before.X==hit.X&&before.Open==hit.Open&&
                    before.Boosted==hit.Boosted&&before.Bypassed==hit.Bypassed&&before.Resistance==hit.Resistance,
                    "different contact class or material");
                if(hit.Storey<first||hit.Storey>first+2)continue;
                Check(!hit.IsFixture&&hit.Open&&now.IsOpen(hit.Floor)&&!hit.Boosted&&!hit.Bypassed&&
                    contactY[hit.Floor]==b.BedY(hit.Storey),"non-physical break");
                var prior=now.Events[j-1];double drop=b.BedY(prior.Storey)-b.BedY(hit.Storey);
                double expected=Math.Min(.5*Fall.Limit*Fall.Limit,prior.Left+Fall.G*drop);
                Check(Math.Abs(expected-hit.Energy)<1e-7,"wrong gravitational energy at a raised bed");
                var elapsed=hit.Time-prior.Time;
                minInterval=Math.Min(minInterval,elapsed);maxInterval=Math.Max(maxInterval,elapsed);
                var delta=Math.Abs(before.Energy-hit.Energy);
                if(delta>1e-6)alteredEner++;largestEnergyChange=Math.Max(largestEnergyChange,delta);
                if(run==0&&x==b.CertifiedX&&b.Seed==41)
                    Console.WriteLine($"seed=41, X={x:F2}, floor {hit.Storey+1}, gap {drop:F2} m,"+
                        $" Δt {before.Time-old.Events[j-1].Time:F3} → {elapsed:F3}s, E {before.Energy:F2} → {hit.Energy:F2}.");
            }
            ulong hash=CampaignDecor.Signature(now);
            if(run==0)repeat=hash;else Check(repeat==hash,"cadence altered contact order/time");
            flights++;receipts++;
        }
    }

    static void Main()
    {
        foreach(uint seed in Enumerable.Range(0,512).Select(i=>(uint)i).Concat(new[]{uint.MaxValue,0x80000000u}))
        {
            var old=Build(seed,false);var folded=Build(seed,true);
            Layout(old,folded,out int first);Debris(folded,first);
            if(seed<48||seed==uint.MaxValue)
            {
                Check(folded.Fingerprint==Build(seed,true).Fingerprint,"non-deterministic reroll");
                foreach(bool fossil in new[]{false,true})Check(CaveSmashRoster.Build(old,fossil,true)
                    .SequenceEqual(CaveSmashRoster.Build(folded,fossil,true)),"incumbent room changed");
                foreach(var x in new[]{folded.CertifiedX,folded.CertifiedX-.14,folded.CertifiedX+.14,
                    Enumerable.Range(0,TowerStack.Lanes).Select(TowerStack.LaneX).First(v=>old.PredictStopFloor(v)<first)})
                    Fly(old,folded,first,x,new[]{24,60,144}[(int)(seed%3)]);
                if(seed==41)foreach(double x in new[]{1.39,1.20,1.01,2.26,2.54})Fly(old,folded,first,x,60);
            }
            else Fly(old,folded,first,folded.CertifiedX,60);
        }
        Check(orders.Count==3&&starts.Count>=6&&profiles.Count>=20&&core>0&&early>0&&largestEnergyChange>6&&
            minInterval<.65&&maxInterval>1.3,$"coverage orders={orders.Count}, locations={starts.Count}, profiles={profiles.Count}, "+
            $"core={core}, early={early}, max ΔE={largestEnergyChange:F3}, dt={minInterval:F3}..{maxInterval:F3}");
        Console.WriteLine($"PASS 514 seeds: {starts.Count} vault locations, {profiles.Count} measured height profiles; "+
            $"{edges} full-domain stop comparisons, {windows} camera-window checks, {fragments} rubble landings; "+
            $"{flights} A/B full solver traversals, {alteredEner} physically changed entry energies (max Δ {largestEnergyChange:F2}), "+
            $"hit intervals {minInterval:F3}..{maxInterval:F3}s, {core} Core contacts, {receipts} identical wallet receipts ({repeatZero} retries +0 Cr).");
    }
}
namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        readonly struct Mount
        {
            public readonly string Name;
            public Mount(string name,float x=0,float y=0,float z=0){Name=name;}
        }
    }
}

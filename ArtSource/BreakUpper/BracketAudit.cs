// Read-only, advisory envelope audit against actual generated floor plans.
// Never called by the game and not an implementation of new contacts.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using DropIt;

static class BracketAudit
{
    const double OldTrolley=1.95, NewReach=1.55, AirGap=.02;
    static readonly double[] Docks={-3.64,-2.70,-2.4,-1.80,1.80,2.4,2.70,3.64};
    static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException(s);}
    static bool IsReadableFromAim(double x)=>Math.Abs(x-Math.Clamp(x,-Fall.AimLimit,Fall.AimLimit))<=NewReach;
    static bool Leaves(double candidate,double target)=>Math.Abs(candidate-target)>=NewReach+AirGap;

    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Check(Fall.Desk==1.15 && Fall.AimLimit==3 && TowerStack.Lanes==5,"stock geometry changed");
        Check(Docks.All(IsReadableFromAim),"docks are outside the real aim range");
        var firstExamples=new SortedDictionary<string,string>();
        var report=new SortedDictionary<string,int>();
        static void Count(SortedDictionary<string,int> d,string key)=>d[key]=d.GetValueOrDefault(key)+1;
        int considered=0;
        for(uint seed=0;seed<768;seed++)
        {
            var tower=CampaignFull.Build(seed,3839,true,true,true,true);
            for(int i=0;i<tower.Campaign.Ground;i++)
            {
                var layout=tower[i];
                if(layout.Shell is not (RoomShell.Bistro or RoomShell.Breakfast or RoomShell.Apartment))continue;
                Check(layout.Fixture is FloorFixture.None or FloorFixture.Bistro,"new overlap with unsupported stock fixture");
                Check(layout.Fixture==FloorFixture.None||layout.Shell!=RoomShell.Apartment,"unexpected apartment fixture");
                considered++;
                List<double> accessible=new();
                for(int l=0;l<TowerStack.Lanes;l++)
                {
                    if(layout.WeakMask!=0&&!layout.HasWeakLane(l))continue;
                    double target=layout.WeakMask==0?TowerStack.LaneX(l):layout.WeakX(l);
                    if(Math.Abs(target)<=Fall.AimLimit&&!layout.AtSupport(target)&&!layout.TouchesFixture(target))
                        accessible.Add(target);
                }
                var pool=Docks.Where(x=>Leaves(x,tower.CertifiedX)&&
                    (layout.Fixture==FloorFixture.None||Math.Abs(x-layout.FixtureX)>=NewReach+OldTrolley+AirGap)).ToArray();
                var pairs=(from a in pool from b in pool
                    where b>a && Math.Abs(b-a)>=2*NewReach+AirGap &&
                        (accessible.Count==0||accessible.Any(t=>Leaves(a,t)&&Leaves(b,t)))
                    select new[]{a,b}).ToArray();
                var candidates=pool.Where(x=>accessible.Count==0||accessible.Any(t=>Leaves(x,t))).ToArray();
                int n=pairs.Length>0?2:candidates.Length>0?1:0;
                var pick=n==2?pairs[0]:n==1?new[]{candidates[0]}:Array.Empty<double>();
                Check(pick.All(x=>Leaves(x,tower.CertifiedX)),"closed certified route");
                if(pick.Length>0&&accessible.Any())
                    Check(accessible.Any(y=>pick.All(x=>Leaves(x,y))),"closed all previously clear weak seams");
                string tag=$"{layout.Shell}/{layout.Material}/stock-{layout.Fixture}/fit-{n}";
                Count(report,tag);
                if(n!=0&&!firstExamples.ContainsKey(tag))
                    firstExamples[tag]=$"seed {seed}/storey {i+1}, existing x {layout.FixtureX}, new X {string.Join(", ",pick)}";
            }
        }
        foreach(var summary in report)
            Console.WriteLine($"{summary.Key}: {summary.Value}");
        foreach(var sample in firstExamples)
            Console.WriteLine($"{sample.Key}: {sample.Value}");
        Console.WriteLine($"PASS {considered} real bistro/breakfast/apartment records, 768 seeds, no actual contact or Cr changes.");
    }
}

using System;
using System.Collections.Generic;
using DropIt;

internal static class TowerProof
{
    static int checks;
    static void Check(bool success,string error)
    {
        checks++;
        if(!success)throw new InvalidOperationException(error);
    }
    static void Near(double a,double b) => Check(Math.Abs(a-b)<1e-8,$"{a} != {b}");

    internal static void Verify()
    {
        var sockets=new HashSet<int>();
        int generated=0,runs=0;
        for(uint entropy=0;entropy<512;entropy++)
        {
            var a=new TowerDeck(entropy);
            var b=new TowerDeck(entropy);
            var recent=new Queue<int>();
            int prev=-1;
            for(int i=0;i<32;i++)
            {
                var layout=a.Next();
                var replay=b.Next();
                Check(layout.Procedural&&layout.Seed==replay.Seed&&layout.DeskX==replay.DeskX&&
                    layout.SeamX==replay.SeamX,"nondeterministic tower");
                Check(layout.SeamSlot!=prev&&!recent.Contains(layout.Signature),"recent plan repeated");
                Check(Math.Abs(layout.SeamX)+.4<Fall.AimLimit&&Math.Abs(layout.SeamX)+1.2<6&&
                    layout.AtSeam(layout.SeamX)&&!layout.AtSeam(layout.SeamX+1),"inaccessible opening");
                prev=layout.SeamSlot;
                sockets.Add(layout.Signature);
                recent.Enqueue(layout.Signature);
                if(recent.Count>3)recent.Dequeue();
                generated++;
            }
        }
        Check(sockets.Count==TowerLayout.LayoutCount,"not every hand-authored combination used");
        for(uint seed=0;seed<TowerLayout.LayoutCount;seed++)
        {
            TowerLayout layout=TowerLayout.FromSeed(seed);
            // 2.4 m cut-out stays within the 12 m slab at every valid aim,
            // not just preset seam centres.
            var aims=new[]{layout.SeamX,layout.SeamX-.39,layout.SeamX+.39,-3d,-2.43,-1.2,0,1.2,2.43,3};
            foreach(bool dev in new[]{false,true})
            foreach(bool freeze in new[]{false,true})
            foreach(double x in aims)
            foreach(int hz in new[]{1,30,60,144,-1})
            {
                var sim=new Fall{HitPause=freeze};
                sim.SetLayout(layout,dev);
                sim.Aim(x);
                bool hitDesk=layout.TouchesDesk(x),deep=dev||layout.AtSeam(x);
                Check(!sim.PlaceBoard(Fall.BoardPlacement.Left)&&!sim.PlaceBoard(Fall.BoardPlacement.Right),
                    "locked upgrade accepted in normal mode");
                var reference=new Fall.Impact[4];
                var random=new Random((int)seed+hz+317);
                for(int rep=0;rep<12;rep++)
                {
                    Check(rep==0?sim.Release():sim.Retry(),"launch failed");
                    Check(sim.AimX==x&&sim.Board==Fall.BoardPlacement.Off&&!sim.Bounced&&sim.Count==0&&sim.OpenMask==0,
                        "dirty retry or aim changed");
                    Check(!sim.SetLayout(TowerLayout.FromSeed(seed+1),!dev),"layout mutated in flight");
                    int frames=0;
                    while(sim.State==Fall.Phase.Falling&&frames++<3000)
                    {
                        double before=sim.Bottom;
                        sim.Tick(hz>0?1d/hz:.002+random.NextDouble()*.19);
                        Check(sim.X==x&&sim.AimX==x&&sim.Bottom<=before+1e-8&&sim.Bottom>=-12&&
                            double.IsFinite(sim.Velocity)&&sim.Velocity>=0&&sim.Velocity<=8,"unstable vertical sweep");
                    }
                    Check(sim.State==Fall.Phase.Stopped&&sim.StopFloor==(deep?2:1)&&sim.OpenMask==(deep?3:1),
                        "blocked route or hit beyond completed floor");
                    int expected=(hitDesk?1:0)+(deep?3:2);
                    Check(sim.Count==expected,"missing/duplicate contacts");
                    for(int i=0;i<sim.Count;i++)
                    {
                        var hit=sim.Events[i];
                        Check(hit.Floor==i-(hitDesk?1:0)&&hit.Bypassed==(dev&&i<sim.Count-1),"bad contact order");
                        Near(hit.X,x);
                        if(dev&&hit.Open)Near(hit.Left,hit.Energy);
                        if(rep==0)reference[i]=hit;
                        else
                        {
                            var old=reference[i];
                            Near(hit.Time,old.Time);Near(hit.Energy,old.Energy);Near(hit.Resistance,old.Resistance);
                        }
                    }
                    var stop=sim.Events[sim.Count-1];
                    Check(!stop.Open&&stop.Floor==sim.StopFloor,"terminal contact invalid");
                    double e=hitDesk?22:24;
                    double terminal=dev?32:deep?e+Fall.Spacing*Fall.G-TowerLayout.WeakResistance:e;
                    Near(stop.Energy,terminal);
                    Near(stop.Resistance,deep?34:TowerLayout.RegularResistance);
                    runs++;
                }
            }
        }
        Console.WriteLine($"DROPIT TOWER PHYSICS PASS layouts={sockets.Count} generated={generated} runs={runs} assertions={checks}");
    }
}

using System;
using DropIt;
class Verify {
    static int checks;
    static void Check(bool test,string why) { checks++;if(!test)throw new Exception(why); }
    static void Near(double a,double b) => Check(Math.Abs(a-b)<1e-8,a+ " != "+b);
    public static void Main(){
        int runs=0;
        var sim=new Fall();
        var rand=new Random(386);
        foreach (bool hold in new[]{true,false})
        foreach (double x in new[]{0,2.4,-2.4,-3.0,3.0,2.24999,2.25,2.25001,0.12,-1.90,30,-32})
        foreach (int hz in new[]{15,24,30,60,90,120,144,240,1,-1}){
            sim.HitPause=hold; sim.Aim(x); double startX=sim.X;
            for (int i=0;i<20;i++) {
                Check(i==0?sim.Release():sim.Retry(),"cannot start");
                Check(sim.Count==0&&sim.OpenMask==0&&sim.Time==0&&sim.Held==0,"dirty restart");
                Near(sim.Bottom,6); Near(sim.Velocity,0);
                bool center=Math.Abs(x)<2.25;
                for(int frame=0;frame<3000&&sim.State==Fall.Phase.Falling;frame++) {
                    var previous=sim.Bottom;
                    sim.Aim(1); Check(!sim.Release()&&!sim.Retry(),"in flight");
                    sim.Tick(hz>0?1d/hz:.001+rand.NextDouble()*.24);
                    Near(sim.X,startX); Check(sim.Bottom<=previous+1e-8,"climb");
                    Check(sim.Velocity>=0&&sim.Velocity<=8,"velocity cap");
                }
                Check(sim.State==Fall.Phase.Stopped,"no stop");
                Check(sim.Count==3,"duplicate or missed");
                Check(sim.StopFloor==(center?1:2),"wrong floor");
                Check(sim.OpenMask==(center?1:3),"wrong opens");
                for(int j=0;j<3;j++) Check(sim.Events[j].Floor==j-(center?1:0),"order");
                Near(sim.Events[center?1:0].Energy,center?16:18);
                Near(sim.Events[0].Resistance,center?2:12);
                Near(sim.Events[1].Resistance,center?12:18);
                Near(sim.Events[2].Energy,center?22:24);
                Near(sim.Events[2].Resistance,center?24:34);
                Near(sim.Bottom,center?-6:-12);
                runs++;
            }
        }
        Console.WriteLine($"DROPIT PHYSICS PASS runs={runs}; assertions={checks}");
        BoardProof.Verify();
        TowerProof.Verify();
        MassProof.Verify();
    }
}

using System;
using DropIt;
using Board=DropIt.Fall.BoardPlacement;

static class BoardProof
{
    static int checks;
    static void Check(bool yes,string message)
    {
        checks++;
        if(!yes)throw new InvalidOperationException(message);
    }
    static void Near(double actual,double expected,double tolerance=1e-8)
        =>Check(Math.Abs(actual-expected)<tolerance,actual+" != "+expected);
    internal static void Verify()
    {
        int repTotal=0;
        var rng=new Random(5539);
        foreach (bool hold in new[]{true,false})
        foreach (var board in new[]{Board.Left,Board.Right})
        foreach (double offset in new[]{0,.17,-.28,.6,-.6,.95,.96,.960001,-.64,-.640001,-.95,1.3,2.4,-2.4,-3,3})
        foreach (int hz in new[]{15,24,30,60,90,120,144,240,1,-1})
        {
            var sim=new Fall{HitPause=hold};
            var straight=new Fall{HitPause=hold};
            double x=(int)board*offset;
            int rebounds=0;
            sim.Rebounded+=hit=>
            {
                rebounds++;
                Near(sim.Bottom,Fall.BoardPlane);
                Near(sim.Velocity,-Fall.BoardKick);
                Near(hit.X,x);
                Check(hit.Board==board,"unexpected board");
                Check(sim.Count==2&&sim.OpenMask==1,"wrong order of rebound");
            };
            sim.Aim(x);straight.Aim(x);
            Check(sim.PlaceBoard(board),"cannot place board");
            Check(!sim.PlaceBoard((Board)37)&&sim.Board==board,"invalid board");
            bool bounce=Fall.WouldRebound(board,x);
            double exit=bounce?Fall.BoardPreviewX(board,x):x;
            bool seam=bounce&&Fall.IsOuterSeam(exit);
            int stop=bounce?(seam?2:1):(Math.Abs(x)<Fall.Edge?1:2);
            for(int rep=0;rep<20;rep++)
            {
                rebounds=0;
                Check(rep==0?sim.Release()&&straight.Release():sim.Retry()&&straight.Retry(),"launch");
                Near(sim.X,x); Near(sim.AimX,x); Near(sim.Velocity,0); Near(sim.Time,0); Near(sim.Held,0);
                Check(!sim.Bounced&&sim.Board==board&&sim.OpenMask==0&&sim.Count==0,"dirty retry");
                double priorX=x;
                for(int frame=0;frame<3000&&sim.State==Fall.Phase.Falling;frame++)
                {
                    sim.Aim(-x);
                    Check(!sim.PlaceBoard(Board.Off),"placement must lock in flight");
                    double dt=hz>0?1d/hz:.001+rng.NextDouble()*.24;
                    sim.Tick(dt);straight.Tick(dt);
                    if(!bounce)
                    {
                        // Compare with board off at the very same frame sizes.
                        Check(sim.X==straight.X&&sim.Velocity==straight.Velocity&&
                            sim.Bottom==straight.Bottom&&sim.Time==straight.Time&&
                            sim.Held==straight.Held&&sim.State==straight.State&&
                            sim.Count==straight.Count&&sim.OpenMask==straight.OpenMask,"miss altered original path");
                    }
                    if(sim.Bounced)
                    {
                        Check(Math.Abs(sim.X)<=4.8,"left bay bounds");
                        Check((sim.X-priorX)*(int)board>=-1e-10,"uncontrolled lateral motion");
                        Check(sim.Bottom<=Fall.BoardPlane+Fall.BoardKick*Fall.BoardKick/(2*Fall.G)+1e-10,
                            "arc exceeds free vertical gap");
                    }
                    priorX=sim.X;
                }
                Check(sim.State==Fall.Phase.Stopped&&sim.StopFloor==stop,"wrong stop");
                Check(sim.Bounced==bounce&&rebounds==(bounce?1:0),"duplicate or missing rebound");
                Near(sim.X,exit);
                Near(sim.AimX,x);
                Check(sim.OpenMask==(stop==2?3:1),"wrong aperture");
                Check(sim.Count==(seam?4:3),"duplicate contact");
                Check(!sim.PlaceBoard(Board.Off),"placement changes require explicit aim");
                if(bounce)
                {
                    double energy=.5*Fall.BoardKick*Fall.BoardKick+Fall.G*(Fall.Spacing+Fall.BoardPlane);
                    Near(sim.Events[2].Energy,energy);
                    if(seam)
                    {
                        Near(sim.Events[2].Resistance,Fall.OuterSeamResistance);
                        Near(sim.Events[3].Energy,energy-Fall.OuterSeamResistance+Fall.G*Fall.Spacing);
                    }
                }
                else for(int i=0;i<sim.Count;i++)
                {
                    var a=sim.Events[i];var b=straight.Events[i];
                    Check(a.Floor==b.Floor&&a.X==b.X&&a.Time==b.Time&&a.Speed==b.Speed&&
                        a.Energy==b.Energy&&a.Resistance==b.Resistance&&a.Open==b.Open,"miss contact changed");
                }
                repTotal++;
            }
        }
        Console.WriteLine($"DROPIT BOARD PHYSICS PASS runs={repTotal}; assertions={checks}");
    }
}

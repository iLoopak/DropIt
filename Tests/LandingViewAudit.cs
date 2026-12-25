using System;
using System.Collections.Generic;
using System.Globalization;
using DropIt;

internal static class LandingViewAudit
{
    static int checks,casts,frames,shelf,terminal,one,two;
    static double minBelow=1, minBody=1, minSpace=1;
    static void Check(bool ok,string detail){checks++;if(!ok)throw new InvalidOperationException(detail);}
    static void Coordinates(LandingFrame.Plan plan,double slab,bool fixture,string id)
    {
        foreach(double y in new[]{plan.BottomY,plan.TopY})
        foreach(double x in new[]{-LandingFrame.RoomHalfWidth,LandingFrame.RoomHalfWidth})
        foreach(double z in new[]{LandingFrame.Front,LandingFrame.Rear})
        {
            var p=plan.Project(x,y,z);
            Check(p.y>=-.00001&&p.y<=1.00001&&p.x>=plan.SafeLeft&&p.x<=plan.SafeRight,
                "live room corner outside safe join:"+id+" "+p);
        }
        double bodyY=slab+(fixture?Fall.Desk:0)+Fall.BodyHalfHeight;
        var bodyLo=plan.Project(-3,bodyY-Fall.BodyHalfHeight,0);
        var bodyHi=plan.Project(3,bodyY+Fall.BodyHalfHeight,0);
        double height=bodyHi.y-bodyLo.y;
        Check(height>=.045&&bodyLo.y>.185&&bodyHi.y<.96,"washer unreadable "+id);
        minBody=Math.Min(minBody,height);
        double space=1-plan.SafeRight;
        Check(space>=.16,"right thermal receipt not reserved "+id);
        minSpace=Math.Min(minSpace,space);
        if(!plan.Technical)
        {
            double belowHeight=plan.Project(0,slab,0).y-plan.Project(0,slab-plan.AuthoredBelow*Fall.Spacing,0).y;
            minBelow=Math.Min(minBelow,belowHeight);
            Check(belowHeight>=.14,"real lower rooms reduced to a sliver "+id);
        }
        else
        {
            var sign=plan.Project(0,slab-4.1,1.3);
            Check(sign.x>=plan.SafeLeft&&sign.x<=plan.SafeRight&&sign.y>.13&&sign.y<.83,
                "tail annotation falls beyond its projection-safe lane");
        }
        frames++;
    }
    static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        // Exact fixture runner; no alternate geometry/pressure is onscreen.
        var f=new Fall();
        var w=new UpperWindow(true);
        var stops=new HashSet<int>();
        var rate=new[]{30,60,144};
        var masks=new[]{3839UL,4095UL};
        double[] aspects={1,1.05,1.2,4d/3,1.6,16d/9,2.1,2.3999,2.4};
        for(uint seed=0;seed<256;seed++)
        foreach(ulong mask in masks)
        {
            var t=UpperTower.Compose(seed,UpperProfile.Mixed24,mask,true,true,true,true);
            f.SetStack(t,allowPickup:true);
            for(int aim=-20;aim<=20;aim++)
            {
                double x=aim*.15;
                f.Aim(x);w.Begin(t);
                f.Release();
                int ticks=0;
                while(f.State==Fall.Phase.Falling&&ticks++<144*32)f.Tick(1d/rate[(int)seed%3]);
                w.Sync(f);
                Check(f.State==Fall.Phase.Stopped&&w.Active<=7&&w.Cursor==f.StopFloor&&w.Last<=t.LowestAuthoredFloor,
                      "base solver/cutaway capacity mismatch");
                Check(f.StopFloor==t.PredictStopFloor(x)&&f.X==x,"camera proof altered old ordinary solver");
                var end=f.Events[f.Count-1];
                var before=(f.Count,f.OpenMask,f.State,f.Depth,t.Fingerprint,w.First,w.Last,w.Active);
                bool isTerminal=f.StopFloor==t.LowestAuthoredFloor && t[f.StopFloor].Material==FloorMaterial.Terminal &&
                                t[f.StopFloor].Section==FloorSection.Catch;
                if(isTerminal)terminal++;
                if(end.IsFixture)shelf++;
                int below=0;
                foreach(double a in aspects)
                {
                    var p=LandingFrame.Choose(f.StopFloor,t.LowestAuthoredFloor,w.First,w.Last,isTerminal,
                        Fall.SlabY(f.StopFloor),Fall.Spacing,a);
                    Check(p.Valid&&p.Technical==isTerminal&&f.StopFloor+p.AuthoredBelow<=w.Last,
                          "new or unbound floor or fake ground");
                    int expected=Math.Min(2,t.LowestAuthoredFloor-f.StopFloor);
                    Check(p.AuthoredBelow==expected&& (p.AuthoredBelow>0||p.Technical),
                          "visible atlas failed to show the authored next floors");
                    for(int i=1;i<=p.AuthoredBelow;i++)
                        Check(!f.IsOpen(f.StopFloor+i)&&w.TryRead(w.SlotFor(f.StopFloor+i),out var row)&&
                            row.Storey==f.StopFloor+i&&w.Current(row),"bad downstream floor binding");
                    if(expected>0)Check(p.BottomY<=Fall.SlabY(f.StopFloor+expected)-.65,
                                         "next real slab missed lower camera edge");
                    Coordinates(p,Fall.SlabY(f.StopFloor),end.IsFixture,$"seed {seed}/x {x}/stop {f.StopFloor}/aspect {a}");
                    below=p.AuthoredBelow;
                }
                Check(before==(f.Count,f.OpenMask,f.State,f.Depth,t.Fingerprint,w.First,w.Last,w.Active),
                      "view mutated underlying runtime");
                stops.Add(f.StopFloor);
                casts++;
                if(below==1)one++;
                if(below==2)two++;
            }
        }
        Check(terminal>0&&two>0,"last and early native layout types not sampled");
        foreach(double a in aspects)
        {
            var edge=UpperWindow.StreamRange(22,24);
            var p=LandingFrame.Choose(22,23,edge.first,edge.last,false,Fall.SlabY(22),Fall.Spacing,a);
            Check(p.Valid&&p.AuthoredBelow==1&&!p.Technical,"penultimate coordinate case");
            Coordinates(p,Fall.SlabY(22),false,"one authored floor dry projection");
            Coordinates(p,Fall.SlabY(22),true,"existing desk pose geometry");
        }
        foreach(double bad in new[]{.7,double.NaN,2.5,double.PositiveInfinity})
            Check(!LandingFrame.Choose(2,23,0,4,false,-12,6,bad).Valid,"unsupported aspect should fall back");
        Check(!LandingFrame.Choose(2,23,0,2,false,-12,6,1.4).Valid,"cannot fake floors missing from the stream");
        Check(!LandingFrame.Choose(23,23,19,23,false,-138,6,1.4).Valid,"no technical tail on a non-catch");
        Check(!LandingFrame.Choose(21,23,17,23,true,-126,6,1.4).Valid,"technical end asserted above real final");
        Console.WriteLine($"PASS landing-view casts={casts} frames={frames} checks={checks} stops={stops.Count} " +
             $"1-below={one} 2-below={two} fixture={shelf} terminal={terminal} stock=7 body-min={minBody:P1} " +
             $"authored-below-height-min={minBelow:P1} right-min={minSpace:P1}");
    }
}

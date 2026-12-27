using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static void ValidateMixedView(DropGame game)
        {
            var f=game.Sim;
            var (first,last)=game.Scene.VisibleRange;
            var (expectedFirst,expectedLast)=UpperWindow.StreamRange(f.OpenedCount,f.Stack.FloorCount);
            Assert(first==expectedFirst&&last==expectedLast&&game.Scene.RoomCount==UpperTower.MixedCount
                &&game.Scene.ActiveRooms==last-first+1&&game.Scene.ActiveRooms<=UpperWindow.Slots,
                "rolling physical/visual bounds do not agree");
            for(int i=first;i<=last;i++)
            {
                var bay=f.Stack[i];
                Assert(game.Scene.IsOpen(i)==f.IsOpen(i),"not a real or incorrectly reset aperture");
                Assert(game.Scene.RoomStyle(i)==bay.Style,"recycled room retained another arrangement");
                Assert(game.Scene.HasFixture(i)==(bay.Fixture!=FloorFixture.None)&&
                    (bay.Fixture==FloorFixture.None||Math.Abs(game.Scene.FixtureX(i)-bay.FixtureX)<.001),
                    "fixture not on the visible swept socket");
                if(f.IsOpen(i))continue;
                Assert(game.Scene.WeakMask(i)==bay.WeakMask&&
                    ((bay.Supported&&Math.Abs(game.Scene.SupportX(i)-bay.SupportX)<.001)||
                     (!bay.Supported&&float.IsNaN(game.Scene.SupportX(i)))),"pooled seams or reinforcement did not reset");
            }
            var washer=game.lens.WorldToViewportPoint(new Vector3((float)f.X,(float)f.Bottom+Fall.BodyHalfHeight,0));
            Assert(washer.x>=0&&washer.x<=1&&washer.y>=0&&washer.y<=1,"washer fell out of frame");
        }
        static void VerifiedMixedGuide(DropGame game)
        {
            var controls=game.Controls;
            var tower=game.Sim.Stack;
            Assert(controls.GuideFits()&&controls.GuideRows<=UpperTower.TrialCount&&
                controls.FloorDepthLabel(0)=="6 m"&&controls.FloorDepthLabel(controls.GuideRows-1)=="144 m",
                "shortened guide lost either endpoint or was clipped");
            var gates=new HashSet<int>();
            for(int i=2;i<tower.LowestAuthoredFloor;i++)
                if(tower[i].Material==FloorMaterial.Braced)gates.Add(i);
            for(int r=0;r<controls.GuideRows;r++)gates.Remove(controls.GuideStorey(r));
            Assert(gates.Count==0,"a gate is not displayed at its actual depth");
        }
        static void FinishMixed(DropGame game,int rate,bool hitch,bool sampleViews=true)
        {
            var sim=game.Sim;
            var start=game.Scene.StreamStock;
            int k=0;
            while(sim.State==Fall.Phase.Falling&&k++<rate*56)
            {
                game.Step(hitch&&k%19==1?1.13:1d/rate);
                Assert(sim.Depth<=144&&sim.MaxDepth==144&&sim.Velocity<=Fall.Limit
                    &&double.IsFinite(sim.Velocity)&&sim.Velocity>=0&&sim.X==sim.AimX,"per-frame physical bounds");
                if(sim.State==Fall.Phase.Falling)
                    Assert(game.Controls.FlightLabel==$"Patro {sim.OpenedCount+1} z 24","flight counter fell behind");
                if(sampleViews)ValidateMixedView(game);
            }
            var end=game.Scene.StreamStock;
            Assert(sim.State==Fall.Phase.Stopped&&game.Contacts==sim.Count&&sim.OpenedCount==sim.StopFloor&&
                end.shell==start.shell&&end.fixture==start.fixture,"missed physical bang or pool grew during flight");
            Assert(end.binds==Math.Min(sim.Stack.FloorCount,sim.OpenedCount+UpperWindow.StreamLead+1)
                &&end.shell<=UpperPoolDemand.ShellBudget&&end.fixture<=UpperPoolDemand.FixtureBudget,
                "recycling aliased an old storey or exceeded the stock budget");
            if(sim.StopFloor==sim.LowestAuthoredFloor)
                Assert(!sim.Events[sim.Count-1].Open&&game.Controls.StopLabel=="Záchyt · 144 m",
                    "landing is missing or measured from wrong datum");
        }
        static IEnumerator VerifyMixedSupport(DropGame game,int width,int height)
        {
            const uint twoSockets=1013904242u;
            var sim=game.Sim;
            Assert(game.SeedForProof(twoSockets)&&sim.PickupCount==2,"failed to find seeded deep help");
            var tower=sim.Stack;
            yield return null;
            Canvas.ForceUpdateCanvases();
            VerifiedMixedGuide(game);
            for(int i=0;i<sim.PickupCount;i++)
            {
                var socket=sim.PickupAt(i);
                int row=0;
                while(row<game.Controls.GuideRows&&game.Controls.GuideStorey(row)!=socket.Storey)row++;
                Assert(row<game.Controls.GuideRows,"support gate was omitted from the guide");
                var pin=game.Controls.PickupGuidePosition(i);
                var token=game.Scene.MassView.MarkerPosition(i);
                Assert(game.Controls.PickupGuideVisible(i)&&game.Scene.MassView.MarkerVisible(i)&&
                    Mathf.Abs(pin.x-(144+(float)socket.X*16))<.001f&&Mathf.Abs(pin.y-(-45-row*21))<.001f&&
                    Mathf.Abs(token.x-(float)socket.X)<.001f&&Mathf.Abs(token.y-(float)socket.WorldY)<.001f,
                    "guide dot and physical authored socket disagree");
            }
            Capture(game,"S01-two-real-sockets",width,height);
            for(int i=0;i<sim.PickupCount;i++)
            {
                var p=sim.PickupAt(i);
                game.Place(p.X);game.InputStep(Vector2.zero,space:true);
                FinishMixed(game,60,false);
                var unspent=StackTrace(sim);
                int baseline=sim.StopFloor;
                Assert(baseline==p.Storey&&sim.Charge==Fall.ChargePhase.Ready,"without E cannot gain depth");
                game.InputStep(Vector2.zero,retry:true);
                bool pictured=false;
                int n=0;
                while(sim.State==Fall.Phase.Falling&&n++<9000)
                {
                    if(i==1&&!pictured&&sim.Charge==Fall.ChargePhase.Ahead&&sim.Depth>Fall.DepthAt(p.WorldY)-5&&
                        sim.OpenedCount>=p.Storey-1)
                    {
                        Assert(!game.Scene.MassView.MarkerVisible(0)&&game.Scene.MassView.MarkerVisible(1),
                            "missed shallow socket didn't leave the deep route active");
                        Capture(game,"S02-deep-socket-in-its-bay",width,height);
                        pictured=true;
                    }
                    if(sim.Charge==Fall.ChargePhase.Ready)break;
                    game.Step(1d/60);
                }
                Assert(sim.CanArm&&sim.OpenedCount==p.Storey&&sim.Charge==Fall.ChargePhase.Ready,
                    "charge cue is not waiting at the actual next slab");
                double ready=sim.Time;
                while(sim.State==Fall.Phase.Falling&&sim.Time-ready<.28)game.Step(1d/60);
                Assert(sim.CanArm,"needed unrealistically early input in native proof");
                if(i==1)Capture(game,"S03-press-E-before-the-wall",width,height);
                game.InputStep(Vector2.zero,charge:true);
                FinishMixed(game,60,false);
                int at=BoostedIndex(sim);
                Assert(at>=0&&sim.Events[at].Storey==p.Storey&&sim.StopFloor>baseline&&
                    sim.StopFloor<sim.LowestAuthoredFloor&&!game.Scene.MassView.AvailableVisible&&
                    (i==0||pictured),"pickup skipped a floor, missed its bay, or offered second stock");
                AssertSameChargePrefix(unspent,sim,at);
                Debug.Log($"DROPIT ROUTE support seed={twoSockets} slot={i+1} storey={p.Storey+1} depth={Fall.DepthAt(Fall.SlabY(baseline)):0}->{sim.Depth:0}m");
            }
        }

        static IEnumerator VerifyMixed(DropGame game)
        {
            var sim=game.Sim;
            Capturing=true;
            Assert(game.UsesMixed&&game.Wallet==null&&UpperTower.IsMixed(sim.Stack),"missing required authored mixed assets");
            int width=game.CompactProof?640:1440,height=game.CompactProof?480:900;
            int runs=0,retries=0, homeCount=0,followed=0;
            var chest=new HashSet<int>();
            foreach(uint seed in new[]{41u,42u,79u})
            {
                Assert(game.SeedForProof(seed),"cannot install 24-storey seed");
                var layout=sim.Stack;
                yield return null;
                Canvas.ForceUpdateCanvases();
                VerifiedMixedGuide(game);ValidateMixedView(game);
                if(seed==41u)Capture(game,"M01-tower-cutaway",width,height);
                chest.Clear();
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                {
                    double x=TowerStack.LaneX(lane);
                    int stop=game.DeveloperMass?sim.LowestAuthoredFloor:layout.PredictStopFloor(x);
                    game.Place(x);
                    game.InputStep(Vector2.zero,space:true);
                    Assert(game.Scene.Clean&&sim.Count==0,"old fragments or contacts at start");
                    var seen=new HashSet<int>();
                    if(seed==41u&&x==layout.CertifiedX)
                    {
                        while(sim.State==Fall.Phase.Falling)
                        {
                            game.Step(1d/60);
                            ValidateMixedView(game);
                            for(int floor=game.Scene.VisibleRange.first;floor<=game.Scene.VisibleRange.last;floor++)
                                if(layout[floor].Shell==RoomShell.Apartment&&seen.Add(floor))
                                {
                                    homeCount++;
                                    if(homeCount==1&&floor==12)
                                        Debug.Log("DROPIT ROUTE first apartment appears at group edge.");
                                }
                            if(layout[sim.OpenedCount].Shell==RoomShell.Apartment&&seen.Count>=3)
                            {
                                Capture(game,"M02-real-apartments",width,height);
                                break;
                            }
                        }
                    }
                    FinishMixed(game,60,false);
                    Assert(sim.X==x&&sim.StopFloor==stop&&stop>=2,"unexpected actual stop for fixed X");
                    Assert(Math.Abs(sim.Depth-Fall.DepthAt(Fall.SlabY(stop)))<1e-8,"actual depth");
                    Assert(sim.Events[sim.Count-1].Bypassed==false&&sim.Events[sim.Count-1].Open==false,
                        "no valid terminal impact");
                    if(game.DeveloperMass)
                        Assert(sim.Depth==144&&!sim.Pickup.Enabled&&game.Record.BestMetres==0&&!game.Record.MarkerVisible,
                            "debug unlocked progression or exceeded 144 m");
                    chest.Add(stop);
                    runs++;
                    if(stop!=sim.LowestAuthoredFloor)continue;
                    game.Step(.76);
                    var floorRubble=game.Scene.RubbleSnapshot();
                    followed+=floorRubble.followed;
                    if(seed==41u&&lane==(int)Math.Round(layout.CertifiedX/1.2)+2)
                        Capture(game,"M03-end-of-stream",width,height);
                    var reference=StackTrace(sim);
                    foreach(int rate in new[]{30,144})
                    {
                        game.InputStep(Vector2.zero,retry:true);
                        Assert(sim.X==x&&game.Scene.Clean&&game.Scene.RubbleSnapshot().total==0,
                            "reused carrier kept an old view or aim");
                        FinishMixed(game,rate,true);
                        Assert(sim.StopFloor==stop&&sim.Count==reference.Length,"replayed collision order drift");
                        for(int i=0;i<sim.Count;i++)Assert(sim.Events[i].Equals(reference[i]),"hitch changed impact");
                        retries++;
                    }
                }
                Assert(chest.Count==(game.DeveloperMass?1:5),"fixed-aim branches collapsed");
            }
            Assert(homeCount>=3,"never streamed visible residential floors");
            var recent=new Queue<ulong>();
            recent.Enqueue(sim.Stack.RouteKey);
            for(int i=0;i<13;i++)
            {
                Assert(game.NewLayout()&&!recent.Contains(sim.Stack.RouteKey)&&game.Scene.Clean&&sim.Depth==0,
                    "reroll persisted slot state or repeated an earlier outcome");
                recent.Enqueue(sim.Stack.RouteKey);if(recent.Count>4)recent.Dequeue();
                ValidateMixedView(game);
            }
            if(!game.DeveloperMass)
            {
                var support=VerifyMixedSupport(game,width,height);
                while(support.MoveNext())yield return support.Current;
                game.Record.ClearProof();
                double previous=0;
                foreach(uint seed in new[]{41u,42u})
                {
                    game.SeedForProof(seed);
                    var p=sim.Pickup;
                    Assert(p.Enabled,"mixed proof pickup unavailable");
                    game.Place(p.X);game.InputStep(Vector2.zero,space:true);FinishMixed(game,60,false);
                    double d=sim.Depth;
                    game.InputStep(Vector2.zero,retry:true);
                    StepToOwnedCharge(game,p.UsefulSlab,60);
                    game.InputStep(Vector2.zero,charge:true);
                    FinishMixed(game,60,false);
                    Assert(sim.Charge==Fall.ChargePhase.Spent&&sim.Depth>d&&sim.Depth<144,"manual mass charge did not help");
                    previous=Math.Max(previous,sim.Depth);
                    Assert(game.Record.BestMetres==previous,"record not settled from real contact");
                }
            }
            var cordProof=VerifyPowerCord(game,width,height);
            while(cordProof.MoveNext())yield return cordProof.Current;
            var stock=game.Scene.StreamStock;
            Debug.Log($"DROPIT PROOF PASS mode=mixed width={width} height={height} launches={runs} replays={retries} floors=24 maxActive=7 stock={stock.shell}/{stock.fixture} followed={followed} apartmentsObserved={homeCount} dev={game.DeveloperMass}");
        }
    }
}

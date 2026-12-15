using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static void ValidateUpperView(DropGame game)
        {
            var f=game.Sim;
            var (first,last)=game.Scene.VisibleRange;
            Assert(game.UsesUpper&&f.Stack.FloorCount==UpperTower.TrialCount&&
                first==Math.Max(0,f.OpenedCount-UpperWindow.Trail)&&
                last==Math.Min(f.LowestAuthoredFloor,f.OpenedCount+UpperWindow.Lead)&&
                game.Scene.ActiveRooms<=UpperWindow.Slots&&game.Scene.RoomCount==f.Stack.FloorCount&&
                game.Scene.OpenedCount==f.OpenedCount,"authored bays or active cutaway are out of physical order");
            Assert(game.Controls.GuideRows==f.Stack.FloorCount&&
                game.Controls.FloorDepthLabel(0)=="6\u00a0m"&&game.Controls.FloorDepthLabel(11)=="72\u00a0m",
                "guide starts or ends at the wrong depth");
        }
        static void FinishUpper(DropGame game,int rate,bool hitch)
        {
            var f=game.Sim;
            int k=0;
            while(f.State==Fall.Phase.Falling&&k++<rate*34)
            {
                double dt=hitch&&k%19==1?1.13:1d/rate;
                game.Step(dt);
                Assert(f.Depth<=f.MaxDepth&&f.MaxDepth==72&&f.Velocity<=Fall.Limit&&
                    double.IsFinite(f.Velocity)&&f.Velocity>=0&&Math.Abs(f.X)<=Fall.AimLimit,"long view broke physical limits");
                ValidateUpperView(game);
            }
            Assert(f.State==Fall.Phase.Stopped&&game.Contacts==f.Count,"long drop missed contact or never stopped");
        }

        static IEnumerator VerifyCompact(DropGame game)
        {
            Assert(game.SeedForProof(41),"compact seed unavailable");
            yield return null;
            game.Step(0);
            Canvas.ForceUpdateCanvases();
            Assert(Screen.width==640&&Screen.height==480&&game.Controls.GuideFits(),"compact guide clipped");
            var f=game.Sim;
            Assert(f.Pickup.Enabled&&game.Controls.PreviewVisible,"compact pickup hint hidden");
            game.Place(f.Pickup.X);
            game.Step(0);
            Capture(game,"U01-compact-640x480",640,480);
            game.InputStep(Vector2.zero,space:true);
            FinishUpper(game,60,false);
            Canvas.ForceUpdateCanvases();
            Assert(game.Controls.StopLabel.EndsWith("m"),"no physical stop depth in compact view");
            Capture(game,"U02-compact-stop-640x480",640,480);
            Debug.Log("DROPIT PROOF PASS mode=upper-compact width=640 height=480 guideRows=12");
        }

        static IEnumerator VerifyUpper(DropGame game)
        {
            var f=game.Sim;
            Capturing=true;
            Assert(game.UsesUpper&&game.Controls.DeveloperBadge==game.DeveloperMass&&game.Scene.Board==null,
                "released build does not use real 12-floor scene");
            if(game.DeveloperMass)
                Assert(!f.Pickup.Enabled&&game.Scene.MassView==null&&!game.Record.MarkerVisible,"DEV has an upgrade or record");
            else
                Assert(f.Pickup.Enabled&&game.Scene.MassView.AvailableVisible&&game.Controls.PreviewVisible,
                    "first layout is missing an approachable pickup");
            int normalDrops=0,chargePairs=0, mouse=0, keys=0;
            var distinctStops=new HashSet<int>();
            var sequences=new HashSet<ulong>();
            var visualDressing=new HashSet<(int a,int b)>();
            foreach(uint seed in new[]{41u,42u,79u})
            {
                Assert(game.SeedForProof(seed),"cannot load long seed");
                var layout=f.Stack;
                ReadyStack(game,layout);
                ValidateUpperView(game);
                sequences.Add(layout.SequenceKey);
                visualDressing.Add(game.Scene.DressingMeshes(0));
                var stops=new HashSet<int>();
                if(seed!=79u)
                {
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    Assert(game.Controls.GuideFits(),"full guide clipped on default framing");
                    if(!game.DeveloperMass)Capture(game,seed==41u?"U01-hotel-plan":"U02-other-plan");
                }
                for(int lane=-1;lane<=TowerStack.Lanes;lane++)
                {
                    double x=lane<0?-Fall.AimLimit:lane==TowerStack.Lanes?Fall.AimLimit:TowerStack.LaneX(lane);
                    int predicted=game.DeveloperMass?layout.LowestAuthoredFloor:layout.PredictStopFloor(x);
                    stops.Add(predicted); distinctStops.Add(predicted);
                    foreach(int rate in new[]{30,60,144})
                    {
                        game.Place(x);
                        var pixel=game.lens.WorldToScreenPoint(new Vector3((float)x,7.05f,0));
                        Fall.Impact[] expected=null;
                        for(int rep=0;rep<3;rep++)
                        {
                            if(rep==0&&rate!=60)
                            {
                                game.InputStep(pixel,press:true);
                                game.InputStep(pixel,up:true);
                            }
                            else if(rep==0)game.InputStep(Vector2.zero,space:true);
                            else if(rep==1)game.InputStep(Vector2.zero,retry:true);
                            else
                            {
                                yield return null;
                                Canvas.ForceUpdateCanvases();
                                var p=game.Controls.Centre(Hud.Action.Retry);
                                Assert(game.Controls.Click(p)==Hud.Action.Retry,"retry hit target missing");
                                game.InputStep(p,press:true);
                            }
                            Assert(f.State==Fall.Phase.Falling&&Math.Abs(f.AimX-x)<.001,
                                "real launch/retry lost its aim");
                            ReadyStack(game,layout);ValidateUpperView(game);
                            var fixedAim=f.AimX;
                            game.InputStep(Vector2.zero,dx:1,space:true,retry:true);
                            Assert(f.X==fixedAim&&!game.NewLayout(),"active fall accepted a new route");
                            FinishUpper(game,rate,rep==2);
                            Assert(f.X==fixedAim&&f.StopFloor==predicted&&f.OpenedCount==predicted&&
                                !f.Events[f.Count-1].Open&&game.Controls.StopLabel.EndsWith("m"),"different actual stop");
                            Assert(f.Events[f.Count-1].Storey==predicted,"stop fixture index vs absolute floor");
                            int opening=0;
                            for(int i=0;i<f.Count;i++)
                            {
                                var hit=f.Events[i];
                                if(!hit.IsFixture&&hit.Storey<2)
                                {
                                    Assert(hit.Open&&hit.Bypassed==game.DeveloperMass,"warmup isn't guaranteed");
                                    opening++;
                                }
                                Assert(!hit.Boosted,"unassisted port fired an upgrade");
                                if(game.DeveloperMass)
                                {
                                    Assert(hit.Bypassed==(i!=f.Count-1)&&
                                        !game.Record.MarkerVisible&&game.Record.BestMetres==0,
                                        "DEV wrote a record or bypassed the terminal floor");
                                }
                                if(expected!=null)
                                {
                                    var before=expected[i];
                                    Assert(hit.Open==before.Open&&hit.Storey==before.Storey&&hit.Speed==before.Speed&&
                                        hit.Resistance==before.Resistance&&Math.Abs(hit.Time-before.Time)<1e-8,
                                        "repeat or frame hitch changed a physical event");
                                }
                            }
                            Assert(opening==2,"did not see both authored initial slabs");
                            if(expected==null)expected=StackTrace(f);
                            else Assert(expected.Length==f.Count,"repeated run changed number of contacts");
                            if(rate==60&&rep==0)
                                Debug.Log($"DROPIT ROUTE upper seed={seed} x={fixedAim:F2} recipe={layout.Recipe} dev={game.DeveloperMass} depth={f.Depth:F2}m storey={f.StopFloor+1}");
                            normalDrops++;
                        }
                    }
                }
                if(!game.DeveloperMass)Assert(stops.Count==5,"same seed lacks five meaningful depths");
            }
            Assert(sequences.Count>=2&&visualDressing.Count>=2,"all long layouts have the same shells and initial prop meshes");
            if(game.DeveloperMass)
            {
                Assert(f.StopFloor==11&&f.Depth==72&&!f.Pickup.Enabled&&!game.Controls.ChargeVisible,
                    "DEV went beyond the finished 12th slab");
                game.Step(.76);
                Capture(game,"U08-dev-solid-catch");
                Debug.Log($"DROPIT PROOF PASS mode=upper-dev runs={normalDrops} depth={f.Depth:0} maxActive={UpperWindow.Slots}");
                yield break;
            }
            foreach(uint seed in new[]{41u,42u})
            foreach(int rate in new[]{30,60,144})
            {
                game.SeedForProof(seed);
                var layout=f.Stack;
                var p=f.Pickup;
                Assert(p.Enabled&&p.UsefulSlab>=2,"missing real useful pickup");
                game.Place(p.X);game.InputStep(Vector2.zero,space:true,charge:true);
                FinishUpper(game,rate,false);
                var unassisted=StackTrace(f);
                double baseline=f.Depth;
                Assert(f.Charge==Fall.ChargePhase.Ready&&f.StopFloor==layout.PredictStopFloor(p.X),"pickup without E affected the fall");
                if(seed==41u&&rate==60)
                {
                    game.Step(.70);
                    Capture(game,"U03-before-charge");
                }
                game.InputStep(Vector2.zero,retry:true);
                ReadyStack(game,layout);
                Assert(f.Pickup.X==p.X&&f.AimX==p.X&&f.Charge==Fall.ChargePhase.Ahead,"Retry changed the long pickup");
                StepToOwnedCharge(game,p.UsefulSlab,rate);
                if(rate==60)
                {
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var pixel=game.Controls.Centre(Hud.Action.Charge);
                    Assert(game.Controls.Click(pixel)==Hud.Action.Charge,"long scene cannot arm by mouse");
                    game.InputStep(pixel,press:true);mouse++;
                }
                else{game.InputStep(Vector2.zero,charge:true);keys++;}
                Assert(f.Charge==Fall.ChargePhase.Armed,"long scene could not arm pickup");
                FinishUpper(game,rate,false);
                int where=BoostedIndex(f);
                Assert(where>=0&&f.Depth>baseline&&f.Events[where].Storey==p.UsefulSlab&&
                    f.Charge==Fall.ChargePhase.Spent,"long route did not get optional benefit");
                AssertSameChargePrefix(unassisted,f,where);
                if(seed==41u&&rate==60)
                {
                    game.Step(.70);
                    Capture(game,"U04-after-charge");
                }
                Debug.Log($"DROPIT ROUTE upper-charge seed={seed} x={p.X:F2} hz={rate} depth={baseline:F1}->{f.Depth:F1}m");
                chargePairs++;
            }

            game.Record.ClearProof();
            game.SeedForProof(41u);
            var replay=f.Stack;
            game.Place(0);game.InputStep(Vector2.zero,space:true);FinishUpper(game,60,false);
            Assert(f.Depth==18&&game.Record.BestMetres==18,"initial stop record is not relative to the hanger");
            game.Place(replay.CertifiedX);game.InputStep(Vector2.zero,space:true);
            for(int i=0;i<2000&&f.Depth<24;i++)game.Step(1d/120);
            Capture(game,"U05-through-the-tower");
            FinishUpper(game,60,true);
            game.Step(.76);
            Assert(f.Depth==72&&game.Record.BestMetres==72&&game.Controls.StopLabel=="Záchyt · 72\u00a0m"&&
                f.Stack.FloorCount==12&&!f.Events[f.Count-1].Open,
                "bottom record/label was not measured at the visible physical stop");
            Capture(game,"U06-authored-catch");
            var debris=VerifyUpperDebris(game);
            while(debris.MoveNext())yield return debris.Current;

            game.InputStep(Vector2.zero,retry:true);
            ValidateUpperView(game);ReadyStack(game,replay);
            Assert(game.Record.BestMetres==72&&f.AimX==replay.CertifiedX&&f.Depth==0,
                "new run retained a result or lost previous personal best");
            FinishUpper(game,60,false);game.Step(.76);
            var recent=new Queue<ulong>();
            recent.Enqueue(f.Stack.RouteKey);
            for(int i=0;i<8;i++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                var pixel=game.Controls.Centre(Hud.Action.NewLayout);
                Assert(game.Controls.Click(pixel)==Hud.Action.NewLayout,"New layout not in playable HUD");
                game.InputStep(pixel,press:true);
                var t=f.Stack;
                ReadyStack(game,t);ValidateUpperView(game);
                Assert(!recent.Contains(t.RouteKey)&&f.State==Fall.Phase.Aiming&&f.Depth==0&&
                    t.FloorCount==12,"New layout had a repeated route or stale physics");
                recent.Enqueue(t.RouteKey);
                if(recent.Count>4)recent.Dequeue();
            }
            Debug.Log($"DROPIT PROOF PASS mode=upper-authored runs={normalDrops} distinctStops={distinctStops.Count} chargedPairs={chargePairs} keys={keys} click={mouse} maxActive={UpperWindow.Slots} depth=18..72");
        }
        static IEnumerator VerifyUpperDebris(DropGame game)
        {
            var f=game.Sim;
            var tower=f.Stack;
            int followed=0;
            for(int i=0;i<8;i++)
            {
                game.Step(2.5);
                var a=game.Scene.RubbleSnapshot();
                Assert(a.total>0&&a.total<=f.OpenedCount*3&&a.visible>0&&a.error<.022f,
                    "landed native fragments are missing, over budget, or float");
                game.Step(.22);
                var b=game.Scene.RubbleSnapshot();
                Assert(a==b,"resting native debris creeps after settling");
                followed+=a.followed;
                if(i==0)
                {
                    Capture(game,"U07-rubble-resting");
                    Debug.Log($"DROPIT ROUTE rubble depth={f.Depth:0}m parked={a.total} visible={a.visible} yError={a.error:F5}m");
                }
                if(followed>0)break;
                game.InputStep(Vector2.zero,retry:true);
                ReadyStack(game,tower);
                Assert(game.Scene.RubbleSnapshot().total==0,"Retry left old rubble in the new run");
                FinishUpper(game,60,i%2==0);
                yield return null;
            }
            Assert(followed>0,"no native piece passed a second genuinely open hole");
            game.InputStep(Vector2.zero,space:true);
            Assert(f.State==Fall.Phase.Aiming&&game.Scene.Clean&&game.Scene.RubbleSnapshot().total==0,
                "re-aim left stale rubble or an opened slab");
            Capture(game,"U09-rubble-reset");
            game.InputStep(Vector2.zero,space:true);
            FinishUpper(game,60,true);
            Debug.Log($"DROPIT PROOF PASS mode=upper-rubble through={followed} reset=clean");
        }
    }
}

using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // Explicit, offline test mode in the actual player. Same scene, prefabs, input
    // action handlers and fall solver as play. The human blind trial stays separate.
    internal static partial class PlayerProof
    {
        public static bool Capturing {get; private set;}
        static string directory;
        static void Assert(bool condition,string error)
        {
            if(!condition)throw new InvalidOperationException("Drop verification: "+error);
        }
        public static IEnumerator Run(DropGame game)
        {
            var routine=StartProof(game);
            for(;;)
            {
                bool again;
                try { again=routine.MoveNext(); }
                catch(Exception e)
                {
                    Debug.LogException(e);
                    Application.Quit(1);
                    yield break;
                }
                if(!again)break;
                yield return routine.Current;
            }
            Application.Quit(0);
        }
        static IEnumerator StartProof(DropGame game)
        {
            var args=Environment.GetCommandLineArgs();
            int idx=Array.IndexOf(args,"-dropProofOut");
            directory=idx>=0&&idx+1<args.Length?args[idx+1]:Path.Combine(Application.temporaryCachePath,"DropItProof");
            Directory.CreateDirectory(directory);
            for(int i=0;i<5;i++)yield return null;
            Debug.Log($"DROPIT PLAYER {Application.unityVersion} GPU={SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
            var work=game.CampaignProof?VerifyCampaign(game):game.ForkLessonProof?VerifyForkLesson(game):
                game.LandingViewProof?VerifyLandingView(game):
                game.FastStartProof?VerifyFastStart(game):
                game.SideImpulseProof?VerifySideImpulse(game):
                game.SpinVisualProof?VerifySpinVisual(game):
                game.MixedEconomyProof?VerifyMixedEconomy(game):game.EconomyProof?VerifyEconomy(game):
                game.BoardFixture?VerifyLegacy(game):
                game.ShortFixture?(game.DeveloperMass?VerifyDeveloper(game):VerifyLayouts(game)):
                game.MixedProof?VerifyMixed(game):
                game.UsesUpper?(game.CompactProof?VerifyCompact(game):VerifyUpper(game)):
                game.PickupProof?VerifyCharge(game):VerifyStack(game);
            while(work.MoveNext())yield return work.Current;
        }
        static IEnumerator VerifyLegacy(DropGame game)
        {
            var sim=game.Sim;
            var times=new List<double>();
            var frames=new List<double>();
            int count=0;
            const double afterBounce=.5*Fall.BoardKick*Fall.BoardKick+
                Fall.G*(Fall.Spacing+Fall.BoardPlane);
            var routes=new (string name,double start,Fall.BoardPlacement setup,bool bounce,int floor,int mask,
                int contacts,double energy,double resistance)[]
            {
                ("straight-centre",0,Fall.BoardPlacement.Off,false,1,1,3,22,24),
                ("straight-right",2.4,Fall.BoardPlacement.Off,false,2,3,3,24,34),
                ("straight-left",-2.4,Fall.BoardPlacement.Off,false,2,3,3,24,34),
                ("rebound-left",0,Fall.BoardPlacement.Left,true,2,3,4,afterBounce-Fall.OuterSeamResistance+18,34),
                ("rebound-right",0,Fall.BoardPlacement.Right,true,2,3,4,afterBounce-Fall.OuterSeamResistance+18,34),
                ("miss-inner",1.3,Fall.BoardPlacement.Right,false,1,1,3,22,24),
                ("miss-outer",-2.4,Fall.BoardPlacement.Left,false,2,3,3,24,34),
                ("miss-joint",.72,Fall.BoardPlacement.Right,true,1,1,3,afterBounce,24),
            };
            foreach(var route in routes)
            foreach(int rate in new[]{30,60,144})
            {
                double x=route.start;
                game.Place(x);
                var setup=route.setup;
                Hud.Action button=setup==Fall.BoardPlacement.Left?Hud.Action.BoardLeft:
                    setup==Fall.BoardPlacement.Right?Hud.Action.BoardRight:Hud.Action.BoardOff;
                if(rate==60)game.InputStep(Vector2.zero,boardKey:setup);
                else
                {
                    Canvas.ForceUpdateCanvases();
                    var spot=game.Controls.Centre(button);
                    Assert(game.Controls.Click(spot)==button,"board button position");
                    game.InputStep(spot,press:true);
                    game.InputStep(spot,up:true);
                }
                game.Step(0);
                Assert(sim.Board==setup&&sim.State==Fall.Phase.Aiming&&sim.AimX==x,"board input started flight");
                Assert(game.Scene.Board.ArmedVisible==(setup!=Fall.BoardPlacement.Off)&&
                    game.Scene.Board.PreviewVisible==route.bounce,"preflight board indicators");
                var p=game.lens.WorldToScreenPoint(new Vector3((float)x,7.05f,0));
                Assert(Math.Abs(game.Scene.PointerX(p)-x)<.01,"pointer projection");
                for(int rep=0;rep<20;rep++)
                {
                    Canvas.ForceUpdateCanvases();
                    Vector2 retry=game.Controls.Centre(Hud.Action.Retry);
                    double before=Time.realtimeSinceStartupAsDouble;
                    if(rep==0)
                    {
                        if(rate==60)game.InputStep(Vector2.zero,space:true);
                        else
                        {
                            game.InputStep(p,press:true);
                            game.InputStep(p,up:true);
                        }
                    }
                    else if(rep%2==0)game.InputStep(Vector2.zero,retry:true);
                    else game.InputStep(retry,press:true);
                    double ms=(Time.realtimeSinceStartupAsDouble-before)*1000;
                    Assert(sim.State==Fall.Phase.Falling&&sim.Count==0&&sim.OpenMask==0&&sim.Bottom==6&&
                        !sim.Bounced&&sim.Board==setup&&Math.Abs(sim.AimX-x)<.0001&&Math.Abs(sim.X-x)<.0001&&
                        game.Contacts==0&&game.Scene.Clean&&!game.Scene.Board.PreviewVisible,"unclean release");
                    if(rep>=3)
                    {
                        times.Add(ms);
                        yield return null;
                        frames.Add(1000*(Time.realtimeSinceStartupAsDouble-before));
                    }
                    game.InputStep(p,press:true,dx:1,space:true,retry:true,boardKey:
                        setup==Fall.BoardPlacement.Left?Fall.BoardPlacement.Right:Fall.BoardPlacement.Left);
                    int i=0;
                    while(sim.State==Fall.Phase.Falling&&i++<rate*10)
                    {
                        game.Step(1d/rate);
                        Assert(Math.Abs(sim.X)<=4.8,"shift exceeded bay");
                    }
                    double destination=route.bounce?Fall.BoardPreviewX(setup,x):x;
                    Assert(sim.State==Fall.Phase.Stopped&&sim.StopFloor==route.floor,"stop floor "+route.name);
                    Assert(Math.Abs(sim.X-destination)<.0001&&Math.Abs(sim.AimX-x)<.0001&&
                        sim.Bounced==route.bounce&&sim.Board==setup,"path or board changed "+route.name);
                    Assert(game.Contacts==route.contacts&&sim.Count==route.contacts,"contact count "+route.name);
                    Assert(sim.OpenMask==route.mask&&game.Scene.Holes==route.mask,"aperture "+route.name);
                    var final=sim.Events[route.contacts-1];
                    Assert(Math.Abs(final.Energy-route.energy)<1e-6&&final.Resistance==route.resistance,
                        "terminal energy "+route.name);
                    count++;
                }
                var last=sim.Events[sim.Count-1];
                Debug.Log($"DROPIT ROUTE route={route.name} start={sim.AimX:F3} end={sim.X:F3} hz={rate} runs=20 mask={sim.OpenMask} contacts={game.Contacts} terminal={last.Energy:F3}/{last.Resistance} stop={sim.Bottom}");
            }
            times.Sort();frames.Sort();
            int percentile=(int)Math.Ceiling(.95*times.Count)-1;
            double latency=times[percentile];
            Assert(latency<350,"warm retry response");
            Canvas.ForceUpdateCanvases();
            game.InputStep(game.Controls.Centre(Hud.Action.Aim),press:true);
            Assert(sim.State==Fall.Phase.Aiming && game.Scene.Clean,"aim button");
            bool shake=game.Scene.Shake, freeze=sim.HitPause;
            game.InputStep(game.Controls.Centre(Hud.Action.Shake),press:true);
            game.InputStep(game.Controls.Centre(Hud.Action.Freeze),press:true);
            Assert(shake!=game.Scene.Shake && freeze!=sim.HitPause,"accessibility toggles");
            game.InputStep(Vector2.zero,shake:true);
            game.InputStep(Vector2.zero,freeze:true);
            game.Place(-2.4);
            game.InputStep(Vector2.zero,boardKey:Fall.BoardPlacement.Off);
            game.InputStep(Vector2.zero,dx:1);
            Assert(sim.AimX>-2.4,"keyboard aim movement");
            game.Place(-2.4);
            game.InputStep(Vector2.zero,space:true);
            game.InputStep(Vector2.zero,retry:true,space:true,dx:1,boardKey:Fall.BoardPlacement.Right);
            Assert(sim.State==Fall.Phase.Falling&&Math.Abs(sim.X+2.4)<.001&&sim.Board==Fall.BoardPlacement.Off,"keyboard flight lock");
            game.Step(8);
            game.InputStep(Vector2.zero,space:true);
            Assert(sim.State==Fall.Phase.Aiming,"keyboard aim");
            Capturing=true;
            game.Place(0);
            yield return null;
            Capture(game,"01-aim");
            game.Launch(false);
            while(sim.Time<1.945)game.Step(1d/120);
            Capture(game,"02-fold");
            while(sim.Count<2||sim.Time<sim.Events[1].Time+.154)game.Step(1d/120);
            Capture(game,"03-break");
            while(sim.State==Fall.Phase.Falling)game.Step(1d/120);
            game.Step(.76);
            Capture(game,"04-stop");
            game.Place(2.4);
            game.Launch(false);
            while(sim.Count<2||sim.Time<sim.Events[1].Time+.18)game.Step(1d/120);
            Capture(game,"05-side");
            while(sim.State==Fall.Phase.Falling)game.Step(1d/120);
            game.Step(.78);
            Capture(game,"06-bottom");
            game.Place(0);
            Canvas.ForceUpdateCanvases();
            game.InputStep(game.Controls.Centre(Hud.Action.BoardRight),press:true);
            game.Step(0);
            Capture(game,"07-board-right-setup");
            game.InputStep(Vector2.zero,space:true);
            for(int i=0;i<1200&&(!sim.Bounced||sim.Velocity<.18);i++)game.Step(1d/120);
            Capture(game,"08-board-right-arc");
            for(int i=0;i<1200&&(sim.Count<3||!sim.Events[2].Open||sim.Time<sim.Events[2].Time+.14);i++)game.Step(1d/120);
            Capture(game,"09-board-right-joint");
            while(sim.State==Fall.Phase.Falling)game.Step(1d/120);
            game.Step(.76);
            Capture(game,"10-board-right-stop");
            game.Place(0);
            game.InputStep(Vector2.zero,boardKey:Fall.BoardPlacement.Left);
            game.Step(0);
            Capture(game,"11-board-left-setup");
            game.InputStep(Vector2.zero,space:true);
            for(int i=0;i<1200&&(!sim.Bounced||sim.Velocity<.18);i++)game.Step(1d/120);
            Capture(game,"12-board-left-arc");
            while(sim.State==Fall.Phase.Falling)game.Step(1d/120);
            game.Place(0);
            game.InputStep(Vector2.zero,boardKey:Fall.BoardPlacement.Off);
            for(int i=1;i<=2;i++)
            {
                if(i==1)game.InputStep(Vector2.zero,space:true);
                else game.InputStep(Vector2.zero,retry:true);
                while(sim.Count<2||sim.Time<sim.Events[1].Time+.154)game.Step(1d/120);
                Capture(game,"1"+(i+2)+"-same-drop-fracture-"+i);
                while(sim.State==Fall.Phase.Falling)game.Step(1d/120);
            }
            Debug.Log($"DROPIT PROOF PASS runs={count} warmed={times.Count} actionToReleaseP95={latency:F3}ms nextUpdateP95={frames[percentile]:F3}ms captures={directory}");
        }
        static int Finish(DropGame game,int rate)
        {
            var sim=game.Sim;
            int samples=0;
            while(sim.State==Fall.Phase.Falling&&samples++<rate*12)
            {
                game.Step(1d/rate);
                Assert(sim.Bottom>=-Fall.Spacing*Fall.LowestFloor&&Math.Abs(sim.X)<=4.8&&
                    double.IsFinite(sim.Velocity)&&sim.Velocity<=Fall.Limit,"trajectory left finite building bounds");
            }
            Assert(sim.State==Fall.Phase.Stopped,"trajectory did not stop");
            return samples;
        }
        static void Ready(DropGame game,TowerLayout layout)
        {
            Assert(game.Sim.Layout.Seed==layout.Seed&&game.Scene.HasExecutive&&game.Scene.Board==null,
                "wrong layout register or wrong art");
            Assert(Math.Abs(game.Scene.TableX-layout.DeskX)<1e-5&&
                Math.Abs(game.Scene.SeamX-layout.SeamX)<1e-5,"visible socket is not the physical socket");
            Assert(game.Scene.Clean&&game.Contacts==0&&game.Sim.Board==Fall.BoardPlacement.Off,
                "dirty new layout");
        }
        static IEnumerator VerifyLayouts(DropGame game)
        {
            var sim=game.Sim;
            Assert(!game.Controls.DeveloperBadge&&!game.DeveloperMass,"DEV visible in normal game");
            game.SeedForProof(0);
            Canvas.ForceUpdateCanvases();
            var hidden=new[]{Hud.Action.BoardOff,Hud.Action.BoardLeft,Hud.Action.BoardRight};
            foreach(var button in hidden)
            {
                Vector2 pixel=game.Controls.Centre(button);
                Assert(game.Controls.Click(pixel)<Hud.Action.BoardOff,"found a hidden board pointer action");
                game.InputStep(pixel,press:true);
                game.InputStep(pixel,up:true);
                Assert(sim.Board==Fall.BoardPlacement.Off&&sim.State==Fall.Phase.Aiming,"hidden click selected board or launched");
            }
            uint unchanged=sim.Layout.Seed;
            foreach(var board in new[]{Fall.BoardPlacement.Off,Fall.BoardPlacement.Left,Fall.BoardPlacement.Right})
            {
                game.InputStep(Vector2.zero,boardKey:board);
                Assert(!sim.PlaceBoard(board)&&sim.Board==Fall.BoardPlacement.Off&&sim.Layout.Seed==unchanged,
                    "hidden keys changed the board/layout");
            }
            game.SeedForProof(0);
            var prior=new Queue<int>();
            prior.Enqueue(sim.Layout.Signature);
            int lastSeam=sim.Layout.SeamSlot;
            for(int i=0;i<24;i++)
            {
                Canvas.ForceUpdateCanvases();
                Vector2 newButton=game.Controls.Centre(Hud.Action.NewLayout);
                Assert(game.Controls.Click(newButton)==Hud.Action.NewLayout,"New layout is not clickable");
                game.InputStep(newButton,press:true);
                game.InputStep(newButton,up:true);
                Ready(game,sim.Layout);
                Assert(sim.State==Fall.Phase.Aiming&&sim.AimX==0&&sim.Layout.SeamSlot!=lastSeam&&
                    !prior.Contains(sim.Layout.Signature),"New layout repeated a recent physical plan");
                lastSeam=sim.Layout.SeamSlot;
                prior.Enqueue(sim.Layout.Signature);
                if(prior.Count>3)prior.Dequeue();
            }
            var paths=new (uint seed,double x,bool weak)[]
            {
                (0,0,false),(0,-2.55,true),
                (4,0,false),(4,2.55,true),
                (7,0,true),(7,2.8,false),
                (13,1.30,true),(13,-2.6,false),
            };
            int runs=0;
            foreach(var p in paths)
            foreach(int rate in new[]{30,60,144})
            {
                Assert(game.SeedForProof(p.seed),"select deterministic proof seed");
                game.Place(p.x);
                var layout=sim.Layout;
                bool desk=layout.TouchesDesk(p.x);
                Assert(p.weak==layout.AtSeam(p.x),"fixture aim did not match seeded seam");
                var aim=game.lens.WorldToScreenPoint(new Vector3((float)p.x,7.05f,0));
                var originalTrace=new Fall.Impact[4];
                for(int rep=0;rep<20;rep++)
                {
                    if(rep==0)
                    {
                        if(rate==60)game.InputStep(Vector2.zero,space:true);
                        else
                        {
                            game.InputStep(aim,press:true);
                            game.InputStep(aim,up:true);
                        }
                    }
                    else if(rep%2==0)game.InputStep(Vector2.zero,retry:true);
                    else
                    {
                        Canvas.ForceUpdateCanvases();
                        game.InputStep(game.Controls.Centre(Hud.Action.Retry),press:true);
                    }
                    Assert(sim.State==Fall.Phase.Falling&&Math.Abs(sim.AimX-p.x)<.001,
                        "launch did not restore original aim");
                    Ready(game,layout);
                    game.InputStep(aim,press:true,dx:1,space:true,retry:true,boardKey:Fall.BoardPlacement.Left);
                    Assert(!game.NewLayout()&&!sim.SetLayout(TowerLayout.FromSeed(p.seed+1)),"changed layout in flight");
                    Finish(game,rate);
                    int open=p.weak?3:1, contacts=(desk?1:0)+(p.weak?3:2);
                    Assert(sim.StopFloor==(p.weak?2:1)&&sim.OpenMask==open&&game.Scene.Holes==open&&
                        sim.Count==contacts&&game.Contacts==contacts&&Math.Abs(sim.X-p.x)<.001&&sim.Layout.Seed==p.seed,
                        "wrong board-free seeded route");
                    var terminal=sim.Events[sim.Count-1];
                    double energy=(desk?22:24);
                    if(p.weak)energy+=Fall.G*Fall.Spacing-TowerLayout.WeakResistance;
                    Assert(Math.Abs(terminal.Energy-energy)<1e-6&&
                        terminal.Resistance==(p.weak?34:TowerLayout.RegularResistance),"wrong seeded terminal energy");
                    for(int i=0;i<sim.Count;i++)
                    {
                        var hit=sim.Events[i];
                        if(rep==0)originalTrace[i]=hit;
                        else
                        {
                            var saved=originalTrace[i];
                            Assert(hit.Floor==saved.Floor&&hit.X==saved.X&&hit.Open==saved.Open&&
                                hit.Time==saved.Time&&hit.Energy==saved.Energy&&hit.Resistance==saved.Resistance,
                                "retry changed physics");
                        }
                    }
                    runs++;
                }
                Debug.Log($"DROPIT ROUTE seed={p.seed} desk={layout.DeskX:F2} seam={layout.SeamX:F2} x={p.x:F2} hz={rate} runs=20 mask={sim.OpenMask} stop={sim.Bottom} terminal={sim.Events[sim.Count-1].Energy:F3}");
                yield return null;
            }

            Capturing=true;
            game.Record.ClearProof();
            game.SeedForProof(0);
            yield return null;
            Capture(game,"P01-penthouse-layout-a");
            Canvas.ForceUpdateCanvases();
            var reroll=game.Controls.Centre(Hud.Action.NewLayout);
            game.InputStep(reroll,press:true);
            game.InputStep(reroll,up:true);
            Assert(sim.Layout.SeamX!=TowerLayout.FromSeed(0).SeamX,"native second scene did not change");
            Debug.Log($"DROPIT LAYOUTS captureA=0 captureB={sim.Layout.Seed} seamB={sim.Layout.SeamX:F2} deskB={sim.Layout.DeskX:F2}");
            yield return null;
            Capture(game,"P02-penthouse-layout-b");

            game.SeedForProof(0);
            game.InputStep(Vector2.zero,space:true);
            Assert(!game.Record.MarkerVisible&&!game.Record.ToastVisible&&game.Record.BestMetres==0,
                "first fall should have no record hint");
            Finish(game,60);
            Assert(game.Record.BestMetres==12&&!game.Record.Breaking&&!game.Record.ToastVisible,"first record commit");
            game.Place(sim.Layout.SeamX);
            game.InputStep(Vector2.zero,space:true);
            for(int i=0;i<800&&sim.Bottom>-4;i++)game.Step(1d/120);
            Assert(sim.State==Fall.Phase.Falling&&game.Record.PreviousMetres==12&&game.Record.MarkerVisible&&
                !game.Record.ToastVisible,"record mark before passing old depth");
            Capture(game,"P03-personal-best-mark");
            for(int i=0;i<800&&sim.Bottom>-7;i++)game.Step(1d/120);
            Assert(sim.State==Fall.Phase.Falling&&game.Record.Breaking&&!game.Record.MarkerVisible&&
                game.Record.ToastVisible&&game.Record.BestMetres==12,"record crossover must not commit yet");
            Capture(game,"P04-personal-best-ahead");
            Finish(game,60);
            Assert(game.Record.BestMetres==18,"landed record not committed");
            game.Step(.76);
            Capture(game,"P05-ordinary-office-bottom");
            uint retrySeed=sim.Layout.Seed;
            game.InputStep(Vector2.zero,retry:true);
            Ready(game,TowerLayout.FromSeed(retrySeed));
            Assert(Math.Abs(sim.AimX-TowerLayout.FromSeed(retrySeed).SeamX)<1e-6,
                "same-layout retry lost its aim");
            Finish(game,60);
            game.Step(.76);
            Capture(game,"P06-same-layout-retry");
            Debug.Log($"DROPIT PROOF PASS mode=procedural runs={runs} distinctRoutes={paths.Length} newLayoutClicks=24 record=12-to-18");
        }
        static IEnumerator VerifyDeveloper(DropGame game)
        {
            var sim=game.Sim;
            Assert(game.DeveloperMass&&sim.DeveloperMass&&game.Controls.DeveloperBadge&&game.Scene.Board==null,
                "DEV flag missing or mixed with board fixture");
            int runs=0;
            foreach(int rate in new[]{30,60,144})
            foreach(var setting in new[]{(seed:0u,x:0d),(seed:7u,x:2.8d),(seed:13u,x:-2.6d)})
            {
                game.SeedForProof(setting.seed);
                game.Place(setting.x);
                Assert(!sim.Layout.AtSeam(setting.x),"test must use the strongest route");
                for(int rep=0;rep<20;rep++)
                {
                    if(rep==0)game.InputStep(Vector2.zero,space:true);
                    else if(rep%2==0)game.InputStep(Vector2.zero,retry:true);
                    else
                    {
                        Canvas.ForceUpdateCanvases();
                        game.InputStep(game.Controls.Centre(Hud.Action.Retry),press:true);
                    }
                    Ready(game,sim.Layout);
                    Finish(game,rate);
                    var last=sim.Events[sim.Count-1];
                    var strong=sim.Events[sim.Count-2];
                    Assert(sim.OpenMask==3&&game.Scene.Holes==3&&sim.StopFloor==Fall.LowestFloor&&
                        sim.Bottom==-Fall.Spacing*Fall.LowestFloor&&sim.Count<=4&&!last.Open&&!last.Bypassed&&
                        last.Resistance==34&&last.Energy<=32&&strong.Bypassed&&strong.Resistance==26&&
                        sim.Board==Fall.BoardPlacement.Off&&game.Record.BestMetres==0&&
                        !game.Record.ToastVisible&&!game.Record.MarkerVisible,"DEV leaked beyond authored scope or record");
                    for(int i=0;i<sim.Count-1;i++)
                        Assert(sim.Events[i].Bypassed&&sim.Events[i].Energy==sim.Events[i].Left,
                            "DEV used a non-finite multiplier or lost mass");
                    runs++;
                }
                Debug.Log($"DROPIT ROUTE dev seed={setting.seed} x={setting.x:F1} hz={rate} runs=20 strong=26 stop={sim.Bottom} record=off");
                yield return null;
            }
            Capturing=true;
            game.SeedForProof(0);
            game.InputStep(Vector2.zero,space:true);
            Finish(game,60);
            game.Step(.76);
            Capture(game,"D01-dev-bottom");
            Debug.Log($"DROPIT PROOF PASS mode=developer runs={runs} capped=8 stop=-12 record=off");
        }
        static void ReadyStack(DropGame game,TowerStack plan)
        {
            Assert(ReferenceEquals(game.Sim.Stack,plan)&&game.Scene.RoomCount==plan.FloorCount&&
                game.Scene.Board==null&&game.Sim.Board==Fall.BoardPlacement.Off&&
                game.Scene.Clean&&game.Contacts==0&&game.Sim.OpenedCount==0,"dirty or wrong authored stack");
            for(int i=0;i<plan.FloorCount;i++)
            {
                var m=plan[i];
                Assert(game.Scene.WeakMask(i)==m.WeakMask,"visible cut doesn't match physical seam");
                Assert((m.Supported&&Math.Abs(game.Scene.SupportX(i)-m.SupportX)<.001)||
                    (!m.Supported&&float.IsNaN(game.Scene.SupportX(i))),"reinforcement occupies wrong slot");
                Assert(game.Scene.HasFixture(i)==(m.Fixture!=FloorFixture.None)&&
                    (m.Fixture==FloorFixture.None||Math.Abs(game.Scene.FixtureX(i)-m.FixtureX)<.001),
                    "fixture not on physical socket");
            }
        }
        static void RunStack(DropGame game,int rate)
        {
            var f=game.Sim;
            int samples=0;
            while(f.State==Fall.Phase.Falling&&samples++<rate*(5+f.Stack.FloorCount*4))
            {
                game.Step(1d/rate);
                Assert(f.Bottom>=-Fall.Spacing*f.LowestAuthoredFloor&&double.IsFinite(f.Velocity)&&
                    f.Velocity>=0&&f.Velocity<=Fall.Limit,"stack exceeded bounds or speed");
            }
            Assert(f.State==Fall.Phase.Stopped,"stack did not stop");
        }
        static IEnumerator VerifyStack(DropGame game)
        {
            var f=game.Sim;
            Assert(TowerStack.HasHotel(game.Availability),"expected real hotel room and dining assets");
            Assert(game.Controls.DeveloperBadge==game.DeveloperMass&&game.Scene.Board==null,"wrong stack mode");
            if(game.DeveloperMass)Assert(!f.Pickup.Enabled&&f.Charge==Fall.ChargePhase.Off&&
                game.Scene.MassView==null&&!game.Controls.ChargeVisible,"DEV is not a pickup mode");
            var seeds=new[]{0u,1u,12u,13u};
            int total=0;
            foreach(uint seed in seeds)
            {
                Assert(game.SeedForProof(seed),"cannot set seed");
                var plan=f.Stack;
                Assert(plan.Recipe==((seed&1)==0?TowerRecipe.OfficeLed:TowerRecipe.HotelLed),"wrong coherent recipe");
                var xs=new List<double> {-3,0,3};
                if(!xs.Contains(plan.CertifiedX))xs.Add(plan.CertifiedX);
                double middle=0;
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                {
                    double x=TowerStack.LaneX(lane);int stop=plan.PredictStopFloor(x);
                    if(stop>plan.PredictStopFloor(middle)&&stop<plan.LowestAuthoredFloor)middle=x;
                }
                if(!xs.Contains(middle))xs.Add(middle);
                foreach(var x in xs)
                foreach(int rate in new[]{30,60,144})
                {
                    game.Place(x);
                    var aim=game.lens.WorldToScreenPoint(new Vector3((float)x,7.05f,0));
                    var reference=new Fall.Impact[plan.FloorCount*2];
                    var seen=new HashSet<int>();
                    int expected=game.DeveloperMass?plan.LowestAuthoredFloor:plan.PredictStopFloor(x);
                    for(int rep=0;rep<20;rep++)
                    {
                        if(rep==0)
                        {
                            if(game.DeveloperMass||rate==60)game.InputStep(Vector2.zero,space:true);
                            else
                            {
                                game.InputStep(aim,press:true);
                                game.InputStep(aim,up:true);
                            }
                        }
                        else if(rep%2==0)game.InputStep(Vector2.zero,retry:true);
                        else
                        {
                            // Wait for the real screen-space Canvas to settle after
                            // the synthetic many-metres-in-one-frame camera sweep.
                            yield return null;
                            Canvas.ForceUpdateCanvases();
                            var retryButton=game.Controls.Centre(Hud.Action.Retry);
                            var resolved=game.Controls.Click(retryButton);
                            Assert(resolved==Hud.Action.Retry,
                                $"retry hit test actual={resolved} pixel={retryButton} mode={game.DeveloperMass} seed={seed} rep={rep}");
                            game.InputStep(retryButton,press:true);
                        }
                        ReadyStack(game,plan);

                        string where=$"dev={game.DeveloperMass} seed={seed} rate={rate} rep={rep} aim={x}";
                        Assert(f.State==Fall.Phase.Falling,"did not launch "+where+" phase="+f.State);
                        Assert(Math.Abs(f.AimX-x)<.001,"lost aim "+where+" actual="+f.AimX);
                        Assert(!game.NewLayout()&&!f.SetStack(plan),"layout not locked "+where);
                        RunStack(game,rate);
                        Assert(f.StopFloor==expected&&f.Bottom==-Fall.Spacing*expected&&
                            f.OpenedCount==expected&&game.Scene.OpenedCount==expected&&Math.Abs(f.X-x)<.001,"wrong stack trajectory");
                        int warmup=0;
                        seen.Clear();
                        for(int k=0;k<f.Count;k++)
                        {
                            var hit=f.Events[k];
                            if(!hit.IsFixture)
                            {
                                Assert(seen.Add(hit.Storey)&&f.IsOpen(hit.Storey)==game.Scene.IsOpen(hit.Storey),
                                    "duplicated/visually wrong slab");
                                if(hit.Storey<2)
                                {
                                    Assert(hit.Open&&hit.Bypassed==game.DeveloperMass,"warm-up slab stopped the washer");
                                    warmup++;
                                }
                            }
                            if(game.DeveloperMass)
                                Assert(k==f.Count-1?!hit.Bypassed:hit.Bypassed&&hit.Left==hit.Energy,
                                    "DEV must cross the actual strong contacts without spending energy");
                            if(rep==0)reference[k]=hit;
                            else
                            {
                                var prior=reference[k];
                                Assert(hit.Time==prior.Time&&hit.Storey==prior.Storey&&hit.X==prior.X&&
                                    hit.Resistance==prior.Resistance&&hit.Energy==prior.Energy&&hit.Open==prior.Open,
                                    "Retry changed actual events");
                            }
                        }
                        Assert(warmup==2&&game.Contacts==f.Count&&!f.Events[f.Count-1].Open,"missing terminal contact");
                        if(game.DeveloperMass)
                            Assert(game.Record.BestMetres==0&&!game.Record.MarkerVisible&&!game.Record.ToastVisible,
                                "DEV used the real record");
                        total++;
                    }
                    Debug.Log($"DROPIT ROUTE stack={plan.Recipe} seed={seed} x={x:F2} hz={rate} runs=20 floors={plan.FloorCount} stop={expected} warmup=2");
                    yield return null;
                }
            }

            Capturing=true;
            game.SeedForProof(0);
            Capture(game,game.DeveloperMass?"D01-dev-preview":"T01-office-preview");
            game.SeedForProof(1);
            Capture(game,game.DeveloperMass?"D02-hotel-preview":"T02-hotel-preview");
            var hotel=f.Stack;
            game.Place(hotel.CertifiedX);
            game.InputStep(Vector2.zero,space:true);
            int dining=0;
            for(int i=0;i<hotel.FloorCount;i++)if(hotel[i].Role==FloorRole.Dining)dining=i;
            for(int i=0;i<2000&&f.Bottom>-Fall.Spacing*dining+1.9;i++)game.Step(1d/120);
            Capture(game,game.DeveloperMass?"D03-dev-dining":"T03-bistro-drop");
            RunStack(game,60);
            game.Step(.76);
            Capture(game,game.DeveloperMass?"D04-dev-bottom":"T04-hotel-bottom");

            if(!game.DeveloperMass)
            {
                game.Record.ClearProof();
                game.SeedForProof(0);
                var office=f.Stack;
                double risk=0;
                for(int i=0;i<TowerStack.Lanes;i++)
                    if(office.PredictStopFloor(TowerStack.LaneX(i))<office.PredictStopFloor(risk))risk=TowerStack.LaneX(i);
                game.Place(risk);game.InputStep(Vector2.zero,space:true);
                RunStack(game,60);
                double previous=Fall.Start-f.Bottom;
                Assert(previous<Fall.Start+Fall.Spacing*office.LowestAuthoredFloor&&game.Record.BestMetres==previous,
                    "earlier stop did not establish its record");
                game.Place(office.CertifiedX);game.InputStep(Vector2.zero,space:true);
                for(int i=0;i<2000&&Fall.Start-f.Bottom<previous-1.6;i++)game.Step(1d/120);
                Assert(game.Record.MarkerVisible&&!game.Record.ToastVisible,"missing deeper approach record");
                Capture(game,"T05-record-mark");
                for(int i=0;i<2000&&Fall.Start-f.Bottom<previous+1.6;i++)game.Step(1d/120);
                Assert(game.Record.Breaking&&!game.Record.MarkerVisible&&game.Record.ToastVisible&&game.Record.BestMetres==previous,
                    "pending record committed or ryska missing");
                Capture(game,"T06-record-ahead");
                RunStack(game,60);
                Assert(game.Record.BestMetres==Fall.Start+Fall.Spacing*office.LowestAuthoredFloor,"finish record missing");
                game.Step(.76);
                Capture(game,"T07-office-terminal");
                game.InputStep(Vector2.zero,retry:true);
                ReadyStack(game,office);
                RunStack(game,60);game.Step(.76);
                Capture(game,"T08-same-layout-retry");

                var recent=new Queue<ulong>();
                recent.Enqueue(f.Stack.RouteKey);
                var leftSockets=new HashSet<float>();var rightSockets=new HashSet<float>();
                var distinctMeshes=new HashSet<(int a,int b)>();
                var gaps=new HashSet<ulong>();
                for(int i=0;i<16;i++)
                {
                    Canvas.ForceUpdateCanvases();
                    var pixel=game.Controls.Centre(Hud.Action.NewLayout);
                    Assert(game.Controls.Click(pixel)==Hud.Action.NewLayout,"New layout hidden");
                    game.InputStep(pixel,press:true);game.InputStep(pixel,up:true);
                    ReadyStack(game,f.Stack);
                    Assert(f.State==Fall.Phase.Aiming&&!recent.Contains(f.Stack.RouteKey),"recent gameplay route repeated");
                    recent.Enqueue(f.Stack.RouteKey);
                    if(recent.Count>4)recent.Dequeue();
                    gaps.Add(f.Stack.Fingerprint);
                    var fit=game.Scene.DressingOffsets(0);
                    leftSockets.Add(fit.x);rightSockets.Add(fit.y);
                    distinctMeshes.Add(game.Scene.DressingMeshes(0));
                    yield return null; // destroys the old stack before the next layout
                }
                Assert(leftSockets.Count>=2&&rightSockets.Count>=2&&gaps.Count>=5,
                    "two independently authored decor sockets did not vary");
                Capture(game,"T09-new-arrangement");
                Debug.Log($"DROPIT STACK catalog={game.Availability} socketA={leftSockets.Count} socketB={rightSockets.Count} meshPairs={distinctMeshes.Count} newClicks=16 auditedPatterns={gaps.Count}");
            }
            Debug.Log($"DROPIT PROOF PASS mode={(game.DeveloperMass?"stack-dev":"authored-stack")} runs={total}");
        }
        static void StepToOwnedCharge(DropGame game,int armAt,int rate)
        {
            var f=game.Sim;
            int guard=0;
            while(f.State==Fall.Phase.Falling&&(f.Charge!=Fall.ChargePhase.Ready||f.OpenedCount<armAt)&&guard++<3000)
                game.Step(1d/rate);
            Assert(f.State==Fall.Phase.Falling&&f.Charge==Fall.ChargePhase.Ready&&f.OpenedCount>=armAt&&
                f.Bottom<=MassPickup.BottomPlane,"did not physically reach the indicated pickup in time");
        }
        static void AssertSameChargePrefix(Fall.Impact[] prior,Fall f,int through)
        {
            for(int i=0;i<through;i++)
            {
                var a=prior[i];var b=f.Events[i];
                Assert(a.Time==b.Time&&a.Speed==b.Speed&&a.Energy==b.Energy&&a.Resistance==b.Resistance&&
                    a.Storey==b.Storey&&a.IsFixture==b.IsFixture&&a.Open==b.Open&&a.X==b.X,
                    "charge changed a previous contact");
            }
        }
        static Fall.Impact[] StackTrace(Fall f)
        {
            var list=new Fall.Impact[f.Count];
            Array.Copy(f.Events,list,f.Count);
            return list;
        }
        static int BoostedIndex(Fall f)
        {
            int index=-1;
            for(int i=0;i<f.Count;i++)if(f.Events[i].Boosted)
            {
                var hit=f.Events[i];
                Assert(index<0&&!hit.IsFixture&&hit.Storey>=MassPickup.WarmupSlabs&&hit.Storey<f.LowestAuthoredFloor&&
                    hit.Resistance==MassPickup.EffectiveResistance(hit.NominalResistance),"invalid/double boosted contact");
                index=i;
            }
            return index;
        }
        static IEnumerator VerifyCharge(DropGame game)
        {
            var f=game.Sim;
            Capturing=true;
            Assert(game.PickupProof&&f.Pickup.Enabled&&f.Charge==Fall.ChargePhase.Ahead&&game.Scene.MassView.AvailableVisible&&
                game.Controls.PreviewVisible&&!game.DeveloperMass,"default teaching seed has no usable weight");
            Capture(game,"C01-pickup-plan");
            int paired=0, missRuns=0, keyboard=0, click=0;
            foreach(uint seed in new[]{0u,1u})
            foreach(int rate in new[]{30,60,144})
            {
                Assert(game.SeedForProof(seed),"cannot load pickup witness");
                var layout=f.Stack;
                var p=f.Pickup;
                Assert(p.Enabled&&p.UsefulSlab>=2,"fixed witness missing a robust pickup");
                game.Place(p.X);
                Assert(game.Scene.MassView.AvailableVisible&&Math.Abs(game.Scene.MassView.Position.x-p.X)<.001,
                    "indicated pickup out of physical position");
                if(seed==0&&rate==60)
                {
                    yield return null;
                    Capture(game,"C02-aligned-pickup");
                }

                game.InputStep(Vector2.zero,charge:true);
                Assert(f.State==Fall.Phase.Aiming&&f.Charge==Fall.ChargePhase.Ahead,"E armed or launched before drop");
                game.InputStep(Vector2.zero,space:true);
                game.InputStep(Vector2.zero,charge:true);
                Assert(f.Charge==Fall.ChargePhase.Ahead,"E buffered from warmup");
                RunStack(game,rate);
                var noCharge=StackTrace(f);
                int normal=f.StopFloor;
                Assert(f.Charge==Fall.ChargePhase.Ready&&BoostedIndex(f)<0&&normal==layout.PredictStopFloor(p.X),
                    "simply collecting altered the baseline");
                if(seed==0&&rate==60){game.Step(.74);Capture(game,"C03-weight-unused-stop");}
                // Retry from the exact start with the pickup reset.
                game.InputStep(Vector2.zero,retry:true);
                ReadyStack(game,layout);
                Assert(f.Pickup.X==p.X&&f.Charge==Fall.ChargePhase.Ahead&&
                    f.AimX==p.X&&game.Scene.MassView.AvailableVisible,"Retry retained charge or layout changed");
                StepToOwnedCharge(game,p.UsefulSlab,rate);
                Assert(game.Controls.ChargeVisible&&!game.Scene.MassView.AvailableVisible,"ready HUD/pickup mismatch");
                if(seed==0&&rate==60)
                    Capture(game,"C04-weight-ready");
                if(rate==60)
                {
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    var pixel=game.Controls.Centre(Hud.Action.Charge);
                    Assert(game.Controls.Click(pixel)==Hud.Action.Charge,"clickable charge control not where drawn");
                    game.InputStep(pixel,press:true,dx:-1);
                    game.InputStep(pixel,up:true);
                    click++;
                }
                else
                {
                    game.InputStep(Vector2.zero,dx:1,charge:true);
                    keyboard++;
                }
                Assert(f.Charge==Fall.ChargePhase.Armed&&f.AimX==p.X&&f.X==p.X,"manual arm failed or steered");
                game.InputStep(Vector2.zero,charge:true);
                if(seed==0&&rate==60)
                {
                    game.Step(0); // Refresh the actual HUD without moving the washer.
                    Canvas.ForceUpdateCanvases();
                    Assert(game.Controls.ChargeVisible&&
                        game.Controls.Click(game.Controls.Centre(Hud.Action.Charge))==Hud.Action.None,
                        "the armed button still accepts activation");
                    Capture(game,"C05-weight-armed");
                }
                int guard=0;
                while(f.State==Fall.Phase.Falling&&f.Charge==Fall.ChargePhase.Armed&&guard++<3000)game.Step(1d/120);
                Assert(f.Charge==Fall.ChargePhase.Spent,"the next slab did not spend the charge");
                if(seed==0&&rate==60)
                {
                    for(int i=0;i<13&&f.State==Fall.Phase.Falling;i++)game.Step(1d/120);
                    Capture(game,"C06-one-boosted-break");
                }
                game.InputStep(Vector2.zero,charge:true);
                RunStack(game,rate);
                int applied=BoostedIndex(f);
                Assert(applied>=0&&f.StopFloor>normal&&
                    f.Events[applied].Storey==p.UsefulSlab&&p.UsefulSlab<layout.LowestAuthoredFloor,
                    "same seeded replay did not gain depth from the charge");
                AssertSameChargePrefix(noCharge,f,applied);
                var h=f.Events[applied];
                Debug.Log($"DROPIT ROUTE charge seed={seed} x={p.X:F2} hz={rate} spent={h.Storey} raw={h.NominalResistance:F2} effective={h.Resistance:F4} energy={h.Energy:F2} stop={normal}->{f.StopFloor}");
                paired++;
                if(seed==0&&rate==60){game.Step(.74);Capture(game,"C07-weight-used-stop");}

                var miss=p.X>0?-3d:3d;
                game.Place(miss);
                game.InputStep(Vector2.zero,space:true);
                for(int j=0;j<800&&f.State==Fall.Phase.Falling;j++)
                {
                    game.InputStep(Vector2.zero,charge:true);
                    game.Step(1d/rate);
                }
                Assert(f.State==Fall.Phase.Stopped&&f.Charge==Fall.ChargePhase.Missed&&BoostedIndex(f)<0&&
                    f.StopFloor==layout.PredictStopFloor(miss),"missed pickup accepted input or changed path");
                missRuns++;
            }

            // QA-only controlled position lets both surfaces be tested without
            // weakening the production filter that avoids useless placements.
            int controls=0;
            foreach(bool support in new[]{false,true})
            {
                game.SeedForProof(0);
                var layout=f.Stack;
                double x=support?layout[2].SupportX:layout.CertifiedX;
                game.Place(x);
                Assert(f.ForcePickupForProof(x),"failed to place an isolated QA weight");
                game.Step(0);
                game.InputStep(Vector2.zero,space:true);
                StepToOwnedCharge(game,2,60);
                game.InputStep(Vector2.zero,charge:true);
                RunStack(game,60);
                int used=BoostedIndex(f);
                Assert(used>=0&&f.Events[used].Storey==2&&f.Charge==Fall.ChargePhase.Spent,
                    "weight not spent on weak/reinforced surface");
                if(support)
                {
                    Assert(layout[2].AtSupport(x)&&!layout[2].AtSeam(x)&&f.StopFloor==2&&
                        !f.Events[used].Open&&f.Events[used].Resistance>32,"reinforced bearing wrongly broke");
                    game.Step(.2);Capture(game,"C08-weight-spent-on-bearing");
                }
                else
                    Assert(layout[2].AtSeam(x)&&f.Events[used].Open,"weak seam should still spend the weight");
                controls++;
            }
            game.SeedForProof(0);
            game.Place(f.Stack.CertifiedX);
            Assert(f.ForcePickupForProof(f.AimX),"terminal exclusion fixture");
            game.InputStep(Vector2.zero,space:true);
            StepToOwnedCharge(game,f.LowestAuthoredFloor,60);
            Assert(!f.CanArm,"terminal accepted activation");
            game.InputStep(Vector2.zero,charge:true);
            RunStack(game,60);
            Assert(f.StopFloor==f.LowestAuthoredFloor&&BoostedIndex(f)<0&&f.Charge==Fall.ChargePhase.Ready,
                "terminal used or broke from the charge");
            Debug.Log($"DROPIT PROOF PASS mode=mass-charge paired={paired} misses={missRuns} keyboard={keyboard} click={click} surfaceControls={controls} terminal=protected");
        }
        static void Capture(DropGame game,string name,int w=1440,int h=900,Action setup=null)
        {
            var camera=game.lens;
            var prior=camera.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                setup?.Invoke();
                Canvas.ForceUpdateCanvases();
                game.Record.Show(game.Sim,0);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),tex.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=prior;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(tex);
            }
        }
    }
}

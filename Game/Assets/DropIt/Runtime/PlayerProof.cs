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
    internal static class PlayerProof
    {
        public static bool Capturing {get; private set;}
        static string directory;
        static void Assert(bool condition,string error)
        {
            if(!condition)throw new InvalidOperationException("Drop verification: "+error);
        }
        public static IEnumerator Run(DropGame game)
        {
            var routine=Verify(game);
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
        static IEnumerator Verify(DropGame game)
        {
            var args=Environment.GetCommandLineArgs();
            int idx=Array.IndexOf(args,"-dropProofOut");
            directory=idx>=0?args[idx+1]:Path.Combine(Application.temporaryCachePath,"DropItProof");
            Directory.CreateDirectory(directory);
            for(int i=0;i<5;i++)yield return null;
            var sim=game.Sim;
            var times=new List<double>();
            var frames=new List<double>();
            int count=0;
            Debug.Log($"DROPIT PLAYER {Application.unityVersion} GPU={SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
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
        static void Capture(DropGame game,string name)
        {
            const int w=1440,h=900;
            var camera=game.lens;
            var prior=camera.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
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

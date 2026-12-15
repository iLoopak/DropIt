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
            foreach(double x in new[]{0,2.4,-2.4})
            foreach(int rate in new[]{30,60,144})
            {
                bool centre=x==0;
                game.Place(x);
                var p=game.lens.WorldToScreenPoint(new Vector3((float)x,7.05f,0));
                Assert(Math.Abs(game.Scene.PointerX(p)-x)<.01,"pointer projection");
                for(int rep=0;rep<20;rep++)
                {
                    Canvas.ForceUpdateCanvases();
                    Vector2 retry=game.Controls.Centre(Hud.Action.Retry);
                    double before=Time.realtimeSinceStartupAsDouble;
                    if(rep==0)
                    {
                        game.InputStep(p,press:true);
                        game.InputStep(p,up:true);
                    }
                    else if(rep%2==0)game.InputStep(Vector2.zero,retry:true);
                    else game.InputStep(retry,press:true);
                    double ms=(Time.realtimeSinceStartupAsDouble-before)*1000;
                    Assert(sim.State==Fall.Phase.Falling&&sim.Count==0&&sim.OpenMask==0&&sim.Bottom==6&&
                        game.Contacts==0&&game.Scene.Clean,"unclean release");
                    if(rep>=3)
                    {
                        times.Add(ms);
                        yield return null;
                        frames.Add(1000*(Time.realtimeSinceStartupAsDouble-before));
                    }
                    int i=0;
                    while(sim.State==Fall.Phase.Falling&&i++<rate*10)game.Step(1d/rate);
                    Assert(sim.State==Fall.Phase.Stopped&&sim.StopFloor==(centre?1:2),"stop floor");
                    Assert(Math.Abs(sim.X-x)<.0001,"steering");
                    Assert(game.Contacts==3&&sim.Count==3,"contact count");
                    Assert(sim.OpenMask==(centre?1:3)&&game.Scene.Holes==sim.OpenMask,"aperture");
                    Assert(Math.Abs(sim.Events[2].Energy-(centre?22:24))<1e-6&&sim.Events[2].Resistance==(centre?24:34),"terminal energy");
                    count++;
                }
                Debug.Log($"DROPIT ROUTE x={x} hz={rate} runs=20 mask={sim.OpenMask} contacts={game.Contacts} terminal={sim.Events[2].Energy:F3}/{sim.Events[2].Resistance} stop={sim.Bottom}");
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
            game.InputStep(Vector2.zero,space:true);
            game.InputStep(Vector2.zero,retry:true,space:true,dx:1);
            Assert(sim.State==Fall.Phase.Falling&&Math.Abs(sim.X+2.4)<.001,"keyboard flight lock");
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

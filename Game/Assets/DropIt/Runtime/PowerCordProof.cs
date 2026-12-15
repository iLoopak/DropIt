using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyPowerCord(DropGame game,int width,int height)
        {
            var f=game.Sim;
            Assert(game.SeedForProof(41),"cord proof could not recreate a verified layout");
            var tower=f.Stack;
            game.Place(tower.CertifiedX);
            var view=game.Scene.Cord;
            var socket=view.Socket;
            var plugged=view.Plug;
            float initial=view.Length;
            yield return null;
            Assert(view.Visible&&view.Seated&&view.AllClear&&initial>1.8f&&initial<=PowerCordShape.MaxLength,
                "neutral state lacks the real finite plugged cable");
            Capture(game,"C01-plug-in-the-launcher",width,height);
            game.InputStep(Vector2.zero,space:true);
            Assert(f.State==Fall.Phase.Falling&&f.Time==0&&view.Seated&&
                (view.Plug-plugged).sqrMagnitude<.000001f,"launch jumps to a disconnected or unrelated pose before the release");
            int safe=0,limit=0,hidden=0;
            bool detached=false,fall=false;
            while(f.State==Fall.Phase.Falling&&limit++<4000)
            {
                game.Step(1d/60);
                Assert(view.AllClear&&view.Length<=PowerCordShape.MaxLength+1e-4f&&
                    (view.Socket-socket).sqrMagnitude<.000001f,"cord got through an opaque slab or dragged the wall outlet along");
                if(view.Visible)safe++;else hidden++;
                if(!detached&&f.Time>=.17)
                {
                    Assert(view.Visible&&!view.Seated&&(view.Plug-plugged).magnitude>.20f,
                        "plug didn't visibly pull clear on release");
                    Capture(game,"C02-pins-clear-of-outlet",width,height);
                    detached=true;
                }
                if(!fall&&f.OpenedCount>=2&&f.Velocity>4)
                {
                    Assert(!view.Seated,"cable stayed mechanically tethered below roof");
                    Capture(game,"C03-finite-follow-through",width,height);
                    fall=true;
                }
            }
            Assert(f.State==Fall.Phase.Stopped&&f.Depth==144&&game.Contacts==f.Count&&safe>250&&
                (float)hidden/limit<.035f&&detached&&fall,"cord or unchanged physical drop did not reach the authored catch");
            game.Step(.95);
            Assert(view.Visible&&!view.Seated&&view.AllClear&&view.Plug.y<view.Port.y+.35f,"dropped cord did not settle into a pocket");
            Capture(game,"C04-loose-at-the-catch",width,height);
            game.InputStep(Vector2.zero,retry:true);
            Assert(f.Time==0&&f.Depth==0&&f.AimX==tower.CertifiedX&&view.Seated&&view.Visible&&
                (view.Plug-plugged).sqrMagnitude<.000001f&&Mathf.Abs(view.Length-initial)<1e-4f,
                "retry inherited the old cable route or lost the electrical-looking seat");
            game.Step(50);
            Assert(f.State==Fall.Phase.Stopped&&game.NewLayout()&&view.Seated&&view.AllClear&&f.Depth==0,
                "new layout kept an unplugged tail");
            Debug.Log($"DROPIT POWER CORD PASS samples={safe} withheld={hidden} paired=144m seated=yes detached=yes retry=yes layout=yes bounds={PowerCordShape.MaxLength:0.00}");
        }
    }
}

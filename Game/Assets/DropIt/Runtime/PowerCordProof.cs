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
            Assert(view.Visible&&view.Seated&&view.Attached&&view.AllClear&&initial>1.3f&&initial<2.6f,
                "neutral state lacks the real short plugged cable");
            Capture(game,"C01-roof-plug-and-sleeve",width,height);
            game.InputStep(Vector2.zero,space:true);
            Assert(f.State==Fall.Phase.Falling&&f.Time==0&&view.Seated&&view.Attached&&
                (view.Plug-plugged).sqrMagnitude<.000001f,"launch changed the connector or pulled the plug from the roof");
            int safe=0,limit=0,blocked=0,peakRings=0,maxPasses=0;
            bool roofPath=false,mid=false;
            float paid=view.Payout;
            while(f.State==Fall.Phase.Falling&&limit++<4000)
            {
                game.Step(1d/60);
                Assert(view.AllClear&&view.Seated&&(view.Socket-socket).sqrMagnitude<.000001f&&
                    (view.Plug-plugged).sqrMagnitude<.000001f&&view.Payout>=paid-1e-5f,
                    "cord crossed a solid slab, moved its roof plug or reeled itself back during a fall");
                paid=view.Payout;
                peakRings=Mathf.Max(peakRings,view.Rings);
                maxPasses=Mathf.Max(maxPasses,view.OpenPasses);
                if(view.Visible&&view.Attached)safe++;else blocked++;
                if(!roofPath&&f.Depth>=5.2)
                {
                    Assert(view.Attached&&view.Length>initial+4,"the roof paid out no visibly longer cord");
                    Capture(game,"C02-cable-pays-out-from-roof",width,height);
                    roofPath=true;
                }
                if(!mid&&f.Depth>31)
                {
                    Assert(view.Attached&&view.OpenPasses>=4&&view.Length>31,
                        "below roof the cord stopped being fed through prior holes");
                    Capture(game,"C03-through-opened-floors",width,height);
                    mid=true;
                }
            }
            Assert(f.State==Fall.Phase.Stopped&&f.Depth==144&&game.Contacts==f.Count&&safe>250&&
                (float)blocked/limit<.035f&&roofPath&&mid&&maxPasses>=23&&peakRings<64,
                $"cord or unchanged physical drop missed catch: blocked={blocked} frames={limit} passes={maxPasses} rings={peakRings}");
            game.Step(.95);
            Assert(view.Visible&&view.Seated&&view.Attached&&view.AllClear&&view.Length>141,
                "landed washer is not still connected and routed from launch ceiling");
            Capture(game,"C04-still-connected-at-catch",width,height);
            game.InputStep(Vector2.zero,retry:true);
            Assert(f.Time==0&&f.Depth==0&&f.AimX==tower.CertifiedX&&view.Seated&&view.Attached&&view.Visible&&
                (view.Plug-plugged).sqrMagnitude<.000001f&&Mathf.Abs(view.Length-initial)<1e-4f&&view.Payout<2.6f,
                "retry failed to return the pay-out guide and cord to their short start pose");
            game.Step(50);
            Assert(f.State==Fall.Phase.Stopped&&game.NewLayout()&&view.Seated&&view.AllClear&&view.Attached&&f.Depth==0,
                "new layout inherited a previous fall's cable");
            Debug.Log($"DROPIT POWER CORD PASS connected={safe} blocked={blocked} depth=144m pins={maxPasses} peakRings={peakRings} plug=fixed retry=yes layout=yes");
        }
    }
}

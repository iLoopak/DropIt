using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifySpinVisual(DropGame game)
        {
            Capturing=true;
            var sim=game.Sim;
            var view=game.Scene.SpinView;
            Assert(view!=null&&sim.Stack!=null&&game.EconomyAccess!=EconomyMode.LocalPilot,
                "spin opt-in not mounted on the normal washer or live account selected");
            Assert(!view.RenderPivot.GetComponentInChildren<Collider>(true)&&
                !view.RenderPivot.GetComponentInChildren<Rigidbody>(true),"render pivot owns physical body");
            int w=Screen.width,h=Screen.height;
            Assert(game.SeedForProof(42),"spin witness seed");
            var tower=sim.Stack;
            int n=0;
            foreach(double x in new[]{-1.90,0.0,tower.CertifiedX})
            {
                Fall.Impact[] reference=null;
                float cameraSize=0;
                Quaternion cameraRotation=default;
                Vector3 cameraPosition=default,foot=default;
                int slabs=0,fixtures=0;
                for(int spin=0;spin<2;spin++)
                {
                    bool armed=spin==1;
                    game.Place(x);
                    var wallet=game.Economy?.Profile.Balance;
                    game.InputStep(Vector2.zero,spinPreview:armed);
                    game.Step(.42);
                    Assert(view.Powered==armed&&view.InlayDrawn==armed&&view.NoticeDrawn&&
                        view.Displayed.Roll==0&&view.Displayed.Pitch==0&&sim.Time==0&&
                        sim.X==x&&sim.Bottom==Fall.Start&&game.Economy?.Profile.Balance==wallet,
                        "F moved the rail or changed credits; preview stuck on aim");
                    if(armed)Assert(view.Reduced?view.Displayed.Drum==0:Math.Abs(view.Displayed.Drum)>1,
                        "powered rotor or reduced control gate failed");
                    if(n<=1)Capture(game,armed?"W02-drum-powered":"W01-unpowered-baseline",w,h);
                    game.InputStep(Vector2.zero,space:true);
                    Assert(sim.State==Fall.Phase.Falling&&sim.Time==0&&
                        view.Displayed.Drive==(armed?WasherSpinTiming.Mode.Coasting:WasherSpinTiming.Mode.Off),
                        "Space did not move the armed motor to its cosmetic coast");
                    game.Step(.246);
                    // Attempts to power F again while falling are ignored,
                    // unlike the separately-authored E charge in later storeys.
                    game.InputStep(Vector2.zero,spinPreview:true);
                    if(!armed)
                    {
                        cameraPosition=game.lens.transform.position;
                        cameraRotation=game.lens.transform.rotation;
                        cameraSize=game.lens.orthographicSize;
                        foot=game.Scene.WasherMountedPosition;
                    }
                    else
                    {
                        Assert(game.lens.transform.position==cameraPosition&&game.lens.transform.rotation==cameraRotation&&
                            game.lens.orthographicSize==cameraSize&&game.Scene.WasherMountedPosition==foot,
                            "spin moved the actual washer or camera frame");
                        Assert(!view.Powered&&view.NoticeDrawn&&view.InlayDrawn&&
                            (view.Reduced?view.Displayed.Roll==0&&view.Displayed.Drum==0:Math.Abs(view.Displayed.Roll)>10),
                            "coast tilt or quiet visual state missing");
                        var cable=game.Scene.Cord;
                        Assert(cable.Seated&&cable.Attached&&cable.AllClear&&cable.TerminalRearGap>.115f,
                            "independent visual spin rolled the rear wire through the panel");
                        if(n==1)Capture(game,"W03-coasting-still-plugged",w,h);
                    }
                    game.Step(.359);
                    if(armed&&n==1)Capture(game,"W04-opposite-coast-lobe",w,h);
                    game.Step(.39);
                    Assert(!view.InlayDrawn&&!view.NoticeDrawn&&!view.Displayed.Visible&&
                        Quaternion.Angle(view.RenderPivot.localRotation,Quaternion.identity)<.001f&&sim.X==x,
                        "motor still powered in the tower after the 0.92 s coast");
                    if(armed&&n==1)Capture(game,"W05-coast-finished",w,h);
                    int frame=0;
                    while(sim.State==Fall.Phase.Falling&&frame++<3500)
                    {
                        if(sim.CanArm)game.InputStep(Vector2.zero,charge:true);
                        game.Step(1d/60);
                    }
                    Assert(sim.State==Fall.Phase.Stopped&&!view.Displayed.Visible&&sim.X==x,
                        "did not land cleanly");
                    var r=game.Economy?.Profile.Receipt;
                    if(!armed){reference=StackTrace(sim);slabs=r?.Slabs??0;fixtures=r?.Fixtures??0;}
                    else
                    {
                        Assert(reference.Length==sim.Count&&slabs==(r?.Slabs??0)&&fixtures==(r?.Fixtures??0),
                            "spin changed contact count or recurring receipt");
                        for(int i=0;i<sim.Count;i++)
                        {
                            var a=reference[i];var b=sim.Events[i];
                            Assert(a.Floor==b.Floor&&a.Storey==b.Storey&&a.X==b.X&&a.Time==b.Time&&
                                a.Speed==b.Speed&&a.Resistance==b.Resistance&&a.Open==b.Open&&
                                a.Boosted==b.Boosted&&a.Bypassed==b.Bypassed,"spin changed the real contact stream");
                        }
                    }
                    n++;
                    yield return null;
                }
            }
            game.InputStep(Vector2.zero,retry:true);
            Assert(sim.State==Fall.Phase.Falling&&!view.Powered&&!view.Displayed.Visible,"retry retained preview power");
            Debug.Log($"DROPIT PROOF PASS mode=spin-visual attempts={n} reduced={view.Reduced} contacts/camera=exact");
        }
    }
}

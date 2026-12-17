using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyForkLesson(DropGame game)
        {
            var f=game.Sim;
            var view=game.Loan;
            Assert(game.Economy==null&&game.Wallet==null&&game.Workshop==null,"lesson enrolled a paid profile");
            Assert(game.Quick==null&&!game.Controls.FastStartVisible,"fast start overlapped the lesson or bypassed its cue");
            if(!game.ForkLessonPilot)
            {
                Assert(view==null&&game.LessonToken==null&&f.Stack?.Fork.Enabled!=true,
                    "another game mode inherited the fork");
                game.InputStep(Vector2.zero,space:true);
                SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,"unmodified comparison did not finish");
                Assert(f.X==f.AimX&&f.SideLoan==Fall.SideLoanPhase.Off,"restricted game acquired a loan");
                Debug.Log($"DROPIT PROOF PASS mode=fork-excluded dev={game.DeveloperMass} depth={f.Depth:0.##}");
                yield break;
            }
            Assert(!game.LandingViewPilot&&game.Scene.Shaft==null&&!game.Scene.LandingPlan.Valid,
                   "the landing camera must remain off in the three-storey practice even when requested");
            var token=game.LessonToken;
            bool reduced=Array.IndexOf(Environment.GetCommandLineArgs(),"-reducedMotion")>=0;
            Assert(game.UsesMixed&&view!=null&&token!=null,"missing lesson view in the real tower");
            foreach(uint seed in new[]{41u,42u})
            {
                Assert(game.SeedForProof(seed),"starter seed missing");
                var fork=f.Stack.Fork;
                Assert(f.AimX==fork.SafeX&&fork.IsShort&&f.Stack.FloorCount==3&&f.MaxDepth==18&&game.Scene.VisibleRange.last==2&&
                    f.Depth==0&&f.Velocity==0&&f.OpenedCount==0&&f.SideLoan==Fall.SideLoanPhase.Off,
                    "three real floors must load from rest, without a hidden shaft or already broken floors");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Fits("start");
                Assert(view.Visible&&view.ClickFork(view.Centre(-1))==1&&view.ClickFork(view.Centre(1))==2,
                    "two selectable paths missing or outside the view");
                Assert(game.Controls.GuideRows==2&&fork.Gate==1,
                    "the lesson preview lists hidden downstream choices");
                if(game.Controls.InkPilot)
                    Assert(game.Controls.InkAimHint=="Dráha 1 / 2 nebo klik"&&!game.Controls.InkGuideMaxVisible&&
                        game.Controls.InkGlyphs&&game.Controls.InkBounds(out _),"Ink gave stock aim controls or exposed the general tower limit");

                var beam=game.Scene.PracticeFace(fork.Gate);
                Assert(beam!=null&&beam.Visible&&!beam.HasCollider&&beam.TriangleCount>20&&
                    beam.WeakMask==f.Stack[fork.Gate].WeakMask&&beam.IsSteel((float)fork.RiskyX)&&
                    !beam.IsSteel((float)(fork.RiskyX+fork.Direction*.25)),"real braced mesh doesn't line up with the solver");
                for(int i=-47;i<=49;i++)
                {
                    float x=i*.061f;
                    Assert(beam.IsSteel(x)!=f.Stack[fork.Gate].AtSeam(x),"paint covers a real seam or opens a solid path");
                }

                game.InputStep(Vector2.zero,dx:1);
                Assert(f.AimX==fork.SafeX,"unlabelled aim let you leave the test rail");
                if(seed==41)Capture(game,"Fork01-choose-visible-lane",Screen.width,Screen.height);
                game.InputStep(Vector2.zero,fastStart:true);
                Assert(f.State==Fall.Phase.Aiming&&f.Time==0,"G accidentally released the lesson");
                for(int trial=0;trial<2;trial++)
                {
                    game.InputStep(Vector2.zero,space:true);
                    End("lesson replay didn't finish");
                    game.InputStep(Vector2.zero,fastStart:true);
                    Assert(f.State==Fall.Phase.Stopped&&!game.Controls.FastStartVisible&&game.Quick==null,
                        "G learned a path in the lesson");
                    game.Place(fork.SafeX);
                }
                game.InputStep(Vector2.zero,space:true);
                End("safe lane never stopped");
                double safe=f.Depth;
                Assert(f.StopFloor==fork.SafeStop&&!f.ForkStock&&Math.Abs(safe-16.85)<1e-8&&
                    f.Events[f.Count-1].IsFixture&&view.LessonResult=="Bezpečná dráha hotová.",
                    "straight lane isn't moderate or it's diagnosed as missed");

                if(seed==41)game.InputStep(view.Centre(1),press:true);
                else game.InputStep(Vector2.zero,forkLane:2);
                Assert(f.State==Fall.Phase.Aiming&&f.AimX==fork.RiskyX&&
                    f.SideLoan==Fall.SideLoanPhase.Ahead&&!f.ForkStock&&view.Instruction=="Po kroužku se ukáže šipka.",
                    "selecting a lane also released or didn't announce the charge cue");
                Fits("risk");
                game.InputStep(Vector2.zero,space:true);
                if(seed==41)game.InputStep(Vector2.zero,impulse:fork.Direction); // one early edge; holding generates no more keydowns
                bool pictured=false;
                for(int n=0;n<2500&&!f.ForkPassed&&f.State==Fall.Phase.Falling;n++)
                {
                    game.Step(Fall.Step);
                    if(!token.SocketVisible||pictured||!f.IsOpen(fork.Gate-1))continue;
                    Assert(Math.Abs(token.Centre.x-fork.RiskyX)<1e-5&&Math.Abs(token.Centre.y-fork.WorldY)<1e-5&&
                        token.DrawnRadius>=1.8*ForkLessonPlan.Reach&&token.DrawnRadius<=2*ForkLessonPlan.Reach,
                        "visible socket doesn't match the solver or is too small");
                    var ringPoint=game.lens.WorldToViewportPoint(token.Centre);
                    var bracePoint=game.lens.WorldToViewportPoint(new Vector3((float)fork.RiskyX,(float)Fall.SlabY(fork.Gate),-1.38f));
                    if(ringPoint.y<=.08f||ringPoint.y>=.92f||bracePoint.y<=.045f||bracePoint.y>=.92f)continue;
                    pictured=true;
                    if(seed==41)Capture(game,"Fork02-visible-ring-and-steel",Screen.width,Screen.height);
                }
                Assert(pictured&&!token.SocketVisible&&token.PickupAnimating!=reduced&&f.ForkStock&&
                    f.SideLoan==Fall.SideLoanPhase.Ready,"real socket didn't become visible, acquire one loan, or honor reduced motion");
                Cue();
                if(seed==41)
                {
                    Capture(game,"Fork03-live-arrow-compact",Screen.width,Screen.height);
                    game.Step(.065);
                    game.Step(.035);
                    Assert(reduced
                        ?!token.PickupAnimating&&token.DrawnRadius==0
                        :token.PickupAnimating&&(token.DrawnCentre-token.Centre).sqrMagnitude>.015f,
                        "the charge ring didn't visibly move, or reduced motion still animated");
                    Capture(game,"Fork04-pulling-ring-wide",1440,900);
                }
                End("risk with no input never stopped");
                double missed=f.Depth;
                var m=Snapshot(f);
                var missT=f.Time;
                Assert(f.StopFloor==fork.Gate&&missed==12&&missed<safe&&!f.Events[f.Count-1].IsFixture&&
                    view.LessonResult==(seed==41?"Šipka přišla před nabitím.":"Impuls zůstal nevyužitý."),
                    "early held arrow was spent or no-input got a fabricated diagnosis");
                game.InputStep(Vector2.zero,impulse:fork.Direction);
                Assert(view.LessonResult=="Posun výztuhu nestihl.","a real late key wasn't distinguished");
                Fits("result");
                if(seed==41)Capture(game,"Fork05-result-receipt",Screen.width,Screen.height);

                game.InputStep(Vector2.zero,retry:true);
                SideStepUntil(game,()=>f.ForkStock,"Retry forgot the physical loan");
                game.InputStep(Vector2.zero,impulse:-fork.Direction);
                End("wrong arrow never stopped");
                Assert(f.Depth==missed&&view.LessonResult=="Posun vedl mimo spáru.","wrong-way result wasn't supported by input");

                game.InputStep(Vector2.zero,retry:true);
                // Emulate a loaded remote desktop: acquisition while only 20Hz
                // frames arrive, release the actual click/key 1.15 seconds after cue.
                for(int n=0;n<300&&!f.ForkStock;n++)game.Step(.05);
                Assert(f.ForkStock,"low-refresh run missed a swept socket");
                double stockTime=f.Time;
                for(int i=0;i<23;i++)game.Step(.05);
                Assert(f.SideLoan==Fall.SideLoanPhase.Ready&&f.Time-stockTime<.31&&
                    f.Time-stockTime>.26&&!token.PickupAnimating,"not a real readable practice window");
                int direction=Cue();
                if(seed==41)game.InputStep(view.Centre(direction),press:true);
                else game.InputStep(Vector2.zero,impulse:direction);
                game.InputStep(Vector2.zero,impulse:-direction);
                Assert(f.SideLoan==Fall.SideLoanPhase.Moving&&view.Stock=="0×","not exactly one controllable action");
                int cable=0;
                for(int n=0;n<7200&&f.State==Fall.Phase.Falling;n++)
                {
                    game.Step(Fall.Step);
                    Assert(game.Scene.Cord.AllClear,"cable crossed a slab during the lesson");
                    if(game.Scene.Cord.Visible&&f.SideLoan==Fall.SideLoanPhase.Moving)cable++;
                }
                double timed=f.Depth;
                Assert(f.State==Fall.Phase.Stopped&&f.StopFloor==fork.TimedStop&&timed==18&&timed>safe&&cable>10&&
                    !f.Events[f.Count-1].IsFixture&&f.Charge==Fall.ChargePhase.Off&&
                    view.LessonResult=="Spára projetá.","timed lane has no true upside, wrong result, bad cord or multiple charges");

                game.InputStep(Vector2.zero,retry:true);
                End("repeat never stopped");
                EconomySame(f,m,missed,missT);
                Debug.Log($"DROPIT FORK seed={seed} miss={missed:0} safe={safe:0} timed={timed:0} direction={direction} cord={cable} readyAt=1.15s input={(seed==41?"click":"key")} account=off");
            }
            var last=f.Stack;
            Assert(game.NewLayout()&&!ReferenceEquals(last,f.Stack)&&f.Stack.Fork.Enabled&&f.AimX==f.Stack.Fork.SafeX,
                "new layout lost the seeded lesson");
            Debug.Log($"DROPIT PROOF PASS mode=fork-lesson floors=3 physical-order=strict arm=one profile=isolated ink={game.Controls.InkPilot} fast=off {Screen.width}x{Screen.height}");

            void Fits(string point)
            {
                Canvas.ForceUpdateCanvases();
                Assert(view.Fits(out var issue),point+": "+issue);
            }
            void End(string why)
            {
                SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,why);
                Assert(!game.Scene.LandingPlan.Valid&&game.Scene.Shaft==null&&
                       game.Scene.VisibleRange.last==2,"three-storey practice grew a landing view or another floor");
            }
            int Cue()
            {
                int direction=ForkPracticeFeedback.SeamArrow(f);
                Fits("ready");
                Assert(direction!=0&&view.Stock=="1×"&&view.Key(direction)==(direction<0?"← TEĎ":"→ TEĎ")&&
                    view.Choice(direction)=="Ke spáře"&&!view.Key(-direction).Contains("TEĎ"),
                    "prompt isn't unique or directs the wrong physical seam");
                return direction;
            }
        }
    }
}

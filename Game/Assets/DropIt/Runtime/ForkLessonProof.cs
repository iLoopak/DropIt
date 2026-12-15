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
            var token=game.LessonToken;
            Assert(game.UsesMixed&&view!=null&&token!=null,"missing lesson view in the real tower");
            foreach(uint seed in new[]{41u,79u})
            {
                Assert(game.SeedForProof(seed),"starter seed missing");
                var fork=f.Stack.Fork;
                Assert(f.AimX==fork.SafeX&&fork.Enabled&&f.SideLoan==Fall.SideLoanPhase.Off,"spawns in the wrong lesson lane");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert(view.Visible&&view.Fits(out var issue)&&view.ClickFork(view.Centre(-1))==1&&
                    view.ClickFork(view.Centre(1))==2,"two selectable paths missing or outside the view");
                Assert(game.Controls.GuideRows>=3&&game.Controls.GuideRows<=fork.Gate+1,
                    "the lesson preview lists hidden downstream choices");
                if(game.Controls.InkPilot)
                    Assert(game.Controls.InkAimHint=="Dráha 1 / 2 nebo klik"&&!game.Controls.InkGuideMaxVisible&&
                        game.Controls.InkGlyphs&&game.Controls.InkBounds(out _),"Ink gave stock aim controls or exposed the general tower limit");
                // A drag leaves the chosen lane unchanged; valid release
                // still uses the normal key and swept stack hooks.
                game.InputStep(Vector2.zero,dx:1);
                Assert(f.AimX==fork.SafeX,"unlabelled aim let you leave the test rail");
                if(seed==41)Capture(game,"Fork01-choose-visible-lane",Screen.width,Screen.height);
                game.InputStep(Vector2.zero,fastStart:true);
                Assert(f.State==Fall.Phase.Aiming&&f.Time==0,"G accidentally released the lesson");
                // Even two identical genuine completions must not train G.
                for(int trial=0;trial<2;trial++)
                {
                    game.InputStep(Vector2.zero,space:true);
                    SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,"lesson replay didn't finish");
                    game.InputStep(Vector2.zero,fastStart:true);
                    Assert(f.State==Fall.Phase.Stopped&&!game.Controls.FastStartVisible&&game.Quick==null,
                        "G learned a path in the lesson");
                    game.Place(fork.SafeX);
                }
                game.InputStep(Vector2.zero,space:true);
                SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,"safe lane never stopped");
                double safe=f.Depth;
                Assert(f.StopFloor==fork.SafeStop&&!f.ForkStock,"the straight lane isn't reliably moderate");

                if(seed==41)game.InputStep(view.Centre(1),press:true);
                else game.InputStep(Vector2.zero,forkLane:2);
                Assert(f.State==Fall.Phase.Aiming&&f.AimX==fork.RiskyX&&
                    f.SideLoan==Fall.SideLoanPhase.Ahead&&!f.ForkStock,"selecting a lane also released or granted a loan");
                game.InputStep(Vector2.zero,space:true);
                bool pictured=false;
                for(int n=0;n<2500&&!f.ForkPassed&&f.State==Fall.Phase.Falling;n++)
                {
                    game.Step(Fall.Step);
                    if(!token.Visible||pictured)continue;
                    Assert(Math.Abs(token.Centre.x-fork.RiskyX)<1e-5&&Math.Abs(token.Centre.y-fork.WorldY)<1e-5,
                        "the visible socket doesn't match the solver");
                    pictured=true;
                    if(seed==41)Capture(game,"Fork02-real-world-socket",Screen.width,Screen.height);
                }
                Assert(pictured&&!token.Visible&&f.ForkStock&&f.SideLoan==Fall.SideLoanPhase.Ready,
                    "risk lane didn't visibly cross its one physical loan");
                SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,"risk with no input never stopped");
                double missed=f.Depth;
                var m=Snapshot(f);
                var missT=f.Time;
                Assert(f.StopFloor==fork.Gate&&missed<safe,"failing branch had no physical downside");

                game.InputStep(Vector2.zero,retry:true);
                SideStepUntil(game,()=>f.ForkStock,"Retry forgot the same physical loan");
                double time=f.Time;
                SideStepUntil(game,()=>f.Time>=time+.28,"loan asks for implausibly fast input");
                // Select by the visible seam caption, not an oracle of the final depth.
                int direction=view.Choice(-1)=="Ke spáře"?-1:view.Choice(1)=="Ke spáře"?1:0;
                Assert(direction!=0&&direction==fork.Direction&&view.Stock=="1×"&&view.Fits(out _),
                    "visible cue didn't tell you which actual side is weak");
                if(seed==41)Capture(game,"Fork03-arrow-before-wall",1440,900);
                game.InputStep(Vector2.zero,impulse:direction);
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
                Assert(f.State==Fall.Phase.Stopped&&f.StopFloor==fork.TimedStop&&timed>safe&&cable>10&&f.Charge==Fall.ChargePhase.Off,
                    "timed lane has no true upside, saw a bad cord, or got multiple charges");
                if(seed==41)Capture(game,"Fork04-different-stop",Screen.width,Screen.height);
                game.InputStep(Vector2.zero,retry:true);
                SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,"missed repeat never stopped");
                EconomySame(f,m,missed,missT);
                Debug.Log($"DROPIT FORK seed={seed} miss={missed:0} safe={safe:0} timed={timed:0} direction={direction} cord={cable} account=off");
            }
            var last=f.Stack;
            Assert(game.NewLayout()&&!ReferenceEquals(last,f.Stack)&&f.Stack.Fork.Enabled&&f.AimX==f.Stack.Fork.SafeX,
                "new layout lost the seeded lesson");
            Debug.Log($"DROPIT PROOF PASS mode=fork-lesson physical-order=strict arm=one profile=isolated ink={game.Controls.InkPilot} fast=off {Screen.width}x{Screen.height}");
        }
    }
}

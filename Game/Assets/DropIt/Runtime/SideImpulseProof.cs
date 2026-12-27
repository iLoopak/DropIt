using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static void SideStepUntil(DropGame game,Func<bool> condition,string failure)
        {
            for(int i=0;i<7200&&!condition()&&game.Sim.State==Fall.Phase.Falling;i++)game.Step(Fall.Step);
            Assert(condition(),failure);
        }

        static IEnumerator VerifySideImpulse(DropGame game)
        {
            var f=game.Sim;
            var hint=game.Loan;
            Assert(game.Economy==null&&game.Wallet==null&&game.Workshop==null,"impulse opt-in opened a real account");
            if(!game.SideImpulsePilot)
            {
                Assert(hint==null&&f.SideLoan==Fall.SideLoanPhase.Off,"restricted layout got a loan HUD");
                game.InputStep(Vector2.zero,space:true);
                game.InputStep(Vector2.zero,impulse:1);
                SideStepUntil(game,()=>f.State==Fall.Phase.Stopped,"restricted case never stopped");
                Assert(f.SideLoan==Fall.SideLoanPhase.Off&&f.X==f.AimX,"restricted case responded to impulse");
                Debug.Log($"DROPIT PROOF PASS mode=side-impulse-excluded mixed={game.UsesMixed} dev={game.DeveloperMass} depth={f.Depth:0.##}");
                yield break;
            }
            Assert(game.UsesMixed&&hint!=null&&UpperTower.IsMixed(f.Stack)&&
                f.SideLoan==Fall.SideLoanPhase.Ahead&&f.MaxDepth==144,"wrong profile or invalid flight");
            const double x=-2;
            Assert(game.SeedForProof(42),"native witness seed unavailable");
            game.Place(x);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var outlet=game.Scene.Cord.Socket;
            var fixedPlug=game.Scene.Cord.Plug;
            Assert(hint.Visible&&hint.Stock=="1×"&&hint.Fits(out var reason),"aiming hint is clipped or missing");
            var card=hint.Centre(1);
            Assert(hint.Consumes(card)&&hint.Click(card)==0,"inactive borrowing card looks interactive");
            game.InputStep(card,press:true);
            game.InputStep(card,up:true);
            Assert(f.State==Fall.Phase.Aiming&&f.X==x,"clicking inactive card released the washer");
            Capture(game,"SL01-borrowed-at-the-roof",Screen.width,Screen.height);
            int visibleMoves=0, motionFrames=0;
            (double t,double depth,ulong trace) Run(int direction,bool click,bool charge,bool capture)
            {
                double started=0;
                Assert(game.Scene.Cord.Seated&&game.Scene.Cord.AllClear,"reset lost seated cable");
                game.InputStep(Vector2.zero,impulse:direction,dx:1); // before the warm-ups: ignored
                SideStepUntil(game,()=>f.SideLoan==Fall.SideLoanPhase.Ready,"not ready after both slabs");
                double ready=f.Time;
                SideStepUntil(game,()=>f.Time>=ready+.33,"no real reaction window at first gate");
                Canvas.ForceUpdateCanvases();
                Assert(f.X==x&&f.OpenedCount>=2&&f.Charge==Fall.ChargePhase.Ahead&&hint.Stock=="1×"&&
                    hint.Choice(-1)=="Ke spáře"&&hint.Choice(1)=="K závaží",
                    "two physical choices are not visible before use");
                Assert(hint.Fits(out var issue), "borrow actions clipped: "+issue);
                if(capture)
                {
                    Capture(game,"SL02-seam-or-counterweight",Screen.width,Screen.height);
                    Capture(game,"SL02-seam-or-counterweight-wide",1440,900);
                }
                started=f.Time;
                if(click)
                {
                    var p=hint.Centre(direction);
                    Assert(hint.Click(p)==direction,"borrow button centre not hittable");
                    game.InputStep(p,press:true);
                }
                else game.InputStep(Vector2.zero,impulse:direction);
                Assert(f.SideLoan==Fall.SideLoanPhase.Moving&&f.X==x&&hint.Stock=="0×"&&
                    hint.Click(hint.Centre(-direction))==0,"first command didn't consume, snapped, or left another button");
                game.InputStep(Vector2.zero,impulse:-direction,retry:true,dx:1);
                int covered=0, absent=0;
                bool pictured=false,armed=false;
                double collectible=-1;
                for(int i=0;i<7200&&f.State==Fall.Phase.Falling;i++)
                {
                    game.Step(Fall.Step);
                    if(f.SideLoan==Fall.SideLoanPhase.Moving)
                    {
                        motionFrames++;
                        if(game.Scene.Cord.Visible)visibleMoves++;
                        if(capture&&!pictured&&Math.Abs(f.X-x)>.14)
                        {
                            Capture(game,"SL03-in-transit-with-cable",Screen.width,Screen.height);
                            CaptureCordFront(game,"SL03-front-rear-lead",1440,900);
                            pictured=true;
                        }
                    }
                    var wire=game.Scene.Cord;
                    if(wire.Visible&&wire.Attached)covered++;else absent++;
                    Assert(wire.AllClear&&wire.Seated&&wire.TerminalRearGap>.115f&&wire.Rings<64&&
                        (wire.Plug-fixedPlug).sqrMagnitude<1e-6f&&(wire.Socket-outlet).sqrMagnitude<1e-6f,"moved washer pulled the outlet or cable through a solid slab");
                    if(f.Charge==Fall.ChargePhase.Ready&&collectible<0)collectible=f.Time;
                    if(charge&&collectible>=0&&f.Time-collectible>=.22&&f.CanArm)
                    {game.InputStep(Vector2.zero,charge:true);armed=true;}
                }
                Assert(f.State==Fall.Phase.Stopped&&f.X==x+direction*Fall.SideTravel&&
                    f.AimX==x&&f.SideLoan==Fall.SideLoanPhase.Spent&&f.Depth<=144,
                    $"wrong side landing: dir={direction} phase={f.State} x={f.X:0.0000} origin={f.AimX:0.0000} depth={f.Depth:0.00} loan={f.SideLoan}");
                // The short right branch lasts ~1.4s after the input.
                // Require a sampled motion window and a visible fraction, not
                // the absolute frame count of the complete 144m left route.
                Assert(covered>=30&&absent/(double)(covered+absent)<.035,
                    $"cord omitted too many safe spans: dir={direction} depth={f.Depth:0.00} visible={covered} withheld={absent}");
                Debug.Log($"DROPIT SIDE CORD dir={direction} depth={f.Depth:0} visible={covered} withheld={absent}");
                Assert(armed==charge,
                    $"unexpected manual Ráz: direction={direction} depth={f.Depth:0.00} phase={f.Charge} asked={charge} armed={armed}");
                return(started,f.Depth,ImpactFingerprint(f));
            }

            game.InputStep(Vector2.zero,space:true);
            var first=Run(-1,false,false,true);
            Assert(first.depth==144&&f.Charge==Fall.ChargePhase.Missed&&game.Record.BestMetres==144,
                "left turn did not take the actual unboosted weak corridor");
            game.InputStep(Vector2.zero,retry:true);
            Assert(f.X==x&&f.Time==0&&f.Count==0&&f.SideLoan==Fall.SideLoanPhase.Ahead,
                "Retry didn't give back the loan at the original aim");
            var repeat=Run(-1,false,false,false);
            Assert(first==repeat,"same key/time Retry changed the actual sweep");
            game.InputStep(Vector2.zero,retry:true);
            var late=Run(1,true,false,false);
            Assert(late.depth==24&&f.Charge==Fall.ChargePhase.Ready,"right turn did not cross the real item before the bearing");
            game.InputStep(Vector2.zero,retry:true);
            var used=Run(1,true,true,false);
            Assert(used.depth==54&&f.Charge==Fall.ChargePhase.Spent&&late.t==used.t&&motionFrames>100&&visibleMoves>100,
                "right turn with E did not change the physical next slab");
            Assert(game.NewLayout()&&f.SideLoan==Fall.SideLoanPhase.Ahead&&f.Time==0&&
                game.Scene.Cord.AllClear&&game.Scene.Cord.Seated,"reroll kept the last impulse or cable");
            Debug.Log($"DROPIT SIDE IMPULSE witness=42 aim={x:0.00} left={first.depth:0} right={late.depth:0} right-E={used.depth:0} trace={first.trace:x16} cable-moving={visibleMoves}/{motionFrames}");
            Debug.Log($"DROPIT PROOF PASS mode=side-impulse actual-mixed24=true loan=once abort-account=none retry=same-time world-cord=clear {Screen.width}x{Screen.height}");
        }
    }
}

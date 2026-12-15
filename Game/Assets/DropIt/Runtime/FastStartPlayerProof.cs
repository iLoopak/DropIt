using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static Fall.Impact[] QuickSnapshot(Fall s)
        {
            var a=new Fall.Impact[s.Count];
            Array.Copy(s.Events,a,s.Count);
            return a;
        }
        static void QuickSame(Fall s,Fall.Impact[] baseline)
        {
            Assert(s.State==Fall.Phase.Stopped&&s.Count==baseline.Length&&s.StopFloor==baseline[^1].Storey,
                "quick start changed real stop or contact count");
            for(int i=0;i<baseline.Length;i++)
                Assert(FastStart.Same(s.Events[i],baseline[i]),"quick start changed impact bits");
        }
        static double RunQuick(DropGame g,int rate,int cancelFrame=-1,bool capture=false)
        {
            var s=g.Sim;
            Assert(s.Bottom==Fall.Start&&s.Time==0&&s.Count==0&&s.OpenedCount==0&&s.Velocity==0,
                "roof launch did not begin at real roof");
            double dt=1d/rate, wall=0;
            int samples=0;bool filmed=false;
            while(s.State==Fall.Phase.Falling&&samples++<rate*50)
            {
                if(samples==cancelFrame)g.InputStep(Vector2.zero,charge:true);
                double y=s.Bottom;
                g.Step(dt);wall+=dt;
                Assert(s.Velocity<=Fall.Limit+1e-10&&s.Bottom>=Fall.SlabY(s.LowestAuthoredFloor)&&
                       FastStart.Bits(s.X)==FastStart.Bits(s.AimX)&&y-s.Bottom<=Fall.Limit*(2*dt+2*Fall.Step)+1e-7,
                       "quick start unbounded motion");
                var visible=g.Scene.VisibleRange;
                for(int at=visible.first;at<=visible.last;at++)
                    Assert(g.Scene.IsOpen(at)==s.IsOpen(at),"streamed real hole and rendered slab disagree");
                if(capture&&g.Quick.Active&&!filmed&&s.OpenedCount==1&&s.Bottom<-.8)
                {
                    Assert(g.Controls.FastStartVisible,"quick status vanished while falling");
                    Capture(g,"FR03-visible-first-break",Screen.width,Screen.height);
                    filmed=true;
                }
            }
            Assert(s.State==Fall.Phase.Stopped&&g.Contacts==s.Count&&g.Scene.OpenedCount==s.OpenedCount,
                "real physics, contact presenter and visible holes disagree");
            return wall;
        }
        static IEnumerator VerifyFastStart(DropGame game)
        {
            var s=game.Sim;var q=game.Quick;
            Assert(q!=null&&game.UsesMixed&&game.Loan==null&&game.Economy==null,
                   "pilot must be Mixed24 without wallet or side loan");
            int runs=0;
            foreach(uint seed in new[]{41u,42u})
            {
                Assert(game.SeedForProof(seed),"fixture failed");
                double x=double.NaN;
                for(int i=-12;i<=12;i++)
                {
                    double seek=i*.25;s.Aim(seek);
                    if(FastStart.ClearCourse(s)&&s.Stack.PredictStopFloor(seek)>=4)
                    {
                        x=seek;break;
                    }
                }
                Assert(double.IsFinite(x),"no straight four-opened route outside pickup at seed "+seed);
                game.Place(x);game.Step(0);
                Assert(game.Controls.FastStartVisible==!game.Controls.InkPilot&&q.Ready(s)==0,"new course can fast-forward");
                if(seed==41)
                {
                    Capture(game,"FR01-not-yet-qualified-at-the-roof",Screen.width,Screen.height);
                    game.InputStep(Vector2.zero,fastStart:true);
                    Assert(s.State==Fall.Phase.Aiming,"unqualified G launched");
                }
                game.InputStep(Vector2.zero,space:true);
                double baselineWall=RunQuick(game,30);runs++;
                var proof=QuickSnapshot(s);
                Assert(q.Progress(s)==1&&q.Ready(s)==0,"one completion not enough");
                game.InputStep(Vector2.zero,retry:true);
                RunQuick(game,60);runs++;QuickSame(s,proof);
                Assert(q.Progress(s)==2&&q.Ready(s)==4&&!q.Used&&game.Record.BestMetres==0,
                    "same-aim qualifying attempts or disabled record");
                game.Place(x);game.Step(0);Canvas.ForceUpdateCanvases();
                if(seed==41)
                    Capture(game,"FR02-same-roof-ready-for-G",Screen.width,Screen.height);
                game.InputStep(Vector2.zero,fastStart:true);
                Assert(s.State==Fall.Phase.Falling&&q.Active&&s.Bottom==6,"G release did not start at roof");
                double quick30=RunQuick(game,30,capture:seed==41);runs++;
                QuickSame(s,proof);
                Assert(q.FastSlabs==4&&q.ClearDistance>=4.78&&!q.Active&&q.ExitAt>1.5,
                    "failed to slow before unverified fixture/slab");
                // A native input edge arrives on the next displayed frame;
                // let the camera-mounted canvas follow the stop first.
                yield return null;
                game.Step(1d/60);
                Canvas.ForceUpdateCanvases();
                var point=game.Controls.Centre(Hud.Action.FastStart);
                var action=game.Controls.Click(point);
                Assert(point.x>0&&point.x<Screen.width&&point.y>0&&point.y<Screen.height&&
                    action==Hud.Action.FastStart&&game.Controls.FastStartLabel.Contains("G"),
                    $"pointer {point} {Screen.width}x{Screen.height} clicked={action} ready={q.Ready(s)} " +
                    $"visible={game.Controls.FastStartVisible} label={game.Controls.FastStartLabel}");
                game.InputStep(point,press:true);
                Assert(q.Active&&s.Bottom==6&&!game.Controls.DeveloperBadge,"click cannot start exact roof phase");
                double quick60=RunQuick(game,60);runs++;
                QuickSame(s,proof);
                Assert(baselineWall-quick30>=1.8&&baselineWall-quick60>=1.8&&game.Record.BestMetres==0&&
                    !game.Record.MarkerVisible&&!game.Record.ToastVisible,"roof passage not shortened or wrote live PB");
                if(seed==41)Capture(game,"FR04-same-real-stop-as-ordinary",Screen.width,Screen.height);
                game.InputStep(Vector2.zero,retry:true);
                Assert(!q.Active,"default R became fast");
                RunQuick(game,60);runs++;QuickSame(s,proof);
                game.InputStep(Vector2.zero,fastStart:true);
                Assert(q.Active,"second G did not opt in");
                RunQuick(game,60,cancelFrame:12);runs++;
                QuickSame(s,proof);
                Assert(q.FastSlabs<4&&q.ExitAt==0,"live E did not cancel before forwarding normal input");
                double changed=x==0?double.Epsilon:BitConverter.Int64BitsToDouble(FastStart.Bits(x)-1);
                game.Place(changed);
                Assert(q.Ready(s)==0,"one-ULP changed aim still eligible");
                Assert(game.SeedForProof(seed),"new physical layout rejected");
                game.Place(x);
                Assert(q.Ready(s)==0,"same named seed was accepted after physical layout replacement");
                bool protectedSocket=false;
                for(int j=0;j<s.PickupCount;j++)
                {
                    var socket=s.PickupAt(j);
                    if(!socket.Enabled)continue;
                    game.Place(socket.X);
                    Assert(!FastStart.ClearCourse(s)&&q.Ready(s)==0,"actual reachable Ráz was not protected");
                    game.InputStep(Vector2.zero,space:true);
                    while(s.State==Fall.Phase.Falling&&!s.CanArm)game.Step(1d/60);
                    Assert(s.CanArm&&!q.Active,"underlying Ráz input damaged when probing fast-start");
                    game.InputStep(Vector2.zero,charge:true);
                    Assert(s.Charge==Fall.ChargePhase.Armed,"normal E could not arm Ráz on protected route");
                    while(s.State==Fall.Phase.Falling)game.Step(1d/60);
                    Assert(q.Ready(s)==0&&game.Record.BestMetres==0,"Ráz run qualified or paid PB");
                    runs++;
                    protectedSocket=true;
                    break;
                }
                Assert(protectedSocket,"no routed counterweight for guard test");
                Debug.Log($"DROPIT FAST START seed={seed} x={x:F2} stop={proof[^1].Storey} " +
                    $"normal30={baselineWall:F3}s fast30={quick30:F3}s fast60={quick60:F3}s actual contacts={proof.Length} " +
                    "keyboard/click=PASS quicker=4 charge-guard=PASS record=disabled same-trace=PASS");
                yield return null;
            }
            Debug.Log($"DROPIT PROOF PASS fast start runs={runs} relative frames 30/60, no record or wallet, captures={directory}");
        }
    }
}

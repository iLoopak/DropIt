using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static void DepositProofStill(DropGame g,string name,int width,int height,int expected,bool opted)
        {
            var s=g.Sim;
            var camera=g.lens;
            var before=camera.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
            var old=s.Time;
            var receiptBefore=g.Economy?.Profile.Receipt;
            Assert(g.Scene.SetLandingForProof(opted),"could not switch opt-in view for same exact stop");
            try
            {
                camera.targetTexture=rt;
                camera.aspect=(float)width/height;
                Canvas.ForceUpdateCanvases();
                g.Scene.Draw(.85);
                g.Record.Show(s,0);
                if(g.Wallet!=null)g.Wallet.Show(s,g.Economy);
                Canvas.ForceUpdateCanvases();
                void RenderShot()
                {
                    camera.Render();
                    RenderTexture.active=rt;
                    shot.ReadPixels(new Rect(0,0,width,height),0,0);
                    shot.Apply();
                }
                RenderShot();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),shot.EncodeToPNG());
                var plan=g.Scene.LandingPlan;
                if(opted)
                {
                    Assert(plan.Valid&&plan.AuthoredBelow==expected&&plan.Technical==(expected==0),
                        "wanted true next storeys/technical tail");
                    Assert(Math.Abs(plan.Aspect-(double)width/height)<.001,
                        "offscreen proof did not recompute the actual aspect");
                    float blockEdge=-1;
                    var receipt=GameObject.Find("Účet za škodu");
                    if(g.Wallet!=null)
                    {
                        Assert(g.Wallet.ReceiptVisible&&receipt!=null,"real non-modal receipt missing");
                        // A camera-space Canvas can lag a manually resized RT by a layout frame.
                        // Measure actual rendered coverage, not stale world-space RectTransform
                        // coordinates. The second render excludes only this actual wallet canvas.
                        var sheet=receipt.GetComponentInParent<Canvas>();
                        Assert(sheet!=null,"missing receipt canvas");
                        Color32[] withSheet=shot.GetPixels32();
                        try
                        {
                            sheet.enabled=false;
                            Canvas.ForceUpdateCanvases();
                            RenderShot();
                        }
                        finally
                        {
                            sheet.enabled=true;
                            Canvas.ForceUpdateCanvases();
                        }
                        Color32[] without=shot.GetPixels32();
                        var columns=new int[width];
                        for(int x=0;x<width;x++)
                        {
                            for(int index=x;index<withSheet.Length;index+=width)
                            {
                                var a=withSheet[index]; var b=without[index];
                                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>=28)columns[x]++;
                            }
                        }
                        // Follow the paper's contiguous painted rectangle from its right
                        // edge. A differently ordered shaft text Canvas can redraw a
                        // separate cluster in the centre when the wallet canvas is toggled;
                        // it is independently bounded below and isn't part of the receipt.
                        int rightPixel=width-1;
                        while(rightPixel>=0&&columns[rightPixel]<height*.018f)rightPixel--;
                        int leftPixel=rightPixel,changed=0;
                        while(leftPixel>=0&&columns[leftPixel]>=height*.018f)changed+=columns[leftPixel--];
                        leftPixel++;
                        blockEdge=(float)leftPixel/width;
                        Assert(changed>width*height*.02&&blockEdge>.50f&&rightPixel<width-1&&rightPixel-leftPixel>=width*.13f,
                               $"could not resolve actual rendered receipt coverage x={blockEdge:F3} n={changed}");
                        Debug.Log($"DROPIT LANDING receipt-block {name} {width}x{height} x={blockEdge:F3} n={changed}");
                    }
                    var shown=g.Scene.VisibleRange;
                    for(int i=1;i<=expected;i++)
                    {
                        int floor=s.StopFloor+i;
                        Assert(floor>=shown.first&&floor<=shown.last&&!s.IsOpen(floor)&&!g.Scene.IsOpen(floor)&&
                            g.Scene.HasFixture(floor)==(s.Stack[floor].Fixture!=FloorFixture.None),
                            "authored shell/fixture/slab replaced with a visual stand-in");
                        float y=(float)Fall.SlabY(floor);
                        foreach(float x in new[]{-6f,6f})
                        foreach(float z in new[]{-1.35f,2.85f})
                        {
                            var p=camera.WorldToViewportPoint(new Vector3(x,y,z));
                            bool clear=blockEdge<0||p.x<=blockEdge-.004f;
                            Assert(p.x>.05f&&p.x<.88f&&p.y>.002f&&p.y<.85f&&clear,
                                $"next actual slab cropped / covered at {floor} camera {p} receipt x={blockEdge:F3}");
                        }
                    }
                    Assert(g.Scene.Shaft.Visible==(expected==0)&&!g.Scene.Shaft.HasCollider,
                           "technical only tail used as a collider or drawn early");
                    if(expected==0)
                    {
                        var body=camera.WorldToViewportPoint(g.Scene.WasherMountedPosition);
                        var bounds=g.Scene.Shaft.WorldBounds;
                        var mark=camera.WorldToViewportPoint(g.Scene.Shaft.CaptionPoint);
                        Assert(g.Scene.Shaft.LabelVisible&&bounds.max.y<=(float)Fall.SlabY(s.StopFloor)&&
                            bounds.min.y<(float)Fall.SlabY(s.StopFloor)-11f&&
                            mark.y>.14f&&mark.y<body.y&&(g.Wallet==null||!g.Wallet.ReceiptVisible||mark.x<blockEdge),
                            "tail marker did not read as continuing non-ground geometry below the technical catch");
                        // The complete badge, not merely its centre, must
                        // remain out of the economy's thermal paper.
                        var title=GameObject.Find("Not ground").GetComponent<RectTransform>();
                        var titleCorners=new Vector3[4];
                        title.GetWorldCorners(titleCorners);
                        var surface=(RectTransform)title.GetComponentInParent<Canvas>().transform;
                        foreach(var corner in titleCorners)
                        {
                            var local=surface.InverseTransformPoint(corner);
                            float x=(local.x-surface.rect.xMin)/surface.rect.width,
                                  y=(local.y-surface.rect.yMin)/surface.rect.height;
                            Assert(x>=.02f&&x<=.98f&&y>=.01f&&y<=.99f&&
                                (blockEdge<0||x<=blockEdge-.004f),
                                "shaft caption cropped or reserve violated");
                        }
                    }
                    Assert(g.Scene.ActiveRooms<=7&&Math.Abs(s.Time-old)<1e-10,"render changed fall state");
                }
                else
                    Assert(!plan.Valid&&!g.Scene.Shaft.Visible,"default A still modified");

                if(receiptBefore.HasValue)
                {
                    var r=g.Economy.Profile.Receipt;
                    Assert(r.Attempt==receiptBefore.Value.Attempt&&r.Credited==receiptBefore.Value.Credited,
                        "framing changed materialized wallet receipt");
                }
            }
            finally
            {
                camera.targetTexture=before;
                camera.ResetAspect();
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(shot);
            }
        }

        static (uint seed,double x) LandingWitness(DropGame game,int stop)
        {
            for(uint seed=41;seed<300;seed++)
            {
                var layout=UpperTower.Compose(seed,UpperProfile.Mixed24,game.Availability,
                    game.desk,game.boardDesk,game.conferenceFixture,game.bistroFixture);
                for(int i=-24;i<=24;i++)
                {
                    double x=i*.125;
                    if(layout.PredictStopFloor(x)==stop)return (seed,x);
                }
            }
            throw new InvalidOperationException("No ordinary seeded witness for requested stop.");
        }

        static IEnumerator VerifyLandingView(DropGame game)
        {
            var sim=game.Sim;
            Assert(game.UsesMixed&&game.LandingViewPilot&&game.Scene.Shaft!=null&&!game.DeveloperMass,
                "landing proof on the real Mixed24 only");
            bool receiptRequested=Array.IndexOf(Environment.GetCommandLineArgs(),"-economy24Proof")>=0;
            Assert((game.Wallet!=null)==receiptRequested&&
                   (!receiptRequested||game.EconomyAccess==EconomyMode.TestMemory),
                "explicit receipt proof should use exactly one Mixed24 pricing flag and memory only");
            var cases=new[]{(stop:2,below:2,name:"early"),(stop:21,below:2,name:"near-terminal"),
                            (stop:23,below:0,name:"technical")};
            int total=0;
            foreach(var q in cases)
            {
                var witness=LandingWitness(game,q.stop);
                Assert(game.SeedForProof(witness.seed),"could not choose a real seed");
                game.Place(witness.x);
                game.Step(0);
                Assert(!game.Scene.LandingPlan.Valid&&!game.Scene.Shaft.Visible,"pilot bleeds into aiming");
                game.InputStep(Vector2.zero,space:true);
                var hz=30;
                for(int i=0;i<30*36&&sim.State==Fall.Phase.Falling;i++)
                {
                    game.Step(1d/hz);
                    if(sim.State==Fall.Phase.Falling)
                        Assert(!game.Scene.LandingPlan.Valid&&!game.Scene.Shaft.Visible,
                               "pilot changed live falling camera or showed false floor");
                }
                Assert(sim.State==Fall.Phase.Stopped&&sim.StopFloor==q.stop&&sim.Stack.FloorCount==24,
                       "expected genuine ordinary Seed+X witness unavailable");
                var steps=sim.Events[..sim.Count];
                var before=(sim.Count,sim.OpenMask,sim.Depth,sim.Time,game.Scene.StreamStock,game.Scene.VisibleRange);
                for(int i=0;i<9;i++)game.Step(.1);
                var stock=game.Scene.StreamStock;
                Assert(game.Scene.LandingPlan.Valid&&game.Scene.LandingPlan.AuthoredBelow==q.below,
                       "no true next storeys after stop");
                var settle=game.Scene.LandingBlend;
                Assert(settle>.99,"stop framing did not settle");
                DepositProofStill(game,$"{q.name}-A-before",640,480,q.below,false);
                DepositProofStill(game,$"{q.name}-B-authored-cutaway",640,480,q.below,true);
                DepositProofStill(game,$"{q.name}-W-authored-cutaway",1440,900,q.below,true);
                for(int i=0;i<steps.Length;i++)
                    Assert(FastStart.Same(steps[i],sim.Events[i]),"camera modified true contact");
                Assert((sim.Count,sim.OpenMask,sim.Depth,sim.Time,game.Scene.StreamStock,game.Scene.VisibleRange)==before,
                       "camera transmuted physics or grew active asset pool");
                yield return null;
                game.InputStep(Vector2.zero,retry:true);
                game.Step(0);
                Assert(sim.Bottom==Fall.Start&&!game.Scene.LandingPlan.Valid&&!game.Scene.Shaft.Visible&&
                       game.Scene.Clean&&game.Scene.StreamStock.shell==stock.shell&&
                       game.Scene.StreamStock.fixture==stock.fixture,"retry leaked frames, geometry, marker or pool");
                total++;
                while(sim.State==Fall.Phase.Falling)game.Step(1d/60);
                Assert(sim.Count==steps.Length&&steps[^1].Storey==sim.StopFloor,"retry took different path");
                for(int i=0;i<steps.Length;i++)Assert(FastStart.Same(steps[i],sim.Events[i]),"retry altered solver");
                total++;
                Debug.Log($"DROPIT LANDING shot={q.name} seed={witness.seed} x={witness.x:F3} metre={sim.Depth:F0} " +
                         $"genuine-below={q.below} receipt={game.Wallet!=null} active={game.Scene.ActiveRooms}/7");
            }
            // The currently authored Mixed24 catalog does not naturally
            // stop at index 22. Check its one-below math without staging
            // a fake contact to earn a native screenshot.
            var edge=LandingFrame.Choose(22,23,18,23,false,Fall.SlabY(22),Fall.Spacing,4d/3);
            Assert(edge.Valid&&edge.AuthoredBelow==1&&!edge.Technical,"one remaining authored storey guard");
            Debug.Log($"DROPIT PROOF PASS landing-view runs={total} actual 640x480 and 1440x900 camera projections supplied; receipts unchanged");
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Profiling;
using Debug=UnityEngine.Debug;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        // Observe an existing rare mount, never force a card into the campaign.
        // Called once in sample proofs only; no gameplay, prefab or RNG changes.
        static void CaptureArchiveCase(DropGame game,TowerStack trace,int rank)
        {
            var band=trace.Campaign.At(CampaignPhase.Archive);
            var card=BelowDeckCatalog.Compose(trace.Seed,true,rank-band.First,band.Last-band.First+1);
            int slot=Array.FindIndex(card.Mounts,p=>p.Mesh==CampaignArchiveRare.Original);
            var mounts=game.CampaignModels.At(rank);
            Assert(slot>=0&&mounts.Length==card.Mounts.Length,"archive evidence slot changed");
            var pose=card.Mounts[slot].Pose;var piece=mounts[slot].Source;
            Assert(mounts[slot].Position==new Vector3(pose.X,pose.Y,pose.Z),"archive case moved");
            var live=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            int visible=0;
            foreach(var filter in live)
            {
                if(filter.sharedMesh!=piece.Geometry||!filter.TryGetComponent<MeshRenderer>(out var renderer)||
                   !renderer.enabled)continue;
                Assert(filter.transform.localPosition==piece.Origin+mounts[slot].Position&&
                    renderer.sharedMaterials.Length==piece.Paint.Length,"archive case mount mismatch");
                visible++;
            }
            Assert(visible==1,"expected one active mounted archive case");
            uint indices=0;
            for(int i=0;i<piece.Geometry.subMeshCount;i++)indices+=piece.Geometry.GetIndexCount(i);
            Debug.Log($"DROPIT CAMPAIGN ARCHIVE WITNESS seed={trace.Seed} storey={rank+1} slot={slot} " +
                $"tris={indices/3} paints={piece.Paint.Length} visible={visible}");
            string label=$"Archive404-{trace.Seed}-{rank+1:000}";
            Capture(game,label,1440,900);
            Capture(game,label+"-compact",640,480);
        }

        static IEnumerator VerifyCampaign(DropGame game)
        {
            var f=game.Sim;
            var journey=f.Stack?.Campaign;
            Assert(game.CampaignPilot&&journey!=null&&game.CampaignModels!=null&&game.Skyline.CampaignReady&&
                game.Economy==null&&game.Wallet==null&&!game.UsesMixed&&game.Ending!=null,
                "cannot verify an incomplete/fallback render or a paid profile");
            Assert(game.CampaignProof&&game.Record.BestMetres==0&&!game.LandingViewPilot&&!game.Ending.HasOrbitalAtlas,
                "noncampaign mode/profile changed in this proof");

            var trace=f.Stack;
            bool compactStamps=Array.IndexOf(Environment.GetCommandLineArgs(),"-campaignPhasePop")>=0;
            var ground=journey.Ground;
            var core=journey.Core;
            Assert((game.CampaignMicro?trace.FloorCount==38:trace.FloorCount==CampaignFull.FloorCount)&&
                f.Depth==0&&f.Count==0&&f.LowestAuthoredFloor==core&&core>ground&&
                trace[ground].Material!=FloorMaterial.Terminal&&trace[core].Material==FloorMaterial.Terminal,
                "ground/catch/core semantics");
            Assert(game.StartCampaignIntroProof(),"real campaign intro could not mount on the release scene");
            Capture(game,"JourneyIntro-compact",640,480,()=>game.DriveCampaignIntroProof(0,false,false));
            Capture(game,"JourneyIntro-wide",1440,900,()=>game.DriveCampaignIntroProof(0,false,false));
            game.InputStep(Vector2.zero,space:true);
            Assert(f.State==Fall.Phase.Aiming&&f.Count==0&&f.Depth==0,
                "intro press also launched a real fall");
            game.DriveCampaignIntroProof(.016,true,true);
            for(int i=0;i<36;i++)game.DriveCampaignIntroProof(.085,false,true);
            game.InputStep(Vector2.zero,space:true);
            Assert(f.State==Fall.Phase.Aiming,"intro release was not fenced");
            game.DriveCampaignIntroProof(.017,false,false);
            Canvas.ForceUpdateCanvases();
            Assert(game.Controls.GuideRows<=12&&game.Controls.GuideRows>=10&&
                game.Controls.GuideStorey(game.Controls.GuideRows-1)==core&&game.Controls.GuideFits(),
                "campaign pre-drop schematic hides a genuine phase or core");
            Capture(game,"Journey00-roof-and-choices",640,480);
            var smashArgs=Environment.GetCommandLineArgs();
            int smashArg=Array.IndexOf(smashArgs,"-smashSample");
            if(smashArg>=0)
            {
                Assert(smashArg+1<smashArgs.Length,"expected left, right or miss");
                var check=VerifySmash(game,smashArgs[smashArg+1]);
                while(check.MoveNext())yield return check.Current;
                yield break;
            }
            ProfileFreeWorkshop();

            if(!game.DeveloperMass)
            {
                double x=-Fall.AimLimit;
                for(int l=0;l<TowerStack.Lanes;l++)
                {
                    double lane=TowerStack.LaneX(l);
                    if(trace.PredictStopFloor(lane)<ground){x=lane;break;}
                }
                game.Place(x);
                game.InputStep(Vector2.zero,space:true);
                FinishShallow(60);
                var miss=Snapshot(f);
                double depth=f.Depth,time=f.Time;
                Assert(game.LastCore==null&&f.StopFloor<ground&&!game.Ending.Blocking&&!game.Ending.HasOrbitalAtlas,
                    "upper failure fabricated a core result");
                Capture(game,"Journey01-fair-shallow-stop",640,480);
                var stoppedWorkshop=game.Workshop;
                Assert(stoppedWorkshop.TreeEntryVisible,"stopped result hides the existing workshop access");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
                Canvas.ForceUpdateCanvases();
                Assert(stoppedWorkshop.Visible&&stoppedWorkshop.VisibleTreeNodeCount==50&&!stoppedWorkshop.CanBuy&&
                    stoppedWorkshop.Fits(out _),"P from an actual stop did not open the same safe, readable full map");
                game.InputStep(Vector2.zero,retry:true,space:true); // stay on result under the modal
                EconomySame(f,miss,depth,time);
                Capture(game,"Workshop03-from-actual-stopped-result",640,480);
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back);
                Assert(!stoppedWorkshop.Visible&&stoppedWorkshop.TreeEntryVisible,"Back did not restore the original result");
                EconomySame(f,miss,depth,time);
                Debug.Log("DROPIT WORKSHOP: reopened from actual stopped result, input fenced and result unchanged");
                game.InputStep(Vector2.zero,retry:true);
                FinishShallow(30);
                EconomySame(f,miss,depth,time);
            }

            var cpu=new List<double>(4096);
            var ft=new FrameTiming[1];
            var gpu=new List<double>(128);
            ulong captured=0;
            int hot=0,parts=0;
            bool seenGap=false;
            long baseline=Profiler.GetTotalAllocatedMemoryLong(), top=baseline;
            game.Place(game.DeveloperMass?0:trace.CertifiedX);
            game.InputStep(Vector2.zero,space:true);
            bool sampleDecor=Array.IndexOf(Environment.GetCommandLineArgs(),"-campaignDecorSamples")>=0;
            var offices=sampleDecor?CampaignOffice.Plan(trace):Array.Empty<CampaignOffice.Kind>();
            int decorWitnessed=0,officeSeen=0,officeAfter=0;
            int rare=-1;
            if(sampleDecor&&journey.DetachedCore)
            {
                var archive=journey.At(CampaignPhase.Archive);
                int ordinal=BelowDeckCatalog.RareRank(trace.Seed,archive.Last-archive.First+1);
                if(ordinal>=0)rare=archive.First+ordinal;
            }
            bool rareSeen=false;
            int steps=0;
            // Keep each 120 Hz physics subdivision; the automation issues
            // six at a time for the several minute physical long route.
            double proofDt=game.CampaignMicro?1d/120:.05;
            int budget=(int)Math.Ceiling((40+f.MaxDepth*.35)/proofDt);
            while(f.State==Fall.Phase.Falling&&steps++<budget)
            {
                var stamp=Stopwatch.GetTimestamp();
                game.Step(proofDt);
                cpu.Add(1000d*(Stopwatch.GetTimestamp()-stamp)/Stopwatch.Frequency);
                hot=Math.Max(hot,game.Scene.ActiveRooms);
                parts=Math.Max(parts,game.Scene.CampaignParts);
                Assert(game.Scene.ActiveRooms<=7&&game.Scene.CampaignParts<=7*CampaignArt.PiecesPerLiveBay,
                       "real rendered hot pool exceeded its bound");
                if(f.State==Fall.Phase.Falling)
                {
                    if(journey.DetachedCore&&f.IsOpen(journey.CoreCeiling))
                    {
                        Assert(game.LastCore==null&&!game.Ending.Blocking&&!game.Journey.AtCore&&
                            game.Scene.HasStructuralSlab(journey.CoreCeiling)&&
                            game.Scene.HasFracturedSlab(journey.CoreCeiling)&&!game.Scene.HasStructuralSlab(core),
                            "a broken ceiling ended play or a rectangle obscured the true target");
                        if(!seenGap&&f.Bottom<Fall.SlabY(journey.CoreCeiling)-1.0&&
                            f.Bottom>journey.SurfaceY(core,f.X)+1.2)
                        {
                            seenGap=true;
                            Capture(game,"Journey09a-prorazeny-strop-a-zhave-jadro",1440,900);
                            if(compactStamps)Capture(game,"Journey09a-prorazeny-strop-a-zhave-jadro-compact",640,480);
                        }
                    }
                    int next=f.OpenedCount;
                    var phase=journey.PhaseAt(next);
                    ulong bit=1UL<<(int)phase;
                    if(sampleDecor&&f.Depth>Fall.DepthAt(Fall.SlabY(next))-3.2)
                    {
                        if(next==rare&&!rareSeen)
                        {
                            rareSeen=true;
                            CaptureArchiveCase(game,trace,next);
                        }
                        var variant=CampaignDecor.Choose(trace,next,true);
                        int key=1<<(int)variant.Type;
                        if(variant.Active&&(decorWitnessed&key)==0)
                        {
                            Assert(game.CampaignModels.VerifiedMount(next)==game.CampaignModels.HasDecor,
                                "planned decor sample disagrees with actual verified renderer");
                            decorWitnessed|=key;
                            Capture(game,$"Decor-{variant.Mesh}-{next+1:000}",1440,900);
                        }
                    }
                    if(sampleDecor&&(phase==CampaignPhase.Archive||phase==CampaignPhase.Plant)&&
                       (captured&bit)==0&&f.Depth>Fall.DepthAt(Fall.SlabY(next))-3.2)
                        Capture(game,$"JourneyPhase-{(int)phase:00}-{phase}-compact",640,480);
                    if(sampleDecor&&next<=offices.Length)
                    {
                        if(next<offices.Length&&f.Depth>Fall.DepthAt(Fall.SlabY(next))-3.2)
                            OfficeSample(next,"Before",ref officeSeen);
                        if(next>0&&f.Depth>Fall.DepthAt(Fall.SlabY(next-1))+1.35)
                            OfficeSample(next-1,"After",ref officeAfter);
                    }
                    if((captured&bit)==0&&f.Depth>Fall.DepthAt(Fall.SlabY(next))-3.2)
                    {
                        captured|=bit;
                        string frame=$"JourneyPhase-{(int)phase:00}-{phase}";
                        Capture(game,frame,1440,900);
                        if(compactStamps&&CampaignBackdropMotion.Major(phase))Capture(game,frame+"-compact",640,480);
                    }
                }
                if(steps%24==0&&f.State==Fall.Phase.Falling)
                {
                    top=Math.Max(top,Profiler.GetTotalAllocatedMemoryLong());
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    if(FrameTimingManager.GetLatestTimings(1,ft)!=0&&ft[0].gpuFrameTime>0&&
                       double.IsFinite(ft[0].gpuFrameTime))gpu.Add(ft[0].gpuFrameTime);
                }
            }
            Assert(f.State==Fall.Phase.Stopped&&f.StopFloor==core&&f.OpenedCount==core&&f.IsOpen(ground)&&
                !f.IsOpen(core)&&game.LastCore.HasValue&&game.Ending.Blocking&&game.Economy==null&&
                game.LastCore.Value.DebugOrProof&&game.Journey.AtCore&&!game.Journey.Milestones.Completed&&
                captured==((1UL<<10)-1),"missing authentic terminal lifecycle or presentation band");
            if(journey.DetachedCore)
            {
                var opened=f.Events[f.Count-2];var target=f.Events[f.Count-1];
                Assert(opened.Storey==journey.CoreCeiling&&opened.Open&&!opened.IsCoreTarget&&
                    target.IsCoreTarget&&target.Time-opened.Time>=.46&&
                    f.Bottom==journey.SurfaceY(core,f.X)&&seenGap,
                    "last slab and real target were not separate visible collision events");
                Debug.Log($"DROPIT CAMPAIGN terminal cap={opened.Storey} target={target.Storey} " +
                    $"solid gap={Fall.SlabY(journey.CoreCeiling)-f.Bottom:F3}m dt={target.Time-opened.Time:F3}s " +
                    $"x={f.X:F3} save=none");
            }
            if(sampleDecor)
            {
                Assert(rareSeen==(rare>=0),"missed the live evidence case");
                for(int rank=0;rank<journey.Count;rank++)
                    Assert(game.CampaignModels.VerifiedMount(rank)==
                        CampaignDecor.Choose(trace,rank,game.CampaignModels.HasDecor).Active,
                        "decor plan does not match verified mounts on the complete physical path");
                for(int rank=0;rank<offices.Length;rank++)
                    Assert(game.CampaignModels.VerifiedOffice(rank)==
                        (game.CampaignModels.HasMedia&&offices[rank]!=CampaignOffice.Kind.None),
                        "media room plan disagrees with verified live meshes");
                Debug.Log($"DROPIT CAMPAIGN MEDIA samples={officeSeen:x} after={officeAfter:x}");
                Debug.Log($"DROPIT CAMPAIGN DECOR CONTACTS {CampaignDecor.Signature(f):x16} samples={decorWitnessed:x}");
            }
            void OfficeSample(int rank,string beat,ref int mask)
            {
                var kind=offices[rank];
                int bit=1<<(int)kind;
                if(kind==CampaignOffice.Kind.None||(mask&bit)!=0)return;
                Assert(game.CampaignModels.VerifiedOffice(rank)==game.CampaignModels.HasMedia,
                    "planned media sample disagrees with live mount");
                mask|=bit;
                Capture(game,$"Office{beat}-{kind}-{rank+1:000}",1440,900);
            }
            var terminal=Snapshot(f);
            double t=f.Time,d=f.Depth;
            var beforeEndingStack=f.Stack;
            Assert(!game.NewLayout(),"end leaked a New Layout action");
            game.InputStep(Vector2.zero,retry:true,space:true);
            game.Place(0);
            game.Step(.2);
            EconomySame(f,terminal,d,t);
            Assert(ReferenceEquals(beforeEndingStack,f.Stack),"ended view touched real seed");
            bool quiet=Array.IndexOf(Environment.GetCommandLineArgs(),"-reducedMotion")>=0;
            double endAge=0;
            Advance(.30);
            Assert(game.Ending.Frame.Beat==EndingBeat.Contact&&game.Ending.Frame.Blast==0,
                "cinematic started with a blast instead of the real contact");
            Capture(game,"Journey10-real-core-impact",1440,900,()=>game.Ending.Drive(0,true,false));
            if(!quiet)
            {
                Advance(.86);
                Assert(game.Ending.Frame.Beat==EndingBeat.Eject&&game.Ending.Frame.Flight>0&&game.Ending.Frame.Blast==0,
                    "no styled washer launch before detonation");
                Capture(game,"Journey10a-washer-ejection",640,480,()=>game.Ending.Drive(0,true,false));
            }
            Advance(quiet?.86:1.76);
            var held=game.Ending.Frame;
            Assert(game.Ending.HasOrbitalAtlas&&held.Beat==EndingBeat.OrbitHold&&held.Blast==0&&
                held.Flight>.99&&held.Pullback>.99,
                "entire planet must be visible while the washer is outside and before the explosion");
            Capture(game,"Journey10b-intact-planet-wide",1440,900,()=>game.Ending.Drive(0,true,false));
            Capture(game,"Journey10b-intact-planet-compact",640,480,()=>game.Ending.Drive(0,true,false));
            Capture(game,"Journey10b-intact-planet-square",900,900,()=>game.Ending.Drive(0,true,false));
            if(!quiet)
            {
                Advance(2.35);
                Assert(game.Ending.Frame.Beat==EndingBeat.Detonation&&game.Ending.Frame.Blast>0,
                    "planet never detonated after the orbit hold");
                Capture(game,"Journey10c-planet-detonation",1440,900,()=>game.Ending.Drive(0,true,false));
                Capture(game,"Journey10c-planet-detonation-square",900,900,()=>game.Ending.Drive(0,true,false));
            }
            Advance(quiet?1.69:3.18);
            Assert(game.Ending.ButtonInteractive&&game.LastCore?.DepthMetres==d,
                "core story card can't return to the real result");
            Capture(game,"Journey11-core-finale-compact",640,480,()=>game.Ending.Drive(0,true,false));
            Capture(game,"Journey12-core-finale-wide",1440,900,()=>game.Ending.Drive(0,true,false));
            Capture(game,"Journey12a-core-finale-square",900,900,()=>game.Ending.Drive(0,true,false));
            game.Ending.Drive(.017,true,true,confirm:true);
            Assert(game.Ending.Blocking,"accept click also released the run");
            game.Ending.Drive(.017,true,false);
            game.ShowNormalAfterEnding();
            Assert(!game.Ending.Visible&&!game.Ending.Blocking,"ending leaked after fresh release");
            EconomySame(f,terminal,d,t);
            Capture(game,"Journey13-real-final-state",640,480);
            Assert(game.NewLayout()&&!ReferenceEquals(f.Stack,trace)&&game.LastCore==null&&
                f.Depth==0&&game.Scene.Clean&&!game.Ending.Visible,"new layout retained core, rubble, or Ending");
            cpu.Sort();gpu.Sort();
            string p95=cpu[Mathf.Min(cpu.Count-1,(int)(cpu.Count*.95))].ToString("F3");
            string gpuResult=gpu.Count>0?gpu[Mathf.Min(gpu.Count-1,(int)(gpu.Count*.95))].ToString("F3"):"not reported";
            Debug.Log($"DROPIT CAMPAIGN metrics mode={(game.DeveloperMass?"dev":"organic")} stepCPU-p95={p95}ms " +
                $"renderGPU-p95={gpuResult}ms GPU-samples={gpu.Count} nativeAllocatedStart={baseline} peakSample={top} " +
                $"hotBayPeak={hot}/7 activeBelowPartsPeak={parts}/{7*CampaignArt.PiecesPerLiveBay} dt={proofDt:F4}s");
            Debug.Log($"DROPIT PROOF PASS mode=campaign core={d:F0} ground={Fall.DepthAt(Fall.SlabY(ground)):F0} " +
                $"rooms={trace.FloorCount} phases={Convert.ToString((long)captured,2)} organic={!game.DeveloperMass} " +
                $"orbital=authored quiet={quiet} persisted=no");

            void Advance(double wanted)
            {
                while(endAge<wanted-1e-8)
                {
                    double step=Math.Min(.08,wanted-endAge);
                    Assert(game.Ending.Drive(step,true,false),"cinematic did not own its frame");
                    endAge+=step;
                }
            }

            void ProfileFreeWorkshop()
            {
                var graph=game.Workshop;
                Assert(game.Economy==null&&graph?.IsFullTree==true&&graph.TreeEntryVisible&&
                       WorkshopSkillCatalog.All.Length==50&&!graph.CanBuy,
                    "campaign tree is not read-only/authored");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
                Assert(graph.Visible,"actual keyboard entry P didn't open the map");
                Canvas.ForceUpdateCanvases();
                CheckComicFit("full map");
                Assert(graph.VisibleTreeNodeCount==50&&!graph.BranchOpen&&graph.BalanceText=="",
                    "read-only map must initially show fifty nodes and no made-up credits");
                Capture(game,"Workshop00-overview",640,480);
                Capture(game,"Workshop00-overview-wide",1440,900);
                game.InputStep(Vector2.zero);
                var hovered=graph.TreeNodeCentre(17);
                game.InputStep(hovered);
                Assert(graph.TreePreviewId==WorkshopDagChart.Node(17).Id&&graph.SelectedPartId==WorkshopDagChart.Node(0).Id&&
                    !graph.BranchOpen&&!graph.CanBuy,"hover stole keyboard selection, pinned or priced a skill");
                game.InputStep(hovered,workshop:WorkshopCommand.Right);
                Assert(graph.TreePreviewId==WorkshopDagChart.Node(1).Id&&graph.SelectedPartId==WorkshopDagChart.Node(1).Id,
                    "stationary hover hid the newly keyboard-focused skill");
                game.InputStep(hovered,workshop:WorkshopCommand.Down);
                Assert(graph.SelectedPartId==WorkshopDagChart.Node(11).Id,"Down did not focus the nearest node below");
                game.InputStep(hovered,workshop:WorkshopCommand.Confirm);
                Assert(graph.BranchOpen&&graph.VisibleTreeNodeCount==50&&!graph.CanBuy,"pinned inspector hid the map or invented an action");
                game.InputStep(hovered,workshop:WorkshopCommand.Back);
                Assert(!graph.BranchOpen&&graph.Visible&&graph.SelectedPartId==WorkshopDagChart.Node(11).Id,"Escape lost focus instead of unpinning the list");
                var seen=new HashSet<string>();
                for(int i=0;i<WorkshopDagChart.Count;i++)
                {
                    var n=WorkshopDagChart.Node(i);
                    Canvas.ForceUpdateCanvases();
                    game.InputStep(graph.TreeNodeCentre(i),press:true);
                    Assert(graph.BranchOpen&&!graph.CanBuy&&(game.Wallet==null&&graph.VisibleTreeNodeCount==50)&&
                        graph.SelectedPartId==n.Id&&graph.TreePreviewId==n.Id&&seen.Add(n.Id),
                        "actual map node missing, hidden, priced or acquired");
                    CheckComicFit(n.Id);
                    if(i==0)Capture(game,"Workshop01-pinned-first",640,480);
                    if(n.Id=="strike.mass_frame")
                    {
                        Capture(game,"Workshop02-pinned-mass",640,480);
                        Capture(game,"Workshop02-pinned-mass-wide",1440,900);
                    }
                    game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back);
                    Assert(!graph.BranchOpen&&graph.Visible&&f.State==Fall.Phase.Aiming&&f.Count==0&&f.Depth==0,
                        "closing the details lost the original modal or changed the visible run");
                }
                Assert(seen.Count==50,"not all maintained workshop nodes rendered pristinely in the actual game");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Next);
                Assert(graph.SelectedPartId==WorkshopDagChart.Node(0).Id&&graph.TreePreviewId==WorkshopDagChart.Node(0).Id,
                    "Tab does not wrap across all five lanes");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
                Assert(graph.BranchOpen&&graph.VisibleTreeNodeCount==50,"Enter didn't pin the selected part on the same map");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back);
                // Unlike an arrow above, Enter adopts the displayed preview.
                // Captures above changed the render dimensions. Measure the
                // live pointer target again instead of replaying stale pixels.
                Canvas.ForceUpdateCanvases();
                hovered=graph.TreeNodeCentre(17);
                game.InputStep(hovered);
                Assert(graph.TreePreviewId==WorkshopDagChart.Node(17).Id&&graph.SelectedPartId==WorkshopDagChart.Node(0).Id&&
                    !graph.BranchOpen,$"preview {graph.TreePreviewId} did not stay separate from keyboard cursor {graph.SelectedPartId}");
                game.InputStep(hovered,workshop:WorkshopCommand.Confirm);
                Assert(graph.SelectedPartId==WorkshopDagChart.Node(17).Id&&graph.TreePreviewId==graph.SelectedPartId&&
                    graph.BranchOpen&&!graph.CanBuy&&graph.VisibleTreeNodeCount==50,"Enter did not pin the displayed preview");
                game.InputStep(hovered,workshop:WorkshopCommand.Back);
                Assert(graph.Visible&&!graph.BranchOpen&&graph.SelectedPartId==WorkshopDagChart.Node(17).Id&&
                    game.Wallet==null&&f.State==Fall.Phase.Aiming&&f.Count==0&&f.Depth==0,
                    "Escape lost the adopted target or changed the run");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
                Assert(!graph.Visible&&graph.TreeEntryVisible,"tree didn't return to the same plain game state");
                Canvas.ForceUpdateCanvases();
                game.InputStep(graph.TreeEntryCentre,press:true);
                Assert(graph.Visible&&f.State==Fall.Phase.Aiming,"actual visible link leaked into release");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
                Assert(!graph.Visible&&f.Depth==0&&f.Count==0&&!graph.CanBuy,"tree created an action in read-only campaign");
                Debug.Log("DROPIT WORKSHOP: fifty simultaneous targets, pointer/keyboard inspection, text fit and read-only return checked");
                void CheckComicFit(string page)
                {
                    Canvas.ForceUpdateCanvases();
                    Assert(graph.Fits(out string detail),$"workshop typography {page}: {detail}");
                }
            }

            void FinishShallow(int hz)
            {
                for(int n=0;n<Math.Ceiling((40+f.MaxDepth*.35)*hz)&&f.State==Fall.Phase.Falling;n++)game.Step(1d/hz);
                Assert(f.State==Fall.Phase.Stopped&&f.Bottom>=Fall.SlabY(core)&&
                    f.StopFloor<ground&&!game.Ending.Blocking,"true early stop never happened");
            }
        }
    }
}

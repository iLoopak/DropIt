using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static void SettleMixedEconomy(DropGame game,int stop,int slabs,int fixtures,int warmup,int risk,int target)
        {
            FinishMixed(game,60,false,sampleViews:false);
            var fall=game.Sim;
            var flow=game.Economy;
            var r=flow.Profile.Receipt;
            Assert(flow.LastFinish==EconomyFinish.Paid&&fall.StopFloor==stop&&
                fall.Depth==InsightGates.DepthAt(stop)&&!fall.Events[fall.Count-1].Open&&
                fall.OpenedCount==stop&&r.Slabs==slabs&&r.Fixtures==fixtures&&r.Warmup==warmup&&
                r.Risk==risk&&r.Catch==target&&r.Credited==slabs+fixtures+warmup+risk+target,
                $"Mixed24 actual stop/receipt differs: stop {fall.StopFloor}/{stop}, " +
                $"slabs {r.Slabs}/{slabs}, kit {r.Fixtures}/{fixtures}, milestones {r.Warmup}/{r.Risk}/{r.Catch}");
        }

        static IEnumerator VerifyMixedEconomy(DropGame game)
        {
            var fall=game.Sim;
            var flow=game.Economy;
            var hud=game.Wallet;
            if(game.EconomyAccess==EconomyMode.Off)
            {
                Assert(flow==null&&hud==null&&game.Workshop==null,"excluded Mixed24 opened an account");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
                game.InputStep(Vector2.zero,space:true);
                for(int steps=0;steps<4800&&fall.State==Fall.Phase.Falling;steps++)game.Step(1d/60);
                Assert(fall.State==Fall.Phase.Stopped&&game.Economy==null,
                    "excluded Mixed24 enrolled after a drop or never stopped");
                Debug.Log($"DROPIT PROOF PASS mode=mixed-economy-excluded mixed={game.UsesMixed} dev={game.DeveloperMass} depth={fall.Depth:0.##} payouts=0");
                yield break;
            }
            Assert(game.EconomyAccess==EconomyMode.TestMemory&&flow!=null&&hud!=null&&game.Workshop!=null&&
                flow.Available&&flow.Profile.Revision==0&&!game.DeveloperMass&&game.UsesMixed&&
                UpperTower.IsMixed(fall.Stack)&&fall.MaxDepth==144,"mixed economy proof didn't load clean production Mixed24");
            bool bands=game.EconomyPlan==EconomyPricing.Mixed24BandsV3;
            string policy=bands?"bands":"flat";
            Assert(hud.AccountText==(bands?"24P / PÁSMA":"24P / JEDNOTNĚ"),"no visible A/B mode label");

            // X=0 is deliberately very different in the two published starter
            // layouts. These fixed non-boosted witnesses were measured before
            // changing the rates. They are not a modification to live seeds.
            Assert(game.SeedForProof(41),"native low witness seed");
            game.Place(0);
            if(game.Controls.InkPilot)
            {
                Canvas.ForceUpdateCanvases();
                Assert(game.Controls.InkGlyphs&&game.Controls.GuideFits()&&!game.Controls.InkMotionActive,
                    "Ink title glyphs or resting aim guide");
                Assert(game.Controls.InkBounds(out string why),$"Ink aim bounds: {why}");
                bool shake=game.Scene.Shake,freeze=fall.HitPause;
                foreach(var option in new[]{Hud.Action.Shake,Hud.Action.Freeze})
                {
                    var centre=game.Controls.Centre(option);
                    Assert(game.Controls.Click(centre)==option,"Ink stock option is not a real hit target");
                    game.InputStep(centre,press:true);
                }
                Assert(shake!=game.Scene.Shake&&freeze!=fall.HitPause&&fall.State==Fall.Phase.Aiming,
                    "Ink option press launched a run or failed to toggle");
                game.InputStep(Vector2.zero,shake:true);
                game.InputStep(Vector2.zero,freeze:true);
                Assert(shake==game.Scene.Shake&&freeze==fall.HitPause,"Ink options lost the F1/F2 routes");
                game.Step(0);
                Capture(game,"Ink01-actual-aim",Screen.width,Screen.height);
            }
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
            Assert(game.Workshop.Visible&&!game.Workshop.CanBuy,"first-run gate skipped");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back);
            game.InputStep(Vector2.zero,space:true);
            SettleMixedEconomy(game,2,0,0,8,0,0);
            var sameShort=Snapshot(fall);
            double shortTime=fall.Time;
            Assert(flow.Profile.Balance==8&&flow.CanBuy,"no useful buy after true first bonus");
            yield return new WaitForSecondsRealtime(.26f);
            game.Step(0);
            EconomyFit(hud);
            Capture(game,$"M24-{policy}-18m-first",Screen.width,Screen.height);
            game.InputStep(hud.WorkshopCentre,press:true);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Left);
            Assert(!game.Workshop.BranchOpen&&!game.Workshop.CanBuy&&flow.Profile.Balance==8,
                "Mixed24 overview became a purchase");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            yield return null;
            WorkshopFit(game.Workshop);
            Assert(game.Workshop.BranchOpen&&game.Workshop.CanBuy&&game.Workshop.SelectedPartId=="read.prusvit",
                "Průsvit not offered in its part sheet");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Down);
            Assert(game.Workshop.SelectedPartId=="read.support"&&!game.Workshop.CanBuy,"preview offered Mixed24 price");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            Assert(flow.Profile.Balance==8&&!flow.Profile.Insight,"Mixed24 preview spent Cr");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Up);
            Capture(game,$"M24-{policy}-Dílna-list-8Cr",Screen.width,Screen.height);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            Assert(flow.Profile.Insight&&flow.Profile.Balance==0&&!game.Workshop.CanBuy,"paid purchase !=8 Cr");
            long revision=flow.Profile.Revision;
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            Assert(flow.Profile.Revision==revision,"duplicate purchase wrote credits");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back,retry:true);
            Assert(fall.State==Fall.Phase.Stopped&&game.Workshop.Visible&&!game.Workshop.BranchOpen&&
                game.Workshop.Selected==WorkshopNode.Insight,"first Back didn't focus the branch");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back,retry:true);
            Assert(fall.State==Fall.Phase.Stopped&&!game.Workshop.Visible,"Back leaked Retry");
            game.InputStep(Vector2.zero,retry:true);
            SettleMixedEconomy(game,2,0,0,0,0,0);
            EconomySame(fall,sameShort,18,shortTime);
            Assert(flow.Profile.Balance==0,"warm-up Retry minted credits");
            Debug.Log($"DROPIT MIXED ECONOMY plan={policy} seed=41 depth=18 Cr=0 slabs=0 fixtures=0 first=8 trace={ImpactFingerprint(fall):x16}");

            foreach(var route in new[]{(seed:41u,x:-1.2,stop:13,structure:bands?52:44,kit:8),
                (seed:42u,x:0d,stop:21,structure:bands?115:76,kit:bands?17:14),
                (seed:42u,x:-2.75,stop:23,structure:bands?133:84,kit:bands?7:6)})
            {
                Assert(game.SeedForProof(route.seed),"native pricing witness seed");
                game.Place(route.x);
                EconomyFit(hud);
                if(route.stop==23)
                {
                    var before=flow.Profile;
                    game.InputStep(Vector2.zero,space:true);
                    for(int frame=0;frame<900&&fall.State==Fall.Phase.Falling&&fall.OpenedCount<4;frame++)game.Step(1d/60);
                    Assert(fall.State==Fall.Phase.Falling&&fall.OpenedCount==4&&flow.Profile.Revision==before.Revision,
                        "early/uncommitted progress or missing abort witness");
                    game.CancelEconomy();
                    FinishMixed(game,60,false,sampleViews:false);
                    Assert(fall.StopFloor==23&&flow.Profile.Revision==before.Revision&&!flow.Profile.Catch,
                        "aborted attempt paid or advanced the catch");
                    game.InputStep(Vector2.zero,retry:true);
                }
                else game.InputStep(Vector2.zero,space:true);
                SettleMixedEconomy(game,route.stop,route.structure,route.kit,0,route.stop==13?6:0,route.stop==23?6:0);
                var beforeRetry=Snapshot(fall);
                double previous=fall.Time, depth=fall.Depth;
                var first=flow.Profile.Receipt;
                game.InputStep(Vector2.zero,retry:true);
                SettleMixedEconomy(game,route.stop,route.structure,route.kit,0,0,0);
                EconomySame(fall,beforeRetry,depth,previous);
                yield return new WaitForSecondsRealtime(.26f);
                game.Step(0);
                EconomyFit(hud);
                var r=flow.Profile.Receipt;
                Assert(hud.ReceiptVisible&&hud.Headline==ReceiptTypography.Added(r.Credited),
                    "actual weighted three-digit subtotal absent from receipt");
                if(route.stop==23&&game.Controls.InkPilot)
                {
                    Canvas.ForceUpdateCanvases();
                    Assert(game.Controls.InkBounds(out string why),$"Ink receipt bounds: {why}");
                    var retry=game.Controls.Centre(Hud.Action.Retry);
                    var aim=game.Controls.Centre(Hud.Action.Aim);
                    var reroll=game.Controls.Centre(Hud.Action.NewLayout);
                    Assert(game.Controls.Click(retry)==Hud.Action.Retry&&game.Controls.Click(aim)==Hud.Action.Aim&&
                        game.Controls.Click(reroll)==Hud.Action.NewLayout&&
                        !hud.Consume(retry,out _)&&!hud.Consume(aim,out _)&&!hud.Consume(reroll,out _),
                        "Ink has a moved, obstructed, or duplicate HUD action");
                    bool quiet=Array.IndexOf(Environment.GetCommandLineArgs(),"-reducedMotion")>=0;
                    Assert(game.Controls.InkMotionActive==(!quiet&&game.Scene.Shake),"Ink reduced-motion policy");
                    Capture(game,"Ink02-actual-receipt",Screen.width,Screen.height);
                    game.Step(.42);
                    Assert(!game.Controls.InkMotionActive&&hud.ReceiptVisible&&hud.Headline==ReceiptTypography.Added(r.Credited),
                        "Ink effects never settled or changed receipt");
                    Capture(game,"Ink03-settled-receipt",Screen.width,Screen.height);
                }
                Capture(game,$"M24-{policy}-{depth:0}m",Screen.width,Screen.height);
                if(route.stop==23)Capture(game,$"M24-{policy}-144m-wide",1440,900);
                Debug.Log($"DROPIT MIXED ECONOMY plan={policy} seed={route.seed} depth={depth:0} Cr={r.Credited} slabs={r.Slabs} fixtures={r.Fixtures} first={first.Credited} trace={ImpactFingerprint(fall):x16}");
            }
            var stamped=flow.Profile;
            Assert(game.NewLayout()&&UpperTower.IsMixed(fall.Stack)&&
                flow.Profile.Revision==stamped.Revision&&flow.Profile.Balance==stamped.Balance,
                "reroll modified balance or economy profile forced another recipe");
            VerifyMixedEconomyDisk(game.Availability);
            Debug.Log($"DROPIT PROOF PASS mode=mixed-economy-{policy} floors=24 18/84/132/144m actualReceipt=true cancel=0 purchase=8 repeatParity=true store=memory {Screen.width}x{Screen.height}");
        }

        static void VerifyMixedEconomyDisk(ulong assets)
        {
            string path=Path.Combine(directory,"file-mixed24-"+Guid.NewGuid().ToString("N"));
            var oldLayout=UpperTower.Compose(42,UpperProfile.Trial12,assets,true,true,true,true);
            var mixed=UpperTower.Compose(42,UpperProfile.Mixed24,assets,true,true,true,true);
            var sources=new[]{
                (EconomyPricing.FlatV1,EconomyFile.Filename,oldLayout,60),
                (EconomyPricing.Trial12BandsV2,EconomyFile.Trial12BandsFilename,oldLayout,78),
                (EconomyPricing.Mixed24FlatV3,EconomyFile.Mixed24FlatFilename,mixed,110),
                (EconomyPricing.Mixed24BandsV3,EconomyFile.Mixed24BandsFilename,mixed,160)
            };
            var accounts=new string[sources.Length];
            for(int i=0;i<sources.Length;i++)
            {
                var (price,name,tower,first)=sources[i];
                var book=new EconomyFlow(new EconomyFile(path,price),price);
                Assert(book.Available&&book.Profile.Revision==0&&!book.Profile.Insight,
                    "creating the next variant found another profile instead");
                var f=new Fall();
                f.SetStack(tower,allowPickup:true);
                f.Aim(-2.75);
                f.Release();
                book.Begin(f);
                f.Contact+=h=>book.Contact(f,h);
                for(int frame=0;frame<4800&&f.State==Fall.Phase.Falling;frame++)f.Tick(1d/60);
                Assert(f.State==Fall.Phase.Stopped&&f.StopFloor==tower.LowestAuthoredFloor&&!f.Events[f.Count-1].Open&&
                    book.Finish(f)==EconomyFinish.Paid&&book.Profile.Balance==first,
                    "Unity disk probe actual fall did not settle with its own pricing");
                Assert(book.BuyInsight()==EconomyPurchase.Bought,"Unity disk probe could not replace after purchase");
                var reopened=new EconomyFlow(new EconomyFile(path,price),price);
                Assert(reopened.Available&&reopened.Profile.Balance==first-8&&reopened.Profile.Insight&&
                    reopened.Profile.Receipt.Slabs==(i==3?133:i==2?84:i==1?54:36)&&
                    reopened.Profile.Receipt.Fixtures==(i==3?7:i==2?6:4),
                    "Unity disk probe reopened a different subtotal or balance");
                accounts[i]=File.ReadAllText(Path.Combine(path,name));
            }
            for(int i=0;i<sources.Length;i++)
            {
                var (price,name,_,_)=sources[i];
                string rejected=Path.Combine(path,"wrong-schema-"+i);
                Directory.CreateDirectory(rejected);
                string target=Path.Combine(rejected,name);
                for(int j=0;j<sources.Length;j++)
                {
                    if(i==j)continue;
                    File.WriteAllText(target,accounts[j]);
                    Assert(!new EconomyFile(rejected,price).TryLoad(out _)&&File.ReadAllText(target)==accounts[j],
                        "foreign economy schema accepted or silently overwritten");
                }
                Assert(File.ReadAllText(Path.Combine(path,name))==accounts[i],"other pilot modified an existing account");
            }
            Debug.Log("DROPIT MIXED ECONOMY disk=4-isolated-schema slots=12+24 133-slab/7-fixture v3 reload=verified cross-load=blocked writes=not-player");
        }
    }
}

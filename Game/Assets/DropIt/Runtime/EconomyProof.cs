using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static Fall Trial(TowerStack tower,double x)
        {
            var fall=new Fall();
            fall.SetStack(tower,allowPickup:true);
            fall.Aim(x);
            fall.Release();
            fall.Tick(20);
            return fall;
        }
        static void EconomySame(Fall fall,Fall.Impact[] expected,double depth,double t)
        {
            Assert(fall.Count==expected.Length&&fall.Depth==depth&&fall.Time==t,
                "Průsvit changed number of contacts, time or depth");
            for(int i=0;i<fall.Count;i++)
            {
                var a=fall.Events[i];var b=expected[i];
                Assert(a.X==b.X&&a.Floor==b.Floor&&a.Storey==b.Storey&&a.Speed==b.Speed&&
                    a.Time==b.Time&&a.Resistance==b.Resistance&&a.Open==b.Open&&a.Boosted==b.Boosted&&
                    a.Bypassed==b.Bypassed,"Průsvit changed actual player contact "+i);
            }
        }
        static Fall.Impact[] Snapshot(Fall fall)
        {
            var copy=new Fall.Impact[fall.Count];
            Array.Copy(fall.Events,copy,fall.Count);
            return copy;
        }
        static void EconomyFit(EconomyView view)
        {
            Canvas.ForceUpdateCanvases();
            Assert(view.Fits(out var detail),"Economy card out of bounds at "+Screen.width+"x"+Screen.height+": "+detail);
        }

        // A separate portable profile exercises the same file code under
        // Unity Mono, but never reads/copies the participant's actual wallet.
        static void VerifyEconomyDisk()
        {
            string path=Path.Combine(directory,"file-proof-"+Guid.NewGuid().ToString("N"));
            var store=new EconomyFile(path);
            var ledger=new RunEconomy(store);
            Assert(ledger.Available&&ledger.Profile.Balance==0&&!Directory.Exists(path),"isolated store not empty");
            long run=ledger.Begin(11,2);
            ledger.Observe(run,0,EconomySurface.Slab,true,false);
            ledger.Observe(run,1,EconomySurface.Slab,true,false);
            ledger.Observe(run,2,EconomySurface.Slab,false,false);
            Assert(ledger.Finish(run,2,EconomySurface.Slab)==EconomyFinish.Paid,"native file create");
            ledger=new RunEconomy(new EconomyFile(path));
            Assert(ledger.Profile.Balance==8&&ledger.BuyInsight()==EconomyPurchase.Bought,"native file replace");
            var reloaded=new RunEconomy(new EconomyFile(path));
            Assert(reloaded.Profile.Balance==0&&reloaded.Profile.Insight&&
                reloaded.Finish(run,2,EconomySurface.Slab)==EconomyFinish.Duplicate,
                "native file reloaded half a transaction");
            Debug.Log("DROPIT ECONOMY storage=native-isolated-create-replace-reload profile=not-player");
        }

        static IEnumerator VerifyEconomy(DropGame game)
        {
            var option=game.EconomyAccess;
            var flow=game.Economy;
            var hud=game.Wallet;
            var fall=game.Sim;
            if(option==EconomyMode.Off)
            {
                Assert(flow==null&&hud==null,"Excluded launch opened the ledger");
                game.InputStep(Vector2.zero,space:true);
                RunStack(game,60);
                Assert(fall.State==Fall.Phase.Stopped&&game.Economy==null,
                    "Excluded launch enrolled after a drop");
                Debug.Log($"DROPIT PROOF PASS mode=economy-excluded dev={game.DeveloperMass} depth={fall.Depth:0.##} payouts=0");
                yield break;
            }
            Assert(option==EconomyMode.TestMemory&&flow!=null&&hud!=null&&
                flow.Profile.Revision==0&&!flow.Profile.Insight&&flow.Profile.Balance==0,
                "Economy proof must start with a clean memory-only account");
            Assert(game.UsesUpper&&fall.Stack.FloorCount==12&&!game.DeveloperMass,"wrong economy tower");
            VerifyEconomyDisk();

            // Find an actual generator seed with an unpaid warm-up-only route.
            // No fake collision or change to the deck/fixture layout.
            TowerStack tower=null;
            double shortX=double.NaN,betterX=double.NaN;
            for(uint seed=0;seed<64;seed++)
            {
                Assert(game.SeedForProof(seed),"cannot load an isolated probe seed");
                var layout=fall.Stack;
                var gates=InsightGates.Read(layout);
                if(gates.First!=2)continue;
                double miss=double.NaN,better=double.NaN;
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                {
                    double x=TowerStack.LaneX(lane);
                    var check=Trial(layout,x);
                    if(check.StopFloor==gates.First&&check.OpenedCount==2&&!layout[2].TouchesFixture(x))miss=x;
                    if(check.StopFloor>gates.First+1&&check.StopFloor<layout.LowestAuthoredFloor)better=x;
                }
                if(double.IsNaN(miss)||double.IsNaN(better))continue;
                tower=layout;shortX=miss;betterX=better;break;
            }
            Assert(tower!=null,"missing real short and longer routes");
            game.Place(shortX);
            game.InputStep(Vector2.zero,buyInsight:true);
            Assert(!flow.Profile.Insight&&fall.State==Fall.Phase.Aiming&&flow.Profile.Balance==0,
                "purchase before receipt changed the run");
            EconomyFit(hud);
            Capture(game,"Eco00-pred-prvnim-padem",Screen.width,Screen.height);
            game.InputStep(Vector2.zero,space:true);
            RunStack(game,60);
            var baseline=Snapshot(fall);
            double shortTime=fall.Time,shortDepth=fall.Depth;
            var r=flow.Profile.Receipt;
            Assert(flow.LastFinish==EconomyFinish.Paid&&r.Slabs==0&&r.Fixtures==0&&r.Warmup==8&&
                r.Credited==8&&flow.Profile.Balance==8&&flow.CanBuy&&fall.OpenedCount==2&&
                hud.Headline.Contains("+8")&&hud.BalanceText=="8 Cr","warm-up-only receipt");
            EconomyFit(hud);
            Capture(game,"Eco01-prvni-vyplata",Screen.width,Screen.height);
            Debug.Log($"DROPIT ECONOMY seed={tower.Seed} short_x={shortX:0.0} stop={fall.StopFloor} m={shortDepth:0.##} slabs={r.Slabs} fixtures={r.Fixtures} warmup={r.Warmup} credit={r.Credited}");

            var buyAt=hud.BuyCentre;
            Assert(hud.Consume(buyAt,out var hit)&&hit,"buy button cannot be hit");
            game.InputStep(buyAt,press:true);
            game.InputStep(buyAt,up:true);
            Assert(flow.Profile.Insight&&flow.Profile.Balance==0&&fall.State==Fall.Phase.Stopped&&
                flow.BuyInsight()==EconomyPurchase.Owned,"purchase must cost 8 and cannot silently release");
            int revision=(int)flow.Profile.Revision;
            game.InputStep(Vector2.zero,buyInsight:true);
            Assert(flow.Profile.Revision==revision,"duplicate purchase wrote a transaction");
            EconomySame(fall,baseline,shortDepth,shortTime);
            // Exact retry via the same command path as R.
            game.InputStep(Vector2.zero,retry:true);
            Assert(fall.State==Fall.Phase.Falling&&fall.AimX==shortX,"receipt blocked instant retry");
            RunStack(game,60);
            EconomySame(fall,baseline,shortDepth,shortTime);
            Assert(flow.Profile.Receipt.Warmup==0&&flow.Profile.Receipt.Credited==0&&
                flow.Profile.Balance==0&&hud.Headline.Contains("+0"),"retried warm-up paid twice");

            game.Place(shortX);
            EconomyFit(hud);
            Assert(hud.FirstGate.Contains("Mimo spáru"),"first gate falsely aligned");
            Capture(game,"Eco02-mimo-sparu",Screen.width,Screen.height);
            game.Place(tower.CertifiedX);
            EconomyFit(hud);
            Assert(hud.FirstGate.Contains("Ve spáře")&&hud.SecondGate.Contains("Ve spáře"),"read-only gate readout");
            Capture(game,"Eco03-ve-spare",Screen.width,Screen.height);
            game.Place(betterX);
            game.InputStep(Vector2.zero,space:true);
            RunStack(game,60);
            r=flow.Profile.Receipt;
            Assert(fall.Depth>shortDepth&&r.Risk==6&&r.Catch==0&&r.Warmup==0&&r.Slabs>=4&&
                r.Credited==r.Slabs+r.Fixtures+6&&flow.Profile.Balance==r.Credited,
                "better route must pay for opened slabs plus first actual braced breakthrough");
            EconomyFit(hud);
            Capture(game,"Eco04-delsi-pad",Screen.width,Screen.height);
            Debug.Log($"DROPIT ECONOMY seed={tower.Seed} longer_x={betterX:0.0} stop={fall.StopFloor} m={fall.Depth:0.##} slabs={r.Slabs} fixtures={r.Fixtures} risk={r.Risk} credit={r.Credited}");

            game.Place(tower.CertifiedX);
            var saved=flow.Profile;
            game.InputStep(Vector2.zero,space:true);
            int i=0;
            while(fall.State==Fall.Phase.Falling&&fall.OpenedCount<4&&i++<900)game.Step(1d/60);
            Assert(fall.State==Fall.Phase.Falling&&fall.OpenedCount==4&&flow.Profile.Revision==saved.Revision,
                "Abort proof didn't reach legitimate structural outcomes");
            game.CancelEconomy(); // same cancellation as Escape/scene exit, no Quit in the proof
            RunStack(game,60);
            Assert(fall.StopFloor==fall.LowestAuthoredFloor&&flow.Profile.Revision==saved.Revision&&
                flow.Profile.Balance==saved.Balance&&!flow.Profile.Catch,"aborted tower paid at rest");

            game.InputStep(Vector2.zero,retry:true);
            RunStack(game,60);
            r=flow.Profile.Receipt;
            Assert(fall.StopFloor==fall.LowestAuthoredFloor&&!fall.Events[fall.Count-1].Open&&
                r.Catch==6&&r.Risk==0&&r.Slabs==4*(fall.OpenedCount-2)&&
                r.Credited==r.Slabs+r.Fixtures+6,"catch paid like an opened slab");
            double catchTime=fall.Time,catchDepth=fall.Depth;
            var catched=Snapshot(fall);
            Debug.Log($"DROPIT ECONOMY seed={tower.Seed} catch_m={catchDepth:0.##} slabs={r.Slabs} fixtures={r.Fixtures} target={r.Catch} credit={r.Credited}");
            game.InputStep(Vector2.zero,retry:true);
            RunStack(game,60);
            EconomySame(fall,catched,catchDepth,catchTime);
            Assert(flow.Profile.Receipt.Catch==0&&flow.Profile.Receipt.Credited==r.Credited-6,
                "target milestone paid on repeat");
            EconomyFit(hud);
            Capture(game,"Eco05-zachyt-repeat",Screen.width,Screen.height);
            // Wide offscreen proof is deliberately last, as that render
            // changes the camera pixel projection relative to default input.
            Capture(game,"Eco05-zachyt-repeat-wide",1440,900);
            saved=flow.Profile;
            game.NewLayout();
            Assert(flow.Profile.Revision==saved.Revision&&flow.Profile.Balance==saved.Balance,
                "reroll minted or lost Cr");
            Debug.Log($"DROPIT PROOF PASS mode=economy seed={tower.Seed} receipt=8/0/deeper/target/target-repeat bypass=excluded abort=0 purchase=8 parity=true store=memory {Screen.width}x{Screen.height}");
        }
    }
}

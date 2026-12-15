using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static Fall Trial(TowerStack tower,double x,EconomyFlow flow=null)
        {
            var fall=new Fall();
            fall.SetStack(tower,allowPickup:true);
            fall.Aim(x);
            if(flow!=null)fall.Contact+=i=>flow.Contact(fall,i);
            fall.Release();
            flow?.Begin(fall);
            fall.Tick(20);
            if(flow!=null)Assert(flow.Finish(fall)==EconomyFinish.Paid,"actual save probe did not settle");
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

        static void WorkshopFit(WorkshopView view)
        {
            Canvas.ForceUpdateCanvases();
            Assert(view.Visible,"workshop not visible");
            Assert(view.Fits(out var detail),"workshop outside "+Screen.width+"x"+Screen.height+": "+detail);
        }

        // A separate portable profile exercises the same file code under
        // Unity Mono, but never reads/copies the participant's actual wallet.
        static void VerifyEconomyDisk(ulong assets)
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
            var flatPath=Path.Combine(path,EconomyFile.Filename);
            var flatData=File.ReadAllText(flatPath);
            var trial=EconomyFile.OpenBandedTrial(path);
            Assert(trial.Available&&trial.Profile.Balance==0&&!trial.Profile.Insight,
                "v2 loaded an existing v1 purchase");
            var tower=UpperTower.Compose(42,UpperProfile.Trial12,assets,true,true,true,true);
            var first=Trial(tower,-2.75,trial);
            var near=Trial(tower,-.40,trial);
            var banded=EconomyFile.OpenBandedTrial(path);
            var r=banded.Profile.Receipt;
            Assert(first.StopFloor==11&&near.StopFloor==9&&banded.Available&&banded.Profile.Balance==127&&
                r.Credited==49&&r.Fixtures==13&&r.Bonus==0&&File.ReadAllText(flatPath)==flatData,
                "v2 could not reload an authentic odd receipt without editing v1");
            var bPath=Path.Combine(path,EconomyFile.Trial12BandsFilename);
            var validBand=File.ReadAllText(bPath);
            var rejected=Path.Combine(path,"wrong-schema");
            Directory.CreateDirectory(rejected);
            File.WriteAllText(Path.Combine(rejected,EconomyFile.Filename),validBand);
            File.WriteAllText(Path.Combine(rejected,EconomyFile.Trial12BandsFilename),flatData);
            Assert(!new EconomyFile(rejected).TryLoad(out _)&&!EconomyFile.OpenBandedTrial(rejected).Available,
                "one pricing schema accepted the other account");
            Assert(!new EconomyFile(rejected).TryLoad(out _)&&File.ReadAllText(flatPath)==flatData&&
                File.ReadAllText(bPath)==validBand,"schema failure altered a valid profile");
            Debug.Log("DROPIT ECONOMY storage=native-isolated-create-replace-reload profiles=v1+v2 odd-fixtures=13 cross-schema=blocked profile=not-player");
        }

        // Repeatable credits only; the parent proof has already exercised all
        // three one-time milestones. These are native DropGame InputStep and
        // swept callbacks, not a pure ledger fed with assumed encounters.
        static IEnumerator VerifyRepeatableBands(DropGame game)
        {
            var fall=game.Sim;
            var flow=game.Economy;
            bool bands=game.EconomyPlan==EconomyPricing.Trial12BandsV2;
            string policy=bands?"bands":"flat";
            Assert(flow.Profile.Warmup&&flow.Profile.Risk&&flow.Profile.Catch,"missing A/B warm account");
            foreach(var route in new[]{(x:-.40,depth:60,slabs:bands?36:28,fixtures:bands?13:12),
                (x:-2.75,depth:72,slabs:bands?54:36,fixtures:4)})
            {
                Assert(game.SeedForProof(42),"native A/B seed not installed");
                game.Place(route.x);
                game.InputStep(Vector2.zero,space:true);
                RunStack(game,60);
                var r=flow.Profile.Receipt;
                Assert(game.Contacts==fall.Count&&fall.Depth==route.depth&&r.Bonus==0&&
                    r.Slabs==route.slabs&&r.Fixtures==route.fixtures&&r.Credited==r.Slabs+r.Fixtures,
                    "seed42 actual callbacks or repeatable payout drift at "+route.depth);
                var events=Snapshot(fall);
                var t=fall.Time;
                yield return new WaitForSecondsRealtime(.26f);
                game.Step(0);
                EconomyFit(game.Wallet);
                Assert(game.Wallet.ReceiptVisible&&game.Wallet.Headline==ReceiptTypography.Added(r.Credited),
                    "receipt doesn't show actual rank-aware credits");
                Capture(game,$"Bands-{policy}-{route.depth}m",Screen.width,Screen.height);
                game.InputStep(Vector2.zero,retry:true);
                RunStack(game,60);
                EconomySame(fall,events,route.depth,t);
                Assert(flow.Profile.Receipt.Bonus==0&&flow.Profile.Receipt.Credited==r.Credited,
                    "same real payout can't be repeated fairly");
                Debug.Log($"DROPIT BANDS plan={policy} seed=42 depth={route.depth} Cr={r.Credited} slabs={r.Slabs} fixtures={r.Fixtures} bonus={r.Bonus} trace={ImpactFingerprint(fall):x16} contacts={fall.Count}");
            }
            Assert(game.SeedForProof(1728862910u),"zero-repeat witness not installed");
            game.Place(0);
            game.InputStep(Vector2.zero,space:true);
            RunStack(game,60);
            int balance=flow.Profile.Balance;
            var first=flow.Profile.Receipt;
            game.InputStep(Vector2.zero,retry:true);
            RunStack(game,60);
            Assert(fall.Depth==18&&first.Credited==0&&flow.Profile.Receipt.Credited==0&&
                flow.Profile.Balance==balance&&flow.Profile.Receipt.Attempt>first.Attempt,
                "a warm-up-only repeat minted credits");
            EconomyFit(game.Wallet);
            Assert(game.Wallet.Headline==ReceiptTypography.Added(0),"zero receipt missing");
            Debug.Log($"DROPIT BANDS plan={policy} seed=1728862910 depth=18 Cr=0 retry=0 trace={ImpactFingerprint(fall):x16}");
        }
        // Two separate players must match the bits of the same sweep.
        static ulong ImpactFingerprint(Fall fall)
        {
            ulong h=14695981039346656037UL;
            void Add(long n)=>h=unchecked((h^(ulong)n)*1099511628211UL);
            void Real(double x)=>Add(BitConverter.DoubleToInt64Bits(x));
            Add(fall.Count);Add(fall.StopFloor);Real(fall.Depth);Real(fall.Time);
            for(int i=0;i<fall.Count;i++)
            {
                var e=fall.Events[i];
                Add(e.Floor);Add(e.Storey);
                Add((e.Open?1:0)|(e.Bypassed?2:0)|(e.Boosted?4:0));
                Real(e.X);Real(e.Time);Real(e.Speed);Real(e.Resistance);
            }
            return h;
        }

        static IEnumerator VerifyEconomy(DropGame game)
        {
            var option=game.EconomyAccess;
            var flow=game.Economy;
            var hud=game.Wallet;
            var fall=game.Sim;
            var workshop=game.Workshop;
            if(option==EconomyMode.Off)
            {
                Assert(flow==null&&hud==null&&workshop==null,"Excluded launch opened the workshop/ledger");
                game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
                game.InputStep(Vector2.zero,space:true);
                RunStack(game,60);
                Assert(fall.State==Fall.Phase.Stopped&&game.Economy==null,
                    "Excluded launch enrolled after a drop");
                Debug.Log($"DROPIT PROOF PASS mode=economy-excluded dev={game.DeveloperMass} depth={fall.Depth:0.##} payouts=0");
                yield break;
            }
            Assert(option==EconomyMode.TestMemory&&flow!=null&&hud!=null&&workshop!=null&&
                flow.Profile.Revision==0&&!flow.Profile.Insight&&flow.Profile.Balance==0,
                "Economy proof must start with a clean memory-only account");
            Assert(game.UsesUpper&&fall.Stack.FloorCount==12&&!game.DeveloperMass,"wrong economy tower");
            VerifyEconomyDisk(game.Availability);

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
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
            yield return null;
            Assert(workshop.Visible&&workshop.Selected==WorkshopNode.Washer&&workshop.DisplayFontLoaded&&
                workshop.FontHasCzech,"workshop did not focus the washer with Czech font support");
            WorkshopFit(workshop);
            Capture(game,"Workshop01-podvozek-stromu",Screen.width,Screen.height);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Left);
            Assert(workshop.Selected==WorkshopNode.Insight&&workshop.InspectorStatus.Contains("ZAMČENO")&&
                !workshop.CanBuy,"first unlock not gated");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            Assert(workshop.BranchOpen&&workshop.SelectedPartId=="read.prusvit"&&!workshop.CanBuy,"first Enter did not open a locked service leaf");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            Assert(flow.Profile.Revision==0&&!flow.Profile.Insight&&flow.Profile.Balance==0,
                "confirmation before receipt spent money");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Next);
            Assert(workshop.SelectedPartId=="read.support"&&!workshop.CanBuy,
                "planned optical preview offered a purchase");
            WorkshopFit(workshop);
            Capture(game,"Workshop01b-cteni-rentgen-plan",Screen.width,Screen.height);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Previous);
            Assert(workshop.SelectedPartId=="read.prusvit","reverse Tab stranded leaf focus");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back);
            Assert(workshop.Visible&&!workshop.BranchOpen&&workshop.Selected==WorkshopNode.Insight,"Escape lost overview focus");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Right);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Right);
            Assert(workshop.Selected==WorkshopNode.Nudge,"keyboard did not enter Manévry");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Next);
            Assert(workshop.Selected==WorkshopNode.Transfer,"Tab did not follow Manévry");
            game.InputStep(workshop.NodeCentre(WorkshopNode.Bounce),press:true);
            Assert(workshop.BranchOpen&&workshop.Selected==WorkshopNode.Bounce&&workshop.SelectedPartId=="cross.pad"&&
                !workshop.CanBuy&&workshop.InspectorStatus=="V PLÁNU","planned Ráz not visibly inert");
            WorkshopFit(workshop);
            Capture(game,"Workshop02-planovany-odraz",Screen.width,Screen.height);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm,space:true,retry:true);
            Assert(flow.Profile.Revision==0&&fall.State==Fall.Phase.Aiming&&fall.AimX==shortX,
                "planned node or a key behind the modal altered play");
            var shake=game.Scene.Shake;
            var hitPause=fall.HitPause;
            game.Step(20);
            Assert(fall.Count==0&&fall.Time==0&&!game.NewLayout(),"modal stepped or rerolled the aimed drop");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back,press:true,dx:1,
                space:true,retry:true,shake:true,freeze:true);
            Assert(workshop.Visible&&!workshop.BranchOpen&&workshop.Selected==WorkshopNode.Bounce&&fall.Time==0,
                "first Escape did not go to overview");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Back,press:true,dx:1,
                space:true,retry:true,shake:true,freeze:true);
            game.InputStep(Vector2.zero,up:true);
            Assert(!workshop.Visible&&fall.State==Fall.Phase.Aiming&&fall.AimX==shortX&&
                game.Scene.Shake==shake&&fall.HitPause==hitPause,
                "Escape/Back leaked movement or started a new attempt");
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
            yield return new WaitForSecondsRealtime(.26f);
            game.Step(0); // capture the paper at rest, not mid-print
            EconomyFit(hud);
            Assert(hud.ReceiptVisible,"receipt paper did not print");
            Capture(game,"Eco01-prvni-vyplata",Screen.width,Screen.height);
            var paperAt=hud.WorkshopCentre+new Vector2(-Screen.width*.085f,-Screen.height*.133f);
            Assert(hud.Consume(paperAt,out var paperOpens)&&!paperOpens,"neutral paper target is not passive");
            game.InputStep(paperAt,press:true);
            game.InputStep(paperAt,up:true);
            Assert(!workshop.Visible&&fall.State==Fall.Phase.Stopped&&flow.Profile.Balance==8,
                "passive receipt opened, spent or dropped");
            Debug.Log($"DROPIT ECONOMY seed={tower.Seed} short_x={shortX:0.0} stop={fall.StopFloor} m={shortDepth:0.##} slabs={r.Slabs} fixtures={r.Fixtures} warmup={r.Warmup} credit={r.Credited}");

            var openAt=hud.WorkshopCentre;
            Assert(hud.Consume(openAt,out var hit)&&hit,"receipt link to workshop cannot be hit");
            game.InputStep(openAt,press:true);
            game.InputStep(openAt,up:true);
            yield return null;
            Assert(workshop.Visible&&workshop.Selected==WorkshopNode.Washer&&flow.Profile.Balance==8&&
                !flow.Profile.Insight&&fall.State==Fall.Phase.Stopped,"receipt opened directly into a purchase");
            Canvas.ForceUpdateCanvases();
            game.InputStep(workshop.NodeCentre(WorkshopNode.Nudge),press:true);
            Assert(workshop.BranchOpen&&workshop.SelectedPartId=="steer.impulse","click didn't expand Manévry");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            Assert(flow.Profile.Balance==8&&!flow.Profile.Insight,"planned action accepted Cr");
            game.InputStep(workshop.BackCentre,press:true);
            Assert(workshop.Visible&&!workshop.BranchOpen&&workshop.Selected==WorkshopNode.Nudge,
                "mouse back didn't restore focused branch");
            game.InputStep(workshop.NodeCentre(WorkshopNode.Insight),press:true);
            Assert(workshop.BranchOpen&&workshop.Selected==WorkshopNode.Insight&&workshop.CanBuy&&workshop.BalanceText=="8 Cr",
                "actual upgrade missing or unavailable after first receipt");
            game.InputStep(workshop.PartCentre(1),press:true,workshop:WorkshopCommand.Confirm);
            Assert(workshop.SelectedPartId=="read.support"&&!workshop.CanBuy&&flow.Profile.Balance==8,
                "click on another leaf during Enter triggered stale purchase");
            game.InputStep(workshop.PartCentre(0),press:true);
            Assert(workshop.SelectedPartId=="read.prusvit"&&workshop.CanBuy&&flow.Profile.Balance==8,
                "selecting Průsvit directly spent Cr");
            WorkshopFit(workshop);
            Capture(game,"Workshop03-prusvit-ke-koupi",Screen.width,Screen.height);
            var buyAt=workshop.BuyCentre;
            game.InputStep(buyAt,press:true);
            game.InputStep(buyAt,up:true);
            Assert(flow.Profile.Insight&&flow.Profile.Balance==0&&workshop.Visible&&!workshop.CanBuy&&
                workshop.BalanceText=="0 Cr"&&workshop.InspectorStatus=="ODEMČENO"&&
                fall.State==Fall.Phase.Stopped,"purchase must cost 8 and cannot silently release");
            long revision=flow.Profile.Revision;
            game.InputStep(buyAt,press:true,workshop:WorkshopCommand.Confirm);
            Assert(flow.Profile.Revision==revision,"duplicate purchase wrote a transaction");
            WorkshopFit(workshop);
            Capture(game,"Workshop04-prusvit-odemcen",Screen.width,Screen.height);
            var backAt=workshop.BackCentre;
            game.InputStep(backAt,press:true,retry:true);
            Assert(workshop.Visible&&!workshop.BranchOpen&&workshop.Selected==WorkshopNode.Insight&&fall.State==Fall.Phase.Stopped,
                "mouse back did not go one level to the owned branch");
            game.InputStep(backAt,up:true);
            game.InputStep(backAt,press:true,retry:true);
            game.InputStep(backAt,up:true);
            Assert(!workshop.Visible&&fall.State==Fall.Phase.Stopped&&flow.Profile.Revision==revision&&
                hud.Headline.Contains("+8"),"mouse Back did not restore the original receipt");
            EconomySame(fall,baseline,shortDepth,shortTime);
            // Exact retry via the same command path as R.
            game.InputStep(Vector2.zero,retry:true);
            Assert(fall.State==Fall.Phase.Falling&&fall.AimX==shortX,"receipt blocked instant retry");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
            Assert(!workshop.Visible&&fall.State==Fall.Phase.Falling,"workshop opened during flight");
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
            yield return new WaitForSecondsRealtime(.26f);
            game.Step(0);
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
            bool bands=game.EconomyPlan==EconomyPricing.Trial12BandsV2;
            Assert(fall.StopFloor==fall.LowestAuthoredFloor&&!fall.Events[fall.Count-1].Open&&
                r.Catch==6&&r.Risk==0&&r.Slabs==(bands?54:4*(fall.OpenedCount-2))&&
                r.Credited==r.Slabs+r.Fixtures+6,"catch paid like an opened slab");
            double catchTime=fall.Time,catchDepth=fall.Depth;
            var catched=Snapshot(fall);
            Debug.Log($"DROPIT ECONOMY seed={tower.Seed} catch_m={catchDepth:0.##} slabs={r.Slabs} fixtures={r.Fixtures} target={r.Catch} credit={r.Credited}");
            game.InputStep(Vector2.zero,retry:true);
            RunStack(game,60);
            EconomySame(fall,catched,catchDepth,catchTime);
            Assert(flow.Profile.Receipt.Catch==0&&flow.Profile.Receipt.Credited==r.Credited-6,
                "target milestone paid on repeat");
            yield return new WaitForSecondsRealtime(.26f);
            game.Step(0);
            EconomyFit(hud);
            Capture(game,"Eco05-zachyt-repeat",Screen.width,Screen.height);
            var compare=VerifyRepeatableBands(game);
            while(compare.MoveNext())yield return compare.Current;
            saved=flow.Profile;
            game.NewLayout();
            Assert(flow.Profile.Revision==saved.Revision&&flow.Profile.Balance==saved.Balance,
                "reroll minted or lost Cr");
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Toggle);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Left);
            yield return null;
            WorkshopFit(workshop);
            Capture(game,"Workshop05-nakres-wide",1440,900);
            game.InputStep(Vector2.zero,workshop:WorkshopCommand.Confirm);
            WorkshopFit(workshop);
            Capture(game,"Workshop06-list-wide",1440,900);
            Debug.Log($"DROPIT WORKSHOP PASS open=key+receipt enter=branch back=two-level purchase=8 owned=true planned=inert font=SpaceMono-czech {Screen.width}x{Screen.height} back=mouse+key frozen=true");
            Debug.Log($"DROPIT PROOF PASS mode=economy seed={tower.Seed} receipt=8/0/deeper/target/target-repeat bypass=excluded abort=0 purchase=8 parity=true store=memory {Screen.width}x{Screen.height}");
        }
    }
}

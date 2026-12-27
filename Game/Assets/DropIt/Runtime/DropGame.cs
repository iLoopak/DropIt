using System;
using UnityEngine;

namespace DropIt
{
    public sealed partial class DropGame : MonoBehaviour
    {
        [Header("Drop It • Blender prefab bindings")]
        public GameObject washer,office,desk,slab,penthouse,boardDesk;
        public GameObject[] authoredRooms;
        public GameObject conferenceFixture,bistroFixture;
        public Camera lens;
        public Material cream,orange;

        internal readonly Fall Sim=new Fall();
        internal Miniature Scene {get; private set;}
        internal Hud Controls {get; private set;}
        internal DepthMark Record {get; private set;}
        internal bool BoardFixture {get; private set;}
        internal bool DeveloperMass {get; private set;}
        internal bool ShortFixture {get; private set;}
        internal bool PickupProof {get; private set;}
        internal bool UsesUpper {get; private set;}
        internal bool CompactProof {get; private set;}
        internal bool MixedProof {get; private set;}
        internal bool SpinVisualProof {get; private set;}
        internal bool UsesMixed {get; private set;}
        internal ulong Availability {get; private set;}
        internal bool EconomyProof {get; private set;}
        internal bool MixedEconomyProof {get; private set;}
        internal bool SideImpulseProof {get; private set;}
        internal bool SideImpulsePilot {get; private set;}
        internal bool ForkLessonProof {get; private set;}
        internal bool ForkLessonPilot {get; private set;}
        internal SideLoanView Loan {get; private set;}
        internal bool FastStartProof {get; private set;}
        internal FastStart Quick {get; private set;}
        internal bool LandingViewProof {get; private set;}
        internal bool LandingViewPilot {get; private set;}
        internal ForkTokenView LessonToken {get; private set;}
        ForkPracticeClock forkClock;
        internal EconomyMode EconomyAccess {get; private set;}
        internal EconomyPricing EconomyPlan {get; private set;}
        internal EconomyFlow Economy {get; private set;}
        internal TowerSkyBackdrop Skyline {get; private set;}
        internal EconomyView Wallet {get; private set;}
        internal WorkshopView Workshop {get; private set;}
        InkStartupSplash startup;
        static bool splashClaimed;
        internal bool CampaignPilot=>Journey!=null;
        internal bool CampaignProof {get; private set;}
        internal bool CampaignMicro {get; private set;}
        internal CampaignRun Journey {get; private set;}
        internal CampaignArt CampaignModels {get; private set;}
        internal CampaignEnding Ending {get; private set;}
        internal CampaignCoreHit? LastCore {get; private set;}
        CampaignDeck campaignDeck;
        CampaignSurvey survey;
        Core51Pilot core51;
        bool campaignDiagnostic;
        internal bool NaturalGeology=>NaturalCampaign(Sim.Stack);
        bool NaturalFull=>CampaignPilot&&!CampaignMicro&&!campaignDiagnostic&&!proof&&!DeveloperMass;
        bool NaturalCampaign(TowerStack tower)=>NaturalFull&&tower?.Recipe==TowerRecipe.CampaignSlice;
        internal bool MantleContactEnabled=>MantleContactPreview.Enabled(
            CampaignPilot,CampaignMicro,campaignDiagnostic,proof,DeveloperMass,
            Sim.Stack?.Recipe,
            Array.IndexOf(Environment.GetCommandLineArgs(),MantleContactPreview.Flag)>=0);

        bool PresentationBlocks=>startup?.Blocking==true||Ending?.Blocking==true;
        internal GameObject Room(RoomShell shell)
        {
            if(shell==RoomShell.Executive)return penthouse;
            if(shell==RoomShell.Office)return office;
            int index=(int)shell;
            return authoredRooms!=null&&index<authoredRooms.Length?authoredRooms[index]:null;
        }
        Foley sound;
        TowerDeck shortDeck;
        StackDeck deck;
        UpperDeck upperDeck;
        bool dragging, proof, reducedMotion, spinVisualPilot, campaignRazPilot;
        CampaignBench bench;
        int rotorSoundFor=-1;
        double rest;
        int contacts;
        internal int Contacts=>contacts;

        void Awake()
        {
            string[] args=Environment.GetCommandLineArgs();
            bool desktop=!Application.isBatchMode&&!Application.isEditor&&!Debug.isDebugBuild;
            var relayIntent=CampaignRelayEntry.Select(args,desktop);
            modeMenuAvailable=DropItModeMenu.Available(args,desktop);
            var picked=DropItModeMenu.Select(args,desktop,menuChoice);
            bool playerRelay=picked==DropItModeMenu.Mode.Relay;
            bool playerCampaign=picked==DropItModeMenu.Mode.Campaign;
            bool cuePreview=Array.IndexOf(args,CampaignRelayEntry.CueFlag)>=0;
            if(relayIntent==FirstMilestoneLaunch.Intent.Refuse)
            {
                RefuseRelay(cuePreview?"Náhled Průsvitu vyžaduje -campaignSlice -campaignRelayPilot v plném buildu.":
                    "Použij jen -campaignSlice -campaignRelayPilot v plném buildu.");
                return;
            }
            if(OpenFirstMilestonePreview(args))return;
            if(OpenUpperRoutesPreview(args))return;
            // Do not open the normal deck, PB, wallet, audio or input loop in
            // the explicitly requested art review. All normal flags stay as before.
            if(BelowDeckShowroom.Requested(args))
            {
                enabled=false;
                BelowDeckShowroom.Open(this,args);
                return;
            }
            bool Has(string flag)=>Array.IndexOf(args,flag)>=0;
            reducedMotion=Has("-reducedMotion");
            SpinVisualProof=Has("-spinVisualProof");
            spinVisualPilot=Has("-spinVisualPilot")||SpinVisualProof;
            PickupProof=Has("-pickupProof")&&!Has("-devInfiniteMass")&&!Has("-legacyProof")&&!Has("-wave06Proof");
            CompactProof=Has("-compactProof");
            MixedProof=Has("-mixedProof");
            bool otherProof=Has("-dropProof")||Has("-legacyProof")||Has("-wave06Proof")||PickupProof||CompactProof||MixedProof;
            EconomyProof=Has("-economyProof");
            MixedEconomyProof=Has("-economy24Proof");
            SideImpulseProof=Has("-sideImpulseProof");
            bool sideRequested=Has("-sideImpulsePilot")||SideImpulseProof;
            ForkLessonProof=Has("-sideForkProof");
            bool forkRequested=Has("-sideForkLesson")||ForkLessonProof;
            bool loanRequested=sideRequested||forkRequested;
            FastStartProof=Has("-fastStartProof");
            bool fastStartPilot=Has("-fastStartPilot");
            bool fastStartRequested=fastStartPilot||FastStartProof;
            LandingViewProof=Has("-landingViewProof");
            bool landingRequested=Has("-landingViewPilot");
            CampaignProof=Has("-campaignProof");
            proof=otherProof||EconomyProof||MixedEconomyProof||SpinVisualProof||SideImpulseProof||ForkLessonProof||
                FastStartProof||LandingViewProof||CampaignProof;
            ShortFixture=Has("-wave06Proof")&&!Has("-legacyProof");
            DeveloperMass=Has("-devInfiniteMass");
            BoardFixture=!DeveloperMass&&(Has("-legacyProof")||Has("-devBoard"));
            if(proof)AudioListener.pause=true;
            int seedArg=Array.IndexOf(args,"-layoutSeed");
            uint seed=0;
            bool explicitSeed=seedArg>=0&&seedArg+1<args.Length&&uint.TryParse(args[seedArg+1],out seed);
            uint entropy=proof?4881u:unchecked((uint)DateTime.UtcNow.Ticks^(uint)Environment.TickCount);
            foreach(RoomShell shell in Enum.GetValues(typeof(RoomShell)))
                if(Room(shell))Availability|=TowerStack.ShellBit(shell);
            bool preserveSix=Has("-sixFloorTower");
            UsesUpper=!BoardFixture&&!ShortFixture&&!preserveSix&&UpperTower.CanBuild(Availability,
                desk,boardDesk,conferenceFixture,bistroFixture);
            bool pilot=Has("-economyPilot"), bands=Has("-economyBandsPilot"), shortTower=Has("-shortTower");
            bool mixedFlat=Has("-economyFlat24Pilot"), mixedBands=Has("-economyBands24Pilot");
            bool mixedEconomy=mixedFlat||mixedBands||MixedEconomyProof;
            // Keep the 12-storey pilots on Trial12. The two new rates only
            // observe the normal Mixed24 profile: they never force a tower.
            UsesMixed=UsesUpper&&!shortTower&&!pilot&&!bands&&!EconomyProof&&(!otherProof||MixedProof)
                &&UpperTower.CanBuild(Availability,desk,boardDesk,conferenceFixture,bistroFixture,UpperProfile.Mixed24);
            CampaignMicro=Has("-campaignMicro");
            bool wantsCampaign=playerCampaign||playerRelay||Has("-campaignSlice")||CampaignMicro||CampaignProof;
            bool campaignConflict=otherProof||EconomyProof||LandingViewProof||pilot||bands||mixedEconomy||
                loanRequested||fastStartRequested||spinVisualPilot||shortTower;
            if(wantsCampaign&&UsesMixed&&!campaignConflict)
            {
                CampaignModels=CampaignArt.Open(requireCurvedCore:!CampaignMicro,
                    requestDecor:playerCampaign||Has(CampaignDecor.Flag),verifyDecor:CampaignProof&&Has("-campaignDecorSamples"));
                if(CampaignModels!=null)
                {
                    var candidate=TowerSkyBackdrop.OpenCampaign(lens,Has("-inkHudPilot")||!Has("-campaignPlainHud"));
                    if(candidate?.CampaignReady==true)
                    {
                        Skyline=candidate;
                        Journey=new CampaignRun();
                        campaignDiagnostic=proof||CampaignMicro||seedArg>=0;
                        UsesMixed=false;
                    }
                    else
                    {
                        candidate?.Dispose();
                        CampaignModels=null;
                        Debug.LogWarning("DROPIT CAMPAIGN won't open without every authored phase backdrop.");
                    }
                }
            }
            else if(wantsCampaign)
                Debug.LogWarning("DROPIT CAMPAIGN conflicts with another pilot or does not have the upper authored catalog.");
            bool loanEligible=UsesMixed&&!DeveloperMass&&!otherProof&&!EconomyProof&&!SpinVisualProof&&
                !mixedEconomy&&!pilot&&!bands;
            SideImpulsePilot=sideRequested&&!forkRequested&&loanEligible&&!fastStartRequested;
            ForkLessonPilot=forkRequested&&!sideRequested&&loanEligible;
            if(FastStartEntry.Allows(fastStartPilot,FastStartProof,
                otherProof||EconomyProof||MixedEconomyProof||SpinVisualProof||SideImpulseProof||ForkLessonProof,
                UsesMixed,!UsesMixed||DeveloperMass||BoardFixture||preserveSix||sideRequested||
                mixedEconomy||pilot||bands||shortTower||spinVisualPilot||reducedMotion||seedArg>=0,forkLesson:forkRequested))
                Quick=new FastStart();
            LandingViewPilot=(landingRequested||LandingViewProof)&&UsesMixed&&!DeveloperMass&&!BoardFixture&&!ForkLessonPilot;
            if(relayIntent==FirstMilestoneLaunch.Intent.Open&&!OpenRelay(cuePreview))return;
            if(playerRelay&&!OpenRelay(false,true))
            {
                ReturnFromUnavailable(DropItModeMenu.Mode.Relay);
                return;
            }

            if(playerCampaign&&!NaturalFull){ReturnFromUnavailable(DropItModeMenu.Mode.Campaign);return;}
            bool wantsService=CampaignServiceEntry.Requested(args);
            bool serviceCourse=CampaignServiceEntry.SelectCourse(args,desktop,CampaignPilot,campaignDiagnostic||proof);
            if(NaturalFull&&relay==null&&(playerCampaign||CampaignSurvey.Ordinary(args)))survey=new CampaignSurvey();
            InitDeck(entropy,explicitSeed?seed:serviceCourse?CampaignServiceEntry.Seed:(uint?)null);

            // Old -towerSkyBackdrop invocations still get the default. Explicit
            // cobalt wins when both flags are present.
            bool inkHud=(Has("-inkHudPilot")||CampaignPilot&&!Has("-campaignPlainHud"))&&UsesUpper&&!DeveloperMass&&!BoardFixture;
            if(Skyline==null&&TowerSkyMotion.PreferSkyline(UsesUpper,Has("-cobaltBackdrop")))
                Skyline=TowerSkyBackdrop.Open(lens,inkHud);
            Scene=new Miniature(Sim,this,BoardFixture,spinVisualPilot,reducedMotion);
            Controls=new Hud(lens,BoardFixture,DeveloperMass,UsesUpper,Skyline,showFastStart:Quick!=null,
                inkHud:inkHud,reducedMotion:reducedMotion,forkLesson:ForkLessonPilot,showSurvey:survey!=null);
            if(SideImpulsePilot||ForkLessonPilot||survey!=null)Loan=new SideLoanView(lens,ForkLessonPilot,survey!=null);
            if(ForkLessonPilot)
            {
                LessonToken=new ForkTokenView(cream,orange,reducedMotion);
                forkClock=new ForkPracticeClock();
            }
            if((pilot?1:0)+(bands?1:0)+(mixedFlat?1:0)+(mixedBands?1:0)>1)
                Debug.LogWarning("DropIt: choose only one economy pilot; no account was opened.");
            bool wantsCampaignWallet=playerCampaign||Has(CampaignWalletEntry.Flag);
            bool blocked=wantsCampaignWallet||CampaignPilot||otherProof||DeveloperMass||BoardFixture||preserveSix||seedArg>=0||loanRequested||fastStartRequested||
                (SpinVisualProof&&!MixedEconomyProof);
            if(mixedEconomy)
            {
                EconomyPlan=mixedBands?EconomyPricing.Mixed24BandsV3:EconomyPricing.Mixed24FlatV3;
                EconomyAccess=EconomyEntry.ChooseMixed24(mixedFlat,mixedBands,MixedEconomyProof,
                    blocked||pilot||bands||EconomyProof||shortTower,desktop,UsesMixed&&UpperTower.IsMixed(Sim.Stack));
            }
            else
            {
                EconomyPlan=bands?EconomyPricing.Trial12BandsV2:EconomyPricing.FlatV1;
                EconomyAccess=EconomyEntry.ChoosePricing(pilot,bands,EconomyProof,blocked,
                    desktop,UsesUpper&&!UsesMixed,Sim.Stack?.FloorCount==Trial12Bands.FinalRank+1);
            }
            if(EconomyAccess!=EconomyMode.Off)
            {
                IEconomyStore store=EconomyAccess==EconomyMode.TestMemory?new MemoryEconomyStore():
                    new EconomyFile(Application.persistentDataPath,EconomyPlan);
                Economy=new EconomyFlow(store,EconomyPlan);
                Wallet=new EconomyView(lens,EconomyPlan);
                Workshop=new WorkshopView(lens);
            }
            if(relay!=null)
            {
                core51=relay.Ledger;
                Economy=new EconomyFlow(core51);
                Wallet=new EconomyView(lens,EconomyPlan,campaign:true);
                Wallet.SetRelayLabel(relay);
                relayRing=new CampaignRelayRing(cream,reducedMotion);
            }
            else if(playerCampaign)
            {
                var playable=DropItModeMenu.OpenCampaign(args,desktop,picked,NaturalFull,Sim,
                    ()=>new CampaignWalletFile(Application.persistentDataPath));
                if(playable==null){ReturnFromUnavailable(DropItModeMenu.Mode.Campaign);return;}
                bench=new CampaignBench(playable,new CampaignPartsFile(Application.persistentDataPath),new StrataFile(Application.persistentDataPath));
                if(!bench.Available){ReturnFromUnavailable(DropItModeMenu.Mode.Campaign);return;}
                bench.Layout(Sim);Economy=new EconomyFlow(bench);
                Wallet=new EconomyView(lens,EconomyPlan,campaign:true);
            }
            else if(CampaignWalletEntry.Allows(args,desktop,CampaignPilot,campaignDiagnostic||proof,Sim)&&
                (!wantsService||CampaignServiceEntry.Allows(args,desktop,CampaignPilot,campaignDiagnostic||proof,Sim)))
            {
                // Triple explicit gate: live campaign wallet, additional flag,
                // and an offline asset not included in public builds. Never
                // touch the pilot file for another mode/proof or absent quote.
                if(wantsService)liveService=new CampaignServicePilot(new CampaignServiceFile(Application.persistentDataPath));
                var publicCore=wantsService?default:Core51PublicEntry.Open(args,desktop,CampaignPilot,campaignDiagnostic||proof,Sim,
                    ()=>Resources.Load<TextAsset>(Core51PublicEntry.Resource)?.text,()=>Application.persistentDataPath);
                if(!wantsService)core51=publicCore.Pilot??Core51Policy.Open(args,desktop,CampaignPilot,campaignDiagnostic||proof,Sim,
                    ()=>Resources.Load<TextAsset>(Core51Policy.Resource)?.text,Core51OfflineRoot.Authorized);
                campaignRazPilot=CampaignWalletEntry.WantsRaz(args);
                ICampaignEconomyFlow authority=(ICampaignEconomyFlow)liveService??(ICampaignEconomyFlow)core51??new CampaignWallet(
                    new CampaignWalletFile(Application.persistentDataPath,campaignRazPilot),campaignRazPilot);
                if(authority is CampaignWallet plain&&publicCore.Status==Core51PublicStatus.Off&&!campaignRazPilot&&NaturalFull&&CampaignSurvey.Ordinary(args))
                {
                    bench=new CampaignBench(plain,new CampaignPartsFile(Application.persistentDataPath),new StrataFile(Application.persistentDataPath));
                    bench.Layout(Sim);authority=bench;
                }
                Economy=new EconomyFlow(authority);
                Wallet=new EconomyView(lens,EconomyPlan,campaign:true,campaignRaz:campaignRazPilot);
                Wallet.SetCore51Public(publicCore.Status);
                tryWorkshopFork=Has("-campaignWorkshopPractice");
                tryWorkshopRaz=Has("-campaignRazPractice")||campaignRazPilot;
                tryWorkshopService=Has(Fall.ServicePracticeSession.Flag);
            }
            Wallet?.SetSurvey(survey);
            Wallet?.SetBench(bench);
            OpenFirstCoreLook(args,wantsService);
            // Neither account nor a shorter tower writes the regular depth record.
            Record=new DepthMark(lens,wantsCampaignWallet||proof||pilot||bands||mixedEconomy||seedArg>=0||preserveSix||shortTower||loanRequested,
                DeveloperMass||BoardFixture||fastStartRequested||CampaignPilot,Skyline);
            if(CampaignPilot)
            {
                Ending=new CampaignEnding(lens,reducedMotion);
                EnableWorkshopTree();
                Workshop?.SetCore51(core51,Wallet?.Core51Public==true);
                Workshop?.SetBench(bench);
                Workshop?.EnableTryout(playerCampaign&&NaturalFull&&bench!=null);
                if(relay!=null)Workshop.SetRelayGuide(relay);
                ShowJourneyStudy();
            }
            sound=new Foley(gameObject);
            Sim.Contact+=OnContact;
            if(BoardFixture)Sim.Rebounded+=OnBounce;
            Sim.HitPause=!Has("-noFreeze");
            Scene.Shake=!Has("-noShake");
            BindCampaignRaz();
            ResetView();
            if((Has("-inkSplashPilot")||CampaignPilot&&!DeveloperMass&&!CampaignMicro)&&!splashClaimed&&!proof&&
                !Application.isBatchMode&&UsesUpper&&Scene.WorkshopFocusVisible)
            {
                splashClaimed=true;
                OpenStartup();
            }
        }
        void OpenStartup()
        {
            startup=new InkStartupSplash(lens,Scene,reducedMotion);
            Controls.SplashSurface(false);
            Loan?.SplashSurface(false);
            Wallet?.Hide();
            Workshop?.ShowTreeEntry(false);
        }
        void EndStartup()
        {
            startup.Dispose();startup=null;
            Controls.SplashSurface(true);
            Loan?.SplashSurface(true);
            Wallet?.Show(Sim,Economy);
            ShowJourneyStudy();
        }
        internal bool StartCampaignIntroProof()
        {
            if(!CampaignProof||!CampaignPilot||startup!=null||Sim.State!=Fall.Phase.Aiming)return false;
            OpenStartup();
            return true;
        }
        internal bool DriveCampaignIntroProof(double seconds,bool press,bool held,bool skip=false)
        {
            if(!CampaignProof||startup==null)return false;
            bool consumed=startup.Drive(seconds,true,press,held,skip);
            if(!startup.Blocking)EndStartup();
            return consumed;
        }
        void InitDeck(uint entropy,uint? explicitSeed)
        {
            if(BoardFixture)return;
            if(CampaignPilot)
            {
                campaignDeck=new CampaignDeck(entropy,v=>
                {
                    var course=CampaignMicro?CampaignComposer.Build(v,Availability,desk,boardDesk,conferenceFixture,bistroFixture):
                        CampaignFull.Build(v,Availability,desk,boardDesk,conferenceFixture,bistroFixture,mantleVault:relay==null&&NaturalFull);
                    // Remember the course actually played, not the original
                    // straight lanes that supplied its rooms and fixtures.
                    return relay!=null?relay.Install(course):NaturalCampaign(course)?CampaignRootShelf.Install(course):course;
                });
                InstallStack(campaignDeck.First(explicitSeed??CampaignComposer.StarterSeed));
                return;
            }
            if(ShortFixture)
            {
                shortDeck=new TowerDeck(entropy);
                Sim.SetLayout(explicitSeed.HasValue?shortDeck.First(explicitSeed.Value):shortDeck.Next(),DeveloperMass);
                return;
            }
            TowerStack initial;
            if(UsesUpper)
            {
                upperDeck=new UpperDeck(entropy,UsesMixed?UpperProfile.Mixed24:UpperProfile.Trial12,Availability,
                    desk,boardDesk,conferenceFixture,bistroFixture);
                initial=explicitSeed.HasValue?upperDeck.First(explicitSeed.Value):
                    DeveloperMass?upperDeck.Next():upperDeck.First(UpperTower.Starter(entropy));
            }
            else
            {
                deck=new StackDeck(entropy,Availability);
                initial=explicitSeed.HasValue?deck.First(explicitSeed.Value):
                    DeveloperMass?deck.Next():deck.First(entropy&1u);
            }
            InstallStack(initial);
        }
        void InstallStack(TowerStack initial)
        {
            if(ForkLessonPilot)initial=ForkLessonProfile.ThreeFloors(initial);
            survey?.Layout(initial);
            Sim.SetStack(initial,DeveloperMass,allowPickup:!CampaignPilot,allowSideLoan:SideImpulsePilot||ForkLessonPilot);
            bench?.Layout(Sim);
            if(ForkLessonPilot)Sim.Aim(initial.Fork.SafeX);
            BindCampaignRaz();
        }
        void BindCampaignRaz()
        {
            if(bench!=null){Sim.BindBenchStrike(bench.RazInThisTower?bench.Target:default);Sim.BindRotor(bench.RotorInThisTower,bench.AnchorInThisTower);Sim.BindExcursion(bench.ExcursionInThisTower?bench.OutsideCourse:null);Sim.BindPad(bench.PadInThisTower);Sim.BindTimed(bench.TimedInThisTower,bench.TimedStopAt(Sim.X));bench.BindLayers(Sim);}
            else if(campaignRazPilot)Sim.BindCampaignRaz(Economy?.CanCampaignPractice==true);
        }
        void Start()
        {
            if(proof)StartCoroutine(PlayerProof.Run(this));
        }
        void OnContact(Fall.Impact i)
        {
            contacts++;
            Economy?.Contact(Sim,i);
            if(!proof||PlayerProof.Capturing)sound.Hit(i);
            if(Sim.RotorFitted&&Sim.State==Fall.Phase.Falling&&Sim.RotorSpent<Sim.RotorCapacity&&
                Sim.RotorNeed==0&&rotorSoundFor!=Sim.RotorSpent)
            {
                rotorSoundFor=Sim.RotorSpent;
                if(!proof||PlayerProof.Capturing)sound.ChargeFound();
            }
        }
        void OnBounce(Fall.Bounce bounce)
        {
            if(!proof||PlayerProof.Capturing)sound.Rebound();
        }
        void ResetView(bool preserveSpin=false)
        {
            CancelEconomy();
            Quick?.Cancel();survey?.Cancel();
            Journey?.Clear();
            Ending?.Reset();
            LastCore=null;
            Wallet?.ClearCore51Note();
            firstCoreLook?.Reset();
            contacts=0; rest=0; dragging=false;rotorSoundFor=-1;
            sound.Clear();
            Record.Cancel();
            Scene.Reset(preserveSpin);
            Record.Show(Sim,0);
            Controls.Show(Sim,Scene.Shake,rest);
            Controls.ShowFastStart(Sim,Quick);
            Controls.ShowSurvey(Sim,survey);
            Loan?.ResetPractice();
            Loan?.Show(Sim);
            if(ForkLessonPilot)
            {
                forkClock.Reset();
                LessonToken.Reset();
                LessonToken.Show(Sim,Scene.VisibleRange.last,Scene.WasherWorkshopFocus);
            }
            Wallet?.Show(Sim,Economy);
            ShowJourneyStudy();
        }
        internal void Place(double x)
        {
            if(PresentationBlocks||ServicePending||Sim.State==Fall.Phase.Falling||Workshop?.Visible==true)return;
            Sim.Aim(ForkLessonPilot?Sim.Stack.Fork.Pick(x):x);
            BindCampaignRaz();
            ResetView();
        }
        internal bool NewLayout()
        {
            if(PresentationBlocks||BoardFixture||liveService!=null||Sim.State==Fall.Phase.Falling||Workshop?.Visible==true)return false;
            Quick?.Invalidate();
            if(ShortFixture)Sim.SetLayout(shortDeck.Next(),DeveloperMass);
            else InstallStack(CampaignPilot?campaignDeck.Next():UsesUpper?upperDeck.Next():deck.Next());
            ResetView();
            return true;
        }
        internal bool SeedForProof(uint seed)
        {
            if(!proof||BoardFixture||Sim.State==Fall.Phase.Falling)return false;
            Quick?.Invalidate();
            InitDeck(seed^95097u,seed);
            ResetView();
            return true;
        }
        internal void Launch(bool repeat,bool quick=false)
        {
            if(relay!=null&&(!relay.Ledger.Available||relayWriteError)||bench?.FormationsRequired==true&&(!bench.Available||bench.Layers==null))return;
            if(PresentationBlocks||ServicePending||Workshop?.Visible==true||(quick&&(Quick?.Ready(Sim)??survey?.Ready(Sim)??0)==0))return;
            if(bench!=null)
            {
                // Retry() aims and immediately releases. Aim clears the previous
                // loadout; Na čas is intentionally allowed to bind ONLY while aiming.
                // Rebind the purchased slot in between, not after the fall has begun.
                if(Sim.State!=(repeat?Fall.Phase.Stopped:Fall.Phase.Aiming))return;
                if(repeat)Sim.Aim(Sim.AimX);
                BindCampaignRaz();
                if(!Sim.Release())return;
            }
            else
            {
                if(!(repeat?Sim.Retry():Sim.Release()))return;
                BindCampaignRaz();
            }
            if(spinVisualPilot&&!repeat)Scene.SpinRelease();
            ResetView(preserveSpin:spinVisualPilot&&!repeat);
            Quick?.Begin(Sim,quick);survey?.Begin(Sim,quick);
            Economy?.Begin(Sim);
            if(relay!=null&&relay.Flight==null){relayWriteError=true;return;}
            Journey?.Begin(Sim,campaignDiagnostic);
            Record.Begin();
            Scene.BeginAttempt();
            if(!proof||PlayerProof.Capturing)sound.Drop();
        }
        internal void CancelEconomy()=>Economy?.Cancel();
        void OnDestroy()
        {
            CancelEconomy();
            startup?.Dispose();
            relayRing?.Dispose();
            firstCoreLook?.Dispose();
            Ending?.Dispose();
            Skyline?.Dispose();
            Scene?.DisposeSpinVisual();
            Scene?.DisposePractice();
            Scene?.DisposeLandingView();
            workshopFork?.Dispose();workshopRaz?.Dispose();workshopService?.Dispose();
            Wallet?.Dispose();
            Workshop?.Dispose();
            Loan?.Dispose();
            LessonToken?.Dispose();
        }

        void OnApplicationFocus(bool active)
        {
            if(!active)
            {
                dragging=false;Sim?.CancelBenchInput();Quick?.Input();survey?.Cancel();startup?.LoseFocus();Ending?.LoseFocus();
                relay?.Flight?.Freeze();
                workshopService?.SuspendServiceInput();LoseLiveServiceFocus();Workshop?.CancelServicePurchase(Economy);
            }
        }
        void Update()
        {
            UpdatePlayer();
            if(relayRing!=null)PresentRelay();
        }
        void UpdatePlayer()
        {
            if(proof||modeReloading)return;
            if(Ending?.Blocking==true)
            {
                bool consumed=Ending.Pump(Time.unscaledDeltaTime,Application.isFocused);
                if(!Ending.Blocking)ShowNormalAfterEnding();
                if(consumed)return;
            }
            if(startup!=null)
            {
                bool trapped=startup.Pump(Time.unscaledDeltaTime,Application.isFocused);
                if(!startup.Blocking)EndStartup();
                if(trapped)return;
            }
            if(Workshop?.Visible==true)
            {
                if(Workshop.InTryout)
                {
                    int arrow=CampaignBench.RotorEdge(Input.GetKeyDown(KeyCode.LeftArrow),Input.GetKeyDown(KeyCode.RightArrow));
                    Workshop.DriveTryout(Economy,Input.mousePosition,Input.GetMouseButtonDown(0),ReadWorkshopInput(),
                        Input.GetKeyDown(KeyCode.Space),Input.GetKeyDown(KeyCode.R),Input.GetKeyDown(KeyCode.F),
                        Input.GetKeyDown(KeyCode.V),arrow,Time.unscaledDeltaTime,Application.isFocused);
                    return;
                }
                if(InWorkshopPractice)
                {
                    int arrow=(Input.GetKeyDown(KeyCode.RightArrow)?1:0)-(Input.GetKeyDown(KeyCode.LeftArrow)?1:0);
                    InputStep(Input.mousePosition,press:Input.GetMouseButtonDown(0),space:Input.GetKeyDown(KeyCode.Space),
                        retry:Input.GetKeyDown(KeyCode.R),workshop:ReadWorkshopInput(),impulse:arrow,forkLane:ReadForkInput(),
                        charge:InWorkshopRaz&&Input.GetKeyDown(KeyCode.E),
                        serviceKey:InWorkshopService&&Input.GetKey(KeyCode.E),
                        servicePointer:InWorkshopService&&Input.GetMouseButton(0));
                    Step(Time.unscaledDeltaTime);
                    return;
                }
                InputStep(Input.mousePosition,press:Input.GetMouseButtonDown(0),workshop:ReadWorkshopInput());
                return;
            }
            if(ConsumePlayerModeInput())return;
            double frame=Time.unscaledDeltaTime;
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                CancelEconomy();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
                return;
            }
            if(relay!=null)
            {
                if(relayWriteError||!Application.isFocused)return;
                if(Sim.State==Fall.Phase.Falling||SampleRelayInput()){Step(frame);return;}
            }
            if(SampleServiceInput()){Step(frame);return;}
            // KeyDown only: an early held key cannot spend a later loan.
            int impulse=Sim.TimedFitted&&Input.GetKeyDown(KeyCode.F)?1:Loan==null||!(Sim.PadFitted||Sim.ExcursionFitted||Sim.RotorFitted||SideImpulsePilot||ForkLessonPilot)?0:
                CampaignBench.RotorEdge(Input.GetKeyDown(KeyCode.LeftArrow),Input.GetKeyDown(KeyCode.RightArrow));
            if(Sim.State==Fall.Phase.Falling)
            {
                InputStep(Input.mousePosition,press:Input.GetMouseButtonDown(0),charge:Input.GetKeyDown(KeyCode.E),
                    impulse:impulse,fastStart:survey?.Active==true&&Input.GetKeyDown(KeyCode.G));
            }
            else
            {
                int dx=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
                Fall.BoardPlacement? boardKey=null;
                if(BoardFixture)
                    boardKey=Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1)
                        ?Fall.BoardPlacement.Off:
                        Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2)?Fall.BoardPlacement.Left:
                        Input.GetKeyDown(KeyCode.Alpha3)||Input.GetKeyDown(KeyCode.Keypad3)?Fall.BoardPlacement.Right:null;
                InputStep(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),dx,
                    Input.GetKeyDown(KeyCode.Space),Input.GetKeyDown(KeyCode.R),
                    Input.GetKeyDown(KeyCode.F1),Input.GetKeyDown(KeyCode.F2),boardKey,
                    workshop:Workshop!=null&&Input.GetKeyDown(KeyCode.P)?WorkshopCommand.Toggle:WorkshopCommand.None,
                    spinPreview:spinVisualPilot&&Sim.State==Fall.Phase.Aiming&&Input.GetKeyDown(KeyCode.F),
                    fastStart:(Quick!=null||survey!=null)&&Input.GetKeyDown(KeyCode.G),
                    garage:bench?.StationChoice==true&&Input.GetKeyDown(KeyCode.B),
                    nextPin:bench?.SawFormation==true&&Input.GetKeyDown(KeyCode.Tab),
                    forkLane:ForkLessonPilot?ReadForkInput():0,
                    impulse:ForkLessonPilot&&Sim.State==Fall.Phase.Stopped?impulse:0);
            }
            Step(frame);
        }
        static int ReadForkInput()
        {
            if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))return 1;
            if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2))return 2;
            return 0;
        }
        static WorkshopCommand ReadWorkshopInput()
        {
            if(Input.GetKeyDown(KeyCode.Escape))return WorkshopCommand.Back;
            if(Input.GetKeyDown(KeyCode.P))return WorkshopCommand.Toggle;
            if(Input.GetKeyDown(KeyCode.Tab))return Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)
                ?WorkshopCommand.Previous:WorkshopCommand.Next;
            if(Input.GetKeyDown(KeyCode.LeftArrow))return WorkshopCommand.Left;
            if(Input.GetKeyDown(KeyCode.RightArrow))return WorkshopCommand.Right;
            if(Input.GetKeyDown(KeyCode.UpArrow))return WorkshopCommand.Up;
            if(Input.GetKeyDown(KeyCode.DownArrow))return WorkshopCommand.Down;
            if(Input.GetKeyDown(KeyCode.K))return WorkshopCommand.Secret;
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))return WorkshopCommand.Confirm;
            if(Input.GetKeyDown(KeyCode.T))return WorkshopCommand.TryTool;
            if(Input.GetKeyDown(KeyCode.U))return WorkshopCommand.TryService;
            if(Input.GetKeyDown(KeyCode.B))return WorkshopCommand.OpenServicePurchase;
            if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))return WorkshopCommand.ShowScanner;
            if(Input.GetKeyDown(KeyCode.Alpha2)||Input.GetKeyDown(KeyCode.Keypad2))return WorkshopCommand.ShowRam;
            if(Input.GetKeyDown(KeyCode.Alpha3)||Input.GetKeyDown(KeyCode.Keypad3))return WorkshopCommand.ShowRotor;
            if(Input.GetKeyDown(KeyCode.Alpha4)||Input.GetKeyDown(KeyCode.Keypad4))return WorkshopCommand.ShowAnchor;
            if(Input.GetKeyDown(KeyCode.Alpha7)||Input.GetKeyDown(KeyCode.Keypad7))return WorkshopCommand.ShowTimed;
            if(Input.GetKeyDown(KeyCode.Alpha6)||Input.GetKeyDown(KeyCode.Keypad6))return WorkshopCommand.ShowPad;
            if(Input.GetKeyDown(KeyCode.Alpha5)||Input.GetKeyDown(KeyCode.Keypad5))return WorkshopCommand.ShowExcursion;
            return WorkshopCommand.None;
        }
        internal void InputStep(Vector2 mouse,bool press=false,bool up=false,int dx=0,
            bool space=false,bool retry=false,bool shake=false,bool freeze=false,Fall.BoardPlacement? boardKey=null,
            bool charge=false,WorkshopCommand workshop=WorkshopCommand.None,bool spinPreview=false,int impulse=0,
            bool fastStart=false,int forkLane=0,bool serviceKey=false,bool servicePointer=false,bool garage=false,bool nextPin=false)
        {
            if(PresentationBlocks||ServicePending)return;
            if(Workshop?.Visible==true)
            {
                // Capture all controls, including the frame that closes the
                // screen. Releasing the same click cannot launch or reroll.
                dragging=false;
                if(Workshop.InTryout)return;
                if(InWorkshopService)
                {InputWorkshopService(mouse,press,workshop,space,retry,forkLane,serviceKey,servicePointer);return;}
                if(InWorkshopRaz){InputWorkshopRaz(mouse,press,workshop,space,retry,charge,forkLane);return;}
                if(InWorkshopPractice){InputWorkshopFork(mouse,press,workshop,space,retry,impulse,forkLane);return;}
                var intent=Workshop.Input(Economy,workshop,mouse,press);
                if(intent==WorkshopIntent.Close)
                {
                    Workshop.Close();
                    Wallet?.Show(Sim,Economy);
                    ShowJourneyStudy();
                }
                else if(intent==WorkshopIntent.Practice)
                {
                    if(Workshop.FocusIsRaz)EnterWorkshopRaz();
                    else EnterWorkshopFork();
                }
                else if(intent==WorkshopIntent.PracticeService)EnterWorkshopService();
                else if(intent==WorkshopIntent.BuyService)
                {
                    if(Application.isFocused&&liveService!=null&&Economy?.ServiceOffer.CanBuy==true)Economy.BuyService();
                    Workshop.Refresh(Economy);
                }
                else if(bench!=null&&Application.isFocused&&(intent is WorkshopIntent.BuyScanner or WorkshopIntent.BuyRam or WorkshopIntent.FitScanner or WorkshopIntent.FitRam or WorkshopIntent.BuyRotor or WorkshopIntent.FitRotor or WorkshopIntent.BuyAnchor or WorkshopIntent.FitAnchor or WorkshopIntent.BuyExcursion or WorkshopIntent.FitExcursion or WorkshopIntent.BuyPad or WorkshopIntent.FitPad or WorkshopIntent.BuyTimed or WorkshopIntent.FitTimed))
                {
                    var p=intent is WorkshopIntent.BuyScanner or WorkshopIntent.FitScanner?BenchPart.Scanner:
                        intent is WorkshopIntent.BuyTimed or WorkshopIntent.FitTimed?BenchPart.Timed:
                        intent is WorkshopIntent.BuyPad or WorkshopIntent.FitPad?BenchPart.Pad:
                        intent is WorkshopIntent.BuyExcursion or WorkshopIntent.FitExcursion?BenchPart.Excursion:
                        intent is WorkshopIntent.BuyAnchor or WorkshopIntent.FitAnchor?BenchPart.Anchor:
                        intent is WorkshopIntent.BuyRotor or WorkshopIntent.FitRotor?BenchPart.Rotor:BenchPart.Ram;
                    if(intent is WorkshopIntent.BuyScanner or WorkshopIntent.BuyRam or WorkshopIntent.BuyRotor or WorkshopIntent.BuyAnchor or WorkshopIntent.BuyExcursion or WorkshopIntent.BuyPad or WorkshopIntent.BuyTimed)bench.Order(p);
                    else {bench.Fit(p);BindCampaignRaz();}
                    Workshop.Refresh(Economy);
                }
                else if(intent==WorkshopIntent.Buy)
                    Workshop.Refresh(Economy,Economy?.BuyInsight()==EconomyPurchase.Bought);
                return;
            }
            if(Sim.State==Fall.Phase.Falling)
            {
                if(press||charge||impulse!=0||fastStart){Quick?.Input();survey?.Cancel();}
                bool momentumClick=press&&Loan?.ClickMomentum(mouse)==true;
                bool useMomentum=Sim.InExcursion&&(charge||momentumClick);
                bool spentLock=useMomentum&&bench?.UseExcursionMomentum(Sim,Application.isFocused)==true;
                if(spentLock)Loan?.Show(Sim);
                // A simultaneous E and arrow is resolved as a single action:
                // a successful lock consumes an east trim or a west turnout. No E can
                // arm a different skill during an actual exterior flight.
                int direction=spentLock?0:impulse!=0?impulse:(press&&!momentumClick?Loan?.Click(mouse)??0:0);
                if(direction!=0)
                {
                    bool accepted=Sim.TimedFitted?direction==1&&bench?.UseTimed(Sim,Application.isFocused)==true:Sim.PadFitted?bench?.UsePad(Sim,direction,Application.isFocused)==true:Sim.ExcursionFitted?bench?.UseExcursion(Sim,direction,Application.isFocused)==true:Sim.RotorFitted?bench?.UseRotor(Sim,direction,Application.isFocused)==true:Sim.TryPushSide(direction);
                    if(accepted&&(Sim.RotorFitted||Sim.ExcursionFitted)&&(!proof||PlayerProof.Capturing))sound.Rebound();
                    if(ForkLessonPilot)Loan.ObservePress(Sim,direction,accepted);
                    if(accepted)Loan?.Show(Sim);
                }
                if(!useMomentum&&(charge||(press&&Loan?.Consumes(mouse)!=true&&Controls.Click(mouse)==Hud.Action.Charge)))
                {
                    if((Application.isFocused&&Sim.PulseStrata()||Sim.ArmCharge())&&(!proof||PlayerProof.Capturing))sound.ChargeArmed();
                }
                return;
            }
            if(ForkLessonPilot&&Sim.State==Fall.Phase.Stopped&&impulse!=0)
            {
                Loan.ObservePress(Sim,impulse,false);
                Loan.Show(Sim);
            }
            int lane=ForkLessonPilot?(forkLane!=0?forkLane:press?Loan.ClickFork(mouse):0):0;
            if(lane==1||lane==2)
            {
                Place(lane==1?Sim.Stack.Fork.SafeX:Sim.Stack.Fork.RiskyX);
                return;
            }
            if(press&&Loan?.Consumes(mouse)==true){dragging=false;return;}
            if(bench?.StationChoice==true&&(garage||press&&Wallet?.HitGarage(mouse)==true))
            {
                dragging=false;
                if(Application.isFocused&&bench.ChangeStation()){survey?.Cancel();BindCampaignRaz();ResetView();}
                return; // consumed click is never an implicit release
            }
            if(bench?.SawFormation==true&&Sim.State==Fall.Phase.Aiming&&(nextPin||press&&Wallet?.HitFormation(mouse)==true))
            {dragging=false;if(Application.isFocused)bench.CyclePin();return;}
            bool openClick=false;
            bool walletClick=press&&Wallet!=null&&Wallet.Consume(mouse,out openClick);
            if(press&&Workshop?.HitTreeEntry(mouse)==true){walletClick=true;openClick=true;}
            if(Workshop!=null&&(walletClick||workshop==WorkshopCommand.Toggle))
            {
                dragging=false;
                if(openClick||workshop==WorkshopCommand.Toggle)
                {
                    Wallet?.Hide();
                    // The preceding modal guard already rules out a falling washer.
                    bool intro=!proof&&!reducedMotion&&Scene.WorkshopFocusVisible;
                    Workshop.SetPracticeOffer(OfferWorkshopFork(),OfferWorkshopRaz());
                    Workshop.SetServicePracticeOffer(OfferWorkshopService());
                    Workshop.Open(Economy,intro,Scene.WasherWorkshopFocus);
                }
                return;
            }
            var action=press?Controls.Click(mouse):Hud.Action.None;
            if((Quick!=null||survey!=null)&&(action==Hud.Action.FastStart||fastStart))
            {
                dragging=false;
                Launch(Sim.State==Fall.Phase.Stopped,quick:true);
                return;
            }
            if(action==Hud.Action.Shake || shake)
            {
                Scene.Shake=!Scene.Shake;
                return;
            }
            if(action==Hud.Action.Freeze || freeze)
            {
                Sim.HitPause=!Sim.HitPause;
                return;
            }
            if(action==Hud.Action.NewLayout)
            {
                NewLayout();
                return;
            }
            if(BoardFixture&&Sim.State==Fall.Phase.Aiming&&(boardKey.HasValue||(action>=Hud.Action.BoardOff&&action<=Hud.Action.BoardRight)))
            {
                var board=action==Hud.Action.BoardLeft?Fall.BoardPlacement.Left:
                    action==Hud.Action.BoardRight?Fall.BoardPlacement.Right:
                    action==Hud.Action.BoardOff?Fall.BoardPlacement.Off:boardKey.Value;
                Sim.PlaceBoard(board);
                dragging=false;
                return;
            }
            if(Sim.State==Fall.Phase.Stopped)
            {
                if(action==Hud.Action.Retry || retry)
                {
                    Launch(true); return;
                }
                if(action==Hud.Action.Aim || space)
                {
                    Place(Sim.AimX); return;
                }
                if(!press && dx==0)return;
                Place(Sim.AimX);
            }
            // The visual control is never dispatched from a modal or a falling
            // attempt; Space, R and E continue to use their existing paths.
            if(spinVisualPilot&&spinPreview&&Sim.State==Fall.Phase.Aiming)
                Scene.ToggleSpinPreview();
            if(press)dragging=true;
            if(!ForkLessonPilot)
            {
                if(dragging)Sim.Aim(Scene.PointerX(mouse));
                else if(dx!=0)Sim.Aim(Sim.X+dx*(bench?.SawFormation==true&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))?.85:4.3)*Mathf.Min(.08f,Time.unscaledDeltaTime));
            }
            if((dragging && up) || space)Launch(false);
        }
        internal void Step(double dt)
        {
            if(PresentationBlocks)return;
            if(Workshop?.Visible==true)
            {
                if(Workshop.InTryout)return;
                if(InWorkshopService)StepWorkshopService(dt);
                else if(InWorkshopRaz)StepWorkshopRaz(dt);
                else if(InWorkshopPractice)StepWorkshopFork(dt);
                else if(spinVisualPilot)Scene.HideSpinNotice();
                return;
            }
            CampaignCoreHit? gatedCore=null;
            if(PumpCampaignService(dt)){ /* The decision consumes this frame, including a resume. */ }
            else if(Sim.State==Fall.Phase.Stopped)rest+=dt;
            else
            {
                bool wasFalling=Sim.State==Fall.Phase.Falling;
                var oldCharge=Sim.Charge;
                bool oldLoan=Sim.ForkStock;
                if(relay!=null&&wasFalling)
                {
                    if(relay.Flight==null)return;
                    StepRelay(dt);
                }
                else if(survey?.Active==true)Sim.TickSurveyed(dt,survey);
                else if(Quick?.Active==true)Sim.TickWithEarlyClock(dt,Quick);
                else if(ForkLessonPilot&&Sim.ForkRisk)forkClock.Tick(Sim,dt);
                else Sim.Tick(dt);
                Journey?.Observe(Sim);
                if(wasFalling&&Sim.State==Fall.Phase.Stopped&&!HoldForService())
                {
                    Quick?.Finish(Sim);survey?.Learn(Sim);
                    if(core51!=null&&Journey.TakeCore(out var candidate)&&core51.AttachCore(core51.ActiveRun,Sim,candidate))
                        gatedCore=candidate;
                    Economy?.Finish(Sim);
                    if(relay!=null&&Economy.LastFinish!=EconomyFinish.Paid)relayWriteError=true;
                }
                bool newLoan=!oldLoan&&Sim.ForkStock;
                if(newLoan)LessonToken?.Collect();
                if((oldCharge==Fall.ChargePhase.Ahead&&Sim.Charge==Fall.ChargePhase.Ready||newLoan)&&
                    (!proof||PlayerProof.Capturing))sound.ChargeFound();
            }
            Scene.Draw(rest,dt);
            Record.Show(Sim,dt);
            Controls.Show(Sim,Scene.Shake,rest,survey==null?null:Economy);
            Controls.ShowFastStart(Sim,Quick);
            Controls.ShowSurvey(Sim,survey);
            Loan?.Show(Sim,rest);
            LessonToken?.Show(Sim,Scene.VisibleRange.last,Scene.WasherWorkshopFocus,dt);
            if(!ServicePending)Wallet?.Show(Sim,Economy);
            if(core51!=null)
            {
                var verdict=core51.TakeOutcome();
                if(gatedCore.HasValue&&verdict!=Core51Outcome.None)
                {
                    LastCore=gatedCore.Value;
                    if(verdict==Core51Outcome.Win)PlayCoreFinale(gatedCore.Value);
                    else
                    {
                        Wallet?.NotifyCore51(verdict);
                        if(verdict==Core51Outcome.Reveal)firstCoreLook?.Committed(verdict,Sim,gatedCore.Value,FirstCoreSettledAttempt);
                    }
                }
            }
            else if(Journey!=null&&(bench?.FormationsRequired!=true||bench.AllSettled&&Economy?.LastFinish==EconomyFinish.Paid)&&Journey.TakeCore(out var hit))
            {
                LastCore=hit;
                PlayCoreFinale(hit);
            }
            firstCoreLook?.Draw(Sim,rest,lens,Scene,FirstCoreSettledAttempt);
            ShowJourneyStudy();
        }
        void PlayCoreFinale(in CampaignCoreHit hit)
        {
            if(!Ending.Kick(hit,Scene.WasherWorkshopFocus))return;
            Controls.SplashSurface(false);
            Wallet?.Hide();
        }
        internal void ShowNormalAfterEnding()
        {
            if(Ending?.Blocking==true)return;
            Controls.SplashSurface(true);
            Wallet?.Show(Sim,Economy);
            ShowJourneyStudy();
        }
        void ShowJourneyStudy()
        {
            if(!CampaignPilot||Workshop?.IsFullTree!=true)return;
            var m=Journey.Milestones;
            WorkshopReached flags=WorkshopReached.None;
            if(m.CompletedIntro)flags|=WorkshopReached.CompletedIntro;
            if(m.FirstBraced)flags|=WorkshopReached.FirstBraced;
            if(m.HasReached(CampaignPhase.Ground))flags|=WorkshopReached.Ground;
            if(m.HasReached(CampaignPhase.Garage))flags|=WorkshopReached.Basement;
            if(m.HasReached(CampaignPhase.Mantle))flags|=WorkshopReached.Mantle;
            if(m.PreCore)flags|=WorkshopReached.PreCore;
            if(core51?.Won??m.Completed)flags|=WorkshopReached.Core;
            // Pure unlock descriptions only. No fictional transfer,
            // account, purchasable ability or progression lock.
            PresentWorkshopMilestones(flags);
            Workshop.ShowTreeEntry(!PresentationBlocks&&Sim.State!=Fall.Phase.Falling);
        }
    }
}

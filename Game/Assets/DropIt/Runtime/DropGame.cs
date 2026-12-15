using System;
using UnityEngine;

namespace DropIt
{
    public sealed class DropGame : MonoBehaviour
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
        internal bool UsesMixed {get; private set;}
        internal ulong Availability {get; private set;}
        internal bool EconomyProof {get; private set;}
        internal EconomyMode EconomyAccess {get; private set;}
        internal EconomyFlow Economy {get; private set;}
        internal EconomyView Wallet {get; private set;}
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
        bool dragging, proof;
        double rest;
        int contacts;
        internal int Contacts=>contacts;

        void Awake()
        {
            string[] args=Environment.GetCommandLineArgs();
            bool Has(string flag)=>Array.IndexOf(args,flag)>=0;
            PickupProof=Has("-pickupProof")&&!Has("-devInfiniteMass")&&!Has("-legacyProof")&&!Has("-wave06Proof");
            CompactProof=Has("-compactProof");
            MixedProof=Has("-mixedProof");
            bool otherProof=Has("-dropProof")||Has("-legacyProof")||Has("-wave06Proof")||PickupProof||CompactProof||MixedProof;
            EconomyProof=Has("-economyProof");
            proof=otherProof||EconomyProof;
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
            bool pilot=Has("-economyPilot");
            UsesMixed=UsesUpper&&!Has("-shortTower")&&!pilot&&!EconomyProof&&(!otherProof||MixedProof)
                &&UpperTower.CanBuild(Availability,desk,boardDesk,conferenceFixture,bistroFixture,UpperProfile.Mixed24);
            InitDeck(entropy,explicitSeed?seed:(uint?)null);

            Scene=new Miniature(Sim,this,BoardFixture);
            Controls=new Hud(lens,BoardFixture,DeveloperMass,UsesUpper);
            EconomyAccess=EconomyEntry.Choose(pilot,EconomyProof,otherProof||DeveloperMass||BoardFixture||
                preserveSix||seedArg>=0,!Application.isBatchMode&&!Application.isEditor&&!Debug.isDebugBuild,UsesUpper);
            if(EconomyAccess!=EconomyMode.Off)
            {
                IEconomyStore store=EconomyAccess==EconomyMode.TestMemory?
                    new MemoryEconomyStore():new EconomyFile(Application.persistentDataPath);
                Economy=new EconomyFlow(store);
                Wallet=new EconomyView(lens);
            }
            // Pilot files don't share credits OR a high-water mark with normal releases.
            Record=new DepthMark(lens,proof||pilot||seedArg>=0||preserveSix||Has("-shortTower"),DeveloperMass||BoardFixture);
            sound=new Foley(gameObject);
            Sim.Contact+=OnContact;
            if(BoardFixture)Sim.Rebounded+=OnBounce;
            Sim.HitPause=!Has("-noFreeze");
            Scene.Shake=!Has("-noShake");
            ResetView();
        }
        void InitDeck(uint entropy,uint? explicitSeed)
        {
            if(BoardFixture)return;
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
            Sim.SetStack(initial,DeveloperMass,allowPickup:true);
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
        }
        void OnBounce(Fall.Bounce bounce)
        {
            if(!proof||PlayerProof.Capturing)sound.Rebound();
        }
        void ResetView()
        {
            CancelEconomy();
            contacts=0; rest=0; dragging=false;
            sound.Clear();
            Record.Cancel();
            Scene.Reset();
            Record.Show(Sim,0);
            Controls.Show(Sim,Scene.Shake);
            Wallet?.Show(Sim,Economy);
        }
        internal void Place(double x)
        {
            if(Sim.State==Fall.Phase.Falling)return;
            Sim.Aim(x);
            ResetView();
        }
        internal bool NewLayout()
        {
            if(BoardFixture||Sim.State==Fall.Phase.Falling)return false;
            if(ShortFixture)Sim.SetLayout(shortDeck.Next(),DeveloperMass);
            else Sim.SetStack(UsesUpper?upperDeck.Next():deck.Next(),DeveloperMass,allowPickup:true);
            ResetView();
            return true;
        }
        internal bool SeedForProof(uint seed)
        {
            if(!proof||BoardFixture||Sim.State==Fall.Phase.Falling)return false;
            InitDeck(seed^95097u,seed);
            ResetView();
            return true;
        }
        internal void Launch(bool repeat)
        {
            if(!(repeat?Sim.Retry():Sim.Release()))return;
            ResetView();
            Economy?.Begin(Sim);
            Record.Begin();
            Scene.BeginAttempt();
            if(!proof||PlayerProof.Capturing)sound.Drop();
        }
        internal void CancelEconomy()=>Economy?.Cancel();
        void OnDestroy()
        {
            CancelEconomy();
            Wallet?.Dispose();
        }

        void OnApplicationFocus(bool active)
        {
            if(!active)dragging=false;
        }
        void Update()
        {
            if(proof)return;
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
            if(Sim.State==Fall.Phase.Falling)
                InputStep(Input.mousePosition,press:Input.GetMouseButtonDown(0),charge:Input.GetKeyDown(KeyCode.E));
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
                    buyInsight:Wallet!=null&&Input.GetKeyDown(KeyCode.P));
            }
            Step(frame);
        }
        internal void InputStep(Vector2 mouse,bool press=false,bool up=false,int dx=0,
            bool space=false,bool retry=false,bool shake=false,bool freeze=false,Fall.BoardPlacement? boardKey=null,
            bool charge=false,bool buyInsight=false)
        {
            if(Sim.State==Fall.Phase.Falling)
            {
                if(charge||(press&&Controls.Click(mouse)==Hud.Action.Charge))
                {
                    if(Sim.ArmCharge()&&(!proof||PlayerProof.Capturing))sound.ChargeArmed();
                }
                return;
            }
            bool buyClick=false;
            bool walletClick=press&&Wallet!=null&&Wallet.Consume(mouse,out buyClick);
            if(Wallet!=null&&(walletClick||buyInsight))
            {
                dragging=false;
                if(buyClick||buyInsight)Economy.BuyInsight();
                Wallet.Show(Sim,Economy);
                return;
            }
            var action=press?Controls.Click(mouse):Hud.Action.None;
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
            if(BoardFixture&&Sim.State==Fall.Phase.Aiming&&(boardKey.HasValue||action>=Hud.Action.BoardOff))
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
            if(press)dragging=true;
            if(dragging)Sim.Aim(Scene.PointerX(mouse));
            else
            {
                if(dx!=0) Sim.Aim(Sim.X+dx*4.3*Mathf.Min(.08f,Time.unscaledDeltaTime));
            }
            if((dragging && up) || space)Launch(false);
        }
        internal void Step(double dt)
        {
            if(Sim.State==Fall.Phase.Stopped)rest+=dt;
            else
            {
                bool wasFalling=Sim.State==Fall.Phase.Falling;
                var oldCharge=Sim.Charge;
                Sim.Tick(dt);
                if(wasFalling&&Sim.State==Fall.Phase.Stopped)Economy?.Finish(Sim);
                if(oldCharge==Fall.ChargePhase.Ahead&&Sim.Charge==Fall.ChargePhase.Ready&&
                    (!proof||PlayerProof.Capturing))sound.ChargeFound();
            }
            Scene.Draw(rest);
            Record.Show(Sim,dt);
            Controls.Show(Sim,Scene.Shake);
            Wallet?.Show(Sim,Economy);
        }
    }
}

using System;
using UnityEngine;

namespace DropIt
{
    public sealed class DropGame : MonoBehaviour
    {
        [Header("Drop It • Blender prefab bindings")]
        public GameObject washer,office,desk,slab,penthouse,boardDesk;
        public Camera lens;
        public Material cream,orange;

        internal readonly Fall Sim=new Fall();
        internal Miniature Scene {get; private set;}
        internal Hud Controls {get; private set;}
        internal DepthMark Record {get; private set;}
        internal bool BoardFixture {get; private set;}
        internal bool DeveloperMass {get; private set;}
        Foley sound;
        TowerDeck deck;
        bool dragging, proof;
        double rest;
        int contacts;
        internal int Contacts=>contacts;

        void Awake()
        {
            string[] args=Environment.GetCommandLineArgs();
            bool Has(string flag)=>Array.IndexOf(args,flag)>=0;
            proof=Has("-dropProof")||Has("-legacyProof");
            DeveloperMass=Has("-devInfiniteMass");
            BoardFixture=!DeveloperMass&&(Has("-legacyProof")||Has("-devBoard"));
            if(proof)AudioListener.pause=true;
            int seedArg=Array.IndexOf(args,"-layoutSeed");
            uint seed=0;
            bool explicitSeed=seedArg>=0&&seedArg+1<args.Length&&uint.TryParse(args[seedArg+1],out seed);
            uint entropy=proof?4881u:unchecked((uint)DateTime.UtcNow.Ticks^(uint)Environment.TickCount);
            deck=new TowerDeck(entropy);
            if(!BoardFixture)
                Sim.SetLayout(explicitSeed?deck.First(seed):deck.Next(),DeveloperMass);

            Scene=new Miniature(Sim,this,BoardFixture);
            Controls=new Hud(lens,BoardFixture,DeveloperMass);
            Record=new DepthMark(lens,proof||seedArg>=0,DeveloperMass||BoardFixture);
            sound=new Foley(gameObject);
            Sim.Contact+=OnContact;
            if(BoardFixture)Sim.Rebounded+=OnBounce;
            Sim.HitPause=!Has("-noFreeze");
            Scene.Shake=!Has("-noShake");
            ResetView();
        }
        void Start()
        {
            if(proof)StartCoroutine(PlayerProof.Run(this));
        }
        void OnContact(Fall.Impact i)
        {
            contacts++;
            if(!proof||PlayerProof.Capturing)sound.Hit(i);
        }
        void OnBounce(Fall.Bounce bounce)
        {
            if(!proof||PlayerProof.Capturing)sound.Rebound();
        }
        void ResetView()
        {
            contacts=0; rest=0; dragging=false;
            sound.Clear();
            Record.Cancel();
            Scene.Reset();
            Record.Show(Sim,0);
            Controls.Show(Sim,Scene.Shake);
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
            Sim.SetLayout(deck.Next(),DeveloperMass);
            ResetView();
            return true;
        }
        internal bool SeedForProof(uint seed)
        {
            if(!proof||BoardFixture||Sim.State==Fall.Phase.Falling)return false;
            deck=new TowerDeck(seed^95097u);
            Sim.SetLayout(deck.First(seed),DeveloperMass);
            ResetView();
            return true;
        }
        internal void Launch(bool repeat)
        {
            if(!(repeat?Sim.Retry():Sim.Release()))return;
            ResetView();
            Record.Begin();
            Scene.BeginAttempt();
            if(!proof||PlayerProof.Capturing)sound.Drop();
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
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
                return;
            }
            if(Sim.State!=Fall.Phase.Falling)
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
                    Input.GetKeyDown(KeyCode.F1),Input.GetKeyDown(KeyCode.F2),boardKey);
            }
            Step(frame);
        }
        internal void InputStep(Vector2 mouse,bool press=false,bool up=false,int dx=0,
            bool space=false,bool retry=false,bool shake=false,bool freeze=false,Fall.BoardPlacement? boardKey=null)
        {
            if(Sim.State==Fall.Phase.Falling)return;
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
            else Sim.Tick(dt);
            Scene.Draw(rest);
            Record.Show(Sim,dt);
            Controls.Show(Sim,Scene.Shake);
        }
    }
}

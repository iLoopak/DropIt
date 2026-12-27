using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One retained, anonymous presentation world. It never loads Wave0 again,
    // takes over the campaign camera, or creates DropGame, receipt, PB or save.
    // Its camera paints only an opaque texture displayed over the same card.
    internal sealed partial class WorkshopPracticeView : IDisposable
    {
        readonly WorkshopForkSession session;
        readonly RazPracticeSession raz;
        readonly Fall.ServicePracticeSession service;
        Fall Body=>session?.Sim??raz?.Sim??service.Sim;
        readonly int layer;
        Scene world;
        GameObject stageRoot;
        Miniature stage;
        Camera viewLens,hostLens;
        bool hostMaskHeld,hostHadLayer;
        SideLoanView loan;
        ForkTokenView token;
        RenderTexture target;
        bool disposed;
        internal bool Active=>session?.Active??raz?.Active??service.Active;
        internal bool ServiceFinished=>service?.Finished==true;
        internal bool ServiceSeam=>service?.ComparingSeam==true;
        internal Fall.ServicePracticeSession.Stage ServiceStage=>service.State;
        internal double ServiceWindow=>service.Remaining;
        internal bool ServicePop=>service.ShowPop;
        bool serviceKey,servicePointer,serviceHit;
        internal bool IsRaz=>raz!=null;
        internal RenderTexture Texture=>target;
        internal Fall.Phase Phase=>Body.State;
        internal ForkPracticeResult Outcome=>session?.Outcome??ForkPracticeResult.None;
        internal RazPracticeOutcome RazOutcome=>raz?.Outcome??RazPracticeOutcome.None;
        internal bool RazReady=>raz?.Ready==true;
        internal bool ComparingSeam=>raz!=null&&raz.Sim.AimX==raz.Sim.Stack.CertifiedX;

        internal static int FreeLayer()
        {
            // Avoid layer 31 (Unity Editor preview) and existing project layers.
            uint used=0;
            for(int i=0;i<SceneManager.sceneCount;i++)
            {
                var scene=SceneManager.GetSceneAt(i);
                if(!scene.IsValid()||!scene.isLoaded)continue;
                foreach(var root in scene.GetRootGameObjects())
                    foreach(var node in root.GetComponentsInChildren<Transform>(true))used|=1u<<node.gameObject.layer;
            }
            for(int i=30;i>=24;i--)
                if((used&(1u<<i))==0&&string.IsNullOrEmpty(LayerMask.LayerToName(i)))return i;
            return -1;
        }
        internal WorkshopPracticeView(DropGame host,TowerStack plan,int layer,bool reducedMotion)
        {
            if(layer<24||layer>30||!host.lens)throw new ArgumentException("No isolated practice camera layer.");
            this.layer=layer;hostLens=host.lens;
            if(plan?.IsRazShortPractice==true)raz=new RazPracticeSession(plan);
            else if(plan?.IsServiceShortPractice==true)service=new Fall.ServicePracticeSession(plan);
            else session=new WorkshopForkSession(plan);
            var active=SceneManager.GetActiveScene();
            try
            {
                string prefix=service!=null?"DropIt.WorkshopService.":IsRaz?"DropIt.WorkshopRaz.":"DropIt.WorkshopFork.";
                world=SceneManager.CreateScene(prefix+host.GetInstanceID(),
                    new CreateSceneParameters(LocalPhysicsMode.Physics3D));
                if(!SceneManager.SetActiveScene(world))throw new InvalidOperationException("Practice scene couldn't open.");
                stageRoot=new GameObject("Workshop practice · transient island");
                var cameraObject=new GameObject("Workshop practice · picture");
                viewLens=cameraObject.AddComponent<Camera>();
                viewLens.CopyFrom(host.lens);
                viewLens.enabled=false; // not a frame is sent to the main display
                viewLens.clearFlags=CameraClearFlags.SolidColor;
                var background=host.lens.backgroundColor;
                viewLens.backgroundColor=new Color(background.r,background.g,background.b,1);
                viewLens.rect=new Rect(0,0,1,1);
                viewLens.depth=host.lens.depth-1;
                viewLens.cullingMask=1<<layer;
                // A separate render target also keeps all practice HUD layers
                // and world pieces out of the game's ordinary receipt view.
                SetSize();
                stage=new Miniature(Body,host,false,reducedMotion:reducedMotion,practiceLens:viewLens){Shake=!reducedMotion};
                if(session!=null)
                {
                    loan=new SideLoanView(viewLens,lesson:true);
                    token=new ForkTokenView(host.cream,host.orange,reducedMotion);
                }
                stage.Reset();
                foreach(var root in world.GetRootGameObjects())
                    if(root!=stageRoot)root.transform.SetParent(stageRoot.transform,true);
                AssignLayer();
                stageRoot.SetActive(false);
                viewLens.enabled=true;
            }
            catch
            {
                // The caller marks the card unavailable and stays on it; never
                // fall through to a campaign click because a prefab is missing.
                if(stageRoot)stageRoot.SetActive(false);
                if(viewLens)viewLens.enabled=false;
                if(world.IsValid()&&world.isLoaded)
                    foreach(var root in world.GetRootGameObjects())root.SetActive(false);
                SceneManager.SetActiveScene(active);
                Dispose();
                throw;
            }
            finally { if(active.IsValid()&&active.isLoaded)SceneManager.SetActiveScene(active); }
        }
        void AssignLayer()
        {
            foreach(var item in stageRoot.GetComponentsInChildren<Transform>(true))item.gameObject.layer=layer;
        }
        void SetSize()
        {
            int sw=Mathf.Max(16,Screen.width),sh=Mathf.Max(16,Screen.height);
            float fit=Mathf.Min(1,1800f/Mathf.Max(sw,sh));
            int w=Mathf.Max(16,Mathf.RoundToInt(sw*fit)),h=Mathf.Max(16,Mathf.RoundToInt(sh*fit));
            if(target&&target.width==w&&target.height==h)return;
            var next=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32)
                {name="Workshop practice picture",hideFlags=HideFlags.DontSave};
            if(!next.Create()){Object.Destroy(next);throw new InvalidOperationException("Practice picture unavailable.");}
            var old=target;
            target=next;
            viewLens.targetTexture=target;
            viewLens.aspect=(float)w/h;
            if(old){old.Release();Object.Destroy(old);}
        }
        internal bool Open()
        {
            if(disposed||!(session?.Open()??raz?.Open()??service.Open()))return false;
            serviceKey=servicePointer=serviceHit=false;
            SetSize();
            ResetPresentation();
            // Only the newly reserved drill layer is excluded from the
            // host camera. No position, target, clear mode or other layer moves.
            int bit=1<<layer;
            hostHadLayer=(hostLens.cullingMask&bit)!=0;
            hostLens.cullingMask&=~bit;
            hostMaskHeld=true;
            stageRoot.SetActive(true);
            Draw(0);
            return true;
        }
        internal void Input(Vector2 mouse,bool press,int lane,int impulse,bool release,bool retry)
        {
            if(session?.Active!=true)return;
            var point=new Vector2(mouse.x*target.width/Mathf.Max(1,Screen.width),
                mouse.y*target.height/Mathf.Max(1,Screen.height));
            if(Phase==Fall.Phase.Falling)
            {
                int d=impulse!=0?impulse:press?loan.Click(point):0;
                if(d!=0)loan.ObservePress(session.Sim,d,session.Press(d));
            }
            else
            {
                if(impulse!=0&&Phase==Fall.Phase.Stopped)
                    loan.ObservePress(session.Sim,impulse,session.Press(impulse));
                int l=lane!=0?lane:press?loan.ClickFork(point):0;
                if(l!=0&&session.Choose(l))ResetPresentation();
                else if((release||retry&&Phase==Fall.Phase.Stopped)&&session.Start(Phase==Fall.Phase.Stopped))
                {
                    ResetPresentation();
                    stage.BeginAttempt();
                }
            }
            Draw(0);
        }
        internal void InputRaz(bool release,bool activate,int lane)
        {
            if(!Active||!IsRaz)return;
            if(Phase==Fall.Phase.Falling)
            {
                if(activate)raz.PressE();
            }
            else if(Phase==Fall.Phase.Stopped&&lane is (1 or 2))
            {
                if(raz.SelectComparisonSeam(lane==2))ResetPresentation();
            }
            else if(release&&raz.Start())
            {
                ResetPresentation();
                stage.BeginAttempt();
            }
            Draw(0);
        }
        internal void InputService(bool release,int lane,bool key,bool pointer,bool hit)
        {
            if(service?.Active!=true)return;
            serviceKey=key;servicePointer=pointer;serviceHit=hit;
            if(lane!=0&&service.Choose(lane))ResetPresentation();
            else if(release&&service.Start())
            {
                ResetPresentation();
                stage.BeginAttempt();
            }
        }
        internal void SuspendServiceInput()=>service?.SuspendInput();
        void ResetPresentation()
        {
            stage.Reset();loan?.ResetPractice();token?.Reset();
            AssignLayer();
        }
        void Draw(double dt)
        {
            stage.Draw(session?.Rest??raz?.Rest??service.Rest,dt);
            loan?.Show(Body);
            token?.Show(Body,stage.VisibleRange.last,stage.WasherWorkshopFocus,dt);
        }
        internal bool Step(double dt,bool focused=true)
        {
            if(!Active||!double.IsFinite(dt)||dt<0)return false;
            SetSize();
            if(service!=null)
            {
                bool spent=service.Spent;
                service.Step(dt,serviceKey,servicePointer,serviceHit,focused);
                if(!spent&&service.Spent)stage.RevealServicePracticeHatch();
                Draw(dt);
                return false;
            }
            if(IsRaz)
            {
                raz.Step(dt,focused);Draw(dt);
                return false; // allow A/B and compare until returning on purpose
            }
            bool hadStock=session.Sim.ForkStock;
            session.Step(dt);
            if(!hadStock&&session.Sim.ForkStock)token.Collect();
            Draw(dt);
            return session.ShouldReturn;
        }
        internal ForkPracticeResult Close(bool showResult)
        {
            if(stageRoot)stageRoot.SetActive(false);
            if(hostMaskHeld)
            {
                hostMaskHeld=false;
                if(hostLens&&hostHadLayer)hostLens.cullingMask|=1<<layer;
            }
            if(service!=null){service.Leave();return ForkPracticeResult.None;}
            if(raz!=null){raz.Leave(showResult);return ForkPracticeResult.None;}
            return session.Leave(showResult);
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            Close(false);
            loan?.Dispose();token?.Dispose();stage?.DisposeWorkshopView();
            if(viewLens)viewLens.targetTexture=null;
            if(target){target.Release();Object.Destroy(target);}
            if(world.IsValid()&&world.isLoaded&&SceneManager.GetActiveScene()!=world)SceneManager.UnloadSceneAsync(world);
        }
    }
}

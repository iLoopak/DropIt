using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // FBX pivots stay in their authored spaces. Store each pose in the prefab's
    // metre frame, not the raw child's potentially redirected/scaled axes.
    internal readonly struct Part
    {
        public readonly Transform frame, t;
        public readonly Vector3 p, scale;
        readonly Quaternion q;
        public Part(Transform parent,string label,bool required=true)
        {
            frame=parent; t=Find(parent,label,required);
            p=t?parent.InverseTransformPoint(t.position):Vector3.zero;
            q=t?Quaternion.Inverse(parent.rotation)*t.rotation:Quaternion.identity;
            scale=t?t.localScale:Vector3.one;
        }
        public static Transform Find(Transform parent,string label,bool required=true)
        {
            foreach(var item in parent.GetComponentsInChildren<Transform>(true))
                if(item.name==label)return item;
            if(required)throw new InvalidOperationException(parent.name+" missing "+label);
            return null;
        }
        public void Pose(Vector3 offset,Vector3 tilt)
        {
            if(t)t.SetPositionAndRotation(frame.TransformPoint(p+offset),frame.rotation*Quaternion.Euler(tilt)*q);
        }
        public void Pose(ImpactChoreography.Pose motion)
            => Pose(new Vector3(motion.X,motion.Y,motion.Z),new Vector3(motion.Pitch,motion.Yaw,motion.Roll));
        public void Show(bool on)
        {
            if(t&&t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);
        }
    }

    internal sealed class Miniature
    {
        readonly Fall sim;
        readonly Transform machine;
        readonly Part sock, hatch;
        readonly WasherSpinVisual spinVisual;
        readonly DropGame art;
        CampaignStrataView strataView;
        DeepLandmarkView monuments;
        Bay[] rooms=Array.Empty<Bay>();
        StackFixture[] fixtures=Array.Empty<StackFixture>();
        Transform stage;
        TowerStack displayed;
        StreamedCutaway streamed;
        readonly UpperWindow upperWindow;
        public (int shell,int fixture,int binds) StreamStock=>(streamed?.NumShells??0,streamed?.NumFixtures??0,streamed?.Bindings??0);
        public int CampaignParts=>streamed?.CampaignParts??0;
        internal CampaignSmash Smash=>streamed?.Smash;
        internal CampaignSmash Kitchen=>streamed?.Kitchen;
        internal PlantSmashRoster Plant=>streamed?.Plant;
        internal bool CheckPlantSmash(int rank,out int pieces)
        {pieces=0;return streamed!=null&&streamed.CheckPlantSmash(rank,out pieces);}
        internal HotelSmashRoster Hotel=>streamed?.Hotel;
        internal bool CheckHotelSmash(int rank,out int pieces)
        {pieces=0;return streamed!=null&&streamed.CheckHotelSmash(rank,out pieces);}
        internal bool HotelFurnishingsAt(int rank)=>streamed?.HotelFurnishingsAt(rank)==true;
        internal CaveSmashRoster Cave=>streamed?.Cave;
        internal CaveSmashRoster Fossil=>streamed?.Fossil;
        internal bool CaveStockAt(int rank)=>streamed?.CaveStockAt(rank)==true;
        internal bool CheckCaveSmash(int rank,out int pieces,bool fossil=false)
        {pieces=0;return streamed!=null&&streamed.CheckCaveSmash(rank,out pieces,fossil);}
        internal ClericalSmashRoster Clerical=>streamed?.Clerical;
        internal bool ClericalStockAt(int rank)=>streamed?.ClericalStockAt(rank)==true;
        internal bool CheckClericalSmash(int rank,out int pieces)
        {
            pieces=0;return streamed!=null&&streamed.CheckClericalSmash(rank,out pieces);
        }
        internal GarageSmashRoster Garage=>streamed?.Garage;
        internal bool CheckGarageSmash(int rank,out int pieces)
        {
            pieces=0;return streamed!=null&&streamed.CheckGarageSmash(rank,out pieces);
        }
        internal ArchiveSmashRoster Archive=>streamed?.Archive;
        internal bool CheckApartmentSmash(int rank,out int pieces)
        {pieces=0;return streamed!=null&&streamed.CheckApartmentSmash(rank,out pieces);}
        internal bool CheckArchiveSmash(int rank,out int pieces)
        {pieces=0;return streamed!=null&&streamed.CheckArchiveSmash(rank,out pieces);}
        internal bool CheckSmash(out int pieces,bool home=false)
        {pieces=0;return streamed!=null&&streamed.CheckSmash(out pieces,home);}
        internal bool HasStructuralSlab(int storey)=>LiveBay(storey)?.StructuralTilesVisible??false;
        internal bool HasFracturedSlab(int storey)=>LiveBay(storey)?.Broken??false;
        internal bool TryCoreFirstContact(int rank,out MeshFilter core,out MeshFilter rear)
        {
            core=rear=null;
            return !isolatedPractice&&streamed!=null&&streamed.TryCoreFirstContact(rank,out core,out rear);
        }
        Bay LiveBay(int storey)=>streamed!=null&&storey>=streamed.First&&storey<=streamed.Last?
            streamed.BayAt(storey):null;
        public int RoomStyle(int i)=>streamed?.StyleAt(i)??0;
        Bay BayAt(int i)=>streamed!=null?streamed.BayAt(i):rooms[i];
        StackFixture FixtureAt(int i)=>streamed!=null?streamed.FixtureAt(i):fixtures[i];
        int visibleFirst,visibleLast=-1;
        public int ActiveRooms
        {
            get
            {
                if(streamed!=null)return streamed.Active;
                int count=0;
                foreach(var room in rooms)if(room.Anchor.gameObject.activeSelf)count++;
                return count;
            }
        }
        internal (int total,int visible,int followed,ulong pose,float error) RubbleSnapshot()
        {
            // Queried by the standalone proof only, not a per-frame HUD/stat.
            int total=0,visible=0,followed=0;
            ulong pose=14695981039346656037UL;
            float error=0;
            if(streamed!=null)streamed.RubbleSnapshot(ref total,ref visible,ref followed,ref pose,ref error);
            else foreach(var room in rooms)room.RubbleSnapshot(ref total,ref visible,ref followed,ref pose,ref error);
            return (total,visible,followed,pose,error);
        }
        public (int first,int last) VisibleRange=>(visibleFirst,visibleLast);
        internal PracticeBeam PracticeFace(int storey)=>streamed?.PracticeFace(storey);
        internal void RevealServicePracticeHatch()
        {
            int brace=Fall.ServicePracticeSession.Brace;
            var bay=LiveBay(brace);
            if(!isolatedPractice||sim.Stack?.IsServiceShortPractice!=true||!sim.IsOpen(brace)||bay?.PracticeFace==null)
                throw new InvalidOperationException("The private practice hatch is not in view.");
            bay.RevealServiceHatch((float)sim.X);
            cord.RevealServicePracticeAperture(sim);
            rubble.Open(brace,(float)sim.X,sim.Time);
            impacted=false;
        }
        internal void RevealCampaignServiceHatch()
        {
            int brace=Fall.CampaignServiceRun.Brace;
            if(isolatedPractice||sim.Stack?.Campaign==null||!sim.IsOpen(brace))return;
            LiveBay(brace)?.RevealServiceHatch((float)sim.X);
            cord.RevealServiceAperture(brace,(float)sim.X,sim);
            rubble.Open(brace,(float)sim.X,sim.Time);
            impacted=false;
        }
        internal void DisposePractice()=>streamed?.DisposePractice();
        internal void DisposeWorkshopView()
        {
            if(!isolatedPractice)return;
            sim.Contact-=Hit;
            DisposePractice();
            MassView?.DisposePractice();
            cord.Dispose();
        }
        readonly bool isolatedPractice;
        readonly Table table;
        readonly PowerCordView cord;
        internal PowerCordView Cord=>cord;
        readonly RubbleCourse.Surfaces rubble=new RubbleCourse.Surfaces();
        public MassChargeView MassView {get;}
        public BounceBoardView Board {get;}
        public bool HasExecutive {get;}
        public float TableX => table!=null?table.X:FixtureAt(0).X;
        public int RoomCount=>streamed!=null?displayed.FloorCount:rooms.Length;
        public bool IsOpen(int index)=>BayAt(index).Broken; // visual probe, live storeys only in Mixed24
        public int WeakMask(int index)=>BayAt(index).VisibleWeakMask;
        public float FixtureX(int index)=>FixtureAt(index)?.X??0;
        public bool HasFixture(int index)=>FixtureAt(index)!=null;
        public Vector2 DressingOffsets(int index)=>BayAt(index).VisualSockets;
        public (int a,int b) DressingMeshes(int index)=>BayAt(index).VisualMeshes;
        public int OpenedCount
        {
            get
            {
                if(streamed!=null)return sim.OpenedCount;
                int count=0;
                foreach(var room in rooms)if(room.Broken)count++;
                return count;
            }
        }
        public float SupportX(int index)=>BayAt(index).SupportX;
        public float SeamX => BayAt(1).VisibleSeamX;
        readonly LineRenderer rail, clamp;
        LineRenderer timedTape,timedCoil,timedStroke,padFoot,padTarget,recallMark,flightRibbon,flightCore;
        ExcursionView outside;
        readonly Material exteriorLitSource;
        ExcursionCueView exteriorCues;
        readonly SoftFootprint contact;
        readonly Camera cam;
        readonly float stockFar,stockFov;
        readonly Color stockSky;
        readonly TechnicalShaftView shaft;
        readonly bool landingReducedMotion;
        readonly CampaignPhasePopView phasePop;
        bool landingPilot;
        internal LandingFrame.Plan LandingPlan {get; private set;}
        internal TechnicalShaftView Shaft=>shaft;
        internal double LandingBlend {get; private set;}
        Fall.Impact last;
        bool impacted;
        float age;
        uint attempt;
        public bool Shake=true;
        public bool Clean
        {
            get
            {
                if(!rubble.Clean||impacted||(table!=null&&!table.Clean)||(Board!=null&&!Board.Clean))return false;
                if(streamed!=null)return streamed.Clean;
                foreach(var room in rooms)if(!room.Clean)return false;
                foreach(var fixture in fixtures)if(fixture!=null&&!fixture.Clean)return false;
                return true;
            }
        }
        public int Holes => streamed!=null?sim.OpenMask&7:(rooms[0].Broken?1:0)|(rooms[1].Broken?2:0)|(rooms[2].Broken?4:0);
        public Miniature(Fall fall, DropGame assets,bool boardFixture,bool spinPreview=false,bool reducedMotion=false,
            Camera practiceLens=null)
        {
            sim=fall;
            art=assets;
            isolatedPractice=practiceLens!=null;
            if(art.UsesUpper)upperWindow=new UpperWindow();
            cam=isolatedPractice?practiceLens:assets.lens;
            stockFar=cam.farClipPlane;stockFov=cam.fieldOfView;stockSky=cam.backgroundColor;
            cam.transform.rotation=Quaternion.Euler(4,-9,0);
            landingPilot=!isolatedPractice&&art.LandingViewPilot;
            landingReducedMotion=reducedMotion;
            if(!isolatedPractice&&art.CampaignPilot&&Array.IndexOf(Environment.GetCommandLineArgs(),"-campaignPhasePop")>=0)
                phasePop=new CampaignPhasePopView(cam,reducedMotion);
            if(landingPilot)shaft=new TechnicalShaftView(cam,art.cream);
            machine=Object.Instantiate(assets.washer).transform;
            if(spinPreview)spinVisual=WasherSpinVisual.Open(machine,cam,reducedMotion);
            var artFrame=spinVisual?.RenderPivot??machine;
            exteriorLitSource=Part.Find(artFrame,"Washer_Body").GetComponent<Renderer>().sharedMaterial;
            sock=new Part(artFrame,"Sock");
            hatch=new Part(artFrame,"Washer_Door");
            HasExecutive=!boardFixture;
            if(HasExecutive&&(!assets.penthouse||!assets.boardDesk))
                throw new InvalidOperationException("Executive rooms are not bound. Run the standard Unity build once.");
            if(sim.Stack==null)
            {
                rooms=new Bay[Fall.LowestFloor+1];
                for(int i=0;i<rooms.Length;i++)rooms[i]=new Bay(assets,i,HasExecutive&&i==0);
                visibleLast=rooms.Length-1;
                table=new Table(HasExecutive?assets.boardDesk:assets.desk);
            }
            else Refit(sim.Stack);
            cord=new PowerCordView(artFrame,cam,releaseWithView:isolatedPractice);
            rail=PathRibbon.Create("Overhead rail",assets.cream,.052f);
            clamp=PathRibbon.Create("Travelling clip",assets.orange,.135f);
            contact=new SoftFootprint();
            if(boardFixture)Board=new BounceBoardView(sim,assets);
            if(sim.Stack!=null&&!sim.DeveloperMass&&(!isolatedPractice||sim.Stack.IsRazShortPractice))
                MassView=new MassChargeView(sim,assets,reducedMotion:isolatedPractice&&reducedMotion);
            sim.Contact+=Hit;
        }
        void Refit(TowerStack tower)
        {
            if(UpperTower.IsMixed(tower)||tower.Fork.IsShort||tower.IsServiceShortPractice||tower.Campaign!=null)
            {
                if(streamed==null||!streamed.CanHost(tower))
                {
                    streamed?.DisposeMantlePreview();
                    if(stage){stage.gameObject.SetActive(false);Object.Destroy(stage.gameObject);}
                    stage=new GameObject("Streamed mixed-use cutaway").transform;
                    streamed=new StreamedCutaway(art,stage,tower,isolatedPractice);
                    rooms=Array.Empty<Bay>();fixtures=Array.Empty<StackFixture>();
                }
                displayed=tower;
                return;
            }
            if(tower.FloorCount>UpperTower.TrialCount)
                throw new InvalidOperationException("The selected recipe is a capacity test, not a built tower.");
            streamed?.DisposeMantlePreview();
            if(stage){stage.gameObject.SetActive(false);Object.Destroy(stage.gameObject);}
            streamed=null;
            displayed=tower;
            stage=new GameObject("Authored floor stack").transform;
            rooms=new Bay[tower.FloorCount];
            fixtures=new StackFixture[rooms.Length];
            for(int i=0;i<rooms.Length;i++)
            {
                var layout=tower[i];
                rooms[i]=new Bay(art,i,false,stage,art.Room(layout.Shell),layout,tower.Dressing(i));
                if(layout.Fixture!=FloorFixture.None)
                    fixtures[i]=new StackFixture(art,rooms[i].Anchor,i,layout);
            }
            visibleFirst=0;visibleLast=rooms.Length-1;
        }
        void SyncWindow()
        {
            if(streamed!=null)
            {
                streamed.Sync(sim);
                visibleFirst=streamed.First;visibleLast=streamed.Last;
                return;
            }
            if(upperWindow==null)return;
            upperWindow.Sync(sim);
            int first=upperWindow.First,last=upperWindow.Last;
            if(first==visibleFirst&&last==visibleLast)return;
            // Keep the hot strip continuous. Hidden rooms still have a real
            // index and physical contact, so long frame sweeps do not alias.
            for(int i=visibleFirst;i<=visibleLast;i++)
                if(i<first||i>last)rooms[i].Anchor.gameObject.SetActive(false);
            for(int i=first;i<=last;i++)
                if(i<visibleFirst||i>visibleLast)rooms[i].Anchor.gameObject.SetActive(true);
            visibleFirst=first;visibleLast=last;
        }
        public void BeginAttempt() { unchecked { attempt++; } rubble.Start(attempt); }
        void Hit(Fall.Impact impact)
        {
            SyncWindow();
            impacted=true;last=impact;
            if(sim.Stack!=null)
            {
                uint take=unchecked(attempt+(uint)(impact.Storey*23));
                if(!impact.IsFixture&&sim.IsOpen(impact.Storey))
                    rubble.Open(impact.Storey,(float)impact.X,impact.Time+ImpactChoreography.OpenAt);
                if(!isolatedPractice&&sim.Strata is StrataSnapshot&&
                    (impact.StrataBit!=0||impact.IsCoreTarget||impact.Storey==sim.Stack.Campaign.CoreCeiling))
                {monuments??=new DeepLandmarkView(art.cream,landingReducedMotion);monuments.Hit(sim,impact);}
                if(impact.StrataBit!=0)
                {
                    if(!isolatedPractice&&sim.Strata is StrataSnapshot)
                    {strataView??=new CampaignStrataView(art.cream,landingReducedMotion);strataView.Hit(sim,impact);}
                    return; // custom bracket; never fire a different stock prop on this bay
                }
                if(streamed!=null)streamed.Strike(impact,take);
                else if(impact.IsFixture)fixtures[impact.Storey].Strike(impact,take);
                else rooms[impact.Storey].Strike(impact,ImpactChoreography.Make(take,impact));
                return;
            }
            if(impact.Floor<0)
            {
                var inTable=new Fall.Impact(-1,impact.X-sim.Layout.DeskX,impact.Time,impact.Speed,impact.Resistance);
                table.Fold(impact.Time,ImpactChoreography.Make(attempt,inTable));
            }
            else rooms[impact.Floor].Strike(impact,ImpactChoreography.Make(attempt,impact));
        }
        public void Reset(bool preserveSpin=false)
        {
            outside?.Reset();exteriorCues?.Reset();phasePop?.Reset();strataView?.Reset();monuments?.Reset();
            if(!preserveSpin)spinVisual?.Reset();
            impacted=false;
            age=0;
            if(sim.Stack!=null)
            {
                if(!ReferenceEquals(sim.Stack,displayed))Refit(sim.Stack);
                if(streamed!=null)streamed.Begin(sim);
                else
                {
                    upperWindow?.Begin(sim.Stack);
                    foreach(var room in rooms)room.ResetStack();
                    foreach(var fixture in fixtures)fixture?.Reset();
                }
            }
            else
            {
                table.Reset((float)sim.Layout.DeskX);
                Board?.Reset();
                foreach(var room in rooms)room.Reset(sim.Layout);
            }
            rubble.Reset(sim.Stack?.FloorCount??0,sim.Stack);
            cord.Reset();
            Draw(0);
        }
        internal Vector3 WasherWorkshopFocus=>machine.TransformPoint(new Vector3(-.10f,-.08f,-.68f));
        internal bool WorkshopFocusVisible
        {
            get
            {
                if(!machine||!machine.gameObject.activeInHierarchy||!cam||!cam.isActiveAndEnabled)return false;
                Vector3 p=cam.WorldToViewportPoint(WasherWorkshopFocus);
                return p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1&&p.z>=cam.nearClipPlane&&p.z<=cam.farClipPlane;
            }
        }
        public float PointerX(Vector2 pos)
        {
            var ray=cam.ScreenPointToRay(pos);
            return Mathf.Clamp(ray.GetPoint(-ray.origin.z/ray.direction.z).x,-Fall.AimLimit,Fall.AimLimit);
        }
        internal WasherSpinVisual SpinView=>spinVisual;
        internal Vector3 WasherMountedPosition=>machine.position;
        // Snapshot the canonical aiming render only once. The presentation
        // moves the same live mesh and its visual clamp; AimX, Bottom, contacts
        // and the sole normal camera follow remain untouched.
        internal readonly struct SplashMount
        {
            public readonly Vector3 Machine,PortFocus,Hook,Look;
            public readonly Quaternion Rotation;
            public readonly float Size;
            public SplashMount(Vector3 machine,Quaternion rotation,Vector3 portFocus,Vector3 hook,Vector3 look,float size)
            {Machine=machine;Rotation=rotation;PortFocus=portFocus;Hook=hook;Look=look;Size=size;}
        }
        internal SplashMount ReadSplashMount()=>new SplashMount(machine.position,machine.rotation,WasherWorkshopFocus,
            Quaternion.Inverse(machine.rotation)*(clamp.GetPosition(1)-machine.position),
            cam.transform.position+cam.transform.forward*34,cam.orthographicSize);
        internal void PoseSplashMount(SplashMount home,SplashFrame frame,double aspect)
        {
            if(sim.State!=Fall.Phase.Aiming||!cam||!machine||clamp.positionCount<2)return;
            var rotation=home.Rotation*Quaternion.Euler(0,(float)frame.Yaw,(float)frame.Roll);
            machine.SetPositionAndRotation(home.Machine+Vector3.up*(float)frame.Lift,rotation);
            sock.Pose(Vector3.zero,new Vector3(-2*(float)frame.Roll,0,(float)frame.Roll));
            clamp.SetPosition(1,machine.position+rotation*home.Hook);

            // Same pitch/elevation convention as Track(). The ordinary scene
            // still owns framing once the one-shot handoff has completed.
            float close=(float)StartupSplashTiming.CloseSize(aspect),blend=(float)frame.Close;
            float scale=Mathf.Clamp((float)aspect,.55f,4f);
            float left=(float)(StartupSplashTiming.ViewportX(aspect)-.5)*2*close*scale;
            float down=(float)(StartupSplashTiming.ViewportY(aspect)-.5)*2*close;
            var focus=home.PortFocus+Vector3.up*(float)frame.Lift-cam.transform.right*left-cam.transform.up*down;
            var look=Vector3.Lerp(home.Look,focus,blend);
            cam.orthographicSize=Mathf.Lerp(home.Size,close,blend);
            cam.transform.position=look-cam.transform.forward*34;
            art.Skyline?.Draw(look,sim.MaxDepth);
            cord.Draw(sim,0,true);
        }
        internal void RestoreSplashMount()
        {if(sim.State==Fall.Phase.Aiming&&cam&&machine)Draw(0);}
        internal void ToggleSpinPreview()
        {
            if(sim.State==Fall.Phase.Aiming)spinVisual?.Toggle(sim.Stack?.Seed??sim.Layout.Seed);
        }
        internal void SpinRelease()=>spinVisual?.Release(sim.Time);
        internal void HideSpinNotice()=>spinVisual?.HideNotice();
        internal void DisposeSpinVisual()=>spinVisual?.Dispose();
        internal void DisposeLandingView()
        {
            shaft?.Dispose();
            phasePop?.Dispose();strataView?.Dispose();monuments?.Dispose();
            if(recallMark)Object.Destroy(recallMark.gameObject);
            if(padFoot)Object.Destroy(padFoot.gameObject);if(padTarget)Object.Destroy(padTarget.gameObject);
            if(flightRibbon)Object.Destroy(flightRibbon.gameObject);
            if(flightCore)Object.Destroy(flightCore.gameObject);
            exteriorCues?.Dispose();exteriorCues=null;
            if(outside!=null){outside.Dispose();outside=null;if(cam){cam.orthographic=true;cam.farClipPlane=stockFar;cam.fieldOfView=stockFov;cam.backgroundColor=stockSky;}}
        }
        internal bool SetLandingForProof(bool enable)
        {
            if(!art.LandingViewProof||shaft==null)return false;
            landingPilot=enable;
            return true;
        }
        public void Draw(double rest,double visualDt=0)
        {
            SyncWindow();
            double now=sim.Time+rest;
            float x=(float)sim.X,b=(float)sim.Bottom,v=(float)sim.Velocity;
            if(!isolatedPractice&&sim.ExcursionFitted)outside??=new ExcursionView(exteriorLitSource);
            outside?.Present(sim,rest,landingReducedMotion);
            if(!isolatedPractice&&sim.ExcursionFitted)exteriorCues??=new ExcursionCueView(art.cream,art.orange);
            exteriorCues?.Present(sim,rest,landingReducedMotion);
            if(sim.InExcursion)x=(float)sim.WorldX;
            bool aiming=sim.State==Fall.Phase.Aiming;
            bool landed=sim.State==Fall.Phase.Stopped;
            age=impacted?(float)(now-last.Time):8f;
            float jolt=age<.34f?Mathf.Exp(-age*12f):0;
            float flex=landed?.058f*Bend(age):0;
            float bounce=landed?.16f*Mathf.Abs(Mathf.Sin(age*23))*Mathf.Exp(-age*9):0;
            float tilt=aiming?0:Mathf.Sin((float)now*3.1f)*v*1.25f;
            tilt+=jolt*9*Mathf.Sin(age*30);
            if(sim.InPadArc&&!landingReducedMotion){var p=sim.PadAt(sim.PadSpent-1);tilt-=p.Dir*12*Mathf.Sin(Mathf.PI*(float)((now-p.Time)/p.Duration));}
            if(sim.RotorFitted&&sim.RotorSpent>0&&!landingReducedMotion)
            {
                // Brief bank away from the impulse, settled back to the
                // physical path. No camera displacement or invisible force.
                float u=Mathf.Clamp01((float)((now-sim.RotorLastTime)/.40));
                tilt-=sim.RotorLastSide*16*Mathf.Sin(Mathf.PI*u)*(1-u);
            }
            if(sim.InExcursion)
            {
                var flight=sim.OutsideFlight;var visual=ExcursionView.PositionOf(flight,sim.Time-flight.Start,landingReducedMotion);
                machine.SetPositionAndRotation(new Vector3(visual.X,visual.Y,visual.Z),Quaternion.Euler(0,visual.Yaw,visual.Roll));
            }
            else machine.SetPositionAndRotation(new Vector3(x,b+Fall.BodyHalfHeight+bounce-flex,0),
                Quaternion.Euler(1,17,tilt));
            if(spinVisual!=null)
                spinVisual.PoseFrame(aiming,landed,sim.Time,visualDt,sim.Bottom-sim.NextSurface);
            sock.Pose(Vector3.zero,new Vector3(-v*5,0,Mathf.Sin((float)now*11)*v*3-29*jolt*Mathf.Sin(age*32)));
            hatch.Pose(Vector3.zero,new Vector3(0,jolt*8*Mathf.Sin(21*age),0));
            spinVisual?.FrameInlay();
            table?.Update(now,b,sim.TouchesDesk);
            if(streamed!=null){streamed.Draw(now,b,sim.X,rubble);streamed.PresentExcursion(sim);}
            else for(int i=visibleFirst;i<=visibleLast;i++)
            {
                if(i<fixtures.Length)fixtures[i]?.Draw(now,b,sim.Stack[i].TouchesFixture(sim.X),rubble);
                rooms[i].Update(now,sim.Stack==null?null:rubble);
            }
            if(!isolatedPractice&&sim.Strata is StrataSnapshot)strataView??=new CampaignStrataView(art.cream,landingReducedMotion);
            strataView?.Draw(sim,visibleFirst,visibleLast,now);
            if(!isolatedPractice&&sim.Strata is StrataSnapshot)monuments??=new DeepLandmarkView(art.cream,landingReducedMotion);
            monuments?.Draw(sim,visibleFirst,visibleLast,now);
            Board?.Draw(now);
            MassView?.Draw(now);
            DrawRail(aiming,x);
            DrawRecallMark(b);DrawSpringFoot(x,b);DrawTimedSpring(x,b);
            DrawFlightRibbon();
            float support=sim.Stack!=null?(float)sim.NextSurface:(sim.TouchesDesk&&b>=Fall.Desk)?(float)Fall.Desk:
                b>=0?0:b>=-6?-6:-12;
            contact.Place(x,sim.InExcursion?b-100:support+.012f-flex,sim.InExcursion?100:b-support,landed);
            Track(b,landed,rest);
        }
        // The small open staple points at the exact pre-stroke X, including
        // clipped outside lanes. It is not a forecast or a collision object.
        // Reuse the launcher ink and line factory, not new authored assets.
        void DrawSpringFoot(float x,float b)
        {
            bool fly=sim.InPadArc;int dir=sim.PadArmedSide;
            if(isolatedPractice||!sim.PadFitted||sim.State!=Fall.Phase.Falling||(!fly&&dir==0))
            {if(padFoot)padFoot.enabled=false;if(padTarget)padTarget.enabled=false;return;}
            double tx,ty,extension=0;
            if(fly){var h=sim.PadAt(sim.PadSpent-1);dir=h.Dir;tx=h.EndX;ty=h.Y;
                extension=landingReducedMotion?0:System.Math.Sin(System.Math.PI*(sim.Time-h.Time)/h.Duration);}
            else {int rank=sim.PadSight;if(rank<0)return;tx=sim.PadTarget(dir);ty=sim.Stack.SurfaceY(rank,tx);}
            if(!padFoot){padFoot=PathRibbon.Create("Cílený odraz / sklopná patka",art.orange,.105f);padFoot.positionCount=7;}
            if(!padTarget){padTarget=PathRibbon.Create("Cílený odraz / skutečná druhá stopa",art.cream,.083f);padTarget.positionCount=5;}
            padFoot.enabled=padTarget.enabled=true;const float z=-1.24f;float d=dir,h0=b+.06f+(float)extension*.16f;
            padFoot.SetPosition(0,new Vector3(x-.36f*d,b+.40f,z));padFoot.SetPosition(1,new Vector3(x-.16f*d,h0+.17f,z));
            padFoot.SetPosition(2,new Vector3(x-.27f*d,h0+.12f,z));padFoot.SetPosition(3,new Vector3(x-.05f*d,h0+.09f,z));
            padFoot.SetPosition(4,new Vector3(x-.18f*d,h0+.05f,z));padFoot.SetPosition(5,new Vector3(x,h0,z));padFoot.SetPosition(6,new Vector3(x+.27f*d,h0,z));
            float xx=(float)tx,yy=(float)ty+.08f;
            padTarget.SetPosition(0,new Vector3(xx-.29f,yy+.23f,z));padTarget.SetPosition(1,new Vector3(xx-.29f,yy,z));
            padTarget.SetPosition(2,new Vector3(xx,yy+.05f,z));padTarget.SetPosition(3,new Vector3(xx+.29f,yy,z));padTarget.SetPosition(4,new Vector3(xx+.29f,yy+.23f,z));
        }
        // The visible rod is the charge gauge: the winding only shortens
        // after the selected impact actually removed residual kinetic energy.
        // Two fixed pooled lines, no spawned particles or extra motion in
        // reduced-motion mode. Length still reports the physical stock.
        void DrawTimedSpring(float x,float b)
        {
            bool show=sim.TimedFitted&&!isolatedPractice&&sim.State!=Fall.Phase.Stopped;
            if(!show){if(timedTape)timedTape.enabled=false;if(timedCoil)timedCoil.enabled=false;if(timedStroke)timedStroke.enabled=false;return;}
            if(!timedCoil){timedCoil=PathRibbon.Create("Na čas / vinutí pružiny",art.orange,.050f);timedCoil.positionCount=17;}
            if(!timedStroke){timedStroke=PathRibbon.Create("Na čas / pístnice",art.cream,.067f);timedStroke.positionCount=6;}
            timedCoil.enabled=timedStroke.enabled=true;
            if(sim.TimedPulling)
            {
                if(!timedTape){timedTape=PathRibbon.Create("Na čas / brzdicí pásek",art.cream,.044f);timedTape.positionCount=4;}
                float wall=x-.94f,yy=(float)sim.TimedHookY;timedTape.enabled=true;
                timedTape.SetPosition(0,new Vector3(x-.80f,yy+.05f,-1.23f));timedTape.SetPosition(1,new Vector3(wall,yy-.08f,-1.23f));
                timedTape.SetPosition(2,new Vector3(wall,b+.42f,-1.23f));timedTape.SetPosition(3,new Vector3(x-.83f,b+.43f,-1.23f));
            }else if(timedTape)timedTape.enabled=false;
            float q=Mathf.Clamp01((float)(sim.TimedStored/(Fall.TimedCapacity*Fall.TimedEfficiency)));
            const float z=-1.24f;float y=b+.43f,rail=x-.83f,end=rail+.71f-.36f*q;
            timedStroke.SetPosition(0,new Vector3(rail,y-.095f,z));timedStroke.SetPosition(1,new Vector3(rail,y+.095f,z));
            timedStroke.SetPosition(2,new Vector3(rail,y,z));timedStroke.SetPosition(3,new Vector3(end+.13f,y,z));
            timedStroke.SetPosition(4,new Vector3(end+.13f,y+.095f,z));timedStroke.SetPosition(5,new Vector3(end+.13f,y-.095f,z));
            for(int i=0;i<17;i++)timedCoil.SetPosition(i,new Vector3(Mathf.Lerp(rail+.035f,end+.09f,i/16f),y+(i==0||i==16?0:(i%2==1?.11f:-.11f)),z-.035f));
        }

        void DrawRecallMark(float bottom)
        {
            if(isolatedPractice||!sim.AnchorMarkVisible)
            {if(recallMark&&recallMark.enabled)recallMark.enabled=false;return;}
            if(!recallMark){recallMark=PathRibbon.Create("Pevný bod / původní stopa",art.orange,.072f);recallMark.positionCount=5;}
            if(!recallMark.enabled)recallMark.enabled=true;
            float x=(float)sim.AnchorX,y=bottom+.20f;const float z=-1.24f;
            recallMark.SetPosition(0,new Vector3(x-.25f,y+.24f,z));
            recallMark.SetPosition(1,new Vector3(x-.25f,y+.10f,z));
            recallMark.SetPosition(2,new Vector3(x,y-.07f,z));
            recallMark.SetPosition(3,new Vector3(x+.25f,y+.10f,z));
            recallMark.SetPosition(4,new Vector3(x+.25f,y+.24f,z));
        }
        void DrawFlightRibbon()
        {
            // Trace only elapsed physical positions; this is a speed/readability
            // cue, not a future spline or a route that drives the washer.
            if(!sim.InExcursion||landingReducedMotion)
            {if(flightRibbon)flightRibbon.positionCount=0;if(flightCore)flightCore.positionCount=0;return;}
            if(!flightRibbon)
            {
                flightRibbon=PathRibbon.Create("Přelet / proběhlá stopa",art.orange,.135f);
                flightRibbon.startWidth=.045f;flightRibbon.endWidth=.48f;
                flightCore=PathRibbon.Create("Přelet / krémová světelná stopa",art.cream,.10f);flightCore.startWidth=.022f;flightCore.endWidth=.23f;
            }
            var f=sim.OutsideFlight;double age=sim.Time-f.Start;
            var trace=ExcursionView.TrailOf(f,age);
            flightRibbon.endWidth=trace.Outer;flightCore.endWidth=trace.Inner;
            flightRibbon.positionCount=flightCore.positionCount=14;
            for(int i=0;i<14;i++)
            {
                var p=f.At(trace.From+(trace.To-trace.From)*i/13);
                flightRibbon.SetPosition(i,new Vector3((float)p.X,(float)p.Y+Fall.BodyHalfHeight,-.96f));
                flightCore.SetPosition(i,new Vector3((float)p.X,(float)p.Y+Fall.BodyHalfHeight,-1.035f));
            }
        }
        internal static float Bend(float t)
            => t<.032f?Mathf.Clamp01(t/.032f):Mathf.Exp(-20*(t-.032f));
        void Track(float y,bool stopped,double rest)
        {
            float settle=stopped?Mathf.SmoothStep(0,1,(float)rest/.46f):0;
            float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01((6-y)/6));
            float d=6-y;
            float centre=y>=0?1.63f-d*d*(.035f+.00495f*d):y-.70f;
            centre+=settle*3.7f;
            float size=Mathf.Lerp(8.76f,7.44f,approach)-.79f*settle;
            if(sim.Stack!=null&&sim.State==Fall.Phase.Aiming)
            {
                // Start on a broader cutaway; the full stack is also visible
                // as a schematic, so low choices are not blind.
                size=10.72f;
                centre=sim.LaunchRank>0?(float)sim.LaunchBottom-1.10f:
                    sim.Stack.Fork.IsShort||sim.Stack.IsRazShortPractice||sim.Stack.IsServiceShortPractice?-2.02f:-.62f;
            }
            float sh=Shake?Mathf.Sin(age*88)*Mathf.Exp(-age*18):0;
            if(stopped)sh*=.65f;
            // Keep the entire stock tracking calculation for the default,
            // live fall, practice and out-of-range viewport.
            var focus=new Vector3(.055f*sh,centre+.096f*sh,0);
            float ortho=Mathf.Clamp(Mathf.Max(size,7.4f/Mathf.Max(.85f,cam.aspect)),
                6.5f,sim.Stack==null?9f:10.72f);
            LandingPlan=default;
            LandingBlend=0;
            if(stopped&&!isolatedPractice&&(landingPilot||art.CampaignPilot)&&streamed!=null&&!sim.Stack.Fork.IsShort)
            {
                int stop=sim.StopFloor,last=sim.Stack.LowestAuthoredFloor;
                var module=sim.Stack[last];
                bool technical=!art.CampaignPilot&&module.Material==FloorMaterial.Terminal&&module.Section==FloorSection.Catch;
                var target=cam.targetTexture;
                float aspect=target?(float)target.width/target.height:cam.aspect;
                LandingPlan=LandingFrame.Choose(stop,last,visibleFirst,visibleLast,technical&&stop==last,
                    sim.Stack.SurfaceY(stop,sim.X),Fall.Spacing,aspect);
            }
            if(LandingPlan.Valid)
            {
                float pan=landingReducedMotion?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((float)rest/.54f));
                LandingBlend=pan;
                ortho=Mathf.Lerp(ortho,(float)LandingPlan.Orthographic,pan);
                focus=Vector3.Lerp(focus,new Vector3((float)LandingPlan.FocusX,(float)LandingPlan.FocusY,0),pan);
            }
            if(outside!=null)
            {
                var shot=outside.Camera(sim,rest,cam.aspect,landingReducedMotion,focus,ortho);
                focus=shot.Focus;ortho=shot.Size;
                cam.orthographic=!shot.Perspective;
                cam.fieldOfView=shot.Perspective?shot.Fov:stockFov;
                cam.farClipPlane=shot.Blend>0?Mathf.Max(stockFar,shot.Distance+250):stockFar;
                cam.backgroundColor=Color.Lerp(stockSky,new Color32(62,120,190,255),shot.Blend);
                cam.transform.rotation=Quaternion.Euler(shot.Pitch,shot.Yaw,0);
                cam.orthographicSize=ortho;cam.transform.position=shot.Position;
            }
            else
            {
                cam.orthographicSize=ortho;
                cam.transform.position=focus-cam.transform.forward*34;
            }
            if(!isolatedPractice)
            {
                if(art.CampaignPilot&&sim.Stack?.Campaign!=null)
                {
                    var phase=sim.Stack.Campaign;
                    var shade=CampaignBackdropMotion.Read(phase,sim.Bottom,sim.X,landingReducedMotion,phasePop!=null,sim.Time);
                    var infernal=InfernalBackdropPreview.Read(phase,sim.Bottom,shade,
                        InfernalBackdropPreview.LaunchRequested,art.CampaignModels?.HasStockInfernalBackdropBay==true,
                        landingReducedMotion);
                    art.Skyline?.DrawCampaign(shade,infernal);
                    // The detached chamber sign is not the core contact. It can
                    // only fire while falling after visibly breaking its ceiling.
                    phasePop?.Draw(phase,sim.State,sim.Bottom,sim.Time,!phase.DetachedCore||sim.IsOpen(phase.CoreCeiling));
                }
                art.Skyline?.Draw(focus,sim.MaxDepth);
            }
            if(shaft!=null)
            {
                bool tail=LandingPlan.Valid&&LandingPlan.Technical;
                float deck=tail?(float)Fall.SlabY(sim.LowestAuthoredFloor):0;
                shaft.Place(tail,tail&&LandingBlend>=.85f,deck,LandingPlan);
            }
            cord.Draw(sim,rest,!Shake);
        }
        void DrawRail(bool aiming,float x)
        {
            float origin=sim.LaunchRank==0?0:(float)(sim.LaunchBottom-Fall.Start);
            bool near=aiming||sim.LaunchBottom-sim.Bottom<17;
            rail.positionCount=clamp.positionCount=near?2:0;
            if(!near)return;
            // The hoist releases the washer, not the cable. The roof
            // outlet stays seated while this separate latch retracts.
            float position=aiming?x:(float)sim.AimX;
            float release=aiming?0:Mathf.SmoothStep(0,1,(float)(sim.Time/.22));
            // Ceiling-mounted hardware fits inside the 6 m garage bay, below
            // the underside of the previous slab. The head of the load is at +2.10.
            bool local=sim.LaunchRank!=0;
            float y=origin+(local?8.23f:8.52f);
            rail.SetPosition(0,new Vector3(-3.1f,y,.04f));
            rail.SetPosition(1,new Vector3(4.52f,y,.04f));
            clamp.SetPosition(0,new Vector3(position,origin+(local?8.26f:8.7f),.04f));
            clamp.SetPosition(1,new Vector3(position,origin+8.04f+(local?.18f:.57f)*release,.04f));
        }
    }

    internal sealed class Bay
    {
        int floor;
        readonly Transform anchor;
        readonly bool stacked;
        readonly FloorModule module;
        readonly Transform[] marks=new Transform[TowerStack.Lanes];
        double boundWeakShift;
        Transform supportPlate;
        internal PracticeBeam PracticeFace {get; private set;}
        float strikeX;
        static Material supportPaint;
        readonly Tile[] tiles=new Tile[5];
        readonly Part chair, plant;
        public readonly Vector2 VisualSockets;
        public readonly (int a,int b) VisualMeshes;
        public float SupportX=>supportPlate&&supportPlate.gameObject.activeSelf?supportPlate.localPosition.x:float.NaN;
        readonly Vector3 seatOffset,plantOffset;
        readonly Vector3 chairHome, plantHome;
        Vector3 seated;
        TowerLayout plan;
        readonly SoftFootprint seatShadow;
        float shove;
        int target=-1;
        double hitTime;
        ImpactChoreography.Pattern motion;
        public bool Broken {get; private set;}
        public Transform Anchor=>anchor;
        internal bool StructuralTilesVisible {get; private set;}=true;
        public int VisibleWeakMask
        {
            get
            {
                int bits=0;
                for(int i=0;i<marks.Length;i++)
                    if(marks[i]&&marks[i].gameObject.activeSelf&&Mathf.Abs(marks[i].localPosition.x-(float)(TowerStack.LaneX(i)+boundWeakShift))<.001f)
                        bits|=1<<i;
                return bits;
            }
        }
        public float VisibleSeamX
        {
            get
            {
                foreach(var tile in tiles)if(tile.Marked)return tile.X;
                return float.NaN;
            }
        }
        public bool Clean
        {
            get
            {
                foreach(var tile in tiles)if(!tile.Clean)return false;
                return target<0&&!Broken;
            }
        }
        public Bay(DropGame art,int index,bool executive,Transform parent=null,
            GameObject shell=null,FloorModule floorModule=default,FloorDressing dressing=default)
        {
            floor=index;
            stacked=parent;
            module=floorModule;
            anchor=new GameObject(stacked?module.Shell+" · "+module.Role:
                executive?"Penthouse · executive":"Office bay "+(floor+1)).transform;
            if(parent)anchor.SetParent(parent,false);
            anchor.localPosition=Vector3.up*(float)module.BedY(floor);
            var office=Object.Instantiate(stacked?shell:executive?art.penthouse:art.office,anchor,false).transform;
            chair=new Part(office,"Office_Chair",!stacked);
            plant=new Part(office,"Office_Plant",!stacked);
            var cabinet=new Part(office,"Office_Cabinet",!stacked);
            seatShadow=new SoftFootprint(anchor);
            // The outside joints now get a real swept path. Keep lower props
            // against the back wall, behind the washer's depth silhouette.
            if(!stacked&&floor==1)
            {
                chairHome=new Vector3(3.0f,0,-.22f);
                plantHome=new Vector3(9.23f,0,1.82f);
                cabinet.Pose(new Vector3(-9.24f,0,.98f),Vector3.zero);
            }
            if(!stacked&&floor==2)
            {
                chairHome=new Vector3(.30f,0,-.45f);
                plantHome=new Vector3(0,0,1.82f);
                cabinet.Pose(new Vector3(0,0,.98f),Vector3.zero);
            }
            if(stacked&&shell==art.office)
            {
                chairHome=new Vector3(3.0f,0,2.01f-chair.p.z);
                plantHome=new Vector3(0,0,1.82f);
                cabinet.Pose(new Vector3(0,0,.98f),Vector3.zero);
            }
            if(!stacked&&floor!=0)
            {
                var back=Part.Find(office,"Office_Back").GetComponent<Renderer>();
                var slots=back.sharedMaterials;
                var tint=new MaterialPropertyBlock();
                for(int s=0;s<slots.Length;s++)
                {
                    if(slots[s].name!="Sage" && slots[s].name!="SageBase")continue;
                    float k=slots[s].name=="Sage"?1:.77f;
                    var c=floor==1?new Color(.49f,.65f,.58f):new Color(.63f,.67f,.48f);
                    tint.SetColor("_BaseColor",new Color(k*c.r,k*c.g,k*c.b));
                    back.SetPropertyBlock(tint,s);
                }
            }
            if(stacked)
            {
                Part Option(string main,string fallback) =>
                    new Part(office,Part.Find(office,main,false)?main:fallback,false);
                var a=chair.t?chair:Option("Hotel_Luggage","Bistro_Pendants");
                var b=plant.t?plant:Option("Hotel_Lamp","Office_Cabinet");
                GameObject Donor(int socket)
                {
                    if(module.Role==FloorRole.Leadership||module.Role==FloorRole.Lounge)
                        return art.Room(socket%2==0?RoomShell.Executive:RoomShell.ExecutiveKit);
                    if(module.Role==FloorRole.Workplace||module.Role==FloorRole.Service)
                    {
                        var pool=new[]{RoomShell.Office,RoomShell.Workbench,RoomShell.Dispatch,RoomShell.CopyRoom};
                        return art.Room(pool[socket%pool.Length]);
                    }
                    return null;
                }
                if(chair.t)SwapSocketMesh(a,Donor(dressing.SlotA),"Office_Chair",chairHome,(float)dressing.OffsetA);
                if(plant.t)SwapSocketMesh(b,Donor(dressing.SlotB),"Office_Plant",plantHome,(float)dressing.OffsetB);
                int MeshID(Part p)
                {
                    var r=p.t?p.t.GetComponent<MeshFilter>():null;
                    return r&&r.sharedMesh?r.sharedMesh.GetInstanceID():0;
                }
                VisualMeshes=(MeshID(a),MeshID(b));
                float xa=SafeNudge(a,chairHome,(float)dressing.OffsetA);
                float xb=SafeNudge(b,plantHome,(float)dressing.OffsetB);
                seatOffset=Vector3.right*xa;plantOffset=Vector3.right*xb;
                VisualSockets=new Vector2(xa,xb);
                if(!chair.t)a.Pose(seatOffset,Vector3.zero);
                if(!plant.t)b.Pose(plantOffset,Vector3.zero);
            }
            if(plant.t)new SoftFootprint(anchor).Contact(plant.t.position+plantHome+plantOffset,1.35f,1.35f);
            if(cabinet.t)new SoftFootprint(anchor).Contact(cabinet.t.position,1.88f,1.70f);
            for(int i=0;i<tiles.Length;i++)
            {
                tiles[i]=new Tile(Object.Instantiate(art.slab,anchor,false).transform);
                if(stacked&&art.UsesUpper)tiles[i].Tone(module.Material);
            }
            if(stacked)
            {
                for(int i=0;i<TowerStack.Lanes;i++)
                {
                    if(!module.HasWeakLane(i))continue;
                    var weak=Object.Instantiate(art.slab,anchor,false).transform;
                    weak.name="Actual fracture seam";
                    weak.localPosition=Vector3.right*(float)module.WeakX(i);
                    boundWeakShift=module.WeakShift;
                    foreach(var renderer in weak.GetComponentsInChildren<Renderer>(true))
                        renderer.enabled=renderer.name=="Slab_Seam";
                    Part.Find(weak,"Slab_Seam").gameObject.SetActive(true);
                    marks[i]=weak;
                }
                if(module.Supported)
                {
                    supportPlate=MakeSupport(art,anchor);
                    PaintSupport(module);
                }
            }
        }

        // A streamed Bay is only the carrier and its reusable structural
        // geometry. Room/desk stock lives separately and moves in on bind.
        public Bay(DropGame art,int slot,Transform parent)
        {
            stacked=true;
            anchor=new GameObject("Cutaway slot "+slot).transform;
            anchor.SetParent(parent,false);
            var seam=Part.Find(art.slab.transform,"Slab_Seam");
            for(int i=0;i<tiles.Length;i++)
            {
                tiles[i]=new Tile(Object.Instantiate(art.slab,anchor,false).transform);
                tiles[i].PrimeTone();
            }
            for(int i=0;i<marks.Length;i++)
            {
                var root=new GameObject("Fracture seam").transform;
                root.SetParent(anchor,false);
                root.localPosition=Vector3.right*(float)TowerStack.LaneX(i);
                var ink=Object.Instantiate(seam.gameObject,root,false).transform;
                ink.localPosition=art.slab.transform.InverseTransformPoint(seam.position);
                ink.localRotation=Quaternion.Inverse(art.slab.transform.rotation)*seam.rotation;
                ink.localScale=seam.lossyScale;
                ink.gameObject.SetActive(true);
                marks[i]=root;
            }
            supportPlate=MakeSupport(art,anchor);
            anchor.gameObject.SetActive(false);
        }
        static Transform MakeSupport(DropGame art,Transform parent)
        {
            if(!supportPaint)
            {
                supportPaint=new Material(art.cream);
                supportPaint.SetColor("_BaseColor",new Color32(78,105,129,255));
            }
            var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(plate.GetComponent<Collider>());
            plate.name="Reinforced band";
            var support=plate.transform;
            support.SetParent(parent,false);
            support.localScale=new Vector3(1.14f,.29f,.07f);
            plate.GetComponent<Renderer>().sharedMaterial=supportPaint;
            return support;
        }
        void PaintSupport(FloorModule layout)
        {
            supportPlate.gameObject.SetActive(layout.Supported);
            supportPlate.localPosition=new Vector3((float)layout.SupportX,-.31f,-1.37f);
        }
        public void Bind(int storey,FloorModule layout,Material lessonFacing=null,bool hideSlab=false,PetrifiedSeaView sea=null)
        {
            floor=storey;
            if(lessonFacing&&layout.Material==FloorMaterial.Braced)
            {
                PracticeFace??=new PracticeBeam(anchor,lessonFacing);
                PracticeFace.Bind(layout);
            }
            else PracticeFace?.Hide();
            anchor.localPosition=Vector3.up*(float)layout.BedY(floor);
            target=-1; Broken=false; shove=0; motion=default;
            for(int i=0;i<tiles.Length;i++)
            {
                tiles[i].Reset((i-2)*2.4f,2.4f,false);
                tiles[i].Surface(sea,storey,i,layout.Material);
                tiles[i].Show(!hideSlab);
            }
            StructuralTilesVisible=!hideSlab;
            boundWeakShift=layout.WeakShift;
            for(int i=0;i<marks.Length;i++)
            {
                marks[i].localPosition=Vector3.right*(float)layout.WeakX(i);
                marks[i].gameObject.SetActive(layout.HasWeakLane(i));
            }
            PaintSupport(layout);
            anchor.gameObject.SetActive(true);
        }
        internal void PrepareSea(PetrifiedSeaView sea){if(sea!=null)tiles[0].PrepareSea(sea.Surface);}
        static void SwapSocketMesh(Part piece,GameObject donor,string label,Vector3 padding,float extra)
        {
            if(!donor||!piece.t)return;
            var src=Part.Find(donor.transform,label,false);
            if(!src)return;
            var source=src.GetComponent<MeshFilter>();
            var sr=src.GetComponent<MeshRenderer>();
            var target=piece.t.GetComponent<MeshFilter>();
            var tr=piece.t.GetComponent<MeshRenderer>();
            if(!source||!sr||!target||!tr||!source.sharedMesh)return;
            var savedMesh=target.sharedMesh;
            var savedPaint=tr.sharedMaterials;
            target.sharedMesh=source.sharedMesh;
            tr.sharedMaterials=sr.sharedMaterials;
            var b=tr.bounds;
            float dx=SafeNudge(piece,padding,extra)+padding.x;
            bool clear=b.min.x+dx>=-5.86f&&b.max.x+dx<=5.86f&&
                b.min.y>=piece.frame.position.y-.035f&&b.max.y<=piece.frame.position.y+4.25f&&
                b.max.z+padding.z<=2.77f&&(b.min.z+padding.z>=1.17f||b.min.x+dx>=4.15f||b.max.x+dx<=-4.15f);
            if(clear)return;
            target.sharedMesh=savedMesh;
            tr.sharedMaterials=savedPaint;
        }
        internal static float SafeNudge(Part part,Vector3 relative,float asked)
        {
            if(!part.t)return 0;
            var renderer=part.t.GetComponent<Renderer>();
            if(!renderer||renderer.bounds.size.x>3.6f)return 0; // whole decorative façade, not movable furnishings
            var b=renderer.bounds;
            float dx=Mathf.Clamp(asked,-5.80f-b.min.x-relative.x,5.80f-b.max.x-relative.x);
            if(b.min.z+relative.z<1.17f&&b.min.x+relative.x+dx<4.15f&&b.max.x+relative.x+dx>-4.15f)
                return 0;
            return dx;
        }
        public void ResetStack()
        {
            target=-1; Broken=false; shove=0; motion=default;
            for(int i=0;i<tiles.Length;i++)tiles[i].Reset((i-2)*2.4f,2.4f,false);
            foreach(var mark in marks)if(mark)mark.gameObject.SetActive(true);
            if(supportPlate)supportPlate.gameObject.SetActive(true);
            seated=chairHome+seatOffset;
            chair.Pose(seated,Vector3.zero);
            if(chair.t)seatShadow.Contact(chair.t.position,1.35f,1.35f);
            if(!chair.t)seatShadow.Hide();
            plant.Pose(plantHome+plantOffset,Vector3.zero);
        }
        public void Reset(TowerLayout layout)
        {
            plan=layout;
            target=-1; Broken=false; shove=0; motion=default;
            if(layout.Procedural&&floor==1)ArrangeGap((float)layout.SeamX,true);
            else for(int i=0;i<tiles.Length;i++)
                tiles[i].Reset((i-2)*2.4f,2.4f,!layout.Procedural&&floor==1&&Mathf.Abs(i-2)==1);
            // Arrangement changes also dress the two regular offices. Props tuck
            // against the back wall, clear of the actual falling silhouette.
            seated=layout.Procedural&&floor!=0?
                new Vector3(chairHome.x+((layout.SeamSlot+floor)%3-1)*.44f,0,2.02f-chair.p.z):chairHome;
            chair.Pose(seated,new Vector3(0,-33*floor,0));
            seatShadow.Contact(chair.t.position,1.35f,1.35f);
            plant.Pose(plantHome,Vector3.zero);
        }
        void ArrangeGap(float x,bool mark)
        {
            float left=(x+4.8f)*.5f,right=(4.8f-x)*.5f;
            for(int i=0;i<tiles.Length;i++)
            {
                float centre=i<2?-6+(i+.5f)*left:i>2?6-(4.5f-i)*right:x;
                tiles[i].Reset(centre,i<2?left:i>2?right:2.4f,mark&&i==2);
            }
        }
        internal void RevealServiceHatch(float x)
        {
            // A service opening, not another collision. There are no new
            // fragments or impacts.
            ArrangeGap(x,false);
            foreach(var mark in marks)
                if(mark&&Mathf.Abs(mark.localPosition.x-x)<=1.2f)mark.gameObject.SetActive(false);
            tiles[2].Show(false);
            PracticeFace?.Open(x);
            target=-1; Broken=true;
        }
        public void Strike(Fall.Impact hit,ImpactChoreography.Pattern pattern)
        {
            hitTime=hit.Time; motion=pattern;
            float x=strikeX=(float)hit.X;
            Broken=hit.Open;
            float dx=chair.p.x+seated.x-x;
            shove=Mathf.Sign(dx)*Mathf.Max(0,1.88f-Mathf.Abs(dx));
            if(!Broken)
            {
                target=Mathf.Clamp(Mathf.RoundToInt(x/2.4f)+2,0,4);
                if(plan.Procedural&&floor==1)
                    for(int i=0;i<tiles.Length;i++)
                        if(tiles[i].Covers(x)){target=i;break;}
                return;
            }
            if(stacked||plan.Procedural)
            {
                if(stacked)
                {
                    for(int i=0;i<marks.Length;i++)
                        if(marks[i]&&Mathf.Abs(marks[i].localPosition.x-x)<=1.2f)marks[i].gameObject.SetActive(false);
                    if(supportPlate&&Mathf.Abs(supportPlate.localPosition.x-x)<=1.2f)supportPlate.gameObject.SetActive(false);
                }
                target=2;
                ArrangeGap(x,false);
                return;
            }
            // Preserve the outer silhouette while localising the break under
            // the actual release x. Even an off-grid drop fits through the lip.
            if(Mathf.Abs(x)>=Fall.Edge)
            {
                // Leave the opposite weak seam exactly where the player saw it.
                float side=Mathf.Sign(x), r=Mathf.Abs(x);
                target=side>0?3:1;
                tiles[2].Reset(side*(-1.2f+.5f*r),r,false);
                tiles[target].Reset(x,2.4f,false);
                tiles[side>0?4:0].Reset(side*(3.6f+.5f*r),4.8f-r,false);
                return;
            }
            target=2;
            ArrangeGap(x,false);
        }
        internal void RubbleSnapshot(ref int total,ref int visible,ref int followed,ref ulong pose,ref float error)
        {
            foreach(var tile in tiles)tile.RubbleSnapshot(ref total,ref visible,ref followed,ref pose,ref error);
        }
        public void Update(double now,RubbleCourse.Surfaces rubble)
        {
            if(target<0)return;
            float t=(float)(now-hitTime);
            tiles[target].React(t,Broken,motion,rubble,floor,hitTime,now);
            if(Broken&&t>=ImpactChoreography.OpenAt)PracticeFace?.Open(strikeX);
            if(!chair.t)return;
            var seat=motion.Furnishing(shove,t);
            float origin=chair.p.x+seated.x;
            float slide=stacked?seat.X*.18f:Mathf.Clamp(origin+seat.X,-4.75f,4.75f)-origin;
            chair.Pose(seated+Vector3.right*slide,new Vector3(0,stacked?seat.Yaw*.26f:-33*floor+seat.Yaw,0));
            seatShadow.Contact(chair.t.position,1.35f,1.35f);
            plant.Pose(plantHome+plantOffset,new Vector3(0,0,1.8f*motion.Leaves(t)));
        }
        sealed class Tile
        {
            readonly Transform frame;
            readonly Part intact, seam;
            readonly Part[] pieces=new Part[7];
            readonly Renderer[] skins=new Renderer[7];
            readonly Renderer face;
            MaterialPropertyBlock paint;
            Material[][] baseColours;
            FloorMaterial tone;
            static readonly int BaseColour=Shader.PropertyToID("_BaseColor");
            // Two heavy positional scraps and an optional smaller follower.
            // Reuse the original tiles rather than spending new instances every run.
            readonly RubbleCourse.Mark[] starts=new RubbleCourse.Mark[3];
            readonly float[] parkedY=new float[3];
            int started, parked, followed;

            public void Show(bool visible)=>frame.gameObject.SetActive(visible);
            public bool Marked => seam.t.gameObject.activeSelf;
            public float X => frame.localPosition.x;
            public bool Covers(float x)=>Mathf.Abs(X-x)<=1.2f*frame.localScale.x+1e-5f;
            public bool Clean
            {
                get
                {
                    if(!intact.t.gameObject.activeSelf)return false;
                    foreach(var piece in pieces)if(piece.t.gameObject.activeSelf)return false;
                    return true;
                }
            }
            public Tile(Transform root)
            {
                frame=root;
                intact=new Part(root,"Slab_Intact");
                face=intact.t.GetComponent<Renderer>();
                seam=new Part(root,"Slab_Seam");
                for(int i=0;i<pieces.Length;i++)
                {
                    pieces[i]=new Part(root,"Slab_Shard_"+i.ToString("00"));
                    skins[i]=pieces[i].t.GetComponent<Renderer>();
                }
            }
            MeshFilter[] filters;Mesh[] stockMesh;int geology=-1;FloorMaterial stoneTone;
            void StoneTone(FloorMaterial type)
            {
                stoneTone=type;
                // Keep the original blue visual cue on braced decks, including
                // when a pooled slot reuses the same stone key on a new storey.
                var overrideBlock=type==FloorMaterial.Plaster?null:paint;
                if(overrideBlock!=null){paint.Clear();paint.SetColor(BaseColour,type==FloorMaterial.Terminal?
                    new Color(.56f,.71f,.73f,1):new Color(.75f,.86f,.98f,1));}
                for(int i=0;i<filters.Length;i++)
                {
                    var r=i==0?face:skins[i-1];int slots=filters[i].sharedMesh.subMeshCount;
                    for(int j=0;j<slots;j++)r.SetPropertyBlock(overrideBlock,j);
                }
            }
            internal void PrepareSea(SeaStoneSkin kit)
            {
                var shardFrames=new Transform[pieces.Length];for(int i=0;i<shardFrames.Length;i++)shardFrames[i]=pieces[i].t;
                kit.Calibrate(frame,intact.t,shardFrames);
            }
            internal void Surface(PetrifiedSeaView sea,int rank,int tile,FloorMaterial material)
            {
                int key=sea?.BedKey(rank,tile)??-1;if(key==geology){if(key<0)Tone(material);else if(stoneTone!=material)StoneTone(material);return;}
                if(filters==null)
                {
                    PrimeTone();filters=new MeshFilter[skins.Length+1];stockMesh=new Mesh[filters.Length];
                    for(int i=0;i<filters.Length;i++){filters[i]=(i==0?face:skins[i-1]).GetComponent<MeshFilter>();stockMesh[i]=filters[i].sharedMesh;}
                }
                for(int i=0;i<filters.Length;i++)
                {
                    var r=i==0?face:skins[i-1];
                    // Remove stock renderer overrides BEFORE changing slot count.
                    for(int j=0;j<filters[i].sharedMesh.subMeshCount;j++)r.SetPropertyBlock(null,j);
                    var cut=key<0?null:sea.Surface.Bed(key,i-1);
                    filters[i].sharedMesh=cut?.Mesh??stockMesh[i];r.sharedMaterials=cut?.Materials??baseColours[i];
                }
                geology=key;tone=(FloorMaterial)255;if(key<0)Tone(material);else StoneTone(material);
            }
            public void Tone(FloorMaterial material)
            {
                if(tone==material)return;
                tone=material;
                // Lazy only on the unstreamed bays. Streamed ones prewarm
                // this palette at construction, before the first release.
                PrimeTone();
                Color tint=material==FloorMaterial.Terminal?
                    new Color(.56f,.71f,.73f,1):new Color(.75f,.86f,.98f,1);
                for(int r=0;r<baseColours.Length;r++)
                {
                    var renderer=r==0?face:skins[r-1];
                    var slots=baseColours[r];
                    for(int i=0;i<slots.Length;i++)
                    {
                        if(material==FloorMaterial.Plaster)
                            renderer.SetPropertyBlock(null,i);
                        else if(slots[i]&&slots[i].HasProperty(BaseColour))
                        {
                            paint.SetColor(BaseColour,slots[i].GetColor(BaseColour)*tint);
                            renderer.SetPropertyBlock(paint,i);
                        }
                    }
                }
            }
            public void PrimeTone()
            {
                if(baseColours!=null)return;
                paint=new MaterialPropertyBlock();
                baseColours=new Material[skins.Length+1][];
                baseColours[0]=face.sharedMaterials;
                for(int i=0;i<skins.Length;i++)baseColours[i+1]=skins[i].sharedMaterials;
            }
            public void Reset(float x,float width,bool mark)
            {
                started=parked=followed=0;
                frame.localPosition=Vector3.right*x;
                frame.localScale=new Vector3(width/2.4f,1,1);
                intact.Show(true);
                seam.Show(mark);
                foreach(var piece in pieces)
                {
                    piece.Show(false);
                    piece.t.localScale=piece.scale;
                    piece.Pose(Vector3.zero,Vector3.zero);
                }
            }
            public void React(float t,bool broke,ImpactChoreography.Pattern pattern,
                RubbleCourse.Surfaces rubble,int floor,double hit,double now)
            {
                var shift=frame.localPosition;
                shift.y=-.058f*Miniature.Bend(t);
                frame.localPosition=shift;
                if(!broke || t<ImpactChoreography.OpenAt)return;
                // The short-lived chips do not enter a still-intact bed in a compressed bay.
                float maxDrop=rubble!=null&&floor+1<rubble.Count?Mathf.Min(ImpactChoreography.MaxFall,
                    rubble.BedY(floor)-rubble.BedY(floor+1)-.55f):ImpactChoreography.MaxFall;
                intact.Show(false); seam.Show(false);
                for(int i=0;i<pieces.Length;i++)
                {
                    var p=pieces[i];
                    if(i<starts.Length&&rubble!=null&&floor+1<rubble.Count&&t>=RubbleCourse.Handoff)
                    {
                        var track=RubbleCourse.Choose(pattern.DebrisSeed,floor,i,rubble.Parity);
                        if(track.Active)
                        {
                            if((parked&(1<<i))!=0)continue;
                            if((started&(1<<i))==0)
                            {
                                // Sample the exact same handoff even if this rendered frame
                                // missed it, e.g. after a pause or an unusually long frame.
                                var at=pattern.Shard(i,p.p.x,RubbleCourse.Handoff);
                                var current=frame.localPosition;
                                frame.localPosition=new Vector3(current.x,-.058f*Miniature.Bend(RubbleCourse.Handoff),current.z);
                                ViewBurst(i,at,maxDrop);
                                starts[i]=RubbleView.Mark(skins[i],at);
                                frame.localPosition=current;
                                started|=1<<i;
                            }
                            var pose=RubbleCourse.Sample(rubble,track,starts[i],floor,frame.position.x,
                                hit+RubbleCourse.Handoff,now);
                            RubbleView.Place(p,skins[i],pose,frame.parent.position.y,frame.position.x);
                            if(pose.Resting)
                            {
                                parked|=1<<i;
                                parkedY[i]=rubble.BedY(pose.Floor)+RubbleCourse.Clearance;
                                if(pose.Passed>0)followed|=1<<i;
                            }
                            continue;
                        }
                    }
                    ViewBurst(i,pattern.Shard(i,p.p.x,t),maxDrop);
                }
            }
            internal void RubbleSnapshot(ref int total,ref int visible,ref int through,ref ulong pose,ref float error)
            {
                for(int i=0;i<parkedY.Length;i++)
                {
                    if((parked&(1<<i))==0)continue;
                    total++;
                    if((followed&(1<<i))!=0)through++;
                    if(!pieces[i].t.gameObject.activeInHierarchy)continue;
                    visible++;
                    Vector3 p=pieces[i].t.position;
                    float expected=parkedY[i];
                    error=Mathf.Max(error,Mathf.Abs(skins[i].bounds.min.y-expected));
                    pose=unchecked((pose^(uint)Mathf.RoundToInt(p.x*1000))*1099511628211UL);
                    pose=unchecked((pose^(uint)Mathf.RoundToInt(p.y*1000))*1099511628211UL);
                    pose=unchecked((pose^(uint)Mathf.RoundToInt(p.z*1000))*1099511628211UL);
                }
            }
            void ViewBurst(int i,ImpactChoreography.Pose pose,float maxDrop)
            {
                var p=pieces[i];
                p.Show(pose.Scale>0);
                if(pose.Scale<=0)return;
                p.t.localScale=p.scale*pose.Scale;
                p.Pose(pose);
                // Bound the *rotated mesh*, not only its pivot.
                Bounds b=skins[i].bounds;
                float landing=frame.parent.position.y;
                var guard=ImpactChoreography.ContainShard(b.min.x,b.max.x,b.min.y-landing,b.max.z,
                    b.max.y-landing,frame.position.x,maxDrop);
                p.t.position+=new Vector3(guard.X,guard.Y,guard.Z);
            }
        }
    }
}

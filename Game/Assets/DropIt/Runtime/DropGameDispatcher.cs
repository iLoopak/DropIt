using System;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    public sealed partial class DropGame
    {
        // Inspect the UI without owning any of its state or input.
        internal bool DispatcherLive=>CampaignPilot&&!campaignDiagnostic&&!proof&&!CampaignMicro&&
            !DeveloperMass&&!BoardFixture;
        internal bool DispatcherFreeFrame=>!PresentationBlocks&&!ServicePending&&Workshop?.Visible!=true;
    }

    internal sealed partial class CampaignArt
    {
        internal bool TryDispatcherOffice(TowerStack tower,int room,out Mesh anchor)
        {
            anchor=null;
            if(!infernalOffice||!ReferenceEquals(tower,displayed)||planned==null||room<0||room>=planned.Length||
                room!=CampaignDispatcherCue.Room(tower?.Campaign)||planned[room]==null)return false;
            // The exact artwork can change. A validated IF_ entry now has
            // to be part of this room's actual plan, as well as being in the
            // catalogue. The presenter then checks the corresponding live
            // renderer rather than using a mesh name or an absolute floor.
            foreach(var model in models)
            {
                if(!model.Key.StartsWith("IF_",StringComparison.Ordinal)||!model.Value.Geometry)continue;
                foreach(var part in planned[room])
                    if(part.Source.Geometry==model.Value.Geometry)
                    {anchor=model.Value.Geometry;return true;}
            }
            return false;
        }
    }

    // A scene companion, not another DropGame.Update or Workshop observer.
    internal sealed partial class DropGameDispatcher : MonoBehaviour
    {
        readonly struct Entry
        {
            public readonly TowerStack Course;
            public readonly int Room;
            public readonly double Time,Bottom,X;
            public readonly Mesh Anchor;
            public Entry(TowerStack course,int room,double time,double bottom,double x,Mesh anchor)
            {Course=course;Room=room;Time=time;Bottom=bottom;X=x;Anchor=anchor;}
        }

        static bool handled;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewSession()=>handled=false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(!CampaignDispatcherCue.Requested(Environment.GetCommandLineArgs(),Application.isEditor,Application.isBatchMode))
                return;
            var owner=UnityEngine.Object.FindFirstObjectByType<DropGame>();
            if(!owner||!owner.DispatcherLive)return;
            Subscribe(owner,true);
        }

        static DropGameDispatcher Subscribe(DropGame owner,bool automatic)
        {
            if(!owner.isActiveAndEnabled||!owner.lens||owner.CampaignModels==null||
                owner.TryGetComponent<DropGameDispatcher>(out _))return null;
            var art=Resources.Load<Texture2D>(CampaignDispatcherCue.Portrait);
            if(!art||art.width!=512||art.height!=416)return null;
            var observer=owner.gameObject.AddComponent<DropGameDispatcher>();
            observer.game=owner;observer.portrait=art;observer.automatic=automatic;
            owner.Sim.Position+=observer.OnPosition;
            return observer;
        }

        DropGame game;
        Texture2D portrait;
        Exhibition view;
        bool automatic;
        double until=-1;
        CampaignDispatcherSweep sweep;
        Entry pending;

        void OnPosition(double time,double bottom)
        {
            if(handled||pending.Course!=null||!game||!game.isActiveAndEnabled||
                !game.DispatcherFreeFrame)return;
            var sim=game.Sim;
            if(sim.State!=Fall.Phase.Falling||sim.DeveloperMass)return;
            var course=sim.Stack;
            int room=CampaignDispatcherCue.Room(course?.Campaign);
            if(room<1||!sweep.Sample(course,room,time,bottom,sim.IsOpen(room-1)))return;
            if(game.CampaignModels.TryDispatcherOffice(course,room,out var anchor))
                pending=new Entry(course,room,time,bottom,sim.X,anchor);
        }

        bool CanDisplay()=>game&&game.isActiveAndEnabled&&game.DispatcherFreeFrame&&
            game.Sim.State==Fall.Phase.Falling;

        bool TakeEntry(out Entry entry)
        {
            entry=pending;pending=default;
            if(handled||entry.Course==null||!CanDisplay())return false;
            var sim=game.Sim;
            if(!ReferenceEquals(sim.Stack,entry.Course)||sim.Time<entry.Time||!sim.IsOpen(entry.Room-1)||
                game.Scene==null||!game.lens)return false;
            var live=game.Scene.VisibleRange;
            if(entry.Room<live.first||entry.Room>live.last)return false;
            // Once at the boundary, not a per-frame scene scan. No collider,
            // special floor, fake trigger or GameObject on the path is added.
            foreach(var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(
                FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            {
                if(filter.sharedMesh!=entry.Anchor||filter.gameObject.scene!=game.gameObject.scene||
                    !filter.TryGetComponent<MeshRenderer>(out var seen)||!seen.enabled)continue;
                // The authored IF_ renderer belongs to this streamed bay.
                // Compare to the real floor rather than an absolute world Y.
                float dy=seen.bounds.center.y-(float)Fall.SlabY(entry.Room);
                if(dy<-.15f||dy>Fall.Spacing+.15f)continue;
                handled=true;
                game.Sim.Position-=OnPosition;
                return true;
            }
            return false;
        }

        void LateUpdate()
        {
            if(!automatic)return;
            bool valid=CanDisplay()&&Application.isFocused;
            var voice=game?game.StorySpeech:null;
            bool entering=pending.Course!=null&&TakeEntry(out _)&&valid;
            if(entering)
                until=Time.unscaledTimeAsDouble+(voice?voice.HallCaptionSeconds:CampaignDispatcherCue.Seconds);
            if(!valid||Time.unscaledTimeAsDouble>=until||!DrawPanel())
            {
                view?.Hide();
                until=-1;
                if(voice)voice.Leave(StoryVoiceSurface.Hell);
                return;
            }
            if(voice)voice.Hall(entering,until-Time.unscaledTimeAsDouble);
        }

        bool DrawPanel()
        {
            var lens=game.lens;
            if(!lens||!lens.orthographic||lens.rect!=new Rect(0,0,1,1))return false;
            var target=lens.targetTexture;
            int w=target?target.width:lens.pixelWidth,h=target?target.height:lens.pixelHeight;
            if(w<1||h<1||lens.orthographicSize<=0)return false;
            var safe=target?new Rect(0,0,w,h):Screen.safeArea;
            // Stock cutaway left edge with a modest guard beyond the deck
            // and back wall. Use the actual camera orientation and target
            // aspect, rather than a fixed percentage of a guessed window.
            float worldX=lens.transform.InverseTransformPoint(new Vector3(-6.48f,(float)game.Sim.Bottom,-2.70f)).x;
            double edge=.5*w+worldX*h/(2d*lens.orthographicSize);
            if(!CampaignDispatcherCue.Fit(w,h,safe.xMin,safe.yMin,safe.xMax,safe.yMax,edge,out var bounds))return false;
            view??=new Exhibition(lens,portrait,transform);
            return view.Show(in bounds);
        }

        void OnDisable()
        {
            pending=default;sweep=default;until=-1;view?.Hide();
            if(game&&game.StorySpeech)game.StorySpeech.Leave(StoryVoiceSurface.Hell);
        }
        void OnApplicationFocus(bool focused){if(!focused&&automatic){view?.Hide();until=-1;}}
        void OnDestroy()
        {
            if(!ReferenceEquals(game,null))game.Sim.Position-=OnPosition;
            view?.Dispose();
        }

        sealed class Exhibition : IDisposable
        {
            static readonly Color32 Ink=new(37,19,38,255),Paper=new(255,235,199,255),
                Moss=new(130,183,148,255),Rust=new(119,46,57,255);
            readonly Canvas canvas;
            readonly RectTransform panel,stage;
            readonly RawImage insert;
            readonly Text eyebrow,first,last;
            readonly InkHudGraphic stock,back;

            public Exhibition(Camera lens,Texture2D texture,Transform parent)
            {
                var root=new GameObject("DROP IT! · Pekelný dispečer",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));
                root.transform.SetParent(parent,false);
                var group=root.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
                canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=lens;canvas.planeDistance=1.05f;canvas.sortingOrder=7;canvas.pixelPerfect=true;
                panel=Box((RectTransform)root.transform,"Otisk dispečera");
                stage=Box(panel,"Rám komiksu");
                back=Pigment(stage,Rust,Ink);
                insert=Box(panel,"Portrét dispečera").gameObject.AddComponent<RawImage>();
                insert.texture=texture;insert.raycastTarget=false;
                var slip=Box(panel,"Věta mimo hru");
                stock=Pigment(slip,Paper,Ink);
                eyebrow=Type(panel,"PEKELNÝ DISPEČER",14,Moss);
                first=Type(slip,CampaignDispatcherCue.LineOne,17,Ink);
                last=Type(slip,CampaignDispatcherCue.LineTwo,17,Ink);
                Hide();
            }

            static RectTransform Box(RectTransform parent,string name)
            {
                var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;
                return r;
            }
            static InkHudGraphic Pigment(RectTransform rect,Color fill,Color edge)
            {
                var g=rect.gameObject.AddComponent<InkHudGraphic>();
                g.style=InkShapeKind.Plate;g.color=fill;g.Ink=edge;g.raycastTarget=false;
                return g;
            }
            static Text Type(RectTransform p,string words,int size,Color32 ink)
            {
                var text=Box(p,words).gameObject.AddComponent<Text>();
                text.font=ReceiptTypography.Bold();text.fontSize=size;text.text=words;text.color=ink;
                text.alignment=TextAnchor.MiddleLeft;text.supportRichText=false;text.raycastTarget=false;
                text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
                return text;
            }
            static void Move(RectTransform r,int x,int y,int w,int h)
            {
                r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);
            }
            public bool Visible=>canvas.enabled;
            public bool Show(in CampaignDispatcherCue.Panel p)
            {
                Move(panel,p.Left,p.Bottom,p.Width,p.Height);
                Move(stage,5,66,p.Width-10,p.Height-66);
                Move(insert.rectTransform,20,66,p.Width-40,p.Height-90);
                Move(eyebrow.rectTransform,18,p.Height-23,p.Width-36,23);
                Move(stock.rectTransform,0,0,p.Width-3,66);
                Move(first.rectTransform,13,34,p.Width-31,27);
                Move(last.rectTransform,13,7,p.Width-32,27);
                bool fitted=Fits(eyebrow)&&Fits(first)&&Fits(last);
                canvas.enabled=fitted;
                return fitted;
            }
            static bool Fits(Text text)=>text.font&&text.preferredWidth<=text.rectTransform.rect.width+.5f&&
                text.preferredHeight<=text.rectTransform.rect.height+.5f;
            public void Hide(){if(canvas)canvas.enabled=false;}
            public void Dispose(){if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);}
        }
    }
}

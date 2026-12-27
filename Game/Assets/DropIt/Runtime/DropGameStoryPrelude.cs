using System;
using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    public sealed partial class DropGame
    {
        internal bool PreludeReady=>CampaignPilot&&!campaignDiagnostic&&!proof&&!CampaignMicro&&
            !DeveloperMass&&!BoardFixture;
        internal bool PreludeWaitingTitle=>startup?.PreludePlateVisible==true;
        internal bool PreludeCover=>PresentationBlocks||ServicePending||Workshop?.Visible==true;
        internal bool PreludeQuiet=>reducedMotion;
    }

    // Independent from Dispatcher and WorkshopGuide; never reads any input
    // and never changes the existing exit from a title, workshop or result.
    internal sealed class DropGameStoryPrelude : MonoBehaviour
    {
        const string Resource="DropIt/StoryPrelude/";
        readonly CampaignStoryPrelude timeline=new();
        DropGame game;
        Texture2D pair,absent,copy;
        Panel print;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(!CampaignStoryPrelude.Requested(Environment.GetCommandLineArgs(),Application.isEditor,Application.isBatchMode))
                return;
            var owner=UnityEngine.Object.FindFirstObjectByType<DropGame>();
            if(!owner||!owner.isActiveAndEnabled||!owner.PreludeReady||!owner.lens||
                owner.TryGetComponent<DropGameStoryPrelude>(out _))return;
            var both=Plate("Par");var second=Plate("Chybi");var docket=Plate("Pruklep");
            if(!both||!second||!docket)return;
            var layer=owner.gameObject.AddComponent<DropGameStoryPrelude>();
            layer.game=owner;layer.pair=both;layer.absent=second;layer.copy=docket;
        }
        static Texture2D Plate(string name)
        {
            var t=Resources.Load<Texture2D>(Resource+name);
            return t&&t.width==CampaignStoryPrelude.PanelW&&t.height==CampaignStoryPrelude.PanelH?t:null;
        }

        void LateUpdate()
        {
            if(!game||!game.isActiveAndEnabled||!game.lens){print?.Hide();return;}
            var f=game.Sim;
            var course=f.Stack?.Campaign;
            var flow=game.Economy;
            bool readable=flow?.IsCampaignWallet==true&&flow.Available&&game.Wallet?.ReceiptVisible==true;
            var receipt=readable?flow.Profile.Receipt:default;
            bool paid=readable&&CampaignStoryPrelude.Warmup(f,flow.LastFinish,in receipt,true);
            bool deeper=course==null||f.StopFloor>=course.Ground||game.LastCore.HasValue||
                game.Journey?.AtCore==true||f.IsOpen(course.Ground);
            var frame=timeline.Read(game.PreludeWaitingTitle,game.PreludeCover,Application.isFocused,game.PreludeQuiet,
                f.State,receipt.Attempt,paid,deeper,Time.unscaledDeltaTime);
            var voice=game.StorySpeech;
            if(frame==StoryPreludeFrame.None||!Fit(frame,out var bounds))
            {
                if(frame==StoryPreludeFrame.Copy)timeline.HideCopy();
                print?.Hide();
                if(voice)voice.Leave(StoryVoiceSurface.Warmup);
                return;
            }
            print??=new Panel(game.lens,transform);
            var image=frame switch
            {
                StoryPreludeFrame.Pair=>pair,StoryPreludeFrame.Missing=>absent,StoryPreludeFrame.Copy=>copy,_=>null
            };
            print.Draw(frame,image,bounds);
            if(voice&&frame==StoryPreludeFrame.Copy&&print.Visible)
                voice.Warmup(receipt.Attempt,timeline.CopySeconds,in bounds,game.lens);
            else if(voice)voice.Leave(StoryVoiceSurface.Warmup);
        }

        bool Fit(StoryPreludeFrame frame,out CampaignStoryPrelude.Box where)
        {
            where=default;
            var cam=game.lens;
            if(!cam.orthographic||cam.orthographicSize<=0||cam.rect!=new Rect(0,0,1,1))return false;
            var target=cam.targetTexture;
            int w=target?target.width:cam.pixelWidth,h=target?target.height:cam.pixelHeight;
            var safe=target?new Rect(0,0,w,h):Screen.safeArea;
            var border=cam.transform.InverseTransformPoint(new Vector3(-6.48f,(float)game.Sim.Bottom,-2.70f));
            double edge=.5*w+border.x*h/(2d*cam.orthographicSize);
            return CampaignStoryPrelude.Fit(frame,w,h,safe.xMin,safe.yMin,safe.xMax,safe.yMax,edge,out where);
        }

        void OnApplicationFocus(bool focused)
        {if(!focused){timeline.HideCopy();print?.Hide();}}
        void OnDisable()
        {
            timeline.HideCopy();print?.Hide();
            if(game&&game.StorySpeech)game.StorySpeech.Leave(StoryVoiceSurface.Warmup);
        }
        void OnDestroy()=>print?.Dispose();

        sealed class Panel : IDisposable
        {
            static readonly Color32 Ink=new(42,25,46,255),Amber=new(255,224,163,255),Berry=new(84,39,59,255);
            readonly Canvas canvas;
            readonly RectTransform surface;
            readonly RawImage plate;
            readonly Text words;
            readonly InkHudGraphic tag;

            public Panel(Camera lens,Transform owner)
            {
                var root=new GameObject("DROP IT! · Drobná stopa",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));
                root.transform.SetParent(owner,false);
                var group=root.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
                canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=lens;canvas.planeDistance=1.04f;canvas.pixelPerfect=true;
                surface=At((RectTransform)root.transform,"Otisk příběhu");
                plate=At(surface,"Komiksový výřez").gameObject.AddComponent<RawImage>();
                plate.raycastTarget=false;
                tag=At(surface,"Visačka z papíru").gameObject.AddComponent<InkHudGraphic>();
                tag.style=InkShapeKind.Plate;tag.color=Amber;tag.Ink=Ink;tag.raycastTarget=false;
                words=At(surface,"Krátký popisek").gameObject.AddComponent<Text>();
                words.font=ReceiptTypography.Bold();words.fontSize=14;words.supportRichText=false;
                words.alignment=TextAnchor.MiddleLeft;words.raycastTarget=false;
                words.horizontalOverflow=HorizontalWrapMode.Overflow;words.verticalOverflow=VerticalWrapMode.Overflow;
                Hide();
            }

            static RectTransform At(RectTransform where,string name)
            {
                var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                r.SetParent(where,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;
                return r;
            }
            static void Move(RectTransform r,int x,int y,int w,int h)
            {r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}

            public void Draw(StoryPreludeFrame f,Texture2D texture,CampaignStoryPrelude.Box p)
            {
                bool title=f is StoryPreludeFrame.Pair or StoryPreludeFrame.Missing;
                bool roof=f==StoryPreludeFrame.RoofTag;
                canvas.sortingOrder=title?15:7; // Clear the title stock only in its unused margin.
                Move(surface,p.X,p.Y,p.Width,p.Height);
                plate.enabled=!roof&&texture;tag.enabled=roof;
                words.enabled=!title;
                if(roof)Move(tag.rectTransform,0,0,p.Width-4,p.Height);
                else
                {
                    if(plate.texture!=texture)plate.texture=texture;
                    Move(plate.rectTransform,0,0,p.Width,p.Height);
                }
                if(!title)
                {
                    words.text=roof?CampaignStoryPrelude.Roof:CampaignStoryPrelude.Copy.Replace(' ','\n');
                    words.color=roof?Ink:Berry;
                    // Align on the printing pinholes, not over the footprint.
                    int x=roof?14:(int)(.125*p.Width);
                    words.fontSize=roof?14:12;
                    Move(words.rectTransform,x,roof?7:(int)(.37*p.Height),
                        roof?p.Width-28:p.Width/2-x-3,roof?24:37);
                    if(!words.font||words.preferredWidth>words.rectTransform.rect.width+.65f||
                        words.preferredHeight>words.rectTransform.rect.height+.65f)
                    {Hide();return;}
                }
                canvas.enabled=roof||texture;
            }

            public bool Visible=>canvas&&canvas.enabled;
            public void Hide(){if(canvas)canvas.enabled=false;}
            public void Dispose(){if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);}
        }
    }
}

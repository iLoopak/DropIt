using System;
using UnityEngine;

namespace DropIt
{
    public sealed partial class DropGame
    {
        bool OpenFirstMilestonePreview(string[] args)
        {
            var intent=FirstMilestoneLaunch.Select(args,!Application.isBatchMode&&!Application.isEditor&&!Debug.isDebugBuild);
            if(intent==FirstMilestoneLaunch.Intent.Off)return false;
            enabled=false; // never construct Record, Economy, Workshop, Journey or the normal input loop
            if(Application.isBatchMode||Array.IndexOf(args,"-nographics")>=0)
            {
                Debug.LogWarning("DROPIT FIRST MILESTONE requires an interactive release player; no other mode was opened.");
                Application.Quit(2);
                return true;
            }
            var preview=new GameObject("Drop It · první přechod / playtest").AddComponent<FirstMilestoneNativePreview>();
            if(intent==FirstMilestoneLaunch.Intent.Refuse)
            {
                preview.Refuse("Použij jen přepínač pro první přechod v běžném desktopovém buildu.");
                return true;
            }
            try
            {
                foreach(RoomShell shell in Enum.GetValues(typeof(RoomShell)))
                    if(Room(shell))Availability|=TowerStack.ShellBit(shell);
                UsesUpper=UpperTower.CanBuild(Availability,desk,boardDesk,conferenceFixture,bistroFixture,UpperProfile.Mixed24);
                if(!UsesUpper||!lens||!washer||!slab||!cream||!orange)
                    throw new InvalidOperationException("The upper stock art bindings are missing.");
                var stock=CampaignFull.Build(FirstMilestoneLaunch.Seed,Availability,desk,boardDesk,conferenceFixture,bistroFixture);
                var course=FirstMilestone.Open(true,stock);
                if(course==null)throw new InvalidOperationException("The first milestone deck could not bind.");
                bool reduce=Array.IndexOf(args,"-reducedMotion")>=0;
                Skyline=TowerSkyBackdrop.Open(lens,true);
                preview.Bind(this,course,reduce,Array.IndexOf(args,"-noShake")<0);
            }
            catch(Exception e)
            {
                Debug.LogWarning("DROPIT FIRST MILESTONE art binding failed: "+e.Message);
                preview.Refuse("Chybí horní sada místností nebo výztuh. Použij úplný build.");
            }
            return true;
        }
    }

    // Independent scene/controller, with only read-only art bindings to
    // the disabled normal DropGame. No exit into another game or profile.
    internal sealed class FirstMilestoneNativePreview : MonoBehaviour
    {
        static readonly Color32 Ink=new Color32(27,22,47,255),Paper=new Color32(255,244,220,255),
            Signal=new Color32(255,187,94,255),Dim=new Color32(215,204,196,255);
        FirstMilestone course;
        FirstMilestonePreviewInput input;
        Miniature view;
        InkStartupSplash splash;
        FirstMilestoneFacing facing;
        Foley foley;
        string error;
        GUIStyle head,body,small;
        bool hadCollector,hadDirection;
        double rest;

        // Native proof can read the exact active model, not screen text or a
        // new analytics channel. Stock play never allocates this component.
        internal FirstMilestone.Session Physical=>input?.Session;
        internal FirstMilestone Course=>course;
        internal bool OnSplash=>splash!=null;
        internal bool Refused=>error!=null;
        internal bool RingVisible=>facing?.RingVisible==true;
        internal int VisibleBeams=>facing?.VisibleBeams??0;
        internal FirstMilestoneProofReadout Readout=>input?.Readout??default;
        internal void Bind(DropGame assets,FirstMilestone plan,bool reduce,bool shake)
        {
            course=plan;
            input=new FirstMilestonePreviewInput(course);
            view=new Miniature(input.Session.Body,assets,false,reducedMotion:reduce,practiceLens:assets.lens){Shake=shake&&!reduce};
            view.Reset();
            facing=new FirstMilestoneFacing(transform,assets.cream,assets.orange,course,reduce);
            facing.Present(input.Session,view.VisibleRange,view.WasherWorkshopFocus,0);
            foley=new Foley(gameObject);
            input.Session.Body.Contact+=foley.Hit;
            splash=new InkStartupSplash(assets.lens,view,reduce);
        }
        internal void Refuse(string copy)
        {
            error=copy;
            if(input!=null)input.Session.Abort();
            ReleaseView();
            // Refusal is intentional opt-in only, with a working close panel.
            enabled=true;
        }
        static FirstMilestoneKeys Read()
        {
            bool Down(KeyCode a,KeyCode b)=>Input.GetKeyDown(a)||Input.GetKeyDown(b);
            bool confirm=Down(KeyCode.Return,KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space);
            int axis=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            bool left=Input.GetKey(KeyCode.LeftArrow),right=Input.GetKey(KeyCode.RightArrow);
            int arrow=left&&right?2:right?1:left?-1:0;
            return new FirstMilestoneKeys(align:Input.GetKeyDown(KeyCode.S),drop:confirm,
                retry:Input.GetKeyDown(KeyCode.R),exit:Input.GetKeyDown(KeyCode.Escape),
                held:Input.anyKey,aimAxis:axis,arrow:arrow);
        }

        void OnApplicationFocus(bool focused)
        {
            if(focused)return;
            splash?.LoseFocus();
            input?.Step(0,false,splash!=null,default);
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)){Close();return;}
            if(input==null||error!=null)return;
            double dt=Time.unscaledDeltaTime;
            bool focused=Application.isFocused;
            if(splash!=null)
            {
                input.Step(dt,focused,true,Read());
                splash.Pump(dt,focused);
                if(!splash.Blocking){splash.Dispose();splash=null;}
                return; // the splash key/accompanying click cannot release the washer
            }
            Drive(dt,focused,Read());
        }
        internal void Drive(double dt,bool focused,in FirstMilestoneKeys keys)
        {
            if(input==null||splash!=null||error!=null)return;
            dt=Math.Min(.25,dt);
            var s=input.Session;
            bool wasStopped=s.Body.State==Fall.Phase.Stopped;
            var outcome=input.Step(dt,focused,false,keys);
            if(outcome==FirstMilestonePreviewInput.Change.Exit){Close();return;}
            if(outcome==FirstMilestonePreviewInput.Change.Drop||outcome==FirstMilestonePreviewInput.Change.Aim&&wasStopped)
            {
                foley.Clear();
                view.Reset();
                facing.Reset();
                rest=0;hadCollector=hadDirection=false;
                if(outcome==FirstMilestonePreviewInput.Change.Drop){view.BeginAttempt();foley.Drop();}
            }
            if(!focused||!double.IsFinite(dt)||dt<=0)return;
            if(s.Collected&&!hadCollector)foley.ChargeFound();
            if(s.DirectionTaken!=0&&!hadDirection)foley.Rebound();
            hadCollector=s.Collected;hadDirection=s.DirectionTaken!=0;
            if(s.Body.State==Fall.Phase.Stopped)rest+=dt;
            view.Draw(rest,dt);
            facing.Present(s,view.VisibleRange,view.WasherWorkshopFocus,dt);
        }
        void ReleaseView()
        {
            if(input!=null&&foley!=null)input.Session.Body.Contact-=foley.Hit;
            foley?.Clear(); foley=null;
            facing?.Dispose();facing=null;
            splash?.Dispose();splash=null;
            view?.DisposeWorkshopView();view=null;
        }
        void OnDestroy()=>ReleaseView();
        void Close()
        {
            input?.Session.Abort();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }

        static void Fill(Rect area,Color shade)
        {
            var previous=GUI.color;
            GUI.color=shade;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=previous;
        }
        void Styles()
        {
            if(head!=null)return;
            var bold=Resources.Load<Font>(ReceiptTypography.BoldKey);
            head=new GUIStyle(GUI.skin.label){font=bold,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            head.normal.textColor=Paper;
            body=new GUIStyle(head){fontStyle=FontStyle.Normal};
            small=new GUIStyle(body);
            small.normal.textColor=Dim;
        }
        static void Label(Rect rect,string text,GUIStyle style,int desired,int min=10)
        {
            style.fontSize=desired;
            var value=new GUIContent(text);
            while(style.fontSize>min&&style.CalcSize(value).x>rect.width)style.fontSize--;
            GUI.Label(rect,value,style);
        }
        void OnGUI()
        {
            if(splash!=null)return;
            bool paint=Event.current.type==EventType.Repaint;
            if(error==null&&!paint)return;
            var s=Physical;
            if(s==null&&error==null)return;
            Styles();
            bool cue=s?.Pending==true;
            float w=Mathf.Min(Mathf.Min(Screen.width-24,Screen.width*.91f),530);
            float h=cue?85:106;
            float x=cue?(Screen.width-w)*.5f:12;
            float y=cue?Screen.height-h-16:12;
            var panel=new Rect(x,y,w,h);
            if(paint)
            {
                if(error!=null)Fill(new Rect(0,0,Screen.width,Screen.height),Ink);
                Fill(new Rect(x+3,y+3,w,h),new Color32(14,12,25,220));
                Fill(panel,Ink);
                Fill(new Rect(x,y,5,h),Signal);
            }
            var heading=new Rect(x+16,y+7,w-32,32);
            var copy=new Rect(x+16,y+39,w-32,26);
            var hint=new Rect(x+16,y+68,w-32,24);
            if(error!=null)
            {
                Label(heading,"První přechod nejde spustit",head,23);
                Label(copy,error,body,16);
                Label(hint,"Esc · zavřít",small,14);
                if(GUI.Button(new Rect(x+w-105,y+69,88,27),"Zavřít"))Close();
                return;
            }
            if(cue)
            {
                Label(heading,"IMPULS!",head,28);
                Label(copy,course.Direction>0?"Stiskni šipku vpravo":"Stiskni šipku vlevo",body,20);
                Fill(new Rect(x+16,y+71,(w-32)*(float)(s.Remaining/FirstMilestone.Window),6),Signal);
                return;
            }
            bool stopped=s.Body.State==Fall.Phase.Stopped;
            string title=s.View switch
            {
                FirstMilestone.Caption.Handoff=>"PŘECHOD HOTOV!",
                FirstMilestone.Caption.Wrong=>"Jiný směr",
                _=>"První přechod"
            };
            string detail=s.CurrentHandoff?"O dvě patra dál. Další část není v náhledu.":
                s.View==FirstMilestone.Caption.Wrong?"Zkus šipku vyznačenou u spáry.":
                s.DirectionTaken==course.Direction?"Do spáry!":
                !s.StarterCompleted?"Prolom první dvě desky.":stopped?"Impuls můžeš zkusit znovu.":"Proleť kroužkem nad výztuhou.";
            if(stopped)detail=$"{s.Body.Depth:0} m · {detail}";
            string keys=s.Body.State==Fall.Phase.Falling?"Zkouška · bez odměn  |  Esc · zavřít":
                stopped?"R · znovu  |  S · zarovnat  |  Esc · zavřít":
                "S · zarovnat  |  Mezerník · pustit  |  Esc · zavřít";
            Label(heading,title,head,24);
            Label(copy,detail,body,17);
            Label(hint,keys,small,14);
        }
    }
}

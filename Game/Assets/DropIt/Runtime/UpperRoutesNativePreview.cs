using System;
using UnityEngine;

namespace DropIt
{
    public sealed partial class DropGame
    {
        bool OpenUpperRoutesPreview(string[] args)
        {
            var intent=UpperRoutesLaunch.Select(args,!Application.isBatchMode&&!Application.isEditor&&!Debug.isDebugBuild);
            if(intent==FirstMilestoneLaunch.Intent.Off)return false;
            enabled=false; // exit the host before normal startup or any profile access
            if(Application.isBatchMode||Array.IndexOf(args,"-nographics")>=0)
            {
                Debug.LogWarning("DROPIT UPPER ROUTES requires an interactive release player; no other mode was opened.");
                Application.Quit(2);return true;
            }
            var ui=new GameObject("Drop It · rozbočovač / izolovaná zkouška").AddComponent<UpperRoutesNativePreview>();
            if(intent==FirstMilestoneLaunch.Intent.Refuse)
            {ui.Refuse("Použij jen přepínač pro zkoušku tras v desktopovém buildu.");return true;}
            try
            {
                foreach(RoomShell shell in Enum.GetValues(typeof(RoomShell)))if(Room(shell))Availability|=TowerStack.ShellBit(shell);
                UsesUpper=UpperTower.CanBuild(Availability,desk,boardDesk,conferenceFixture,bistroFixture,UpperProfile.Mixed24);
                if(!UsesUpper||!lens||!washer||!slab||!cream||!orange)throw new InvalidOperationException("The upper rooms cannot bind.");
                var stock=CampaignFull.Build(UpperRoutesLaunch.Seed,Availability,desk,boardDesk,conferenceFixture,bistroFixture);
                var course=UpperRoutesLaunch.WantsRehearsal(args)?UpperMilestoneRoutes.OpenRehearsal(true,stock):
                    UpperRoutesLaunch.WantsSpring(args)?UpperMilestoneRoutes.OpenSpring(true,stock):
                    UpperRoutesLaunch.WantsTransfer(args)?UpperMilestoneRoutes.OpenOnward(true,stock):
                    UpperMilestoneRoutes.Open(true,stock);
                if(course==null)throw new InvalidOperationException("The audited route could not bind.");
                // Reuse the already imported Blender prop from the optional
                // Decor build. No portrait, new scene, or story mount required.
                var room=Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.Board);
                var cart=room?Part.Find(room.transform,"Media_Camera",false):null;
                if(!cart)throw new InvalidOperationException("Missing ConferenceCart in the full Decor build.");
                var mesh=cart.GetComponent<MeshFilter>();var paint=cart.GetComponent<MeshRenderer>();
                if(!mesh||!paint||!mesh.sharedMesh)throw new InvalidOperationException("ConferenceCart lost its mesh binding.");
                bool reduce=Array.IndexOf(args,"-reducedMotion")>=0;
                Skyline=TowerSkyBackdrop.Open(lens,true);
                ui.Bind(this,course,mesh,paint,reduce,Array.IndexOf(args,"-noShake")<0);
            }
            catch(Exception e)
            {
                Debug.LogWarning("DROPIT UPPER ROUTES binding failed: "+e.Message);
                ui.Refuse("Chybí horní místnosti nebo vozík. Použij úplný build Decor.");
            }
            return true;
        }
    }

    internal sealed class UpperRoutesNativePreview:MonoBehaviour
    {
        static readonly Color32 Ink=new Color32(27,22,47,255),Paper=new Color32(255,244,220,255),
            Amber=new Color32(255,180,89,255),Mint=new Color32(153,244,218,255),
            Cyan=new Color32(115,223,255,255),Lime=new Color32(205,241,125,255),Dim=new Color32(215,204,196,255);
        UpperMilestoneRoutes course;
        UpperRoutesInput controls;
        Miniature view;
        InkStartupSplash splash;
        UpperRoutesFacing facing;
        Foley foley;
        string error;
        GUIStyle head,body,small;
        double rest;
        int priorOffers,priorUsed;
        UpperSpringCard.Stage priorSpring;
        internal UpperMilestoneRoutes.Session Session=>controls?.Session;
        internal UpperMilestoneRoutes Layout=>course;
        internal bool OnSplash=>splash!=null;
        internal bool Refused=>error!=null;
        internal bool MarkerVisible=>facing?.MarkerVisible==true;
        internal bool CartVisible=>facing?.CartVisible==true;
        internal int VisibleFaces=>facing?.VisibleFaces??0;
        internal void Bind(DropGame assets,UpperMilestoneRoutes plan,MeshFilter cart,MeshRenderer paints,bool reduce,bool shake)
        {
            course=plan;controls=new UpperRoutesInput(plan);
            view=new Miniature(Session.Body,assets,false,reducedMotion:reduce,practiceLens:assets.lens){Shake=shake&&!reduce};
            view.Reset();
            facing=new UpperRoutesFacing(transform,plan,assets.cream,cart,paints,reduce);
            facing.Present(Session,view.VisibleRange,view.WasherWorkshopFocus,0,0);
            foley=new Foley(gameObject);Session.Body.Contact+=foley.Hit;
            splash=new InkStartupSplash(assets.lens,view,reduce);
        }
        internal void Refuse(string copy)
        {
            error=copy;Session?.Abort();ReleaseView();controls=null;
        }
        void ReleaseView()
        {
            if(Session!=null&&foley!=null)Session.Body.Contact-=foley.Hit;
            foley?.Clear();foley=null;
            facing?.Dispose();facing=null;
            splash?.Dispose();splash=null;
            view?.DisposeWorkshopView();view=null;
        }
        void OnDestroy()=>ReleaseView();
        void OnApplicationFocus(bool focus)
        {
            if(focus)return;
            splash?.LoseFocus();controls?.Step(0,false,splash!=null,default);
        }
        static FirstMilestoneKeys Read()
        {
            bool drop=Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            bool left=Input.GetKey(KeyCode.LeftArrow),right=Input.GetKey(KeyCode.RightArrow);
            int axis=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            return new FirstMilestoneKeys(align:Input.GetKeyDown(KeyCode.S),drop:drop,retry:Input.GetKeyDown(KeyCode.R),
                exit:Input.GetKeyDown(KeyCode.Escape),held:Input.anyKey,aimAxis:axis,arrow:left&&right?2:right?1:left?-1:0);
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)){Close();return;}
            if(controls==null||error!=null)return;
            double dt=Time.unscaledDeltaTime;
            bool focused=Application.isFocused;
            if(splash!=null)
            {
                controls.Step(dt,focused,true,Read());splash.Pump(dt,focused);
                if(!splash.Blocking){splash.Dispose();splash=null;}
                return; // the title's key is never a release
            }
            Drive(dt,focused,Read(),course.Spring&&Input.GetKey(KeyCode.E),course.Rehearsal&&Input.GetKeyDown(KeyCode.T));
        }
        internal void Drive(double dt,bool focused,in FirstMilestoneKeys keys,bool springKey=false,bool rehearse=false)
        {
            if(controls==null||splash!=null||error!=null)return;
            var s=Session;bool wasStopped=s.Body.State==Fall.Phase.Stopped;
            var shift=controls.Step(dt,focused,false,keys,springKey,rehearse);
            if(shift==UpperRoutesInput.Change.Exit){Close();return;}
            if(shift==UpperRoutesInput.Change.Drop||shift==UpperRoutesInput.Change.Aim&&wasStopped)
            {
                foley.Clear();view.Reset();facing.Reset();rest=0;priorOffers=priorUsed=0;priorSpring=default;
                if(shift==UpperRoutesInput.Change.Drop){view.BeginAttempt();foley.Drop();}
            }
            if(!focused||!double.IsFinite(dt)||dt<=0)return;
            dt=Math.Min(.25,dt);
            int used=0;for(int i=0;i<s.CueCount;i++)used+=Math.Abs(s.Used(i));
            if(s.Offers>priorOffers)foley.ChargeFound();
            if(used>priorUsed)foley.Rebound();
            priorOffers=s.Offers;priorUsed=used;
            var spring=UpperSpringCard.Read(s).Current;
            if(spring!=priorSpring)
            {
                if(spring==UpperSpringCard.Stage.Choice&&priorSpring==UpperSpringCard.Stage.None)foley.ChargeFound();
                else if(spring==UpperSpringCard.Stage.Loaded)foley.ChargeArmed();
                else if(spring is UpperSpringCard.Stage.Short or UpperSpringCard.Stage.Full)foley.Rebound();
                priorSpring=spring;
            }
            if(s.Body.State==Fall.Phase.Stopped)rest+=dt;
            view.Draw(rest,dt);
            facing.Present(s,view.VisibleRange,view.WasherWorkshopFocus,dt,rest);
        }
        void Close()
        {
            Session?.Abort();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        static void Fill(Rect area,Color shade)
        {
            Color old=GUI.color;GUI.color=shade;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=old;
        }
        void Styles()
        {
            if(head!=null)return;
            var bold=Resources.Load<Font>(ReceiptTypography.BoldKey);
            head=new GUIStyle(GUI.skin.label){font=bold,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            head.normal.textColor=Paper;body=new GUIStyle(head){fontStyle=FontStyle.Normal};
            small=new GUIStyle(body);small.normal.textColor=Dim;
        }
        static void Fit(Rect r,string value,GUIStyle style,int desired)
        {
            style.fontSize=desired;var label=new GUIContent(value);
            while(style.fontSize>10&&style.CalcSize(label).x>r.width)style.fontSize--;
            GUI.Label(r,label,style);
        }
        static string Arrow(int d)=>d>0?"Stiskni šipku vpravo":"Stiskni šipku vlevo";
        void SpringMeters(float x,float y,float width,UpperSpringCard spring)
        {
            float half=(width-42)*.5f,right=x+26+half;
            var dark=new Color32(79,72,97,255);
            Fit(new Rect(x+16,y+90,half,18),"Natažení",small,13);
            Fit(new Rect(right,y+90,half,18),"Zbývá čas",small,13);
            Fill(new Rect(x+16,y+111,half,5),dark);
            Fill(new Rect(right,y+111,half,5),dark);
            Fill(new Rect(x+16,y+111,half*(float)spring.Load,5),Lime);
            Fill(new Rect(right,y+111,half*(float)spring.Time,5),Dim);
        }
        void OnGUI()
        {
            if(splash!=null||Session==null&&error==null)return;
            bool draw=Event.current.type==EventType.Repaint;
            if(error==null&&!draw)return;
            Styles();var s=Session;
            var spring=UpperSpringCard.Read(s);
            var stamp=UpperRoutesStamp.Read(s);
            var memory=s?.Memory;
            bool cue=stamp.Pending&&!spring.Visible,borrows=cue&&memory?.Borrows(stamp.Number-1)==true;
            Color tone=spring.Visible?Lime:borrows?Mint:stamp.Number==4?Cyan:stamp.Number==3?Mint:Amber;
            float w=Mathf.Min(Screen.width*.92f,530),h=cue?85:spring.Active?125:106;
            float x=cue?(Screen.width-w)*.5f:12, y=cue?Screen.height-h-16:12;
            if(draw)
            {
                if(error!=null)Fill(new Rect(0,0,Screen.width,Screen.height),Ink);
                Fill(new Rect(x+3,y+3,w,h),new Color32(14,12,25,220));
                Fill(new Rect(x,y,w,h),Ink);Fill(new Rect(x,y,5,h),tone);
            }
            var a=new Rect(x+16,y+7,w-32,32);var b=new Rect(x+16,y+39,w-32,26);var c=new Rect(x+16,y+68,w-32,24);
            if(error!=null)
            {
                Fit(a,"Zkoušku tras nejde spustit",head,23);Fit(b,error,body,16);Fit(c,"Esc · zavřít",small,14);
                if(GUI.Button(new Rect(x+w-105,y+69,88,27),"Zavřít"))Close();return;
            }
            if(spring.Visible)
            {
                Fit(a,spring.Title,head,25);Fit(b,spring.Instruction,body,17);
                Fit(c,spring.Active?UpperSpringCard.Choices:"Zkouška bez odměn  |  Esc · zavřít",small,14);
                if(spring.Active)SpringMeters(x,y,w,spring);
                return;
            }
            if(cue)
            {
                string instruction=stamp.Number switch
                {
                    1=>Arrow(course.Direction),
                    3=>Arrow(s.ReturnDirection),
                    4=>s.OutboundDirection<0?"Do levé koleje: šipka vlevo":"Do pravé koleje: šipka vpravo",
                    _=>course.CartSide>0?"Vlevo: čisto   |   Vpravo: vozík":"Vlevo: vozík   |   Vpravo: čisto"
                };
                if(borrows)
                {
                    Fit(a,$"NAUČENÝ · SEBRÁNO {stamp.Number}/4",head,25);
                    Fit(b,memory.Direction(stamp.Number-1)<0?"Vlevo. Šipkou převezmeš řízení.":"Vpravo. Šipkou převezmeš řízení.",body,17);
                }
                else
                {
                    string title=memory?.HandedBack==true&&stamp.Number==memory.Learned+1?
                        $"TEĎ TY · SEBRÁNO {stamp.Number}/4":stamp.Title;
                    Fit(a,title,head,25);Fit(b,instruction,body,18);
                }
                Fill(new Rect(x+16,y+71,(w-32)*(float)(s.Remaining/s.OfferWindow),6),tone);
                return;
            }
            if(stamp.Visible)
            {
                // Use the ordinary non-cue card, not a second overlay. The
                // action is acknowledged; the physical stop owns the result.
                string next=stamp.Expired?"Zkouška bez odměn  |  Esc · zavřít":
                    stamp.Number==1&&stamp.Used==course.Direction?"Další kroužek: zvol dráhu.  |  Esc · zavřít":
                    stamp.Number==2?"Další kroužek: šipka dovnitř.  |  Esc · zavřít":
                    course.Onward&&stamp.Number==3&&s.OutboundDirection!=0?"Za spárou vyhlížej modrou výhybku.":
                    course.Spring&&stamp.Number==4&&stamp.Used==s.Route?"Za výhybkou: volný pád, nebo drž E.":
                    "Zkouška bez odměn  |  Esc · zavřít";
                string status=memory?.UsedReplay(stamp.Number-1)==true?$"ZOPAKOVÁNO · SEBRÁNO {stamp.Number}/4":stamp.Title;
                Fit(a,status,head,24);Fit(b,stamp.Outcome,body,17);Fit(c,next,small,14);
                return;
            }
            bool stopped=s.Body.State==Fall.Phase.Stopped,falling=s.Body.State==Fall.Phase.Falling;
            bool transferStop=stopped&&course.Onward&&s.Body.StopFloor==UpperTransferLeg.Gate;
            bool shortSpring=stopped&&s.Spring?.Spent==UpperSpringLeg.Power.Short;
            string heading=s.SpringFinish?"SERVISNÍ ŠACHTA":s.CoastFinish?"ŠIROKÁ ŠACHTA":shortSpring?"KRÁTKÝ PŘESKOK":
                s.CurrentFinish?"PRŮJEZD HOTOV!":transferStop?"VÝHYBKA":
                stopped&&s.Body.StopFloor==UpperMilestoneRoutes.Split?"ROZBOČOVAČ":
                stopped&&s.Body.StopFloor==UpperMilestoneRoutes.Merge?"SVOD":course.Rehearsal?"Nácvik trasy":
                course.Spring?"Zkouška přeskoku":course.Onward?"Zkouška výhybky":"Zkouška tras";
            string detail=s.SpringFinish?"Nabitý přeskok přidal 18 m.":s.CoastFinish?"Průlet bez přeskoku dokončen.":
                shortSpring?"Příště pusť E až po NABITO.":
                s.CurrentFinish?s.CartHit?"Vozík zasažen. Trasa dokončena.":"Čistá trasa dokončena.":
                transferStop?"Modrý kroužek: šipka ven do své koleje.":
                stopped&&s.Body.StopFloor==UpperMilestoneRoutes.Split?"U dalšího kroužku vyber stranu.":
                stopped&&s.Body.StopFloor==UpperMilestoneRoutes.Merge?
                    (course.Onward?"Tady použij šipku dovnitř.":"Poslední šipka míří dovnitř."):
                !s.StarterDone?"Nejdřív prolom první dvě desky.":stopped?"Zarovnej se a zkus první impuls.":
                !falling?"Zarovnej nájezd nad první impuls.":"Proleť oranžovým kroužkem.";
            if(stopped)detail=$"{s.Body.Depth:0} m · {detail}";
            string help=falling?(memory?.Playing==true?"Naučený začátek  |  Šipka · převzít řízení":"Zkouška bez odměn  |  Esc · zavřít"):
                stopped?(memory?.Learned>0?$"T · naučené {memory.Learned}/4  |  R · ručně  |  Esc · zavřít":
                    "R · znovu  |  S · zarovnat  |  Esc · zavřít"):
                "S · zarovnat  |  Mezerník · pustit  |  Esc · zavřít";
            Fit(a,heading,head,24);Fit(b,detail,body,17);Fit(c,help,small,14);
        }
    }
}

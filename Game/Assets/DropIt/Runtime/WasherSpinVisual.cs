using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DropIt
{
    /// <summary>Optional presentation on the original art. The mounted rigid frame is untouched.</summary>
    internal sealed class WasherSpinVisual
    {
        readonly WasherSpinTiming timing=new();
        readonly Transform door, drum;
        readonly Vector3 doorHome,drumHome;
        readonly Quaternion doorHomeRotation;
        readonly Mesh inlay;
        readonly GameObject note;
        readonly Text status;
        readonly bool reduced;
        WasherSpinTiming.Pose pose;
        public readonly Transform RenderPivot;
        public bool Powered=>timing.State==WasherSpinTiming.Mode.Powered;
        internal WasherSpinTiming.Pose Displayed=>pose;
        internal bool Reduced=>reduced;
        internal bool InlayDrawn=>drum.gameObject.activeSelf;
        internal bool NoticeDrawn=>note.activeSelf;

        internal static WasherSpinVisual Open(Transform machine,Camera lens,bool reduced)
        {
            var body=Part.Find(machine,"Washer_Body",false);
            var door=Part.Find(machine,"Washer_Door",false);
            var sock=Part.Find(machine,"Sock",false);
            var panel=door?door.GetComponent<MeshRenderer>():null;
            var filter=door?door.GetComponent<MeshFilter>():null;
            // User's bound FBX is three renderer parts under a single nested rig.
            // If that ever changes, skip the optional preview rather than guess.
            var imported=machine.childCount==1?machine.GetChild(0):null;
            if(!body||!door||!sock||!panel||!filter||!filter.sharedMesh||!imported||
                !body.IsChildOf(imported)||!door.IsChildOf(imported)||!sock.IsChildOf(imported)||
                imported.GetComponentInChildren<Collider>(true)||imported.GetComponentInChildren<Rigidbody>(true))
            {
                Debug.LogWarning("DropIt spin preview: original washer render rig unavailable; leaving it alone.");
                return null;
            }
            var glass=Named(panel,"GlassEdge");
            var glint=Named(panel,"Glint");
            var hinge=machine.InverseTransformPoint(door.position);
            if(!glass||!glint||!lens||Vector3.Distance(hinge,new Vector3(-.676f,-.127f,-.844f))>.035f||
               machine.InverseTransformPoint(panel.bounds.center).z>-.75f)
            {
                Debug.LogWarning("DropIt spin preview: original glass or hinge no longer matches prototype.");
                return null;
            }
            return new WasherSpinVisual(machine,imported,door,glass,glint,lens,reduced);
        }

        static Material Named(Renderer panel,string name)
        {
            foreach(var m in panel.sharedMaterials)if(m&&m.name==name)return m;
            return null;
        }

        WasherSpinVisual(Transform machine,Transform imported,Transform door,Material glass,Material glint,
            Camera lens,bool reducedMotion)
        {
            reduced=reducedMotion;
            this.door=door;
            RenderPivot=new GameObject("Washer render-only balance pivot").transform;
            RenderPivot.SetParent(machine,false);
            // The new pivot is the identity in precisely the same parent space.
            // Preserve the imported 180° Y frame and original scale unmodified.
            imported.SetParent(RenderPivot,false);
            doorHome=RenderPivot.InverseTransformPoint(door.position);
            doorHomeRotation=Quaternion.Inverse(RenderPivot.rotation)*door.rotation;
            drumHome=new Vector3(0,WasherDrumProfile.CenterY,WasherDrumProfile.CenterZ);
            drum=new GameObject("Drum paddles · optical inlay",typeof(MeshFilter),typeof(MeshRenderer)).transform;
            drum.SetParent(RenderPivot,false);
            var mesh=drum.GetComponent<MeshFilter>();
            inlay=BuildInlay();
            mesh.sharedMesh=inlay;
            var rdr=drum.GetComponent<MeshRenderer>();
            rdr.sharedMaterials=new[]{glass,glint};
            rdr.shadowCastingMode=ShadowCastingMode.Off;
            rdr.receiveShadows=false;
            rdr.lightProbeUsage=LightProbeUsage.Off;
            drum.gameObject.SetActive(false);

            note=new GameObject("Spin preview notice",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
            var canvas=note.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=1.92f;
            canvas.sortingOrder=21;
            var scaling=note.GetComponent<CanvasScaler>();
            scaling.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaling.referenceResolution=new Vector2(960,600);
            scaling.matchWidthOrHeight=.55f;
            var group=note.GetComponent<CanvasGroup>();
            group.interactable=group.blocksRaycasts=false;
            var wrap=Box(note.transform,"Physical controls unchanged",new Vector2(.5f,1),new Vector2(0,-12),276,46);
            var card=wrap.gameObject.AddComponent<Image>();
            card.color=new Color32(14,32,118,242);card.raycastTarget=false;
            var fallback=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var font=Resources.Load<Font>(ReceiptTypography.BoldKey);
            status=Line(wrap,"Stav bubnu",-3,22,17,font?font:fallback,new Color32(255,244,220,255));
            Line(wrap,"Pouze obraz · bez vlivu na pád",-24,18,12,fallback,new Color32(227,234,255,255));
            Mark(WasherSpinTiming.Mode.Off,true);
        }

        static RectTransform Box(Transform root,string name,Vector2 anchor,Vector2 offset,float w,float h)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(root,false);
            rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=offset;rect.sizeDelta=new Vector2(w,h);
            return rect;
        }

        static Text Line(Transform root,string label,float y,float h,int px,Font font,Color color)
        {
            var rect=Box(root,"Preview only",new Vector2(.5f,1),new Vector2(0,y),266,h);
            var t=rect.gameObject.AddComponent<Text>();
            t.font=font;t.fontSize=px;t.text=label;t.color=color;t.alignment=TextAnchor.MiddleCenter;
            t.supportRichText=false;t.raycastTarget=false;
            return t;
        }

        public void Toggle(uint seed)
        {
            if(Powered)Reset();
            else timing.Start(seed);
        }

        public void Release(double simTime)=>timing.Release(simTime);
        public void Reset()=>timing.Stop();
        public void HideNotice()=>note.SetActive(false);

        public void PoseFrame(bool aiming,bool landed,double t,double dt,double clearance)
        {
            if(aiming)timing.AdvanceAim(dt);
            pose=timing.Read(t,reduced,landed,clearance);
            // Only the renderer subtree rotates. The original washer root,
            // workshop focus, physics, ornament fixtures and camera keep their frame.
            RenderPivot.localRotation=pose.Roll==0&&pose.Pitch==0?Quaternion.identity:
                Quaternion.Euler(pose.Pitch,0,pose.Roll);
            Mark(pose.Drive,aiming);
        }

        public void FrameInlay()
        {
            bool visible=pose.Visible&&pose.Openness>0;
            if(drum.gameObject.activeSelf!=visible)drum.gameObject.SetActive(visible);
            if(!visible)return;
            var hinge=RenderPivot.InverseTransformPoint(door.position);
            var tilt=Quaternion.Inverse(RenderPivot.rotation)*door.rotation*Quaternion.Inverse(doorHomeRotation);
            // Preserve the artwork's independent hinge jolt. The glass, highlights,
            // rubber seal and handle never spin; only this tiny inlay behind the glare.
            var hidden=Vector3.forward*((1-pose.Openness)*.015f);
            drum.localPosition=hinge+tilt*(drumHome-doorHome+hidden);
            drum.localRotation=tilt*Quaternion.AngleAxis(pose.Drum,Vector3.forward);
        }

        void Mark(WasherSpinTiming.Mode mode,bool aiming)
        {
            bool show=aiming||mode==WasherSpinTiming.Mode.Coasting;
            if(note.activeSelf!=show)note.SetActive(show);
            if(!show)return;
            string label=mode switch
            {
                WasherSpinTiming.Mode.Powered=>reduced?"F · BĚŽÍ BEZ POHYBU":"F  ·  BUBEN BĚŽÍ",
                WasherSpinTiming.Mode.Coasting=>"ODPOJENO · BUBEN DOBÍHÁ",
                _=>"F  ·  ROZTOČIT BUBEN"
            };
            if(status.text!=label)status.text=label;
        }

        public void Dispose()
        {
            if(inlay)Object.Destroy(inlay);
            if(note)Object.Destroy(note);
        }

        static Mesh BuildInlay()
        {
            var p=new List<Vector3>(150);
            var n=new List<Vector3>(150);
            var dark=new List<int>(120);
            var bright=new List<int>(48);
            // Three pressed paddles: outer scoops, two shorter ribs, one pale
            // strip on a single lobe so rotation reads even in the miniature view.
            for(int blade=0;blade<3;blade++)
            {
                float phase=blade*120;
                Strip(.26f,.407f,phase-9,phase+18,5,dark);
                Strip(.350f,WasherDrumProfile.Outer,phase+27,phase+49,4,dark);
                for(int hole=0;hole<3;hole++)
                    Strip(.341f,.367f,phase+55+hole*7,phase+57+hole*7,1,dark);
            }
            Strip(.227f,.306f,24,57,6,bright);
            Strip(.302f,.335f,57,72,3,bright);
            var mesh=new Mesh{name="Washer pilot · rotor inlay under original front glass glints"};
            mesh.SetVertices(p);mesh.SetNormals(n);mesh.subMeshCount=2;
            mesh.SetTriangles(dark,0);mesh.SetTriangles(bright,1);mesh.RecalculateBounds();
            return mesh;
            void Strip(float inner,float outer,float start,float end,int steps,List<int> ix)
            {
                foreach(float ring in new[]{.17f,.29f,.39f})
                    if(inner<ring&&ring<outer)
                    {
                        Strip(inner,ring,start,end,steps,ix);
                        Strip(ring,outer,start,end,steps,ix);
                        return;
                    }
                int j=p.Count;
                for(int i=0;i<=steps;i++)
                {
                    float a=Mathf.Lerp(start,end,(float)i/steps)*Mathf.Deg2Rad;
                    Vertex(inner,a);Vertex(outer,a);
                }
                for(int i=0;i<steps;i++,j+=2)
                {
                    ix.Add(j);ix.Add(j+2);ix.Add(j+1);
                    ix.Add(j+1);ix.Add(j+2);ix.Add(j+3);
                }
            }
            void Vertex(float r,float angle)
            {
                p.Add(new Vector3(r*Mathf.Cos(angle),r*Mathf.Sin(angle),WasherDrumProfile.Front(r)-WasherDrumProfile.ProjectionDepth));
                n.Add(Vector3.back);
            }
        }
    }
}

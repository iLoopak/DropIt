using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One world, drawn in the solver's metres. The wide view is not a
    // prerecorded illustration. The cutaway is rebound to the selected
    // receiving tower with an origin rebase at the real roof contact.
    internal sealed partial class ExcursionView
    {
        enum Ink { Paper,Navy,Brick,Ochre,Glass,Steel,Leaf,Moss,Rock,Sun,Shadow,White,Sand,Clay,SkyMint,SeaFog,Birch,
            Turf,DarkPine,Umber,Coal,Blush,BlueMist,Lavender }
        // A disciplined toy-diorama palette inspired by the user's original
        // cobalt / emerald / warm cream art direction. No borrowed model/IP.
        static readonly Color32[] Palette={
            new(255,232,185,255),new(24,44,74,255),new(195,70,43,255),new(253,166,45,255),
            new(40,138,150,255),new(74,114,127,255),new(79,170,82,255),new(30,119,83,255),
            new(129,123,110,255),new(255,207,54,255),new(46,66,92,255),new(255,249,224,255),
            new(232,190,126,255),new(165,107,74,255),new(115,197,196,255),new(83,135,177,255),new(192,208,91,255),
            new(139,188,79,255),new(21,83,70,255),new(107,73,53,255),new(37,54,66,255),
            new(225,136,97,255),new(118,171,202,255),new(72,113,164,255)};
        readonly Material[] paint=new Material[Palette.Length];
        readonly List<Mesh> owned=new List<Mesh>();
        Texture2D groundTexture;Material groundPaint;
        readonly Transform root,door,city,east,west,eastRoof,westRoof;
        ExcursionCourse course;
        internal ExcursionView(Material source)
        {
            for(int i=0;i<paint.Length;i++)
            {
                // Source is the existing stock washer URP/Lit material, not
                // the UNLIT ribbon used by 04–06. Reuse its compiled shader
                // and reset any inherited maps/keywords per exterior ink.
                paint[i]=new Material(source){name="Exterior / "+(Ink)i,color=Palette[i]};
                if(paint[i].HasProperty("_BaseMap"))paint[i].SetTexture("_BaseMap",Texture2D.whiteTexture);
                foreach(var k in new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP","_EMISSION","_ALPHATEST_ON","_SURFACE_TYPE_TRANSPARENT"})paint[i].DisableKeyword(k);
                foreach(var k in new[]{"_BumpMap","_MetallicGlossMap","_OcclusionMap","_EmissionMap"})if(paint[i].HasProperty(k))paint[i].SetTexture(k,null);
                if(paint[i].HasProperty("_EmissionColor"))paint[i].SetColor("_EmissionColor",new Color32(0,0,0,255));
                if(paint[i].HasProperty("_BaseColor"))paint[i].SetColor("_BaseColor",Palette[i]);
                if(paint[i].HasProperty("_Smoothness"))paint[i].SetFloat("_Smoothness",(Ink)i==Ink.Glass?.42f:.16f);
                if(paint[i].HasProperty("_Metallic"))paint[i].SetFloat("_Metallic",(Ink)i==Ink.Glass?.15f:0);
            }
            root=new GameObject("VEDLEJŠÍ DŮM • SERVISNÍ SVAH").transform;
            door=Group("Otevřený servisní portál");
            city=Group("Ulice a daleká zástavba");
            east=Group("Východ · střešní ateliér");
            west=Group("Západ · terasové průmyslové město");
            eastRoof=Group("Východ · skutečná dopadová deska",east);
            westRoof=Group("Západ · skutečná dopadová deska",west);
            Reset();
        }
        Transform Group(string name,Transform parent=null)
        {var o=new GameObject(name).transform;o.SetParent(parent?parent:root,false);return o;}
        internal void Reset(){root.gameObject.SetActive(false);root.position=Vector3.zero;}
        internal void Dispose()
        {
            if(root)Object.Destroy(root.gameObject);
            foreach(var m in owned)if(m)Object.Destroy(m);
            foreach(var mat in paint)if(mat)Object.Destroy(mat);
            ReleaseGround();
        }
        sealed class Batch
        {
            readonly List<Vector3>[] vertices=new List<Vector3>[Palette.Length];
            readonly List<int>[] tris=new List<int>[Palette.Length];
            internal Batch(){for(int i=0;i<vertices.Length;i++){vertices[i]=new();tris[i]=new();}}
            internal void Face(Ink ink,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                var v=vertices[(int)ink];var t=tris[(int)ink];int n=v.Count;
                v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n);t.Add(n+2);t.Add(n+3);
            }
            internal void Tri(Ink ink,Vector3 a,Vector3 b,Vector3 c)
            {
                var v=vertices[(int)ink];var t=tris[(int)ink];int n=v.Count;
                v.Add(a);v.Add(b);v.Add(c);t.Add(n);t.Add(n+1);t.Add(n+2);
            }
            internal void Box(Ink color,float x,float y,float z,float w,float h,float depth)
            {
                float a=x-w/2,b=x+w/2,c=y-h/2,d=y+h/2,e=z-depth/2,f=z+depth/2;
                Vector3 p=new(a,c,e),q=new(b,c,e),r=new(b,d,e),s=new(a,d,e),
                    P=new(a,c,f),Q=new(b,c,f),R=new(b,d,f),S=new(a,d,f);
                Face(color,p,s,r,q);Face(color,P,Q,R,S);Face(color,p,P,S,s);Face(color,q,r,R,Q);
                Face(color,s,S,R,r);Face(color,p,q,Q,P);
            }
            // Selective actual bevel on high-visibility cornices and toy
            // casing-like masonry: octagonal footprint plus two soft edge
            // rings. Ordinary distant windows keep the cheaper box mesh.
            internal void BevelBox(Ink ink,float x,float y,float z,float w,float h,float depth,float bevel)
            {
                float a=w*.5f,c=depth*.5f,t=h*.5f,r=Math.Min(bevel,Math.Min(a,Math.Min(c,t))*.78f);
                if(r<.012f){Box(ink,x,y,z,w,h,depth);return;}
                Vector3 P(int j,int layer)
                {
                    float inset=(layer==0||layer==3)?r*.48f:0,aa=a-inset,cc=c-inset,rr=Math.Max(.012f,r-inset*.38f);
                    var points=new (float x,float z)[]{(-aa+rr,-cc),(aa-rr,-cc),(aa,-cc+rr),(aa,cc-rr),(aa-rr,cc),(-aa+rr,cc),(-aa,cc-rr),(-aa,-cc+rr)};
                    var u=points[j%8];float yy=layer switch{0=>-t,1=>-t+r,2=>t-r,_=>t};return V(x+u.x,y+yy,z+u.z);
                }
                for(int j=0;j<8;j++)
                {
                    for(int k=0;k<3;k++)Face(ink,P(j,k),P(j,k+1),P(j+1,k+1),P(j+1,k));
                    Tri(ink,P(j+1,3),P(j,3),V(x,y+t,z));Tri(ink,P(j,0),P(j+1,0),V(x,y-t,z));
                }
            }
            internal void Bank(Ink top,Ink front,float ax,float ay,float bx,float by,float z0,float z1,float bottom)
            {
                Vector3 a=new(ax,ay,z0),b=new(bx,by,z0),c=new(bx,by,z1),d=new(ax,ay,z1),
                    A=new(ax,bottom,z0),B=new(bx,bottom,z0),C=new(bx,bottom,z1),D=new(ax,bottom,z1);
                // Order by x; all normals face the visible volume.
                if(ax>bx){(a,b)=(b,a);(c,d)=(d,c);(A,B)=(B,A);(C,D)=(D,C);}
                Face(top,a,d,c,b);Face(front,a,b,B,A);Face(front,d,D,C,c);Face(front,a,A,D,d);Face(front,b,c,C,B);
            }
            internal void Layer(Ink top,Ink front,float ax,float ay,float bx,float by,float z0,float z1,float thickness)
            {
                if(ax>bx){(ax,bx)=(bx,ax);(ay,by)=(by,ay);}
                Vector3 a=new(ax,ay,z0),b=new(bx,by,z0),c=new(bx,by,z1),d=new(ax,ay,z1),
                    A=new(ax,ay-thickness,z0),B=new(bx,by-thickness,z0),C=new(bx,by-thickness,z1),D=new(ax,ay-thickness,z1);
                Face(top,a,d,c,b);Face(front,a,b,B,A);Face(front,d,D,C,c);Face(front,a,A,D,d);Face(front,b,c,C,B);
            }
            internal void Crown(Ink color,float x,float y,float z,float rx,float ry,float rz)
            {
                const int N=9;
                Vector3 Point(int i,int band)
                {
                    float angle=6.283185f*(i%N)/N+band*.29f;
                    float h=band==0?-.64f:band==1?0:.65f,r=band==1?1:.72f;
                    return new Vector3(x+(float)Math.Cos(angle)*rx*r,y+h*ry,z+(float)Math.Sin(angle)*rz*r);
                }
                for(int j=0;j<N;j++)
                {
                    Face(color,Point(j,0),Point(j,1),Point(j+1,1),Point(j+1,0));
                    Face(color,Point(j,1),Point(j,2),Point(j+1,2),Point(j+1,1));
                    Face(color,Point(j,2),new Vector3(x,y+ry,z),new Vector3(x,y+ry,z),Point(j+1,2));
                    Face(color,Point(j,0),Point(j+1,0),new Vector3(x,y-ry,z),new Vector3(x,y-ry,z));
                }
            }
            internal void Commit(Transform parent,Material[] mats,List<Mesh> owned,bool casts=false)
            {
                for(int i=0;i<vertices.Length;i++)
                {
                    if(vertices[i].Count==0)continue;
                    var m=new Mesh{name="Hand-built exterior / "+(Ink)i};
                    if(vertices[i].Count>65535)m.indexFormat=IndexFormat.UInt32;
                    m.SetVertices(vertices[i]);m.SetTriangles(tris[i],0);m.RecalculateNormals();m.RecalculateBounds();
                    var g=new GameObject("Exterior / "+(Ink)i,typeof(MeshFilter),typeof(MeshRenderer));
                    g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=m;
                    var renderer=g.GetComponent<MeshRenderer>();renderer.sharedMaterial=mats[i];
                    renderer.shadowCastingMode=casts?ShadowCastingMode.On:ShadowCastingMode.Off;renderer.receiveShadows=true;
                    owned.Add(m);
                }
            }
        }
        void ReleaseGround()
        {
            if(groundPaint)Object.Destroy(groundPaint);if(groundTexture)Object.Destroy(groundTexture);
            groundPaint=null;groundTexture=null;
        }
        void Clear(Transform group)
        {
            for(int i=group.childCount-1;i>=0;i--)
            {
                var child=group.GetChild(i);
                if(child==eastRoof||child==westRoof)continue;
                child.gameObject.SetActive(false);Object.Destroy(child.gameObject);
            }
        }
        void Build(ExcursionCourse c)
        {
            course=c;Clear(door);Clear(city);Clear(east);Clear(west);Clear(eastRoof);Clear(westRoof);
            foreach(var m in owned)if(m)Object.Destroy(m);owned.Clear();ReleaseGround();
            float y=(float)c.DoorY,ey=(float)c.EastRoof,wy=(float)c.WestRoof,ex=(float)ExcursionCourse.Right,wx=(float)ExcursionCourse.Left;
            BuildWorld(c,y,ey,wy,ex,wx);
        }
        // Arming a switch changes a future arrival, not the current pose. Ease
        // only the camera's forecast; actual flight/contact times never drift.
        static float RouteBlend(ExcursionCourse.Flight v,double age)=>!v.TurnoutSelected?1:
            Smooth((float)v.TurnoutAt,(float)(v.TurnoutAt+.55),(float)age);
        static double ViewDuration(ExcursionCourse.Flight v,double age)=>!v.TurnoutSelected?v.Duration:
            v.StockDuration+(v.Duration-v.StockDuration)*RouteBlend(v,age);
        double Wide(Fall f,double rest,bool quiet)
        {
            var flight=f.OutsideFlight;if(flight==null)return 0;
            if(f.InExcursion)
            {
                if(quiet)return 1;
                float age=(float)(f.Time-flight.Start);
                float horizon=(float)ViewDuration(flight,f.Time-flight.Start);
                float dock=flight.Direction<0?Smooth(horizon-1.10f,horizon,age):0;
                return Smooth(0,.40f,age)*(1-.18f*dock);
            }
            double after=f.Time+rest-(flight.Start+flight.Duration);
            return quiet?0:(flight.Direction<0?.82:1)*(1-Smooth(0,flight.Direction<0?1.18f:1.48f,(float)after));
        }
        internal void Present(Fall f,double rest,bool quiet=false)
        {
            if(!f.ExcursionFitted){Reset();return;}
            if(!ReferenceEquals(course,f.Excursion))Build(f.Excursion);
            var flight=f.OutsideFlight;
            bool aperture=flight==null,
                wide=flight!=null&&(f.InExcursion||Wide(f,rest,quiet)>0);
            root.gameObject.SetActive(aperture||wide);
            root.position=new Vector3(f.ExcursionGap>0?(float)-flight.Offset:0,0,0);
            door.gameObject.SetActive(aperture||wide);
            city.gameObject.SetActive(wide);
            east.gameObject.SetActive(wide&&flight.Direction>0);
            west.gameObject.SetActive(wide&&flight.Direction<0);
            eastRoof.gameObject.SetActive(f.InExcursion);
            westRoof.gameObject.SetActive(f.InExcursion);
        }

        internal readonly struct BodyArt
        {
            internal readonly float X,Y,Z,Roll,Yaw;
            internal BodyArt(float x,float y,float z,float roll,float yaw){X=x;Y=y;Z=z;Roll=roll;Yaw=yaw;}
        }
        internal readonly struct RibbonArt
        {
            internal readonly double From,To;internal readonly float Outer,Inner;
            internal RibbonArt(double from,double to,float outer,float inner){From=from;To=to;Outer=outer;Inner=inner;}
        }
        internal static RibbonArt TrailOf(ExcursionCourse.Flight v,double age)
        {
            double speed=ExcursionPilot.Speed(v.At(age)),power=Math.Min(1,speed/36);
            // Actual elapsed path only; end just behind the moving cabinet,
            // broader creamy/orange tapered signature at real high speed.
            double to=Math.Max(0,age-1.0/Math.Max(4,speed));
            return new RibbonArt(Math.Max(0,to-(.31+.35*power)),to,.36f+.34f*(float)power,.17f+.18f*(float)power);
        }
        internal static BodyArt PositionOf(ExcursionCourse.Flight flight,double age,bool quiet)
        {
            var pose=flight.At(age);
            // On the slope, roll the original model onto the real tangent
            // and rotate about the contact point, not through the stone.
            // This changes only the presentation, never the swept collision.
            bool west=flight.Direction<0,slide=west&&age>=flight.AirSeconds;
            float airRoll=quiet?0:Clamp((float)(-pose.VX*.58),-24,24)*Smooth(0,.27f,(float)age);
            float contact=west?1-Smooth(0,.20f,(float)(flight.AirSeconds-age)):0;
            float tangent=slide?(float)(Math.Atan2(pose.VY,-pose.VX)*180/Math.PI):
                (float)(Math.Atan2(flight.Course.RampTop-flight.Course.RampJoint,ExcursionCourse.RampStart-ExcursionCourse.RampBend)*180/Math.PI);
            float roll=west?Lerp(airRoll,tangent,contact):airRoll;
            if(flight.TurnoutAirborne(age))
            {
                // The rail changes velocity on its lip, not cabinet orientation
                // in one rendered frame. In open air keep the departure roll,
                // follow the arc, then stand upright for the actual far lane.
                float u=Clamp((float)((age-flight.TurnoutLipAge)/(flight.Duration-flight.TurnoutLipAge)),0,1);
                float lipRoll=(float)(Math.Atan2(flight.Course.RampJoint-flight.Course.WestRoof,
                    ExcursionCourse.RampBend-flight.Course.RampEnd)*180/Math.PI);
                roll=Lerp(lipRoll,quiet?lipRoll:tangent,Smooth(0,.29f,u))*(1-Smooth(.42f,1,u));
            }
            else if(slide)roll*=Smooth(0,2.4f,(float)(pose.X-flight.Course.RampEnd));
            float yaw=17*(1-contact),radians=roll*(float)Math.PI/180,yr=yaw*(float)Math.PI/180;
            float offsetX=-Fall.BodyHalfHeight*Sin(radians)*Cos(yr),
                offsetY=Fall.BodyHalfHeight*Cos(radians),offsetZ=Fall.BodyHalfHeight*Sin(radians)*Sin(yr);
            float X=(float)pose.X+offsetX,Y=(float)pose.Y+offsetY,Z=offsetZ,lift=0;
            // Align in the final air fraction also: a rotated cabinet's
            // front corner must not graze the slope before physical contact.
            // Sample the projected base, including yaw, against the same
            // finite slope/roof planes. No change to physical coordinates.
            if(west||Math.Abs(pose.X-flight.Offset)<8)
            {
                for(int i=-4;i<=4;i++)for(int sideIndex=-1;sideIndex<=1;sideIndex++)
                {
                    float side=sideIndex*.923f;
                    float k=i*.25f,rotX=k*Cos(radians)+Fall.BodyHalfHeight*Sin(radians);
                    float xx=X+rotX*Cos(yr)+side*Sin(yr),zz=Z-rotX*Sin(yr)+side*Cos(yr),
                        yy=Y+k*Sin(radians)-Fall.BodyHalfHeight*Cos(radians);
                    if(west&&Math.Abs(zz)<=1.80f&&xx<=ExcursionCourse.RampStart&&xx>=flight.Course.RampEnd)
                        lift=Math.Max(lift,(float)flight.Course.RampY(xx)-yy);
                    if(Math.Abs(xx-flight.Offset)<=6&&Math.Abs(zz)<=2.9f)
                        lift=Math.Max(lift,(float)flight.EndY-yy);
                }
                Y+=Math.Max(0,lift)+.015f*Smooth(0,.18f,(float)(flight.Duration-age));
            }
            return new BodyArt(X,Y,Z,roll,yaw);
        }
        // Read-only camera geometry is shared verbatim by Unity and the
        // independent frame test. Full reveal has real perspective, while
        // the start/end use a long lens with a matched focal-plane scale.
        internal readonly struct Shot
        {
            internal readonly Vector3 Focus,Position,Forward,Up,Right;
            internal readonly float Size,Yaw,Pitch,Distance,Fov,Blend;
            internal readonly bool Perspective;
            internal Shot(Vector3 focus,float size,float pitch,float yaw,float dist,float fov,float blend,bool perspective)
            {
                Focus=focus;Size=size;Pitch=pitch;Yaw=yaw;Distance=dist;Fov=fov;Blend=blend;Perspective=perspective;
                double p=pitch*Math.PI/180,q=yaw*Math.PI/180;
                Right=V(Cos(q),0,-Sin(q));Up=V(Sin(p)*Sin(q),Cos(p),Sin(p)*Cos(q));
                Forward=V(Cos(p)*Sin(q),-Sin(p),Cos(p)*Cos(q));
                Position=V(focus.x-Forward.x*dist,focus.y-Forward.y*dist,focus.z-Forward.z*dist);
            }
            static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
            internal (float x,float y,float depth) Project(Vector3 point,float aspect)
            {
                Vector3 p=V(point.x-Focus.x,point.y-Focus.y,point.z-Focus.z);
                float z=Distance+Dot(Forward,p),half=Perspective?z*(float)Math.Tan(Fov*Math.PI/360):Size;
                return (Dot(Right,p)/(half*aspect),Dot(Up,p)/half,z);
            }
            internal float FitDistance(Vector3 point,float aspect,float margin)
            {
                Vector3 p=V(point.x-Focus.x,point.y-Focus.y,point.z-Focus.z);
                float tan=(float)Math.Tan(Fov*Math.PI/360);
                return Math.Max((Math.Abs(Dot(Right,p))+margin)/(tan*aspect),(Math.Abs(Dot(Up,p))+margin)/tan)-Dot(Forward,p);
            }
        }
        internal Shot Camera(Fall f,double rest,float aspect,bool quiet,Vector3 focus,float size,bool speedLens=true)
        {
            aspect=Math.Max(.45f,aspect);float blend=(float)Wide(f,rest,quiet);
            var flight=f.OutsideFlight;
            if(blend<=0||flight==null)return new Shot(focus,size,4,-9,34,40,0,false);
            double age=f.Time-flight.Start,horizon=ViewDuration(flight,age);
            float progress=Clamp((float)(age/horizon),0,1);
            float shift=f.ExcursionGap>0?(float)-flight.Offset:0;
            float drift=quiet?0:.075f*Smooth(.12f,.9f,progress);
            float dock=!quiet&&flight.Direction<0?Smooth((float)horizon-1.10f,(float)horizon,(float)age):0;
            // Ease the local stock focus to its future physical receiver
            // origin BEFORE rebase. Thus partial vista and stock look agree
            // exactly even if the transfer occurs between two sampled frames.
            if(f.InExcursion&&dock>0)focus=V(focus.x+(float)flight.Offset*dock,focus.y,focus.z);
            float cx=(float)flight.Offset*(.5f+drift+.24f*dock)+shift,
                cy=Lerp((float)flight.Course.DoorY,(float)flight.EndY,.48f+drift*.55f+.21f*dock);
            float yaw=quiet?-9:Lerp(-9,Lerp(-12+flight.Direction*(8-14*progress),22,dock),blend);
            // The downhill side has a real rising foreground ridge.
            // Raise the crane through the descent to keep the body visible,
            // rather than let the actual hill obscure the final segment.
            float pitch=quiet?30:Lerp(4,22+3*Sin(Math.PI*progress)+(flight.Direction<0?6*Smooth(.24f,.72f,progress)+9*dock:0),blend);
            float widest=Math.Max(Math.Abs(cx-shift),Math.Abs(cx-shift-(float)flight.Offset))+12.5f,
                highest=Math.Max(Math.Abs(cy-(float)flight.Course.DoorY),Math.Abs(cy-(float)flight.EndY))+13;
            float wideSize=Lerp(Math.Max(widest/aspect,highest),Math.Max(17,15/aspect),.40f*dock);
            Vector3 chosen=Vector3.Lerp(focus,V(cx,cy,1.5f),blend);
            float focalSize=Lerp(size,wideSize,blend);
            // The orthographic-to-perspective transition starts at a nearly
            // parallel lens, then opens continuously to a cinematographic 39°.
            // At landing the same relative projection survives origin rebase.
            bool perspective=!quiet&&blend>.025f;
            float speed=(float)ExcursionPilot.Speed(flight.At(f.Time-flight.Start));
            float rush=(speedLens?1:0)*Smooth(10,38,speed)*Smooth(0,.14f,progress)*(1-Smooth(.78f,1,progress));
            float fov=perspective?Lerp(4.0f,39+5*rush,Smooth(.025f,.83f,blend)):39;
            float dist=perspective?focalSize/(float)Math.Tan(fov*Math.PI/360):34;
            var shot=new Shot(chosen,focalSize,pitch,yaw,dist,fov,blend,perspective);
            if(!perspective)return shot;
            // Keep the REAL washer in frame throughout the camera motion,
            // even before the full panorama has opened or after impact.
            var body=V((float)(f.InExcursion?f.WorldX:f.X),(float)f.Bottom+1.05f,0);
            dist=Math.Max(dist,shot.FitDistance(body,aspect,2.4f)*1.03f);
            if(blend>.80f)
            {
                float protect=Smooth(.80f,1,blend);
                // The departure aperture, receiving roof and the entire
                // actual path all remain in frame during the signature vista.
                var A=V(shift,(float)flight.Course.DoorY+3,0);
                var B=V((float)flight.Offset+shift,(float)flight.EndY,0);
                float need=Math.Max(shot.FitDistance(A,aspect,6.6f),shot.FitDistance(B,aspect,6.6f));
                for(int i=1;i<12;i++)
                {
                    var p=flight.At(flight.Duration*i/12.0);
                    float fit=shot.FitDistance(V((float)p.X+shift,(float)p.Y+1.05f,0),aspect,2.2f);
                    if(flight.TurnoutSelected&&age<flight.TurnoutAt+.55)
                    {
                        var old=flight.StockAt(flight.StockDuration*i/12.0);
                        fit=Lerp(shot.FitDistance(V((float)old.X+shift,(float)old.Y+1.05f,0),aspect,2.2f),fit,RouteBlend(flight,age));
                    }
                    need=Math.Max(need,fit);
                }
                dist=Math.Max(dist,Lerp(dist,need*1.04f,protect));
            }
            return new Shot(chosen,focalSize,pitch,yaw,dist,fov,blend,true);
        }
        internal void Frame(Fall f,double rest,float aspect,bool quiet,ref Vector3 focus,ref float size)
        {var s=Camera(f,rest,aspect,quiet,focus,size);focus=s.Focus;size=s.Size;}
    }
}

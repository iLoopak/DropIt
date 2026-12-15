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
        public Part(Transform parent,string label)
        {
            frame=parent; t=Find(parent,label);
            p=parent.InverseTransformPoint(t.position);
            q=Quaternion.Inverse(parent.rotation)*t.rotation; scale=t.localScale;
        }
        public static Transform Find(Transform parent,string label)
        {
            foreach(var item in parent.GetComponentsInChildren<Transform>(true))
                if(item.name==label)return item;
            throw new InvalidOperationException(parent.name+" missing "+label);
        }
        public void Pose(Vector3 offset,Vector3 tilt)
        {
            t.SetPositionAndRotation(frame.TransformPoint(p+offset),frame.rotation*Quaternion.Euler(tilt)*q);
        }
        public void Pose(ImpactChoreography.Pose motion)
            => Pose(new Vector3(motion.X,motion.Y,motion.Z),new Vector3(motion.Pitch,motion.Yaw,motion.Roll));
        public void Show(bool on)
        {
            if(t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);
        }
    }

    internal sealed class Miniature
    {
        readonly Fall sim;
        readonly Transform machine;
        readonly Part sock, hatch;
        readonly Bay[] rooms=new Bay[3];
        readonly Table table;
        readonly PathRibbon trail;
        public BounceBoardView Board {get;}
        public bool HasExecutive {get;}
        public float TableX => table.X;
        public float SeamX => rooms[1].VisibleSeamX;
        readonly LineRenderer rail, clamp;
        readonly SoftFootprint contact;
        readonly Camera cam;
        Fall.Impact last;
        bool impacted;
        float age;
        uint attempt;
        public bool Shake=true;
        public bool Clean
        {
            get
            {
                if(!trail.Clear || impacted || !table.Clean || (Board!=null&&!Board.Clean))return false;
                foreach(var room in rooms)if(!room.Clean)return false;
                return true;
            }
        }
        public int Holes => (rooms[0].Broken?1:0)|(rooms[1].Broken?2:0)|(rooms[2].Broken?4:0);
        public Miniature(Fall fall, DropGame assets,bool boardFixture)
        {
            sim=fall;
            cam=assets.lens;
            cam.transform.rotation=Quaternion.Euler(4,-9,0);
            machine=Object.Instantiate(assets.washer).transform;
            sock=new Part(machine,"Sock");
            hatch=new Part(machine,"Washer_Door");
            HasExecutive=!boardFixture;
            if(HasExecutive&&(!assets.penthouse||!assets.boardDesk))
                throw new InvalidOperationException("Executive rooms are not bound. Run the standard Unity build once.");
            for(int i=0;i<rooms.Length;i++)rooms[i]=new Bay(assets,i,HasExecutive&&i==0);
            table=new Table(HasExecutive?assets.boardDesk:assets.desk);
            trail=new PathRibbon(sim,cam,assets.cream,assets.orange);
            rail=PathRibbon.Create("Overhead rail",assets.cream,.052f);
            clamp=PathRibbon.Create("Travelling clip",assets.orange,.135f);
            contact=new SoftFootprint();
            if(boardFixture)Board=new BounceBoardView(sim,assets);
            sim.Contact+=Hit;
        }
        public void BeginAttempt() { unchecked { attempt++; } }
        void Hit(Fall.Impact impact)
        {
            impacted=true;last=impact;
            if(impact.Floor<0)
            {
                var inTable=new Fall.Impact(-1,impact.X-sim.Layout.DeskX,impact.Time,impact.Speed,impact.Resistance);
                table.Fold(impact.Time,ImpactChoreography.Make(attempt,inTable));
            }
            else rooms[impact.Floor].Strike(impact,ImpactChoreography.Make(attempt,impact));
        }
        public void Reset()
        {
            impacted=false;
            age=0;
            table.Reset((float)sim.Layout.DeskX);
            Board?.Reset();
            foreach(var room in rooms)room.Reset(sim.Layout);
            trail.Reset();
            Draw(0);
        }
        public float PointerX(Vector2 pos)
        {
            var ray=cam.ScreenPointToRay(pos);
            return Mathf.Clamp(ray.GetPoint(-ray.origin.z/ray.direction.z).x,-Fall.AimLimit,Fall.AimLimit);
        }
        public void Draw(double rest)
        {
            double now=sim.Time+rest;
            float x=(float)sim.X,b=(float)sim.Bottom,v=(float)sim.Velocity;
            bool aiming=sim.State==Fall.Phase.Aiming;
            bool landed=sim.State==Fall.Phase.Stopped;
            age=impacted?(float)(now-last.Time):8f;
            float jolt=age<.34f?Mathf.Exp(-age*12f):0;
            float flex=landed?.058f*Bend(age):0;
            float bounce=landed?.16f*Mathf.Abs(Mathf.Sin(age*23))*Mathf.Exp(-age*9):0;
            float tilt=aiming?0:Mathf.Sin((float)now*3.1f)*v*1.25f;
            tilt+=jolt*9*Mathf.Sin(age*30);
            machine.SetPositionAndRotation(new Vector3(x,b+Fall.BodyHalfHeight+bounce-flex,0),
                Quaternion.Euler(1,17,tilt));
            sock.Pose(Vector3.zero,new Vector3(-v*5,0,Mathf.Sin((float)now*11)*v*3-29*jolt*Mathf.Sin(age*32)));
            hatch.Pose(Vector3.zero,new Vector3(0,jolt*8*Mathf.Sin(21*age),0));
            table.Update(now,b,sim.TouchesDesk);
            foreach(var room in rooms)room.Update(now);
            trail.Draw(rest);
            Board?.Draw(now);
            DrawRail(aiming,x);
            float support=(sim.TouchesDesk&&b>=Fall.Desk)?(float)Fall.Desk:
                b>=0?0:b>=-6?-6:-12;
            contact.Place(x,support+.012f-flex,b-support,landed);
            Track(b,landed,rest);
        }
        internal static float Bend(float t)
            => t<.032f?Mathf.Clamp01(t/.032f):Mathf.Exp(-20*(t-.032f));
        void Track(float y,bool stopped,double rest)
        {
            // Fixed pitch, hinge-free follow: first stop fits the entire previous
            // opening, and the final zoom never pushes the landing out of frame.
            float settle=stopped?Mathf.SmoothStep(0,1,(float)rest/.46f):0;
            float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01((6-y)/6));
            float d=6-y;
            float centre=y>=0?1.63f-d*d*(.035f+.00495f*d):y-.70f;
            centre+=settle*3.7f;
            float size=Mathf.Lerp(8.76f,7.44f,approach)-.79f*settle;
            float sh=Shake?Mathf.Sin(age*88)*Mathf.Exp(-age*18):0;
            if(stopped)sh*=.65f;
            cam.orthographicSize=Mathf.Clamp(Mathf.Max(size,7.4f/Mathf.Max(.85f,cam.aspect)),6.5f,9f);
            var focus=new Vector3(.055f*sh,centre+.096f*sh,0);
            cam.transform.position=focus-cam.transform.forward*34;
        }
        void DrawRail(bool aiming,float x)
        {
            rail.positionCount=clamp.positionCount=aiming?2:0;
            if(!aiming)return;
            rail.SetPosition(0,new Vector3(-3.1f,8.52f,.04f));
            rail.SetPosition(1,new Vector3(3.1f,8.52f,.04f));
            clamp.SetPosition(0,new Vector3(x,8.7f,.04f));
            clamp.SetPosition(1,new Vector3(x,8.04f,.04f));
        }
    }

    internal sealed class Bay
    {
        readonly int floor;
        readonly Transform anchor;
        readonly Tile[] tiles=new Tile[5];
        readonly Part chair, plant;
        readonly Vector3 chairHome, plantHome;
        Vector3 seated;
        TowerLayout plan;
        readonly SoftFootprint seatShadow=new SoftFootprint();
        float shove;
        int target=-1;
        double hitTime;
        ImpactChoreography.Pattern motion;
        public bool Broken {get; private set;}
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
        public Bay(DropGame art,int index,bool executive)
        {
            floor=index;
            anchor=new GameObject(executive?"Penthouse · executive":"Office bay "+(floor+1)).transform;
            anchor.position=Vector3.down*(float)Fall.Spacing*floor;
            var office=Object.Instantiate(executive?art.penthouse:art.office,anchor,false).transform;
            chair=new Part(office,"Office_Chair");
            plant=new Part(office,"Office_Plant");
            var cabinet=new Part(office,"Office_Cabinet");
            // The outside joints now get a real swept path. Keep lower props
            // against the back wall, behind the washer's depth silhouette.
            if(floor==1)
            {
                chairHome=new Vector3(3.0f,0,-.22f);
                plantHome=new Vector3(9.23f,0,1.82f);
                cabinet.Pose(new Vector3(-9.24f,0,.98f),Vector3.zero);
            }
            if(floor==2)
            {
                chairHome=new Vector3(.30f,0,-.45f);
                plantHome=new Vector3(0,0,1.82f);
                cabinet.Pose(new Vector3(0,0,.98f),Vector3.zero);
            }
            if(floor!=0)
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
            var plantShadow=new SoftFootprint();
            plantShadow.Contact(plant.t.position+plantHome,1.35f,1.35f);
            var fileShadow=new SoftFootprint();
            fileShadow.Contact(cabinet.t.position,1.88f,1.70f);
            for(int i=0;i<5;i++)
                tiles[i]=new Tile(Object.Instantiate(art.slab,anchor,false).transform);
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
        public void Strike(Fall.Impact hit,ImpactChoreography.Pattern pattern)
        {
            hitTime=hit.Time; motion=pattern;
            float x=(float)hit.X;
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
            if(plan.Procedural)
            {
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
        public void Update(double now)
        {
            if(target<0)return;
            float t=(float)(now-hitTime);
            tiles[target].React(t,Broken,motion);
            var seat=motion.Furnishing(shove,t);
            float origin=chair.p.x+seated.x;
            float slide=Mathf.Clamp(origin+seat.X,-4.75f,4.75f)-origin;
            chair.Pose(seated+Vector3.right*slide,new Vector3(0,-33*floor+seat.Yaw,0));
            seatShadow.Contact(chair.t.position,1.35f,1.35f);
            plant.Pose(plantHome,new Vector3(0,0,1.8f*motion.Leaves(t)));
        }
        sealed class Tile
        {
            readonly Transform frame;
            readonly Part intact, seam;
            readonly Part[] pieces=new Part[7];
            readonly Renderer[] skins=new Renderer[7];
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
                seam=new Part(root,"Slab_Seam");
                for(int i=0;i<pieces.Length;i++)
                {
                    pieces[i]=new Part(root,"Slab_Shard_"+i.ToString("00"));
                    skins[i]=pieces[i].t.GetComponent<Renderer>();
                }
            }
            public void Reset(float x,float width,bool mark)
            {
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
            public void React(float t,bool broke,ImpactChoreography.Pattern pattern)
            {
                var shift=frame.localPosition;
                shift.y=-.058f*Miniature.Bend(t);
                frame.localPosition=shift;
                if(!broke || t<ImpactChoreography.OpenAt)return;
                intact.Show(false); seam.Show(false);
                for(int i=0;i<pieces.Length;i++)
                {
                    var p=pieces[i];
                    var pose=pattern.Shard(i,p.p.x,t);
                    p.Show(pose.Scale>0);
                    if(pose.Scale<=0)continue;
                    p.t.localScale=p.scale*pose.Scale;
                    p.Pose(pose);
                    // Bound the *rotated mesh*, not only its pivot. The adjacent wall and
                    // lower storey are visual constraints, never physical participants.
                    Bounds b=skins[i].bounds;
                    float landing=frame.parent.position.y;
                    var guard=ImpactChoreography.ContainShard(b.min.x,b.max.x,b.min.y-landing,b.max.z,
                        b.max.y-landing,frame.position.x);
                    p.t.position+=new Vector3(guard.X,guard.Y,guard.Z);
                }
            }
        }
    }
}

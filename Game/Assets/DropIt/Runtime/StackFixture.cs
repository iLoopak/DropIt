using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    // One authored breakaway object between slabs, always at the same swept
    // height as its mesh. The visual movement never redirects the simulation.
    internal sealed class StackFixture
    {
        FloorModule module;
        int storey;
        readonly Table desk;
        readonly RootShelfView shelf;
        readonly Part top, basePart;
        readonly Transform frame;
        readonly Renderer topMesh,baseMesh;
        double hitTime=-1;
        float direction,strikeX;
        public bool Clean=>hitTime<0&&(desk==null||desk.Clean);
        public float X=>desk!=null?desk.X:frame.localPosition.x;
        public float SurfaceY=>(float)module.BedY(storey)+(float)Fall.Desk;
        public Transform Anchor=>desk!=null?desk.Anchor:frame;
        public StackFixture(DropGame art,Transform parent,int storey,FloorModule module,RootShelfView.Kit roots=null)
        {
            this.storey=storey;this.module=module;
            if(module.Fixture==FloorFixture.RootShelf)
            {
                frame=new GameObject("Kořenový val").transform;frame.SetParent(parent,false);
                shelf=new RootShelfView(frame,roots);return;
            }
            if(module.Fixture==FloorFixture.Desk||module.Fixture==FloorFixture.ExecutiveDesk)
            {
                desk=new Table(module.Fixture==FloorFixture.Desk?art.desk:art.boardDesk,parent);
                return;
            }
            var template=module.Fixture==FloorFixture.Bistro&&art.bistroFixture?art.bistroFixture:art.conferenceFixture;
            if(!template)throw new System.InvalidOperationException("Missing authored breakaway fixture.");
            frame=Object.Instantiate(template,parent,false).transform;
            top=new Part(frame,"Fixture_Top");
            basePart=new Part(frame,"Fixture_Base");
            topMesh=top.t.GetComponent<Renderer>();baseMesh=basePart.t.GetComponent<Renderer>();
        }
        public void Bind(int storey,FloorModule module)
        {
            if(module.Fixture!=this.module.Fixture)
                throw new System.InvalidOperationException("Pool fixture type mismatch.");
            this.storey=storey;this.module=module;
            Reset();
        }
        public void Reset()
        {
            hitTime=-1;
            if(desk!=null){desk.Reset((float)module.FixtureX);return;}
            frame.localPosition=Vector3.right*(float)module.FixtureX;
            if(shelf!=null){shelf.Reset(module.FixtureResistance==CampaignRootShelf.LowerCost);return;}
            top.Pose(Vector3.zero,Vector3.zero);
            basePart.Pose(Vector3.zero,Vector3.zero);
            top.Show(true);basePart.Show(true);
        }
        public void Strike(Fall.Impact hit,uint attempt)
        {
            if(!hit.Open)return;
            hitTime=hit.Time;strikeX=(float)hit.X;
            float relative=(float)(hit.X-module.FixtureX);
            direction=Mathf.Abs(relative)<.07f?((attempt&1)==0?-1:1):-Mathf.Sign(relative);
            if(desk!=null)
            {
                var inTable=new Fall.Impact(-1,relative,hit.Time,hit.Speed,hit.Resistance);
                desk.Fold(hit.Time,ImpactChoreography.Make(attempt,inTable));
            }
        }
        public void Draw(double now,float bottom,bool coming,RubbleCourse.Surfaces rubble)
        {
            if(desk!=null){desk.Update(now,bottom-(float)module.BedY(storey),coming,rubble,storey);return;}
            if(hitTime<0)return;
            float t=(float)(now-hitTime);
            if(shelf!=null){shelf.Draw(t,(float)module.FixtureX,strikeX,direction);return;}
            float open=Mathf.SmoothStep(0,1,t/.21f);
            float settle=Mathf.SmoothStep(0,1,t/.42f);
            // Move below the rim first, tip into the room, then rest. The
            // object stays behind as furniture rather than becoming debris spam.
            top.Pose(new Vector3(direction*.85f*open,-.86f*open,1.08f*settle),
                new Vector3(-35*open,18*direction*open,-71*direction*open));
            basePart.Pose(new Vector3(direction*.42f*open,-.33f*open,.89f*settle),
                new Vector3(-21*open,13*direction*open,23*direction*open));
            ClearFloor(top,topMesh);
            ClearFloor(basePart,baseMesh);
            RubbleView.Settle(top,topMesh,rubble,storey,now,t);
            RubbleView.Settle(basePart,baseMesh,rubble,storey,now,t);
        }
        void ClearFloor(Part piece,Renderer r)
        {
            if(!r)return;
            float lift=(float)module.BedY(storey)+.008f-r.bounds.min.y;
            if(lift>0)piece.t.position+=Vector3.up*lift;
        }
    }
}

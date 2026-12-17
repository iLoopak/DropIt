using System;
using UnityEngine;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        internal static Piece[][] ArchiveContact(GameObject cases,GameObject rack)
        {
            var kit=new CampaignArt();
            if(!kit.Index(cases,"GSB_CaseStack_")||!kit.Index(rack,"ARF_ReturnRack_")||kit.models.Count!=9)return null;
            var pieces=new Piece[2][];
            for(int k=0;k<2;k++)
            {
                var names=ArchiveSmashRoster.MeshName[k];
                pieces[k]=new Piece[names.Length];
                for(int j=0;j<names.Length;j++)
                {
                    if(!kit.models.TryGetValue(names[j],out var p)||
                       (p.Scale-Vector3.one).sqrMagnitude>1e-6f||p.Origin.sqrMagnitude>4||
                       j==0&&p.Origin.sqrMagnitude>1e-7f)
                        return null;
                    uint indices=0;
                    for(int s=0;s<p.Paint.Length;s++)
                    {
                        if(!p.Paint[s].name.StartsWith(ArchiveSmashRoster.PaintPrefix[k],StringComparison.Ordinal)||
                           p.Geometry.GetTopology(s)!=MeshTopology.Triangles)return null;
                        indices+=p.Geometry.GetIndexCount(s);
                    }
                    if(indices!=ArchiveSmashRoster.TriangleCount[k][j]*3)return null;
                    pieces[k][j]=p;
                }
            }
            return pieces;
        }

        internal static Piece[][] HomeContact(GameObject laundry,GameObject dishes)
        {
            var kit=new CampaignArt();
            if(!kit.Index(laundry,"BB_Apartment_")||!kit.Index(dishes,"BB_Bistro_")||kit.models.Count!=10)
                return null;
            var expected=new[]{new[]{3604,1170,1170,508,756},new[]{4240,1372,624,1236,1008}};
            var pieces=new Piece[2][];
            for(int k=0;k<2;k++)
            {
                string prefix=(k==0?CampaignResourceKeys.HomeLaundry:CampaignResourceKeys.HomeDishes)+"_";
                string paint=k==0?"Home":"Bistro";
                pieces[k]=new Piece[5];
                for(int j=0;j<5;j++)
                {
                    if(!kit.models.TryGetValue(prefix+(j==0?"Intact":"Piece0"+j),out var p)||
                        !(p.Scale.x>0&&p.Scale.y>0&&p.Scale.z>0)||p.Origin.sqrMagnitude>1e-7f)
                        return null;
                    uint indices=0;
                    for(int s=0;s<p.Paint.Length;s++)
                    {
                        if(!p.Paint[s].name.StartsWith(paint,StringComparison.Ordinal)||
                            p.Geometry.GetTopology(s)!=MeshTopology.Triangles)return null;
                        indices+=p.Geometry.GetIndexCount(s);
                    }
                    if(indices!=expected[k][j]*3)return null;
                    pieces[k][j]=p;
                }
            }
            return pieces;
        }

        // Source and pieces are independent FBX meshes, not a reskin or
        // procedural chips. The original intact object is never drawn twice.
        internal static Piece[][] DeepContact(GameObject prefab)
        {
            var kit=new CampaignArt();
            if(!kit.Index(prefab,"DS_")||kit.models.Count!=9)return null;
            var names=new[]{
                new[]{"Intact","Shard_Foot","Shard_BottomArc","Shard_EastArc","Shard_CrownArc"},
                new[]{"Intact","Shard_Matrix","Shard_UpperJaw","Shard_LowerJaw"}};
            var expected=new[]{new[]{1004,136,236,276,356},new[]{456,68,224,164}};
            var pieces=new Piece[2][];
            for(int i=0;i<2;i++)
            {
                pieces[i]=new Piece[names[i].Length];
                string prefix=i==0?"DS_HollowStone_":"DS_FossilJaw_";
                for(int j=0;j<names[i].Length;j++)
                {
                    if(!kit.models.TryGetValue(prefix+names[i][j],out var p)||
                       !(p.Scale.x>0&&p.Scale.y>0&&p.Scale.z>0)||p.Origin.sqrMagnitude>4||
                       j==0&&p.Origin.sqrMagnitude>1e-7f)return null;
                    uint indices=0;
                    for(int s=0;s<p.Paint.Length;s++)
                    {
                        if(!p.Paint[s].name.StartsWith("DS",StringComparison.Ordinal)||
                            p.Geometry.GetTopology(s)!=MeshTopology.Triangles)return null;
                        indices+=p.Geometry.GetIndexCount(s);
                    }
                    if(indices!=expected[i][j]*3)return null;
                    pieces[i][j]=p;
                }
            }
            return pieces;
        }
    }

    internal sealed partial class CampaignRoomFrame
    {
        // Reuse surplus slots in this existing seven-bay pool. Current
        // reviewed shell: two rear objects + both fully broken = nine of 12.
        int smashFirst,renderedHits;
        internal void BindSmash(CampaignArt.Piece[][] kits,CampaignSmash.Pair plan,bool archive=false)
        {
            smashFirst=ActiveParts;
            // Archive contacts have disjoint X envelopes and the stock
            // campaign never varies X in a fall. One break + one intact.
            int reserve=archive?Math.Max(kits[0].Length,kits[1].Length):kits[0].Length+kits[1].Length-2;
            if(smashFirst+reserve>geometry.Length)
                throw new InvalidOperationException("Insufficient reserved campaign fragment slots.");
            renderedHits=0;
            for(int k=0;k<2;k++)SetPiece(ActiveParts++,kits[k][0],(float)plan.X(k),archive?ArchiveSmashRoster.MountZ:0);
        }
        internal bool TryBindApartmentSmash(CampaignArt.Piece[][] kits,CampaignSmash.HomeRoom room)
        {
            if(room.Compact)
                foreach(var piece in kits[0])
                    if((piece.Rotation*Vector3.up-Vector3.up).sqrMagnitude>1e-6f)return false;
            BindSmash(kits,room.Layout);
            if(room.Compact)
                SetPiece(smashFirst,kits[0][0],(float)room.Layout.X(0),height:(float)room.Height(0));
            return true;
        }
        void SetPiece(int slot,CampaignArt.Piece source,float x,float z=0,float height=1)
        {
            geometry[slot].sharedMesh=source.Geometry;
            paint[slot].sharedMaterials=source.Paint;
            var t=geometry[slot].transform;
            t.localPosition=source.Origin+new Vector3(x,0,z);
            t.localRotation=source.Rotation;
            t.localScale=height==1?source.Scale:Vector3.Scale(source.Scale,new Vector3(1,height,1));
            t.gameObject.SetActive(true);
        }
        internal void DrawSmash(CampaignArt.Piece[][] kits,CampaignSmash sweep,double now,RubbleCourse.Surfaces rubble)=>
            DrawSmash(kits,sweep.Layout,sweep.Side(0),sweep.Side(1),now,rubble,sweep.Home,false);
        internal void DrawArchiveSmash(CampaignArt.Piece[][] kits,CampaignSmash.Pair plan,ArchiveSmashRoster.Contact hit,
            double now,RubbleCourse.Surfaces rubble)=>
            DrawSmash(kits,plan,hit.Slot==0?hit.Strike:default,hit.Slot==1?hit.Strike:default,now,rubble,false,true);
        internal void DrawApartmentSmash(CampaignArt.Piece[][] kits,CampaignSmash.HomeRoom room,
            CampaignSmash.Strike first,CampaignSmash.Strike second,double now,RubbleCourse.Surfaces rubble)=>
            DrawSmash(kits,room.Layout,first,second,now,rubble,true,false,true,room.Compact);
        void DrawSmash(CampaignArt.Piece[][] kits,CampaignSmash.Pair plan,CampaignSmash.Strike first,CampaignSmash.Strike second,
            double now,RubbleCourse.Surfaces rubble,bool home,bool archive,bool residential=false,bool compact=false)
        {
            int slot=smashFirst,hits=(first.Broken?1:0)+(second.Broken?1:0);
            bool rebind=renderedHits!=hits;
            float depth=archive?ArchiveSmashRoster.MountZ:0;
            for(int k=0;k<kits.Length;k++)
            {
                var hit=k==0?first:second;var kit=kits[k];
                float x=(float)plan.X(k);
                float height=compact&&k==0?(float)CampaignSmash.CompactHamperHeight:1f;
                if(!hit.Broken)
                {
                    if(rebind)SetPiece(slot,kit[0],x,depth,height);
                    slot++;
                    continue;
                }
                for(int j=1;j<kit.Length;j++,slot++)
                {
                    if(rebind)SetPiece(slot,kit[j],x,depth,height);
                    float u=Mathf.Clamp01((float)(now-hit.Time)/(.42f+.044f*j));
                    float outward=1-(1-u)*(1-u),arc=u*(1-u)*4;
                    var source=kit[j];
                    var t=geometry[slot].transform;
                    var origin=source.Origin+new Vector3(x,0,depth);
                    // The kitchen pieces share the solid's ground pivot, so
                    // rotate them around their own original mounted centres.
                    var centre=home?Vector3.Scale(source.Geometry.bounds.center,t.localScale):Vector3.zero;
                    var pivot=origin+source.Rotation*centre;
                    var hand=Mathf.Abs(pivot.x-(float)hit.X)<.14f?(j%2==0?1f:-1f):Mathf.Sign(pivot.x-(float)hit.X);
                    if(compact)hand=x<plan.X(1-k)?-1:1;
                    t.localPosition=origin;
                    t.localRotation=(archive||residential
                        ?Quaternion.Euler((j%2==0?10:-10)*outward,hand*8*outward,-hand*(56+24*j)*outward)
                        :Quaternion.Euler((j%2==0?19:-13)*outward,hand*19*outward,-hand*(32+24*j)*outward))*source.Rotation;
                    if(home)t.localPosition=pivot-t.localRotation*centre;
                    var b=paint[slot].bounds;
                    // The same physical opening as slab rubble. Never rest
                    // inside the gap, beneath solid floor or in the rear set.
                    int rank=plan.Rank;
                    if(!rubble.HasGap(rank,now,out var gap))gap=(float)hit.X;
                    float target=RubbleCourse.SafePad(gap,hand,b.extents.x,.15f*(j-1));
                    if(home)target=Mathf.Clamp(target,-5.50f+b.extents.x,5.50f-b.extents.x);
                    if((archive||residential)&&!ArchiveSmashRoster.Landing(gap,x,plan.X(1-k),
                        b.extents.x,hand,.15*(j-1),out target,residential?CampaignSmash.ResidentialPadEdge:5.50))
                        throw new InvalidOperationException("Fragment escaped reviewed room landing envelopes.");
                    float deck=RubbleCourse.FloorY(rank)+RubbleCourse.Clearance;
                    float dz=Mathf.Clamp(j%2==0?-.48f:.40f,RubbleCourse.Front+b.extents.z,1.22f-b.extents.z);
                    float lift=Mathf.Max(0,deck-b.min.y)+arc*(.26f+j*.14f)-u*u*Mathf.Max(0,b.min.y-deck);
                    t.position+=new Vector3((target-b.center.x)*outward,lift,(dz-b.center.z)*outward);
                }
            }
            ActiveParts=slot;renderedHits=hits;
        }
        internal bool VerifySmash(CampaignArt.Piece[][] kits,CampaignSmash sweep,out int count)=>
            VerifySmash(kits,sweep.Side(0).Broken,sweep.Side(1).Broken,sweep.Home,out count);
        internal bool VerifyApartmentSmash(CampaignArt.Piece[][] kits,CampaignSmash sweep,int rank,out int count)=>
            VerifySmash(kits,sweep.ResidentialHit(rank,0).Broken,sweep.ResidentialHit(rank,1).Broken,true,out count);
        internal bool VerifyArchiveSmash(CampaignArt.Piece[][] kits,ArchiveSmashRoster.Contact hit,out int count)=>
            VerifySmash(kits,hit.Slot==0&&hit.Strike.Broken,hit.Slot==1&&hit.Strike.Broken,true,out count);
        bool VerifySmash(CampaignArt.Piece[][] kits,bool brokenA,bool brokenB,bool foreground,out int count)
        {
            count=0;
            for(int k=0;k<kits.Length;k++)
            {
                bool broken=k==0?brokenA:brokenB;
                int end=broken?kits[k].Length:1;
                for(int j=broken?1:0;j<end;j++)
                {
                    int slot=smashFirst+count++;
                    if(!TrySample(slot,out var mesh,out var min,out var max)||mesh!=kits[k][j].Geometry||
                        !(min.x>=-5.8f&&max.x<=5.8f&&min.y>=-.002f&&max.y<5.35f&&min.z>=-1.35f&&max.z<1.24f)||
                        foreground&&!(min.x>=-5.55f&&max.x<=5.55f&&max.y<3.8f&&max.z<1.221f))
                        return false;
                }
            }
            return ActiveParts==smashFirst+count;
        }
    }
}

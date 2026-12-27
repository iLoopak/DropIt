using System;
using UnityEngine;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        internal sealed class PlantKit
        {
            internal readonly Piece Left,Right;
            internal readonly Piece[][] Kits;
            internal readonly Bounds[] Frames;
            internal PlantKit(Piece left,Piece right,Piece[] filter,Piece[] cases,Bounds[] frames)
            {Left=left;Right=right;Kits=new[]{filter,cases};Frames=frames;}
        }

        // All-or-nothing. The corrected FBX rig must still have the original
        // mounting planes and sweep envelopes, not just the same mesh names.
        internal static PlantKit PlantContact(GameObject cases,GameObject pair)
        {
            var kit=new CampaignArt();
            if(!kit.Index(cases,"GSB_CaseStack_")||!kit.Index(pair,"PSC_")||kit.models.Count!=11)return null;
            var frames=new Bounds[4];
            bool Fits(string name,int tris,string prefix,Vector3 min,Vector3 max,out Piece p,int part=-1)
            {
                if(!kit.models.TryGetValue(name,out p)||(p.Scale-Vector3.one).sqrMagnitude>1e-6f)return false;
                uint indices=0;
                for(int s=0;s<p.Paint.Length;s++)
                {
                    if(!p.Paint[s].name.StartsWith(prefix,StringComparison.Ordinal)||
                       p.Geometry.GetTopology(s)!=MeshTopology.Triangles)return false;
                    indices+=p.Geometry.GetIndexCount(s);
                }
                if(indices!=tris*3)return false;
                var b=p.Geometry.bounds;
                var pose=Matrix4x4.TRS(p.Origin,p.Rotation,p.Scale);
                var box=new Bounds(pose.MultiplyPoint3x4(b.center),Vector3.zero);
                for(int n=0;n<8;n++)
                    box.Encapsulate(pose.MultiplyPoint3x4(new Vector3((n&1)==0?b.min.x:b.max.x,
                        (n&2)==0?b.min.y:b.max.y,(n&4)==0?b.min.z:b.max.z)));
                if(part>=0)frames[part]=box;
                return (box.min-min).sqrMagnitude<.000004f&&(box.max-max).sqrMagnitude<.000004f;
            }
            if(!Fits("PSC_Boom_Left",692,"PSC",new(-5.24f,0,.325f),new(-2.05f,3.25f,1.216f),out var left)||
               !Fits("PSC_Boom_Right",692,"PSC",new(2.05f,0,.325f),new(5.24f,3.25f,1.216f),out var right)||
               !Fits("PSC_Filter_Intact",3120,"PSC",new(-.45f,2.3165f,-.453413f),new(.45f,3.35f,1.195f),out var filter)||
               !Fits("PSC_Filter_Shard_Head",1780,"PSC",new(-.45f,2.892f,-.453413f),new(.45f,3.35f,1.195f),out var head,0)||
               !Fits("PSC_Filter_Shard_Cup",1340,"PSC",new(-.392f,2.3165f,-.392f),new(.392f,2.892f,.392f),out var cup,1)||
               !Fits("GSB_CaseStack_Intact",2588,"GSB",new(-.544f,0,-.38f),new(.544f,1.15f,.3655f),out var stack)||
               !Fits("GSB_CaseStack_Shard_Lower",720,"GSB",new(-.526f,0,-.38f),new(.526f,.491f,.354f),out var lower,2)||
               !Fits("PSC_Case_Shard_Upper",1868,"GSB",new(-.544f,.492f,-.3785f),new(.544f,1.15f,.3655f),out var upper,3))
                return null;
            return new PlantKit(left,right,new[]{filter,head,cup},new[]{stack,lower,upper},frames);
        }
    }

    internal sealed partial class CampaignRoomFrame
    {
        internal bool TryBindPlant(CampaignArt.PlantKit kit,PlantSmashRoster.Room room)
        {
            // Reserve before *any* slot change. On a modified or occupied
            // bay we leave the original room alone and disarm this rank.
            if(kit==null||room.Rank<0||ActiveParts!=PlantSmashRoster.StockBaySize||ActiveParts+5>geometry.Length)
                return false;
            SetPiece(ActiveParts++,room.Side<0?kit.Left:kit.Right,0);
            BindSmash(kit.Kits,room.Layout);
            return true;
        }

        internal void DrawPlant(CampaignArt.PlantKit kit,PlantSmashRoster.Room room,PlantSmashRoster.Contacts hit,double now)
        {
            int slot=smashFirst;
            bool rebind=renderedHits!=hit.Count;
            for(int k=0;k<2;k++)
            {
                var strike=k==0?hit.Filter:hit.Case;
                float x=(float)room.Layout.X(k);
                if(!strike.Broken)
                {
                    if(rebind)SetPiece(slot,kit.Kits[k][0],x);
                    slot++;
                    continue;
                }
                for(int j=1;j<=2;j++,slot++)
                {
                    var src=kit.Kits[k][j];
                    if(rebind)SetPiece(slot,src,x);
                    var t=geometry[slot].transform;
                    var centre=Vector3.Scale(src.Geometry.bounds.center,src.Scale);
                    int part=2*k+j-1;
                    var box=kit.Frames[part];
                    var p=new PlantSmashRoster.Flight(room.Side,part,now-strike.Time,x+box.center.x,
                        box.center.y,box.center.z,box.extents.x,box.extents.y);
                    t.localRotation=Quaternion.Euler(0,0,p.Roll)*src.Rotation;
                    t.localPosition=new Vector3(p.X,p.Y,p.Z)-t.localRotation*centre;
                }
            }
            ActiveParts=slot;renderedHits=hit.Count;
        }

        internal bool VerifyPlant(CampaignArt.PlantKit kit,PlantSmashRoster.Room room,PlantSmashRoster.Contacts hit,out int count)
        {
            count=0;
            return smashFirst==PlantSmashRoster.StockBaySize+1&&TrySample(smashFirst-1,out var support,out _,out _)&&
                support==(room.Side<0?kit.Left:kit.Right).Geometry&&
                VerifySmash(kit.Kits,hit.Filter.Broken,hit.Case.Broken,true,out count);
        }
    }
}

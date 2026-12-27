using System;
using UnityEngine;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        internal sealed class HotelKit
        {
            internal readonly Piece[][] Pieces;
            internal readonly Bounds[] Fragments;
            internal HotelKit(Piece[][] pieces,Bounds[] fragments){Pieces=pieces;Fragments=fragments;}
        }

        // Two original solids and their four actual fragments. Refuse a
        // partial or incorrectly imported kit before mounting either prop.
        internal static HotelKit HotelContact(GameObject prefab)
        {
            var kit=new CampaignArt();
            if(!kit.Index(prefab,"HSP_")||kit.models.Count!=6||
               prefab.GetComponentsInChildren<MeshRenderer>(true).Length!=6)return null;
            var pieces=new[]{new Piece[3],new Piece[3]};
            var frames=new Bounds[4];
            bool Take(int group,int slot,string name,int tris,Vector3 min,Vector3 max)
            {
                if(!kit.models.TryGetValue("HSP_"+name,out var part)||part.Origin.sqrMagnitude>1e-7f||
                   (part.Scale-Vector3.one).sqrMagnitude>1e-6f)return false;
                uint indices=0;
                for(int s=0;s<part.Paint.Length;s++)
                {
                    if(!part.Paint[s].name.StartsWith("Hotel",StringComparison.Ordinal)||
                       part.Geometry.GetTopology(s)!=MeshTopology.Triangles)return false;
                    indices+=part.Geometry.GetIndexCount(s);
                }
                if(indices!=tris*3)return false;
                var b=part.Geometry.bounds;
                var box=new Bounds(part.Rotation*b.center,Vector3.zero);
                for(int n=0;n<8;n++)
                    box.Encapsulate(part.Rotation*new Vector3((n&1)==0?b.min.x:b.max.x,
                        (n&2)==0?b.min.y:b.max.y,(n&4)==0?b.min.z:b.max.z));
                if((box.min-min).sqrMagnitude>1e-6f||(box.max-max).sqrMagnitude>1e-6f)return false;
                pieces[group][slot]=part;
                if(slot>0)frames[2*group+slot-1]=box;
                return true;
            }
            if(!Take(0,0,"RobeRack_Intact",3712,new(-.50f,0,-.33f),new(.50f,2.56f,.325f))||
               !Take(0,1,"RobeRack_Shard_Frame",1600,new(-.50f,0,-.33f),new(.50f,2.56f,.325f))||
               !Take(0,2,"RobeRack_Shard_Robe",2112,new(-.398f,.506f,-.224f),new(.398f,2.488f,.169642f))||
               !Take(1,0,"Caddy_Intact",2272,new(-.50f,0,-.3215f),new(.50f,.86f,.32f))||
               !Take(1,1,"Caddy_Shard_Tub",892,new(-.50f,0,-.3215f),new(.50f,.86f,.32f))||
               !Take(1,2,"Caddy_Shard_Linen",1380,new(-.3715f,.088f,-.218f),new(.335f,.7695f,.211f)))
                return null;
            return new HotelKit(pieces,frames);
        }
    }

    internal sealed partial class CampaignRoomFrame
    {
        internal bool TryBindHotel(CampaignArt.HotelKit kit,HotelSmashRoster.Room room)
        {
            // At most the approved optional rear hotel niche is already
            // present. Never hide it, the bed, or another original socket.
            if(kit==null||room.Rank<0||ActiveParts>1||ActiveParts+HotelSmashRoster.MaximumParts>geometry.Length)
                return false;
            if(ActiveParts==0)Bind(Array.Empty<CampaignArt.Mounted>());
            BindSmash(kit.Pieces,room.Layout);
            return true;
        }

        internal void DrawHotel(CampaignArt.HotelKit kit,HotelSmashRoster.Room room,
            HotelSmashRoster.Contacts hit,double now,RubbleCourse.Surfaces rubble)
        {
            int slot=smashFirst;
            bool rebind=renderedHits!=hit.Count;
            for(int k=0;k<2;k++)
            {
                var strike=k==0?hit.Rack:hit.Caddy;
                float x=(float)room.Layout.X(k);
                if(!strike.Broken)
                {
                    if(rebind)SetPiece(slot,kit.Pieces[k][0],x);
                    slot++;
                    continue;
                }
                int side=x<room.Rail?-1:1;
                // The stock slab uses the same fixed X. A stopped shot
                // still chooses a safe side rather than covering the washer.
                if(!rubble.HasGap(room.Rank,now,out var gap))gap=(float)strike.X;
                for(int j=1;j<=2;j++,slot++)
                {
                    var src=kit.Pieces[k][j];
                    if(rebind)SetPiece(slot,src,x);
                    var t=geometry[slot].transform;
                    var centre=Vector3.Scale(src.Geometry.bounds.center,src.Scale);
                    int part=2*k+j-1;
                    var box=kit.Fragments[part];
                    var p=new HotelSmashRoster.Flight(side,part,room.Rail,x,gap,now-strike.Time,
                        x+box.center.x,box.center.y,box.center.z,box.extents.x,box.extents.y);
                    t.localRotation=Quaternion.AngleAxis(p.Angle,Vector3.forward)*src.Rotation;
                    t.localPosition=new Vector3(p.X,p.Y,p.Z)-t.localRotation*centre;
                }
            }
            ActiveParts=slot;renderedHits=hit.Count;
        }

        internal bool VerifyHotel(CampaignArt.HotelKit kit,HotelSmashRoster.Contacts hit,CampaignArt.Mounted[] rear,out int count)
        {
            count=0;
            return (rear?.Length??0)==smashFirst&&(smashFirst==0||
                TrySample(0,out var mesh,out _,out _)&&mesh==rear[0].Source.Geometry)&&
                VerifySmash(kit.Pieces,hit.Rack.Broken,hit.Caddy.Broken,true,out count);
        }
    }
}

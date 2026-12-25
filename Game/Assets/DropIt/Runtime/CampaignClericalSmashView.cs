using System;
using UnityEngine;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        internal static Piece[][] ClericalContact(GameObject prefab)
        {
            var a=new CampaignArt();
            if(!a.Index(prefab,"CCP_")||a.models.Count!=6)return null;
            var kit=new Piece[2][];
            for(int i=0;i<kit.Length;i++)
            {
                kit[i]=new Piece[3];
                for(int j=0;j<3;j++)
                {
                    int n=i*3+j;
                    if(!a.models.TryGetValue(ClericalSmashRoster.KitNames[i][j],out var p)||
                        (p.Scale-Vector3.one).sqrMagnitude>1e-6f||
                        j==0&&p.Origin.sqrMagnitude>1e-8f)return null;
                    uint triangles=0;
                    for(int s=0;s<p.Paint.Length;s++)
                    {
                        if(!p.Paint[s].name.StartsWith("CCP",StringComparison.Ordinal)||
                            p.Geometry.GetTopology(s)!=MeshTopology.Triangles)return null;
                        triangles+=p.Geometry.GetIndexCount(s)/3;
                    }
                    if(triangles!=ClericalSmashRoster.Triangles[n])return null;
                    var m=Matrix4x4.TRS(p.Origin,p.Rotation,p.Scale);
                    var b=p.Geometry.bounds;
                    var min=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);var max=-min;
                    for(int c=0;c<8;c++)
                    {
                        var v=m.MultiplyPoint3x4(new Vector3((c&1)==0?b.min.x:b.max.x,
                            (c&2)==0?b.min.y:b.max.y,(c&4)==0?b.min.z:b.max.z));
                        min=Vector3.Min(min,v);max=Vector3.Max(max,v);
                    }
                    for(int xyz=0;xyz<3;xyz++)
                        if(Math.Abs(min[xyz]-ClericalSmashRoster.AssetBounds[n,xyz])>.0015||
                            Math.Abs(max[xyz]-ClericalSmashRoster.AssetBounds[n,xyz+3])>.0015)return null;
                    kit[i][j]=p;
                }
            }
            return kit;
        }
    }

    internal sealed partial class CampaignRoomFrame
    {
        const float ClericalZ=.03f;
        internal bool TryBindClerical(CampaignArt.Piece[][] kits,ClericalSmashRoster.Room row)
        {
            if(kits==null||row.Rank<0||ActiveParts!=row.StockParts||
                ActiveParts+ClericalSmashRoster.MaximumLiveParts>geometry.Length)return false;
            smashFirst=ActiveParts;renderedHits=0;
            for(int i=0;i<2;i++)SetPiece(ActiveParts++,kits[i][0],(float)row.Layout.X(i),ClericalZ);
            return true;
        }

        internal void DrawClerical(CampaignArt.Piece[][] kits,ClericalSmashRoster.Room row,
            ClericalSmashRoster.Contact hit,double now,RubbleCourse.Surfaces rubble)
        {
            int slot=smashFirst;
            bool apply=renderedHits==0;
            if(!rubble.HasGap(row.Rank,now,out var gap))gap=(float)hit.Strike.X;
            for(int i=0;i<2;i++)
            {
                float anchor=(float)row.Layout.X(i);
                if(i!=hit.Prop)
                {
                    if(apply)SetPiece(slot,kits[i][0],anchor,ClericalZ);
                    slot++;
                    continue;
                }
                for(int part=0;part<2;part++,slot++)
                {
                    var src=kits[i][1+part];
                    if(apply)SetPiece(slot,src,anchor,ClericalZ);
                    int n=i*3+part+1;
                    var b=ClericalSmashRoster.AssetBounds;
                    float x=anchor+(float)((b[n,0]+b[n,3])*.5),y=(float)((b[n,1]+b[n,4])*.5);
                    float z=ClericalZ+(float)((b[n,2]+b[n,5])*.5);
                    float halfX=(float)((b[n,3]-b[n,0])*.5),halfY=(float)((b[n,4]-b[n,1])*.5);
                    var f=new ClericalSmashRoster.Flight(i,part,anchor,row.Layout.X(1-i),gap,now-hit.Strike.Time,x,y,z,halfX,halfY);
                    var t=geometry[slot].transform;
                    Quaternion r=Quaternion.AngleAxis(f.Roll,Vector3.forward)*src.Rotation;
                    t.localPosition=new Vector3(f.X,f.Y,f.Z)-r*Vector3.Scale(src.Scale,src.Geometry.bounds.center);
                    t.localRotation=r;
                }
            }
            ActiveParts=slot;renderedHits=1;
        }

        internal bool VerifyClerical(CampaignArt.Piece[][] kits,ClericalSmashRoster.Contact hit,out int count)
        {
            count=0;
            return smashFirst==0&&VerifySmash(kits,hit.Strike.Broken&&hit.Prop==0,hit.Strike.Broken&&hit.Prop==1,true,out count);
        }
    }
}

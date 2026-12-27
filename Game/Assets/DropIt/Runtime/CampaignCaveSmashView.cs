using System;
using UnityEngine;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        internal bool IsCaveShelf(Mounted[] stock,bool fossil=false)=>stock.Length==CaveSmashRoster.StockParts&&
            stock[0].Source.Geometry==VisualMesh(fossil?"DY_Fossil":"DY_Cave")&&
            (stock[1].Source.Geometry==VisualMesh(fossil?"DY_FossilRib":"DY_CrystalClump")||
             stock[1].Source.Geometry==VisualMesh(fossil?"DV_FossilSkull":"DV_GeodeFins"));

        internal static Piece[][] CaveContact(GameObject prefab,bool fossil=false)
        {
            var a=new CampaignArt();
            string stem=fossil?"FSP":"CVP";
            if(!a.Index(prefab,stem+"_")||a.models.Count!=6)return null;
            var expectedNames=fossil?FossilPairProfile.KitNames:CaveSmashRoster.KitNames;
            var expectedTri=fossil?FossilPairProfile.Triangles:CaveSmashRoster.Triangles;
            var expectedBox=CaveSmashRoster.KitBounds(fossil);
            var kit=new Piece[2][];
            for(int i=0;i<kit.Length;i++)
            {
                kit[i]=new Piece[3];
                for(int j=0;j<3;j++)
                {
                    int n=i*3+j;
                    if(!a.models.TryGetValue(expectedNames[i][j],out var p)||
                        (p.Scale-Vector3.one).sqrMagnitude>1e-6f||
                        j==0&&p.Origin.sqrMagnitude>1e-8f)return null;
                    uint triangles=0;
                    for(int s=0;s<p.Paint.Length;s++)
                    {
                        if(!p.Paint[s].name.StartsWith(stem,StringComparison.Ordinal)||
                            p.Geometry.GetTopology(s)!=MeshTopology.Triangles)return null;
                        triangles+=p.Geometry.GetIndexCount(s)/3;
                    }
                    if(triangles!=expectedTri[n])return null;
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
                        if(Math.Abs(min[xyz]-expectedBox[n,xyz])>.0015||
                            Math.Abs(max[xyz]-expectedBox[n,xyz+3])>.0015)return null;
                    kit[i][j]=p;
                }
            }
            return kit;
        }
    }

    internal sealed partial class CampaignRoomFrame
    {
        const float CaveZ=(float)CaveSmashRoster.Z;
        internal bool TryBindCave(CampaignArt.Piece[][] kits,CaveSmashRoster.Room row,CampaignArt.Mounted[] stock)
        {
            if(kits==null||row.Rank<0||!CaveStock(stock)||ActiveParts!=CaveSmashRoster.StockParts||
                CaveSmashRoster.MaximumParts>geometry.Length)return false;
            smashFirst=ActiveParts;renderedHits=0;
            for(int i=0;i<2;i++)SetPiece(ActiveParts++,kits[i][0],(float)row.Layout.X(i),CaveZ);
            return true;
        }

        internal void DrawCave(CampaignArt.Piece[][] kits,CaveSmashRoster.Room row,
            CaveSmashRoster.Contact hit,double now,RubbleCourse.Surfaces rubble)
        {
            int slot=smashFirst;
            bool apply=renderedHits==0;
            if(!rubble.HasGap(row.Rank,now,out var gap))gap=(float)hit.Strike.X;
            for(int i=0;i<2;i++)
            {
                float anchor=(float)row.Layout.X(i);
                if(i!=hit.Prop)
                {
                    if(apply)SetPiece(slot,kits[i][0],anchor,CaveZ);
                    slot++;
                    continue;
                }
                for(int part=0;part<2;part++,slot++)
                {
                    var src=kits[i][1+part];
                    if(apply)SetPiece(slot,src,anchor,CaveZ);
                    int n=i*3+part+1;
                    var b=CaveSmashRoster.KitBounds(row.Fossil);
                    float x=anchor+(float)((b[n,0]+b[n,3])*.5),y=(float)((b[n,1]+b[n,4])*.5);
                    float z=CaveZ+(float)((b[n,2]+b[n,5])*.5);
                    float halfX=(float)((b[n,3]-b[n,0])*.5),halfY=(float)((b[n,4]-b[n,1])*.5);
                    var f=new CaveSmashRoster.Flight(i,part,anchor,row.Layout.X(1-i),gap,now-hit.Strike.Time,x,y,z,halfX,halfY,row.Fossil);
                    var t=geometry[slot].transform;
                    Quaternion r=Quaternion.AngleAxis(f.Roll,Vector3.forward)*src.Rotation;
                    t.localPosition=new Vector3(f.X,f.Y,f.Z)-r*Vector3.Scale(src.Scale,src.Geometry.bounds.center);
                    t.localRotation=r;
                }
            }
            ActiveParts=slot;renderedHits=1;
        }

        internal bool CaveStock(CampaignArt.Mounted[] stock)
        {
            if(stock.Length!=CaveSmashRoster.StockParts)return false;
            for(int i=0;i<stock.Length;i++)
                if(!TrySample(i,out var mesh,out _,out _)||mesh!=stock[i].Source.Geometry||
                    (geometry[i].transform.localPosition-stock[i].Source.Origin-stock[i].Position).sqrMagnitude>1e-8f||
                    geometry[i].transform.localScale!=stock[i].Scale||
                    Quaternion.Angle(geometry[i].transform.localRotation,stock[i].Rotation)>.01f)return false;
            return true;
        }

        internal bool VerifyCave(CampaignArt.Piece[][] kits,CaveSmashRoster.Contact hit,CampaignArt.Mounted[] stock,out int count)
        {
            count=0;
            return smashFirst==CaveSmashRoster.StockParts&&CaveStock(stock)&&VerifySmash(kits,hit.Strike.Broken&&hit.Prop==0,hit.Strike.Broken&&hit.Prop==1,true,out count);
        }
    }
}

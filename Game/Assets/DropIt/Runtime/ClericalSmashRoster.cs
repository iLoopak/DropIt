using System;

namespace DropIt
{
    // Cosmetic foreground only. Nothing here authors an impact or changes a
    // floor, hit pause, trajectory, payout, record, seed, unlock or contact.
    internal sealed partial class ClericalSmashRoster
    {
        internal const string Flag="-campaignClericalRoster";
        internal const double AimMargin=.145, VisualHalfWidth=1.33;
        internal const double BayEdge=4.02, BackEdge=1.07;
        internal const int MaximumLiveParts=3; // either two intact, or two shards plus the unhit intact.
        internal const int BayBudget=12;
        static readonly int[] Centres={2,1,3};
        static readonly double[] ForeclipSpans={2.14,2.43};

        internal readonly struct Room
        {
            public readonly CampaignSmash.Pair Layout;
            public readonly double ShredderAim,ScaleAim,ClearAim;
            public readonly string Template;
            public readonly int StockParts;
            public readonly bool Mirror;
            public int Rank=>Layout.Rank;
            public ulong Id(uint seed,int prop)=>((ulong)seed<<32)|(uint)((Rank<<4)|(9+prop));
            public Room(int rank,double shredder,double scale,double aimA,double aimB,double clear,string template,int stock,bool mirror)
            {
                Layout=new CampaignSmash.Pair(rank,shredder,scale);
                ShredderAim=aimA;ScaleAim=aimB;ClearAim=clear;Template=template;StockParts=stock;Mirror=mirror;
            }
        }
        internal readonly struct Contact
        {
            public readonly ulong Id;
            public readonly CampaignSmash.Strike Strike;
            public readonly int Prop;
            public Contact(ulong id,int prop,CampaignSmash.Strike strike){Id=id;Prop=prop;Strike=strike;}
        }

        // Full standard-height campaign only. Neither lesson, Core, Developer
        // nor the prototype journals may activate this art by implication.
        internal static Room[] Build(TowerStack tower)
        {
            var map=tower?.Campaign;
            if(map?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice||map.Count!=CampaignFull.FloorCount||
                tower.Fork.Enabled||TowerStack.Lanes!=5)
                return Array.Empty<Room>();
            var result=new Room[map.Ground];
            var stop=new int[TowerStack.Lanes];
            for(int i=0;i<stop.Length;i++)
            {
                double x=TowerStack.LaneX(i);
                stop[i]=Math.Min(tower.PredictStopFloor(x),Math.Min(tower.PredictStopFloor(x-AimMargin),
                    tower.PredictStopFloor(x+AimMargin)));
            }
            for(int rank=1;rank<map.Ground-1;rank++)
            {
                var floor=tower[rank];
                if(floor.Material!=FloorMaterial.Plaster||floor.Supported||floor.Fixture!=FloorFixture.None||
                   floor.Role!=FloorRole.Service||floor.Section!=FloorSection.Business||map.Preview(rank,tower)||
                   CampaignDecor.Choose(tower,rank,true).Active)continue;
                // The two stock Wave07 clerical layouts have a checked
                // foreground in both intact and live chair/plant poses.
                // No Meeting/Workbench or alternate Media boards here.
                if(floor.Shell!=RoomShell.CopyRoom&&floor.Shell!=RoomShell.Dispatch)continue;
                string template=floor.Shell==RoomShell.CopyRoom?"copy":"dispatch";

                bool SafeMiss(double aim,double anchor,int prop)
                {
                    double low=anchor+IntactX[prop,0]-VisualHalfWidth;
                    double high=anchor+IntactX[prop,1]+VisualHalfWidth;
                    return aim+AimMargin+.015<low||aim-AimMargin-.015>high;
                }
                bool WholeHit(double aim,double anchor,int prop)
                {
                    // Ignore brief touches at an outermost protrusion. At
                    // least 10 cm of real projected solid across the entire
                    // ±14.5 cm aiming window, no interpolation of dead lanes.
                    double low=anchor+IntactX[prop,0]-CampaignCoreShape.WasherHalfWidth;
                    double high=anchor+IntactX[prop,1]+CampaignCoreShape.WasherHalfWidth;
                    return aim-AimMargin-.10>low&&aim+AimMargin+.10<high;
                }
                double FindAim(double anchor,double opposite,int prop)
                {
                    double best=double.NaN,distance=double.PositiveInfinity;
                    for(int l=0;l<stop.Length;l++)
                    {
                        double x=TowerStack.LaneX(l),d=Math.Abs(x-anchor);
                        if(stop[l]>rank&&d<distance&&WholeHit(x,anchor,prop)&&SafeMiss(x,opposite,1-prop))
                        {best=x;distance=d;}
                    }
                    return best;
                }

                foreach(int centre in Centres)
                {
                    if(stop[centre]<=rank)continue;
                    double clear=TowerStack.LaneX(centre);
                    int preferred=((tower.Seed^unchecked((uint)rank*0x85ebca77u))&1)==0?1:-1;
                    for(int flip=0;flip<2&&result[rank].Rank<0;flip++)
                    {
                        int sign=flip==0?preferred:-preferred;
                        foreach(double spanA in ForeclipSpans)
                        {
                            double a=clear-sign*spanA;
                            if(!InPocket(a,0)||!SafeMiss(clear,a,0))continue;
                            foreach(double spanB in ForeclipSpans)
                            {
                                double b=clear+sign*spanB;
                                if(!InPocket(b,1)||!SafeMiss(clear,b,1))continue;
                                double hitA=FindAim(a,b,0),hitB=FindAim(b,a,1);
                                if(double.IsNaN(hitA)||double.IsNaN(hitB)||hitA==hitB)continue;
                                result[rank]=new Room(rank,a,b,hitA,hitB,clear,template,0,sign<0);
                                break;
                            }
                            if(result[rank].Rank>=0)break;
                        }
                    }
                    if(result[rank].Rank>=0)break;
                }
            }
            return result;
        }

        static bool InPocket(double x,int prop)=>x+IntactX[prop,0]>-BayEdge+.095&&
            x+IntactX[prop,1]<BayEdge-.095;
        internal static double StockGuard(double other,int prop,bool towardRight)
            =>other+IntactX[1-prop,towardRight?1:0]+(towardRight?.062:-.062);

        internal static double ArtContactHeight(int prop,double relativeX)=>Shapes[prop].Top(relativeX);

        internal readonly struct Flight
        {
            public readonly float X,Y,Z,Roll;
            internal Flight(int prop,int part,double anchor,double other,double gap,double elapsed,
                float originX,float originY,float originZ,float halfX,float halfY)
            {
                double hand=anchor<other?-1:1;
                double u=Math.Max(0,Math.Min(1,elapsed/(part==0?.50:.65)));
                double outward=u*(2-u),spin=u*u*(3-2*u);
                double restRoll=hand*(prop==0?(part==0?-90:90):(part==0?90:-90));
                static double Width(double x,double y,double angle)
                {
                    double a=angle*Math.PI/180;
                    return Math.Abs(Math.Cos(a))*x+Math.Abs(Math.Sin(a))*y;
                }
                Roll=(float)(restRoll*spin);
                double extent=Width(halfX,halfY,Roll);
                double restHalf=Width(halfX,halfY,restRoll);
                double fence=StockGuard(other,prop,hand>0);
                double legalLow=Math.Max(-BayEdge+restHalf,hand>0?fence+restHalf:double.NegativeInfinity);
                double legalHigh=Math.Min(BayEdge-restHalf,hand<0?fence-restHalf:double.PositiveInfinity);
                double left=Math.Min(legalHigh,gap-1.25-restHalf-.012),right=Math.Max(legalLow,gap+1.25+restHalf+.012);
                bool L=left>=legalLow,R=right<=legalHigh;
                if(!L&&!R)throw new InvalidOperationException("Clerical fragment has no guarded landing pad.");
                double inset=part==0?.22:.055;
                double rest=hand<0&&L||!R?Math.Max(legalLow,left-inset):Math.Min(legalHigh,right+inset);
                double lo=Math.Max(-BayEdge+extent,hand>0?fence+extent:double.NegativeInfinity);
                double hi=Math.Min(BayEdge-extent,hand<0?fence-extent:double.PositiveInfinity);
                X=(float)Math.Max(lo,Math.Min(hi,originX+(rest-originX)*outward));
                double deck=Width(halfY,halfX,Roll)+.014;
                double settle=Width(halfY,halfX,restRoll)+.014;
                Y=(float)(Math.Max(deck,originY+(settle-originY)*u*u)+(part==0?.26:.42)*4*u*(1-u));
                // Separated even when X positions coincide / rest on the same
                // half floor. Preserve rear meshes and the other intact prop.
                Z=(float)(originZ+((part==0?-.80:.66)-originZ)*outward);
            }
        }

        readonly Fall body;
        TowerStack loaded;
        Room[] rooms=Array.Empty<Room>();
        Contact[] hits=Array.Empty<Contact>();
        bool dev,fixedX;
        int heightRank=-1;
        readonly double[] heights=new double[2];
        double priorT,priorX,priorY;

        internal ClericalSmashRoster(Fall simulation){body=simulation;body.Position+=Sweep;Begin();}
        internal void Begin()
        {
            if(!ReferenceEquals(loaded,body.Stack)||dev!=body.DeveloperMass)
            {
                loaded=body.Stack;dev=body.DeveloperMass;
                rooms=dev?Array.Empty<Room>():Build(loaded);
                hits=new Contact[rooms.Length];
            }
            else Array.Clear(hits,0,hits.Length);
            fixedX=true;heightRank=-1;priorT=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        internal Room At(int rank)=>(uint)rank<rooms.Length?rooms[rank]:default;
        internal Contact HitAt(int rank)=>(uint)rank<hits.Length?hits[rank]:default;
        internal void Disable(int rank)
        {
            if((uint)rank>=rooms.Length)return;
            rooms[rank]=default;hits[rank]=default;
        }

        void Sweep(double time,double bottom)
        {
            fixedX&=body.X==priorX;
            int rank=body.OpenedCount,index=rank;
            // Deliberately exclude lateral/developer states. With stock X
            // the two plan apertures are disjoint, so only one pile is live.
            if(fixedX&&!body.DeveloperMass&&ReferenceEquals(body.Stack,loaded)&&(uint)index<rooms.Length&&
                rooms[index].Rank==rank&&!hits[index].Strike.Broken)
            {
                var layout=rooms[index];double surface=Fall.SlabY(rank);
                if(heightRank!=rank)
                {
                    // Evaluate the clipped FBX silhouette once for this X
                    // and rank. The observation itself uses the actual
                    // fixed-step downward segment, including the slab endpoint.
                    heightRank=rank;
                    for(int i=0;i<heights.Length;i++)
                        heights[i]=Shapes[i].Top(body.X-layout.Layout.X(i));
                }
                double y0=priorY-surface,y1=bottom-surface;
                for(int prop=0;prop<heights.Length;prop++)
                {
                    double h=heights[prop];
                    if(h<=0||y0<h||y1>h||y0==y1)continue;
                    double u=(y0-h)/(y0-y1);
                    hits[index]=new Contact(layout.Id(loaded.Seed,prop),prop,new CampaignSmash.Strike(
                        priorT+u*(time-priorT),body.X,h));
                    break;
                }
            }
            priorT=time;priorX=body.X;priorY=bottom;
        }
    }
}

using System;

namespace DropIt
{
    // Cosmetic foreground only. Nothing here authors an impact or changes a
    // floor, hit pause, trajectory, payout, record, seed, unlock or contact.
    internal sealed partial class GarageSmashRoster
    {
        internal const string Flag="-campaignGarageRoster";
        internal const double AimMargin=.145, VisualHalfWidth=1.33;
        internal const double BayEdge=5.50;
        internal const int MaximumLiveParts=3; // either two intact, or two shards plus the unhit intact.
        internal const int BayBudget=12;
        static readonly int[] Centres={2,1,3};
        static readonly double[] Offsets={2.14,2.13};

        internal readonly struct Room
        {
            public readonly CampaignSmash.Pair Layout;
            public readonly double JackAim,WheelAim,ClearAim;
            public readonly string Template;
            public readonly int StockParts;
            public readonly bool Mirror;
            public int Rank=>Layout.Rank;
            public ulong Id(uint seed,int prop)=>((ulong)seed<<32)|(uint)((Rank<<4)|(7+prop));
            public Room(int rank,double jack,double wheel,double aimA,double aimB,double clear,string template,int stock,bool mirror)
            {
                Layout=new CampaignSmash.Pair(rank,jack,wheel);
                JackAim=aimA;WheelAim=aimB;ClearAim=clear;Template=template;StockParts=stock;Mirror=mirror;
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
            var garage=map.At(CampaignPhase.Garage);
            int count=garage.Last-garage.First+1;
            var result=new Room[count];
            var stop=new int[TowerStack.Lanes];
            for(int i=0;i<stop.Length;i++)
            {
                double x=TowerStack.LaneX(i);
                stop[i]=Math.Min(tower.PredictStopFloor(x),Math.Min(tower.PredictStopFloor(x-AimMargin),
                    tower.PredictStopFloor(x+AimMargin)));
            }
            for(int i=1;i<count-1;i++)
            {
                int rank=garage.First+i;var floor=tower[rank];
                if(floor.Material!=FloorMaterial.Plaster||floor.Supported||floor.Fixture!=FloorFixture.None||
                   map.Preview(rank,tower))continue;
                var card=BelowDeckCatalog.Compose(tower.Seed,false,i,count);
                if(!Approved(card))continue;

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
                    for(int flip=0;flip<2;flip++)
                    {
                        int sign=card.Mirror?-1:1;
                        if(flip!=0)sign=-sign;
                        double jack=clear-sign*Offsets[0],wheel=clear+sign*Offsets[1];
                        if(!SafeMiss(clear,jack,0)||!SafeMiss(clear,wheel,1))continue;
                        double hitJack=FindAim(jack,wheel,0),hitWheel=FindAim(wheel,jack,1);
                        if(double.IsNaN(hitJack)||double.IsNaN(hitWheel)||hitJack==hitWheel)continue;
                        result[i]=new Room(rank,jack,wheel,hitJack,hitWheel,clear,card.Name,card.Mounts.Length,card.Mirror);
                        break;
                    }
                    if(result[i].Rank>=0)break;
                }
            }
            return result;
        }

        static bool Approved(BelowDeckCatalog.Card card)
        {
            int stock=card.Name switch{"arrival"=>8,"maintenance"=>8,"overflow"=>9,"service_run"=>7,_=>0};
            if(stock==0||card.Mounts.Length!=stock||stock+MaximumLiveParts>BayBudget)return false;
            foreach(var p in card.Mounts)
                if(p.Role=="fixtureCandidate"||p.Role=="rareAmbient"||p.Role=="trueSeamCue")return false;
            return true;
        }

        // A 2 m wide washer interval cannot clip BOTH sides of these
        // <=1.08 m solids. Exact upper silhouette = highest vertex in the
        // half-plane plus intersections of its boundary with actual mesh
        // edges. Generated prefix records and rising edges only, no box
        // approximations for a raised lever, hub or trolley.
        internal sealed class Envelope
        {
            readonly double min,max,peak;
            readonly double[][] west,east;
            internal Envelope(double low,double high,double peak,double[][] west,double[][] east)
            {min=low;max=high;this.peak=peak;this.west=west;this.east=east;}
            internal double Top(double x)
            {
                double left=x-CampaignCoreShape.WasherHalfWidth,right=x+CampaignCoreShape.WasherHalfWidth;
                if(right<=min||left>=max)return 0;
                if(left<=min&&right>=max)return peak;
                var side=left<=min?west:east;double u=left<=min?right:-left;
                var records=side[0];var rising=side[1];
                double top=0;
                for(int i=0;i<records.Length&&records[i]<=u;i+=2)top=records[i+1];
                for(int i=0;i<rising.Length;i+=4)
                {
                    double a=rising[i],b=rising[i+2];
                    if(u<a||u>b||rising[i+3]<=top)continue;
                    double y=rising[i+1]+(u-a)*(rising[i+3]-rising[i+1])/(b-a);
                    if(y>top)top=y;
                }
                return top;
            }
        }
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
                double restRoll=hand*(prop==0?(part==0?-17:82):(part==0?25:90));
                static double Width(double x,double y,double angle)
                {
                    double a=angle*Math.PI/180;
                    return Math.Abs(Math.Cos(a))*x+Math.Abs(Math.Sin(a))*y;
                }
                Roll=(float)(restRoll*spin);
                double extent=Width(halfX,halfY,Roll);
                double restHalf=Width(halfX,halfY,restRoll);
                double inset=part==0?.48:.12;
                if(!ArchiveSmashRoster.Landing(gap,anchor,other,restHalf,hand,inset,out var rest,BayEdge))
                    throw new InvalidOperationException("Garage fragment has no guarded landing pad.");
                double lo=-BayEdge+extent,hi=BayEdge-extent,fence=(anchor+other)*.5;
                if(hand<0)hi=Math.Min(hi,fence-extent-.08);
                else lo=Math.Max(lo,fence+extent+.08);
                X=(float)Math.Max(lo,Math.Min(hi,originX+(rest-originX)*outward));
                double deck=Width(halfY,halfX,Roll)+.014;
                double settle=Width(halfY,halfX,restRoll)+.014;
                Y=(float)(Math.Max(deck,originY+(settle-originY)*u*u)+(part==0?.26:.42)*4*u*(1-u));
                // Separated even when X positions coincide / rest on the same
                // half floor. Preserve rear meshes and the other intact prop.
                Z=(float)(originZ+((part==0?-.79:.64)-originZ)*outward);
            }
        }

        readonly Fall body;
        TowerStack loaded;
        Room[] rooms=Array.Empty<Room>();
        Contact[] hits=Array.Empty<Contact>();
        int start;
        bool dev,fixedX;
        int heightRank=-1;
        readonly double[] heights=new double[2];
        double priorT,priorX,priorY;

        internal GarageSmashRoster(Fall simulation){body=simulation;body.Position+=Sweep;Begin();}
        internal void Begin()
        {
            if(!ReferenceEquals(loaded,body.Stack)||dev!=body.DeveloperMass)
            {
                loaded=body.Stack;dev=body.DeveloperMass;
                rooms=dev?Array.Empty<Room>():Build(loaded);
                hits=new Contact[rooms.Length];
                start=rooms.Length==0?0:loaded.Campaign.At(CampaignPhase.Garage).First;
            }
            else Array.Clear(hits,0,hits.Length);
            fixedX=true;heightRank=-1;priorT=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        internal Room At(int rank)=>(uint)(rank-start)<rooms.Length?rooms[rank-start]:default;
        internal Contact HitAt(int rank)=>(uint)(rank-start)<hits.Length?hits[rank-start]:default;
        internal void Disable(int rank)
        {
            if((uint)(rank-start)>=rooms.Length)return;
            rooms[rank-start]=default;hits[rank-start]=default;
        }

        void Sweep(double time,double bottom)
        {
            fixedX&=body.X==priorX;
            int rank=body.OpenedCount,index=rank-start;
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

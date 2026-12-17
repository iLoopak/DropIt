using System;

namespace DropIt
{
    // One foreground housekeeping setup in the existing guest-room shell.
    // These are read-only swept observations, not the scored Bistro fixture.
    internal sealed class HotelSmashRoster
    {
        internal const string Flag="-campaignHotelRoster";
        internal const double Socket=.80,HalfWidth=.50,RackTop=2.56,CaddyTop=.86,AimMargin=.145;
        internal const double BayEdge=5.54,HalfGap=1.25,PadMargin=.035,SplitMargin=.06;
        internal const int MaximumParts=4;
        // Exact stock body clipped to the actual shallow prop depth. At a
        // witness crest the previous slab's 0.34 s jolt has already expired.
        internal const double VisualHalfWidth=1.33;
        static readonly CampaignSmash.Outline[] Shapes=
        {
            new(-HalfWidth,HalfWidth,0,new[]{RackTop,RackTop}),
            new(-HalfWidth,HalfWidth,0,new[]{CaddyTop,CaddyTop})
        };

        internal readonly struct Room
        {
            public readonly CampaignSmash.Pair Layout;
            public readonly double Rail,Bypass,SoloRack,SoloCaddy;
            public int Rank=>Layout.Rank;
            public Room(int rank,double rail,int rackSide,double bypass,double soloRack,double soloCaddy)
            {
                Layout=new CampaignSmash.Pair(rank,rail+rackSide*Socket,rail-rackSide*Socket);
                Rail=rail;Bypass=bypass;SoloRack=soloRack;SoloCaddy=soloCaddy;
            }
        }
        internal struct Contacts
        {
            public CampaignSmash.Strike Rack,Caddy;
            public int Mask=>(Rack.Broken?1:0)+(Caddy.Broken?2:0);
            public int Count=>(Mask&1)+(Mask>>1);
        }

        static int RobustMask(double aim,double rail,int rackSide)
        {
            double reach=HalfWidth+CampaignCoreShape.WasherHalfWidth;
            int mask=0;
            for(int i=0;i<2;i++)
            {
                double d=Math.Abs(aim-rail-(i==0?rackSide:-rackSide)*Socket);
                if(d+AimMargin+.015<reach)mask|=1<<i;
                else if(d-AimMargin-.015<=HalfWidth+VisualHalfWidth)return -1;
            }
            return mask;
        }

        internal static Room[] Build(TowerStack tower)
        {
            var campaign=tower?.Campaign;
            if(campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice||campaign.Ground>150)
                return Array.Empty<Room>();
            var result=new Room[campaign.Ground];
            var stop=new int[TowerStack.Lanes];
            for(int i=0;i<stop.Length;i++)
            {
                double x=TowerStack.LaneX(i);
                stop[i]=Math.Min(tower.PredictStopFloor(x),Math.Min(tower.PredictStopFloor(x-AimMargin),
                    tower.PredictStopFloor(x+AimMargin)));
            }
            for(int rank=3;rank<campaign.Ground-1;rank++)
            {
                var floor=tower[rank];
                if(floor.Shell!=RoomShell.HotelRoom||floor.Role!=FloorRole.Guest||floor.Style>1||
                   floor.Material!=FloorMaterial.Plaster||floor.Supported||floor.Fixture!=FloorFixture.None||
                   campaign.Preview(rank,tower))continue;
                int hand=((tower.Seed^unchecked((uint)rank*0x9e3779b9u))&2)==0?1:-1;
                // Aim is not used to mount props. Keep the tall frame nearer
                // the middle of the cutaway on the two asymmetric layouts.
                for(int p=0;p<2;p++)
                {
                    int direction=p==0?hand:-hand;
                    int mid=2+direction;
                    if(stop[mid]<=rank)continue;
                    double rail=TowerStack.LaneX(mid);
                    int rackSide=-direction;
                    if(RobustMask(rail,rail,rackSide)!=3)continue;
                    double miss=double.NaN,a=double.NaN,b=double.NaN;
                    for(int i=0;i<stop.Length;i++)
                    {
                        if(stop[i]<=rank||i==mid)continue;
                        double x=TowerStack.LaneX(i);
                        switch(RobustMask(x,rail,rackSide))
                        {
                            case 0:miss=x;break;
                            case 1:a=x;break;
                            case 2:b=x;break;
                        }
                    }
                    // Every enabled room has separate whole-aperture routes
                    // for none, one, and two contacts. Others remain stock.
                    if(double.IsNaN(miss)||double.IsNaN(a)&&double.IsNaN(b))continue;
                    result[rank]=new Room(rank,rail,rackSide,miss,a,b);
                    break;
                }
            }
            return result;
        }

        // Presentation constants; the source checker proves the complete
        // travel of each actual fragment at both mirror angles and all legal
        // contact X. Fragments stay off the existing rear furniture.
        internal static double Roll(int part)=>part switch{0=>22,1=>-40,2=>20,_=>-38};
        internal static double Depth(int part)=>part%2==0?-.56:.57;
        internal static double Landing(int side,int part,double rail,double anchor,double gap,double half)
        {
            double outer=BayEdge-half;
            double split=side*rail+half+SplitMargin;
            double opening=side*gap+HalfGap+half+PadMargin;
            double toss=side*anchor+.52+.15*(part%2);
            return side*Math.Min(outer,Math.Max(toss,Math.Max(split,opening)));
        }
        internal readonly struct Flight
        {
            public readonly float X,Y,Z,Angle;
            internal Flight(int side,int part,double rail,double anchor,double gap,double elapsed,
                float startX,float startY,float startZ,float halfX,float halfY)
            {
                double u=Math.Max(0,Math.Min(1,elapsed/(part%2==0?.50:.59)));
                double outward=u*(2-u),spin=u*u*(3-2*u);
                Angle=(float)(side*Roll(part)*spin);
                double extent(double a,double b,double angle)
                {
                    double rad=angle*Math.PI/180;
                    return Math.Abs(Math.Cos(rad))*a+Math.Abs(Math.Sin(rad))*b;
                }
                double restX=Landing(side,part,rail,anchor,gap,extent(halfX,halfY,Roll(part)));
                double restY=extent(halfY,halfX,Roll(part))+.018;
                double bottom=extent(halfY,halfX,Angle)+.004;
                X=(float)(startX+(restX-startX)*outward);
                Y=(float)Math.Max(bottom,startY+(restY-startY)*u*u+(part%2==0?.36:.62)*u*(1-u));
                Z=(float)(startZ+(Depth(part)-startZ)*outward);
            }
        }

        readonly Fall body;
        TowerStack loaded;
        Room[] rooms=Array.Empty<Room>();
        Contacts[] contacts=Array.Empty<Contacts>();
        double priorT,priorX,priorY;
        bool fixedX,dev;

        internal HotelSmashRoster(Fall simulation){body=simulation;body.Position+=Sweep;Begin();}
        internal void Begin()
        {
            if(!ReferenceEquals(loaded,body.Stack)||dev!=body.DeveloperMass)
            {
                loaded=body.Stack;dev=body.DeveloperMass;
                rooms=dev?Array.Empty<Room>():Build(loaded);
                contacts=new Contacts[rooms.Length];
            }
            else Array.Clear(contacts,0,contacts.Length);
            fixedX=true;priorT=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        internal Room At(int rank)=>(uint)rank<rooms.Length?rooms[rank]:default;
        internal Contacts HitAt(int rank)=>(uint)rank<contacts.Length?contacts[rank]:default;
        internal void Disable(int rank)
        {
            if((uint)rank>=rooms.Length)return;
            rooms[rank]=default;
            contacts[rank]=default;
        }
        void Sweep(double time,double bottom)
        {
            fixedX&=body.X==priorX;
            int rank=body.OpenedCount;
            if(fixedX&&(uint)rank<rooms.Length&&rooms[rank].Rank==rank)
            {
                double bed=Fall.SlabY(rank);
                var room=rooms[rank];
                Probe(0,ref contacts[rank].Rack);
                Probe(1,ref contacts[rank].Caddy);
                void Probe(int side,ref CampaignSmash.Strike hit)
                {
                    if(hit.Broken)return;
                    double x=room.Layout.X(side);
                    if(!Shapes[side].Cross(priorX-x,priorY-bed,body.X-x,bottom-bed,out var u))return;
                    hit=new CampaignSmash.Strike(priorT+u*(time-priorT),body.X,priorY-bed+u*(bottom-priorY));
                }
            }
            priorT=time;priorX=body.X;priorY=bottom;
        }
    }
}

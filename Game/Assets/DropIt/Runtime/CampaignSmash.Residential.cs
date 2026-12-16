using System;
using System.Collections.Generic;

namespace DropIt
{
    internal sealed partial class CampaignSmash
    {
        internal const double ResidentialSpan=2.15,ResidentialPadEdge=5.54,ResidentialAimMargin=.145;
        internal const string ResidentialFlag="-campaignResidentialRoster";
        internal const double CompactSocket=.73,CompactHamperHeight=.72;
        internal readonly struct HomeRoom
        {
            public readonly Pair Layout;
            public readonly double HamperX,DishesX,BypassX;
            public readonly bool RearDressing,Compact;
            public readonly double DoubleX;
            public int Rank=>Layout.Rank;
            public ulong Id(uint seed,int side)=>((ulong)seed<<32)|(uint)((Rank<<4)|(3+side));
            public HomeRoom(Pair pair,double hamper,double dishes,double bypass,bool rear,bool compact=false,double doubleX=0)
            {Layout=pair;HamperX=hamper;DishesX=dishes;BypassX=bypass;RearDressing=rear;Compact=compact;DoubleX=doubleX;}
            public double Height(int side)=>Compact&&side==0?CompactHamperHeight:1;
        }

        // Catalogue entry: all three audited Apartment layouts, including
        // their independently bounded rear dressing. Do not select by a
        // previous successful room or an exact seed.
        internal static HomeRoom[] PlanApartments(TowerStack tower,bool compact=false)
        {
            var campaign=tower?.Campaign;
            if(campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice||campaign.Ground>150)
                return Array.Empty<HomeRoom>();
            return PlanApartments(tower,ChooseHome(tower),compact);
        }
        static HomeRoom[] PlanApartments(TowerStack tower,Pair first,bool compact)
        {
            var campaign=tower?.Campaign;
            if(campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice||campaign.Ground>150)
                return Array.Empty<HomeRoom>();
            const double tolerance=ResidentialAimMargin;
            var rows=new List<HomeRoom>();
            var reached=new int[TowerStack.Lanes];
            for(int i=0;i<reached.Length;i++)
            {
                double x=TowerStack.LaneX(i);
                reached[i]=Math.Min(tower.PredictStopFloor(x),Math.Min(tower.PredictStopFloor(x-tolerance),
                    tower.PredictStopFloor(x+tolerance)));
            }
            for(int rank=1;rank<campaign.Ground;rank++)
            {
                if(rank==first.Rank||campaign.Preview(rank,tower))continue;
                var floor=tower[rank];
                if(floor.Shell!=RoomShell.Apartment||floor.Style>=ApartmentSockets.LayoutCount||
                   floor.Material!=FloorMaterial.Plaster||floor.Supported||floor.Fixture!=FloorFixture.None)continue;
                bool rear=CampaignDecor.Choose(tower,rank,true).Active;

                double Approach(double anchor,double horizontalReach)
                {
                    double best=double.NaN,distance=double.PositiveInfinity;
                    for(int i=0;i<reached.Length;i++)
                    {
                        double x=TowerStack.LaneX(i),d=Math.Abs(x-anchor);
                        if(reached[i]>rank&&d+tolerance+.10<horizontalReach&&d<distance)
                        {best=x;distance=d;}
                    }
                    return best;
                }

                bool placed=false;
                int hand=((tower.Seed^(uint)rank^floor.Style)&1)!=0?-1:1;
                // True separated rails, including a real bypass. Try the
                // centre route first; otherwise select a viable middle rail.
                // This chooses art only; it draws no generator randomness.
                for(int pattern=0;pattern<3&&!placed;pattern++)
                {
                    int mid=pattern==0?2:pattern==1?1:3;
                    if(reached[mid]<=rank)continue;
                    double bypass=TowerStack.LaneX(mid);
                    for(int flip=0;flip<2;flip++)
                    {
                        int direction=flip==0?hand:-hand;
                        double a=bypass-direction*ResidentialSpan,b=bypass+direction*ResidentialSpan;
                        double ax=Approach(a,1.53867),bx=Approach(b,1.54);
                        if(double.IsNaN(ax)||double.IsNaN(bx))continue;
                        rows.Add(new HomeRoom(new Pair(rank,a,b),ax,bx,bypass,rear));
                        placed=true;break;
                    }
                }
                // The quiet layout has a squat laundry basket and a taller
                // drying rack on the same broad lane. Keep early witnesses
                // and all other layouts intact; fill failed side-only rows
                // too when a genuinely distinct bypass exists.
                if(!compact||floor.Style!=2||placed&&rank<24)continue;
                for(int n=0,s=hand;n<2;n++,s=-s)
                {
                    if(reached[2+s]<=rank||reached[2-2*s]<=rank)continue;
                    double both=TowerStack.LaneX(2+s),miss=TowerStack.LaneX(2-2*s);
                    double a=both-s*CompactSocket,b=both+s*CompactSocket;
                    double onlyA=reached[2]>rank?0:double.NaN;
                    double onlyB=reached[2+2*s]>rank?TowerStack.LaneX(2+2*s):double.NaN;
                    var row=new HomeRoom(new Pair(rank,a,b),onlyA,onlyB,miss,rear,true,both);
                    if(placed)rows[rows.Count-1]=row;else rows.Add(row);
                    break;
                }
            }
            return rows.ToArray();
        }

        // One small lookup per upper band; only actual mounted apartments
        // retain state. The original seed-9 sample and Deep are untouched.
        HomeRoom[] homes=Array.Empty<HomeRoom>();
        byte[] homeSlot=Array.Empty<byte>();
        Strike[] homeStrikes=Array.Empty<Strike>();
        internal HomeRoom ResidentialAt(int rank)
        {
            int slot=(uint)rank<homeSlot.Length?homeSlot[rank]-1:-1;
            return slot<0?default:homes[slot];
        }
        internal Strike ResidentialHit(int rank,int side)
        {
            int slot=(uint)rank<homeSlot.Length?homeSlot[rank]-1:-1;
            return slot<0?default:homeStrikes[slot*2+side];
        }
        internal void SkipResidential(int rank)
        {
            if((uint)rank<homeSlot.Length)homeSlot[rank]=0;
        }
        void InstallApartments(TowerStack tower)
        {
            homes=PlanApartments(tower,Layout,compactHomes);
            homeStrikes=new Strike[2*homes.Length];
            homeSlot=homes.Length==0?Array.Empty<byte>():new byte[tower.Campaign.Ground];
            for(int i=0;i<homes.Length;i++)homeSlot[homes[i].Rank]=(byte)(i+1);
        }
        void ObserveApartment(int rank,double time,double bottom)
        {
            int slot=(uint)rank<homeSlot.Length?homeSlot[rank]-1:-1;
            if(slot<0)return;
            double bed=Fall.SlabY(rank);
            var room=homes[slot];
            for(int side=0;side<2;side++)
            {
                int i=slot*2+side;
                if(homeStrikes[i].Broken)continue;
                double x=room.Layout.X(side),height=room.Height(side);
                if(!HomeShapes[side].Cross(priorX-x,(priorY-bed)/height,body.X-x,(bottom-bed)/height,out double u))continue;
                homeStrikes[i]=new Strike(priorTime+u*(time-priorTime),priorX+u*(body.X-priorX),priorY-bed+u*(bottom-priorY));
            }
        }
    }
}

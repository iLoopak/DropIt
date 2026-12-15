using System;
using System.Collections.Generic;

namespace DropIt
{
    internal sealed partial class CampaignSmash
    {
        internal const double ResidentialSpan=2.15,ResidentialPadEdge=5.54,ResidentialAimMargin=.145;
        internal readonly struct HomeRoom
        {
            public readonly Pair Layout;
            public readonly double HamperX,DishesX,BypassX;
            public readonly bool RearDressing;
            public int Rank=>Layout.Rank;
            public ulong Id(uint seed,int side)=>((ulong)seed<<32)|(uint)((Rank<<4)|(3+side));
            public HomeRoom(Pair pair,double hamper,double dishes,double bypass,bool rear)
            {Layout=pair;HamperX=hamper;DishesX=dishes;BypassX=bypass;RearDressing=rear;}
        }

        // Catalogue entry: all three audited Apartment layouts, including
        // their independently bounded rear dressing. Do not select by a
        // previous successful room or an exact seed.
        internal static HomeRoom[] PlanApartments(TowerStack tower)
        {
            var campaign=tower?.Campaign;
            if(campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice||campaign.Ground>150)
                return Array.Empty<HomeRoom>();
            return PlanApartments(tower,ChooseHome(tower));
        }
        static HomeRoom[] PlanApartments(TowerStack tower,Pair first)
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
        void InstallApartments(TowerStack tower)
        {
            homes=PlanApartments(tower,Layout);
            homeStrikes=new Strike[2*homes.Length];
            homeSlot=homes.Length==0?Array.Empty<byte>():new byte[tower.Campaign.Ground];
            for(int i=0;i<homes.Length;i++)homeSlot[homes[i].Rank]=(byte)(i+1);
        }
        void ObserveApartment(int rank,double time,double bottom)
        {
            int slot=(uint)rank<homeSlot.Length?homeSlot[rank]-1:-1;
            if(slot<0)return;
            double bed=Fall.SlabY(rank);
            var pair=homes[slot].Layout;
            for(int side=0;side<2;side++)
            {
                int i=slot*2+side;
                if(homeStrikes[i].Broken)continue;
                double x=pair.X(side);
                if(!HomeShapes[side].Cross(priorX-x,priorY-bed,body.X-x,bottom-bed,out double u))continue;
                homeStrikes[i]=new Strike(priorTime+u*(time-priorTime),priorX+u*(body.X-priorX),priorY-bed+u*(bottom-priorY));
            }
        }
    }
}

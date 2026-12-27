using System;

namespace DropIt
{
    // One two-storey root bank per ordinary full campaign, well below the last paid cabinet.
    // The thin upper lip sticks out further than the denser lower one. Both are real Fall
    // fixtures, never an observer inventing a hit or a source of money.
    internal static class CampaignRootShelf
    {
        internal const double Lip=.105, Witness=.19, Margin=.04, UpperCost=7, LowerCost=13;
        internal static TowerStack Install(TowerStack stock)
        {
            var c=stock?.Campaign;
            if(stock?.Recipe!=TowerRecipe.CampaignSlice||c?.DetachedCore!=true||
                stock.FloorCount!=CampaignFull.FloorCount)return stock;
            var band=c.At(CampaignPhase.Shallow);
            int best=-1;uint score=0;
            bool Suitable(int k)
            {
                var f=stock[k];
                return f.Material==FloorMaterial.Plaster&&!f.Supported&&f.Fixture==FloorFixture.None&&
                    !c.Preview(k,stock)&&CampaignDecor.ExistingDeepShell(stock,k)==1;
            }
            for(int k=band.First+2;k<band.Last-2;k++)
            {
                if(stock[k].Fixture==FloorFixture.RootShelf)return stock; // idempotent
                if(!Suitable(k)||!Suitable(k+1))continue;
                uint h=unchecked(stock.Seed^((uint)(k+1)*0x9e3779b9u));
                h=unchecked((h^(h>>16))*0x7feb352du);h=unchecked((h^(h>>15))*0x846ca68bu);h^=h>>16;
                if(best<0||h>score){best=k;score=h;}
            }
            if(best<0)return stock;
            // Keep the original route to the Core completely clear. Find the still-live
            // second lane AFTER Plant's retirement, not a lane selected for appearances.
            double centre=0;int side=0;
            var edges=CaveSmashRoster.RouteEdges(stock,best+1);
            for(int lane=0;lane<TowerStack.Lanes;lane++)
            {
                double x=TowerStack.LaneX(lane);
                if(x==stock.CertifiedX||CaveSmashRoster.Through(stock,edges,x-Witness-Margin,x+Witness+Margin)<=best+1)continue;
                centre=x;side=Math.Sign(x-stock.CertifiedX);break;
            }
            if(side==0)return stock;
            var floor=new FloorModule[stock.FloorCount];
            for(int k=0;k<floor.Length;k++)floor[k]=stock[k];
            for(int n=0;n<2;n++)
            {
                var old=floor[best+n];
                double x=centre+side*(FloorModule.RootHalfWidth+CampaignCoreShape.WasherHalfWidth+(n==0?-Lip:Lip));
                floor[best+n]=new FloorModule(old.Shell,old.Role,old.Material,FloorFixture.RootShelf,x,
                    n==0?UpperCost:LowerCost,old.Strong,old.Weak,old.WeakMask,old.SupportLane,old.Section,old.Style,old.WeakShift);
            }
            return TowerStack.Compose(stock.Seed,stock.Recipe,floor,stock.CertifiedX,campaign:c);
        }
    }
}

using System;
using System.Collections.Generic;

namespace DropIt
{
    // One playable route through the *entire* tower. No code in this
    // generator advances a body, pays a receipt or stops a fall.
    internal sealed class CampaignRelayCourse
    {
        internal const double Reach=.105, Window=1.55;
        internal const int Entry=2;
        internal readonly TowerStack Deck;
        internal readonly double Approach;
        internal readonly int Mirror;
        readonly Switch[] switches;
        internal int Count=>switches.Length;
        internal Switch this[int i]=>switches[i];

        internal readonly struct Switch
        {
            internal readonly int Rank;
            // Relative to the two possible incoming lanes. Equal endpoints
            // describe a single pathway. A split genuinely accepts either key.
            internal readonly double FromLeft,FromRight,ToLeft,ToRight;
            internal readonly int BonusSide,BonusRank;
            internal bool Split=>ToLeft!=ToRight&&FromLeft==FromRight;
            internal int Before=>Rank-3;
            internal double Plane=>Fall.SlabY(Before)-.30;
            internal Switch(int rank,double fromLeft,double fromRight,double toLeft,double toRight,int side=0,int bonus=-1)
            {
                Rank=rank;FromLeft=fromLeft;FromRight=fromRight;ToLeft=toLeft;ToRight=toRight;
                BonusSide=side;BonusRank=bonus;
            }
            internal double Socket(double x)=>x<(FromLeft+FromRight)*.5?FromLeft:FromRight;
            internal bool LinesUp(double x)=>Math.Abs(x-Socket(x))<=Reach+1e-10;
            double Exit(double x,int key)=>Split?key<0?ToLeft:ToRight:Socket(x)==FromLeft?ToLeft:ToRight;
            internal int Hint(double x)=>Split?0:Math.Sign(Exit(x,0)-Socket(x));
            internal double Travel(double x,int key)=>Math.Abs(Exit(x,key)-Socket(x));
            internal Switch WithBonus(int side,int rank)=>new(Rank,FromLeft,FromRight,ToLeft,ToRight,side,rank);
        }

        // Match physical breakthroughs across layout changes, without saving
        // a guessed power level or awarding one for retries/aborted runs.
        internal int Proven(int open)
        {
            int n=0;
            while(n<Count&&open>switches[n].Rank)n++;
            return n;
        }
        internal int Capacity(int open)=>open<2?0:Math.Min(Count,1+Proven(open));

        // First two decks, every room, every hit-test fixture, the true
        // ground, curved target and cap are copied from the approved builder.
        internal CampaignRelayCourse(TowerStack stock,bool forkPreview=false)
        {
            if(stock?.Recipe!=TowerRecipe.CampaignSlice||stock.Campaign?.DetachedCore!=true||
                stock.FloorCount!=CampaignFull.FloorCount||stock.Campaign.FirstBraced!=Entry||
                stock.Campaign.Ground!=150||stock.Campaign.CoreCeiling!=380||CampaignFull.Revision!=2)
                throw new ArgumentException("Expected the full authored campaign.",nameof(stock));
            var slab=new FloorModule[stock.FloorCount];
            for(int i=0;i<slab.Length;i++)slab[i]=stock[i];
            Mirror=(stock.Seed&1)==0?1:-1;
            Approach=-Mirror*.710;
            double c=Approach+Mirror*Fall.SideTravel;
            var turns=new List<Switch>();
            void Steel(int rank,int mask,double shift=0)
            {
                var old=slab[rank];
                slab[rank]=new FloorModule(old.Shell,old.Role,FloorMaterial.Braced,old.Fixture,old.FixtureX,
                    old.FixtureResistance,34,10,mask,-1,old.Section,old.Style,shift);
            }
            // Same two deliberately disjoint opening seams as the tested
            // lesson: 10 mm of steel even between the nearest two endpoints.
            Steel(2,Mirror>0?1<<1:1<<3,.18*Mirror);
            Steel(5,1<<2,-.15*Mirror);
            turns.Add(new Switch(5,Approach,Approach,c,c));
            Steel(8,Mirror>0?6:12,c+.60*Mirror);
            turns.Add(new Switch(8,c,c,c-.62,c+.62));
            Steel(12,1<<2,c);
            turns.Add(new Switch(12,c-.62,c+.62,forkPreview?c:c-.28,forkPreview?c:c+.28));
            Steel(14,1<<2,c);
            const int outboard=(1<<1)|(1<<3);
            Steel(17,outboard,c);Steel(19,outboard,c);
            turns.Add(new Switch(17,forkPreview?c:c-.28,forkPreview?c:c+.28,c-1.02,c+1.02));
            // No receiving cap after the blue switch: a real return stroke
            // joins the two paths and the remainder is still on this deck.
            Steel(22,1<<2);
            turns.Add(new Switch(22,c-1.02,c+1.02,0,0));

            // Same milestone ranks for every seed; different physics, not
            // just different desk colours. Later groups have longer coasts.
            if(forkPreview)
            {
                // Both paths meet the same next receiver. The café is a
                // physical detour for destruction, not a third refill.
                Steel(25,outboard);
                turns.Add(new Switch(25,0,0,-1.2,1.2));
                Steel(29,1<<2);
                turns.Add(new Switch(29,-1.2,1.2,0,0));
                var source=slab[26];
                slab[26]=new FloorModule(RoomShell.Bistro,FloorRole.Dining,source.Material,
                    FloorFixture.Bistro,2.38*Mirror,9,source.Strong,source.Weak,
                    source.WeakMask,source.SupportLane,FloorSection.Events,0,source.WeakShift);
                for(int rank=27;rank<=29;rank++)
                {
                    var spacer=slab[rank];
                    slab[rank]=new FloorModule(spacer.Shell,spacer.Role,spacer.Material,FloorFixture.None,0,0,
                        spacer.Strong,spacer.Weak,spacer.WeakMask,spacer.SupportLane,spacer.Section,spacer.Style,spacer.WeakShift);
                }
            }
            var ranks=forkPreview?new List<int>():new List<int>{25,29};
            for(int r=32;r<150;r+=13)
            {
                ranks.Add(r);
                if(r+9<150){ranks.Add(r+3);ranks.Add(r+6);ranks.Add(r+9);}
            }
            for(int r=151;r<380;r++)
                if(stock[r].Material==FloorMaterial.Braced&&r-ranks[ranks.Count-1]>=3&&
                    (r<223||r-ranks[ranks.Count-1]>=10))ranks.Add(r);
            uint random=stock.Seed^0x72656c79u;
            uint Draw()
            {
                random=unchecked(1664525u*random+1013904223u);
                return random>>13;
            }
            int lane=2;
            for(int i=0;i<ranks.Count;i++)
            {
                int rank=ranks[i];
                double x=TowerStack.LaneX(lane);
                if(i+1<ranks.Count&&lane>0&&lane<4&&Draw()%3!=0)
                {
                    int other=ranks[++i];
                    double left=TowerStack.LaneX(lane-1),right=TowerStack.LaneX(lane+1);
                    Steel(rank,(1<<(lane-1))|(1<<(lane+1)));
                    turns.Add(new Switch(rank,x,x,left,right));
                    Steel(other,1<<lane);
                    turns.Add(new Switch(other,left,right,x,x));
                }
                else
                {
                    lane+=lane==0?1:lane==4?-1:(Draw()&1)==0?-1:1;
                    double next=TowerStack.LaneX(lane);
                    Steel(rank,1<<lane);
                    turns.Add(new Switch(rank,x,x,next,next));
                }
            }

            // Preserve intervening real braces. If a surviving stock seam
            // doesn't admit an incoming lane, cut a matching one. A retiree
            // in the middle of a lateral move cannot surprise the player.
            for(int i=4;i<turns.Count;i++)
            {
                var t=turns[i];
                int end=i+1<turns.Count?turns[i+1].Rank:stock.Campaign.CoreCeiling;
                for(int r=t.Rank+1;r<end;r++)
                {
                    var f=slab[r];
                    if(f.Material!=FloorMaterial.Braced)continue;
                    if(i+1<turns.Count&&r>turns[i+1].Before)
                        slab[r]=new FloorModule(f.Shell,f.Role,FloorMaterial.Plaster,f.Fixture,f.FixtureX,
                            f.FixtureResistance,13,9,f.WeakMask,-1,f.Section,f.Style,f.WeakShift);
                    else
                    {
                        int Lane(double x)=>(int)Math.Round(x/1.2)+2;
                        int mask=f.WeakMask|1<<Lane(t.ToLeft)|1<<Lane(t.ToRight);
                        if(mask!=f.WeakMask)Steel(r,mask,f.WeakShift);
                    }
                }
            }
            if(forkPreview)
            {
                // Outboard, so the other real lane never touches the desk.
                // Keep the original room and slab strength.
                const int rank=9;
                var f=slab[rank];
                var fork=turns[1];
                double outer=Mirror>0?fork.ToLeft:fork.ToRight;
                slab[rank]=new FloorModule(f.Shell,f.Role,f.Material,FloorFixture.Desk,
                    outer+Math.Sign(outer)*1.40,2.50,f.Strong,f.Weak,f.WeakMask,f.SupportLane,f.Section,f.Style,f.WeakShift);
                // In the next outboard split the opposite side has a real
                // wide conference table. It must be struck after both
                // structural receivers and before the return-ring plane.
                const int conferenceRank=19;
                var conference=slab[conferenceRank];
                var nextFork=turns[3];
                double target=Mirror>0?nextFork.ToRight:nextFork.ToLeft;
                slab[conferenceRank]=new FloorModule(conference.Shell,conference.Role,
                    conference.Material,FloorFixture.Conference,target+Math.Sign(target)*1.05,2.50,
                    conference.Strong,conference.Weak,conference.WeakMask,conference.SupportLane,
                    conference.Section,conference.Style,conference.WeakShift);

            }
            // Only advertise an extra charge when a real, visible fixture
            // is guaranteed on one branch and missed on the other across
            // the entire pickup width. It still has to be struck in play.
            for(int i=0;i+1<turns.Count;i++)
            {
                var t=turns[i];if(!t.Split||forkPreview&&i==5)continue;
                for(int r=t.Rank;r<=turns[i+1].Before;r++)
                {
                    if(forkPreview&&((i==1&&r!=9)||(i==3&&r!=19)))continue;
                    var f=slab[r];if(f.Fixture==FloorFixture.None)continue;
                    bool Left(double dx)=>f.TouchesFixture(t.ToLeft+dx);
                    bool Right(double dx)=>f.TouchesFixture(t.ToRight+dx);
                    if(Left(-Reach)!=Left(Reach)||Right(-Reach)!=Right(Reach)||Left(0)==Right(0))continue;
                    turns[i]=t.WithBonus(Left(0)?-1:1,r);break;
                }
            }
            switches=turns.ToArray();
            Deck=TowerStack.Relay(stock,slab,Approach);
        }
    }

    public sealed partial class TowerStack
    {
        internal static TowerStack Relay(TowerStack stock,FloorModule[] floors,double approach)
        {
            if(stock?.Recipe!=TowerRecipe.CampaignSlice||stock.Campaign?.DetachedCore!=true||
                stock.FloorCount!=CampaignFull.FloorCount||floors?.Length!=stock.FloorCount||
                !floors[0].Equals(stock[0])||!floors[1].Equals(stock[1])||
                !floors[stock.Campaign.Ground].Equals(stock[stock.Campaign.Ground])||
                !floors[stock.Campaign.CoreCeiling].Equals(stock[stock.Campaign.CoreCeiling])||
                !floors[stock.Campaign.Core].Equals(stock[stock.Campaign.Core]))
                throw new ArgumentException("Relay must retain the real drops and target.");
            var t=new TowerStack(stock.Seed,TowerRecipe.CampaignRelay,(FloorModule[])floors.Clone(),approach,
                campaign:stock.Campaign);
            if(t.PredictStopFloor(0)!=2||t.PredictStopFloor(approach)!=5)
                throw new InvalidOperationException("The two-stage approach is not intact.");
            return t;
        }
    }
}

using System;
using System.Collections.Generic;

namespace DropIt
{
    // One observer of real stock positions. None of the art is a scored
    // fixture, registers as another slab, or can send anything back to Fall.
    internal sealed partial class CaveSmashRoster
    {
        internal const string Flag="-campaignCaveRoster",FossilFlag="-campaignFossilRoster";
        internal static double[,] KitBounds(bool fossil)=>fossil?FossilPairProfile.AssetBounds:AssetBounds;
        static double[,] KitX(bool fossil)=>fossil?FossilPairProfile.IntactX:IntactX;
        internal const int StockParts=2, MaximumParts=5;
        internal const double Edge=5.32, HalfHole=1.262, Z=.03;
        internal const double SplitMargin=.090, WholeMargin=.145, Offset=.140;

        internal readonly struct Room
        {
            readonly int index;
            public int Rank=>index-1;
            public readonly CampaignSmash.Pair Layout;
            public readonly double LeftAim,RightAim,ClearAim;
            public readonly bool Mirror,SplitLeft,Fossil;
            internal Room(int rank,double lowAnchor,double highAnchor,double lowAim,double highAim,double clear,
                bool mirror,bool split,bool fossil)
            {
                index=rank+1;Mirror=mirror;SplitLeft=split;Fossil=fossil;
                Layout=mirror?new CampaignSmash.Pair(rank,highAnchor,lowAnchor):
                    new CampaignSmash.Pair(rank,lowAnchor,highAnchor);
                LeftAim=lowAim;RightAim=highAim;ClearAim=clear;
            }
            public double Aim(int prop)=>prop<0?ClearAim:(prop==0)!=Mirror?LeftAim:RightAim;
            public double Margin(int prop)=>prop<0||(((prop==0)!=Mirror)==SplitLeft)?SplitMargin:WholeMargin;
            public ulong Id(uint seed,int prop)=>((ulong)seed<<32)|(uint)((Rank<<4)|((Fossil?13:11)+prop));
        }

        internal readonly struct Contact
        {
            public readonly CampaignSmash.Strike Strike;
            public readonly int Prop;
            public readonly ulong Id;
            internal Contact(CampaignSmash.Strike strike,int prop,ulong id){Strike=strike;Prop=prop;Id=id;}
        }

        internal static bool Eligible(TowerStack tower,int rank,bool fossil=false)
        {
            var map=tower.Campaign;
            if(map==null||rank<=map.At(CampaignPhase.Shallow).First||rank>=map.At(CampaignPhase.Deep).Last)return false;
            var phase=map.At(map.PhaseAt(rank));var floor=tower[rank];
            return rank>phase.First&&rank<phase.Last&&CampaignDecor.ExistingDeepShell(tower,rank)==(fossil?3:2)&&
                !map.Preview(rank,tower)&&floor.Material==FloorMaterial.Plaster&&!floor.Supported&&floor.Fixture==FloorFixture.None;
        }

        // Retiring a real brace at the bottom of Plant leaves two routes,
        // not three. A thin edge of one authentic route can clip a prop or
        // pass it; the other route reaches only the opposite object. No
        // snapping, recentering, powerup or joining dead intervals.
        internal static Room[] Build(TowerStack tower,bool fossil=false,bool accent=false)
        {
            var map=tower?.Campaign;
            if(map?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice||map.Count!=CampaignFull.FloorCount||
                tower.Fork.Enabled||TowerStack.Lanes!=5)return Array.Empty<Room>();
            int first=map.At(CampaignPhase.Shallow).First,last=map.At(CampaignPhase.Deep).Last;
            var rooms=new Room[last-first+1];
            // The one original FossilJaw/HollowStone pilot is protected
            // whether or not its independent switch is enabled today.
            int protectedFossil=fossil?CampaignSmash.Choose(tower).Rank:-1;
            var bounds=KitX(fossil);
            var edges=RouteEdges(tower,last);
            var whole=new int[TowerStack.Lanes];var edgesStop=new int[TowerStack.Lanes];
            for(int i=0;i<whole.Length;i++)
            {
                double x=TowerStack.LaneX(i);
                whole[i]=Through(tower,edges,x-WholeMargin,x+WholeMargin);
                edgesStop[i]=Through(tower,edges,x-Offset-SplitMargin,x+Offset+SplitMargin);
            }
            for(int rank=first;rank<=last;rank++)
            {
                if(rank==protectedFossil||!Eligible(tower,rank,fossil))continue;
                uint order=tower.Seed^unchecked((uint)rank*0x85ebca77u);
                bool mirror=(order&1)!=0,preferLeft=(order&4)!=0;
                for(int d=0;d<2&&rooms[rank-first].Rank<0;d++)
                for(int l=0;l<whole.Length&&rooms[rank-first].Rank<0;l++)
                for(int r=whole.Length-1;r>l;r--)
                {
                    bool splitLeft=preferLeft==(d==0);
                    if((splitLeft?edgesStop[l]:whole[l])<=rank||(splitLeft?whole[r]:edgesStop[r])<=rank)continue;
                    double a=TowerStack.LaneX(l),b=TowerStack.LaneX(r);
                    int left=mirror?1:0,right=1-left;
                    // Inner physical edge of each prop after admitting
                    // the +/- one metre washer footprint.
                    double ha=a+(splitLeft?0:.40)-1-bounds[left,1];
                    double hb=b-(splitLeft?.40:0)+1-bounds[right,0];
                    double la=a-(splitLeft?Offset:0),ra=b+(splitLeft?0:Offset);
                    double ca=splitLeft?a+Offset:b-Offset;
                    if(!Fits(left,ha,la,splitLeft?SplitMargin:WholeMargin,fossil)||
                        !Fits(right,hb,ra,splitLeft?WholeMargin:SplitMargin,fossil)||
                        !Miss(left,ha,ca,SplitMargin,bounds)||!Miss(right,hb,ca,SplitMargin,bounds)||
                        !Miss(left,ha,ra,splitLeft?WholeMargin:SplitMargin,bounds)||
                        !Miss(right,hb,la,splitLeft?SplitMargin:WholeMargin,bounds))continue;
                    rooms[rank-first]=new Room(rank,ha,hb,la,ra,ca,mirror,splitLeft,fossil);
                    break;
                }
            }
            if(accent)
            {
                // Spotlight a single seed-selected contact room in each
                // phase rather than line every bay with identical props.
                var phase=fossil?CampaignPhase.Deep:CampaignPhase.Cavern;
                int chosen=-1;uint best=uint.MaxValue;
                for(int i=0;i<rooms.Length;i++)
                {
                    if(rooms[i].Rank<0||map.PhaseAt(rooms[i].Rank)!=phase)continue;
                    uint h=unchecked(tower.Seed+(uint)rooms[i].Rank*0x85ebca6bu+(fossil?0xc2b2ae35u:0x9e3779b9u));
                    h=unchecked((h^(h>>16))*0x7feb352du);
                    h=unchecked((h^(h>>15))*0x846ca68bu);
                    h^=h>>16;
                    if(chosen<0||h<best){chosen=i;best=h;}
                }
                var detail=chosen<0?default:rooms[chosen];
                Array.Clear(rooms,0,rooms.Length);
                if(chosen>=0)rooms[chosen]=detail;
            }
            return rooms;
        }

        static bool Fits(int prop,double anchor,double aim,double margin,bool fossil)
        {
            var bounds=KitX(fossil);
            if(anchor+bounds[prop,0]<-Edge+.10||anchor+bounds[prop,1]>Edge-.10)return false;
            return ArtContactHeight(prop,aim-margin-anchor,fossil)>.035&&ArtContactHeight(prop,aim+margin-anchor,fossil)>.035;
        }
        static bool Miss(int prop,double anchor,double x,double margin,double[,] bounds)=>x+margin+.025<anchor+bounds[prop,0]-1||
            x-margin-.025>anchor+bounds[prop,1]+1;
        internal static double ArtContactHeight(int prop,double relativeX,bool fossil=false)=>
            (fossil?FossilPairProfile.Shapes:Shapes)[prop].Top(relativeX);

        internal static SortedSet<double> RouteEdges(TowerStack t,int last)
        {
            // Path energy is constant within each open interval defined by
            // these actual solver predicates, prior to the detached core.
            var result=new SortedSet<double>();
            for(int i=0;i<=last;i++)
            {
                var f=t[i];
                if(f.Fixture!=FloorFixture.None)
                {
                    var r=f.Fixture==FloorFixture.Conference||f.Fixture==FloorFixture.Bistro?1.95:Fall.Edge;
                    Add(f.FixtureX,r);
                }
                if(f.Supported)Add(f.SupportX,.57);
                for(int l=0;l<TowerStack.Lanes;l++)if(f.HasWeakLane(l))Add(f.WeakX(l),TowerStack.SeamHalfWidth);
            }
            return result;
            void Add(double x,double r){result.Add(x-r);result.Add(x+r);}
        }

        internal static int Through(TowerStack t,SortedSet<double> edges,double lo,double hi)
        {
            double past=lo;
            int stop=Math.Min(t.PredictStopFloor(lo),t.PredictStopFloor(hi));
            foreach(double x in edges.GetViewBetween(lo,hi))
            {
                stop=Math.Min(stop,Math.Min(t.PredictStopFloor(x),t.PredictStopFloor((past+x)*.5)));
                past=x;
            }
            return Math.Min(stop,t.PredictStopFloor((past+hi)*.5));
        }

        internal readonly struct Flight
        {
            public readonly float X,Y,Z,Roll;
            internal Flight(int prop,int part,double anchor,double other,double hole,double age,
                float ox,float oy,float oz,float hx,float hy,bool fossil=false)
            {
                int sign=anchor<other?-1:1;
                double u=Math.Max(0,Math.Min(1,age/(fossil?(part==0?.63:.72):(part==0?.58:.71))));
                double f=u*(2-u),s=u*u*(3-2*u);
                double restRoll=sign*(part==0?-90:90);
                double restWidth=hy,restHeight=hx;
                if(fossil)
                {
                    // A long shale half cannot always lie flat when aim
                    // is at the extreme wall. Leave it on its broken edge
                    // rather than drawing the half over the actual opening.
                    double available=(Edge-sign*hole-HalfHole)*.5-.026;
                    for(int candidate=90;candidate>=0;candidate-=5)
                    {
                        double r=candidate*Math.PI/180;
                        double w=Math.Cos(r)*hx+Math.Sin(r)*hy;
                        if(w>available&&candidate>0)continue;
                        restWidth=w;restHeight=Math.Sin(r)*hx+Math.Cos(r)*hy;
                        restRoll=sign*(part==0?-candidate:candidate);break;
                    }
                }
                Roll=(float)(restRoll*s);
                double a=Roll*Math.PI/180;
                double width=Math.Abs(Math.Cos(a))*hx+Math.Abs(Math.Sin(a))*hy;
                double height=Math.Abs(Math.Sin(a))*hx+Math.Abs(Math.Cos(a))*hy;
                double pad=sign*(sign*hole+HalfHole+restWidth+(part==0?.10:.27));
                pad=sign*Math.Min(Edge-restWidth,sign*pad);
                double fence=other+KitX(fossil)[1-prop,sign<0?0:1]+sign*.035;
                double limit=sign>0?Math.Max(fence,-Edge):Math.Min(fence,Edge);
                double wanted=ox+(pad-ox)*f;
                X=(float)(sign>0?Math.Clamp(wanted,limit+width,Edge-width):Math.Clamp(wanted,-Edge+width,limit-width));
                double bed=height+.014,settled=restHeight+.014;
                double lift=fossil?(prop==0?(part==0?.12:.41):(part==0?.10:.19)):(part==0?.19:.36);
                Y=(float)(Math.Max(bed,oy+(settled-oy)*u*u)+lift*4*u*(1-u));
                Z=(float)(oz+((part==0?-.79:.68)-oz)*f);
            }
        }

        readonly Fall body;
        readonly bool fossil,accent;
        TowerStack loaded;
        Room[] rooms=Array.Empty<Room>();
        Contact[] hits=Array.Empty<Contact>();
        int start,readRank=-1;
        bool dev,fixedX;
        readonly double[] heights=new double[2];
        double priorT,priorX,priorY;

        internal CaveSmashRoster(Fall body,bool fossil=false,bool accent=false)
        {this.body=body;this.fossil=fossil;this.accent=accent;body.Position+=Sweep;Begin();}
        internal void Begin()
        {
            if(!ReferenceEquals(loaded,body.Stack)||dev!=body.DeveloperMass)
            {
                loaded=body.Stack;dev=body.DeveloperMass;
                rooms=dev?Array.Empty<Room>():Build(loaded,fossil,accent);
                hits=new Contact[rooms.Length];start=rooms.Length==0?0:loaded.Campaign.At(CampaignPhase.Shallow).First;
            }
            else Array.Clear(hits,0,hits.Length);
            fixedX=true;readRank=-1;priorT=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        internal Room At(int rank)=>(uint)(rank-start)<rooms.Length?rooms[rank-start]:default;
        internal Contact HitAt(int rank)=>(uint)(rank-start)<hits.Length?hits[rank-start]:default;
        internal void Disable(int rank)
        {
            if((uint)(rank-start)>=rooms.Length)return;
            rooms[rank-start]=default;hits[rank-start]=default;
        }

        void Sweep(double time,double y)
        {
            fixedX&=body.X==priorX;
            int rank=body.OpenedCount,index=rank-start;
            if(fixedX&&!body.DeveloperMass&&ReferenceEquals(body.Stack,loaded)&&(uint)index<rooms.Length&&
                rooms[index].Rank==rank&&!hits[index].Strike.Broken)
            {
                var room=rooms[index];double slab=Fall.SlabY(rank);
                if(readRank!=rank)
                {
                    readRank=rank;
                    for(int i=0;i<2;i++)heights[i]=ArtContactHeight(i,body.X-room.Layout.X(i),fossil);
                }
                double y0=priorY-slab,y1=y-slab;
                for(int i=0;i<2;i++)
                {
                    double h=heights[i];
                    if(h<=0||y0<h||y1>h||y0==y1)continue;
                    double u=(y0-h)/(y0-y1);
                    hits[index]=new Contact(new CampaignSmash.Strike(priorT+(time-priorT)*u,body.X,h),i,room.Id(loaded.Seed,i));
                    break;
                }
            }
            priorT=time;priorX=body.X;priorY=y;
        }
    }
}

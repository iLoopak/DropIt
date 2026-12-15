using System;

namespace DropIt
{
    // One campaign band, planned once at layout selection. It observes the
    // real Fall.Position sweep. Never adds a solver event, resistance or Cr.
    internal sealed partial class ArchiveSmashRoster
    {
        internal readonly struct Room
        {
            public readonly CampaignSmash.Pair Layout; // 0 is Case; 1 is ReturnRack, even in a mirror
            public readonly string Template;
            public readonly double CaseAim,RackAim,MissAim;
            public readonly bool Mirror;
            public int Rank=>Layout.Rank;
            public ulong Id(uint seed,int prop)=>((ulong)seed<<32)|(uint)((Rank<<4)|(5+prop));
            public Room(int rank,string template,double a,double b,double hitA,double hitB,double miss,bool mirror)
            {Layout=new CampaignSmash.Pair(rank,a,b);Template=template;CaseAim=hitA;RackAim=hitB;MissAim=miss;Mirror=mirror;}
        }
        internal static Room[] Build(TowerStack tower)
        {
            var campaign=tower?.Campaign;
            if(campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice)return Array.Empty<Room>();
            var band=campaign.At(CampaignPhase.Archive);
            int count=band.Last-band.First+1;
            if(count<3||count>32)return Array.Empty<Room>();
            var rooms=new Room[count];
            // Retest both sides of each allowed fixed starting window.
            // These are actual slab/support/fixture thresholds, not a lane
            // name or an invitation to join disjoint surviving spurs.
            var stop=new int[TowerStack.Lanes];
            for(int lane=0;lane<stop.Length;lane++)
            {
                double x=TowerStack.LaneX(lane);
                stop[lane]=Math.Min(tower.PredictStopFloor(x),
                    Math.Min(tower.PredictStopFloor(x-AimMargin),tower.PredictStopFloor(x+AimMargin)));
            }
            for(int off=1;off<count-1;off++)
            {
                int rank=band.First+off;
                var floor=tower[rank];
                if(floor.Fixture!=FloorFixture.None||floor.Supported||floor.Material!=FloorMaterial.Plaster||
                   campaign.Preview(rank,tower))continue;
                var card=BelowDeckCatalog.Compose(tower.Seed,true,off,count);
                if(Array.IndexOf(Templates,card.Name)<0||card.Mounts.Length!=StockBaySize)continue;
                bool exhibit=false;
                foreach(var m in card.Mounts)exhibit|=m.Role=="rareAmbient";
                if(exhibit)continue;

                double FindAim(double anchor,double limit)
                {
                    double best=double.NaN,distance=double.PositiveInfinity;
                    for(int l=0;l<stop.Length;l++)
                    {
                        double x=TowerStack.LaneX(l),d=Math.Abs(x-anchor);
                        if(stop[l]>rank&&d+AimMargin+.10<limit&&d<distance)
                        {best=x;distance=d;}
                    }
                    return best;
                }

                foreach(int centreLane in MiddleLanes)
                {
                    int lane=centreLane+TowerStack.Lanes/2;
                    if(stop[lane]<=rank)continue;
                    double mid=TowerStack.LaneX(lane);
                    int sign=card.Mirror?-1:1;
                    double a=mid+sign*Offsets[0],b=mid+sign*Offsets[1];
                    double hitA=FindAim(a,PhysicalRadius[0]),hitB=FindAim(b,PhysicalRadius[1]);
                    if(double.IsNaN(hitA)||double.IsNaN(hitB))continue;
                    rooms[off]=new Room(rank,card.Name,a,b,hitA,hitB,mid,card.Mirror);
                    break;
                }
            }
            return rooms;
        }

        // Every approved foreclip has separated shot and miss apertures.
        // Fragment pads stay on the original half and never settle in a
        // real slab opening or against the still-intact prop.
        internal static bool Landing(double gap,double anchor,double other,double half,double direction,double jitter,out float target,double edge=5.50)
        {
            target=0;
            double lo=-edge+half,hi=edge-half,fence=.5*(anchor+other);
            if(anchor<other)hi=Math.Min(hi,fence-half-.08);
            else lo=Math.Max(lo,fence+half+.08);
            double left=Math.Min(hi,gap-1.25-half),right=Math.Max(lo,gap+1.25+half);
            bool L=left>=lo,R=right<=hi;
            if(!L&&!R)return false;
            target=(float)((direction<0&&L||!R)?Math.Max(lo,left-jitter):Math.Min(hi,right+jitter));
            return true;
        }

        readonly Fall body;
        TowerStack loaded;
        Room[] rooms=Array.Empty<Room>();
        Contact[] hits=Array.Empty<Contact>();
        int start;
        double priorT,priorX,priorY;
        bool fixedX;
        internal readonly struct Contact
        {
            public readonly ulong Id;
            public readonly CampaignSmash.Strike Strike;
            public readonly int Slot;
            public Contact(ulong id,int slot,CampaignSmash.Strike hit){Id=id;Strike=hit;Slot=slot;}
        }
        public ArchiveSmashRoster(Fall simulation){body=simulation;body.Position+=Sweep;Begin();}
        public void Begin()
        {
            if(!ReferenceEquals(loaded,body.Stack))
            {
                loaded=body.Stack;
                rooms=body.DeveloperMass?Array.Empty<Room>():Build(loaded);
                hits=new Contact[rooms.Length];
                start=rooms.Length>0?loaded.Campaign.At(CampaignPhase.Archive).First:0;
            }
            else Array.Clear(hits,0,hits.Length);
            fixedX=true;priorT=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        public Room At(int rank)=>((uint)(rank-start)<rooms.Length)?rooms[rank-start]:default;
        public Contact HitAt(int rank)=>((uint)(rank-start)<hits.Length)?hits[rank-start]:default;
        void Sweep(double time,double bottom)
        {
            // Fixed X is a proven stock Campaign constraint. A future
            // drifting washer needs a reviewed two-break render budget.
            fixedX&=body.X==priorX;
            int rank=body.OpenedCount,index=rank-start;
            if(fixedX&&(uint)index<rooms.Length&&rooms[index].Rank==rank&&!hits[index].Strike.Broken)
            {
                var room=rooms[index];
                double deck=Fall.SlabY(rank);
                for(int slot=0;slot<2;slot++)
                {
                    double x=room.Layout.X(slot);
                    if(!Shapes[slot].Cross(priorX-x,priorY-deck,body.X-x,bottom-deck,out double u))continue;
                    var contact=new CampaignSmash.Strike(priorT+u*(time-priorT),body.X,priorY-deck+u*(bottom-priorY));
                    hits[index]=new Contact(room.Id(loaded.Seed,slot),slot,contact);
                    break;
                }
            }
            priorT=time;priorX=body.X;priorY=bottom;
        }
    }
}

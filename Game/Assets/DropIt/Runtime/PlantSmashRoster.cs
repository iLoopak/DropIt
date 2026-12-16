using System;

namespace DropIt
{
    internal sealed partial class ArchiveSmashRoster
    {
        // The lower target reuses the actual stock GarageBreakKit solid.
        internal static CampaignSmash.Outline CaseProfile=>Shapes[0];
    }

    // One static boom, two independently swept solids and four fragments.
    // These are strictly cosmetic observations, never Fall impacts.
    internal sealed class PlantSmashRoster
    {
        internal const int StockBaySize=7;
        internal const double FilterX=2.20,CaseX=3.50,FilterTop=3.35,FilterRadius=.45;
        static readonly CampaignSmash.Outline Filter=new(-FilterRadius,FilterRadius,0,new[]{FilterTop,FilterTop});

        internal readonly struct Room
        {
            public readonly CampaignSmash.Pair Layout;
            public readonly string Template;
            public readonly int Side;
            public readonly double Clear;
            public readonly bool Single;
            public int Rank=>Layout.Rank;
            public Room(int rank,string template,int side,double clear,bool single)
            {
                Layout=new CampaignSmash.Pair(rank,side*FilterX,side*CaseX);
                Template=template;Side=side;Clear=clear;Single=single;
            }
        }
        internal struct Contacts
        {
            public CampaignSmash.Strike Filter,Case;
            public int Count=>(Filter.Broken?1:0)+(Case.Broken?1:0);
        }

        internal static Room[] Build(TowerStack tower)
        {
            var campaign=tower?.Campaign;
            if(campaign?.DetachedCore!=true||tower.Recipe!=TowerRecipe.CampaignSlice)return Array.Empty<Room>();
            var band=campaign.At(CampaignPhase.Plant);
            int count=band.Last-band.First+1;
            if(count<3||count>32||TowerStack.Lanes!=5)return Array.Empty<Room>();
            var rooms=new Room[count];
            var stop=new int[TowerStack.Lanes];
            for(int lane=0;lane<stop.Length;lane++)
            {
                const double margin=.145;
                double x=TowerStack.LaneX(lane);
                stop[lane]=Math.Min(tower.PredictStopFloor(x),
                    Math.Min(tower.PredictStopFloor(x-margin),tower.PredictStopFloor(x+margin)));
            }
            for(int off=1;off<count-1;off++)
            {
                int rank=band.First+off;
                var floor=tower[rank];
                if(floor.Material!=FloorMaterial.Plaster||floor.Supported||floor.Fixture!=FloorFixture.None||
                   campaign.Preview(rank,tower)||CampaignDecor.Choose(tower,rank,true).Active)continue;
                string room=CampaignArt.ServiceBay(tower.Seed,off,out bool mirror);
                if(room==null)continue;
                // Require a genuine outer-lane double and a clear alternate
                // route before release. Never move a target to meet the aim.
                int side=mirror?-1:1;
                for(int n=0;n<2;n++,side=-side)
                {
                    if(stop[2+2*side]<=rank)continue;
                    int clear=2;
                    while(clear>=0&&clear<stop.Length&&stop[clear]<=rank)clear-=side;
                    if(clear<0||clear>=stop.Length)continue;
                    rooms[off]=new Room(rank,room,side,TowerStack.LaneX(clear),stop[2+side]>rank);
                    break;
                }
            }
            return rooms;
        }

        // Keep both pile halves on the side opposite the opening. The
        // closest possible case hit is 1.956 m from centre and the filter
        // alone can be struck at .75 m. Rotated half widths are < .65 m.
        internal static float Pad(int side,int fragment)=>side*(-3.91f+1.30f*fragment);

        // Planar tumble around the mesh centre, never its ground pivot. The
        // rear pin swings toward camera, not through the retained pipework.
        internal readonly struct Flight
        {
            public readonly float X,Y,Z,Roll;
            public Flight(int side,int part,double elapsed,float startX,float startY,float startZ,float halfX,float halfY)
            {
                double u=Math.Max(0,Math.Min(1,elapsed/(part%2==0?.50:.58)));
                double outward=u*(2-u),spin=u*u*(3-2*u);
                double lift=part==0?.08:part==1?.02:part==2?.09:.52;
                double targetZ=part==0?-.40:part==1?.32:part==2?-.46:.43;
                Roll=(float)(side*spin*(part==0?138:part==1?-105:part==2?-90:72));
                double rad=Roll*Math.PI/180;
                double bottom=Math.Abs(Math.Sin(rad))*halfX+Math.Abs(Math.Cos(rad))*halfY;
                double deck=bottom+.02;
                X=(float)(startX+(Pad(side,part)-startX)*outward);
                Y=(float)(Math.Max(deck,startY+(deck-startY)*u*u)+4*lift*u*(1-u));
                Z=(float)(startZ+(targetZ-startZ)*outward);
            }
        }

        readonly Fall body;
        TowerStack loaded;
        Room[] rooms=Array.Empty<Room>();
        Contacts[] contacts=Array.Empty<Contacts>();
        int start;
        double priorT,priorX,priorY;
        bool fixedX,dev;

        public PlantSmashRoster(Fall simulation){body=simulation;body.Position+=Sweep;Begin();}
        public void Begin()
        {
            if(!ReferenceEquals(loaded,body.Stack)||dev!=body.DeveloperMass)
            {
                loaded=body.Stack;dev=body.DeveloperMass;
                rooms=dev?Array.Empty<Room>():Build(loaded);
                contacts=new Contacts[rooms.Length];
                start=rooms.Length==0?0:loaded.Campaign.At(CampaignPhase.Plant).First;
            }
            else Array.Clear(contacts,0,contacts.Length);
            fixedX=true;priorT=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        public Room At(int rank)=>(uint)(rank-start)<rooms.Length?rooms[rank-start]:default;
        public Contacts HitAt(int rank)=>(uint)(rank-start)<contacts.Length?contacts[rank-start]:default;
        public void Disable(int rank)
        {
            if((uint)(rank-start)>=rooms.Length)return;
            rooms[rank-start]=default;
            contacts[rank-start]=default;
        }
        void Sweep(double time,double bottom)
        {
            fixedX&=body.X==priorX;
            int rank=body.OpenedCount,index=rank-start;
            if(fixedX&&(uint)index<rooms.Length&&rooms[index].Rank==rank)
            {
                double bed=Fall.SlabY(rank);
                var layout=rooms[index].Layout;
                void Probe(CampaignSmash.Outline shape,double x,ref CampaignSmash.Strike hit)
                {
                    if(hit.Broken||!shape.Cross(priorX-x,priorY-bed,body.X-x,bottom-bed,out var u))return;
                    hit=new CampaignSmash.Strike(priorT+u*(time-priorT),body.X,priorY-bed+u*(bottom-priorY));
                }
                Probe(Filter,layout.Left,ref contacts[index].Filter);
                Probe(ArchiveSmashRoster.CaseProfile,layout.Right,ref contacts[index].Case);
            }
            priorT=time;priorX=body.X;priorY=bottom;
        }
    }
}

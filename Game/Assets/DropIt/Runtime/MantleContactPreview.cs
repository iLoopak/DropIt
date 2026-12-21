using System;

namespace DropIt
{
    // Private art/contact observer. No mutation of Fall, impacts, saves or credits.
    internal sealed class MantleContactPreview
    {
        internal const string Flag="-campaignMantleContactPreview";
        internal static bool Enabled(bool campaign,bool micro,bool diagnostic,bool proof,bool dev,
            TowerRecipe? recipe,bool requested)=>
            campaign&&!micro&&!proof&&!dev&&recipe==TowerRecipe.CampaignSlice&&(!diagnostic||requested);

        internal const double HalfWasher=CampaignCoreShape.WasherHalfWidth, Margin=.075;
        internal readonly struct Box
        {
            public readonly double X,Y,Z,W,H,D;
            public Box(double x,double y,double z,double w,double h,double d)
            {X=x;Y=y;Z=z;W=w;H=h;D=d;}
            public double Top=>Y+H*.5;
            public double Inner(int side)=>side*X-W*.5;
            public bool Touches(double x)=>Math.Abs(x-X)<=HalfWasher+W*.5;
        }
        internal readonly struct Room
        {
            readonly int index;
            public int Rank=>index-1;
            public readonly int Form,Side;
            public readonly double Seam,HitAim,ClearAim;
            public Room(int rank,int form,int side,double seam)
            {index=rank+1;Form=form;Side=side;Seam=seam;HitAim=seam+side*.115;ClearAim=seam-side*.115;}
            // Tall split pressure lip vs staggered wide/low spill lip; the
            // last two forms are off-path framing, not invisible targets.
            public Box Part(int i)
            {
                double edge=Side*Seam+HalfWasher;
                double sign=Side;
                if(Form==0)
                    return i switch {
                        0=>new(sign*(edge+.20),.97,.05,.40,1.90,.60),
                        1=>new(sign*(edge+.60),.97,.05,.40,1.90,.60),
                        2=>new(sign*4.85,1.16,.22,.52,2.28,.84),
                        _=>new(sign*4.42,2.57,.24,1.28,.33,.68)
                    };
                return i switch {
                    0=>new(sign*(edge+.30),.85,.05,.60,1.66,.76),
                    1=>new(sign*(edge+.90),.85,.05,.60,1.66,.76),
                    2=>new(sign*4.72,.34,.93,.92,.64,.56),
                    _=>new(-sign*4.63,.65,.60,1.04,1.26,.66)
                };
            }
            public Box Pose(int i,double age,out double roll)
            {
                var b=Part(i);
                roll=0;
                if(i>=2||age<0)return b;
                double u=Math.Clamp(age/.48,0,1);
                int dz=i==0?-1:1;
                double rest=i==0?.58:.69;
                roll=Side*dz*72*u;
                double a=roll*Math.PI/180;
                double radius=(Math.Abs(Math.Sin(a))*b.W+Math.Abs(Math.Cos(a))*b.H)*.5;
                return new(b.X+Side*(i==0?.12:.22)*u,Math.Max(radius+.025,b.Y*(1-u))+
                    .40*4*u*(1-u),b.Z+dz*rest*u,b.W,b.H,b.D);
            }
        }

        // Two separate timed lips, both selected only after proving the whole
        // certified +/- .19m path interval can open these unmodified slabs.
        internal static Room[] Plan(TowerStack tower)
        {
            if(tower?.Recipe!=TowerRecipe.CampaignSlice||tower.Campaign?.DetachedCore!=true||
                tower.FloorCount!=CampaignFull.FloorCount)return Array.Empty<Room>();
            var band=tower.Campaign.At(CampaignPhase.Mantle);
            var edges=CaveSmashRoster.RouteEdges(tower,band.First+12);
            double x=tower.CertifiedX;
            if(CaveSmashRoster.Through(tower,edges,x-.19,x+.19)<=band.First+12)return Array.Empty<Room>();
            var result=new Room[2];
            int picked=0;
            // Do not mirror into the structural outer lip; select the inward
            // half when the certified shaft is on an outside lane.
            int side=x==0?((tower.Seed&1)==0?1:-1):-Math.Sign(x);
            for(int i=4;i<=12;i++)
            {
                int rank=band.First+i;
                var floor=tower[rank];
                if(floor.Material!=FloorMaterial.Plaster||floor.Supported||
                    floor.Fixture!=FloorFixture.None||tower.Campaign.Preview(rank,tower))continue;
                result[picked]=new Room(rank,picked,side,x);
                if(++picked==2)return result;
                i+=2; // at least two ordinary spacer decks
            }
            return Array.Empty<Room>();
        }

        readonly Fall body;
        TowerStack stack;
        Room[] rooms=Array.Empty<Room>();
        readonly double[] strikes={-1,-1};
        double lastY,lastT,lastX;
        internal void Dispose()=>body.Position-=Sweep;
        internal MantleContactPreview(Fall body)
        {this.body=body;body.Position+=Sweep;Begin();}
        internal void Begin()
        {
            if(!ReferenceEquals(stack,body.Stack)){stack=body.Stack;rooms=Plan(stack);}
            strikes[0]=strikes[1]=-1;
            lastY=body.Bottom;lastT=body.Time;lastX=body.X;
        }
        internal Room At(int rank)
        {foreach(var room in rooms)if(room.Rank==rank)return room;return default;}
        internal double Hit(int rank)
        {var r=At(rank);return r.Rank==rank?strikes[r.Form]:-1;}
        void Sweep(double t,double y)
        {
            foreach(var r in rooms)
            {
                if(body.DeveloperMass||strikes[r.Form]>=0)continue;
                var lip=r.Part(0);
                double plane=Fall.SlabY(r.Rank)+lip.Top;
                if(lastY>=plane&&y<=plane&&lastY>y)
                {
                    double u=(lastY-plane)/(lastY-y);
                    double x=lastX+(body.X-lastX)*u;
                    if(lip.Touches(x)||r.Part(1).Touches(x))strikes[r.Form]=lastT+(t-lastT)*u;
                }
            }
            lastY=y;lastT=t;lastX=body.X;
        }
    }
}

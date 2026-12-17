using System;

namespace DropIt
{
    // A one-way sensor on the stock 120 Hz sweep, not a second solver.
    // In particular a lightweight prop is not Fall.Impact.IsFixture. There is
    // no energy, charge, credit, profile or terminal callback from this class.
    internal sealed partial class CampaignSmash
    {
        internal const string Flag="-campaignSmashPilot";
        internal enum Prop { HollowStone, FossilJaw, Hamper, DishRack }
        internal readonly struct Pair
        {
            readonly int storey;
            public int Rank=>storey-1;
            public readonly double Left,Right;
            public Pair(int rank,double left,double right)
            {storey=rank+1;Left=left;Right=right;}
            public double X(int side)=>side==0?Left:Right;
        }
        internal readonly struct Strike
        {
            public readonly bool Broken;
            public readonly double Time,X,Y;
            public Strike(double time,double x,double y){Broken=true;Time=time;X=x;Y=y;}
        }

        // One piloted fossil room, not arbitrary rocks on every stage. Both
        // offered rails must actually reach the row without any paid skill.
        // Never join the intervening dead intervals or follow the player's aim.
        public static Pair Choose(TowerStack tower)
        {
            var route=tower?.Campaign;
            if(route?.DetachedCore!=true)return default;
            var deep=route.At(CampaignPhase.Deep);
            for(int i=deep.First+2;i<deep.Last;i++)
            {
                var room=tower[i];
                if(room.Material!=FloorMaterial.Plaster||room.Supported||room.Fixture!=FloorFixture.None||
                   CampaignDecor.ExistingDeepShell(tower,i)!=3||CampaignDecor.Choose(tower,i,true).Active)continue;
                int first=-1,last=-1;
                for(int lane=0;lane<TowerStack.Lanes;lane++)
                {
                    if(tower.PredictStopFloor(TowerStack.LaneX(lane))<i)continue;
                    if(first<0)first=lane;
                    last=lane;
                }
                if(first==last)return default;
                double left=TowerStack.LaneX(first),right=TowerStack.LaneX(last);
                double mid=.5*(left+right),reach=last-first==1?2.25:Math.Max(2,.5*(right-left));
                return new Pair(i,mid-reach,mid+reach);
            }
            return default;
        }

        // The first suitable furnished apartment of the first 24 storeys.
        // Leave protected braces and occupied rooms entirely alone. A route
        // through open air and two separate real approaches must all exist.
        public static Pair ChooseHome(TowerStack tower)
        {
            if(tower?.Campaign?.DetachedCore!=true)return default;
            for(int i=1;i<Math.Min(24,tower.Campaign.Ground);i++)
            {
                var row=tower[i];
                if(row.Shell!=RoomShell.Apartment||row.Fixture!=FloorFixture.None||
                   row.Material!=FloorMaterial.Plaster||row.Supported||CampaignDecor.Choose(tower,i,true).Active)
                    continue;
                // Aim is capped at +/-3.0. The near lane is 1.20 off the
                // normal socket and 1.24 off the outer one: either clears
                // the 5 cm envelope's uncertain edges by > 25 cm.
                bool Reach(double x)=>tower.PredictStopFloor(x)>=i;
                if(Reach(0)&&(Reach(-2.4)||Reach(-1.2))&&(Reach(2.4)||Reach(1.2)))
                    return new Pair(i,-2.4,2.4);
                if(Reach(-2.4)&&Reach(2.4)&&(Reach(-1.2)||Reach(1.2)))
                    return new Pair(i,-3.64,3.64);
            }
            return default;
        }

        readonly Fall body;
        public readonly bool Home;
        readonly bool residential,compactHomes;
        bool residentialFixed,loadedDev;
        readonly Outline[] profile;
        TowerStack loaded;
        double priorTime,priorX,priorY;
        readonly Strike[] hits=new Strike[2];
        public Pair Layout {get; private set;}
        public int Count {get; private set;}
        public Strike At(Prop id)
        {
            int side=(int)id-(Home?(int)Prop.Hamper:0);
            return (uint)side<2?hits[side]:default;
        }
        internal Strike Side(int side)=>hits[side];

        // Lifetime exactly matches one simulation; a retry resets the two
        // one-shot bits, never adds a second Position subscriber.
        public CampaignSmash(Fall simulation,bool home=false,bool residential=false,bool compactHomes=true)
        {
            Home=home;
            this.residential=home&&residential;
            this.compactHomes=compactHomes;
            profile=home?HomeShapes:Shapes;
            body=simulation;
            body.Position+=Observe;
            Begin();
        }
        public void Begin()
        {
            bool changed=!ReferenceEquals(loaded,body.Stack);
            if(changed)
            {
                loaded=body.Stack;Layout=Home?ChooseHome(loaded):Choose(loaded);
            }
            if(residential&&(changed||loadedDev!=body.DeveloperMass))
                InstallApartments(body.DeveloperMass?null:loaded);
            else if(residential)Array.Clear(homeStrikes,0,homeStrikes.Length);
            loadedDev=body.DeveloperMass;residentialFixed=true;
            hits[0]=hits[1]=default;Count=0;
            priorTime=body.Time;priorX=body.X;priorY=body.Bottom;
        }
        void Observe(double time,double bottom)
        {
            if(body.OpenedCount==Layout.Rank&&ReferenceEquals(body.Stack,loaded))
            {
                double bed=Fall.SlabY(Layout.Rank);
                for(int k=0;k<hits.Length;k++)
                {
                    if(hits[k].Broken)continue;
                    double x=Layout.X(k);
                    if(!profile[k].Cross(priorX-x,priorY-bed,body.X-x,bottom-bed,out double u))continue;
                    hits[k]=new Strike(priorTime+u*(time-priorTime),priorX+u*(body.X-priorX),priorY-bed+u*(bottom-priorY));
                    Count++;
                }
            }
            residentialFixed&=body.X==priorX;
            if(residential&&residentialFixed&&!body.DeveloperMass&&ReferenceEquals(body.Stack,loaded))
                ObserveApartment(body.OpenedCount,time,bottom);
            priorTime=time;priorX=body.X;priorY=bottom;
        }

        // Upper outline of each model projected through the real gameplay
        // washer width. Both models sit at Z=0 and are shorter than the body.
        // Clip the actual substep against every crossed profile edge; no
        // endpoint-only or lane-centre-only approximation for lateral sweeps.
        internal sealed class Outline
        {
            const double Step=.05;
            readonly double min,max,start,top;
            readonly double[] heights;
            internal Outline(double xMin,double xMax,double first,double[] profile)
            {
                min=xMin-CampaignCoreShape.WasherHalfWidth;
                max=xMax+CampaignCoreShape.WasherHalfWidth;
                start=first;heights=profile;
                foreach(double h in profile)top=Math.Max(top,h);
            }
            double Height(double x)
            {
                double sample=Math.Max(0,Math.Min(heights.Length-1,(x-start)/Step));
                int i=Math.Min(heights.Length-2,(int)sample);
                return heights[i]+(sample-i)*(heights[i+1]-heights[i]);
            }
            internal bool Cross(double x0,double y0,double x1,double y1,out double u)
            {
                u=0;
                if(y1>top||y0<0||y1>y0||Math.Max(x0,x1)<=min||Math.Min(x0,x1)>=max)return false;
                double dx=x1-x0,dy=y1-y0;
                if(dx==0)
                {
                    double h=Height(x0);
                    if(y1>h)return false;
                    u=y0>h?(h-y0)/dy:0;
                    return true;
                }
                double a=(min-x0)/dx,b=(max-x0)/dx;
                double lo=Math.Max(0,Math.Min(a,b)),hi=Math.Min(1,Math.Max(a,b));
                if(y1<0)hi=Math.Min(hi,-y0/dy);
                if(lo>hi)return false;
                double d=y0+lo*dy-Height(x0+lo*dx);
                if(d<=0){u=lo;return true;}
                int dir=dx>0?1:-1;
                double index=(x0+lo*dx-start)/Step;
                int next=dx>0?(int)Math.Floor(index)+1:(int)Math.Ceiling(index)-1;
                while(lo<hi)
                {
                    double t=Math.Min(hi,(start+next*Step-x0)/dx);
                    next+=dir;
                    if(t<=lo)continue;
                    double end=y0+t*dy-Height(x0+t*dx);
                    if(end<=0){u=lo+(t-lo)*d/(d-end);return true;}
                    d=end;lo=t;
                }
                return false;
            }
        }
    }
}

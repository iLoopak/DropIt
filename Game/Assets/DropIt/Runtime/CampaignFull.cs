using System;

namespace DropIt
{
    internal static class CampaignFull
    {
        public const int Revision=2, FloorCount=382; // 381 breakable slabs + 1 physical core target
        // An actual counted route, not a time or economy estimate.
        static readonly int[] Lengths={150,1,22,22,28,32,42,49,34,2};
        static readonly RoomShell[][] Choices={
            new[]{RoomShell.Executive,RoomShell.ExecutiveKit,RoomShell.Meeting,RoomShell.Dispatch,RoomShell.Workbench,RoomShell.CopyRoom,RoomShell.Office},
            new[]{RoomShell.HotelRoom,RoomShell.Breakfast,RoomShell.Bistro,RoomShell.ExecutiveKit,RoomShell.Apartment,RoomShell.Meeting},
            new[]{RoomShell.Apartment,RoomShell.Executive,RoomShell.ExecutiveKit,RoomShell.Office,RoomShell.Meeting,RoomShell.Bistro},
            new[]{RoomShell.Bistro,RoomShell.Breakfast,RoomShell.Office,RoomShell.CopyRoom,RoomShell.Meeting,RoomShell.Dispatch,RoomShell.Workbench}
        };
        static readonly int[] Neighbourhood={0,0,1,1,3,2,2,1,0,3,2,2,0,1,3};

        public static TowerStack Build(uint seed,ulong rooms,bool desk,bool executive,bool conference,bool bistro,bool mantleVault=false)
        {
            if(!UpperTower.CanBuild(rooms,desk,executive,conference,bistro,UpperProfile.Mixed24))
                throw new InvalidOperationException("The upper campaign must use all approved structures.");
            var map=new CampaignPlan(Lengths,2,detachedCore:true);
            var floors=new FloorModule[map.Count];
            uint rng=seed^0x6a6b3443u;
            int Draw(int max)
            {
                rng=unchecked(rng*1664525u+1013904223u);
                return (int)((rng>>15)%(uint)max);
            }
            int[] lanes={0,1,2,3,4};
            for(int i=lanes.Length-1;i>0;i--)
            {
                int j=Draw(i+1);
                int old=lanes[i];lanes[i]=lanes[j];lanes[j]=old;
            }
            int mask=(1<<TowerStack.Lanes)-1,retired=0;
            void Retire(){mask&=~(1<<lanes[retired++]);}
            int secondGate=68+Draw(11);
            int neighborhoodOffset=Draw(Neighbourhood.Length);
            for(int i=0;i<map.Count;i++)
            {
                var stage=map.PhaseAt(i);
                bool upper=map.IsUpper(i),ultimate=i==map.Core,cap=i==map.CoreCeiling;
                // The old two warmups remain ordinary clearable slabs.
                // Four retirements introduce alternative legal outcomes;
                // intervening shifted seams further split edge positions.
                bool retirement=i==2||i==secondGate||i==map.At(CampaignPhase.Plant).Last||i==map.At(CampaignPhase.Deep).Last;
                bool brace=retirement||(upper?i>=10&&i%13==6:
                    stage>CampaignPhase.Ground&&stage<CampaignPhase.Core&&(i-map.At(stage).First)%7==4);
                if(retirement)Retire();
                RoomShell shell=RoomShell.Office;
                FloorRole role=FloorRole.Service;
                FloorSection section=FloorSection.Service;
                FloorFixture fixture=FloorFixture.None;
                byte look=(byte)Draw(3);
                if(upper)
                {
                    int cluster=(i/10+neighborhoodOffset)%Neighbourhood.Length;
                    var pool=Choices[Neighbourhood[cluster]];
                    if(i==0)shell=RoomShell.Executive;
                    else
                    {
                        int pick=Draw(pool.Length);
                        for(int k=0;k<pool.Length;k++)
                        {
                            var candidate=pool[(pick+k)%pool.Length];
                            bool clear=true;
                            for(int p=Math.Max(0,i-3);p<i;p++)clear&=candidate!=floors[p].Shell;
                            if(clear){shell=candidate;break;}
                        }
                    }
                    role=shell switch
                    {
                        RoomShell.Executive or RoomShell.ExecutiveKit=>FloorRole.Leadership,
                        RoomShell.HotelRoom=>FloorRole.Guest,
                        RoomShell.Apartment=>FloorRole.Residential,
                        RoomShell.Bistro or RoomShell.Breakfast=>FloorRole.Dining,
                        RoomShell.Meeting=>FloorRole.Meeting,
                        RoomShell.CopyRoom or RoomShell.Dispatch=>FloorRole.Service,
                        _=>FloorRole.Workplace
                    };
                    section=role switch
                    {
                        FloorRole.Guest=>FloorSection.Hospitality,
                        FloorRole.Residential=>FloorSection.Homes,
                        FloorRole.Dining=>FloorSection.Events,
                        _=>FloorSection.Business
                    };
                    if(i==0||Draw(3)!=0)
                        fixture=role switch
                        {
                            FloorRole.Leadership=>FloorFixture.ExecutiveDesk,
                            FloorRole.Dining=>FloorFixture.Bistro,
                            FloorRole.Meeting=>FloorFixture.Conference,
                            FloorRole.Workplace=>FloorFixture.Desk,
                            _=>FloorFixture.None
                        };
                    for(int p=Math.Max(0,i-3);p<i;p++)
                        if(fixture==floors[p].Fixture)fixture=FloorFixture.None;
                    if(shell==RoomShell.Apartment)look=(byte)Draw(3);
                    else if(shell==RoomShell.HotelRoom)look=(byte)Draw(2);
                    else look=0;
                }
                else if(stage==CampaignPhase.Ground)role=FloorRole.Arrival;
                if(ultimate)section=FloorSection.Catch;

                int weakMask=ultimate||cap||i<2||stage==CampaignPhase.Ground?0:brace?mask:1<<Draw(TowerStack.Lanes);
                int support=brace&&retired>0&&Draw(3)==0?lanes[Draw(retired)]:-1;
                // Deterministic displacements reference the ACTUAL physics
                // centres in both rendered slab and preview. The surviving
                // lane still has a nonzero overlap through all hundreds.
                double weakShift=weakMask==0?0:(Draw(7)-3)*.06;
                double left=fixture==FloorFixture.None?0:(Draw(3)-1)*(fixture==FloorFixture.ExecutiveDesk?.52:1.2);
                double deskCost=fixture==FloorFixture.None?0:i<2?2:2+Draw(4)*.5;
                floors[i]=new FloorModule(shell,role,ultimate?FloorMaterial.Terminal:brace?FloorMaterial.Braced:FloorMaterial.Plaster,
                    fixture,left,deskCost,ultimate?48:cap?CampaignCoreShape.CapResistance:brace?34:i<2?10:11+Draw(4),
                    weakMask==0?0:8+Draw(4),weakMask,support,section,look,weakShift);
            }
            if(mantleVault)FoldMantle(seed,map.At(CampaignPhase.Mantle),floors);
            return TowerStack.Compose(seed,TowerRecipe.CampaignSlice,floors,TowerStack.LaneX(lanes[4]),campaign:map);
        }
        // One three-storey basalt formation: exactly 18 m of rock, but nearly two storeys
        // of open air and two close beds. Moving two existing floors changes gravity/time
        // between real contacts; the roof, outlet, sockets and Core stay at survey height.
        static void FoldMantle(uint seed,CampaignPlan.Band band,FloorModule[] floors)
        {
            static uint Mix(uint x)
            {
                unchecked{x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;return x^(x>>16);}
            }
            int first=-1;uint best=0;
            // Keep the entry/pressure chambers, structural gates and the cap untouched.
            for(int i=band.First+15;i+2<=band.Last-2;i++)
            {
                bool free=true;
                for(int n=0;n<3;n++)
                {
                    var f=floors[i+n];
                    free&=f.Material==FloorMaterial.Plaster&&!f.Supported&&f.Fixture==FloorFixture.None;
                }
                if(!free)continue;
                uint h=Mix(unchecked(seed^((uint)(i+1)*0x9e3779b9u)^0x59414e54u));
                if(first<0||h>best){first=i;best=h;}
            }
            if(first<0)return; // a future authored course may not have a safe formation
            uint draw=Mix(seed^0xb4782de3u);
            int a=13+(int)((draw>>6)%3), b=14+(int)((draw>>12)%3); // 3.25–4 m
            int high=72-a-b; // three six-metre bays, measured in quarter-metres
            int where=(int)(draw%3);
            int gap0=where==0?high:a, gap1=where==1?high:where==0?a:b;
            floors[first]=floors[first].Raised((sbyte)(24-gap0));
            floors[first+1]=floors[first+1].Raised((sbyte)(48-gap0-gap1));
        }
    }
}

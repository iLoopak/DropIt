using System;
using System.Collections.Generic;

namespace DropIt
{
    // Inert, optional substitutions for exactly one existing rear art socket.
    // No random draws are borrowed from the physical campaign generator.
    internal static class CampaignDecor
    {
        internal const string Flag="-campaignArtPilot";
        internal enum Kind { None, Office, Hotel, Home, Roots, Geode, Fossil, Basalt, Pumice, Rift }
        static readonly string[] Names={null,"DV_OfficeIsland","DV_HotelNiche","DV_HomeChaise","DV_RootUndercut",
            "DV_GeodeFins","DV_FossilSkull","DV_BasaltFan","DV_PumiceCliff","DV_LavaSlot"};
        internal static int Count=>Names.Length-1;
        internal static bool IsKnown(string name)=>Array.IndexOf(Names,name)>0;
        internal static string Name(Kind kind)=>Names[(int)kind];
        internal readonly struct Swap
        {
            public readonly Kind Type;
            public readonly float X,Y,Z,XY,Depth,Yaw;
            public bool Active=>Type!=Kind.None;
            public string Mesh=>Name(Type);
            public string OriginalUpper=>Type switch
            {
                Kind.Office=>"Office_Cabinet",Kind.Hotel=>"Hotel_Bed",Kind.Home=>"Apartment_Settee",_=>null
            };
            public Swap(Kind type,float x,float z,float xy,float depth,float yaw=0)
            {Type=type;X=x;Y=.014f;Z=z;XY=xy;Depth=depth;Yaw=yaw;}
        }

        internal static Swap Choose(TowerStack tower,int rank,bool enabled)
        {
            var plan=tower?.Campaign;
            if(!enabled||plan==null||rank<0||rank>=plan.Count||rank==plan.CoreCeiling||
                plan.IsCoreTarget(rank)||plan.Preview(rank,tower))return default;
            var phase=plan.PhaseAt(rank);
            // Preserve all transitions, existing landmark portals / dioramas,
            // the tutorial holds, and the Core regardless of support flags.
            if(rank==plan.At(phase).First||rank==plan.At(phase).Last)return default;
            uint h=Hash(tower.Seed^unchecked(((uint)rank+1)*0xf13671b3u)^0xf7df43a9u);
            if(plan.IsUpper(rank))
                return (h&1)==0?UpperPose(tower[rank].Shell,tower[rank].Style,(int)((h>>11)&1)):default;
            if(phase<CampaignPhase.Shallow||phase>CampaignPhase.Mantle||(h%3)==0)return default;
            int shell=ExistingDeepShell(tower,rank);
            Kind kind=shell switch
            {
                1=>Kind.Roots,2=>Kind.Geode,3=>Kind.Fossil,
                4=>(Kind)((int)Kind.Basalt+(int)((h>>21)%3)),_=>Kind.None
            };
            return DeepPose(kind,(int)((h>>14)&1));
        }

        // The preexisting shell selection. Art variation has no say in this
        // result, including where a mineral pocket borrows a different shell.
        internal static int ExistingDeepShell(TowerStack tower,int rank)
        {
            var layout=tower.Campaign;
            var phase=layout.PhaseAt(rank);
            int part=phase switch
            {
                CampaignPhase.Ground=>0,CampaignPhase.Shallow=>1,CampaignPhase.Cavern=>2,
                CampaignPhase.Deep=>3,CampaignPhase.Mantle=>4,CampaignPhase.Core=>5,
                _=>throw new InvalidOperationException("Unknown phase in the real campaign")
            };
            if(layout.Count>64&&tower[rank].Style==2&&rank!=layout.At(phase).Last)
            {
                if(part==1&&rank>layout.At(phase).First+4)part=2;
                else if(part==2&&rank>layout.At(phase).First+3)part=3;
                else if(part==3&&rank>layout.At(phase).First+2)part=2;
            }
            if(rank==layout.CoreCeiling)part=4; // mantle cap comes before the detached, curved core
            return part;
        }

        // Only room shells with checked alternatives are allowed. The old
        // floor fixture, its physics, the window, and background all stay.
        internal static Swap UpperPose(RoomShell kind,int layout,int side)
        {
            float d=side==0?-.035f:.035f;
            return kind switch
            {
                RoomShell.Office=>new(Kind.Office,4.27f+d,1.98f,.67f,.65f),
                RoomShell.HotelRoom when (uint)layout<2=>new(Kind.Hotel,(layout==0?2.59f:-2.59f)+d,2.01f,.75f,.70f),
                RoomShell.Apartment when (uint)layout<ApartmentSockets.LayoutCount=>new(Kind.Home,
                    ApartmentSockets.Position(layout,0).x+d,2.02f,.76f,.67f),
                _=>default
            };
        }

        internal static Swap DeepPose(Kind kind,int side)=>kind switch
        {
            Kind.Roots=>new(kind,side==0?1.22f:-1.22f,1.84f,.82f,.82f),
            Kind.Geode=>side==0?new(kind,.35f,1.73f,.82f,.82f,4f):new(kind,-.35f,1.68f,.82f,.82f,-4f),
            Kind.Fossil=>new(kind,side==0?.95f:-.95f,1.60f,.86f,.57f),
            Kind.Basalt=>side==0?new(kind,.84f,1.60f,.86f,.63f):new(kind,-.64f,1.60f,.86f,.70f),
            Kind.Pumice=>side==0?new(kind,.69f,1.60f,.86f,.57f):new(kind,-.69f,1.63f,.86f,.57f),
            Kind.Rift=>new(kind,side==0?.67f:-.67f,1.60f,.86f,.57f),
            _=>default
        };

        // Shared by import-time bounds checks and the offline FBX/room audit.
        // Never iterate this during streaming or borrow a generator draw.
        internal static IEnumerable<(Swap Move,int Layout,int Side)> Poses()
        {
            for(int side=0;side<2;side++)
            {
                yield return (UpperPose(RoomShell.Office,0,side),0,side);
                for(int i=0;i<2;i++)yield return (UpperPose(RoomShell.HotelRoom,i,side),i,side);
                for(int i=0;i<ApartmentSockets.LayoutCount;i++)yield return (UpperPose(RoomShell.Apartment,i,side),i,side);
                for(int i=(int)Kind.Roots;i<=Count;i++)yield return (DeepPose((Kind)i,side),-1,side);
            }
        }

        // A/B receipt from authoritative sweep data, not from depth labels.
        internal static ulong Signature(Fall f)
        {
            ulong h=14695981039346656037;
            void Add(ulong n)=>h=unchecked((h^n)*1099511628211);
            void Double(double v)=>Add(unchecked((ulong)BitConverter.DoubleToInt64Bits(v)));
            Add(f.Stack.Seed);Add((uint)f.Count);Add((uint)f.OpenedCount);Add((uint)f.StopFloor);
            Double(f.X);Double(f.Bottom);Double(f.Time);
            for(int i=0;i<f.Count;i++)
            {
                var a=f.Events[i];Add((uint)(a.Storey*32+(a.IsFixture?1:0)+(a.Open?2:0)+(a.Bypassed?4:0)+(a.Boosted?8:0)+(a.IsCoreTarget?16:0)));
                Double(a.Time);Double(a.X);Double(a.Speed);Double(a.Energy);Double(a.Resistance);Double(a.NominalResistance);
            }
            return h;
        }

        static uint Hash(uint x)
        {
            unchecked {x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;return x^(x>>16);}
        }
    }
}

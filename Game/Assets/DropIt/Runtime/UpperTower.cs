using System;

namespace DropIt
{
    // Authored upper-stack recipes, independent of any view or Unity component.
    // The last slab is a solid catch. Capacity remains an offline fixture.
    internal enum UpperProfile { Trial12, Capacity108, Mixed24 }

    internal static class UpperTower
    {
        public const int Revision=1;
        public const int TrialCount=12, CapacityCount=108, MixedCount=24;
        public const int MixedRevision=1;
        public static bool IsMixed(TowerStack tower)=>tower!=null&&tower.Recipe==TowerRecipe.MixedResidential
            &&tower.FloorCount==MixedCount;
        public static uint Starter(uint entropy)=>(entropy&1u)==0?41u:42u;

        // Capture from actual prefab bindings, not the theoretical AllShells.
        // Do not silently substitute an office for a bedroom.
        public static bool CanBuild(ulong rooms, bool desk, bool executiveDesk, bool conference, bool bistro,
            UpperProfile profile=UpperProfile.Trial12)
        {
            const ulong required=(1UL<<(int)RoomShell.Executive) | (1UL<<(int)RoomShell.ExecutiveKit)
                | (1UL<<(int)RoomShell.Office) | (1UL<<(int)RoomShell.Workbench)
                | (1UL<<(int)RoomShell.Dispatch) | (1UL<<(int)RoomShell.Meeting)
                | (1UL<<(int)RoomShell.CopyRoom) | (1UL<<(int)RoomShell.HotelRoom)
                | (1UL<<(int)RoomShell.Bistro) | (1UL<<(int)RoomShell.Breakfast);
            return (rooms&required)==required && desk && executiveDesk && conference && bistro &&
                (profile!=UpperProfile.Mixed24||TowerStack.Has(rooms,RoomShell.Apartment));
        }

        // Separate structural, occupancy and furnishing streams. Cosmetic choices
        // continue to come from TowerStack.Dressing(absoluteStorey).
        struct Rng
        {
            uint state;
            public Rng(uint seed) { state=seed; }
            public int Draw(int n)
            {
                uint x=unchecked(state+=0x9e3779b9u);
                x=unchecked((x^(x>>16))*0x7feb352du);
                x=unchecked((x^(x>>15))*0x846ca68bu);
                return (int)((x^(x>>16))%(uint)n);
            }
            public bool Coin()=>Draw(2)==1;
        }

        public static TowerStack Compose(uint seed, UpperProfile profile, ulong rooms,
            bool desk, bool executiveDesk, bool conference, bool bistro)
        {
            if(!CanBuild(rooms,desk,executiveDesk,conference,bistro,profile))
                throw new InvalidOperationException("The upper mixed recipe needs all verified room and fixture packs.");
            bool mixed=profile==UpperProfile.Mixed24;
            int count=mixed?MixedCount:profile==UpperProfile.Trial12?TrialCount:
                      profile==UpperProfile.Capacity108?CapacityCount:
                      throw new ArgumentOutOfRangeException(nameof(profile));

            var tenant=new Rng(seed^0xde2c946bu);
            var structure=new Rng(seed^0x7051790bu);
            var fittings=new Rng(seed^0x9014ce4du);
            var modules=new FloorModule[count];

            // Retire one of the five *fixed* aim lanes at each gate. Unlike an
            // independently rolled seam per slab, at least one straight route
            // survives. The guide can read actual masks before release.
            var lanes=new[]{0,1,2,3,4};
            for(int i=lanes.Length-1;i>0;i--)
            {
                int j=structure.Draw(i+1);
                int old=lanes[i];lanes[i]=lanes[j];lanes[j]=old;
            }
            int[] gates=mixed?new[]{2+structure.Draw(2),7+structure.Draw(3),13+structure.Draw(3),19+structure.Draw(3)}:
                profile==UpperProfile.Trial12?
                new[]{2+structure.Draw(2),4+structure.Draw(2),6+structure.Draw(2),9+structure.Draw(2)}:
                new[]{2+structure.Draw(2),30+structure.Draw(7),62+structure.Draw(7),94+structure.Draw(7)};
            int cursor=0,retired=0,survivors=(1<<TowerStack.Lanes)-1;
            void Append(RoomShell shell,FloorRole role,FloorFixture fixture=FloorFixture.None,
                FloorSection section=FloorSection.None,byte style=0)
            {
                int i=cursor++;
                bool terminal=i==count-1;
                bool gate=retired<gates.Length && i==gates[retired];
                if(gate)survivors&=~(1<<lanes[retired++]);
                int mask=terminal||i<2?0:gate?survivors:1<<structure.Draw(TowerStack.Lanes);
                int support=-1;
                if(!terminal && retired>0)
                {
                    int lane=lanes[structure.Draw(retired)];
                    // Keep the first retirement lane chargeable. A support would
                    // demand >=45, above even a 1.30 x 32 boost. No support
                    // until at least two lanes have been retired.
                    if(retired>1&&(mask&(1<<lane))==0)support=lane;
                }
                // Costs on the protected corridor are <=14 + 3.5 < g*spacing.
                // All gate strong sections exceed 8^2/2. Last slab has no
                // fixture, support or seam and cannot open, even at 1.3x.
                int strong=terminal?48:gate?33+structure.Draw(3):12+structure.Draw(3);
                int weak=mask==0?0:9+structure.Draw(3);
                double x=fixture==FloorFixture.None?0:(fittings.Draw(3)-1)*
                    (fixture==FloorFixture.ExecutiveDesk?.52:1.20);
                double cost=fixture==FloorFixture.None?0:2+.5*fittings.Draw(4);
                // Guarantee the first gate is a real manual charge opportunity.
                // Two opening costs <=12.5 leave >=11 energy. Even after the
                // next fixture: E >=25.5 > 33/1.30, but E <=32 < 33 unassisted.
                if(i<2){strong=10;cost=Math.Min(2.5,cost);}
                if(i==gates[0])strong=33;
                modules[i]=new FloorModule(shell,role,terminal?FloorMaterial.Terminal:
                    gate?FloorMaterial.Braced:FloorMaterial.Plaster,fixture,x,cost,strong,weak,mask,support,section,style);
            }

            // More spacious zones using the actual kits. Nothing below is a
            // pre-shaped tower scene: sizes and order are selected in the grammar.
            if(mixed)
            {
                ComposeMixed(ref tenant,Append);
                if(cursor!=count||retired!=gates.Length)throw new InvalidOperationException("Bad mixed cluster budget.");
                return TowerStack.Compose(seed,TowerRecipe.MixedResidential,modules,TowerStack.LaneX(lanes[4]));
            }

            // Cluster grammar: five business bays, three hospitality bays,
            // three event/service bays. Seats and fixtures are independent
            // of district order; a single sweep never resolves two furniture
            // contacts in a bay. Only real FBX-backed roles are emitted.
            bool hotelFirst=tenant.Coin(), startHotel=hotelFirst;
            int trios=profile==UpperProfile.Trial12?1:10;
            for(int area=0;area<trios;area++)
            {
                bool full=profile==UpperProfile.Trial12 || area<trios-1;
                bool eventInMiddle=full&&tenant.Coin();
                bool readingRoom=tenant.Coin(), dispatch=tenant.Coin();

                void Business()
                {
                    Append(readingRoom?RoomShell.ExecutiveKit:RoomShell.Executive,
                        FloorRole.Leadership,FloorFixture.ExecutiveDesk);
                    int meeting=tenant.Draw(3);
                    bool workshop=tenant.Coin(), table=fittings.Coin();
                    for(int i=0;i<3;i++)
                    {
                        if(i==meeting)Append(RoomShell.Meeting,FloorRole.Meeting,FloorFixture.Conference);
                        else
                        {
                            Append(workshop?RoomShell.Workbench:RoomShell.Office,
                                FloorRole.Workplace,table?FloorFixture.Desk:FloorFixture.None);
                            workshop=!workshop;table=!table;
                        }
                    }
                    Append(dispatch?RoomShell.Dispatch:RoomShell.CopyRoom,FloorRole.Service);
                }
                void Stay()
                {
                    Append(readingRoom?RoomShell.Executive:RoomShell.ExecutiveKit,
                        FloorRole.Lounge,FloorFixture.ExecutiveDesk);
                    Append(RoomShell.HotelRoom,FloorRole.Guest);
                    Append(RoomShell.Breakfast,FloorRole.Dining,FloorFixture.Bistro);
                }
                void Events()
                {
                    RoomShell kitchen=dispatch?RoomShell.CopyRoom:RoomShell.Dispatch;
                    Append(RoomShell.Meeting,FloorRole.Meeting,FloorFixture.Conference);
                    bool first=tenant.Coin();
                    if(first)Append(kitchen,FloorRole.Service);
                    Append(RoomShell.Bistro,FloorRole.Dining,FloorFixture.Bistro);
                    if(!first)Append(kitchen,FloorRole.Service);
                }
                if(startHotel)Stay();else Business();
                if(eventInMiddle)Events();
                if(startHotel)Business();else Stay();
                if(full&&!eventInMiddle)Events();
                // Do not repeat a business or hotel block across a boundary.
                if(!eventInMiddle)startHotel=tenant.Coin();
            }
            // Same receiving space as Wave 0.7; not a new lobby model.
            Append(RoomShell.Meeting,FloorRole.Arrival);
            if(cursor!=count||retired!=gates.Length)
                throw new InvalidOperationException("Bad cluster budget.");
            return TowerStack.Compose(seed,hotelFirst?TowerRecipe.HotelLed:TowerRecipe.OfficeLed,
                modules,TowerStack.LaneX(lanes[4]));
        }
        static void ComposeMixed(ref Rng source,Action<RoomShell,FloorRole,FloorFixture,FloorSection,byte> append)
        {
            var rng=source;
            int office=6+rng.Draw(2), hotel=12-office, homes=4+rng.Draw(2), events=9-homes;
            bool hotelFirst=rng.Coin(), reading=rng.Coin(), dispatch=rng.Coin();
            var leadership=reading?RoomShell.ExecutiveKit:RoomShell.Executive;
            var lounge=reading?RoomShell.Executive:RoomShell.ExecutiveKit;
            void Emit(RoomShell shell,FloorRole role,FloorSection section,FloorFixture fixture=FloorFixture.None,byte style=0)
                =>append(shell,role,fixture,section,style);
            void Business()
            {
                const FloorSection zone=FloorSection.Business;
                Emit(leadership,FloorRole.Leadership,zone,FloorFixture.ExecutiveDesk);
                int meeting=rng.Draw(3);
                bool bench=rng.Coin(), deskFirst=rng.Coin();
                for(int i=0;i<3;i++)
                {
                    if(i==meeting)Emit(RoomShell.Meeting,FloorRole.Meeting,zone,FloorFixture.Conference);
                    else
                    {
                        Emit(bench?RoomShell.Workbench:RoomShell.Office,FloorRole.Workplace,zone,
                            deskFirst?FloorFixture.Desk:FloorFixture.None);
                        bench=!bench;deskFirst=!deskFirst;
                    }
                }
                Emit(dispatch?RoomShell.Dispatch:RoomShell.CopyRoom,FloorRole.Service,zone);
                if(office==7)Emit(rng.Coin()?RoomShell.Office:RoomShell.Workbench,FloorRole.Workplace,zone);
                Emit(dispatch?RoomShell.CopyRoom:RoomShell.Dispatch,FloorRole.Service,zone);
            }
            void Hotel()
            {
                const FloorSection zone=FloorSection.Hospitality;
                Emit(lounge,FloorRole.Lounge,zone,FloorFixture.ExecutiveDesk);
                int king=rng.Draw(2);
                for(int i=1;i<hotel-2;i++)
                    Emit(RoomShell.HotelRoom,FloorRole.Guest,zone,style:(byte)((king+i)%2));
                Emit(RoomShell.Breakfast,FloorRole.Dining,zone,FloorFixture.Bistro);
                Emit(rng.Coin()?RoomShell.Meeting:RoomShell.CopyRoom,FloorRole.Service,zone);
            }
            if(hotelFirst){Hotel();Business();}else{Business();Hotel();}
            int living=rng.Draw(ApartmentSockets.LayoutCount), spin=rng.Coin()?1:ApartmentSockets.LayoutCount-1;
            int common=1+rng.Draw(homes-2);
            for(int i=0;i<homes;i++)
            {
                if(i==common)Emit(lounge,FloorRole.Lounge,FloorSection.Homes);
                else
                {
                    Emit(RoomShell.Apartment,FloorRole.Residential,FloorSection.Homes,style:(byte)living);
                    living=(living+spin)%ApartmentSockets.LayoutCount;
                }
            }

            const FloorSection venue=FloorSection.Events;
            bool barFirst=rng.Coin();
            Emit(barFirst?RoomShell.Bistro:RoomShell.Meeting,barFirst?FloorRole.Dining:FloorRole.Meeting,venue,
                barFirst?FloorFixture.Bistro:FloorFixture.Conference);
            Emit(RoomShell.CopyRoom,FloorRole.Service,venue);
            Emit(barFirst?RoomShell.Meeting:RoomShell.Bistro,barFirst?FloorRole.Meeting:FloorRole.Dining,venue,
                barFirst?FloorFixture.Conference:FloorFixture.Bistro);
            if(events==5)Emit(RoomShell.Breakfast,FloorRole.Dining,venue,FloorFixture.Bistro);
            Emit(RoomShell.Dispatch,FloorRole.Service,venue);
            Emit(rng.Coin()?RoomShell.Office:RoomShell.Workbench,FloorRole.Workplace,FloorSection.Service,FloorFixture.Desk);
            Emit(RoomShell.CopyRoom,FloorRole.Service,FloorSection.Service);
            Emit(RoomShell.Meeting,FloorRole.Arrival,FloorSection.Catch);
        }
    }

    // New Layout, not Retry. Explicit proofs remain addressable by revision,
    // profile and seed. Never make a one-pixel dressing change a new route.
    internal sealed class UpperDeck
    {
        readonly UpperProfile profile;
        readonly ulong rooms;
        readonly ulong[] recent=new ulong[4];
        uint state;
        int filled;
        ulong previousSequence;

        public UpperDeck(uint entropy,UpperProfile profile,ulong rooms,
            bool desk,bool executiveDesk,bool conference,bool bistro)
        {
            if(!UpperTower.CanBuild(rooms,desk,executiveDesk,conference,bistro,profile))
                throw new InvalidOperationException("Mixed upper tower pack unavailable.");
            this.profile=profile;this.rooms=rooms;state=entropy;
        }
        TowerStack FromSeed(uint seed)=>UpperTower.Compose(seed,profile,rooms,true,true,true,true);
        public TowerStack First(uint seed)
        {
            if(filled!=0)throw new InvalidOperationException("Already initialized.");
            return Remember(FromSeed(seed));
        }
        public TowerStack Next()
        {
            for(int i=0;i<32;i++)
            {
                state=unchecked(state*1664525u+1013904223u);
                var candidate=FromSeed(state);
                if(Array.IndexOf(recent,candidate.RouteKey)<0 && candidate.SequenceKey!=previousSequence)
                    return Remember(candidate);
            }
            throw new InvalidOperationException("No fresh route found in the candidate budget.");
        }
        TowerStack Remember(TowerStack stack)
        {
            recent[filled%recent.Length]=stack.RouteKey;
            filled++;
            previousSequence=stack.SequenceKey;
            return stack;
        }
    }

    // Global data indices are never recycled. Only render anchors wrap. Feed
    // Sync from Contact *and* Draw so a hitch cannot miss an in-between strike.
    internal sealed class UpperWindow
    {
        public const int Trail=3, Lead=3, Slots=Trail+1+Lead, StreamTrail=4, StreamLead=2;
        readonly int trail,lead;
        public UpperWindow(bool preserveTravelingDebris=false)
        {
            trail=preserveTravelingDebris?StreamTrail:Trail;
            lead=preserveTravelingDebris?StreamLead:Lead;
        }
        // A pair of close beds can expose the next room at the bottom of the lens.
        // Keep four old anchors for two-storey debris. Only the folded course
        // prewarms an eighth anchor and only binds it near a close pair.
        public static int StreamSlots(TowerStack plan)=>Slots+(plan?.HasUnevenBeds==true?1:0);
        int capacity=Slots,extra;
        static int ExtraLead(int cursor,TowerStack plan)=>plan?.HasUnevenBeds==true&&
            cursor+StreamLead<plan.FloorCount&&plan.BedY(cursor)-plan.BedY(cursor+StreamLead)<10.5?1:0;
        public static (int first,int last) StreamRange(int cursor,int count,TowerStack plan=null)
        {
            return (Math.Max(0,cursor-StreamTrail),Math.Min(count-1,cursor+StreamLead+ExtraLead(cursor,plan)));
        }
        public readonly struct Binding
        {
            internal readonly UpperWindow Owner;
            internal readonly ulong Attempt;
            public readonly int Storey, Slot;
            public readonly double SlabY;
            public int DepthMm=>(int)Math.Round(Fall.DepthAt(SlabY)*1000);
            internal Binding(UpperWindow owner,ulong attempt,int storey)
            { Owner=owner;Attempt=attempt;Storey=storey;Slot=storey%owner.capacity;SlabY=owner.Plan.BedY(storey); }
        }

        public TowerStack Plan {get; private set;}
        public int Cursor {get; private set;}
        public int First=>Math.Max(0,Cursor-trail);
        public int Last=>Plan==null?-1:Math.Min(Plan.LowestAuthoredFloor,Cursor+lead+extra);
        public int Active=>Last-First+1;
        ulong attempt;
        public void Begin(TowerStack stack)
        {
            Plan=stack??throw new ArgumentNullException(nameof(stack));
            Cursor=0;capacity=lead==StreamLead?StreamSlots(Plan):Slots;
            extra=capacity>Slots?ExtraLead(0,Plan):0;
            checked { attempt++; }
        }
        public void Sync(Fall simulation)
        {
            if(simulation==null||Plan==null||!ReferenceEquals(Plan,simulation.Stack)||simulation.OpenedCount<Cursor)
                throw new InvalidOperationException("Begin a new window for every reset, retry or new layout.");
            if(Cursor==simulation.OpenedCount)return;
            Cursor=simulation.OpenedCount;
            extra=capacity>Slots?ExtraLead(Cursor,Plan):0;
        }
        public int SlotFor(int storey)=>storey>=First&&storey<=Last?storey%capacity:-1;
        public bool TryRead(int slot,out Binding row)
        {
            row=default;
            if(slot<0||slot>=capacity)return false;
            int storey=First+((slot-First%capacity+capacity)%capacity);
            if(storey>Last)return false;
            row=new Binding(this,attempt,storey);
            return true;
        }
        public bool Current(Binding row)=>ReferenceEquals(this,row.Owner)&&row.Attempt==attempt
            &&SlotFor(row.Storey)==row.Slot;
    }
}

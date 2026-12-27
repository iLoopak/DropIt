using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DropIt
{
    internal sealed class StreamedCutaway
    {
        sealed class Frame
        {
            public readonly Bay Bay;
            public UpperWindow.Binding Binding;
            public StreamedRoom Room;
            public StackFixture Fixture;
            public readonly CampaignRoomFrame Campaign;
            public bool Bound=>Binding.Owner!=null;
            public Frame(Bay bay,bool campaign)
            {
                Bay=bay;
                if(campaign)Campaign=new CampaignRoomFrame(bay.Anchor);
            }
        }

        readonly DropGame art;
        readonly Transform reserve;
        readonly UpperWindow window=new UpperWindow(true);
        readonly Frame[] frames;
        readonly StreamedRoom[,] rooms;
        readonly StackFixture[,] fixtures;
        internal bool CanHost(TowerStack plan)=>frames.Length>=UpperWindow.StreamSlots(plan);
        readonly int[] warmShells=new int[UpperPoolDemand.Kinds], warmFixtures=new int[UpperPoolDemand.Fixtures];
        readonly int[] neededShells=new int[UpperPoolDemand.Kinds], neededFixtures=new int[UpperPoolDemand.Fixtures];
        public int NumShells {get; private set;}
        public int NumFixtures {get; private set;}
        public int Bindings {get; private set;}
        public int Active
        {
            get
            {
                int count=0;
                foreach(var frame in frames)
                    if(frame.Bound&&frame.Bay.Anchor.gameObject.activeInHierarchy)count++;
                return count;
            }
        }
        public int CampaignParts
        {
            get
            {
                int n=0;
                foreach(var frame in frames)n+=frame.Campaign?.ActiveParts??0;
                return n;
            }
        }
        public int First=>window.First;
        public int Last=>window.Last;
        // The rehearsal is allowed to borrow prefabs but never the mutable
        // live campaign art plan or its phase placement bindings.
        readonly CampaignArt campaignModels;
        readonly PetrifiedSeaView petrifiedSea;
        readonly MantleContactView[] mantleViews;
        readonly Mesh mantleMesh;
        RootShelfView.Kit rootShelfKit;
        MantleContactPreview mantleContact;

        readonly CampaignArt.Piece[][] breakables,domestic,archives;
        internal CampaignSmash Smash {get; private set;}
        internal CampaignSmash Kitchen {get; private set;}
        readonly CampaignArt.PlantKit plantKit;
        internal PlantSmashRoster Plant {get; private set;}
        internal bool CheckPlantSmash(int rank,out int pieces)
        {
            pieces=0;
            return Plant?.At(rank).Rank==rank&&window.SlotFor(rank)>=0&&
                At(rank).Campaign.VerifyPlant(plantKit,Plant.At(rank),Plant.HitAt(rank),out pieces);
        }
        readonly CampaignArt.HotelKit hotelKit;
        internal HotelSmashRoster Hotel {get; private set;}
        internal bool CheckHotelSmash(int rank,out int pieces)
        {
            pieces=0;
            return Hotel?.At(rank).Rank==rank&&window.SlotFor(rank)>=0&&
                At(rank).Campaign.VerifyHotel(hotelKit,Hotel.HitAt(rank),campaignModels.At(rank),out pieces);
        }
        internal bool HotelFurnishingsAt(int rank)
        {
            if(window.SlotFor(rank)<0||window.Plan[rank].Shell!=RoomShell.HotelRoom)return false;
            return At(rank).Room?.GuestFurnishings(campaignModels?.UpperOriginal(rank)=="Hotel_Bed")==true;
        }
        readonly CampaignArt.Piece[][] caveKits,fossilKits;
        readonly bool caveAccent,fossilAccent;
        internal CaveSmashRoster Fossil {get; private set;}
        internal CaveSmashRoster Cave {get; private set;}
        internal bool CaveStockAt(int rank)=>campaignModels!=null&&window.SlotFor(rank)>=0&&
            At(rank).Campaign.CaveStock(campaignModels.At(rank));
        internal bool CheckCaveSmash(int rank,out int pieces,bool fossil=false)
        {
            pieces=0;
            var observer=fossil?Fossil:Cave;
            return observer?.At(rank).Rank==rank&&window.SlotFor(rank)>=0&&
                At(rank).Campaign.VerifyCave(fossil?fossilKits:caveKits,observer.HitAt(rank),campaignModels.At(rank),out pieces);
        }
        readonly CampaignArt.Piece[][] clericalKits;
        internal ClericalSmashRoster Clerical {get; private set;}
        internal bool ClericalStockAt(int rank)
        {
            if(window.SlotFor(rank)<0)return false;
            var f=At(rank);var shell=window.Plan[rank].Shell;
            return (shell==RoomShell.Dispatch||shell==RoomShell.CopyRoom)&&f.Fixture==null&&
                f.Room!=null&&f.Room.ClericalStockPresent();
        }
        internal bool CheckClericalSmash(int rank,out int pieces)
        {
            pieces=0;
            return Clerical?.At(rank).Rank==rank&&ClericalStockAt(rank)&&
                At(rank).Campaign.VerifyClerical(clericalKits,Clerical.HitAt(rank),out pieces);
        }
        readonly CampaignArt.Piece[][] garageKits;
        internal GarageSmashRoster Garage {get; private set;}
        internal bool CheckGarageSmash(int rank,out int pieces)
        {
            pieces=0;
            return Garage?.At(rank).Rank==rank&&window.SlotFor(rank)>=0&&
                At(rank).Campaign.VerifyGarage(garageKits,Garage.At(rank),Garage.HitAt(rank),campaignModels.At(rank),out pieces);
        }
        internal ArchiveSmashRoster Archive {get; private set;}
        internal bool CheckArchiveSmash(int rank,out int pieces)
        {
            pieces=0;
            return Archive?.At(rank).Rank==rank&&window.SlotFor(rank)>=0&&
                At(rank).Campaign.VerifyArchiveSmash(archives,Archive.HitAt(rank),out pieces);
        }
        internal bool CheckApartmentSmash(int rank,out int pieces)
        {
            pieces=0;
            return Kitchen?.ResidentialAt(rank).Rank==rank&&window.SlotFor(rank)>=0&&
                At(rank).Campaign.VerifyApartmentSmash(domestic,Kitchen,rank,out pieces);
        }
        internal bool CheckSmash(out int pieces,bool home=false)
        {
            pieces=0;
            var sweep=home?Kitchen:Smash;
            return sweep!=null&&sweep.Layout.Rank>=0&&window.SlotFor(sweep.Layout.Rank)>=0&&
                At(sweep.Layout.Rank).Campaign.VerifySmash(home?domestic:breakables,sweep,out pieces);
        }
        public StreamedCutaway(DropGame art,Transform parent,TowerStack plan,bool isolatedPractice=false)
        {
            this.art=art;
            int capacity=UpperWindow.StreamSlots(plan);
            frames=new Frame[capacity];
            rooms=new StreamedRoom[UpperPoolDemand.Kinds,capacity];
            fixtures=new StackFixture[UpperPoolDemand.Fixtures,capacity];
            campaignModels=isolatedPractice?null:art.CampaignModels;
            if(campaignModels!=null&&art.CampaignPilot&&!art.CampaignMicro&&
                Array.IndexOf(Environment.GetCommandLineArgs(),CampaignSmash.Flag)>=0)
            {
                breakables=CampaignArt.DeepContact(Resources.Load<GameObject>(
                    CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.DeepContactPack));
                if(breakables==null)Debug.LogWarning("DROPIT SMASH no valid fossil pack; no deep targets armed.");
                domestic=CampaignArt.HomeContact(
                    Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.HomeLaundry),
                    Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.HomeDishes));
                if(domestic==null)Debug.LogWarning("DROPIT SMASH no valid domestic pair; apartments unchanged.");
                if(!art.DeveloperMass)
                {
                    plantKit=CampaignArt.PlantContact(
                        Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.ArchiveCase),
                        Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.PlantService));
                    if(plantKit==null)Debug.LogWarning("DROPIT SMASH no valid service pair; Plant unchanged.");
                    archives=CampaignArt.ArchiveContact(
                        Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.ArchiveCase),
                        Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.ArchiveRack));
                    if(archives==null)Debug.LogWarning("DROPIT SMASH no valid archive pair; archive unchanged.");
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),HotelSmashRoster.Flag)>=0)
                    {
                        hotelKit=CampaignArt.HotelContact(Resources.Load<GameObject>(
                            CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.HotelService));
                        if(hotelKit==null)Debug.LogWarning("DROPIT SMASH no valid hotel service pair; guest rooms unchanged.");
                    }
                }
            }
            if(campaignModels!=null&&art.CampaignPilot&&!art.CampaignMicro&&!art.DeveloperMass&&
                Array.IndexOf(Environment.GetCommandLineArgs(),GarageSmashRoster.Flag)>=0)
            {
                garageKits=CampaignArt.GarageContact(Resources.Load<GameObject>(
                    CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.GaragePair));
                if(garageKits==null)Debug.LogWarning("DROPIT GARAGE CONTACT no valid kit; original garage unchanged.");
            }
            if(campaignModels!=null&&art.CampaignPilot&&!art.CampaignMicro&&!art.DeveloperMass&&
                Array.IndexOf(Environment.GetCommandLineArgs(),ClericalSmashRoster.Flag)>=0)
            {
                clericalKits=CampaignArt.ClericalContact(Resources.Load<GameObject>(
                    CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.ClericalPair));
                if(clericalKits==null)Debug.LogWarning("DROPIT CLERICAL CONTACT no valid kit; original office unchanged.");
            }
            bool explicitCave=Array.IndexOf(Environment.GetCommandLineArgs(),CaveSmashRoster.Flag)>=0;
            bool explicitFossil=Array.IndexOf(Environment.GetCommandLineArgs(),CaveSmashRoster.FossilFlag)>=0;
            caveAccent=art.NaturalGeology&&!explicitCave;
            fossilAccent=art.NaturalGeology&&!explicitFossil;
            if(campaignModels!=null&&art.NaturalGeology&&!explicitCave&&!explicitFossil)petrifiedSea=new PetrifiedSeaView(parent,campaignModels.SeaStone);
            if(campaignModels!=null&&art.CampaignPilot&&!art.CampaignMicro&&!art.DeveloperMass&&
                (explicitCave||caveAccent))
            {
                caveKits=CampaignArt.CaveContact(Resources.Load<GameObject>(
                    CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.CavePair));
                if(caveKits==null)Debug.LogWarning("DROPIT CAVE CONTACT no valid kit; original cave unchanged.");
            }
            if(campaignModels!=null&&art.CampaignPilot&&!art.CampaignMicro&&!art.DeveloperMass&&
                (explicitFossil||fossilAccent))
            {
                fossilKits=CampaignArt.CaveContact(Resources.Load<GameObject>(
                    CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.FossilPair),true);
                if(fossilKits==null)Debug.LogWarning("DROPIT FOSSIL CONTACT no valid kit; original fossil room unchanged.");
            }
            reserve=new GameObject("Hidden shell and fixture stock").transform;
            reserve.SetParent(parent,false);reserve.gameObject.SetActive(false);
            if(campaignModels!=null&&art.MantleContactEnabled)
            {
                mantleMesh=MantleContactView.CreateMesh();
                mantleViews=new[]{new MantleContactView(reserve,mantleMesh,art.cream,art.orange),
                    new MantleContactView(reserve,mantleMesh,art.cream,art.orange)};
            }

            for(int i=0;i<frames.Length;i++)frames[i]=new Frame(new Bay(art,i,parent),campaignModels!=null);
            frames[0].Bay.PrepareSea(petrifiedSea);
        }
        public void Begin(Fall simulation)
        {
            foreach(var frame in frames)Unbind(frame);
            if(mantleViews!=null)
            {
                if(mantleContact==null)mantleContact=new MantleContactPreview(simulation);
                else mantleContact.Begin();
            }

            if(breakables!=null)
            {
                if(Smash==null)Smash=new CampaignSmash(simulation);
                else Smash.Begin();
            }
            if(domestic!=null)
            {
                if(Kitchen==null)Kitchen=new CampaignSmash(simulation,home:true,
                    residential:Array.IndexOf(Environment.GetCommandLineArgs(),CampaignSmash.ResidentialFlag)>=0);
                else Kitchen.Begin();
            }
            if(plantKit!=null)
            {
                if(Plant==null)Plant=new PlantSmashRoster(simulation);
                else Plant.Begin();
            }
            if(hotelKit!=null)
            {
                if(Hotel==null)Hotel=new HotelSmashRoster(simulation);
                else Hotel.Begin();
            }
            if(archives!=null)
            {
                if(Archive==null)Archive=new ArchiveSmashRoster(simulation);
                else Archive.Begin();
            }
            if(garageKits!=null)
            {
                if(Garage==null)Garage=new GarageSmashRoster(simulation);
                else Garage.Begin();
            }
            if(clericalKits!=null)
            {
                if(Clerical==null)Clerical=new ClericalSmashRoster(simulation);
                else Clerical.Begin();
            }
            if(caveKits!=null)
            {
                if(Cave==null)Cave=new CaveSmashRoster(simulation,accent:caveAccent);
                else Cave.Begin();
            }
            if(fossilKits!=null)
            {
                if(Fossil==null)Fossil=new CaveSmashRoster(simulation,true,fossilAccent);
                else Fossil.Begin();
            }
            if(!ReferenceEquals(window.Plan,simulation.Stack))
            {
                if(simulation.Stack?.Campaign!=null)campaignModels?.Plan(simulation.Stack);
                Warm(simulation.Stack);
            }
            petrifiedSea?.Begin(simulation.Stack);
            window.Begin(simulation.Stack);
            Bindings=0;
            Sync(simulation);
        }
        void Warm(TowerStack tower)
        {
            UpperPoolDemand.Read(tower,neededShells,neededFixtures);
            for(int i=0;i<warmShells.Length;i++)neededShells[i]=Math.Max(neededShells[i],warmShells[i]);
            for(int i=0;i<warmFixtures.Length;i++)neededFixtures[i]=Math.Max(neededFixtures[i],warmFixtures[i]);
            UpperPoolDemand.Validate(neededShells,neededFixtures);
            for(int i=0;i<neededShells.Length;i++)
                while(warmShells[i]<neededShells[i])
                {
                    rooms[i,warmShells[i]++]=new StreamedRoom(art,(RoomShell)i,reserve,campaignModels);
                    NumShells++;
                }
            for(int i=1;i<neededFixtures.Length;i++)
                while(warmFixtures[i]<neededFixtures[i])
                {
                    if((FloorFixture)i==FloorFixture.RootShelf&&rootShelfKit==null)rootShelfKit=new RootShelfView.Kit(art.cream);
                    fixtures[i,warmFixtures[i]++]=new StackFixture(art,reserve,0,
                        new FloorModule(default,default,default,(FloorFixture)i,0,0,0,0,0,-1),rootShelfKit);
                    NumFixtures++;
                }
        }
        void Unbind(Frame frame)
        {
            if(!frame.Bound)return;
            frame.Bay.Anchor.gameObject.SetActive(false);
            if(mantleViews!=null)
                foreach(var view in mantleViews)view.Unbind(frame.Binding.Storey,reserve);

            frame.Room?.Park(reserve);
            frame.Campaign?.Hide();
            if(frame.Fixture!=null)frame.Fixture.Anchor.SetParent(reserve,false);
            frame.Binding=default;frame.Room=null;frame.Fixture=null;
        }
        // The real roof of the new building is its first receiving slab.
        // Never show the old source's skipped rooms as extra floors above
        // that roof during the origin rebase. Keep pooled identities,
        // contacts, breakable deck and all saved state exactly as they are.
        int lastExcursionDoor=-1,lastExcursionRoof=-1;
        internal void PresentExcursion(Fall simulation)
        {
            int door=ExcursionPilot.CutawayDoor(simulation),roof=ExcursionPilot.CutawayRoof(simulation);
            if(door<0&&roof<0&&lastExcursionDoor<0&&lastExcursionRoof<0)return;
            foreach(var frame in frames)
            {
                if(!frame.Bound)continue;
                int rank=frame.Binding.Storey;
                bool bay=ExcursionPilot.BayVisible(simulation,rank);
                if(frame.Bay.Anchor.gameObject.activeSelf!=bay)frame.Bay.Anchor.gameObject.SetActive(bay);
                if(rank==door||rank==roof||rank==lastExcursionDoor||rank==lastExcursionRoof)
                {
                    bool room=ExcursionPilot.RoomVisible(simulation,rank);
                    if(frame.Room!=null&&frame.Room.Anchor.gameObject.activeSelf!=room)frame.Room.Anchor.gameObject.SetActive(room);
                    frame.Campaign?.ExcursionVisible(room);
                }
            }
            lastExcursionDoor=door;lastExcursionRoof=roof;
        }
        public void Sync(Fall simulation)
        {
            int cursor=window.Cursor;
            window.Sync(simulation);
            petrifiedSea?.Sync(window.First,window.Last);
            if(cursor==window.Cursor&&frames[window.SlotFor(window.First)].Bound)return;
            // Release every retired shell/fixture before claiming any incoming
            // ones. This is what makes a per-type peak *simultaneous* bound valid.
            for(int slot=0;slot<frames.Length;slot++)
                if(!window.Current(frames[slot].Binding))Unbind(frames[slot]);
            for(int slot=0;slot<frames.Length;slot++)
            {
                var frame=frames[slot];
                if(frame.Bound||!window.TryRead(slot,out var row))continue;
                var floor=window.Plan[row.Storey];
                frame.Binding=row;
                var practice=window.Plan.Fork;
                bool target=window.Plan.Campaign?.IsCoreTarget(row.Storey)==true;
                bool visibleBrace=simulation.LaunchRank>0&&row.Storey==simulation.LaunchRank||
                    practice.Enabled&&row.Storey==practice.Gate||
                    window.Plan.Recipe==TowerRecipe.CampaignRelay&&floor.Material==FloorMaterial.Braced||
                    window.Plan.IsServiceShortPractice&&row.Storey==Fall.ServicePracticeSession.Brace;
                frame.Bay.Bind(row.Storey,floor,visibleBrace?art.cream:null,hideSlab:target,sea:petrifiedSea?.Covers(row.Storey)==true?petrifiedSea:null);
                if(frame.Campaign!=null&&window.Plan.Campaign!=null&&!window.Plan.Campaign.IsUpper(row.Storey))
                {
                    frame.Campaign.Bind(campaignModels.At(row.Storey),window.Plan.BayHeight(row.Storey));
                    campaignModels.ReportDecorBind(row.Storey,frame.Campaign);
                }
                else
                {
                    var media=frame.Campaign!=null&&window.Plan.Campaign!=null?campaignModels.OfficeAt(row.Storey):null;
                    int shell=(int)floor.Shell;
                    for(int i=0;i<warmShells[shell];i++)
                    {
                        var candidate=rooms[shell,i];
                        if(candidate.Anchor.parent!=reserve)continue;
                        frame.Room=candidate;
                        candidate.Bind(frame.Bay.Anchor,floor,window.Plan.Dressing(row.Storey),media!=null);
                        break;
                    }
                    if(frame.Room==null)throw new InvalidOperationException("No pooled shell for visible storey.");
                    // The single existing render slot is repurposed; the real
                    // impact fixture and stock shell stay as they were.
                    var original=frame.Campaign!=null&&window.Plan.Campaign!=null?campaignModels.UpperOriginal(row.Storey):null;
                    if(media!=null&&frame.Room.MediaLive)frame.Campaign.Bind(media.Stills);
                    else if(original!=null&&frame.Room.TryReplaceRearProp(original))
                    {
                        frame.Campaign.Bind(campaignModels.At(row.Storey));
                        campaignModels.ReportDecorBind(row.Storey,frame.Campaign);
                    }
                    if(window.Plan.Campaign!=null)campaignModels?.ReportOffice(row.Storey,frame.Room,frame.Campaign);
                }
                int kind=(int)floor.Fixture;
                // This opt-in displays its actual desk-sweep contact with a
                // mounted cart, never a duplicate stock desk behind it.
                bool upperCart=window.Plan.Recipe==TowerRecipe.UpperRoutesTrial&&row.Storey==UpperMilestoneRoutes.Cart;
                if(kind!=0&&!upperCart)
                {
                    for(int i=0;i<warmFixtures[kind];i++)
                    {
                        var candidate=fixtures[kind,i];
                        if(candidate.Anchor.parent!=reserve)continue;
                        frame.Fixture=candidate;
                        candidate.Anchor.SetParent(frame.Bay.Anchor,false);
                        candidate.Bind(row.Storey,floor);
                        break;
                    }
                    if(frame.Fixture==null)throw new InvalidOperationException("No pooled fixture for visible storey.");
                }
                if(Smash?.Layout.Rank==row.Storey)
                    frame.Campaign.BindSmash(breakables,Smash.Layout);
                if(Kitchen?.Layout.Rank==row.Storey)
                {
                    // A plain upper shell does not activate the campaign
                    // extras frame. Reset reused slots before binding either.
                    if(frame.Campaign.ActiveParts!=0)throw new InvalidOperationException("Occupied domestic bay.");
                    frame.Campaign.Bind(Array.Empty<CampaignArt.Mounted>());
                    frame.Campaign.BindSmash(domestic,Kitchen.Layout);
                }
                var plant=Plant?.At(row.Storey)??default;
                if(plant.Rank==row.Storey&&!frame.Campaign.TryBindPlant(plantKit,plant))Plant.Disable(row.Storey);
                var house=Kitchen?.ResidentialAt(row.Storey)??default;
                if(house.Rank==row.Storey)
                {
                    // Preserve the certified chaise's slot. The new
                    // foreground remains at least 20mm in front of it.
                    if(frame.Campaign.ActiveParts>1)Kitchen.SkipResidential(row.Storey);
                    else
                    {
                        if(frame.Campaign.ActiveParts==0)frame.Campaign.Bind(Array.Empty<CampaignArt.Mounted>());
                        if(!frame.Campaign.TryBindApartmentSmash(domestic,house))Kitchen.SkipResidential(row.Storey);
                    }
                }
                var hotel=Hotel?.At(row.Storey)??default;
                if(hotel.Rank==row.Storey&&!frame.Campaign.TryBindHotel(hotelKit,hotel))Hotel.Disable(row.Storey);
                BindCave(Cave,caveKits);
                BindCave(Fossil,fossilKits);
                void BindCave(CaveSmashRoster roster,CampaignArt.Piece[][] kit)
                {
                    var cave=roster?.At(row.Storey)??default;
                    if(cave.Rank!=row.Storey)return;
                    var stock=campaignModels.At(row.Storey);
                    if(frame.Room!=null||frame.Fixture!=null||!campaignModels.IsCaveShelf(stock,cave.Fossil)||
                        !frame.Campaign.TryBindCave(kit,cave,stock))roster.Disable(row.Storey);
                }
                var clerical=Clerical?.At(row.Storey)??default;
                if(clerical.Rank==row.Storey)
                {
                    if(frame.Campaign.ActiveParts!=0||frame.Fixture!=null||
                        frame.Room?.ClericalStockPresent()!=true)Clerical.Disable(row.Storey);
                    else
                    {
                        frame.Campaign.Bind(Array.Empty<CampaignArt.Mounted>());
                        if(!frame.Campaign.TryBindClerical(clericalKits,clerical))Clerical.Disable(row.Storey);
                    }
                }
                var garage=Garage?.At(row.Storey)??default;
                if(garage.Rank==row.Storey&&!frame.Campaign.TryBindGarage(garageKits,garage))Garage.Disable(row.Storey);
                var archive=Archive?.At(row.Storey)??default;
                if(archive.Rank==row.Storey)
                {
                    if(frame.Campaign.ActiveParts!=ArchiveSmashRoster.StockBaySize)
                        throw new InvalidOperationException("Archive contact would displace protected stock.");
                    frame.Campaign.BindSmash(archives,archive.Layout,archive:true);
                }
                var mantle=mantleContact?.At(row.Storey)??default;
                if(mantle.Rank==row.Storey)
                    mantleViews[mantle.Form].Bind(mantle,frame.Bay.Anchor,simulation.Time,mantleContact.Hit(row.Storey));
                // Bind and validate any real breakables against stock first. Only the
                // whitelisted inert meshes are hidden once the replacement is visible.
                if(petrifiedSea?.Covers(row.Storey)==true)frame.Campaign.ReplaceSeaStock(campaignModels,campaignModels.At(row.Storey));
                Bindings++;
            }
        }
        internal PracticeBeam PracticeFace(int storey)=>storey>=First&&storey<=Last?At(storey).Bay.PracticeFace:null;
        internal void DisposePractice()
        {
            foreach(var f in frames)f.Bay.PracticeFace?.Dispose();
            DisposeMantlePreview();
        }
        internal void DisposeMantlePreview()
        {
            petrifiedSea?.Dispose();
            rootShelfKit?.Dispose();rootShelfKit=null;
            mantleContact?.Dispose();mantleContact=null;
            if(mantleMesh)Object.Destroy(mantleMesh);
        }
        public void Strike(Fall.Impact hit,uint take)
        {
            var frame=At(hit.Storey);
            if(hit.IsCoreTarget)return; // The impact is on the solid ellipsoid, never on a hidden slab.
            if(hit.IsFixture)
            {
                if(window.Plan.Recipe!=TowerRecipe.UpperRoutesTrial||hit.Storey!=UpperMilestoneRoutes.Cart)
                    frame.Fixture.Strike(hit,take);
            }
            else
            {
                var motion=ImpactChoreography.Make(take,hit);
                frame.Bay.Strike(hit,motion);
                frame.Room?.Strike(hit,motion);
            }
        }
        public void Draw(double now,float bottom,double x,RubbleCourse.Surfaces rubble)
        {
            for(int storey=First;storey<=Last;storey++)
            {
                var frame=At(storey);
                frame.Fixture?.Draw(now,bottom,window.Plan[storey].TouchesFixture(x),rubble);
                frame.Bay.Update(now,rubble);
                frame.Room?.Update(now);
                var mantle=mantleContact?.At(storey)??default;
                if(mantle.Rank==storey)mantleViews[mantle.Form].Draw(mantle,now,mantleContact.Hit(storey));

                if(Smash?.Layout.Rank==storey&&Smash.Count>0)
                    frame.Campaign.DrawSmash(breakables,Smash,now,rubble);
                if(Kitchen?.Layout.Rank==storey&&Kitchen.Count>0)
                    frame.Campaign.DrawSmash(domestic,Kitchen,now,rubble);
                if(Plant!=null)
                {
                    var hit=Plant.HitAt(storey);
                    if(hit.Count>0)frame.Campaign.DrawPlant(plantKit,Plant.At(storey),hit,now);
                }
                if(Kitchen!=null)
                {
                    var first=Kitchen.ResidentialHit(storey,0);var second=Kitchen.ResidentialHit(storey,1);
                    if(first.Broken||second.Broken)
                        frame.Campaign.DrawApartmentSmash(domestic,Kitchen.ResidentialAt(storey),first,second,now,rubble);
                }
                if(Hotel!=null)
                {
                    var hit=Hotel.HitAt(storey);
                    if(hit.Count>0)frame.Campaign.DrawHotel(hotelKit,Hotel.At(storey),hit,now,rubble);
                }
                DrawCave(Cave,caveKits);
                DrawCave(Fossil,fossilKits);
                void DrawCave(CaveSmashRoster roster,CampaignArt.Piece[][] kit)
                {
                    var hit=roster?.HitAt(storey)??default;
                    if(hit.Strike.Broken)frame.Campaign.DrawCave(kit,roster.At(storey),hit,now,rubble);
                }
                if(Clerical!=null)
                {
                    var hit=Clerical.HitAt(storey);
                    if(hit.Strike.Broken)frame.Campaign.DrawClerical(clericalKits,Clerical.At(storey),hit,now,rubble);
                }
                if(Garage!=null)
                {
                    var hit=Garage.HitAt(storey);
                    if(hit.Strike.Broken)frame.Campaign.DrawGarage(garageKits,Garage.At(storey),hit,now,rubble);
                }
                if(Archive!=null)
                {
                    var hit=Archive.HitAt(storey);
                    if(hit.Strike.Broken)frame.Campaign.DrawArchiveSmash(archives,Archive.At(storey).Layout,hit,now,rubble);
                }
            }
        }
        Frame At(int floor)
        {
            int slot=window.SlotFor(floor);
            if(slot<0||!window.Current(frames[slot].Binding))
                throw new ArgumentOutOfRangeException(nameof(floor),"Requested storey is not in the live cutaway.");
            return frames[slot];
        }
        internal bool TryCoreFirstContact(int rank,out MeshFilter core,out MeshFilter rear)
        {
            core=rear=null;
            if(campaignModels==null||window.Plan?.Campaign?.IsCoreTarget(rank)!=true)return false;
            int slot=window.SlotFor(rank);
            if(slot<0||!window.Current(frames[slot].Binding))return false;
            var frame=frames[slot].Campaign;
            core=frame?.LiveVisual(campaignModels.VisualMesh("CT_Core"));
            rear=frame?.LiveVisual(campaignModels.VisualMesh("DY_Core"));
            return core;
        }
        public Bay BayAt(int floor)=>At(floor).Bay;
        public StackFixture FixtureAt(int floor)=>At(floor).Fixture;
        public int StyleAt(int floor)=>At(floor).Room?.ActiveStyle??window.Plan[floor].Style;
        public bool Clean
        {
            get
            {
                foreach(var frame in frames)
                    if(frame.Bound&&(!frame.Bay.Clean||frame.Room!=null&&!frame.Room.Clean||
                        frame.Fixture!=null&&!frame.Fixture.Clean))return false;
                return true;
            }
        }
        public void RubbleSnapshot(ref int total,ref int visible,ref int followed,ref ulong pose,ref float error)
        {
            for(int floor=First;floor<=Last;floor++)
                At(floor).Bay.RubbleSnapshot(ref total,ref visible,ref followed,ref pose,ref error);
        }
    }

    // Four approved alternate X coordinates from the executive art kit.
    // Unity Editor validates the same table used by the recycled room.
    public static class HotelGuestSockets
    {
        public const int Count=4;
        static readonly string[] Names={"Hotel_Bed","Hotel_Console","Hotel_Luggage","Hotel_Lamp"};
        static readonly float[] OtherX={-2.59f,3.72f,2.03f,-4.38f};
        public static string PartName(int index)=>Names[index];
        public static float Alternate(int index)=>OtherX[index];
    }

    // One instance per hot demand, never a cloned layout. Move only known
    // sockets; the shell has no influence on the swept fall.
    internal sealed class StreamedRoom
    {
        public readonly Transform Anchor;
        readonly Part chair,plant,cabinet;
        readonly Vector3 chairHome,plantHome;
        readonly SoftFootprint seatShadow, plantShadow, cabinetShadow;
        readonly ApartmentDressing apartment;
        readonly Part[] guest;
        readonly MeshRenderer rearProp;
        readonly MediaOfficeSkin.Binding media;
        internal bool MediaLive=>media?.Active==true;
        internal bool CorrectOffice(bool enabled)=>media!=null&&media.Matches(enabled);
        static readonly string[] ClericalStockNames={"Office_Back","Office_Chair","Office_Plant","Office_Cabinet"};
        internal bool ClericalStockPresent()
        {
            if(MediaLive||hiddenRear)return false;
            foreach(string name in ClericalStockNames)
            {
                var t=Part.Find(Anchor,name,false);
                if(!t||!t.gameObject.activeInHierarchy||!t.TryGetComponent<MeshRenderer>(out var r)||
                    !r.enabled||!t.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)
                    return false;
            }
            return true;
        }
        readonly string rearName;
        bool hiddenRear;
        internal bool GuestFurnishings(bool niche)
        {
            if(guest==null||hiddenRear!=niche)return false;
            for(int i=0;i<guest.Length;i++)
                if(!guest[i].t||guest[i].t.GetComponent<MeshRenderer>().enabled!=(i!=0||!niche))
                    return false;
            return true;
        }

        Vector3 seated,potted;
        ImpactChoreography.Pattern motion;
        double hitTime=-1;
        float shove;
        public bool Clean=>hitTime<0;
        public int ActiveStyle {get; private set;}
        public StreamedRoom(DropGame art,RoomShell shell,Transform reserve,CampaignArt campaign)
        {
            var prefab=art.Room(shell);
            if(!prefab)throw new InvalidOperationException("Missing streamed room "+shell);
            Anchor=Object.Instantiate(prefab,reserve,false).transform;
            chair=new Part(Anchor,"Office_Chair",false);
            plant=new Part(Anchor,"Office_Plant",false);
            cabinet=new Part(Anchor,"Office_Cabinet",false);
            if(shell==RoomShell.Office)
            {
                chairHome=new Vector3(3,0,2.01f-chair.p.z);
                plantHome=new Vector3(0,0,1.82f);
                cabinet.Pose(new Vector3(0,0,.98f),Vector3.zero);
            }
            if(chair.t)seatShadow=new SoftFootprint(Anchor);
            if(plant.t)plantShadow=new SoftFootprint(Anchor);
            if(cabinet.t)cabinetShadow=new SoftFootprint(Anchor);
            if(shell==RoomShell.Apartment)apartment=new ApartmentDressing(Anchor);
            if(shell==RoomShell.HotelRoom)
            {
                guest=new Part[HotelGuestSockets.Count];
                for(int i=0;i<guest.Length;i++)guest[i]=new Part(Anchor,HotelGuestSockets.PartName(i));
            }
            if(campaign?.HasDecor!=true)return;
            media=MediaOfficeSkin.Binding.Warm(campaign.ForOffice(shell),Anchor);
            // Resolve once during pool warm-up; no hierarchy searches in flight.
            var rear=shell switch
            {
                RoomShell.Office=>cabinet.t,
                RoomShell.HotelRoom=>guest[0].t,
                RoomShell.Apartment=>Part.Find(Anchor,ApartmentSockets.PartName(0),false),
                _=>null
            };
            if(rear){rearProp=rear.GetComponent<MeshRenderer>();rearName=rear.name;}
        }
        public void Park(Transform reserve)
        {
            if(MediaLive)
            {
                media.Show(false);
                cabinet.Pose(Vector3.zero,Vector3.zero);
            }
            if(hiddenRear)
            {
                cabinetShadow?.Show();
                rearProp.enabled=true;
                hiddenRear=false;
            }
            Anchor.SetParent(reserve,false);
        }
        internal bool TryReplaceRearProp(string name)
        {
            if(!rearProp||name!=rearName||!rearProp.enabled||hiddenRear)return false;
            hiddenRear=true;
            rearProp.enabled=false;
            cabinetShadow?.Hide();
            return true;
        }
        public void Bind(Transform target,FloorModule floor,FloorDressing dress,bool useMedia)
        {
            Anchor.SetParent(target,false);
            Anchor.localPosition=Vector3.zero;
            if(apartment!=null)
            {
                apartment.Apply(floor.Style);
                ActiveStyle=apartment.ActiveLayout;
            }
            else if(guest!=null)
            {
                // Both A/B placements match the authored room's checked recipe.
                for(int i=0;i<guest.Length;i++)
                    guest[i].Pose(floor.Style==0?Vector3.zero:Vector3.right*(HotelGuestSockets.Alternate(i)-guest[i].p.x),Vector3.zero);
                ActiveStyle=floor.Style;
            }
            else ActiveStyle=0;
            chair.Pose(Vector3.zero,Vector3.zero);
            plant.Pose(Vector3.zero,Vector3.zero);
            media?.Show(useMedia);
            if(MediaLive)cabinet.Pose(media.Cabinet,Vector3.zero);
            var seat=MediaLive?media.Seat:chairHome;
            var pot=MediaLive?media.Pot:plantHome;
            seated=seat+Vector3.right*Bay.SafeNudge(chair,seat,(float)dress.OffsetA);
            potted=pot+Vector3.right*Bay.SafeNudge(plant,pot,(float)dress.OffsetB);
            chair.Pose(seated,Vector3.zero);plant.Pose(potted,Vector3.zero);
            if(chair.t)seatShadow.Contact(chair.t.position,1.35f,1.35f);
            if(plant.t)plantShadow.Contact(plant.t.position,1.35f,1.35f);
            if(cabinet.t)cabinetShadow.Contact(cabinet.t.position,1.88f,1.70f);
            hitTime=-1;shove=0;motion=default;
        }
        public void Strike(Fall.Impact hit,ImpactChoreography.Pattern pattern)
        {
            if(!chair.t)return;
            hitTime=hit.Time;motion=pattern;
            float dx=chair.p.x+seated.x-(float)hit.X;
            shove=Mathf.Sign(dx)*Mathf.Max(0,1.88f-Mathf.Abs(dx));
        }
        public void Update(double now)
        {
            if(hitTime<0)return;
            float t=(float)(now-hitTime);
            var seat=motion.Furnishing(shove,t);
            chair.Pose(seated+Vector3.right*(seat.X*.18f),new Vector3(0,seat.Yaw*.26f,0));
            seatShadow.Contact(chair.t.position,1.35f,1.35f);
            plant.Pose(potted,new Vector3(0,0,1.8f*motion.Leaves(t)));
        }
    }
}

using System;

namespace DropIt
{
    // B only: never reuse a Trial12/Mixed24 store or its repeat-credits rules.
    internal static class CampaignWalletEntry
    {
        public const string Flag="-campaignWalletPilot";
        public const string RazFlag="-campaignRazPilot";
        public static bool WantsRaz(string[] args)=>args!=null&&Array.IndexOf(args,RazFlag)>=0;
        static bool RazConflicts(string arg)=>arg=="-campaignCore51Pilot"||arg=="-campaignCore51CopyV1"||
            arg=="-campaignCore51Preview"||arg=="-rewind"||arg=="-replay";
        public static bool Allows(string[] args,bool releaseDesktop,bool realCampaign,bool diagnostics,Fall sim)
        {
            if(args==null||!releaseDesktop||!realCampaign||diagnostics||!CampaignCredits.IsFull(sim))return false;
            if(Array.IndexOf(args,"-campaignSlice")<0)return false; // no implicit tower/seed selection
            int enabled=0, raz=0;
            bool otherRazAuthority=false;
            foreach(string arg in args)
            {
                if(arg==null)continue;
                if(arg==Flag){enabled++;continue;}
                if(arg==RazFlag){raz++;continue;}
                otherRazAuthority|=RazConflicts(arg);
                if(arg.StartsWith("-campaignRelay",StringComparison.OrdinalIgnoreCase)||
                   arg.StartsWith("-layoutSeed",StringComparison.Ordinal)||
                   arg.StartsWith("-dev",StringComparison.Ordinal)||
                   arg.StartsWith("-economy",StringComparison.Ordinal)||
                   (arg.StartsWith("-",StringComparison.Ordinal)&&arg.EndsWith("Proof",StringComparison.OrdinalIgnoreCase)))return false;
                if(arg=="-campaignMicro"||arg=="-batchmode"||arg=="-shortTower"||arg=="-sixFloorTower"||
                   arg=="-sideForkLesson"||arg=="-sideImpulsePilot"||arg=="-belowDeckShowroom"||
                   arg=="-fastStartPilot"||arg=="-spinVisualPilot")return false;
            }
            return enabled==1&&raz<=1&&(raz==0||!otherRazAuthority);
        }
    }

    // A separate lease for a moving route. Neither the V1 wallet nor the
    // service/charge pilots can opt into this alternate evidence path.
    internal interface IRelayTrace
    {
        bool CanArm(Fall sim);
        void Begin(Fall sim,int open);
        bool Prove(Fall sim,int open);
        void Close(bool paid);
    }

    internal static class CampaignCredits
    {
        // Wallet schema and paid range deliberately remain the original 0..380
        // opened slabs. Only its physical evidence recognizes the replacement
        // ceiling and curved target; neither is additional paid content.
        const int VerifiedGeometryRevision=2;
        public const int FirstBrace=2, Ground=150, Terminal=380;
        public const int Warmup=8, Brace=6, Grade=8, DepthGroup=4, CabinetGroup=8;
        public const int CabinetCount=(Ground-FirstBrace+CabinetGroup-1)/CabinetGroup;
        public const ulong CabinetMask=(1UL<<CabinetCount)-1;

        public static bool IsFull(Fall sim)=>Matches(sim,TowerRecipe.CampaignSlice);
        internal static bool IsRelay(Fall sim)=>Matches(sim,TowerRecipe.CampaignRelay);
        static bool Matches(Fall sim,TowerRecipe recipe)
        {
            var tower=sim?.Stack;
            var map=tower?.Campaign;
            return sim!=null&&!sim.DeveloperMass&&CampaignFull.Revision==VerifiedGeometryRevision&&map?.DetachedCore==true&&
                tower.Recipe==recipe&&map.Count==Terminal+2&&map.CoreCeiling==Terminal&&
                map.Core==Terminal+1&&map.Ground==Ground&&map.FirstBraced==FirstBrace&&
                tower[FirstBrace].Material==FloorMaterial.Braced;
        }
        public static int Blocks(int open)=>Math.Max(0,open-2)/DepthGroup;
        public static int Bits(ulong bits)
        {
            int n=0;
            while(bits!=0){bits&=bits-1; n++;}
            return n;
        }
        static bool RealFixture(FloorFixture form)=>form is
            FloorFixture.Desk or FloorFixture.ExecutiveDesk or FloorFixture.Conference or FloorFixture.Bistro;

        // Arm immediately after actual Release, inspect the engine once at a
        // genuine stop. No predictive depth, view object, shard or clock helps.
        public static bool Evidence(Fall sim,out int open,out ulong cabinet,bool allowRaz=false,
            Func<int,bool> serviceOpening=null)=>
            Read(sim,out open,out cabinet,allowRaz,serviceOpening,null,0);
        internal static bool StrataEvidence(Fall sim,IStrataCourse strata,bool allowRaz,out int open,out ulong cabinet)=>
            Read(sim,out open,out cabinet,allowRaz,null,null,0,0,strata);
        internal static bool RotorEvidence(Fall sim,IStrataCourse strata,int origin,int previousOpen,out int open,out ulong cabinet)
        {
            open=0;cabinet=0;
            return (origin==0||previousOpen>origin&&Fall.GarageBerth(sim?.Stack)==origin)&&
                Read(sim,out open,out cabinet,false,null,null,previousOpen,origin,strata,true);
        }

        internal static bool TimedEvidence(Fall sim,IStrataCourse strata,int origin,int previousOpen,out int open,out ulong cabinet)
        {
            open=0;cabinet=0;
            return (origin==0||previousOpen>origin&&Fall.GarageBerth(sim?.Stack)==origin)&&
                Read(sim,out open,out cabinet,false,null,null,previousOpen,origin,strata,false,false,false,true);
        }

        internal static bool PadEvidence(Fall sim,IStrataCourse strata,int origin,int previousOpen,out int open,out ulong cabinet)
        {
            open=0;cabinet=0;
            return (origin==0||previousOpen>origin&&Fall.GarageBerth(sim?.Stack)==origin)&&
                Read(sim,out open,out cabinet,false,null,null,previousOpen,origin,strata,false,false,true);
        }

        internal static bool ExcursionEvidence(Fall sim,IStrataCourse strata,int previousOpen,out int open,out ulong cabinet)
        {
            open=0;cabinet=0;
            return sim?.ExcursionFitted==true&&previousOpen>=sim.Excursion.Covered&&
                Read(sim,out open,out cabinet,false,null,null,previousOpen,0,strata,false,true);
        }

        // A garage lease starts a fresh local fall. Prior history is required:
        // missed upper floors are neither manufactured contacts nor income.
        internal static bool GarageEvidence(Fall sim,int origin,int previousOpen,out int open,out ulong cabinet,IStrataCourse strata=null)
        {
            open=0;cabinet=0;
            return origin>0&&previousOpen>origin&&Fall.GarageBerth(sim?.Stack)==origin&&
                Read(sim,out open,out cabinet,false,null,null,previousOpen,origin,strata);
        }

        internal static bool RelayEvidence(Fall sim,IRelayTrace route,int previousOpen,out int open,out ulong cabinet)
        {
            open=0;cabinet=0;
            return route!=null&&Read(sim,out open,out cabinet,false,null,route,previousOpen);
        }

        static bool Read(Fall sim,out int open,out ulong cabinet,bool allowRaz,Func<int,bool> serviceOpening,
            IRelayTrace route,int previousOpen,int origin=0,IStrataCourse strata=null,bool rotor=false,bool excursion=false,bool pad=false,bool timed=false)
        {
            open=0;cabinet=0;
            if(route==null?!IsFull(sim):!IsRelay(sim)||!route.Prove(sim,previousOpen))return false;
            if(sim.TimedFitted!=timed||timed&&!sim.ProvesTimed()||sim.PadFitted!=pad||pad&&!sim.ProvesPad()||sim.RotorFitted!=rotor||rotor&&!sim.ProvesRotor()||sim.ExcursionFitted!=excursion||
                excursion&&!sim.ProvesExcursion())return false;
            if(!ReferenceEquals(sim.Strata,strata)||sim.LaunchRank!=origin||sim.State!=Fall.Phase.Stopped||sim.Count<=0||sim.Count>sim.Events.Length)return false;
            var tower=sim.Stack;var map=tower.Campaign;
            if(sim.StopFloor<0||sim.StopFloor>map.Core)return false;
            int physicalOpen=origin,touchedFixture=-1,changed=0;
            bool verifiedRaz=false;
            ulong cabinets=0;bool jumped=false;
            double priorTime=0;
            for(int i=0;i<sim.Count;i++)
            {
                var h=sim.Events[i];
                if(excursion&&!jumped&&sim.ExcursionGap>0&&physicalOpen==sim.Excursion.Door&&h.Storey==sim.ExcursionArrival)
                {
                    if(h.Storey>previousOpen||h.Storey-physicalOpen!=sim.ExcursionGap)return false;
                    for(int j=physicalOpen;j<h.Storey;j++)if(sim.IsOpen(j))return false;
                    physicalOpen=h.Storey;jumped=true;touchedFixture=-1;
                }
                if(h.Bypassed||h.Storey!=physicalOpen||h.Storey>map.Core||
                   h.IsCoreTarget!=map.IsCoreTarget(h.Storey)||(route==null&&(!rotor||sim.RotorSpent==0)&&(!excursion||sim.ExcursionGap==0)&&(!pad||sim.PadSpent==0)&&h.X!=sim.X)||!double.IsFinite(h.Time)||h.Time<=priorTime||
                   (!h.IsFixture&&h.Floor!=h.Storey))return false;
                priorTime=h.Time;
                if(h.Boosted)
                {
                    if(!allowRaz||verifiedRaz||!sim.ProvesCampaignRaz(i))return false;
                    verifiedRaz=true;
                }
                if(h.IsFixture)
                {
                    if(touchedFixture==physicalOpen)return false;
                    if(h.StrataBit!=0)
                    {
                        if(strata==null||tower[physicalOpen].Fixture!=FloorFixture.None||
                            !strata.Lip(physicalOpen,h.X,strata.Initial|changed,out int bit,out double cost)||
                            bit!=h.StrataBit||cost!=h.NominalResistance||h.Boosted||
                            strata.NeedsPulse(physicalOpen,strata.Initial|changed,bit)&&!sim.ProvesPulse(bit,h.Time))return false;
                        if(h.Open)changed|=bit;
                    }
                    else if(tower[physicalOpen].Fixture==FloorFixture.None)return false;
                    touchedFixture=physicalOpen;
                }
                if(!h.IsFixture&&strata!=null&&h.NominalResistance!=strata.Slab(physicalOpen,strata.Initial|changed,tower[physicalOpen].Resistance(h.X)))return false;
                if(!h.Open)
                {
                    if(!h.IsFixture&&!h.Boosted&&physicalOpen==FirstBrace&&i<sim.Count-1&&sim.IsOpen(physicalOpen)&&
                        serviceOpening?.Invoke(i)==true)
                    {
                        physicalOpen++;
                        continue;
                    }
                    if(i!=sim.Count-1||h.Storey!=sim.StopFloor||sim.IsOpen(physicalOpen)||
                        Math.Abs(sim.Bottom-(tower.SurfaceY(physicalOpen,h.X)+(h.IsFixture?Fall.Desk:0)))>1e-8)return false;
                    continue;
                }
                if(h.IsFixture)
                {
                    if(physicalOpen>=FirstBrace&&physicalOpen<Ground&&RealFixture(tower[physicalOpen].Fixture))
                        cabinets|=1UL<<((physicalOpen-FirstBrace)/CabinetGroup);
                }
                else
                {
                    if(physicalOpen>=map.Core||!sim.IsOpen(physicalOpen))return false;
                    physicalOpen++;
                }
            }
            if(sim.Events[sim.Count-1].Open||sim.StopFloor!=physicalOpen||sim.OpenedCount!=physicalOpen-origin-(jumped?sim.ExcursionGap:0)||
                excursion&&(sim.ExcursionGap>0)!=jumped||
                sim.SpentCampaignRaz!=verifiedRaz||sim.NewStrata!=changed)return false;
            open=Math.Min(physicalOpen,Terminal); // the new roof cap and the target do not pay
            cabinet=cabinets;
            return true;
        }

        public static CampaignWalletState Settle(in CampaignWalletState old,long attempt,int open,ulong cabinet)
        {
            int max=Math.Max(old.DeepestOpen,open);
            int newBlocks=Blocks(max)-Blocks(old.DeepestOpen);
            int newCabinets=Bits(cabinet&~old.Cabinets);
            int warmup=old.DeepestOpen<2&&open>=2?Warmup:0;
            int brace=old.DeepestOpen<=FirstBrace&&open>FirstBrace?Brace:0;
            int grade=old.DeepestOpen<=Ground&&open>Ground?Grade:0;
            var receipt=new EconomyReceipt(attempt,newBlocks,newCabinets,warmup,brace,grade,
                newBlocks+newCabinets+warmup+brace+grade);
            return new CampaignWalletState(old.Revision+1,old.Balance+receipt.Credited,max,old.Cabinets|cabinet,old.Insight,receipt);
        }
    }

    internal readonly struct CampaignWalletState
    {
        public readonly long Revision;
        public readonly int Balance,DeepestOpen;
        public readonly ulong Cabinets;
        public readonly bool Insight;
        public readonly EconomyReceipt Receipt;
        public bool VerifiedIntro=>DeepestOpen>=2&&Receipt.Attempt>0;
        public CampaignWalletState(long revision,int bal,int open,ulong cabinets,bool insight,EconomyReceipt receipt)
        {Revision=revision;Balance=bal;DeepestOpen=open;Cabinets=cabinets;Insight=insight;Receipt=receipt;}
        // Project onto the same read-only UI model. The receipt "Catch" row is
        // named "První přízemí" in this pilot and is never the closed core.
        public EconomyProfile ForView=>new(Revision,Balance,VerifiedIntro,DeepestOpen>CampaignCredits.FirstBrace,
            DeepestOpen>CampaignCredits.Ground,Insight,Receipt);
        public bool Valid
        {
            get
            {
                var r=Receipt;
                if(Revision==0)return Balance==0&&DeepestOpen==0&&Cabinets==0&&!Insight&&r.Attempt==0&&
                    r.Slabs==0&&r.Fixtures==0&&r.Warmup==0&&r.Risk==0&&r.Catch==0&&r.Credited==0;
                if(Revision<1||Revision>=long.MaxValue-1||r.Attempt<1||r.Attempt>=long.MaxValue-1||
                    DeepestOpen<0||DeepestOpen>CampaignCredits.Terminal||(Cabinets&~CampaignCredits.CabinetMask)!=0||
                    (Insight&&(!VerifiedIntro||Revision<2)))return false;
                int tangible=Math.Max(0,DeepestOpen-CampaignCredits.FirstBrace+1);
                int seenGroups=Math.Min(CampaignCredits.CabinetCount,
                    (tangible+CampaignCredits.CabinetGroup-1)/CampaignCredits.CabinetGroup);
                if(Cabinets>>seenGroups!=0)return false;
                int blocks=CampaignCredits.Blocks(DeepestOpen);
                int pieces=CampaignCredits.Bits(Cabinets);
                int warmup=VerifiedIntro?CampaignCredits.Warmup:0;
                int brace=DeepestOpen>CampaignCredits.FirstBrace?CampaignCredits.Brace:0;
                int grade=DeepestOpen>CampaignCredits.Ground?CampaignCredits.Grade:0;
                return Balance==blocks+pieces+warmup+brace+grade-(Insight?RunEconomy.InsightCost:0)&&
                    Balance>=0&&r.Slabs>=0&&r.Slabs<=blocks&&r.Fixtures>=0&&r.Fixtures<=pieces&&
                    (r.Warmup==0||r.Warmup==warmup)&&(r.Risk==0||r.Risk==brace)&&(r.Catch==0||r.Catch==grade)&&
                    r.Credited==r.Total&&r.Credited>=0;
            }
        }
        public bool Same(in CampaignWalletState other)
        {
            var a=Receipt; var b=other.Receipt;
            return Revision==other.Revision&&Balance==other.Balance&&DeepestOpen==other.DeepestOpen&&
              Cabinets==other.Cabinets&&Insight==other.Insight&&a.Attempt==b.Attempt&&a.Slabs==b.Slabs&&
              a.Fixtures==b.Fixtures&&a.Warmup==b.Warmup&&a.Risk==b.Risk&&a.Catch==b.Catch&&a.Credited==b.Credited;
        }
    }

    internal interface ICampaignWalletStore
    {
        bool TryLoad(out CampaignWalletState state);
        bool TryCommit(in CampaignWalletState expected,in CampaignWalletState next);
    }

    internal sealed class CampaignWallet : ICampaignEconomyFlow
    {
        readonly ICampaignWalletStore store;
        readonly bool razPilot;
        CampaignWalletState state;
        long serial, running;
        Fall activeBody;
        TowerStack activeStack;
        bool activeRaz,activeRotor,activeAnchor,activeExcursion,activePad,activeTimed;int activeOrigin;IStrataCourse activeStrata;
        public CampaignWallet(ICampaignWalletStore store,bool razPilot=false)
        {
            this.store=store??throw new ArgumentNullException(nameof(store));this.razPilot=razPilot;
            Available=store.TryLoad(out state)&&state.Valid;
            if(!Available)state=default; // report unavailable; never repair or create a blank file
            serial=state.Receipt.Attempt;
        }
        public bool Available {get; private set;}
        public EconomyProfile Profile=>state.ForView;
        internal int OpenHistory=>state.DeepestOpen;
        internal ulong FixtureHistory=>state.Cabinets;
        public bool CanBuy=>Available&&running==0&&state.VerifiedIntro&&!state.Insight&&state.Balance>=RunEconomy.InsightCost;
        public bool CanPractice=>Available&&running==0&&state.VerifiedIntro;
        public long Begin(Fall sim)=>BeginGuarded(sim,razPilot);
        // Only the ordinary bench calls this after validating its purchased,
        // explicitly equipped part. Old wallets and other pilots keep their gate.
        internal long BeginWithOwnedRaz(Fall sim)=>BeginGuarded(sim,true);
        internal long BeginForStrata(Fall f,IStrataCourse plan,bool ram)=>plan!=null?BeginGuarded(f,ram,0,plan):0;
        internal long BeginAtGarage(Fall sim,int origin,IStrataCourse strata=null)=>origin>0&&state.DeepestOpen>origin&&state.Insight&&
            Fall.GarageBerth(sim?.Stack)==origin?BeginGuarded(sim,false,origin,strata):0;
        internal long BeginWithFittedRotor(Fall sim,int origin,IStrataCourse strata)=>sim?.RotorFitted==true&&state.Insight&&
            (origin==0||origin>0&&state.DeepestOpen>origin&&Fall.GarageBerth(sim.Stack)==origin)?BeginGuarded(sim,false,origin,strata,true):0;
        internal long BeginWithTimed(Fall sim,int origin,IStrataCourse strata)=>sim?.TimedFitted==true&&state.Insight&&state.DeepestOpen>=12&&
            (origin==0||origin>0&&state.DeepestOpen>origin&&Fall.GarageBerth(sim.Stack)==origin)?BeginGuarded(sim,false,origin,strata,false,false,false,true):0;
        internal long BeginWithPad(Fall sim,int origin,IStrataCourse strata)=>sim?.PadFitted==true&&state.Insight&&state.DeepestOpen>=12&&
            (origin==0||origin>0&&state.DeepestOpen>origin&&Fall.GarageBerth(sim.Stack)==origin)?BeginGuarded(sim,false,origin,strata,false,false,true):0;
        internal long BeginWithExcursion(Fall sim,IStrataCourse strata)=>sim?.ExcursionFitted==true&&state.Insight&&
            state.DeepestOpen>=sim.Excursion.Covered?BeginGuarded(sim,false,0,strata,false,true):0;
        long BeginGuarded(Fall sim,bool allowRaz,int origin=0,IStrataCourse strata=null,bool rotor=false,bool excursion=false,bool pad=false,bool timed=false)
        {
            if(!Available||running!=0||!CampaignCredits.IsFull(sim)||sim.State!=Fall.Phase.Falling||
                (sim.HasCampaignRaz&&(!allowRaz||!state.VerifiedIntro))||sim.TimedFitted!=timed||sim.PadFitted!=pad||sim.RotorFitted!=rotor||sim.ExcursionFitted!=excursion||
                !ReferenceEquals(sim.Strata,strata)||sim.LaunchRank!=origin||sim.Count!=0||sim.OpenedCount!=0||sim.Time!=0||sim.Bottom!=sim.LaunchBottom||
                sim.Velocity!=(origin==0?0:Fall.HoistSpeed)||serial>=long.MaxValue-2)return 0;
            activeBody=sim;activeStack=sim.Stack;activeRaz=sim.HasCampaignRaz;activeRotor=rotor;activeAnchor=sim.AnchorFitted;activeExcursion=excursion;activePad=pad;activeTimed=timed;activeOrigin=origin;activeStrata=strata;
            return running=++serial;
        }
        public void Cancel()
        {running=0;activeBody=null;activeStack=null;activeRaz=activeRotor=activeAnchor=activeExcursion=activePad=activeTimed=false;activeOrigin=0;activeStrata=null;}
        public EconomyFinish Finish(long attempt,Fall sim)
        {
            // Callers carry the serial allocated at actual Release; a late
            // callback from the same Fall instance and same seed is still old.
            if(attempt>0&&attempt==state.Receipt.Attempt)return EconomyFinish.Duplicate;
            if(!Available||attempt==0||attempt!=running||!ReferenceEquals(sim,activeBody)||
                !ReferenceEquals(sim?.Stack,activeStack)||sim.HasCampaignRaz!=activeRaz||sim.RotorFitted!=activeRotor||sim.AnchorFitted!=activeAnchor||sim.ExcursionFitted!=activeExcursion||sim.PadFitted!=activePad||sim.TimedFitted!=activeTimed||sim.LaunchRank!=activeOrigin)return EconomyFinish.None;
            int open;ulong cabinet;
            if(!(activeTimed?CampaignCredits.TimedEvidence(sim,activeStrata,activeOrigin,state.DeepestOpen,out open,out cabinet):
                activePad?CampaignCredits.PadEvidence(sim,activeStrata,activeOrigin,state.DeepestOpen,out open,out cabinet):
                activeExcursion?CampaignCredits.ExcursionEvidence(sim,activeStrata,state.DeepestOpen,out open,out cabinet):
                activeRotor?CampaignCredits.RotorEvidence(sim,activeStrata,activeOrigin,state.DeepestOpen,out open,out cabinet):
                activeOrigin==0?(activeStrata==null?CampaignCredits.Evidence(sim,out open,out cabinet,activeRaz):
                    CampaignCredits.StrataEvidence(sim,activeStrata,activeRaz,out open,out cabinet)):
                    CampaignCredits.GarageEvidence(sim,activeOrigin,state.DeepestOpen,out open,out cabinet,activeStrata)))
                return EconomyFinish.None;
            Cancel();
            return Commit(CampaignCredits.Settle(state,attempt,open,cabinet))?EconomyFinish.Paid:EconomyFinish.Unavailable;
        }
        public EconomyPurchase BuyInsight()
        {
            if(!Available)return EconomyPurchase.Unavailable;
            if(state.Insight)return EconomyPurchase.Owned;
            if(running!=0||!state.VerifiedIntro)return EconomyPurchase.NotReady;
            if(!CanBuy)return EconomyPurchase.NotEnough;
            var next=new CampaignWalletState(state.Revision+1,state.Balance-RunEconomy.InsightCost,state.DeepestOpen,
                state.Cabinets,true,state.Receipt);
            return Commit(next)?EconomyPurchase.Bought:EconomyPurchase.Unavailable;
        }
        bool Commit(in CampaignWalletState next)
        {
            if(!next.Valid||!store.TryCommit(state,next))
            {
                // Refuse to publish speculative credits and never overwrite
                // another running instance or an unreadable wallet.
                Available=false;Cancel();return false;
            }
            state=next;return true;
        }
    }
}

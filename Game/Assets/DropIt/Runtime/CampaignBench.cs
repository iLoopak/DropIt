using System;
using System.IO;
using System.Text;

namespace DropIt
{
    // One slot, six different jobs. Never transfer an ordinary V1 balance to
    // another account. Only a player who already paid its sole debit (Průsvit)
    // can use the bench; after that the old gross balance can only increase.
    internal interface ICampaignPartsStore
    {
        bool Read(out int owned);
        bool Add(int expected,int next);
    }

    internal sealed class CampaignPartsFile : ICampaignPartsStore
    {
        readonly string file;
        const string Header="DROPIT-WORKBENCH-1:";
        internal CampaignPartsFile(string root)=>file=Path.Combine(root,CampaignWalletFile.Namespace,"fitted-parts-v1.txt");
        static bool Io(Exception e)=>e is IOException||e is UnauthorizedAccessException||e is NotSupportedException||e is System.Security.SecurityException;
        public bool Read(out int owned)
        {
            owned=0;
            try
            {
                using var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
                if(f.Length!=Header.Length+1&&f.Length!=Header.Length+3)return false;
                using var r=new StreamReader(f,Encoding.ASCII,false);string s=r.ReadToEnd();
                if(!s.StartsWith(Header,StringComparison.Ordinal))return false;
                char c=s[Header.Length];int value=c>='1'&&c<='7'?c-'0':c>='A'&&c<='V'?c-'A'+10:-1;
                if(s.Length==Header.Length+3)
                {
                    if(c!='#'||!int.TryParse(s.Substring(Header.Length+1),System.Globalization.NumberStyles.AllowHexSpecifier,
                        System.Globalization.CultureInfo.InvariantCulture,out value)||value<32||
                        s.Substring(Header.Length+1)!=value.ToString("X2",System.Globalization.CultureInfo.InvariantCulture))return false;
                }
                if(!ValidMask(value)||value==0)return false;
                owned=value;return true;
            }
            catch(FileNotFoundException){return true;}catch(DirectoryNotFoundException){return true;}
            catch(Exception e) when(Io(e)){return false;}
        }
        // Old one-byte decimal 1..7 and C..F stay valid. A..V extends the format
        // without accepting isolated anchor bits or altering existing files.
        // Extended states use two uppercase hex digits; bit 64 also requires the coupler.
        internal static bool ValidMask(int mask)=>mask>=0&&mask<=127&&((mask&8)==0||(mask&4)!=0)&&((mask&64)==0||(mask&2)!=0);
        public bool Add(int expected,int next)
        {
            if(!ValidMask(expected)||!ValidMask(next)||next==0||(next&expected)!=expected||
                (next^expected)!=1&&(next^expected)!=2&&(next^expected)!=4&&(next^expected)!=8&&(next^expected)!=16&&(next^expected)!=32&&(next^expected)!=64)return false;
            string temp=null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                using var held=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                if(!Read(out int now)||now!=expected)return false;
                temp=file+"."+Guid.NewGuid().ToString("N")+".stage";
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {var b=Encoding.ASCII.GetBytes(Header+(next>=32?"#"+next.ToString("X2",System.Globalization.CultureInfo.InvariantCulture):((char)(next<10?'0'+next:'A'+next-10)).ToString()));f.Write(b,0,b.Length);f.Flush(true);}
                if(now==0)File.Move(temp,file);else File.Replace(temp,file,null);
                return true;
            }
            catch(Exception e) when(Io(e)){return false;}
            finally{if(temp!=null)try{File.Delete(temp);}catch(Exception e)when(Io(e)){}}
        }
    }

    internal enum BenchPart { None=0, Scanner=1, Ram=2, Rotor=4, Anchor=8, Excursion=16, Pad=32, Timed=64 }

    internal readonly struct FurnitureSignal
    {
        internal readonly int Rank;internal readonly double X;internal readonly bool Found;
        internal FurnitureSignal(int rank,double x){Rank=rank;X=x;Found=true;}
        internal const double Window=.085;
        internal int Direction(double x)=>Math.Abs(x-X)<=Window?0:x<X?1:-1;
        internal static FurnitureSignal Find(TowerStack tower,int seen,ulong paid)
        {
            if(tower?.Recipe!=TowerRecipe.CampaignSlice||tower.Campaign==null)return default;
            int end=Math.Min(Math.Min(tower.Campaign.Ground,seen+32),tower.FloorCount);
            if(end<=CampaignCredits.FirstBrace||(paid&CampaignCredits.CabinetMask)==CampaignCredits.CabinetMask)return default;
            System.Collections.Generic.List<double> edges=null;
            for(int i=CampaignCredits.FirstBrace;i<end;i++)
            {
                var m=tower[i];int group=(i-CampaignCredits.FirstBrace)/CampaignCredits.CabinetGroup;
                if((paid&(1UL<<group))!=0||m.Fixture is not (FloorFixture.Desk or FloorFixture.ExecutiveDesk or FloorFixture.Conference or FloorFixture.Bistro))continue;
                // Sample a real reachable strip, not a designated winning lane.
                // The pickup survey extends only
                // 32 floors past the confirmed depth. Check the advertised band including
                // fixed internal boundaries; the live collision still earns it.
                edges??=MassPickup.Boundaries(tower,end,actualShift:true);
                bool Good(double x)=>m.TouchesFixture(x)&&tower.PredictThrough(x,i+1)>i;
                for(int step=0;step<=60;step++)
                {
                    int k=step==0?0:((step+1)/2)*(step%2==1?-1:1);
                    double x=m.FixtureX+k*.1,lo=x-Window,hi=x+Window;
                    if(lo < -Fall.AimLimit||hi>Fall.AimLimit||!Good(lo)||!Good(x)||!Good(hi))continue;
                    bool ok=true;double previous=lo;
                    foreach(double b in edges)
                    {
                        if(b<=previous)continue;if(b>=hi)break;
                        if(!Good(b)||!Good((previous+b)*.5)){ok=false;break;}
                        previous=b;
                    }
                    if(ok&&Good((previous+hi)*.5))return new FurnitureSignal(i,x);
                }
            }
            return default;
        }
    }

    internal sealed class CampaignBench : ICampaignEconomyFlow
    {
        internal const int ScannerCost=28,RamCost=16,RotorCost=20,AnchorCost=24,ExcursionCost=18,PadCost=22,TimedCost=18;
        internal const string ScannerId="read.fixture",RamId="strike.coupler",RotorId="steer.impulse",AnchorId="steer.anchor",ExcursionId="launch.kick",PadId="cross.pad",TimedId="strike.timed";
        readonly CampaignWallet wallet;readonly ICampaignPartsStore store;readonly IStrataStore strataStore;
        int savedStrata=-1,seenGate=-1,selectedPin=-1;StrataSnapshot layers;
        internal StrataSnapshot Layers=>layers;
        internal bool SawFormation=>layers!=null&&seenGate>=0&&layers.Map.First(layers.Initial)==seenGate;
        internal StrataMap.Gate SeenFormation=>layers.Map.Gates[seenGate];
        internal bool FormationsRequired=>strataStore!=null;
        internal bool AllSettled=>layers!=null&&Available&&layers.Map.First(layers.Initial)<0;
        internal int GuidedPin(double x,out int direction)
        {
            direction=0;if(!SawFormation)return -1;
            var g=SeenFormation;
            if(selectedPin<0||(g.Remaining(layers.Initial)&(1<<selectedPin))==0)return g.Guide(layers.Initial,x,out direction);
            double diff=g.Aim(selectedPin)-x;direction=Math.Abs(diff)<=.045?0:Math.Sign(diff);return selectedPin;
        }
        internal bool CyclePin()
        {
            if(current?.State!=Fall.Phase.Aiming||!SawFormation)return false;
            int first=GuidedPin(current.AimX,out _),allowed=SeenFormation.Remaining(layers.Initial);
            for(int k=1;k<3;k++){int p=(first+k)%3;if((allowed&(1<<p))!=0){selectedPin=p;return true;}}
            return false;
        }
        int owned;bool trusted;Fall current;long running;
        TowerStack lastTower;int lastDepth=-1;ulong lastPaid;
        int recorded=-1;double recordedX;TowerStack observed;bool adjusted;
        int roofPassage;
        internal int Berth {get;private set;}
        // The rotor is a choice instead of scanner/ram. Purchasing it
        // must not silently unlock their garage winch as a second upgrade.
        internal bool GarageReady=>HasSlot&&(owned&((int)BenchPart.Scanner|(int)BenchPart.Ram))!=0&&Berth>0&&roofPassage>Berth&&ReferenceEquals(current?.Stack,observed);
        internal bool StationChoice=>GarageReady&&running==0&&current.State!=Fall.Phase.Falling;
        internal bool ChangeStation()
        {
            if(!StationChoice||!current.SetGarageLaunch(current.LaunchRank==0?Berth:0))return false;
            UpdateSignal();
            return true;
        }
        MassPickup strike;
        internal MassPickup Target
        {
            get
            {
                if(!HasSlot||recorded<0||current?.LaunchRank!=0||!ReferenceEquals(current.Stack,observed))return default;
                if(!adjusted){strike=MassPickup.AtRecordedBrace(observed,recorded,recordedX);adjusted=true;}
                return strike;
            }
        }
        internal FurnitureSignal Signal {get;private set;}
        internal BenchPart Equipped {get;private set;}
        internal bool HasSlot=>Available&&wallet.Profile.Insight;
        internal int Owned=>owned;
        internal static int Cost(BenchPart p)=>p==BenchPart.Scanner?ScannerCost:p==BenchPart.Ram?RamCost:p==BenchPart.Rotor?RotorCost:p==BenchPart.Anchor?AnchorCost:p==BenchPart.Excursion?ExcursionCost:p==BenchPart.Pad?PadCost:p==BenchPart.Timed?TimedCost:0;
        internal static BenchPart Part(string id)=>id==ScannerId?BenchPart.Scanner:id==RamId?BenchPart.Ram:id==RotorId?BenchPart.Rotor:id==AnchorId?BenchPart.Anchor:id==ExcursionId?BenchPart.Excursion:id==PadId?BenchPart.Pad:id==TimedId?BenchPart.Timed:BenchPart.None;
        static int Debits(int set)=>((set&1)!=0?ScannerCost:0)+((set&2)!=0?RamCost:0)+((set&4)!=0?RotorCost:0)+((set&8)!=0?AnchorCost:0)+((set&16)!=0?ExcursionCost:0)+((set&32)!=0?PadCost:0)+((set&64)!=0?TimedCost:0);
        internal CampaignBench(CampaignWallet wallet,ICampaignPartsStore store,IStrataStore strataStore=null)
        {
            this.wallet=wallet??throw new ArgumentNullException(nameof(wallet));this.store=store??throw new ArgumentNullException(nameof(store));
            this.strataStore=strataStore;
            trusted=store.Read(out owned)&&CampaignPartsFile.ValidMask(owned)&&(owned==0||wallet.Profile.Insight&&wallet.Profile.Balance>=Debits(owned))&&
                (strataStore==null||strataStore.Read(out savedStrata)&&(savedStrata==-1||StrataMap.Valid(savedStrata)));
        }
        public bool Available=>trusted&&wallet.Available;
        public bool CanBuy=>Available&&wallet.CanBuy;
        public bool CanPractice=>Available&&wallet.CanPractice;
        public EconomyProfile Profile
        {
            get{var p=wallet.Profile;return new EconomyProfile(p.Revision,Available?p.Balance-Debits(owned):0,p.Warmup,p.Risk,p.Catch,p.Insight,p.Receipt);}
        }
        internal bool Has(BenchPart p)=>p!=BenchPart.None&&(owned&(int)p)!=0;
        internal void Layout(Fall f)
        {
            if(!ReferenceEquals(observed,f?.Stack))
            {
                observed=f?.Stack;excursionCourse=ExcursionCourse.Find(observed);recorded=-1;adjusted=false;strike=default;roofPassage=0;seenGate=selectedPin=-1;Berth=Fall.GarageBerth(observed);
                if(strataStore!=null&&observed!=null)
                {
                    var map=new StrataMap(observed);trusted&=map.Complete;
                    layers=null;
                    if(map.Complete)
                    {
                        int bits=savedStrata<0?map.PreserveOldDepth(wallet.OpenHistory):savedStrata;
                        if(map.Consistent(bits))layers=new StrataSnapshot(map,bits);else trusted=false;
                    }
                }
            }
            current=f;BindLayers(f);UpdateSignal();
        }
        internal bool BindLayers(Fall f)=>strataStore==null||Available&&layers!=null&&ReferenceEquals(f?.Stack,layers.Map.Tower)&&f.BindStrata(layers);
        bool WriteLayers(int next)
        {
            if(savedStrata==next)return true;
            if(!strataStore.Save(savedStrata,next))
            {
                if(!strataStore.Read(out int live)||!layers.Map.Consistent(live)||(live&next)!=next)
                {trusted=false;return false;}
                next=live;
            }
            savedStrata=next;layers=new StrataSnapshot(layers.Map,next);return true;
        }
        void UpdateSignal()
        {
            if(!HasSlot||current?.Stack==null||current.LaunchRank!=0||!CampaignCredits.IsFull(current)){Signal=default;lastTower=null;return;}
            if(ReferenceEquals(lastTower,current.Stack)&&lastDepth==wallet.OpenHistory&&lastPaid==wallet.FixtureHistory)return;
            lastTower=current.Stack;lastDepth=wallet.OpenHistory;lastPaid=wallet.FixtureHistory;
            Signal=FurnitureSignal.Find(lastTower,lastDepth,lastPaid);
        }
        ExcursionCourse excursionCourse;
        internal ExcursionCourse OutsideCourse=>excursionCourse;
        internal bool HasJob(BenchPart p)=>HasSlot&&current!=null&&CampaignCredits.IsFull(current)&&
            (p==BenchPart.Timed?Has(BenchPart.Ram)&&wallet.OpenHistory>=12:p==BenchPart.Pad?wallet.OpenHistory>=12:p==BenchPart.Excursion?excursionCourse!=null&&wallet.OpenHistory>=excursionCourse.Covered:p==BenchPart.Anchor?Has(BenchPart.Rotor)&&wallet.OpenHistory>=12:p==BenchPart.Scanner?Signal.Found:p==BenchPart.Rotor?wallet.OpenHistory>CampaignCredits.FirstBrace:p==BenchPart.Ram&&Target.Enabled);
        internal bool CanOrder(BenchPart p)=>HasJob(p)&&!Has(p)&&running==0&&current.State!=Fall.Phase.Falling&&Profile.Balance>=Cost(p);
        internal WorkshopIntent Intent(string id)
        {
            var p=Part(id);
            if(CanOrder(p))return p==BenchPart.Timed?WorkshopIntent.BuyTimed:p==BenchPart.Pad?WorkshopIntent.BuyPad:p==BenchPart.Excursion?WorkshopIntent.BuyExcursion:p==BenchPart.Anchor?WorkshopIntent.BuyAnchor:p==BenchPart.Scanner?WorkshopIntent.BuyScanner:p==BenchPart.Rotor?WorkshopIntent.BuyRotor:WorkshopIntent.BuyRam;
            if(CanFit(p))return p==BenchPart.Timed?WorkshopIntent.FitTimed:p==BenchPart.Pad?WorkshopIntent.FitPad:p==BenchPart.Excursion?WorkshopIntent.FitExcursion:p==BenchPart.Anchor?WorkshopIntent.FitAnchor:p==BenchPart.Scanner?WorkshopIntent.FitScanner:p==BenchPart.Rotor?WorkshopIntent.FitRotor:WorkshopIntent.FitRam;
            return WorkshopIntent.None;
        }
        int goalOptions=-1,goalBalance=-1;string nextGoal;
        internal string Goal()
        {
            if(!HasSlot||running!=0||current==null||current.State==Fall.Phase.Falling||current.LaunchRank!=0)return null;
            int options=(!Has(BenchPart.Scanner)&&HasJob(BenchPart.Scanner)?1:0)|(!Has(BenchPart.Ram)&&HasJob(BenchPart.Ram)?2:0)|
                (!Has(BenchPart.Rotor)&&HasJob(BenchPart.Rotor)?4:0)|(!Has(BenchPart.Anchor)&&HasJob(BenchPart.Anchor)?8:0)|(!Has(BenchPart.Excursion)&&HasJob(BenchPart.Excursion)?16:0)|(!Has(BenchPart.Pad)&&HasJob(BenchPart.Pad)?32:0)|(!Has(BenchPart.Timed)&&HasJob(BenchPart.Timed)?64:0);
            int balance=Profile.Balance;
            if(goalOptions!=options||goalBalance!=balance)
            {goalOptions=options;goalBalance=balance;nextGoal=GoalFor(options,balance);}
            return nextGoal;
        }
        static string GoalFor(int options,int balance)
        {
            bool s=(options&1)!=0&&balance>=ScannerCost,r=(options&2)!=0&&balance>=RamCost;
            if((options&64)!=0&&balance>=TimedCost&&(options&63)==0)return "P, 7: Na čas.";
            if((options&32)!=0&&balance>=PadCost&&(options&31)==0)return "P, 6: Cílený odraz.";
            if((options&16)!=0&&balance>=ExcursionCost)return "P, 5: Vnějším obloukem.";
            if((options&8)!=0&&balance>=AnchorCost)return "P, 4: Pevný bod za "+AnchorCost+" Cr.";
            if((options&4)!=0&&balance>=RotorCost)
                return s&&r?"P: 1 Stíny, 2 Ráz, 3 Impuls.":s?"P: 1 Stíny / 3 Impuls.":r?"P: 2 Ráz / 3 Impuls.":"P, 3: Boční impuls.";
            if(s||r)return s&&r?"P: Stíny (1) / Ráz (2).":s?"P, 1: Stíny nábytku.":"P, 2: Rázová spojka.";
            // A real, currently usable option is just out of reach; never
            // claim an unavailable tool or promise coins for a duplicate run.
            if((options&8)!=0&&balance<AnchorCost)return "Pevný bod: chybí "+(AnchorCost-balance)+" Cr.";
            if((options&1)!=0&&balance<ScannerCost)return "Stíny: chybí "+(ScannerCost-balance)+" Cr.";
            if((options&2)!=0&&balance<RamCost)return "Ráz: chybí "+(RamCost-balance)+" Cr.";
            if((options&4)!=0&&balance<RotorCost)return "Impuls: chybí "+(RotorCost-balance)+" Cr.";
            if((options&16)!=0&&balance<ExcursionCost)return "Výlet: chybí "+(ExcursionCost-balance)+" Cr.";
            return null;
        }
        internal bool CanFit(BenchPart p)=>HasSlot&&Has(p)&&running==0&&current!=null&&current.State!=Fall.Phase.Falling&&(Equipped==p||HasJob(p));
        internal bool Fit(BenchPart p)
        {
            if(!CanFit(p))return false;
            Equipped=Equipped==p?BenchPart.None:p;
            return true;
        }
        internal EconomyPurchase Order(BenchPart p)
        {
            if(!Available)return EconomyPurchase.Unavailable;
            if(Has(p))return EconomyPurchase.Owned;
            if(!HasJob(p)||running!=0||current.State==Fall.Phase.Falling)return EconomyPurchase.NotReady;
            if(Profile.Balance<Cost(p))return EconomyPurchase.NotEnough;
            int next=owned|(int)p;
            if(!store.Add(owned,next))
            {
                // Refuse the stale edit. A subsequent deliberate click may use
                // refreshed stock, but cannot repeat a debit or confirm for free.
                trusted=store.Read(out int live)&&CampaignPartsFile.ValidMask(live)&&(live&owned)==owned&&wallet.Profile.Balance>=Debits(live);
                if(trusted)owned=live;
                return EconomyPurchase.Unavailable;
            }
            owned=next;return EconomyPurchase.Bought;
        }
        internal bool RazInThisTower=>HasSlot&&Equipped==BenchPart.Ram&&Has(BenchPart.Ram)&&HasJob(BenchPart.Ram);
        internal bool RotorInThisTower=>HasSlot&&(Equipped==BenchPart.Rotor||AnchorInThisTower)&&Has(BenchPart.Rotor)&&HasJob(BenchPart.Rotor);
        internal bool ExcursionInThisTower=>Equipped==BenchPart.Excursion&&Has(BenchPart.Excursion)&&HasJob(BenchPart.Excursion)&&current?.LaunchRank==0;
        internal bool UseExcursion(Fall f,int direction,bool focused)=>focused&&running!=0&&ExcursionInThisTower&&
            ReferenceEquals(f,current)&&ReferenceEquals(f.Excursion,excursionCourse)&&f.FlyOutside(direction);
        internal bool UseExcursionMomentum(Fall f,bool focused)=>focused&&running!=0&&ExcursionInThisTower&&
            ReferenceEquals(f,current)&&ReferenceEquals(f.Excursion,excursionCourse)&&f.TryExcursionMomentum();
        internal int TimedStopAt(double x)=>TimedInThisTower&&recorded>=current.LaunchRank&&
            ReferenceEquals(current.Stack,observed)&&Math.Abs(recordedX-x)<=.00001?recorded:-1;
        internal bool TimedInThisTower=>HasSlot&&Equipped==BenchPart.Timed&&Has(BenchPart.Timed)&&HasJob(BenchPart.Timed);
        internal bool UseTimed(Fall f,bool focused)=>focused&&running!=0&&TimedInThisTower&&ReferenceEquals(f,current)&&f.TimedFitted&&f.KeyTimed();
        internal bool PadInThisTower=>HasSlot&&Equipped==BenchPart.Pad&&Has(BenchPart.Pad)&&HasJob(BenchPart.Pad);
        internal bool UsePad(Fall f,int direction,bool focused)=>focused&&running!=0&&PadInThisTower&&
            ReferenceEquals(f,current)&&f.PadFitted&&f.ArmPad(direction);
        internal bool AnchorInThisTower=>HasSlot&&Equipped==BenchPart.Anchor&&Has(BenchPart.Anchor)&&HasJob(BenchPart.Anchor);
        internal static int RotorEdge(bool leftDown,bool rightDown)=>leftDown==rightDown?0:leftDown?-1:1;
        internal bool UseRotor(Fall f,int direction,bool focused)=>focused&&running!=0&&RotorInThisTower&&
            ReferenceEquals(f,current)&&f.RotorFitted&&f.AnchorFitted==AnchorInThisTower&&
            (f.CanRecall(direction)?f.RecallAnchor(direction):f.FireRotor(direction));
        public long Begin(Fall f)
        {
            if(!Available||!ReferenceEquals(f,current)||running!=0)return 0;
            if(f.TimedFitted&&!TimedInThisTower)return 0;
            if(f.PadFitted&&!PadInThisTower)return 0;
            if(f.RotorFitted&&(!RotorInThisTower||f.AnchorFitted!=AnchorInThisTower))return 0;
            if(f.ExcursionFitted&&(!ExcursionInThisTower||!ReferenceEquals(f.Excursion,excursionCourse)))return 0;
            if(f.LaunchRank!=0&&(!GarageReady||f.LaunchRank!=Berth||f.HasCampaignRaz))return 0;
            if(f.HasCampaignRaz&&(!RazInThisTower||!f.BenchStrike||Target.Storey!=f.Pickup.Storey||Target.X!=f.Pickup.X))return 0;
            if(strataStore!=null)
            {
                // No save on browsing. Capture legacy migration only on a real release.
                if(f.State!=Fall.Phase.Falling||f.Time!=0||f.Count!=0||layers==null||
                    !WriteLayers(layers.Initial)||!BindLayers(f))return 0;
            }
            if(f.TimedFitted)return running=wallet.BeginWithTimed(f,f.LaunchRank,layers);
            if(f.PadFitted)return running=wallet.BeginWithPad(f,f.LaunchRank,layers);
            if(f.ExcursionFitted)return running=wallet.BeginWithExcursion(f,layers);
            if(f.RotorFitted)return running=wallet.BeginWithFittedRotor(f,f.LaunchRank,layers);
            if(f.LaunchRank!=0)return running=wallet.BeginAtGarage(f,Berth,layers);
            running=layers!=null?wallet.BeginForStrata(f,layers,f.HasCampaignRaz):
                f.HasCampaignRaz?wallet.BeginWithOwnedRaz(f):wallet.Begin(f);return running;
        }
        public EconomyFinish Finish(long attempt,Fall f)
        {
            if(!Available||attempt!=running||attempt==0)return EconomyFinish.None;
            var result=wallet.Finish(attempt,f);
            if(result==EconomyFinish.Paid)
            {
                running=0;
                if(layers!=null)
                {
                    if(f.NewStrata!=0&&!WriteLayers(layers.Initial|f.NewStrata))return EconomyFinish.Unavailable;
                    int active=layers.Map.First(layers.Initial),next=layers.Map.IdAt(f.StopFloor);
                    if(next==active){if(next!=seenGate||f.NewStrata!=0)selectedPin=-1;seenGate=next;}
                    else if(seenGate!=active){selectedPin=-1;seenGate=-1;}
                    // Missing a known chamber on a different line does not erase the player's map.
                }
                if(f.LaunchRank==0&&ReferenceEquals(f.Stack,observed))roofPassage=Math.Max(roofPassage,f.SurveyRank);
                // Keep a charged retry bound to the same learned gate. A
                // neutral real stop can teach a different gate on this seed.
                if(f.LaunchRank==0&&!f.HasCampaignRaz&&f.RotorSpent==0&&f.PadSpent==0&&f.TimedKeys==0&&f.ExcursionGap==0&&f.Count>0&&ReferenceEquals(f.Stack,observed))
                {
                    var hit=f.Events[f.Count-1];
                    if(!hit.Open&&!hit.Bypassed&&!hit.IsFixture&&!hit.IsCoreTarget&&hit.Storey==f.StopFloor&&
                        observed[hit.Storey].Material==FloorMaterial.Braced&&(recorded!=hit.Storey||recordedX!=hit.X))
                    {recorded=hit.Storey;recordedX=hit.X;adjusted=false;}
                }
                UpdateSignal();
            }
            return result;
        }
        public void Cancel(){running=0;wallet.Cancel();}
        public EconomyPurchase BuyInsight()
        {var v=Available?wallet.BuyInsight():EconomyPurchase.Unavailable;if(v==EconomyPurchase.Bought)UpdateSignal();return v;}
    }
}

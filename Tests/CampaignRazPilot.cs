using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DropIt;

internal static class CampaignRazPilotAudit
{
    const ulong Shells=3839;
    static int checks, falls, held;
    static void Check(bool yes,string condition)
    {checks++;if(!yes)throw new InvalidOperationException(condition);}
    static TowerStack Course(uint seed)=>CampaignFull.Build(seed,Shells,true,true,true,true);
    sealed class Memory : ICampaignWalletStore
    {
        public CampaignWalletState State;
        public int Writes;
        public bool TryLoad(out CampaignWalletState s){s=State;return true;}
        public bool TryCommit(in CampaignWalletState a,in CampaignWalletState b)
        {
            if(!a.Same(State)||!b.Valid||b.Revision!=a.Revision+1)return false;
            State=b;Writes++;return true;
        }
    }
    static Fall Aim(TowerStack map,double x,bool enable=false,bool dev=false)
    {
        var f=new Fall();
        Check(f.SetStack(map,developerMass:dev),"real layout installed");
        f.Aim(x);
        if(enable)Check(f.BindCampaignRaz(true),"actual certified pickup mounted");
        return f;
    }
    static int Step(Fall f,int rate=20,double delay=.25,bool arm=false,bool stall=false)
    {
        double after=0;int accepted=0;
        for(int i=0;i<rate*380&&f.State==Fall.Phase.Falling;i++)
        {
            if(f.Charge==Fall.ChargePhase.Ready)
            {
                if(arm&&after>=delay&&f.ArmCharge())
                {accepted++;Check(!f.ArmCharge(),"same edge cannot spend twice");}
                after+=1d/rate;
            }
            f.Tick(stall&&i==7?.183:1d/rate);
        }
        Check(f.State==Fall.Phase.Stopped&&f.Count>0,"natural real stop");falls++;
        return accepted;
    }
    static EconomyReceipt Earn(EconomyFlow w,Fall f,double x,bool stock=false,bool arm=false)
    {
        f.Aim(x);
        Check(f.BindCampaignRaz(stock)==stock,"actual run invitation controls the binding");
        Check(f.Release(),"actual roof release");
        w.Begin(f);Check(w.Finish(f)==EconomyFinish.None,"fall in progress has no receipt");
        Check(Step(f,arm:arm)==(arm?1:0),"first recorded eligible press");
        Check(w.Finish(f)==EconomyFinish.Paid&&w.Finish(f)==EconomyFinish.None,"single proper receipt");
        return w.Profile.Receipt;
    }
    static string Tape(Fall f)=>string.Join("/",Enumerable.Range(0,f.Count).Select(i=>{
        var h=f.Events[i];
        return FormattableString.Invariant(
            $"{h.Floor}:{h.Storey}:{h.X:R}:{h.Time:R}:{h.Speed:R}:{h.Energy:R}:{h.Resistance:R}:{h.Open}:{h.Boosted}:{h.Bypassed}");
    }));
    static void ModeGuards()
    {
        string[] live={"dropit","-campaignSlice",CampaignWalletEntry.Flag,CampaignWalletEntry.RazFlag};
        var f=Aim(Course(41),0);
        Check(CampaignWalletEntry.Allows(live,true,true,false,f)&&CampaignWalletEntry.WantsRaz(live),"explicit natural desktop scope");
        Check(!CampaignWalletEntry.Allows(live.Skip(2).ToArray(),true,true,false,f)&&
              !CampaignWalletEntry.Allows(live.Take(2).Append(CampaignWalletEntry.RazFlag).ToArray(),true,true,false,f),
              "cannot imply campaign or wallet");
        Check(!CampaignWalletEntry.Allows(live,false,true,false,f)&&!CampaignWalletEntry.Allows(live,true,true,true,f)&&
              !CampaignWalletEntry.Allows(live,true,false,false,f),"desktop, proof and requested layout fenced");
        foreach(string flag in new[]{CampaignWalletEntry.RazFlag,"-campaignCore51CopyV1","-campaignCore51Pilot",
            "-campaignCore51Preview","-campaignProof","-campaignWalletProof","-razProof","-devInfiniteMass","-devBoard",
            "-fastStartPilot","-shortTower","-layoutSeed","-layoutSeed=bad","-economyFlat24Pilot","-batchmode",
            "-campaignMicro","-rewind","-replay"})
            Check(!CampaignWalletEntry.Allows(live.Append(flag).ToArray(),true,true,false,f),"fenced "+flag);
        Check(CampaignWalletEntry.Allows(live.Append("-campaignRazPractice").ToArray(),true,true,false,f),
            "free isolated practice can coexist and cannot create ledger authority");
        var dev=Aim(Course(41),0,dev:true);
        Check(!dev.BindCampaignRaz(true)&&!CampaignWalletEntry.Allows(live,true,true,false,dev),"no DEV bind or wallet");
        var practice=new Fall();
        Check(practice.SetRazShortPractice(TowerStack.ComposeRazShortPractice())&&!practice.BindCampaignRaz(true)&&
            !CampaignWalletEntry.Allows(live,true,true,false,practice),"real three-floor practice is not a campaign");
        Check(practice.Release()&&Step(practice,arm:true)==1&&practice.Events.Take(practice.Count).Any(x=>x.Boosted)&&
            !CampaignCredits.Evidence(practice,out _,out _,allowRaz:true),
            "short practice can use authentic stock but never award campaign money");
        Check(!CampaignWalletEntry.Allows(live,true,true,false,Aim(UpperTower.Compose(41,UpperProfile.Mixed24,Shells,true,true,true,true),0)),
              "ordinary 24 never shares scope");
    }
    static void Authentic()
    {
        var t=Course(41); var slot=t.CampaignRaz;
        Check(slot.Enabled&&Math.Abs(slot.X-2.8)<1e-8&&slot.Storey==19&&slot.HalfWidth==.13&&
            slot.Storey==slot.UsefulSlab&&t[slot.Storey].Material==FloorMaterial.Braced,
            "seed 41 honest narrow opportunity at actual second brace; no new course");
        var old=new Memory();var candidate=new CampaignWallet(old,razPilot:true);
        var flow=new EconomyFlow(candidate);
        var denied=Aim(t,slot.X,true);Check(denied.Release()&&candidate.Begin(denied)==0,
            "no campaign loan before durable paid introduction, even if caller prepares a socket");
        Check(Step(denied,arm:true)==1&&candidate.Finish(1,denied)==EconomyFinish.None&&old.Writes==0,
            "legitimate powered physics alone cannot mint Cr");
        var first=Aim(t,-2.4);
        Check(Earn(flow,first,-2.4).Total==8&&flow.CanCampaignPractice&&first.Depth==18&&!first.HasCampaignRaz,
            "genuine stopped 18m +8, independent of global/initial availability");
        Check(Earn(flow,first,-2.4).Total==0&&old.State.VerifiedIntro&&old.State.Balance==8&&
            first.Depth==18&&old.Writes==2,"shallow duplicate route is a valid zero-Cr receipt");
        var neutral=Aim(t,slot.X);
        Check(neutral.Release(),"neutral same X");Step(neutral);
        var inactive=Aim(t,slot.X,true);
        var baseReceipt=Earn(flow,inactive,slot.X,stock:true);
        Check(inactive.Depth==120&&neutral.Depth==inactive.Depth&&Tape(neutral)==Tape(inactive)&&
            inactive.Charge==Fall.ChargePhase.Ready&&baseReceipt.Total==13&&old.State.Balance==21,
            "presence/collection alone is bit-identical to no installed boost and earns only old damage");
        Check(!inactive.ArmCharge(),"can't arm after physical stop");
        var used=Earn(flow,inactive,slot.X,stock:true,arm:true);
        int hit=Enumerable.Range(0,inactive.Count).Single(i=>inactive.Events[i].Boosted);
        Check(inactive.Depth==198&&inactive.OpenedCount==32&&inactive.SpentCampaignRaz&&inactive.ProvesCampaignRaz(hit)&&
            inactive.Events[hit].Storey==19&&inactive.Events[hit].Open&&
            used.Total==3&&used.Slabs==3&&used.Fixtures==0&&used.Risk==0&&used.Catch==0&&
            old.State.Balance==24&&old.State.DeepestOpen==32,
            "only actual new slab groups pay 120→198 m, +3, no pickup bonus and no second milestone");
        Check(!CampaignCredits.Evidence(inactive,out _,out _)&&
            CampaignCredits.Evidence(inactive,out int open,out _,allowRaz:true)&&open==32,
            "only optional wallet accepts exact real authenticated spend");
        Check(Earn(flow,inactive,slot.X,stock:true,arm:true).Total==0&&old.State.Balance==24,
            "repeat pickup and real high route can still finish, no duplicate Cr");
        Check(flow.BuyInsight()==EconomyPurchase.Bought&&flow.Profile.Insight&&flow.Profile.Balance==16&&
            flow.BuyInsight()==EconomyPurchase.Owned,"existing one debit only, not a Ráz price");
    }
    static void ProvenanceAndSingleWrite()
    {
        var t=Course(42); var slot=t.CampaignRaz; var old=new Memory();var ledger=new CampaignWallet(old,razPilot:true);
        var flow=new EconomyFlow(ledger);var f=Aim(t,slot.X);
        Check(slot.Enabled&&slot.Storey==2&&slot.HalfWidth==.24&&Earn(flow,f,slot.X).Total==8,
            "seed 42 supports first-brace witness after authentic +8");
        Check(f.BindCampaignRaz(false)==false,"can't rewrite stopped run with next stock");
        Check(f.Retry()&&f.BindCampaignRaz(true)&&!f.ForcePickupForProof(slot.X)&&!f.ArmCharge(),
            "Retry can prepare legitimate future stock only at true roof release, not free pre-arm");
        long real=ledger.Begin(f);Check(real>0,"valid live lease");
        Check(Step(f,arm:true)==1&&ledger.Finish(real-1,f)==EconomyFinish.Duplicate&&old.Writes==1,
            "old receipt serial cannot settle new fall");
        var external=Aim(t,slot.X,true);
        Check(external.Release()&&Step(external,arm:true)==1&&ledger.Finish(real,external)==EconomyFinish.None&&old.Writes==1,
            "same seed and same trace are not same campaign body or lease");
        Check(!f.BindCampaignRaz(true),"no bind on paid stop");
        int exact=Enumerable.Range(0,f.Count).Single(i=>f.Events[i].Boosted);
        var contact=f.Events[exact];var fixture=f.Events[0];
        f.Events[0]=new Fall.Impact(fixture.Floor,fixture.X,fixture.Time,fixture.Speed,fixture.NominalResistance,
            storey:fixture.Storey,boost:true);
        Check(ledger.Finish(real,f)==EconomyFinish.None&&old.Writes==1,
            "forged secondary boosted row is denied even with one true Ráz");
        f.Events[0]=fixture;
        f.Events[exact]=new Fall.Impact(contact.Floor,contact.X,contact.Time,contact.Speed,contact.NominalResistance,storey:contact.Storey);
        Check(ledger.Finish(real,f)==EconomyFinish.None&&old.Writes==1,
            "stripped authentic boost can't claim it as an ordinary row");
        f.Events[exact]=new Fall.Impact(contact.Floor,contact.X,contact.Time,contact.Speed+.015,contact.NominalResistance,
            storey:contact.Storey,boost:true);
        Check(ledger.Finish(real,f)==EconomyFinish.None&&old.Writes==1,
            "changing actual stamped energy invalidates settlement");
        f.Events[exact]=contact;
        Check(ledger.Finish(real,f)==EconomyFinish.Paid&&ledger.Finish(real,f)==EconomyFinish.Duplicate&&old.Writes==2&&
            old.State.Receipt.Total==12&&old.State.Balance==20&&old.State.Receipt.Risk==6&&old.State.Receipt.Slabs==4,
            "assisted first genuinely broken brace yields its original +6 once, actual groups and fixture only");
        Check(f.Retry()&&f.BindCampaignRaz(true),"new transient run");
        long cancelled=ledger.Begin(f);Check(cancelled>real,"new lease");
        while(f.Count<1)f.Tick(.05);
        Check(!f.BindCampaignRaz(true),"interrupted run cannot install a second stock");
        ledger.Cancel();Step(f,arm:true);
        Check(ledger.Finish(cancelled,f)==EconomyFinish.None&&old.Writes==2,"aborted genuine boost never writes");
        var forbidden=Aim(t,slot.X);
        Check(forbidden.ForcePickupForProof(slot.X)&&forbidden.Release(),"legacy practice/diagnostic pickup induction");
        long notCredited=ledger.Begin(forbidden);
        Check(Step(forbidden,arm:true)==1&&notCredited>0&&
            ledger.Finish(notCredited,forbidden)==EconomyFinish.None&&old.Writes==2,
            "forced ordinary pickup cannot prove full-campaign provenance");
        ledger.Cancel();
        var lateInstall=Aim(t,slot.X);
        Check(lateInstall.Release(),"ordinary roof release");
        long oldConfiguration=ledger.Begin(lateInstall);
        Check(oldConfiguration>0&&lateInstall.BindCampaignRaz(true)&&Step(lateInstall,arm:true)==1&&
            ledger.Finish(oldConfiguration,lateInstall)==EconomyFinish.None&&old.Writes==2,
            "a late equipment binding cannot rewrite the already started lease");
        ledger.Cancel();
        var legacyAuthority=new CampaignWallet(old);
        Check(external.Retry()&&legacyAuthority.Begin(external)==0,"old authority fails before accepting pilot-bound active body");
        Check(!CampaignCredits.Evidence(f,out _,out _),"old V1 and Core path reject all boosted rows");
        Check(flow.CanCampaignPractice&&old.State.Balance==20,"proof did not destroy existing funds");
    }
    static void DurableAndIndependent()
    {
        string root=Directory.CreateTempSubdirectory("dropit-raz-pilot-audit-").FullName;
        try
        {
            var t=Course(42);double x=t.CampaignRaz.X;
            var old=new CampaignWalletFile(root);
            var baseline=new EconomyFlow(new CampaignWallet(old));
            Check(Earn(baseline,Aim(t,x),x).Total==8,"real V1 path distinct from test");
            string oldPath=Path.Combine(root,CampaignWalletFile.Namespace,CampaignWalletFile.Filename);
            string razPath=Path.Combine(root,CampaignWalletFile.RazNamespace,CampaignWalletFile.Filename);
            var oldBytes=File.ReadAllBytes(oldPath);
            var v2=Directory.CreateDirectory(Path.Combine(root,"dropit-campaign-core51-pilot-v2")).FullName;
            string core=Path.Combine(v2,"untouched-sentinel");
            File.WriteAllText(core,"unowned at test");
            var razor=new CampaignWalletFile(root,razPilot:true);
            var live=new EconomyFlow(new CampaignWallet(razor,razPilot:true));
            Check(live.Profile.Balance==0&&!live.CanCampaignPractice&&!File.Exists(razPath),
                "no implicit migration, no file before authentic play");
            var f=Aim(t,x);
            Check(Earn(live,f,x).Total==8&&Earn(live,f,x,stock:true,arm:true).Total==12&&live.Profile.Balance==20,
                "same authentic seed through atomic isolated file");
            var snapshot=File.ReadAllBytes(razPath);
            var restored=new EconomyFlow(new CampaignWallet(new CampaignWalletFile(root,razPilot:true),razPilot:true));
            Check(restored.Available&&restored.Profile.Balance==20&&restored.CanCampaignPractice&&
                restored.Profile.Receipt.Total==12&&File.ReadAllBytes(razPath).SequenceEqual(snapshot),
                "reopen exact persisted Cr and intro, no writes on restore");
            using(var lockFile=new FileStream(razPath+".lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            {
                Check(restored.BuyInsight()==EconomyPurchase.Unavailable&&!restored.Available&&
                    File.ReadAllBytes(razPath).SequenceEqual(snapshot),"failed debit does not repair or change paid history");
            }
            restored=new EconomyFlow(new CampaignWallet(razor,razPilot:true));
            Check(Earn(restored,f,x,stock:true,arm:true).Total==0&&restored.Profile.Balance==20&&
                restored.Profile.Receipt.Attempt>live.Profile.Receipt.Attempt,"zero replay receipt survives reload, no farming");
            Check(File.ReadAllBytes(oldPath).SequenceEqual(oldBytes)&&File.ReadAllText(core)=="unowned at test"&&
                !CampaignWalletFile.Decode(File.ReadAllText(razPath),out _),"old V1/Core data untouched, decoder cannot conflate schemas");
            File.WriteAllBytes(razPath,oldBytes);
            var rejected=new EconomyFlow(new CampaignWallet(razor,razPilot:true));
            Check(!rejected.Available&&!rejected.CanCampaignPractice&&File.ReadAllBytes(razPath).SequenceEqual(oldBytes),
                "foreign/invalid schema fails closed instead of silently resetting");
        }
        finally {Directory.Delete(root,true);}
    }
    static uint Next(uint x)=>unchecked(1664525u*x+1013904223u);

    // Independent deterministic holdout names/fixed RNG; no response to the
    // observed outcomes or cherry-picked reroll. Geometry tests use real sweep.
    static void Holdout()
    {
        uint state=0x9b319a8du;
        int taken=0, unwinnable=0, depthMin=100, depthMax=0;
        for(int n=0;n<128;n++)
        {
            state=Next(state); var t=Course(state);var pick=t.CampaignRaz;
            Check(t.Fingerprint==Course(state).Fingerprint&&t.RouteKey==Course(state).RouteKey,
                "pickup selection does not mutate layout, seed or route");
            if(!pick.Enabled)
            {
                unwinnable++;
                var noSlot=Aim(t,0);
                Check(!noSlot.BindCampaignRaz(true)&&noSlot.CampaignRazPreview&&!noSlot.Pickup.Enabled,
                    "no verified lane means an honest practice invitation, not a false collectible");
                continue;
            }
            taken++;
            Check(pick.Storey<=MassPickup.CampaignLastGate&&pick.HalfWidth>=.13&&pick.LinesUp(pick.X),
                "offer bound to real accessible early gate, usable width");
            foreach(int rate in new[]{15,20,60,144})
                foreach(double p in new[]{pick.X-pick.HalfWidth+.0001,pick.X,pick.X+pick.HalfWidth-.0001})
                {
                    var ctl=Aim(t,p);Check(ctl.Release(),"same lane ordinary");Step(ctl,rate,stall:true);
                    var aux=Aim(t,p,enable:true);Check(aux.Release()&&Step(aux,rate,arm:false,stall:true)==0,
                        "same lane pickup without activation");
                    Check(ctl.StopFloor==pick.Storey&&Tape(ctl)==Tape(aux)&&
                        aux.Charge==Fall.ChargePhase.Ready,"pure presence does not alter any contact");
                    var use=Aim(t,p,enable:true);
                    Check(use.Release()&&Step(use,rate,delay:.25,arm:true,stall:true)==1&&
                        CampaignCredits.Evidence(use,out int open,out _,allowRaz:true)&&open==use.StopFloor,
                        "real sweep, genuine timed E, exact authorized stock at every sample");
                    int gain=use.StopFloor-ctl.StopFloor;
                    Check(gain>=1&&gain<=17,"one real local benefit, never a warp to ground");
                    depthMin=Math.Min(depthMin,gain);depthMax=Math.Max(depthMax,gain);held++;
                }
            var miss=Aim(t,Math.Max(-3,Math.Min(3,pick.X+(pick.X>=0?-.355:.355))),enable:true);
            Check(miss.Release()&&Step(miss,rate:20)==0&&!miss.Events.Any(h=>h.Boosted)&&!miss.SpentCampaignRaz,
                "after missing the actual narrow center nothing charges or credits");
        }
        Check(taken>=70&&unwinnable>0&&held==taken*12,"predeclared held coverage, no universal claim");
        Console.WriteLine($"Holdout: {taken}/128 have a legitimate bounded socket, {unwinnable}/128 deliberately none; {held} paired scenarios, gain {depthMin}–{depthMax} physical slabs.");
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        ModeGuards();Authentic();ProvenanceAndSingleWrite();DurableAndIndependent();
        if(args.Contains("--held"))Holdout();
        Console.WriteLine($"PASS {checks} assertions, {falls} actual falling bodies. No user save or Unity launch.");
    }
}

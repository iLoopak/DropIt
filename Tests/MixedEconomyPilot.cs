using DropIt;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class MixedEconomyPilot
{
    const EconomyPricing V1=EconomyPricing.FlatV1, V2=EconomyPricing.Trial12BandsV2,
        Flat=EconomyPricing.Mixed24FlatV3, Bands=EconomyPricing.Mixed24BandsV3;
    const ulong Shipped=3839;
    static int checks, falls, charged;
    static readonly int[] slabs={4,4,4,4,4,4,4,6,6,6,6,6,6,6,9,9,9,9,9,9,9};
    static readonly int[] fixtures={2,2,2,2,2,2,2,2,2,2,2,2,2,2,3,3,3,3,3,3,3};
    static void Check(bool success,string detail)
    {
        checks++;
        if(!success)throw new InvalidOperationException(detail);
    }
    static TowerStack Make(uint seed,UpperProfile profile=UpperProfile.Mixed24)
        =>UpperTower.Compose(seed,profile,Shipped,true,true,true,true);

    static Fall Run(TowerStack tower,double x,EconomyFlow flow=null,bool dev=false,
        bool cancel=false,bool boost=false,Fall foreign=null)
    {
        var f=new Fall();
        Check(f.SetStack(tower,developerMass:dev,allowPickup:true),"real deck did not install");
        f.Aim(x);Check(f.Release(),"reject normal launch");
        var before=flow?.Profile.Revision;
        if(flow!=null)
        {
            flow.Begin(f);
            if(foreign!=null)
            {
                flow.Contact(f,foreign.Events[0]); // stale payload before any impact
                Check(flow.Finish(foreign)==EconomyFinish.None,"another fall paid this account");
            }
            f.Contact+=e=>
            {
                flow.Contact(f,e);
                flow.Contact(f,e); // duplicate synchronous wake
                if(foreign!=null)
                {
                    flow.Contact(f,foreign.Events[foreign.Count-1]);
                    flow.Contact(foreign,foreign.Events[foreign.Count-1]);
                }
            };
        }
        bool aborted=false;
        for(int frame=0;frame<60*90&&f.State==Fall.Phase.Falling;frame++)
        {
            f.Tick(1d/60);
            if(boost&&f.Charge==Fall.ChargePhase.Ready&&f.State==Fall.Phase.Falling)
            {
                bool newCharge=f.ArmCharge();
                if(flow!=null&&newCharge)
                    Check(flow.Profile.Revision==before,"pickup or arm itself minted money");
            }
            if(cancel&&!aborted&&f.State==Fall.Phase.Falling&&f.OpenedCount>=2)
            {
                flow?.Cancel();
                aborted=true;
            }
        }
        Check(!cancel||aborted,"abort scenario never reached a real contact");
        Check(f.State==Fall.Phase.Stopped&&f.Count>0&&!f.Events[f.Count-1].Open,"missing a true physical stop");
        if(flow!=null)
        {
            Check(flow.Profile.Revision==before,"payout happened before true stop");
            bool eligible=!dev&&!cancel&&UpperTower.IsMixed(tower);
            Check(flow.Finish(f)==(eligible?EconomyFinish.Paid:EconomyFinish.None),"false settlement eligibility");
            Check(flow.Finish(f)==EconomyFinish.None,"completion committed twice");
        }
        falls++;
        return f;
    }
    static (int slab,int fixture) FromEvents(Fall f,bool bands)
    {
        var opened=new HashSet<int>();
        var lost=new HashSet<int>();
        for(int i=0;i<f.Count;i++)
        {
            var h=f.Events[i];
            if(!(h.Open&&!h.Bypassed&&h.Storey>=2&&h.Storey<=22))continue;
            if(h.IsFixture&&f.Stack[h.Storey].Fixture!=FloorFixture.None)lost.Add(h.Storey);
            else if(!h.IsFixture&&f.IsOpen(h.Storey))opened.Add(h.Storey);
        }
        return(opened.Sum(n=>bands?slabs[n-2]:4),lost.Sum(n=>bands?fixtures[n-2]:2));
    }
    static void Same(Fall a,Fall b)
    {
        Check(a.Stack.Fingerprint==b.Stack.Fingerprint&&a.StopFloor==b.StopFloor&&a.Depth==b.Depth&&
            a.X==b.X&&a.Time==b.Time&&a.Count==b.Count&&a.Charge==b.Charge,"economy changed real trajectory");
        for(int i=0;i<a.Count;i++)Check(a.Events[i].Equals(b.Events[i]),"cast had a different physical contact");
    }

    static void Scope()
    {
        for(int i=0;i<64;i++)
        {
            bool flat=(i&1)!=0,bands=(i&2)!=0,proof=(i&4)!=0,excluded=(i&8)!=0,app=(i&16)!=0,mixed=(i&32)!=0;
            var expected=flat==bands||excluded||!mixed?EconomyMode.Off:
                proof?EconomyMode.TestMemory:app?EconomyMode.LocalPilot:EconomyMode.Off;
            Check(EconomyEntry.ChooseMixed24(flat,bands,proof,excluded,app,mixed)==expected,
                "mode combination could open a wrong or live proof account");
        }

        // Independently enumerate counts per band, not the implementation's
        // subset-bit algorithm or legacy modulo envelope.
        var slabSums=new HashSet<int>();var fixtureSums=new HashSet<int>();
        for(int n=0;n<=7;n++)for(int j=0;j<=7;j++)for(int k=0;k<=7;k++)slabSums.Add(n*4+j*6+k*9);
        for(int n=0;n<=14;n++)for(int k=0;k<=7;k++)fixtureSums.Add(n*2+k*3);
        for(int s=-1;s<151;s++)for(int f=-1;f<59;f++)
        {
            Check(Mixed24Credits.AllowsTotals(Flat,s,f)==(s>=0&&s<=84&&s%4==0&&f>=0&&f<=42&&f%2==0),
                "flat receipt envelope drift");
            Check(Mixed24Credits.AllowsTotals(Bands,s,f)==(slabSums.Contains(s)&&fixtureSums.Contains(f)),
                "v3 rejected a plausible rank subset or accepted a wrapped number");
        }
        Check(!Mixed24Credits.AllowsTotals(Bands,long.MaxValue,7)&&!Mixed24Credits.AllowsTotals(Flat,80,long.MaxValue),
            "large untrusted subtotal wrapped");
        Check(!Trial12Bands.AllowsTotals(64,2)&&!Trial12Bands.AllowsTotals(133,7)&&
            new RunEconomy(new MemoryEconomyStore(),V2).Begin(23,2)==0,"old v2 guard widened");
        Check(UpperTower.MixedCount==Mixed24Credits.FinalRank+1,"profile changed: revalidate economy before activation");
    }

    static void Integrate()
    {
        var lesson=Make(41);
        var deep=Make(42);
        var alternate=TowerStack.Compose(42,TowerRecipe.OfficeLed,
            Enumerable.Range(0,deep.FloorCount).Select(i=>deep[i]).ToArray(),deep.CertifiedX);
        foreach(var price in new[]{Flat,Bands})
        {
            var store=new MemoryEconomyStore();
            var ledger=new RunEconomy(store,price);
            Check(ledger.Begin(11,2)==0&&ledger.Begin(22,2)==0&&ledger.Begin(24,2)==0&&ledger.Begin(107,2)==0,
                "attempt could be enrolled on a different tower");
            var flow=new EconomyFlow(store,price);
            Run(Make(41,UpperProfile.Trial12),0,flow);
            Run(alternate,deep.CertifiedX,flow);
            Run(lesson,0,flow,dev:true);
            Run(deep,deep.CertifiedX,flow,cancel:true);
            Check(flow.Profile.Revision==0,"special scene or abort wrote into pilot");
            var f=Run(lesson,0,flow);
            Check(f.Depth==18&&flow.Profile.Receipt.Credited==8&&flow.CanBuy,"first two real breaks don't fund tutorial purchase");
            Check(flow.BuyInsight()==EconomyPurchase.Bought&&flow.Profile.Balance==0&&
                flow.BuyInsight()==EconomyPurchase.Owned,"Průsvit not exactly 8 / idempotent");
            var middle=Run(lesson,-1.2);
            var repeat=Run(lesson,0,flow,foreign:middle);
            Same(f,repeat);
            Check(flow.Profile.Receipt.Credited==0&&flow.Profile.Balance==0,"same unpaid path farmed lesson twice");
            Run(lesson,-1.2,flow);
            bool b=price==Bands;
            var r=flow.Profile.Receipt;
            Check(r.Credited==(b?66:58)&&r.Risk==6&&r.Catch==0,"84 m first actual gate bonus");
            Run(deep,0,flow);
            r=flow.Profile.Receipt;
            Check(r.Credited==(b?132:90)&&r.Bonus==0,"132 m is a near-last stop, not the catch");
            Run(deep,-2.75,flow);
            r=flow.Profile.Receipt;
            Check(r.Credited==(b?146:96)&&r.Catch==6&&r.Slabs==(b?133:84)&&r.Fixtures==(b?7:6),
                "full real slab count or protected catch bonus");
            Run(deep,-2.75,flow);
            r=flow.Profile.Receipt;
            Check(r.Credited==(b?140:90)&&r.Catch==0,"catch repeat or weighted subtotal mismatch");

            // Unit-side impossible notifications: a visual fragment cannot pay,
            // a false open catch cannot settle, and DEV bypass voids the attempt.
            ledger=new RunEconomy(new MemoryEconomyStore(),price);
            long run=ledger.Begin(23,2);
            ledger.Observe(run,1,EconomySurface.UnpaidFixture,true,false);
            ledger.Observe(run,22,EconomySurface.UnpaidFixture,true,false);
            ledger.Observe(run,22,EconomySurface.Fixture,true,false);
            ledger.Observe(run,22,EconomySurface.Fixture,true,false);
            ledger.Observe(run,23,EconomySurface.Slab,true,false);
            ledger.Observe(run,23,EconomySurface.Catch,true,false);
            Check(ledger.Finish(run,23,EconomySurface.Catch)==EconomyFinish.None,"opened catch counted as stopped");
            ledger.Observe(run,23,EconomySurface.Catch,false,false);
            Check(ledger.Finish(run,23,EconomySurface.Catch)==EconomyFinish.Paid&&
                ledger.Profile.Receipt.Slabs==0&&ledger.Profile.Receipt.Fixtures==(b?3:2)&&
                ledger.Profile.Receipt.Catch==6,"invalid open cap or duplicate furniture paid");
            Check(ledger.Finish(run,23,EconomySurface.Catch)==EconomyFinish.Duplicate,"duplicate receipt not recognized");
            run=ledger.Begin(23,2);
            ledger.Observe(run,2,EconomySurface.Slab,true,true);
            ledger.Observe(run,23,EconomySurface.Catch,false,false);
            Check(ledger.Finish(run,23,EconomySurface.Catch)==EconomyFinish.None,"bypassed contact can pay");
        }

        uint s=90123129;
        for(int n=0;n<384;n++)
        {
            s=unchecked(s*1664525u+1013904223u);
            var t=Make(s);
            for(int lane=0;lane<TowerStack.Lanes+1;lane++)
            {
                bool active=lane==TowerStack.Lanes;
                double x=active?t.Pickup.X:TowerStack.LaneX(lane);
                var a=new EconomyFlow(new MemoryEconomyStore(),Flat);
                var b=new EconomyFlow(new MemoryEconomyStore(),Bands);
                var plain=Run(t,x,boost:active);
                var flat=Run(t,x,a,boost:active);
                var band=Run(t,x,b,boost:active);
                Same(plain,flat);Same(plain,band);
                if(plain.Charge==Fall.ChargePhase.Spent)charged++;
                foreach(var (f,book,k) in new[]{(flat,a,false),(band,b,true)})
                {
                    var r=book.Profile.Receipt;
                    var (expectedSlabs,expectedFixtures)=FromEvents(f,k);
                    Check(r.Slabs==expectedSlabs&&r.Fixtures==expectedFixtures&&
                        r.Credited==r.Slabs+r.Fixtures+r.Bonus&&r.Warmup==8,
                        "economy grants money for a soft hit rather than actual destruction");
                    Check(r.Risk==(f.IsOpen(InsightGates.Read(t).First)?6:0)&&
                        r.Catch==(f.StopFloor==23?6:0),"premature milestone was paid");
                }
            }
        }
        Check(charged>300,"missing real active Ráz paths in replay");
    }

    static void Storage(string folder)
    {
        var t=Make(42);
        string file1=Path.Combine(folder,EconomyFile.Filename), file2=Path.Combine(folder,EconomyFile.Trial12BandsFilename);
        Directory.CreateDirectory(folder);
        // Seed prior-schema files with recorded full Trial12 receipts.
        const string old1="DROPIT-ECO-1|1|60|7|1|36|4|8|6|6|60";
        const string old2="DROPIT-ECO-BANDS-2|2|127|7|2|36|13|0|0|0|49";
        File.WriteAllText(file1,old1);
        File.WriteAllText(file2,old2);
        foreach(var (plan,name,prefix,after) in new[]{
            (Flat,EconomyFile.Mixed24FlatFilename,"DROPIT-ECO-M24-FLAT-3|",102),
            (Bands,EconomyFile.Mixed24BandsFilename,"DROPIT-ECO-M24-BANDS-3|",152)})
        {
            var s=new EconomyFile(folder,plan);
            string f=Path.Combine(folder,name);
            var b=new EconomyFlow(s,plan);
            Check(!File.Exists(f)&&b.Available&&b.Profile.Revision==0,"found prior account through new path");
            Run(t,-2.75,b);
            Check(b.BuyInsight()==EconomyPurchase.Bought&&b.Profile.Balance==after,"wrong new balance");
            Check(s.TryLoad(out var current)&&current.Balance==after&&current.Insight&&
                current.Receipt.Slabs==(plan==Bands?133:84)&&current.Receipt.Fixtures==(plan==Bands?7:6),
                "large or odd genuine subtotal would invalidate its save after reload");
            string data=File.ReadAllText(f);
            Check(data.StartsWith(prefix,StringComparison.Ordinal),"wrong variant schema");
            var bad=new EconomyProfile(current.Revision+1,after,current.Warmup,current.Risk,current.Catch,
                current.Insight,new EconomyReceipt(current.Receipt.Attempt,1,0,0,0,0,1));
            Check(!s.TryCommit(current,bad)&&File.ReadAllText(f)==data,"impossible receipt overwritten before parse");
            foreach(string nonPortable in new[]{old1,old2})
            {
                string sub=Path.Combine(folder,Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(sub);
                File.WriteAllText(Path.Combine(sub,name),nonPortable);
                Check(!new EconomyFile(sub,plan).TryLoad(out _),"parsed a foreign save/revision");
            }
        }
        var files=new[]{EconomyFile.Filename,EconomyFile.Trial12BandsFilename,EconomyFile.Mixed24FlatFilename,
            EconomyFile.Mixed24BandsFilename};
        var plans=new[]{V1,V2,Flat,Bands};
        for(int i=0;i<files.Length;i++)for(int j=0;j<files.Length;j++)
        {
            if(i==j)continue;
            string dest=Path.Combine(folder,$"isolation-{i}-{j}");
            Directory.CreateDirectory(dest);
            File.Copy(Path.Combine(folder,files[i]),Path.Combine(dest,files[j]));
            Check(!new EconomyFile(dest,plans[j]).TryLoad(out _),"another variant's profile could be silently read");
        }
        Check(File.ReadAllText(file1)==old1&&File.ReadAllText(file2)==old2&&
            new EconomyFile(folder,V1).TryLoad(out var v1)&&v1.Balance==60&&
            new EconomyFile(folder,V2).TryLoad(out var v2)&&v2.Balance==127,"either previous account changed");
    }
    static void Main()
    {
        Scope(); Integrate();
        string dir=Path.Combine(Path.GetTempPath(),"dropit-mixed-economy-"+Guid.NewGuid().ToString("N"));
        try {Storage(dir);}
        finally {if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine($"PASS {checks} assertions / {falls} actual casts ({charged} charged paths): " +
            "Mixed24 18/84/132/144 m, 0/52/90/90 flat vs 0/60/132/140 bands, separate V3 receipts and unchanged physics.");
    }
}

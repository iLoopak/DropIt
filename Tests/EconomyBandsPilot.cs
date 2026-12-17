using DropIt;
using System;
using System.IO;
using System.Linq;

static class PricingProof
{
    static int checks;
    const ulong Assets=1791;
    const EconomyPricing V2=EconomyPricing.Trial12BandsV2;
    static void Check(bool success,string error)
    {
        checks++;
        if(!success)throw new InvalidOperationException(error);
    }
    static EconomyReceipt Drop(EconomyFlow book,uint seed,double x,bool dev=false)
    {
        var t=UpperTower.Compose(seed,UpperProfile.Trial12,Assets,true,true,true,true);
        var f=new Fall();
        Check(f.SetStack(t,dev),"set authentic tower");f.Aim(x);Check(f.Release(),"release");book.Begin(f);
        f.Contact+=h=>book.Contact(f,h);f.Tick(20);
        Check(f.State==Fall.Phase.Stopped&&!f.Events[f.Count-1].Open,"missing intact stop");
        var done=book.Finish(f);
        Check(done==(dev?EconomyFinish.None:EconomyFinish.Paid),"unowned receipt");
        Check(book.Finish(f)==EconomyFinish.None,"finished attempt paid a second time");
        return book.Profile.Receipt;
    }
    static void Scope()
    {
        for(int bits=0;bits<128;bits++)
        {
            bool flat=(bits&1)!=0,bands=(bits&2)!=0,proof=(bits&4)!=0,excluded=(bits&8)!=0,
                desktop=(bits&16)!=0,upper=(bits&32)!=0,trial12=(bits&64)!=0;
            var expected=excluded||!upper||(flat&&bands)||(bands&&!trial12)?EconomyMode.Off:
                proof?EconomyMode.TestMemory:desktop&&(flat||bands)?EconomyMode.LocalPilot:EconomyMode.Off;
            Check(EconomyEntry.ChoosePricing(flat,bands,proof,excluded,desktop,upper,trial12)==expected,
                "mode intersection can load a live wrong account");
        }
    }

    static void VerifyAuthenticContacts(EconomyPricing pricing)
    {
        var tower=UpperTower.Compose(41,UpperProfile.Trial12,Assets,true,true,true,true);
        var foreign=new Fall();
        foreign.SetStack(tower);
        foreign.Aim(tower.CertifiedX);
        foreign.Release();
        foreign.Tick(20);
        var stale=foreign.Events.Take(foreign.Count).First(c=>c.IsFixture&&c.Open&&c.Storey>=2);
        var truth=Drop(new EconomyFlow(new MemoryEconomyStore(),pricing),41,0);
        var ledger=new EconomyFlow(new MemoryEconomyStore(),pricing);
        var f=new Fall();
        f.SetStack(tower);
        f.Aim(0);
        f.Release();
        f.Contact+=c=>
        {
            ledger.Contact(f,c);
            ledger.Contact(f,c); // repeated actual synchronous callback
            ledger.Contact(f,stale); // authoritative stream has not changed
            ledger.Contact(foreign,stale); // wrong Fall object
        };
        ledger.Begin(f);
        Check(ledger.Finish(foreign)==EconomyFinish.None,"another stopped Fall applied this ledger");
        ledger.Contact(f,stale); // prior to any contact
        f.Tick(20);
        Check(ledger.Finish(f)==EconomyFinish.Paid,"real stop not settled");
        Check(ledger.Profile.Receipt.Credited==truth.Credited&&ledger.Profile.Receipt.Fixtures==truth.Fixtures,
            "a stale payload paid non-existent fixture damage");
        Check(f.Retry(),"cannot retry the same Fall");
        ledger.Begin(f);
        ledger.Contact(f,stale);
        f.Tick(20);
        Check(ledger.Finish(f)==EconomyFinish.Paid&&ledger.Profile.Receipt.Bonus==0&&
            ledger.Profile.Receipt.Credited==truth.Slabs+truth.Fixtures,
            "the authoritative event cursor failed to reset for Retry");
    }

    static void Main()
    {
        var folder=Path.Combine(Path.GetTempPath(),"dropit-bands-proof-"+Guid.NewGuid().ToString("N"));
        try {Verify(folder);}
        finally {if(Directory.Exists(folder))Directory.Delete(folder,true);}
        Scope();
        VerifyAuthenticContacts(EconomyPricing.FlatV1);
        VerifyAuthenticContacts(V2);
        Console.WriteLine($"PASS {checks}: seed42 60 m→72 m is 49→58 repeatable Cr; old account isolated; token, stale-event and mode gates passed.");
    }
    static void Verify(string folder)
    {
        var old=new EconomyFlow(new EconomyFile(folder));
        var v2=EconomyFile.OpenBandedTrial(folder);
        Check(v2.Available&&v2.Profile.Balance==0&&!Directory.Exists(folder),"fresh study account");
        var anchor=Drop(old,42,-2.75);
        var original=File.ReadAllText(Path.Combine(folder,EconomyFile.Filename));
        Check(original.StartsWith("DROPIT-ECO-1|")&&anchor.Total==60&&anchor.Slabs==36&&anchor.Fixtures==4,"preserve flat v1 receipt");
        var warm=Drop(v2,42,-2.75);
        Check(warm.Slabs==54&&warm.Fixtures==4&&warm.Warmup==8&&warm.Risk==6&&warm.Catch==6&&
            warm.Credited==78,"new catch doesn't mean fake break");
        var near=Drop(v2,42,-.40);
        Check(near.Slabs==36&&near.Fixtures==13&&near.Total==49&&near.Warmup==0&&near.Risk==0&&near.Catch==0,
            "seed42 near result or milestone replay drift");
        var deepest=Drop(v2,42,-2.75);
        Check(deepest.Total==58&&deepest.Slabs==54&&deepest.Fixtures==4&&deepest.Catch==0,"terminal can't farm fake repeated bonus");
        long rev=v2.Profile.Revision; int balance=v2.Profile.Balance;
        Check(Drop(v2,42,0,dev:true).Total==58&&v2.Profile.Revision==rev&&v2.Profile.Balance==balance,"DEV mutated ledger");
        var loaded=EconomyFile.OpenBandedTrial(folder);
        Check(loaded.Available&&loaded.Profile.Balance==balance&&loaded.Profile.Receipt.Total==58,
            "load weighted non-divisible saved receipt");
        Check(loaded.BuyInsight()==EconomyPurchase.Bought&&loaded.Profile.Balance==balance-8,
            "Průsvit price unexpectedly changed");
        string banded=Path.Combine(folder,EconomyFile.Trial12BandsFilename);
        string data=File.ReadAllText(banded);
        Check(data.StartsWith("DROPIT-ECO-BANDS-2|")&&File.ReadAllText(Path.Combine(folder,EconomyFile.Filename))==original,
            "live path or schema shared old account");
        // Force a valid odd fixture subtotal then reload it: legacy modulo 2
        // would invalidate the entire account even though the receipt is real.
        Drop(loaded,42,-.40);
        Check(EconomyFile.OpenBandedTrial(folder).Profile.Receipt.Fixtures==13,"valid odd funds lost");
        var independent=new RunEconomy(new MemoryEconomyStore(),V2);
        Check(independent.Begin(23,2)==0,"unapproved 24-floor prices");
        long token=independent.Begin(11,2);
        independent.Observe(token,3,EconomySurface.UnpaidFixture,true,false); // decor, not real structure
        independent.Observe(token,6,EconomySurface.Slab,true,false);
        independent.Observe(token,6,EconomySurface.Slab,true,false);
        independent.Observe(token,11,EconomySurface.Catch,false,false);
        Check(independent.Finish(token,11,EconomySurface.Catch)==EconomyFinish.Paid &&
            independent.Profile.Receipt.Slabs==6&&independent.Profile.Receipt.Fixtures==0&&
            independent.Profile.Receipt.Total==12,
            "skips, decor or duplicates fabricated salvage");
        Check(independent.Finish(token,11,EconomySurface.Catch)==EconomyFinish.Duplicate,"resubmitted receipt");
        token=independent.Begin(11,2);
        independent.Observe(token,9,EconomySurface.Slab,true,false);
        independent.Cancel();
        Check(independent.Finish(token,11,EconomySurface.Catch)==EconomyFinish.None&&
            independent.Profile.Receipt.Total==12,"abort paid");
        var slabs=new System.Collections.Generic.HashSet<int>{0};var furniture=new System.Collections.Generic.HashSet<int>{0};
        for(int i=2;i<=10;i++)
        {
            foreach(int k in slabs.ToArray())slabs.Add(k+(i<=4?4:i<=8?6:9));
            foreach(int k in furniture.ToArray())furniture.Add(k+(i<=8?2:3));
        }
        for(int i=0;i<64;i++)
        for(int j=0;j<64;j++)
            Check(Trial12Bands.AllowsTotals(i,j)==(slabs.Contains(i)&&furniture.Contains(j)),"schema accepts impossible subtotal");
        string valid=File.ReadAllText(banded);
        var cells=valid.Split('|');
        cells[5]="1"; // a fabricated 'one Cr slab' is not a real subset
        File.WriteAllText(banded,string.Join('|',cells));
        Check(!EconomyFile.OpenBandedTrial(folder).Available,"malformed weighted receipt accepted");
        Check(File.ReadAllText(Path.Combine(folder,EconomyFile.Filename))==original&&
            new EconomyFile(folder).TryLoad(out var current)&&current.Receipt.Total==60,"v1 locked/corrupted");

    }
}

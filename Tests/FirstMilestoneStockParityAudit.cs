using System;
using System.IO;
using System.Security.Cryptography;
using DropIt;

internal static class FirstMilestoneStockParityAudit
{
    // Generated against d4ea411, with this same test assembly but unmodified game sources.
    const string Expected="b5b097b63f076013cb4e2ef5bb2e5a77e7f5866612ba2e51fce3f8c708f05a4c";
    static void Check(bool yes,string msg){if(!yes)throw new InvalidOperationException(msg);}
    static void Main(string[] args)
    {
        using var buffer=new MemoryStream();
        using var w=new BinaryWriter(buffer);
        int n=0, contacts=0;
        foreach(uint seed in new[]{0u,2u,17u,41u,42u,53u,162u,163u,0xa951ef5du})
        {
            var full=CampaignFull.Build(seed,3839,true,true,true,true);
            var plain=TowerStack.FromSeed(seed);
            var mixed=UpperTower.Compose(seed,UpperProfile.Mixed24,3839,true,true,true,true);
            foreach(var t in new[]{full,plain,mixed})
            foreach(double x in new[]{-3,-2.4,-1.2,-.71,0,.71,1.2,2.4,3})
            foreach(bool support in new[]{false,true})
            {
                var sim=new Fall();
                Check(sim.SetStack(t,allowPickup:support&&t==mixed,allowSideLoan:support&&t==mixed),"bind normal recipe");
                sim.Aim(x);
                if(support&&t==full)sim.BindCampaignRaz(true);
                Check(sim.Release(),"baseline release");
                bool pushed=false;
                for(int i=0;i<60*800&&sim.State==Fall.Phase.Falling;i++)
                {
                    if(support&&sim.CanArm)sim.ArmCharge();
                    if(support&&!pushed&&t==mixed)pushed=sim.TryPushSide(x<=0?1:-1);
                    sim.Tick(i%47==11?.183:1d/60);
                }
                Check(sim.State==Fall.Phase.Stopped,"physical stop");
                w.Write(t.Fingerprint);w.Write(t.SequenceKey);w.Write(t.RouteKey);
                w.Write(seed);w.Write(x);w.Write(support);w.Write(sim.OpenedCount);w.Write(sim.StopFloor);
                w.Write(sim.Bottom);w.Write(sim.Time);w.Write(sim.Velocity);w.Write(sim.X);w.Write(pushed);
                w.Write(sim.Count);w.Write(sim.SpentCampaignRaz);w.Write((int)sim.Charge);
                for(int i=0;i<sim.Count;i++)
                {
                    var h=sim.Events[i];
                    w.Write(h.Storey);w.Write(h.Floor);w.Write(h.Time);w.Write(h.X);w.Write(h.Speed);
                    w.Write(h.Energy);w.Write(h.Resistance);w.Write(h.NominalResistance);
                    w.Write(h.Open);w.Write(h.Boosted);w.Write(h.Bypassed);w.Write(h.IsCoreTarget);
                }
                if(t==full)
                {
                    Check(CampaignCredits.Evidence(sim,out int open,out ulong cabinet,allowRaz:support),"ordinary campaign evidence");
                    w.Write(CampaignWalletFile.Encode(CampaignCredits.Settle(default,1,open,cabinet)));
                }
                n++;contacts+=sim.Count;
            }
        }
        w.Flush();
        string sha=Convert.ToHexString(SHA256.HashData(buffer.ToArray())).ToLowerInvariant();
        Console.WriteLine($"{n} stock falls / {contacts} exact physical contacts + credit ledgers: {sha}");
        if(args.Length==0)Check(sha==Expected,"default model/Cr diverged from exact d4ea411");
        else Check(args.Length==1&&args[0]=="--describe-baseline","unknown argument");
    }
}

using System;
using DropIt;

internal static class WorkshopPilot
{
    static int checks;
    static void Check(bool good,string description)
    {
        checks++;
        if(!good)throw new InvalidOperationException(description);
    }
    static EconomyProfile Profile(int balance,bool warmup,bool owned,bool completed) =>
        new EconomyProfile(completed?1:0,balance,warmup,false,false,owned,
            completed?new EconomyReceipt(1,0,0,warmup?8:0,0,0,warmup?8:0):default);

    static void Main()
    {
        var insight=WorkshopNode.Insight;
        Check(WorkshopModel.Status(insight,default,true)==WorkshopStatus.FirstDrop,"starting at root needs a completed drop");
        for(int balance=0;balance<=20;balance++)
        foreach(bool available in new[]{false,true})
        foreach(bool owned in new[]{false,true})
        foreach(bool completed in new[]{false,true})
        {
            var profile=Profile(balance,completed,owned,completed);
            bool mayBuy=available&&!owned&&completed&&balance>=RunEconomy.InsightCost;
            for(int i=0;i<WorkshopModel.NodeCount;i++)
            {
                var node=(WorkshopNode)i;
                var intent=WorkshopModel.Confirm(node,profile,available);
                Check((intent==WorkshopIntent.Buy)==(node==insight&&mayBuy),"illegal purchase became possible");
                var status=WorkshopModel.Status(node,profile,available);
                if(node==insight)
                    Check(status==(owned?WorkshopStatus.Owned:!available?WorkshopStatus.Unavailable:
                        !completed?WorkshopStatus.FirstDrop:mayBuy?WorkshopStatus.Ready:WorkshopStatus.NotEnough),
                        "ambiguous wallet status");
                else
                    Check(status==(i==0?WorkshopStatus.Base:WorkshopStatus.Planned),"unimplemented node misrepresented");
            }
        }

        // All nodes have a route back to the central washer and keyboard
        // access in both cycling directions, independent of screen geometry.
        var root=WorkshopNode.Washer;
        var active=root;
        int seen=0;
        for(int i=0;i<WorkshopModel.NodeCount;i++)
        {
            seen|=1<<(int)active;
            var prior=active;
            active=WorkshopModel.Move(active,WorkshopCommand.Next);
            Check(WorkshopModel.Move(active,WorkshopCommand.Previous)==prior,"reverse tab didn't reach prior node");
        }
        Check(seen==31&&active==root,"focus did not return to washer");
        var aim=WorkshopModel.Move(root,WorkshopCommand.Left);
        var manoeuvre=WorkshopModel.Move(root,WorkshopCommand.Right);
        var charge=WorkshopModel.Move(root,WorkshopCommand.Down);
        Check(aim==insight&&manoeuvre==WorkshopNode.Nudge&&charge==WorkshopNode.Bounce,"branches don't start at washer");
        Check(WorkshopModel.Move(manoeuvre,WorkshopCommand.Down)==WorkshopNode.Transfer,"missed leaf keyboard link");
        Check(WorkshopModel.Move(aim,WorkshopCommand.Right)==root&&
              WorkshopModel.Move(manoeuvre,WorkshopCommand.Left)==root&&
              WorkshopModel.Move(charge,WorkshopCommand.Up)==root,"directions stranded focus");

        // Test the buy intent against the unchanged real ledger.
        var ledger=new RunEconomy(new MemoryEconomyStore());
        Check(WorkshopModel.Confirm(insight,ledger.Profile,ledger.Available)==WorkshopIntent.None,"leaking first purchase");
        long token=ledger.Begin(11,2);
        ledger.Observe(token,0,EconomySurface.Slab,true,false);
        ledger.Observe(token,1,EconomySurface.Slab,true,false);
        ledger.Observe(token,2,EconomySurface.Slab,false,false);
        Check(ledger.Finish(token,2,EconomySurface.Slab)==EconomyFinish.Paid&&ledger.Profile.Balance==8,"wrong seed credit");
        Check(WorkshopModel.Confirm(insight,ledger.Profile,ledger.Available)==WorkshopIntent.Buy&&
            ledger.BuyInsight()==EconomyPurchase.Bought&&ledger.Profile.Balance==0,"real workshop purchase");
        Check(WorkshopModel.Confirm(insight,ledger.Profile,ledger.Available)==WorkshopIntent.None&&
            ledger.BuyInsight()==EconomyPurchase.Owned&&ledger.Profile.Balance==0,"bought item still purchasable");
        Console.WriteLine($"PASS {checks} workshop assertions; available/planned/owned/locked states and mutable account boundary.");
    }
}

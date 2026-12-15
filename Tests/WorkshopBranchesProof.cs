using System;
using System.Collections.Generic;
using DropIt;

static class WorkshopBranchesProof
{
    static int checks;
    static void Check(bool state,string note)
    {
        checks++;
        if(!state)throw new InvalidOperationException(note);
    }
    static void Main()
    {
        var ids=new HashSet<string>();
        var paths=new[]{
            (WorkshopNode.Insight,"read.prusvit",WorkshopCommand.Left),
            (WorkshopNode.Nudge,"steer.impulse",WorkshopCommand.Right),
            (WorkshopNode.Transfer,"cross.facade",WorkshopCommand.Right),
            (WorkshopNode.Bounce,"cross.pad",WorkshopCommand.Down)
        };
        foreach(var (branch,entry,key) in paths)
        {
            var slots=WorkshopBranches.Parts(branch);
            Check(slots.Length>0&&slots.Length<=WorkshopBranches.Slots&&slots[0].Id==entry,"stable path and slot cap");
            foreach(var p in slots)Check(ids.Add(p.Id)&&p.Name.Length>0&&p.Description.Length>0,"part id must be unique");
        }
        Check(WorkshopBranches.Parts(WorkshopNode.Washer).Length==0&&ids.Count==6,"only the actual small bench slice");
        var nav=new WorkshopNavigation();
        foreach(bool paid in new[]{false,true})
        foreach(bool owned in new[]{false,true})
        foreach(bool available in new[]{false,true})
        foreach(bool gate in new[]{false,true})
        foreach(int cr in new[]{0,7,8,50,9_999_999})
        {
            var p=new EconomyProfile(1,cr,paid,false,false,owned,new EconomyReceipt(paid?1:0,0,0,0,0,0,0));
            bool mayBuy=paid&&!owned&&available&&gate&&cr>=8;
            WorkshopIntent Tap(WorkshopCommand cmd=WorkshopCommand.None,WorkshopNode? node=null,int part=-1,bool buy=false)
                =>nav.Handle(cmd,node,part,buy,p,available,gate);
            foreach(var (branch,id,key) in paths)
            {
                bool live=id=="read.prusvit";
                nav.Reset();
                Check(Tap(WorkshopCommand.Confirm)==WorkshopIntent.None&&!nav.InDetail,"root not a phantom action");
                Tap(key);
                if(branch==WorkshopNode.Transfer)Tap(WorkshopCommand.Down);
                Check(nav.Branch==branch&&!nav.InDetail&&!nav.CanBuy(p,available,gate),"focus alone is not a buy");
                Check(Tap(WorkshopCommand.Confirm)==WorkshopIntent.None&&nav.ActivePart.Id==id,"Enter should only open");
                Check(nav.CanBuy(p,available,gate)==(live&&mayBuy),"live action not isolated");
                Check((Tap(WorkshopCommand.Confirm)==WorkshopIntent.Buy)==(live&&mayBuy),"detail Enter semantics");
                Check((Tap(buy:true)==WorkshopIntent.Buy)==(live&&mayBuy),"detail click semantics");
                Check(Tap(WorkshopCommand.Confirm,part:0,buy:true)==WorkshopIntent.None,"clicking a leaf cannot also buy");
                var parts=WorkshopBranches.Parts(branch);
                for(int at=1;at<parts.Length;at++)
                {
                    Tap(WorkshopCommand.Next);
                    Check(nav.PartIndex==at&&nav.Status(p,available)==WorkshopStatus.Planned,"Tab reached false upgrade");
                    Check(Tap(WorkshopCommand.Confirm)==WorkshopIntent.None&&Tap(buy:true)==WorkshopIntent.None,
                        "planned part accepted a purchase");
                }
                Tap(WorkshopCommand.Next);
                Check(nav.PartIndex==0,"Tab breakout");
                Tap(WorkshopCommand.Previous);
                Check(nav.PartIndex==parts.Length-1,"reverse Tab breakout");
                Check(Tap(WorkshopCommand.Back)==WorkshopIntent.None&&!nav.InDetail&&nav.Branch==branch,
                    "Back didn't restore focused branch");
                Check(Tap(WorkshopCommand.Back)==WorkshopIntent.Close,"second Back couldn't leave");
                nav.Reset();
                Check(Tap(node:branch)==WorkshopIntent.None&&nav.ActivePart.Id==id,"click from overview bought or opened wrong");
                Check(Tap(WorkshopCommand.Toggle)==WorkshopIntent.Close,"P didn't close workshop");
            }
        }
        Console.WriteLine($"PASS {checks} workshop drill-down assertions; stable six slots, keyboard and mouse routes, no future pricing.");
    }
}

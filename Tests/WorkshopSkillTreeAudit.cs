using System;
using System.Collections.Generic;
using DropIt;

internal static class WorkshopSkillTreeAudit
{
    static int checks;
    static void Check(bool state,string why){checks++;if(!state)throw new InvalidOperationException(why);}
    static WorkshopIntent Press(WorkshopSkillNavigator n,WorkshopTreeContext c,WorkshopCommand cmd=WorkshopCommand.None,
        WorkshopTreeHit hit=WorkshopTreeHit.None,int i=-1)=>n.Input(cmd,hit,i,c);
    static void IdentityAndDag()
    {
        var all=WorkshopSkillCatalog.All;
        Check(all.Length==50&&WorkshopSkillCatalog.BranchCount==5&&WorkshopSkillCatalog.GroupCount==3&&
            WorkshopSkillCatalog.NodesPerGroup==3,"catalog topology mismatch");
        var seen=new HashSet<string>();
        for(int i=0;i<5;i++)
        {
            var b=WorkshopSkillCatalog.Branch(i);
            Check(b.Groups.Length==3&&seen.Add(b.Entry)&&b.Entry.StartsWith(b.Id+"."),"invalid branch");
            foreach(var group in b.Groups)
            {
                Check(group.Skills.Length==3,"group should render exactly its three genuine choices");
                foreach(var id in group.Skills)Check(seen.Add(id)&&id.StartsWith(b.Id+"."),"duplicate or wrong branch home");
            }
        }
        var active=new HashSet<string>();var done=new HashSet<string>();
        foreach(var n in all)
        {
            Check(!string.IsNullOrWhiteSpace(n.Title)&&n.Preview.Length>20&&seen.Contains(n.Id)&&
                WorkshopSkillCatalog.Milestone(n.Zone)!=WorkshopReached.None,"missing description or unmapped stage");
            Check(n.Preview.Length<=110&&!n.Preview.Contains('%')&&!n.Preview.Contains(" Cr"),"unapproved numerical promise");
            Walk(n.Id);
        }
        Check(done.Count==50&&WorkshopSkillCatalog.Skill("strike.timed").Title=="Na čas"&&
            WorkshopSkillCatalog.Skill("strike.timed_repeat").All[0]=="strike.timed"&&
            WorkshopSkillCatalog.Skill("strike.wait").Id==null,"obsolete duplicate timing nodes in final graph");
        Check(WorkshopSkillCatalog.Requires(WorkshopSkillCatalog.Skill("cross.soft")).Contains("alespoň")||
            WorkshopSkillCatalog.Requires(WorkshopSkillCatalog.Skill("cross.soft")).Contains("Stačí jedna"),"lost OR prerequisite meaning");
        void Walk(string id)
        {
            if(done.Contains(id))return;
            var node=WorkshopSkillCatalog.Skill(id);
            Check(node.Id!=null&&active.Add(id),"cycle or unknown prerequisite");
            foreach(var up in node.All){Check(up!=id,"self edge");Walk(up);}
            foreach(var up in node.Any){Check(up!=id,"self edge");Walk(up);}
            active.Remove(id);done.Add(id);
        }
    }
    static void Navigate(bool mouse)
    {
        var visual=new WorkshopTreeContext(default,false,true,true,(WorkshopReached)255);
        var n=new WorkshopSkillNavigator(); var seen=new HashSet<string>();
        for(int branch=0;branch<5;branch++)
        {
            n.Reset();
            if(!mouse)for(int k=0;k<branch;k++)Check(Press(n,visual,WorkshopCommand.Next)==WorkshopIntent.None,"focus must be inert");
            var start=Press(n,visual,WorkshopCommand.Confirm,mouse?WorkshopTreeHit.Branch:WorkshopTreeHit.None,branch);
            Check(start==WorkshopIntent.None&&n.Page==WorkshopTreePage.Branch&&n.BranchIndex==branch&&seen.Add(n.ItemId),"cannot open planned branch root");
            Check(Press(n,visual,WorkshopCommand.Confirm)==WorkshopIntent.None,"read-only root allowed purchase/trial");
            for(int group=1;group<=3;group++)
            {
                if(mouse)Check(Press(n,visual,WorkshopCommand.Confirm,WorkshopTreeHit.Tab,group)==WorkshopIntent.None,"tab should only navigate");
                else
                {
                    Check(Press(n,visual,WorkshopCommand.Right)==WorkshopIntent.None&&n.TabIndex==group,"group focus wasn't accessible");
                    Check(Press(n,visual,WorkshopCommand.Confirm)==WorkshopIntent.None,"group Enter performed another action");
                }
                Check(n.Page==WorkshopTreePage.Group&&n.TabIndex==group&&n.SkillIndex==0&&seen.Add(n.ItemId),"missing first node in group");
                for(int part=1;part<3;part++)
                {
                    Check((mouse?Press(n,visual,WorkshopCommand.Confirm,WorkshopTreeHit.Part,part):Press(n,visual,WorkshopCommand.Next))==WorkshopIntent.None&&
                          n.SkillIndex==part&&seen.Add(n.ItemId),"missing secondary card or clicking it activated a power");
                    Check(Press(n,visual,WorkshopCommand.Confirm)==WorkshopIntent.None,"future skill was purchased");
                }
                Check(Press(n,visual,WorkshopCommand.Back)==WorkshopIntent.None&&n.Page==WorkshopTreePage.Branch&&n.TabIndex==group,
                    "Esc drops the previous group focus");
            }
            Check(Press(n,visual,WorkshopCommand.Back)==WorkshopIntent.None&&n.Page==WorkshopTreePage.Overview&&n.BranchIndex==branch,
                "Esc drops previous branch focus");
            Check(Press(n,visual,WorkshopCommand.Back)==WorkshopIntent.Close,"Esc from overview does not return to run");
        }
        Check(seen.Count==50,"not all maintained nodes reachable without Cr");
    }
    static void ActualActionGuard()
    {
        var p=new EconomyProfile(1,8,true,false,false,false,new EconomyReceipt(1,0,0,8,0,0,8));
        foreach(bool available in new[]{false,true}) foreach(bool paid in new[]{false,true}) foreach(bool trial in new[]{false,true})
        foreach(var seen in new[]{WorkshopReached.None,WorkshopReached.Ground,(WorkshopReached)255})
        {
            var view=new WorkshopTreeContext(p,available,paid,trial,seen);
            Check(view.Has(WorkshopReached.Ground)==((seen&WorkshopReached.Ground)!=0)&&!view.Has(WorkshopReached.None),"invented stage evidence");
            foreach(var skill in WorkshopSkillCatalog.All)
            {
                var expected=available&&paid&&skill.Id=="read.prusvit"?WorkshopIntent.Buy:WorkshopIntent.None;
                Check(view.For(skill.Id)==expected,"planned/unfunded skill exposed a working action");
            }
        }
        var real=new WorkshopTreeContext(p,true,true,true,WorkshopReached.CompletedIntro);
        var n=new WorkshopSkillNavigator();
        Check(Press(n,real,WorkshopCommand.Confirm,WorkshopTreeHit.Branch,0)==WorkshopIntent.None&&
            Press(n,real,WorkshopCommand.Confirm)==WorkshopIntent.Buy,"actual Průsvit was lost or fires before deliberate confirmation");
        n.Reset();
        Check(Press(n,real,WorkshopCommand.Confirm,WorkshopTreeHit.Branch,1)==WorkshopIntent.None&&
            Press(n,real,WorkshopCommand.Confirm)==WorkshopIntent.None,
            "campaign baseline fabricated an unavailable training action");
        Check(Press(n,real,WorkshopCommand.Toggle)==WorkshopIntent.Close,"toggle can reach the suspended campaign");
        var empty=new WorkshopTreeContext(default,true,true,false,WorkshopReached.Core);
        Check(empty.For("read.prusvit")==WorkshopIntent.None,"core badge fabricated earlier cash/account receipt");
    }
    static void MassCards()
    {
        var b=WorkshopSkillCatalog.Branch(2);
        var g=b.Groups[1];
        Check(b.Id=="strike"&&b.Label=="Průraz"&&b.Entry=="strike.coupler"&&g.Id=="mass"&&
            g.Label=="Stálá hmotnost"&&g.Skills.Length==3,"permanent equipment indistinguishable from temporary Ráz");
        var expected=new[]{("strike.mass_sock","Ponožkový náklad","bench"),
            ("strike.mass_frame","Litinový rám","upper"),("strike.mass_ballast","Těžký korpus","ground")};
        foreach(bool available in new[]{false,true})
        foreach(var horizon in new[]{WorkshopReached.None,(WorkshopReached)255})
        {
            var p=new EconomyProfile(1,8,true,false,false,false,new EconomyReceipt(1,0,0,8,0,0,8));
            var ctx=new WorkshopTreeContext(p,available,true,true,horizon);
            Check(!ctx.CanTry,"public readonly tree enabled a deferred trial");
            var nav=new WorkshopSkillNavigator();
            Check(Press(nav,ctx,WorkshopCommand.Confirm,WorkshopTreeHit.Branch,2)==WorkshopIntent.None&&
                  Press(nav,ctx,WorkshopCommand.Confirm,WorkshopTreeHit.Tab,2)==WorkshopIntent.None,
                "opening the new branch or subgroup bought something");
            for(int i=0;i<expected.Length;i++)
            {
                var (id,title,zone)=expected[i];
                var n=WorkshopSkillCatalog.Skill(id);
                Check(g.Skills[i]==id&&n.Title==title&&n.Zone==zone&&n.Any.Length==0,"bill or stage out of order");
                Check(n.All.Length==(i==0?0:1)&&(i==0||n.All[0]==expected[i-1].Item1),
                    "weight tiers were chained to an active charge or another branch");
                Check(Press(nav,ctx,WorkshopCommand.Confirm,WorkshopTreeHit.Part,i)==WorkshopIntent.None&&nav.ItemId==id&&
                    Press(nav,ctx,WorkshopCommand.Confirm)==WorkshopIntent.None,"read-only weight impersonated an upgrade");
            }
        }
        Check(WorkshopSkillCatalog.Skill("strike.coupler").Id=="strike.coupler"&&
            WorkshopSkillCatalog.Skill("launch.weight").Id=="launch.weight", "previous temporary/throw identities lost");
    }
    static void Main()
    {
        IdentityAndDag();Navigate(mouse:false);Navigate(mouse:true);ActualActionGuard();MassCards();
        Console.WriteLine($"PASS {checks} checks; exact fifty places through mouse and keyboard, all prerequisites and optional phase status, only actual pilot Průsvit; read-only campaign.");
    }
}

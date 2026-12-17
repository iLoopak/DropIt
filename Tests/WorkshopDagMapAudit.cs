using System;
using System.Collections.Generic;
using DropIt;

internal static class WorkshopDagMapAudit
{
    static int checks;
    static void Check(bool yes,string what){checks++;if(!yes)throw new InvalidOperationException(what);}
    static void Layout()
    {
        var ids=new HashSet<string>();
        var expected=new HashSet<(string from,string to,bool or)>();
        int nodes=WorkshopDagChart.Count;
        Check(nodes==50&&nodes==WorkshopSkillCatalog.All.Length&&WorkshopDagChart.Cols==10,"wrong real map count");
        for(int i=0;i<nodes;i++)
        {
            var p=WorkshopDagChart.Node(i);
            var data=WorkshopSkillCatalog.Skill(p.Id);
            Check(data.Id==p.Id&&ids.Add(p.Id),"unknown/duplicated projected node");
            Check(p.Id!="secret.core_spin"&&p.Lane==i/10&&p.Column==i%10,"future secret or artificial focus present");
            Check(p.X-WorkshopDagChart.Hit/2>201&&p.X+WorkshopDagChart.Hit/2<1188&&
                p.Y-WorkshopDagChart.Hit/2>=150&&p.Y+WorkshopDagChart.Hit/2<605,"node clips header, labels or inspector");
            for(int j=0;j<i;j++)
            {
                var q=WorkshopDagChart.Node(j);
                Check(Math.Abs(p.X-q.X)>=WorkshopDagChart.Hit||Math.Abs(p.Y-q.Y)>=WorkshopDagChart.Hit,
                    "two live click bounds intersect");
            }
            foreach(var x in data.All)expected.Add((x,p.Id,false));
            foreach(var x in data.Any)expected.Add((x,p.Id,true));
        }
        Check(WorkshopDagChart.Hit*(640d/WorkshopDagChart.Width)>44.0,"too small for a 640 pointer/touch target");
        int crossed=0;
        foreach(var e in WorkshopDagChart.Edges)
        {
            var a=WorkshopDagChart.Node(e.From);var b=WorkshopDagChart.Node(e.To);
            Check(expected.Remove((a.Id,b.Id,e.Alternative)),"fake or duplicate drawn prerequisite");
            if(a.Lane!=b.Lane)crossed++;
        }
        Check(crossed>=4&&expected.Count==0,"cross-lane or optional prerequisite missing");
    }
    static void Input()
    {
        var n=new WorkshopDagFocus();
        var profile=new EconomyProfile(1,8,true,false,false,false,new EconomyReceipt(1,0,0,8,0,0,8));
        var live=new WorkshopTreeContext(profile,true,true,false,WorkshopReached.Core);
        var plan=new WorkshopTreeContext(default,false,false,false,WorkshopReached.None);
        var seen=new HashSet<string>();
        for(int i=0;i<WorkshopDagChart.Count;i++)
        {
            Check(n.Focus==i&&n.Display(-1,false)==i&&seen.Add(n.ItemId),"keyboard-only focus is not a full traversal");
            Check(n.Display(45,true)==45&&n.Display(45,false)==i&&n.Focus==i,"hover moved keyboard selection or status");
            Check(n.Input(WorkshopCommand.Confirm,-1,false,false,plan)==WorkshopIntent.None&&n.Pinned,"Enter didn't pin");
            Check(n.Display(45,true)==i,"hover replaced clicked list");
            Check(n.Input(WorkshopCommand.Confirm,-1,false,false,plan)==WorkshopIntent.None,"read-only plan became a real action");
            Check(n.Input(WorkshopCommand.Back,-1,false,false,plan)==WorkshopIntent.None&&!n.Pinned&&n.Focus==i,"Esc lost current focus");
            Check(n.Input(WorkshopCommand.Next,-1,false,false,plan)==WorkshopIntent.None,"cycling took a side-effect");
        }
        Check(n.Focus==0&&seen.Count==50,"Tab wrap is not a real fifty-step single map");
        for(int i=0;i<WorkshopDagChart.Count;i++)
        {
            Check(n.Input(WorkshopCommand.None,i,false,false,live)==WorkshopIntent.None&&n.Pinned&&n.Focus==i,"click invoked a paid action instead of selecting");
            Check(n.Input(WorkshopCommand.Confirm,-1,false,false,live)==(i==0?WorkshopIntent.Buy:WorkshopIntent.None),
                "only deliberate confirmation of existing funded Průsvit is allowed");
        }
        n.Reset();n.Input(WorkshopCommand.None,11,false,false,live);
        n.Input(WorkshopCommand.Left,-1,false,false,live);Check(n.Focus==10&&!n.Pinned,"nearest left");
        n.Input(WorkshopCommand.Up,-1,false,false,live);Check(n.Focus==0&&!n.Pinned,"nearest top");
        Check(n.Input(WorkshopCommand.Confirm,-1,false,false,live)==WorkshopIntent.None&&n.Pinned,"moving to paid element retained stale pin");
        Check(n.Input(WorkshopCommand.None,0,false,false,live)==WorkshopIntent.None,"repeat click purchased without CTA");
        Check(n.Input(WorkshopCommand.None,-1,false,true,live)==WorkshopIntent.Buy,"actual enabled purchase lost");
        Check(n.Input(WorkshopCommand.Back,-1,false,false,live)==WorkshopIntent.None&&!n.Pinned,"first Esc unpins");
        Check(n.Input(WorkshopCommand.Back,-1,false,false,live)==WorkshopIntent.Close,"second Esc closes retained modal");
        n.Input(WorkshopCommand.Previous,-1,false,false,live);Check(n.Focus==49,"reverse Tab wrap");
        n.Input(WorkshopCommand.Down,-1,false,false,live);Check(n.Focus==49,"bottom edge should keep nearest valid selection");
        n.Input(WorkshopCommand.Right,-1,false,false,live);Check(n.Focus==49,"right edge should keep nearest valid selection");
        n.Input(WorkshopCommand.Up,-1,false,false,live);Check(n.Focus==39,"Up is actual nearest lane position");
    }
    static void PrintedOffers()
    {
        const string insight="read.prusvit",impulse="steer.impulse",raz="strike.coupler";
        var wallet=new EconomyProfile(1,8,true,false,false,false,new EconomyReceipt(1,0,0,8,0,0,8));
        var spent=new EconomyProfile(2,0,true,false,false,true,wallet.Receipt);
        var shortfall=new EconomyProfile(1,3,false,false,false,false,new EconomyReceipt(1,3,0,0,0,0,3));
        var shop=new WorkshopTreeContext(wallet,true,true,true,WorkshopReached.CompletedIntro,true,true);
        var closed=new WorkshopTreeContext(wallet,true,false,false,WorkshopReached.Core,true);
        var viewOnly=new WorkshopTreeContext(wallet,false,true,true,WorkshopReached.Core,true,true);
        var fresh=new WorkshopTreeContext(default,true,true,true,WorkshopReached.None,true,true);
        var installed=new WorkshopTreeContext(spent,true,true,true,WorkshopReached.CompletedIntro,true,true);
        var saving=new WorkshopTreeContext(shortfall,true,true,true,WorkshopReached.None,true,true);
        var always=WorkshopSkillCatalog.Skill(insight);
        Check(WorkshopSheet.Mark(insight,shop)==WorkshopMark.Buy&&
            WorkshopSheet.Status(always,WorkshopMark.Buy,shop).Contains(RunEconomy.InsightCost+" Cr"),"missing genuine price");
        Check(WorkshopSheet.Mark(insight,fresh)==WorkshopMark.Locked&&
            WorkshopSheet.Status(always,WorkshopMark.Locked,fresh).Contains("PRVNÍM"),"first drop");
        Check(WorkshopSheet.Mark(insight,saving)==WorkshopMark.Locked&&
            WorkshopSheet.Status(always,WorkshopMark.Locked,saving).Contains((RunEconomy.InsightCost-3)+" Cr"),"credit deficit");
        Check(WorkshopSheet.Mark(insight,installed)==WorkshopMark.Fitted,"ownership did not update");
        Check(WorkshopSheet.Mark(insight,closed)==WorkshopMark.Preview,"funds alone can't authorize a purchase");
        Check(WorkshopSheet.Mark(insight,viewOnly)==WorkshopMark.Preview,"offline wallet showed a price");
        Check(WorkshopSheet.Mark(impulse,shop)==WorkshopMark.Trial&&WorkshopSheet.Mark(raz,shop)==WorkshopMark.Trial,
            "free training hidden until pin");
        Check(WorkshopSheet.Preview(WorkshopSkillCatalog.Skill(impulse),WorkshopMark.Trial).Contains("TEĎ")&&
            WorkshopSheet.Preview(WorkshopSkillCatalog.Skill(raz),WorkshopMark.Trial).Contains("stiskni E"),"trial has no cue");
        int mixed=0;
        foreach(var part in WorkshopSkillCatalog.All)
        {
            string path=WorkshopSheet.Path(part);
            foreach(string parent in part.All)Check(path.Contains(WorkshopSkillCatalog.Skill(parent).Title),"missing predecessor");
            foreach(string parent in part.Any)Check(path.Contains(WorkshopSkillCatalog.Skill(parent).Title),"missing alternative");
            if(part.Any.Length>0){mixed++;Check(path.Contains(" nebo "),"choice became mandatory");}
            foreach(var context in new[]{viewOnly,fresh,closed,saving,shop,installed,
                new WorkshopTreeContext(wallet,true,true,true,WorkshopReached.Core,true,false),
                new WorkshopTreeContext(wallet,true,false,false,WorkshopReached.None,true,true)})
            {
                var mark=WorkshopSheet.Mark(part.Id,context);
                var actual=context.For(part.Id);
                Check((mark==WorkshopMark.Buy)==(actual==WorkshopIntent.Buy)&&
                    (mark==WorkshopMark.Trial)==(actual==WorkshopIntent.Practice),"ink disagrees with permission: "+part.Id);
                if(part.Id!=insight&&actual==WorkshopIntent.None)
                    Check(mark==WorkshopMark.Plan&&WorkshopSheet.Status(part,mark,context).StartsWith("NÁVRH")&&
                        WorkshopSheet.Preview(part,mark)==part.Preview,"fake availability or invented effect: "+part.Id);
                var n=new WorkshopDagFocus();
                int index=0;
                while(WorkshopDagChart.Node(index).Id!=part.Id)index++;
                int hover=n.Display(index,true);
                Check(n.Input(WorkshopCommand.Confirm,-1,false,false,context,hover)==WorkshopIntent.None&&
                    n.Pinned&&n.ItemId==part.Id,"first Enter did not pin the displayed item");
                Check(n.Input(WorkshopCommand.Confirm,-1,false,false,context,0)==actual,
                    "pinned Enter followed the pointer or skipped the guard");
            }
        }
        Check(mixed>0,"alternative predecessor tests vacuous");
        var again=new WorkshopDagFocus();
        again.Input(WorkshopCommand.Confirm,-1,false,false,shop);
        Check(again.Input(WorkshopCommand.Confirm,-1,false,false,installed)==WorkshopIntent.None,
            "stale purchase after refresh");
    }
    static void Main()
    {
        Layout();Input();PrintedOffers();
        Console.WriteLine($"PASS {checks} exact 50-node layout, links, input, visible offers and purchase guards without Unity.");
    }
}

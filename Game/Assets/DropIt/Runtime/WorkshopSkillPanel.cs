using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        sealed class TreeCard
        {
            public RectTransform Target;
            public Image Fill;
            public Text Line, Label;
        }
        WorkshopSkillNavigator fullTree;
        WorkshopReached reached;
        RectTransform treeFrame,treeOverview,treeDetail,treeBack,treeInvoke;
        Text treeHeading,treeLabel,treeState,treeCopy,treeNeeds,treePhase,treeInstruction,treePurse,treeCall;
        TreeCard[] treeBranches,treeTabs,treeParts;
        static readonly Color32 TreeDark=new(24,22,63,255), TreeCardFill=new(37,34,83,255), TreeSelected=new(69,57,99,255);
        internal bool IsFullTree=>fullTree!=null;
        internal string TreeBranchId=>fullTree?.Branch.Id;
        internal Vector2 TreeBranchCentre(int index)=>Pixels(treeBranches[index].Target).center;
        internal Vector2 TreeTabCentre(int index)=>Pixels(treeTabs[index].Target).center;
        internal Vector2 TreePartCentre(int index)=>Pixels(treeParts[index].Target).center;
        internal Vector2 TreeInvokeCentre=>Pixels(treeInvoke).center;
        internal void SetReached(WorkshopReached flags)=>reached=flags;

        TreeCard SkillCard(RectTransform parent,float x,float y,float width,float height,string name)
        {
            var box=Panel(parent,x,y,width,height,name);
            Ink(Panel(box,0,0,3,height,"Hřbet lístku"),Rust);
            return new TreeCard {Target=box,Fill=Ink(box,TreeCardFill),
                Line=TextAt(box,16,5,width-28,24,17,"",mono,Amber),
                Label=TextAt(box,16,25,width-28,height-29,27,"",bold,Cream,TextAnchor.MiddleLeft,true)};
        }
        static void SetCard(TreeCard card,string line,string name,bool selected)
        {
            card.Line.text=line;card.Label.text=name;
            card.Fill.color=selected?TreeSelected:TreeCardFill;
            card.Line.color=selected?Amber:Note;
        }
        void BuildSkillTree(Texture2D portrait)
        {
            fullTree=new WorkshopSkillNavigator();
            treeFrame=Panel(sheet,0,0,W,H,"Dílna · rozbalitelná mapa");
            Ink(treeFrame,TreeDark);
            Ink(Panel(treeFrame,37,106,1125,2,"Pravidlo tisku"),Rust);
            TextAt(treeFrame,43,20,512,32,18,"DROP IT / MAPA DÍLNY",mono,Amber);
            treeHeading=TextAt(treeFrame,41,46,730,56,41,"",bold,Cream);
            treeBack=Panel(treeFrame,1003,35,162,53,"Zpět ze stromu");Ink(treeBack,TreeCardFill);
            TextAt(treeBack,0,0,162,53,21,"Zpět · Esc",bold,Cream,TextAnchor.MiddleCenter);
            treePurse=TextAt(treeFrame,813,38,172,46,21,"",mono,Cream,TextAnchor.MiddleRight);
            treeOverview=Panel(treeFrame,0,0,W,H,"Pět větví");treeDetail=Panel(treeFrame,0,0,W,H,"List větve");
            TextAt(treeOverview,44,124,1110,39,23,"Vyber větev. Na další list se dostaneš kliknutím nebo Enterem.",body,Note);
            var backdrop=Panel(treeOverview,390,168,420,381,"Střed · původní pračka");
            Ink(backdrop,new Color32(32,29,79,255));
            var pic=Panel(backdrop,0,-12,420,384,"Render pračky");
            if(portrait)TextureAt(pic,portrait);else pic.gameObject.AddComponent<WorkshopWasher>().raycastTarget=false;
            TextAt(treeOverview,390,542,420,38,17,"00 / PRAČKA · VÝCHOZÍ STROJ",mono,Amber,TextAnchor.MiddleCenter);
            treeBranches=new TreeCard[WorkshopSkillCatalog.BranchCount];
            var at=new[]{new Vector2(49,203),new Vector2(842,203),new Vector2(49,403),new Vector2(842,403),new Vector2(449,601)};
            var ends=new[]{new Vector2(358,250),new Vector2(840,250),new Vector2(358,450),new Vector2(840,450),new Vector2(599,601)};
            for(int i=0;i<treeBranches.Length;i++)
            {
                var edge=ends[i];
                var start=new Vector2(i==0||i==2?398:i==4?599:801,i==4?544:edge.y);
                var route=MarkAt(treeOverview,0,0,W,H,"Linka větve",WorkshopInk.Mark.Route,Note,
                    new[]{start,Vector2.Lerp(start,edge,.57f),edge});
                route.SetDash(true);
                treeBranches[i]=SkillCard(treeOverview,at[i].x,at[i].y,309,83,"Větev");
            }
            TextAt(treeOverview,44,720,1115,46,22,"Dílna je nepovinná. Bez nákupu se dá pokračovat v pádu.",body,Note);

            var paper=Panel(treeDetail,623,143,532,480,"List vybraného dílu");Ink(paper,Linen);
            Ink(Panel(paper,0,0,532,2,"Hrana listu"),Orange);
            treeLabel=TextAt(paper,24,16,484,69,34,"",bold,Field,TextAnchor.MiddleLeft,true);
            treeState=TextAt(paper,25,91,483,29,19,"",mono,Rust);
            treeCopy=TextAt(paper,25,132,483,91,26,"",body,Field,TextAnchor.UpperLeft,true);
            Ink(Panel(paper,25,239,480,1.4f,"Servisní pravidlo"),Rust);
            treePhase=TextAt(paper,25,257,483,75,22,"",body,Rust,TextAnchor.UpperLeft,true);
            treeNeeds=TextAt(paper,25,340,483,115,22,"",body,Field,TextAnchor.UpperLeft,true);
            treeTabs=new TreeCard[1+WorkshopSkillCatalog.GroupCount];
            for(int i=0;i<treeTabs.Length;i++)treeTabs[i]=SkillCard(treeDetail,49,160+i*114,524,86,"Skupina");
            treeParts=new TreeCard[WorkshopSkillCatalog.NodesPerGroup];
            for(int i=0;i<treeParts.Length;i++)treeParts[i]=SkillCard(treeDetail,49,194+i*120,524,93,"Díl");
            treeInvoke=Panel(treeDetail,836,638,320,58,"Aktivní příkaz");Ink(treeInvoke,Orange);
            treeCall=TextAt(treeInvoke,0,0,320,58,25,"",bold,Navy,TextAnchor.MiddleCenter);
            treeInstruction=TextAt(treeDetail,49,709,1103,53,23,"",body,Note,TextAnchor.MiddleLeft,true);
            treeFrame.gameObject.SetActive(false);
        }
        WorkshopTreeContext TreeContext(EconomyFlow flow)
        {
            var profile=flow?.Profile??default;
            var now=reached;
            bool available=flow?.Available==true;
            if(available&&profile.Warmup&&profile.Receipt.Attempt>0)now|=WorkshopReached.CompletedIntro;
            if(available&&profile.Risk&&profile.Receipt.Attempt>0)now|=WorkshopReached.FirstBraced;
            return new WorkshopTreeContext(profile,available,flow?.CanBuy==true,false,now);
        }
        void DrawSkillTree(EconomyFlow flow,bool bought)
        {
            if(treeFrame==null)return;
            treeFrame.gameObject.SetActive(true);
            var view=TreeContext(flow);
            var nav=fullTree;
            var page=nav.Page;
            var branch=nav.Branch;
            bool top=page==WorkshopTreePage.Overview, group=page==WorkshopTreePage.Group;
            treeOverview.gameObject.SetActive(top);treeDetail.gameObject.SetActive(!top);
            treeHeading.text=top?"DÍLNA / PĚT VĚTVÍ":group?branch.Groups[nav.TabIndex-1].Label:branch.Label;
            treePurse.text=view.WalletAvailable?ReceiptTypography.Credits(view.Profile.Balance):"";
            if(top)
            {
                canBuy=false;
                for(int i=0;i<treeBranches.Length;i++){
                    var b=WorkshopSkillCatalog.Branch(i);
                    SetCard(treeBranches[i],$"{i+1:00} / VĚTEV",b.Label,i==nav.BranchIndex);
                }
                return;
            }
            for(int i=0;i<treeTabs.Length;i++)treeTabs[i].Target.gameObject.SetActive(!group);
            for(int i=0;i<treeParts.Length;i++)treeParts[i].Target.gameObject.SetActive(group);
            if(group)
            {
                var pageNodes=branch.Groups[nav.TabIndex-1].Skills;
                for(int i=0;i<treeParts.Length;i++)
                {
                    var n=WorkshopSkillCatalog.Skill(pageNodes[i]);
                    SetCard(treeParts[i],$"{i+1:00} / NÁVRH",n.Title,i==nav.SkillIndex);
                }
            }
            else
            {
                SetCard(treeTabs[0],"ZÁKLAD VĚTVE",WorkshopSkillCatalog.Skill(branch.Entry).Title,nav.TabIndex==0);
                for(int i=1;i<treeTabs.Length;i++)SetCard(treeTabs[i],"ROZBALIT SKUPINU",branch.Groups[i-1].Label,nav.TabIndex==i);
            }
            var action=view.For(nav.ItemId);
            canBuy=action==WorkshopIntent.Buy;
            treeInvoke.gameObject.SetActive(action==WorkshopIntent.Buy);
            treeCall.text=canBuy?$"Koupit za {RunEconomy.InsightCost} Cr":"";
            treeInstruction.text=group?"Šipky nebo Tab: výběr dílu. Esc: zpět na větev.":
                action!=WorkshopIntent.None?"Příkaz lze vybrat kliknutím nebo Enterem.":"Klikni na skupinu a rozbal díly. Esc: všechny větve.";
            var skill=nav.Skill;
            if(skill.Id==null)
            {
                treeLabel.text=branch.Groups[nav.TabIndex-1].Label;treeState.text="SKUPINA NÁVRHŮ";
                treeCopy.text=branch.Hint;treePhase.text="Enter nebo kliknutí skupinu rozbalí.";treeNeeds.text="";
                return;
            }
            treeLabel.text=skill.Title;
            treeCopy.text=skill.Preview;
            treeNeeds.text=WorkshopSkillCatalog.Requires(skill);
            bool seen=view.Has(WorkshopSkillCatalog.Milestone(skill.Zone));
            treeState.text=seen?"NÁVRH · NENÍ V HŘE":"NÁVRH · POZDĚJI";
            treePhase.text=seen?"Etapa za tebou. Tento díl je stále jen návrh.":"Předpoklad návrhu: "+WorkshopSkillCatalog.PhaseNeed(skill.Zone);
            if(skill.Id=="read.prusvit")
            {
                var state=WorkshopModel.Status(WorkshopNode.Insight,view.Profile,view.WalletAvailable);
                treeState.text=state switch
                {
                    WorkshopStatus.Owned=>"PILOT · ODEMČENO",WorkshopStatus.Ready=>"PILOT · DOSTUPNÝ",
                    WorkshopStatus.FirstDrop=>"PILOT · PO PRVNÍM PÁDU",WorkshopStatus.NotEnough=>"PILOT · ZAMČENO",
                    _=>"NEDOSTUPNÝ V TOMTO REŽIMU"
                };
                treePhase.text=state==WorkshopStatus.Owned?(bought?"Zaplaceno. Průsvit funguje při míření.":"Funguje při míření."):
                    state==WorkshopStatus.FirstDrop?"Nejprve skutečně dokonči normální pád.":state==WorkshopStatus.NotEnough?
                    $"Na účtu chybí {RunEconomy.InsightCost-view.Profile.Balance} Cr.":state==WorkshopStatus.Ready?
                    "Volitelná úprava v tomto pilotu.":"V kampani bez účtu je to jen přehled. Průchod nevyžaduje Průsvit.";
            }
        }
        WorkshopIntent SkillTreeInput(EconomyFlow flow,WorkshopCommand command,Vector2 mouse,bool press)
        {
            var nav=fullTree;
            var hit=WorkshopTreeHit.None;
            int at=-1;
            if(press)
            {
                if(Pixels(treeBack).Contains(mouse))hit=WorkshopTreeHit.Back;
                else if(treeInvoke.gameObject.activeInHierarchy&&Pixels(treeInvoke).Contains(mouse))hit=WorkshopTreeHit.Invoke;
                else
                {
                    var set=nav.Page==WorkshopTreePage.Overview?treeBranches:nav.Page==WorkshopTreePage.Group?treeParts:treeTabs;
                    for(int i=0;i<set.Length;i++)if(Pixels(set[i].Target).Contains(mouse))
                    {
                        at=i;hit=nav.Page==WorkshopTreePage.Overview?WorkshopTreeHit.Branch:
                            nav.Page==WorkshopTreePage.Group?WorkshopTreeHit.Part:WorkshopTreeHit.Tab;break;
                    }
                }
            }
            var oldPage=nav.Page;int oldBranch=nav.BranchIndex,oldTab=nav.TabIndex,oldPart=nav.SkillIndex;
            var intent=nav.Input(command,hit,at,TreeContext(flow));
            if(intent==WorkshopIntent.None&&(nav.Page!=oldPage||nav.BranchIndex!=oldBranch||nav.TabIndex!=oldTab||nav.SkillIndex!=oldPart))
                DrawSkillTree(flow,false);
            return intent;
        }
    }
}

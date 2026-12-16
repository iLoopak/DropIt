using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        sealed class MapNode
        {
            public RectTransform Target;
            public WorkshopComicStock Socket,Icon;
        }
        WorkshopDagFocus fullTree;
        WorkshopReached reached;
        RectTransform treeFrame,treeBack,treeInvoke,treeWallet;
        Text treeLabel,treeState,treeCopy,treeNeeds,treeInstruction,treePurse,treeMode,treeLane,treeCall;
        MapNode[] treeNodes;
        WorkshopComicStock[] lanePlates;
        WorkshopDagInk treeWires;
        WorkshopComicStock treeBackArt,treeInvokeArt;
        Font comic;
        int visibleTreeIndex=-1, paintedFocus=-1, paintedHover=-1;
        bool paintedPin, pointerModality;
        Vector2 priorTreeMouse;
        bool sampledTreeMouse;
        internal bool IsFullTree=>fullTree!=null;
        internal string TreeBranchId=>fullTree?.BranchId;
        internal string TreePreviewId=>visibleTreeIndex<0?null:WorkshopDagChart.Node(visibleTreeIndex).Id;
        internal Vector2 TreeNodeCentre(int index)=>Pixels(treeNodes[index].Target).center;
        internal Vector2 TreeInvokeCentre=>Pixels(treeInvoke).center;
        internal int VisibleTreeNodeCount
        {
            get
            {
                int count=0;
                if(treeNodes!=null)foreach(var n in treeNodes)if(n.Target.gameObject.activeInHierarchy)count++;
                return count;
            }
        }
        internal void SetReached(WorkshopReached flags)=>reached=flags;

        static WorkshopComicStock ComicAt(RectTransform rect,WorkshopComicStock.Form mark,int glyph=0)
        {
            var art=rect.gameObject.AddComponent<WorkshopComicStock>();
            art.raycastTarget=false;art.Kind(mark,glyph);return art;
        }
        Text ComicTitle(RectTransform parent,float x,float y,float width,float height,int px,string value,
            Color32 tint,Color32 shade,float angle=0)
        {
            var label=TextAt(parent,x,y,width,height,px,value,comic,tint);
            label.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(3.2f,-3.3f);shadow.effectColor=shade;
            return label;
        }
        static void SetSized(Text t,string value,int max,int minimum)
        {
            t.text=value;t.fontSize=max;
            var bounds=t.rectTransform.rect;
            bool wrap=t.horizontalOverflow==HorizontalWrapMode.Wrap;
            // Fixed paper, responsive type. Fit exact Czech glyph widths or
            // wrapping heights using the same generator checked by Fits().
            while(t.fontSize>minimum)
            {
                float needed=wrap?t.preferredHeight:t.preferredWidth;
                if(needed<=(wrap?bounds.height:bounds.width)-1f)break;
                t.fontSize--;
            }
        }
        void BuildSkillTree()
        {
            fullTree=new WorkshopDagFocus();
            comic=Resources.Load<Font>("DropIt/InkHud/Bangers-Regular");
            if(!comic)comic=bold;
            treeFrame=Panel(sheet,0,0,W,H,"Dílna · jedna rozložená mapa");
            ComicAt(treeFrame,WorkshopComicStock.Form.Map);
            ComicTitle(treeFrame,41,34,318,104,99,"DÍLNA!",WorkshopComicStock.Cream,WorkshopComicStock.Rust,3.8f);
            TextAt(treeFrame,379,17,328,30,18,"DROP IT / SERVISNÍ VÝKRES",mono,WorkshopComicStock.Gold);
            TextAt(treeFrame,378,62,317,44,25,$"{WorkshopSkillCatalog.BranchCount} VĚTVÍ / {WorkshopDagChart.Count} DÍLŮ",bold,WorkshopComicStock.Cream);

            // The product is only the root mark: 78/1200 of page width, not
            // another portrait or essential interaction. Spare edge remains
            // paper; future features have no slot, price or target at present.
            ComicAt(Panel(treeFrame,704,19,78,78,"Otisk instrukce"),WorkshopComicStock.Form.Stamp);
            var drawing=Panel(treeFrame,717,30,52,54,"Malý výkres pračky");
            drawing.localRotation=Quaternion.Euler(0,0,4f);
            drawing.gameObject.AddComponent<WorkshopWasher>().raycastTarget=false;

            treeMode=TextAt(treeFrame,802,38,191,51,19,"REŽIM NÁHLEDU",bold,WorkshopComicStock.Cream,TextAnchor.MiddleCenter);
            treeWallet=Panel(treeFrame,804,33,188,61,"Zůstatek skutečného účtu");
            ComicAt(treeWallet,WorkshopComicStock.Form.Ledger);
            treePurse=TextAt(treeWallet,15,0,147,51,23,"",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            treeBack=Panel(treeFrame,1023,33,148,62,"Zpět ze stromu");
            treeBackArt=ComicAt(treeBack,WorkshopComicStock.Form.Ledger);
            ComicTitle(treeBack,15,1,69,51,29,"ZPĚT",WorkshopComicStock.Ink,WorkshopComicStock.Paper);
            TextAt(treeBack,87,1,48,51,19,"Esc",bold,WorkshopComicStock.Ink);

            treeWires=Panel(treeFrame,0,0,W,H,"Skutečné závislosti, křížení jen u zvoleného uzlu").gameObject.AddComponent<WorkshopDagInk>();
            treeWires.raycastTarget=false;
            lanePlates=new WorkshopComicStock[WorkshopSkillCatalog.BranchCount];
            for(int i=0;i<lanePlates.Length;i++)
            {
                var b=WorkshopSkillCatalog.Branch(i);
                var lane=Panel(treeFrame,43,168+89*i,156,56,"Větev · "+b.Label);
                lanePlates[i]=ComicAt(lane,WorkshopComicStock.Form.Lane);
                TextAt(lane,11,0,36,49,21,$"{i+1:00}",bold,WorkshopComicStock.Ink);
                var name=ComicTitle(lane,49,0,94,50,27,"",WorkshopComicStock.Ink,WorkshopComicStock.Coral);
                SetSized(name,b.Label.ToUpperInvariant(),27,21);
            }
            treeNodes=new MapNode[WorkshopDagChart.Count];
            for(int i=0;i<treeNodes.Length;i++)
            {
                var n=WorkshopDagChart.Node(i);
                float half=WorkshopDagChart.Hit*.5f;
                string name=WorkshopSkillCatalog.Skill(n.Id).Title;
                var target=Panel(treeFrame,n.X-half,n.Y-half,WorkshopDagChart.Hit,WorkshopDagChart.Hit,"Uzel · "+name);
                float icon=n.Column==0?62:55;
                float margin=half-icon*.5f;
                int stock=n.Column==0?0:1+(n.Column-1)/3;
                treeNodes[i]=new MapNode{Target=target,
                    Socket=ComicAt(Panel(target,margin,margin,icon,icon,"Kontura servisního dílu"),WorkshopComicStock.Form.Socket,stock),
                    Icon=ComicAt(Panel(target,25,24,34,32,"Piktogram skutečné větve"),WorkshopComicStock.Form.Symbol,n.Lane+stock*5)};
            }

            var slip=Panel(treeFrame,43,647,1124,142,"Popis na stejném výkresu");
            ComicAt(slip,WorkshopComicStock.Form.Inspector);
            treeLane=TextAt(slip,34,10,362,28,21,"",bold,WorkshopComicStock.Rust);
            treeLabel=ComicTitle(slip,32,37,384,59,48,"",WorkshopComicStock.Ink,WorkshopComicStock.Ochre);
            treeState=TextAt(slip,33,90,392,30,20,"",bold,WorkshopComicStock.Ink);
            treeCopy=TextAt(slip,415,12,667,75,26,"",body,WorkshopComicStock.Ink,TextAnchor.UpperLeft,true);
            treeInstruction=TextAt(slip,415,92,323,29,20,"",bold,WorkshopComicStock.Rust);
            treeNeeds=TextAt(slip,755,88,315,34,19,"",body,WorkshopComicStock.Ink,TextAnchor.UpperLeft,true);
            treeInvoke=Panel(slip,805,81,268,45,"Potvrdit existující úpravu");
            treeInvokeArt=ComicAt(treeInvoke,WorkshopComicStock.Form.Ledger);
            treeInvokeArt.Emphasis(true,false);
            treeCall=TextAt(treeInvoke,12,0,227,39,20,"",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            treeFrame.gameObject.SetActive(false);
        }
        void ResetDiagramFocus()
        {
            fullTree?.Reset();
            visibleTreeIndex=paintedFocus=paintedHover=-1;
            paintedPin=false;pointerModality=false;sampledTreeMouse=false;
        }
        WorkshopTreeContext TreeContext(EconomyFlow flow)
        {
            var profile=flow?.Profile??default;
            var now=reached;
            bool available=flow?.Available==true;
            if(available&&profile.Warmup&&profile.Receipt.Attempt>0)now|=WorkshopReached.CompletedIntro;
            if(available&&profile.Risk&&profile.Receipt.Attempt>0)now|=WorkshopReached.FirstBraced;
            if(available&&flow?.IsCampaignWallet==true&&profile.Catch)now|=WorkshopReached.Ground;
            return new WorkshopTreeContext(profile,available,flow?.CanBuy==true,
                practiceOffer&&flow?.CanCampaignPractice==true,now,campaignPractice:flow?.IsCampaignWallet==true,
                razTrial:practiceRazOffer&&flow?.CanCampaignPractice==true);
        }
        void DrawSkillTree(EconomyFlow flow,bool bought)
        {
            if(treeFrame==null)return;
            treeFrame.gameObject.SetActive(true);
            UpdateDiagram(flow,fullTree.Focus,-1,bought);
        }
        void UpdateDiagram(EconomyFlow flow,int selection,int hover,bool bought=false)
        {
            var view=TreeContext(flow);
            SetServiceEntryVisible(practiceServiceOffer&&flow?.CanCampaignPractice==true);
            bool pinned=fullTree.Pinned;
            treeWallet.gameObject.SetActive(view.WalletAvailable);
            treeMode.gameObject.SetActive(!view.WalletAvailable);
            SetSized(treePurse,view.WalletAvailable?ReceiptTypography.Credits(view.Profile.Balance):"",25,17);
            if(paintedFocus!=fullTree.Focus||paintedHover!=hover)
            {
                for(int i=0;i<treeNodes.Length;i++)
                {
                    var n=treeNodes[i];bool selected=i==fullTree.Focus;
                    n.Socket.Emphasis(selected,i==hover);n.Icon.Emphasis(selected,false);
                }
                paintedFocus=fullTree.Focus;paintedHover=hover;
            }
            var point=WorkshopDagChart.Node(selection);
            var branch=WorkshopSkillCatalog.Branch(point.Lane);
            for(int i=0;i<lanePlates.Length;i++)lanePlates[i].Emphasis(i==point.Lane,false);
            treeWires.Trace(selection);
            var skill=WorkshopSkillCatalog.Skill(point.Id);
            SetSized(treeLane,$"{point.Lane+1:00} / {branch.Label.ToUpperInvariant()}",21,17);
            SetSized(treeLabel,skill.Title.ToUpperInvariant(),48,31);
            SetSized(treeCopy,skill.Preview,26,22);

            var action=pinned?view.For(fullTree.ItemId):WorkshopIntent.None;
            canBuy=action==WorkshopIntent.Buy;
            bool canTry=action==WorkshopIntent.Practice;
            treeInvoke.gameObject.SetActive(canBuy||canTry);
            SetSized(treeCall,canBuy?$"Koupit za {RunEconomy.InsightCost} Cr":canTry?"Vyzkoušet zdarma":"",23,17);
            treeNeeds.gameObject.SetActive(!canBuy&&!canTry);
            string extra="Šipky / Tab: vyber díl";
            string direction=pinned?"Esc: zavřít list":"Klik / Enter: otevřít list";
            string status=view.Has(WorkshopSkillCatalog.Milestone(skill.Zone))?"PLÁNOVANÁ ÚPRAVA":"PLÁNOVANÁ ÚPRAVA · POZDĚJI";
            if(pinned)
            {
                extra=DependencyNote(in skill);
            }
            if(point.Id=="read.prusvit")
            {
                var state=WorkshopModel.Status(WorkshopNode.Insight,view.Profile,view.WalletAvailable);
                status=state switch
                {
                    WorkshopStatus.Owned=>"PILOT · ODEMČENO",WorkshopStatus.Ready=>"PILOT · DOSTUPNÝ",
                    WorkshopStatus.FirstDrop=>"PILOT · PO PRVNÍM PÁDU",WorkshopStatus.NotEnough=>"PILOT · ZAMČENO",
                    _=>"V KAMPANI JEN NÁHLED"
                };
                if(pinned&&!canBuy)
                    extra=state==WorkshopStatus.Owned?(bought?"Zaplaceno. Průsvit funguje při míření.":"Funguje při míření."):
                        state==WorkshopStatus.FirstDrop?"Nejprve dokonči normální pád.":state==WorkshopStatus.NotEnough?
                        $"Chybí {RunEconomy.InsightCost-view.Profile.Balance} Cr.":"Průchod úpravu nepotřebuje.";
                if(canBuy)direction="Enter / klik: potvrdit nákup";
            }
            if(point.Id=="steer.impulse"&&pinned)
            {
                if(practiceUnavailable)extra="Zkoušku tady nelze otevřít.";
                if(canTry)
                {
                    status="ZKOUŠKA · TŘI PATRA";
                    direction=practiceResult==ForkPracticeResult.None?"Enter / klik: zkusit":
                        ForkPracticeFeedback.Copy(practiceResult).Outcome;
                }
            }
            if(point.Id=="strike.coupler"&&pinned)
            {
                if(practiceRazUnavailable)extra="Zkoušku tady nelze otevřít.";
                if(canTry)
                {
                    status="RÁZ · TŘI PATRA";
                    SetSized(treeCopy,"Vyzkoušej nalezené závaží. Spojku zatím nekupuješ.",26,22);
                    direction=practiceRazResult==RazPracticeOutcome.None?"Enter / klik: zkusit":RazResultCopy(practiceRazResult);
                }
            }
            SetSized(treeState,status,20,17);
            SetSized(treeInstruction,direction,20,18);
            SetSized(treeNeeds,extra,19,17);
            visibleTreeIndex=selection;paintedPin=pinned;
        }
        static string DependencyNote(in WorkshopSkill skill)
        {
            var all=skill.All;var any=skill.Any;
            if(all.Length==0&&any.Length==0)return "Bez závislosti v návrhu";
            if(all.Length==1&&any.Length==0)return "Podmínka: "+WorkshopSkillCatalog.Skill(all[0]).Title;
            if(all.Length==0)return $"Stačí jedna z {any.Length} čárkovaných cest";
            return any.Length>0?$"{all.Length} pevné · {any.Length} alternativní":$"{all.Length} pevné závislosti";
        }
        WorkshopIntent SkillTreeInput(EconomyFlow flow,WorkshopCommand command,Vector2 mouse,bool press)
        {
            var nav=fullTree;
            bool keyMove=command is WorkshopCommand.Left or WorkshopCommand.Right or WorkshopCommand.Up or WorkshopCommand.Down
                or WorkshopCommand.Next or WorkshopCommand.Previous or WorkshopCommand.Confirm or WorkshopCommand.Back;
            if(keyMove)pointerModality=false;
            else if(press||(sampledTreeMouse&&(mouse-priorTreeMouse).sqrMagnitude>4f))pointerModality=true;
            priorTreeMouse=mouse;sampledTreeMouse=true;
            int hover=-1;
            if(pointerModality)
                for(int i=0;i<treeNodes.Length;i++)if(Pixels(treeNodes[i].Target).Contains(mouse)){hover=i;break;}
            bool overBack=Pixels(treeBack).Contains(mouse);
            bool overInvoke=treeInvoke.gameObject.activeInHierarchy&&Pixels(treeInvoke).Contains(mouse);
            if(command is not (WorkshopCommand.Back or WorkshopCommand.Toggle)&&
                !(press&&(overBack||overInvoke))&&ServiceEntryIntent(command,mouse,press))
                return WorkshopIntent.PracticeService;
            treeBackArt.Emphasis(overBack,false);
            treeInvokeArt.Emphasis(!overInvoke,overInvoke);
            var intent=nav.Input(command,press&&!overBack&&!overInvoke?hover:-1,press&&overBack,press&&overInvoke,TreeContext(flow));
            int showing=nav.Display(hover,pointerModality);
            if(intent==WorkshopIntent.None&&(showing!=visibleTreeIndex||nav.Pinned!=paintedPin||paintedFocus!=nav.Focus||paintedHover!=hover))
                UpdateDiagram(flow,showing,hover);
            return intent;
        }
    }
}

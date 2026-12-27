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
        WorkshopWasher sealWasher;
        Image sealPortrait;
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
        // Optional, caller-supplied transparent portrait, after EnableSkillTree.
        // No guessed resource name, placeholder slot or extra target in the map.
        internal void SetWorkshopSeal(Sprite portrait)
        {
            if(!sealWasher)return;
            if(portrait&&!sealPortrait)
            {
                var seal=Panel(treeFrame,714,26,58,62,"Portrét na pečeti");
                sealPortrait=seal.gameObject.AddComponent<Image>();
                sealPortrait.raycastTarget=false;sealPortrait.preserveAspect=true;
            }
            if(sealPortrait){sealPortrait.sprite=portrait;sealPortrait.enabled=portrait!=null;}
            sealWasher.enabled=portrait==null;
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
            sealWasher=drawing.gameObject.AddComponent<WorkshopWasher>();sealWasher.raycastTarget=false;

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
            treeLane=TextAt(slip,34,4,362,28,20,"",bold,WorkshopComicStock.Rust);
            treeLabel=ComicTitle(slip,32,40,372,55,46,"",WorkshopComicStock.Ink,WorkshopComicStock.Ochre);
            treeState=TextAt(slip,33,90,392,30,20,"",bold,WorkshopComicStock.Ink);
            treeCopy=TextAt(slip,415,12,644,62,26,"",body,WorkshopComicStock.Ink,TextAnchor.UpperLeft,true);
            treeInstruction=TextAt(slip,415,83,345,31,20,"",bold,WorkshopComicStock.Rust);
            treeNeeds=TextAt(slip,646,83,420,31,21,"",body,WorkshopComicStock.Ink,TextAnchor.MiddleRight);
            treeInvoke=Panel(slip,780,74,288,45,"Potvrdit existující úpravu");
            treeInvokeArt=ComicAt(treeInvoke,WorkshopComicStock.Form.Ledger);
            treeInvokeArt.Emphasis(true,false);
            treeCall=TextAt(treeInvoke,12,0,242,39,20,"",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            treeFrame.gameObject.SetActive(false);
        }
        void ResetDiagramFocus()
        {
            servicePurchase.Cancel();
            fullTree?.Reset();
            visibleTreeIndex=paintedFocus=paintedHover=-1;
            paintedPin=false;pointerModality=false;sampledTreeMouse=false;
        }
        CampaignBench ordinaryBench;
        internal void SetBench(CampaignBench value)=>ordinaryBench=value;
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
                razTrial:practiceRazOffer&&flow?.CanCampaignPractice==true,
                bench:ordinaryBench?.HasSlot==true?ordinaryBench.Intent:null);
        }
        void DrawSkillTree(EconomyFlow flow,bool bought)
        {
            if(treeFrame==null)return;
            treeFrame.gameObject.SetActive(true);
            UpdateDiagram(flow,fullTree.Focus,-1,bought);
        }
        CampaignRelayAccount relayGuide;
        internal void SetRelayGuide(CampaignRelayAccount mode)=>relayGuide=mode;
        WorkshopMark DisplayMark(string id,in WorkshopTreeContext view)
        {
            var part=CampaignBench.Part(id);
            if(ordinaryBench?.HasSlot==true&&part!=BenchPart.None)
                return ordinaryBench.Has(part)?WorkshopMark.Fitted:ordinaryBench.CanOrder(part)?WorkshopMark.Buy:WorkshopMark.Locked;
            if(relayGuide?.Ledger.Available==true&&id=="steer.impulse")
                return relayGuide.Capacity>0?WorkshopMark.Fitted:WorkshopMark.Locked;
            return WorkshopSheet.Mark(id,view);
        }
        void UpdateDiagram(EconomyFlow flow,int selection,int hover,bool bought=false)
        {
            var view=TreeContext(flow);
            SetServiceEntryVisible(practiceServiceOffer&&flow?.CanCampaignPractice==true);
            RefreshServicePurchase(flow);
            bool pinned=fullTree.Pinned;
            UpdateTryoutEntry(flow,fullTree.ItemId,pinned);
            treeWallet.gameObject.SetActive(view.WalletAvailable);
            treeMode.gameObject.SetActive(!view.WalletAvailable);
            SetSized(treePurse,view.WalletAvailable?ReceiptTypography.Credits(view.Profile.Balance):"",25,17);
            // Refresh capabilities as well as focus: buying a part or losing a
            // trial can leave the cursor still. Stock only dirties changed ink.
            for(int i=0;i<treeNodes.Length;i++)
            {
                var n=treeNodes[i];
                var stamp=DisplayMark(WorkshopDagChart.Node(i).Id,view);
                n.Socket.Mark(stamp);n.Icon.Mark(stamp);
                n.Socket.Emphasis(i==selection,pinned&&i==hover&&i!=selection);
                n.Icon.Emphasis(i==selection,false);
            }
            paintedFocus=fullTree.Focus;paintedHover=hover;
            var point=WorkshopDagChart.Node(selection);
            var branch=WorkshopSkillCatalog.Branch(point.Lane);
            for(int i=0;i<lanePlates.Length;i++)lanePlates[i].Emphasis(i==point.Lane,false);
            treeWires.Trace(selection);
            var skill=WorkshopSkillCatalog.Skill(point.Id);
            SetSized(treeLane,$"{point.Lane+1:00} / {branch.Label.ToUpperInvariant()}",20,17);
            SetSized(treeLabel,skill.Title.ToUpperInvariant(),46,31);
            var mark=DisplayMark(point.Id,view);
            bool playing=relayGuide?.Ledger.Available==true;
            bool relayImpulse=playing&&point.Id=="steer.impulse";
            string copy=relayImpulse?"Po sebrání stiskni šipku ke spáře. Průrazem získáš další impuls.":
                playing&&point.Id=="read.prusvit"?"Ukáže spáry při míření a napoví směr ještě před kroužkem.":
                WorkshopSheet.Preview(skill,mark);
            string state=relayImpulse?(relayGuide.Capacity>0?$"IMPULSY NA PÁD: {relayGuide.Capacity}":"PO DVOU STROPECH"):
                WorkshopSheet.Status(skill,mark,view);
            var part=CampaignBench.Part(point.Id);
            bool project=ordinaryBench?.HasSlot==true&&part!=BenchPart.None;
            if(project)
            {
                copy=part==BenchPart.Scanner?"Při míření najde dosud neproplacené vybavení. Srovnej stopu a skutečně ho rozbij.":
                    part==BenchPart.Timed?"F u běžné desky brzdi do pružiny. U výztuhy hledej TLAK POMŮŽE a stiskni F na TEĎ. Po šesti dalších stropech tlak unikne.":
                    part==BenchPart.Pad?"Před výztuhou šipkou sklop patku. Pračka odskočí o pruh a znovu udeří do téže desky, slaběji. Bez šipky neodskakuje.":
                    part==BenchPart.Excursion?"Vlevo: svah. Přeskoč hranu (←) na druhou stopu, nebo zůstaň v žlabu a načasuj E. Vpravo: let do věže.":
                    part==BenchPart.Anchor?"Dva výjezdy. Opačnou šipkou se můžeš vrátit na původní stopu, než rozbiješ další 4 stropy.":
                    part==BenchPart.Rotor?"Šipkou za letu skoč o pruh. Další náboj: 12 stropů, nebo rozbité vybavení a 3 stropy. Až 3× za pád.":
                    "Na místě posledního nárazu můžeš výztuhu prorazit. Srovnej kroužek a před zásahem stiskni E.";
                state=ordinaryBench.Has(part)?ordinaryBench.Equipped==part?"NASAZENO":"VE VÝBAVĚ":
                    !ordinaryBench.HasJob(part)?part==BenchPart.Timed?"RÁZOVÁ SPOJKA + 12 STROPŮ":part==BenchPart.Pad?"OTEVŘI 12 STROPŮ":part==BenchPart.Excursion?"NEJDŘÍV PROJDI ÚSEK":part==BenchPart.Anchor?"IMPULS + 12 STROPŮ":part==BenchPart.Scanner?"V DOSAHU BEZ CÍLE":part==BenchPart.Rotor?"ZA PRVNÍ VÝZTUHOU":"CHYBÍ VHODNÝ NÁRAZ":
                    ordinaryBench.CanOrder(part)?$"DÍL · {CampaignBench.Cost(part)} Cr":$"CHYBÍ {CampaignBench.Cost(part)-view.Profile.Balance} Cr";
            }
            if(!project&&TryoutGate(flow,part)){
                state="ZKOUŠKA BEZ KOUPĚ";
                copy=part==BenchPart.Timed?"Dvakrát stiskni F: nejdřív ulož tlak při průrazu, pak ho vrať do výztuhy.":"Šipkou sklop patku. Zkus, jak rozdílně dopadne odraz ze středu a od kraje.";
            }
            SetSized(treeCopy,copy,26,22);
            SetSized(treeState,state,21,18);

            // Never enable an action on a preview. The pinned target and
            // context are checked again by the input handler at confirmation.
            var action=pinned?view.For(fullTree.ItemId):WorkshopIntent.None;
            canBuy=action is WorkshopIntent.Buy or WorkshopIntent.BuyScanner or WorkshopIntent.BuyRam or WorkshopIntent.BuyRotor or WorkshopIntent.BuyAnchor or WorkshopIntent.BuyExcursion or WorkshopIntent.BuyPad or WorkshopIntent.BuyTimed;
            bool canTry=action==WorkshopIntent.Practice;
            bool canFit=action is WorkshopIntent.FitScanner or WorkshopIntent.FitRam or WorkshopIntent.FitRotor or WorkshopIntent.FitAnchor or WorkshopIntent.FitExcursion or WorkshopIntent.FitPad or WorkshopIntent.FitTimed;
            treeInvoke.gameObject.SetActive(canBuy||canTry||canFit);
            treeInvokeArt.Mark(mark);
            SetSized(treeCall,canBuy?$"Koupit za {(project?CampaignBench.Cost(part):RunEconomy.InsightCost)} Cr":
                canFit?(ordinaryBench.Equipped==part?"Sundat díl":"Nasadit díl"):canTry?"Vyzkoušet zdarma":"",23,18);
            treeNeeds.gameObject.SetActive(!canBuy&&!canTry&&!canFit);
            string extra=mark==WorkshopMark.Plan?WorkshopSheet.Path(skill):"Šipky / Tab: vybrat díl";
            string direction=pinned?"Esc: odepnout":"Enter / klik: detail";
            if(ordinaryBench?.HasSlot==true&&!project)extra="5: let · 6: odraz · 7: Na čas";
            if(project&&!ordinaryBench.HasJob(part)&&!ordinaryBench.Has(part))
                extra=part==BenchPart.Timed?"Kup Rázovou spojku a otevři 12 stropů.":part==BenchPart.Pad?"Otevři 12 stropů běžným pádem.":part==BenchPart.Excursion?"Nejdřív se dostaň pod obě cílová patra.":part==BenchPart.Anchor?"Kup Boční impuls a otevři 12 stropů.":part==BenchPart.Scanner?"Zkus další věž nebo pokračuj níž.":part==BenchPart.Rotor?"Proraz první výztuhu.":"Nejprve se zastav na výztuze.";
            if(!project&&TryoutGate(flow,part))extra="Průsvit odemkne nákup. Zkouška nic nestojí.";
            if(canBuy)direction="Enter: koupit";
            if(canFit)direction="Enter: změnit výbavu";
            if(bought&&mark==WorkshopMark.Fitted&&ordinaryBench==null)extra="Průsvit funguje při míření.";
            if(canTry)
            {
                direction="Enter: vyzkoušet";
                if(point.Id=="steer.impulse"&&practiceResult!=ForkPracticeResult.None)
                    direction=ForkPracticeFeedback.Copy(practiceResult).Outcome;
                if(point.Id=="strike.coupler"&&practiceRazResult!=RazPracticeOutcome.None)
                    direction=RazResultCopy(practiceRazResult);
            }
            else if((point.Id=="steer.impulse"&&practiceUnavailable)||(point.Id=="strike.coupler"&&practiceRazUnavailable))
                extra="Zkoušku tady nelze otevřít.";
            SetSized(treeInstruction,direction,canBuy||canTry?21:18,18);
            SetSized(treeNeeds,extra,21,17);
            visibleTreeIndex=selection;paintedPin=pinned;
        }
        WorkshopIntent SkillTreeInput(EconomyFlow flow,WorkshopCommand command,Vector2 mouse,bool press)
        {
            var nav=fullTree;
            if(OpenTryoutIfChosen(flow,command,mouse,press))return WorkshopIntent.None;
            if((ordinaryBench?.HasSlot==true||ShortcutTryout(flow,command))&&(command is WorkshopCommand.ShowScanner or WorkshopCommand.ShowRam or WorkshopCommand.ShowRotor or WorkshopCommand.ShowAnchor or WorkshopCommand.ShowExcursion or WorkshopCommand.ShowPad or WorkshopCommand.ShowTimed))
            {
                pointerModality=false;nav.Inspect(command==WorkshopCommand.ShowScanner?CampaignBench.ScannerId:
                    command==WorkshopCommand.ShowTimed?CampaignBench.TimedId:command==WorkshopCommand.ShowPad?CampaignBench.PadId:command==WorkshopCommand.ShowExcursion?CampaignBench.ExcursionId:command==WorkshopCommand.ShowAnchor?CampaignBench.AnchorId:command==WorkshopCommand.ShowRotor?CampaignBench.RotorId:CampaignBench.RamId);
                UpdateDiagram(flow,nav.Focus,-1);
                return WorkshopIntent.None; // selection only, never buys or equips
            }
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
            var intent=nav.Input(command,press&&!overBack&&!overInvoke?hover:-1,press&&overBack,press&&overInvoke,TreeContext(flow),visibleTreeIndex);
            int showing=nav.Display(hover,pointerModality);
            if(intent==WorkshopIntent.None&&(showing!=visibleTreeIndex||nav.Pinned!=paintedPin||paintedFocus!=nav.Focus||paintedHover!=hover))
                UpdateDiagram(flow,showing,hover);
            return intent;
        }
    }
}

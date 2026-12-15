using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        Core51Pilot core51Desk;
        bool core51PublicDesk;
        RectTransform core51Tab,core51Page,core51Buy,core51Back;
        Text core51Body,core51Action,core51Title;
        internal void SetCore51(Core51Pilot pilot,bool playtest){core51Desk=pilot;core51PublicDesk=playtest;}
        void BuildCore51()
        {
            // Independent classified slip. It neither displaces the 50-node
            // diagram nor acquires anything by hovering/focusing that map.
            core51Tab=Panel(treeFrame,804,103,367,43,"Utajený díl · K");
            ComicAt(core51Tab,WorkshopComicStock.Form.Ledger);
            TextAt(core51Tab,12,0,338,39,19,"51 · KONCOVÉ ŽDÍMÁNÍ  [K]",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);

            var hood=Panel(treeFrame,0,0,W,H,"Utajená příloha Dílny");
            Ink(hood,new Color32(16,12,47,218));
            core51Page=hood;
            var sheet51=Panel(hood,201,187,798,426,"Servisní příloha k jádru");
            ComicAt(sheet51,WorkshopComicStock.Form.Inspector);
            TextAt(sheet51,35,22,650,34,22,"51 / UTAJENÝ DÍL",bold,WorkshopComicStock.Rust);
            core51Title=ComicTitle(sheet51,31,58,722,78,59,"KONCOVÉ ŽDÍMÁNÍ",WorkshopComicStock.Ink,WorkshopComicStock.Ochre);
            core51Body=TextAt(sheet51,36,151,717,148,25,"",body,WorkshopComicStock.Ink,TextAnchor.UpperLeft,true);
            core51Back=Panel(sheet51,38,343,186,55,"Zpět na mapu Dílny");
            ComicAt(core51Back,WorkshopComicStock.Form.Ledger);
            TextAt(core51Back,8,1,168,50,21,"Zpět  [Esc]",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            core51Buy=Panel(sheet51,396,343,356,55,"Potvrdit skutečný nákup #51");
            ComicAt(core51Buy,WorkshopComicStock.Form.Ledger);
            core51Action=TextAt(core51Buy,12,1,331,50,21,"",bold,WorkshopComicStock.Ink,TextAnchor.MiddleCenter);
            core51Page.gameObject.SetActive(false);
        }
        void HideCore51(){if(core51Page)core51Page.gameObject.SetActive(false);}
        void RefreshCore51()
        {
            if(core51Desk?.Seen!=true)
            {
                if(core51Tab)core51Tab.gameObject.SetActive(false);
                HideCore51();return;
            }
            if(!core51Tab)BuildCore51();
            core51Tab.gameObject.SetActive(true);
            SetSized(core51Title,"KONCOVÉ ŽDÍMÁNÍ",59,42);
            bool owned=core51Desk.Owned;
            string note=core51Desk.Won?"Hotovo. Další pády už neopakují výhru ani odměnu.":owned?
                "Zakoupeno a nasazeno. Při dalším skutečném zásahu jádra spustí finále. Znovu můžeš použít stejnou dráhu.":
                "První dotyk s jádrem zpřístupnil nákup. Po potvrzení se díl nasadí pro příští pád."+
                (core51Desk.CanBuyCore?"":"\nChybí "+ReceiptTypography.Credits(core51Desk.Quote-core51Desk.Profile.Balance)+".");
            if(core51PublicDesk&&!owned)note+="\nCena platí jen pro tenhle playtest.";
            SetSized(core51Body,note,25,20);
            core51Buy.gameObject.SetActive(core51Desk.CanBuyCore);
            SetSized(core51Action,core51Desk.CanBuyCore?"Koupit za "+ReceiptTypography.Credits(core51Desk.Quote)+"  [Enter]":"",21,17);
        }
        bool Core51Input(EconomyFlow money,WorkshopCommand command,Vector2 mouse,bool press)
        {
            if(core51Desk?.Seen!=true||!core51Tab)return false;
            if(core51Page.gameObject.activeSelf)
            {
                if(command==WorkshopCommand.Toggle){HideCore51();return false;} // P still closes the whole Workshop
                if(command is WorkshopCommand.Secret or WorkshopCommand.Back||press&&Pixels(core51Back).Contains(mouse))
                {HideCore51();return true;}
                if(core51Desk.CanBuyCore&&(command==WorkshopCommand.Confirm||press&&Pixels(core51Buy).Contains(mouse)))
                {core51Desk.BuyCore();Refresh(money);}
                return true; // no keys/click leak through to chart, training or actual release
            }
            if(command==WorkshopCommand.Secret||press&&Pixels(core51Tab).Contains(mouse))
            {core51Page.gameObject.SetActive(true);RefreshCore51();return true;}
            return false;
        }
    }

    internal sealed partial class EconomyView
    {
        RectTransform core51Note;
        Text core51Message,core51Prompt;
        void HideCore51Note(){if(core51Note)ReceiptUi.Visible(core51Note,false);}
        internal void ClearCore51Note()=>HideCore51Note();
        internal void NotifyCore51(Core51Outcome outcome)
        {
            if(outcome is not (Core51Outcome.Reveal or Core51Outcome.Remind or Core51Outcome.AlreadyWon))return;
            if(!core51Note)
            {
                // Above the wallet rail, below the top graphics toggles.
                core51Note=ReceiptUi.Box(root,ReceiptUi.TopRight,Right,-66,Width,49,"Jádro · návrat do Dílny");
                ReceiptUi.Paint(core51Note,Brass);
                core51Message=ReceiptUi.Text(core51Note,11,0,325,27,ReceiptTypography.Bold(),19,"",Ink);
                core51Prompt=ReceiptUi.Text(core51Note,11,26,325,20,ReceiptTypography.Regular(),15,"",Ink);
            }
            ReceiptUi.Set(core51Message,outcome==Core51Outcome.Reveal?"JÁDRO NA DOSAH!":
                outcome==Core51Outcome.AlreadyWon?"VÝHRA UŽ ULOŽENA":"JÁDRO DRŽÍ");
            ReceiptUi.Set(core51Prompt,outcome==Core51Outcome.AlreadyWon?"Další pád je volný.":"Koncové ždímání v Dílně  [P]");
            ReceiptUi.Visible(core51Note,true);
        }
        bool OverCore51Note(Vector2 mouse)=>core51Note&&Over(core51Note,mouse);
    }
}

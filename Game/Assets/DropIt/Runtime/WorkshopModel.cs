using System;

namespace DropIt
{
    internal enum WorkshopNode { Washer, Insight, Nudge, Transfer, Bounce }
    internal enum WorkshopCommand { None, Toggle, Back, Next, Previous, Left, Right, Up, Down, Confirm, Secret, TryService, OpenServicePurchase, ShowScanner, ShowRam, ShowRotor, ShowAnchor, ShowExcursion, ShowPad, ShowTimed, TryTool }
    internal enum WorkshopStatus { Base, Planned, FirstDrop, NotEnough, Ready, Owned, Unavailable }
    internal enum WorkshopIntent { None, Close, Buy, Practice, PracticeService, BuyService, BuyScanner, BuyRam, FitScanner, FitRam, BuyRotor, FitRotor, BuyAnchor, FitAnchor, BuyExcursion, FitExcursion, BuyPad, FitPad, BuyTimed, FitTimed }

    // Only the existing insight upgrade participates in the economy. Proposed
    // nodes are deliberately not prices, capabilities, or a saved tech tree.
    internal static class WorkshopModel
    {
        public const int NodeCount=5;
        public static string Name(WorkshopNode id)=>id switch
        {
            WorkshopNode.Washer=>"Pračka",
            WorkshopNode.Insight=>"Průsvit",
            WorkshopNode.Nudge=>"Boční impuls",
            WorkshopNode.Transfer=>"Přeskok věže",
            WorkshopNode.Bounce=>"Cílený odraz",
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        public static string Code(WorkshopNode id)=>id switch
        {
            WorkshopNode.Washer=>"00 / ZÁKLAD",
            WorkshopNode.Insight=>"A1 / MÍŘENÍ",
            WorkshopNode.Nudge=>"B1 / MANÉVRY",
            WorkshopNode.Transfer=>"B2 / MANÉVRY",
            WorkshopNode.Bounce=>"C1 / RÁZ",
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        public static string Description(WorkshopNode id)=>id switch
        {
            WorkshopNode.Washer=>"Odtud vedou tři větve úprav. Vyber uzel ve schématu a prohlédni si, co umí.",
            WorkshopNode.Insight=>"Při míření ukáže, jestli pračka míří do spár výztuh. Směr ani sílu pádu nemění.",
            WorkshopNode.Nudge=>"Návrh: krátký boční impuls by dovolil upravit dráhu během pádu.",
            WorkshopNode.Transfer=>"Návrh: přeskočit z jedné věže do sousední a padat dál jinou cestou.",
            WorkshopNode.Bounce=>"Návrh: při odrazu by šlo krátce zpomalit čas a zvolit další směr.",
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        public static WorkshopStatus Status(WorkshopNode id,EconomyProfile profile,bool available)
        {
            if(id==WorkshopNode.Washer)return WorkshopStatus.Base;
            if(id!=WorkshopNode.Insight)return WorkshopStatus.Planned;
            if(profile.Insight)return WorkshopStatus.Owned;
            if(!available)return WorkshopStatus.Unavailable;
            if(profile.Receipt.Attempt==0)return WorkshopStatus.FirstDrop;
            return profile.Balance>=RunEconomy.InsightCost?WorkshopStatus.Ready:WorkshopStatus.NotEnough;
        }
        public static WorkshopIntent Confirm(WorkshopNode id,EconomyProfile profile,bool available)=>
            Status(id,profile,available)==WorkshopStatus.Ready?WorkshopIntent.Buy:WorkshopIntent.None;

        public static WorkshopNode Move(WorkshopNode id,WorkshopCommand command)
        {
            if(command==WorkshopCommand.Next)return (WorkshopNode)(((int)id+1)%NodeCount);
            if(command==WorkshopCommand.Previous)return (WorkshopNode)(((int)id+NodeCount-1)%NodeCount);
            // Explicit directional links follow the diagram, not an arbitrary
            // spatial focus heuristic. Tab reaches every state incl. planned.
            return (id,command) switch
            {
                (WorkshopNode.Washer,WorkshopCommand.Left)=>WorkshopNode.Insight,
                (WorkshopNode.Washer,WorkshopCommand.Right or WorkshopCommand.Up)=>WorkshopNode.Nudge,
                (WorkshopNode.Washer,WorkshopCommand.Down)=>WorkshopNode.Bounce,
                (WorkshopNode.Insight,WorkshopCommand.Right or WorkshopCommand.Up)=>WorkshopNode.Washer,
                (WorkshopNode.Insight,WorkshopCommand.Down)=>WorkshopNode.Bounce,
                (WorkshopNode.Nudge,WorkshopCommand.Left)=>WorkshopNode.Washer,
                (WorkshopNode.Nudge,WorkshopCommand.Down)=>WorkshopNode.Transfer,
                (WorkshopNode.Transfer,WorkshopCommand.Left)=>WorkshopNode.Washer,
                (WorkshopNode.Transfer,WorkshopCommand.Up)=>WorkshopNode.Nudge,
                (WorkshopNode.Transfer,WorkshopCommand.Down)=>WorkshopNode.Bounce,
                (WorkshopNode.Bounce,WorkshopCommand.Up)=>WorkshopNode.Washer,
                (WorkshopNode.Bounce,WorkshopCommand.Left)=>WorkshopNode.Insight,
                (WorkshopNode.Bounce,WorkshopCommand.Right)=>WorkshopNode.Transfer,
                _=>id
            };
        }
    }
}

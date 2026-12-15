using System;

namespace DropIt
{
    internal readonly struct WorkshopPart
    {
        public readonly string Id, Name, Description;
        public readonly int Diagram;
        public WorkshopPart(string id,string name,string description,int diagram)
        {Id=id;Name=name;Description=description;Diagram=diagram;}
    }

    // Only the small public bench slice is here. IDs match the design catalogue;
    // no persistence, future locations, pricing or support gating is inferred.
    internal static class WorkshopBranches
    {
        public const int Slots=3;
        static readonly WorkshopPart[] Read={
            new("read.prusvit","Průsvit","Při míření ukáže spáry prvních dvou výztuh. Směr ani sílu pádu nemění.",0),
            new("read.support","Rentgen výztuh","Návrh: při míření obkreslí nejbližší výztuhu a její nosníky.",1),
            new("read.fixture","Stíny nábytku","Návrh: v řezu označí nábytek, který pračka může skutečně trefit.",2)
        };
        static readonly WorkshopPart[] Steer={
            new("steer.impulse","Boční impuls","Návrh: během pádu jednou krátce upraví směr bez přidání svislé síly.",3)
        };
        static readonly WorkshopPart[] Transfer={
            new("cross.facade","Přeskok věže","Návrh: ze skutečné hrany přepne pád do sousední věže.",4)
        };
        static readonly WorkshopPart[] Bounce={
            new("cross.pad","Cílený odraz","Návrh: po nárazu do desky umožní zvolit jeden z dostupných směrů odrazu.",5)
        };
        public static string Heading(WorkshopNode branch)=>branch switch
        {
            WorkshopNode.Insight=>"ČTENÍ TRASY",
            WorkshopNode.Nudge=>"MANÉVRY",
            WorkshopNode.Transfer=>"PŘESKOK VĚŽE",
            WorkshopNode.Bounce=>"ODRAZ",
            _=>throw new ArgumentOutOfRangeException(nameof(branch))
        };
        public static string Series(WorkshopNode branch)=>branch switch
        {
            WorkshopNode.Insight=>"A / MÍŘENÍ",
            WorkshopNode.Nudge=>"B1 / MANÉVRY",
            WorkshopNode.Transfer=>"B2 / PŘESKOK",
            WorkshopNode.Bounce=>"C / RÁZ",
            _=>throw new ArgumentOutOfRangeException(nameof(branch))
        };
        public static ReadOnlySpan<WorkshopPart> Parts(WorkshopNode branch)=>branch switch
        {
            WorkshopNode.Insight=>Read,
            WorkshopNode.Nudge=>Steer,
            WorkshopNode.Transfer=>Transfer,
            WorkshopNode.Bounce=>Bounce,
            _=>Array.Empty<WorkshopPart>()
        };
    }

    // A view stack, not a save/economy model. Target hit-tests are upstream;
    // merely inspecting a leaf never buys it, even when Enter arrived together.
    internal sealed class WorkshopNavigation
    {
        public WorkshopNode Branch {get; private set;}
        public int PartIndex {get; private set;}=-1;
        public bool InDetail=>PartIndex>=0;
        public WorkshopPart ActivePart=>InDetail?WorkshopBranches.Parts(Branch)[PartIndex]:default;
        public void Reset(){Branch=WorkshopNode.Washer;PartIndex=-1;}
        public WorkshopStatus Status(in EconomyProfile profile,bool available)
        {
            if(!InDetail)return WorkshopModel.Status(Branch,profile,available);
            return IsLive?WorkshopModel.Status(WorkshopNode.Insight,profile,available):WorkshopStatus.Planned;
        }
        bool IsLive=>InDetail&&Branch==WorkshopNode.Insight&&ActivePart.Id=="read.prusvit";

        public bool CanBuy(in EconomyProfile profile,bool available,bool ledgerAllows)=>
            IsLive&&ledgerAllows&&WorkshopModel.Status(WorkshopNode.Insight,profile,available)==WorkshopStatus.Ready;

        public WorkshopIntent Handle(WorkshopCommand cmd,WorkshopNode? openBranch,int focusPart,bool clickBuy,
            in EconomyProfile profile,bool available,bool ledgerAllows)
        {
            if(cmd==WorkshopCommand.Toggle)return WorkshopIntent.Close;
            if(cmd==WorkshopCommand.Back)
            {
                if(!InDetail)return WorkshopIntent.Close;
                PartIndex=-1;
                return WorkshopIntent.None;
            }
            if(!InDetail)
            {
                if(openBranch.HasValue)
                {
                    if((uint)openBranch.Value>=WorkshopModel.NodeCount)return WorkshopIntent.None;
                    Branch=openBranch.Value;
                    if(WorkshopBranches.Parts(Branch).Length!=0)PartIndex=0;
                }
                else if(cmd==WorkshopCommand.Confirm)
                {
                    if(WorkshopBranches.Parts(Branch).Length!=0)PartIndex=0;
                }
                else Branch=WorkshopModel.Move(Branch,cmd);
                return WorkshopIntent.None;
            }

            var parts=WorkshopBranches.Parts(Branch);
            if(focusPart>=0)
            {
                if(focusPart<parts.Length)PartIndex=focusPart;
                return WorkshopIntent.None;
            }
            if(clickBuy||cmd==WorkshopCommand.Confirm)
                return CanBuy(profile,available,ledgerAllows)
                    ?WorkshopModel.Confirm(WorkshopNode.Insight,profile,available):WorkshopIntent.None;
            int step=cmd switch
            {
                WorkshopCommand.Left or WorkshopCommand.Up or WorkshopCommand.Previous=>-1,
                WorkshopCommand.Right or WorkshopCommand.Down or WorkshopCommand.Next=>1,
                _=>0
            };
            PartIndex=(PartIndex+parts.Length+step)%parts.Length;
            return WorkshopIntent.None;
        }
    }
}

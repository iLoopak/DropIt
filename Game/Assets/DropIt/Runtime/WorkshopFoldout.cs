using UnityEngine;
using UnityEngine.UI;

namespace DropIt
{
    internal sealed partial class WorkshopView
    {
        sealed class Leaf
        {
            public RectTransform Target;
            public Text Number,Name,Status;
            public WorkshopInk Halo,Focus,Route;
            public WorkshopPartInk Symbol;
        }
        readonly Leaf[] leaves=new Leaf[WorkshopBranches.Slots];
        Text foldTitle,foldSeries,foldCaption;
        WorkshopPartInk largeSymbol;

        public Vector2 PartCentre(int index)=>Pixels(leaves[index].Target).center;

        void BuildFoldout(Texture2D support,Texture2D hero)
        {
            if(support)
                TextureAt(Panel(foldout,0,0,W,H,"Druhý tisk · detail"),support);
            else
            {
                Ink(Panel(foldout,35,165,716,419,"Kreslicí podklad"),Linen);
                Ink(Panel(foldout,28,625,1144,117,"Servisní pásek"),Linen);
            }

            // Routes are authored by the visible leaf count, not a papery list
            // of fake empty sockets. All slots are from the tiny live bench set.
            for(int i=0;i<leaves.Length;i++)
                leaves[i]=new Leaf{Route=MarkAt(foldout,0,0,W,H,"Stopa k dílu",WorkshopInk.Mark.Route,Note)};
            if(hero)
                TextureAt(Panel(foldout,56,131,493,493,"Stroj / podklad výkresu"),hero);
            else
                Panel(foldout,98,217,350,312,"Stroj / záloha").gameObject.AddComponent<WorkshopWasher>().raycastTarget=false;

            // Blueprint figure rendered as original line geometry, not an
            // interactive fake hotspot. The active leaf supplies the drawing.
            var reticle=MarkAt(foldout,471,221,204,204,"Montážní kóta",WorkshopInk.Mark.Halo,new Color32(143,80,40,154));
            largeSymbol=Panel(foldout,492,242,162,162,"Nákres vybraného dílu").gameObject.AddComponent<WorkshopPartInk>();
            largeSymbol.raycastTarget=false;largeSymbol.color=Navy;
            // Small drawn segments continue the service drafting language.
            reticle.SetMark(WorkshopInk.Mark.Halo);
            Ink(Panel(foldout,467,433,210,1.8f,"Popisná linka"),Rust);
            Ink(Panel(foldout,467,434,2,17,"Zářezy kóty"),Rust);
            Ink(Panel(foldout,675,434,2,17,"Zářezy kóty"),Rust);
            foldCaption=TextAt(foldout,462,449,226,32,21,"",mono,Navy,TextAnchor.MiddleCenter);
            TextAt(foldout,53,508,364,42,19,"MONTÁŽNÍ NÁKRES",bold,Rust);
            foldSeries=TextAt(foldout,38,19,577,35,20,"",mono,Cream);
            foldTitle=TextAt(foldout,35,42,729,89,65,"",bold,Cream);

            for(int i=0;i<leaves.Length;i++)
            {
                var leaf=leaves[i];
                var dock=Panel(foldout,798,0,374,103,"Díl");
                leaf.Target=dock;
                leaf.Halo=MarkAt(dock,5,8,90,90,"Pečeť dílu",WorkshopInk.Mark.Halo,Note);
                leaf.Focus=MarkAt(dock,0,3,100,100,"Vybraný díl",WorkshopInk.Mark.Focus,Amber);
                leaf.Symbol=Panel(dock,22,25,56,56,"Značka dílu").gameObject.AddComponent<WorkshopPartInk>();
                leaf.Symbol.raycastTarget=false;leaf.Symbol.color=Cream;
                leaf.Number=TextAt(dock,113,0,255,28,19,"",mono,Note);
                leaf.Name=TextAt(dock,111,25,258,45,29,"",bold,Cream);
                leaf.Status=TextAt(dock,113,70,252,31,20,"",mono,Note);
            }
        }
        void DrawFoldout(in EconomyProfile profile,bool available,int hover)
        {
            var parts=WorkshopBranches.Parts(Selected);
            var part=navigation.ActivePart;
            foldTitle.text=WorkshopBranches.Heading(Selected);
            foldSeries.text="DÍLNA / "+WorkshopBranches.Series(Selected);
            foldCaption.text=$"DÍL 0{navigation.PartIndex+1}";
            largeSymbol.SetPlate(part.Diagram);
            for(int i=0;i<leaves.Length;i++)
            {
                var leaf=leaves[i];
                bool shown=i<parts.Length;
                leaf.Target.gameObject.SetActive(shown);
                if(!shown){Show(leaf.Route,false);continue;}
                float y=324+(i-(parts.Length-1)*.5f)*126;
                leaf.Target.anchoredPosition=new Vector2(798,-y);
                bool selected=i==navigation.PartIndex;
                bool real=parts[i].Id=="read.prusvit";
                var state=real?WorkshopModel.Status(WorkshopNode.Insight,profile,available):WorkshopStatus.Planned;
                bool owned=state==WorkshopStatus.Owned, availableNow=state==WorkshopStatus.Ready;
                bool hoverOnly=!selected&&hover==i;
                var curveEnd=y+52;
                // DrawFoldout refreshes on state/pointer changes, never during a fall.
                leaf.Route.SetMark(WorkshopInk.Mark.Route,new Vector2[]{
                    new(716,376),new(756,376),new(778,curveEnd),new(811,curveEnd)
                });
                leaf.Route.SetDash(!owned);
                leaf.Route.color=owned?Mint:selected?Amber:new Color32(175,186,238,172);
                Show(leaf.Route,true);
                Show(leaf.Focus,selected);
                leaf.Halo.color=owned?Mint:hoverOnly?Cream:Note;
                leaf.Symbol.color=owned?Mint:selected||hoverOnly?Cream:Note;
                leaf.Symbol.SetPlate(parts[i].Diagram);
                leaf.Number.text=$"DÍL 0{i+1}";
                leaf.Name.color=selected||hoverOnly?Cream:Note;
                leaf.Name.text=parts[i].Name;
                leaf.Status.text=MiniState(state);
                leaf.Status.color=owned?Mint:availableNow?Amber:Note;
            }
        }
    }
}

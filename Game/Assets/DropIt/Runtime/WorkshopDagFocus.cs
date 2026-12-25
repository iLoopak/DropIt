using System;
using System.Collections.Generic;

namespace DropIt
{
    // Projection of the authored graph, not another skill model. Exactly one
    // visible home per actual ID; no reserved/locked dummy beyond the fifty.
    internal readonly struct WorkshopDagNode
    {
        internal readonly string Id;
        internal readonly int Lane,Column;
        internal WorkshopDagNode(string id,int lane,int col){Id=id;Lane=lane;Column=col;}
        internal float X=>252+96*Column;
        internal float Y=>195+89*Lane+(Column%3-1)*3;
    }
    internal readonly struct WorkshopDagLink
    {
        internal readonly int From,To;
        internal readonly bool Alternative;
        internal WorkshopDagLink(int from,int to,bool alternative){From=from;To=to;Alternative=alternative;}
    }
    internal static class WorkshopDagChart
    {
        internal const int Cols=10, Count=WorkshopSkillCatalog.SkillCount, Width=1200, Height=800;
        internal const float Hit=84;
        static readonly WorkshopDagNode[] points;
        static readonly WorkshopDagLink[] links;
        static WorkshopDagChart()
        {
            points=new WorkshopDagNode[Count];
            var lookup=new Dictionary<string,int>(Count,StringComparer.Ordinal);
            for(int i=0;i<WorkshopSkillCatalog.BranchCount;i++)
            {
                var b=WorkshopSkillCatalog.Branch(i);
                int c=0;
                void Add(string id)
                {
                    int n=i*Cols+c;
                    if(c>=Cols||!lookup.TryAdd(id,n))throw new InvalidOperationException("Dílna: neověřená pozice uzlu.");
                    points[n]=new WorkshopDagNode(id,i,c++);
                }
                Add(b.Entry);
                foreach(var sub in b.Groups)foreach(string id in sub.Skills)Add(id);
                if(c!=Cols)throw new InvalidOperationException("Dílna: nepravidelná skutečná větev.");
            }
            var edges=new List<WorkshopDagLink>();
            for(int i=0;i<Count;i++)
            {
                var skill=WorkshopSkillCatalog.Skill(points[i].Id);
                foreach(string s in skill.All)edges.Add(new WorkshopDagLink(lookup[s],i,false));
                foreach(string s in skill.Any)edges.Add(new WorkshopDagLink(lookup[s],i,true));
            }
            links=edges.ToArray();
        }
        internal static WorkshopDagNode Node(int i)=>points[i];
        internal static ReadOnlySpan<WorkshopDagLink> Edges=>links;
    }

    // A print mark, never a permission. Even a funded wallet or completed
    // milestone must not advertise an action that the live context refuses.
    internal enum WorkshopMark { Plan, Preview, Locked, Buy, Trial, Fitted }
    internal static class WorkshopSheet
    {
        internal static WorkshopMark Mark(string id,in WorkshopTreeContext view)
        {
            switch(view.For(id))
            {
                case WorkshopIntent.Buy:return WorkshopMark.Buy;
                case WorkshopIntent.Practice:return WorkshopMark.Trial;
            }
            if(id!="read.prusvit")return WorkshopMark.Plan;
            if(!view.WalletAvailable)return WorkshopMark.Preview;
            return WorkshopModel.Status(WorkshopNode.Insight,view.Profile,true) switch
            {
                WorkshopStatus.Owned=>WorkshopMark.Fitted,
                WorkshopStatus.FirstDrop or WorkshopStatus.NotEnough=>WorkshopMark.Locked,
                _=>WorkshopMark.Preview
            };
        }

        internal static string Status(in WorkshopSkill part,WorkshopMark mark,in WorkshopTreeContext view)=>mark switch
        {
            WorkshopMark.Buy=>$"KE KOUPI · {RunEconomy.InsightCost} Cr",
            WorkshopMark.Fitted=>"NAMONTOVÁNO",
            WorkshopMark.Preview=>"JEN NÁHLED",
            WorkshopMark.Locked=>view.Profile.Receipt.Attempt==0?"PO PRVNÍM PÁDU":
                $"CHYBÍ {RunEconomy.InsightCost-view.Profile.Balance} Cr",
            WorkshopMark.Trial=>part.Id=="strike.coupler"?"RÁZ ZDARMA · 3 PATRA":"ZDARMA · 3 PATRA",
            _=>"NÁVRH · "+Zone(part.Zone)
        };

        // These are design destinations, never promises of unlocks.
        static string Zone(string zone)=>zone switch
        {
            "bench"=>"DÍLNA","upper"=>"HORNÍ PATRA","block"=>"BLOK VĚŽÍ","ground"=>"PŘÍZEMÍ",
            "basement"=>"PODZEMÍ","mantle"=>"PODLOŽÍ","core"=>"PŘEDJÁDŘÍ",_=>"VÝKRES"
        };

        internal static string Preview(in WorkshopSkill part,WorkshopMark mark)=>mark!=WorkshopMark.Trial?
            part.Preview:part.Id switch
            {
                "steer.impulse"=>"Proleť kroužkem. Na TEĎ zamiř šipkou ke spáře.",
                "strike.coupler"=>"Seber závaží. Před výztuhou stiskni E.",
                _=>part.Preview
            };

        internal static string Path(in WorkshopSkill part)
        {
            string Names(ReadOnlySpan<string> ids,string join)
            {
                string text="";
                foreach(string id in ids)text+=(text==""?"":join)+WorkshopSkillCatalog.Skill(id).Title;
                return text;
            }
            string all=Names(part.All," + "),any=Names(part.Any," nebo ");
            if(any!="")return all==""?any:all+" + ("+any+")";
            return all==""?"Začátek větve":"Navazuje na: "+all;
        }
    }

    // Two input modalities, one focus and optional pinned inspector. Hover
    // cannot unlock or buy; changing keyboard selection clears an older pin.
    internal sealed class WorkshopDagFocus
    {
        internal int Focus {get; private set;}
        internal bool Inspect(string id)
        {
            for(int i=0;i<WorkshopDagChart.Count;i++)if(WorkshopDagChart.Node(i).Id==id){Focus=i;Pinned=true;return true;}
            return false;
        }
        internal bool Pinned {get; private set;}
        internal string ItemId=>WorkshopDagChart.Node(Focus).Id;
        internal string BranchId=>WorkshopSkillCatalog.Branch(WorkshopDagChart.Node(Focus).Lane).Id;
        internal void Reset(){Focus=0;Pinned=false;}
        internal int Display(int pointer,bool pointerModality)=>!Pinned&&pointerModality&&Valid(pointer)?pointer:Focus;
        static bool Valid(int index)=>index>=0&&index<WorkshopDagChart.Count;
        internal WorkshopIntent Input(WorkshopCommand cmd,int pointer,bool back,bool invoke,in WorkshopTreeContext context,
            int preview=-1)
        {
            if(cmd==WorkshopCommand.Toggle)return WorkshopIntent.Close;
            if(back||cmd==WorkshopCommand.Back)
            {
                if(!Pinned)return WorkshopIntent.Close;
                Pinned=false;return WorkshopIntent.None;
            }
            if(Valid(pointer))
            {
                Focus=pointer;Pinned=true;return WorkshopIntent.None;
            }
            if(invoke)return Pinned?context.For(ItemId):WorkshopIntent.None;
            if(cmd==WorkshopCommand.Confirm)
            {
                if(Pinned)return context.For(ItemId);
                // Enter pins what the player saw, including a mouse preview.
                // Arrow navigation still starts from the last keyboard focus.
                if(Valid(preview))Focus=preview;
                Pinned=true;return WorkshopIntent.None;
            }
            var n=WorkshopDagChart.Node(Focus);
            int to=cmd switch
            {
                WorkshopCommand.Left=>n.Lane*WorkshopDagChart.Cols+Math.Max(0,n.Column-1),
                WorkshopCommand.Right=>n.Lane*WorkshopDagChart.Cols+Math.Min(WorkshopDagChart.Cols-1,n.Column+1),
                WorkshopCommand.Up=>Math.Max(0,n.Lane-1)*WorkshopDagChart.Cols+n.Column,
                WorkshopCommand.Down=>Math.Min(WorkshopSkillCatalog.BranchCount-1,n.Lane+1)*WorkshopDagChart.Cols+n.Column,
                WorkshopCommand.Next=>(Focus+1)%WorkshopDagChart.Count,
                WorkshopCommand.Previous=>(Focus+WorkshopDagChart.Count-1)%WorkshopDagChart.Count,
                _=>Focus
            };
            if(to!=Focus){Focus=to;Pinned=false;}
            return WorkshopIntent.None;
        }
    }
}

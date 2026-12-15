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

    // Two input modalities, one focus and optional pinned inspector. Hover
    // cannot unlock or buy; changing keyboard selection clears an older pin.
    internal sealed class WorkshopDagFocus
    {
        internal int Focus {get; private set;}
        internal bool Pinned {get; private set;}
        internal string ItemId=>WorkshopDagChart.Node(Focus).Id;
        internal string BranchId=>WorkshopSkillCatalog.Branch(WorkshopDagChart.Node(Focus).Lane).Id;
        internal void Reset(){Focus=0;Pinned=false;}
        internal int Display(int pointer,bool pointerModality)=>!Pinned&&pointerModality&&Valid(pointer)?pointer:Focus;
        static bool Valid(int index)=>index>=0&&index<WorkshopDagChart.Count;
        internal WorkshopIntent Input(WorkshopCommand cmd,int pointer,bool back,bool invoke,in WorkshopTreeContext context)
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

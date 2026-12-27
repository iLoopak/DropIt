using System;
using System.Collections.Generic;

namespace DropIt
{
    // These are optional information milestones, never locks on reaching the core.
    [Flags] internal enum WorkshopReached
    {
        None=0, CompletedIntro=1, FirstBraced=2, RealTransfer=4, Ground=8,
        Basement=16, Mantle=32, PreCore=64, Core=128
    }

    internal readonly struct WorkshopSkill
    {
        internal readonly string Id, Title, Zone, Preview;
        readonly string[] allOf,anyOf;
        internal WorkshopSkill(string id,string title,string zone,string preview,string[] all,string[] any)
        {Id=id;Title=title;Zone=zone;Preview=preview;allOf=all;anyOf=any;}
        internal ReadOnlySpan<string> All=>allOf;
        internal ReadOnlySpan<string> Any=>anyOf;
    }
    internal readonly struct WorkshopSkillGroup
    {
        internal readonly string Id, Label;
        readonly string[] ids;
        internal ReadOnlySpan<string> Skills=>ids;
        internal WorkshopSkillGroup(string id,string label,string[] skills){Id=id;Label=label;ids=skills;}
    }
    internal readonly struct WorkshopSkillBranch
    {
        internal readonly string Id, Label, Hint, Entry;
        readonly WorkshopSkillGroup[] groups;
        internal ReadOnlySpan<WorkshopSkillGroup> Groups=>groups;
        internal WorkshopSkillBranch(string id,string label,string hint,string entry,WorkshopSkillGroup[] groups)
        {Id=id;Label=label;Hint=hint;Entry=entry;this.groups=groups;}
    }
    internal static partial class WorkshopSkillCatalog
    {
        internal const int BranchCount=5, GroupCount=3, SkillCount=50, NodesPerGroup=3;
        static readonly Dictionary<string,int> index;
        static WorkshopSkillCatalog(){index=Index();}
        static Dictionary<string,int> Index()
        {
            var d=new Dictionary<string,int>(SkillCount,StringComparer.Ordinal);
            for(int i=0;i<nodes.Length;i++)d.Add(nodes[i].Id,i);
            if(d.Count!=SkillCount||branches.Length!=BranchCount)
                throw new InvalidOperationException("Workshop projection lost a named route.");
            return d;
        }
        internal static WorkshopSkillBranch Branch(int i)=>branches[i];
        internal static WorkshopSkill Skill(string id)=>index.TryGetValue(id,out int i)?nodes[i]:default;
        internal static ReadOnlySpan<WorkshopSkill> All=>nodes;
        internal static WorkshopReached Milestone(string zone)=>zone switch
        {
            "bench"=>WorkshopReached.CompletedIntro,
            "upper"=>WorkshopReached.FirstBraced,
            "block"=>WorkshopReached.RealTransfer,
            "ground"=>WorkshopReached.Ground,
            "basement"=>WorkshopReached.Basement,
            "mantle"=>WorkshopReached.Mantle,
            "core"=>WorkshopReached.PreCore,
            _=>WorkshopReached.None
        };
        internal static string PhaseNeed(string zone)=>zone switch
        {
            "bench"=>"První správně dokončený pád.",
            "upper"=>"První skutečně proražená výztuha.",
            "block"=>"První opravdový přechod do jiné části bloku.",
            "ground"=>"Skutečný průlet do přízemí.",
            "basement"=>"První vstup do autorského podzemí.",
            "mantle"=>"První vstup do vrstev podloží.",
            "core"=>"Skutečný vstup do předjádří.",
            _=>"Neurčená část cesty."
        };
        internal static string Requires(WorkshopSkill node)
        {
            string all=Names(node.All),any=Names(node.Any);
            if(any.Length==0)return all.Length==0?"":"Počítá s: "+all+".";
            return (all.Length==0?"": "Počítá s: "+all+". ")+"Stačí jedna z větví: "+any+".";
        }
        static string Names(ReadOnlySpan<string> ids)
        {
            string s="";
            foreach(var id in ids)s+=(s.Length>0?", ":"")+Skill(id).Title;
            return s;
        }
    }
}

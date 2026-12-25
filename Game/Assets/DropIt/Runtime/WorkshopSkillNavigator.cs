using System;

namespace DropIt
{
    internal enum WorkshopTreePage { Overview, Branch, Group }
    internal enum WorkshopTreeHit { None, Back, Branch, Tab, Part, Invoke }

    internal readonly struct WorkshopTreeContext
    {
        internal readonly EconomyProfile Profile;
        internal readonly bool WalletAvailable, CanBuy, CanTry, CanTryRaz;
        internal readonly WorkshopReached Reached;
        readonly Func<string,WorkshopIntent> bench;
        internal WorkshopTreeContext(in EconomyProfile profile,bool wallet,bool buy,bool trial,WorkshopReached reached,
            bool campaignPractice=false,bool razTrial=false,Func<string,WorkshopIntent> bench=null)
        {
            Profile=profile;WalletAvailable=wallet;CanBuy=wallet&&buy;Reached=reached;this.bench=bench;
            bool valid=campaignPractice&&wallet&&profile.Warmup&&profile.Receipt.Attempt>0;
            CanTry=valid&&trial;CanTryRaz=valid&&razTrial;
        }
        internal WorkshopIntent For(string node)
        {
            if(bench!=null){var intent=bench(node);if(intent!=WorkshopIntent.None)return intent;}
            if(node=="read.prusvit"&&CanBuy&&WorkshopModel.Status(WorkshopNode.Insight,Profile,WalletAvailable)==WorkshopStatus.Ready)
                return WorkshopIntent.Buy;
            if((node=="steer.impulse"&&CanTry)||(node=="strike.coupler"&&CanTryRaz))return WorkshopIntent.Practice;
            return WorkshopIntent.None;
        }
        internal bool Has(WorkshopReached flag)=>flag!=WorkshopReached.None&&(Reached&flag)==flag;
    }

    // State belongs to the modal, never to the ledger. Selecting a branch/tab/leaf
    // consumes the edge; it cannot buy or start anything on that input frame.
    internal sealed class WorkshopSkillNavigator
    {
        internal WorkshopTreePage Page {get; private set;}
        internal int BranchIndex {get; private set;}
        internal int TabIndex {get; private set;}
        internal int SkillIndex {get; private set;}
        internal WorkshopSkillBranch Branch=>WorkshopSkillCatalog.Branch(BranchIndex);
        internal string ItemId=>Page switch
        {
            WorkshopTreePage.Branch when TabIndex==0=>Branch.Entry,
            WorkshopTreePage.Group=>Branch.Groups[TabIndex-1].Skills[SkillIndex],
            _=>null
        };
        internal WorkshopSkill Skill=>ItemId==null?default:WorkshopSkillCatalog.Skill(ItemId);
        internal void Reset(){Page=WorkshopTreePage.Overview;BranchIndex=TabIndex=SkillIndex=0;}
        void OpenBranch(int index)
        {BranchIndex=index;TabIndex=SkillIndex=0;Page=WorkshopTreePage.Branch;}
        void OpenTab(int tab)
        {
            TabIndex=tab;SkillIndex=0;
            Page=tab==0?WorkshopTreePage.Branch:WorkshopTreePage.Group;
        }
        static int Move(int index,int d,int n)=>(index+d+n)%n;
        internal WorkshopIntent Input(WorkshopCommand cmd,WorkshopTreeHit hit,int at,in WorkshopTreeContext context)
        {
            if(cmd==WorkshopCommand.Toggle)return WorkshopIntent.Close;
            if(cmd==WorkshopCommand.Back||hit==WorkshopTreeHit.Back)
            {
                if(Page==WorkshopTreePage.Overview)return WorkshopIntent.Close;
                if(Page==WorkshopTreePage.Group){Page=WorkshopTreePage.Branch;SkillIndex=0;}
                else Page=WorkshopTreePage.Overview;
                return WorkshopIntent.None;
            }
            if(hit==WorkshopTreeHit.Branch&&Page==WorkshopTreePage.Overview&&at>=0&&at<WorkshopSkillCatalog.BranchCount)
            {OpenBranch(at);return WorkshopIntent.None;}
            if(hit==WorkshopTreeHit.Tab&&Page!=WorkshopTreePage.Overview&&at>=0&&at<=WorkshopSkillCatalog.GroupCount)
            {OpenTab(at);return WorkshopIntent.None;}
            if(hit==WorkshopTreeHit.Part&&Page==WorkshopTreePage.Group&&at>=0&&at<WorkshopSkillCatalog.NodesPerGroup)
            {SkillIndex=at;return WorkshopIntent.None;}
            if(hit==WorkshopTreeHit.Invoke||cmd==WorkshopCommand.Confirm)
            {
                if(Page==WorkshopTreePage.Overview&&hit!=WorkshopTreeHit.Invoke){OpenBranch(BranchIndex);return WorkshopIntent.None;}
                if(Page==WorkshopTreePage.Branch&&TabIndex>0&&hit!=WorkshopTreeHit.Invoke){OpenTab(TabIndex);return WorkshopIntent.None;}
                return context.For(ItemId);
            }
            int step=cmd switch
            {
                WorkshopCommand.Left or WorkshopCommand.Up or WorkshopCommand.Previous=>-1,
                WorkshopCommand.Right or WorkshopCommand.Down or WorkshopCommand.Next=>1,
                _=>0
            };
            if(step==0)return WorkshopIntent.None;
            if(Page==WorkshopTreePage.Overview)BranchIndex=Move(BranchIndex,step,WorkshopSkillCatalog.BranchCount);
            else if(Page==WorkshopTreePage.Branch)TabIndex=Move(TabIndex,step,1+WorkshopSkillCatalog.GroupCount);
            else SkillIndex=Move(SkillIndex,step,WorkshopSkillCatalog.NodesPerGroup);
            return WorkshopIntent.None;
        }
    }
}

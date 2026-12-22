using System;

namespace DropIt
{
    // A session-local map earned by an actual unassisted descent. Never writes the
    // account, starts a fall, seeks the simulation, or chooses a direction for the player.
    internal sealed class CampaignSurvey : Fall.IEarlyClock
    {
        internal const int Lead=4,Minimum=12;
        internal const double Rate=4,MaxFrame=1d/15;
        TowerStack tower;
        bool[] sawFixture=Array.Empty<bool>();
        int farthest,stamp,cacheStamp=-1,cachedEnd,cachedStop,lastDepth;
        double cachedAim=double.NaN,lastAim;
        Fall activeBody;
        internal int Focus {get;private set;}=-1;
        internal int PreviousGate {get;private set;}=-1;
        internal int Through {get;private set;}
        internal bool Active=>activeBody!=null;

        // A service decision, charged run or special encounter preview must retain
        // its stock timing. Presentation-only Unity arguments do not select a course.
        internal static bool Ordinary(string[] args)
        {
            if(args==null||Array.IndexOf(args,"-campaignSlice")<0)return false;
            foreach(string a in args)
            {
                if(a=="-rewind"||a=="-replay"||a=="-layoutSeed"||a=="-devInfiniteMass")return false;
                if(a!=null&&a.StartsWith("-campaign",StringComparison.Ordinal)&&a!="-campaignSlice"&&
                    a!=CampaignWalletEntry.Flag&&a!=Core51PublicEntry.Flag&&a!=Core51PublicEntry.CopyFlag&&a!=CampaignDecor.Flag&&
                    a!="-campaignPlainHud")return false;
            }
            return true;
        }

        internal void Layout(TowerStack plan)
        {
            Cancel();
            tower=plan;farthest=lastDepth=0;Focus=PreviousGate=-1;
            cachedAim=double.NaN;cacheStamp=-1;stamp=0;
            if(plan!=null)sawFixture=new bool[plan.FloorCount];
            else sawFixture=Array.Empty<bool>();
        }
        bool Clean(Fall f)=>f!=null&&ReferenceEquals(f.Stack,tower)&&CampaignCredits.IsFull(f)&&
            !f.CampaignRazPreview&&!f.HasCampaignRaz&&!f.ExtendedSupport&&
            f.Board==Fall.BoardPlacement.Off&&!f.Bounced&&f.SideLoan==Fall.SideLoanPhase.Off&&f.AimX==f.X;

        internal bool Learn(Fall f)
        {
            Cancel();
            if(!Clean(f)||!CampaignCredits.Evidence(f,out _,out _))return false;
            for(int i=0;i<f.Count;i++)
            {
                var h=f.Events[i];if(h.IsFixture&&h.Open)sawFixture[h.Storey]=true;
            }
            lastDepth=f.OpenedCount;lastAim=f.AimX;farthest=Math.Max(farthest,lastDepth);
            var end=f.Events[f.Count-1];
            if(!end.IsFixture&&!end.IsCoreTarget&&end.Storey>Focus&&
                tower[end.Storey].Material==FloorMaterial.Braced)
            {
                Focus=end.Storey;PreviousGate=-1;
                for(int i=Focus-1;i>=2;i--)
                    if(tower[i].Material==FloorMaterial.Braced&&tower[i].WeakMask!=0&&f.IsOpen(i))
                    {PreviousGate=i;break;}
            }
            stamp++;return true;
        }

        void Read(double aim)
        {
            if(cacheStamp==stamp&&cachedAim==aim)return;
            cacheStamp=stamp;cachedAim=aim;cachedEnd=0;cachedStop=-1;
            if(tower==null||farthest==0||!double.IsFinite(aim)||Math.Abs(aim)>Fall.AimLimit)return;
            // Do not inspect an unseen room. Only energy along the surveyed part of
            // this particular candidate line matters, never the guaranteed winning lane.
            int familiar=cachedStop=tower.PredictThrough(aim,farthest);
            for(int i=0;i<familiar;i++)
                if(!sawFixture[i]&&tower[i].TouchesFixture(aim)){familiar=i;break;}
            // On a changed line the below-grade cave/fossil observers can produce
            // a new strike even when Fall sees the same slabs. Always hand back
            // before Ground, rather than fast-forward an unrecorded encounter.
            familiar=Math.Min(familiar,aim==lastAim?lastDepth:tower.Campaign.Ground);
            int safe=familiar-Lead;
            if(safe>=Minimum)cachedEnd=safe;
        }
        internal int Ready(Fall f)
        {
            if(!Clean(f))return 0;
            Read(f.AimX);return cachedEnd;
        }
        // The lens reports *only* whether this line can reach a known blockade.
        // No endpoint, lane centre, future depth or future force is exposed.
        internal bool BeforeFocus(Fall f)
        {
            if(Focus<0||!Clean(f))return false;
            Read(f.AimX);return cachedStop>=0&&cachedStop<Focus;
        }
        internal bool Begin(Fall f,bool requested)
        {
            Cancel();
            if(!requested||f?.State!=Fall.Phase.Falling||f.Time!=0||f.Count!=0||f.OpenedCount!=0)return false;
            Through=Ready(f);
            if(Through<Minimum)return false;
            activeBody=f;return true;
        }
        internal void Cancel(){activeBody=null;Through=0;}
        double Fall.IEarlyClock.RateAtFrameStart(Fall f,double wall)
        {
            if(!ReferenceEquals(f,activeBody)||!Clean(f)||!double.IsFinite(wall)||wall<=0||wall>MaxFrame)Cancel();
            return Active?Rate:1;
        }
        bool Fall.IEarlyClock.ContinueAfterStep(Fall f)
        {
            if(!ReferenceEquals(activeBody,f)||f.State!=Fall.Phase.Falling||f.OpenedCount>=Through)Cancel();
            return Active;
        }
        void Fall.IEarlyClock.InvalidElapsed()=>Cancel();
    }
}

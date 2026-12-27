namespace DropIt
{
    // One session-local helper, opt-in. The learned path never saves, pays,
    // advances Y, creates a contact or spends the spring. Each borrowed
    // direction still has to enter a real pickup and clear a physical gate.
    internal sealed class UpperRouteMemory
    {
        static readonly int[] Gates={FirstMilestone.Transition,UpperMilestoneRoutes.Split,
            UpperMilestoneRoutes.Merge,UpperTransferLeg.Lip};
        const double ReplayDelay=.32;
        readonly int[] path=new int[4];
        int replayBits;
        internal int Learned {get; private set;}
        internal double AimX {get; private set;}
        internal bool Playing {get; private set;}
        internal bool HandedBack {get; private set;}
        internal bool TookOver {get; private set;}
        internal bool UsedReplay(int i)=>(replayBits&(1<<i))!=0;
        internal bool Borrows(int offer)=>Playing&&offer>=0&&offer<Learned&&!UsedReplay(offer);
        internal int Direction(int offer)=>Borrows(offer)?path[offer]:0;
        internal int Step(int offer,double age,int rawArrow)
        {
            if(!Playing)return 0;
            if(rawArrow!=0){Playing=false;TookOver=true;return 0;}
            if(offer>=Learned){HandOff();return 0;}
            return age>=ReplayDelay&&Borrows(offer)?path[offer]:0;
        }
        internal void Begin()=>Playing=Learned>0;
        internal void HandOff(){if(Playing){Playing=false;HandedBack=true;}}
        internal void Borrowed(int offer)=>replayBits|=1<<offer;
        internal void ClearAttempt()
        {
            Playing=HandedBack=TookOver=false;
            replayBits=0;
        }
        internal void Observe(Fall body,TowerStack exact,int[] used,int entryDirection)
        {
            Playing=false;
            if(body.State!=Fall.Phase.Stopped||body.Stack!=exact||body.DeveloperMass||
                used.Length!=path.Length||!body.IsOpen(0)||!body.IsOpen(1)||body.Count<1)return;
            int earned=0;
            for(int i=0;i<Gates.Length;i++)
            {
                bool correct=i==0?used[i]==entryDirection:i==1?used[i]!=0:
                    i==2?used[i]==-used[1]:used[i]==used[1];
                if(!correct||used[i]==0||!body.IsOpen(Gates[i])||!Crossed(body,Gates[i]))break;
                earned++;
            }
            if(earned<=Learned)return;
            // Keep the actual aim of the longest proved prefix. A different
            // branch only takes over the remembered path by going further.
            AimX=body.AimX;
            for(int i=0;i<earned;i++)path[i]=used[i];
            Learned=earned;
        }
        static bool Crossed(Fall body,int gate)
        {
            for(int i=0;i<body.Count;i++)
            {
                var hit=body.Events[i];
                if(hit.Floor==gate)return hit.Open&&!hit.Boosted&&!hit.Bypassed&&!hit.IsCoreTarget;
            }
            return false;
        }
    }
}

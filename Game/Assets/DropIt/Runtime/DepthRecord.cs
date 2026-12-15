using System;

namespace DropIt
{
    // One local high-water mark, in millimetres from the bottom of the hanging
    // load. The old line never moves while the player is trying to pass it.
    internal sealed class DepthRecord
    {
        readonly bool disabled;
        readonly Action<int> save;
        bool running;
        double age;
        public int BestMm {get; private set;}
        public int PreviousMm {get; private set;}
        public bool Breaking {get; private set;}
        public double LineAlpha => PreviousMm==0 ? 0 : running&&!Breaking ? 1 : Math.Max(0,1-age/.14);
        public double ToastAlpha => Breaking ? Math.Min(1,Math.Max(0,(1.75-age)/.32)) : 0;

        public DepthRecord(bool disabled=false,Func<int> read=null,Action<int> save=null)
        {
            this.disabled=disabled;
            if(disabled)return; // dev drops must not even read the normal record
            this.save=save;
            BestMm=Math.Max(0,read?.Invoke()??0);
        }
        public void Begin()
        {
            Cancel();
            if(disabled)return;
            PreviousMm=BestMm;
            running=true;
        }
        public void Cancel()
        {
            running=Breaking=false;
            PreviousMm=0;
            age=0;
        }
        // 'stopped' means a real terminal contact, not a pause, restart or timeout.
        // Passing the line may announce a new best; only a valid finish can save it.
        public void Sample(double depthMetres,bool stopped,double dt)
        {
            if(dt>0 && !double.IsInfinity(dt))age+=dt;
            if(!running)return;
            if(!(depthMetres>=0 && depthMetres<=int.MaxValue/1000d))
            {
                Cancel();
                return;
            }
            int depth=(int)Math.Round(depthMetres*1000,MidpointRounding.AwayFromZero);
            if(!Breaking && PreviousMm>0 && depth>PreviousMm)
            {
                Breaking=true;
                age=0;
            }
            if(!stopped)return;
            running=false;
            if(!Breaking)age=0;
            if(depth<=BestMm)return;
            BestMm=depth;
            save?.Invoke(depth);
        }
    }
}

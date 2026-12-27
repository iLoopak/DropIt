using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        // Both neighbouring ranks must stay independent. A matching run
        // without -campaignSmashPilot is the original stock render/control.
        static IEnumerator VerifyPlantSmash(DropGame game,string sample)
        {
            var fall=game.Sim;var t=fall.Stack;
            int want=sample=="plant-both"?2:sample=="plant-filter"?1:sample=="plant-miss"?0:-1;
            bool enabled=Array.IndexOf(Environment.GetCommandLineArgs(),CampaignSmash.Flag)>=0;
            Assert(t.Seed==0&&want>=0&&!game.CampaignMicro&&!game.DeveloperMass,"unrecognized Plant witness");
            const int first=197;
            double x=want==2?2.4:want==1?1.2:-2.4;
            game.Place(x);game.InputStep(Vector2.zero,space:true);
            var live=game.Scene.Plant;
            Assert(fall.State==Fall.Phase.Falling&&fall.X==x&&((live!=null)==enabled),"Plant sensor activation");
            if(enabled)Assert(live.At(first).Template=="console"&&live.At(first+1).Template=="pressure"&&
                live.HitAt(first).Count==0&&live.HitAt(first+1).Count==0,"Plant receiver mismatch");
            int ticks=0,frames=0,peak=0,bays=0;
            int[] beats={0,0};
            while(fall.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double offset=fall.Bottom-Fall.SlabY(first);
                game.Step(offset<5&&offset>-11?1d/60:.05);
                bays=Math.Max(bays,game.Scene.ActiveRooms);peak=Math.Max(peak,game.Scene.CampaignParts);
                Assert(bays<=7&&peak<=84,"Plant slot budget exceeded");
                for(int n=0;n<2;n++)
                {
                    int rank=first+n;
                    double y=fall.Bottom-Fall.SlabY(rank);
                    if(y>4.2||y<-4.9)continue;
                    var hits=live?.HitAt(rank)??default;
                    if(enabled)
                    {
                        Assert(game.Scene.CheckPlantSmash(rank,out int count)&&count==2+hits.Count,
                            $"Plant mesh or envelope mismatch at {rank+1}, y={y:F3}, count={count}");
                        Assert(hits.Count<=want&&(!hits.Case.Broken||hits.Filter.Broken&&
                            hits.Case.Time-hits.Filter.Time>.274),"Plant struck a second target without crossing");
                    }
                    int beat=beats[n];
                    if(beat==4||beat==1&&y>2.1||beat==2&&y>.38||beat==3&&y>-4.35)continue;
                    int expected=enabled?Math.Min(want,beat):0;
                    Assert(hits.Count==expected,"incorrect Plant independent contact count");
                    string name=$"Smash-{t.Seed}-{sample}-{rank+1}-{beat}";
                    Capture(game,name,1440,900);Capture(game,name+"-compact",640,480);
                    frames+=2;beats[n]++;
                }
                if(ticks%48==0&&fall.State==Fall.Phase.Falling)yield return null;
            }
            Assert(fall.State==Fall.Phase.Stopped&&fall.X==x&&fall.StopFloor==t.PredictStopFloor(x)&&
                fall.StopFloor>first+1&&frames==16,"incomplete Plant proof");
            for(int rank=first;enabled&&rank<=first+1;rank++)
            {
                var h=live.HitAt(rank);
                double slab=0;
                for(int i=0;i<fall.Count;i++)
                    if(!fall.Events[i].IsFixture&&fall.Events[i].Storey==rank)slab=fall.Events[i].Time;
                Assert(h.Count==want&&!game.Scene.CheckPlantSmash(rank,out _)&&slab>0&&
                    (want==0||h.Filter.Time>0&&h.Filter.Time<slab&&h.Filter.X==x)&&
                    (want<2||h.Case.Time>h.Filter.Time&&h.Case.Time<slab&&h.Case.X==x),"stale or invalid Plant contact");
                Debug.Log($"DROPIT PLANT storey={rank+1} filter={h.Filter.Time:F4} case={h.Case.Time:F4} slab={slab:F4}");
            }
            Debug.Log($"DROPIT PROOF PASS mode=plant-smash sample={sample} seed={t.Seed} pilot={enabled} "+
                $"frames={frames} active={bays}/7 peak={peak}/84 contacts={CampaignDecor.Signature(fall):x16} persisted=no");
        }
    }
}

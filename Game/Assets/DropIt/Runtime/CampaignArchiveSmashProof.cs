using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyArchiveSmash(DropGame game,string selection)
        {
            var fall=game.Sim;var t=fall.Stack;
            bool enabled=Array.IndexOf(Environment.GetCommandLineArgs(),CampaignSmash.Flag)>=0;
            int slot=selection=="archive-case"?0:selection=="archive-rack"?1:-1;
            Assert(t.Seed==42&&!game.CampaignMicro&&!game.DeveloperMass&&(slot>=0||selection=="archive-miss"),
                "unrecognized archive witness");
            const int rank=181;
            var built=ArchiveSmashRoster.Build(t);
            var expected=built[rank-t.Campaign.At(CampaignPhase.Archive).First];
            Assert(expected.Rank==rank&&expected.Template=="dispatch","proven dispatch slot changed");
            double x=slot<0?expected.MissAim:slot==0?expected.CaseAim:expected.RackAim;
            int want=enabled&&slot>=0?slot==0?5:4:2;
            game.Place(x);game.InputStep(Vector2.zero,space:true);
            var live=game.Scene.Archive;
            Assert(fall.State==Fall.Phase.Falling&&fall.X==x&&((live!=null)==enabled)&&
                (!enabled||live.At(rank).Equals(expected)&&!live.HitAt(rank).Strike.Broken),"archive activation mismatch");
            bool before=false,burst=false,after=false;
            int ticks=0,frames=0,peak=0,bays=0;
            while(fall.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double bed=Fall.SlabY(rank),y=fall.Bottom-bed;
                game.Step(y<4.2&&y>-5?1d/60:.05);y=fall.Bottom-bed;
                bays=Math.Max(bays,game.Scene.ActiveRooms);peak=Math.Max(peak,game.Scene.CampaignParts);
                Assert(bays<=7&&peak<=84,"archive pooled renderer budget exceeded");
                if(y<=3.25&&y>=-4.1)
                {
                    var found=live?.HitAt(rank)??default;
                    if(enabled)
                    {
                        Assert(!found.Strike.Broken||(slot>=0&&found.Slot==slot&&found.Id==expected.Id(t.Seed,slot)),
                            "archive fractured the wrong object without contact");
                        Assert(game.Scene.CheckArchiveSmash(rank,out int count)&&count==(found.Strike.Broken?want:2),
                            $"archive rendered parts mismatch ({y:F3}m, count {count})");
                    }
                    if(!before){Assert(!found.Strike.Broken,"already broken before contact");Shot("Intact");before=true;}
                    if(!burst&&(enabled&&slot>=0?found.Strike.Broken&&fall.Time-found.Strike.Time>=.25:y<.2))
                    {Shot("Impact");burst=true;}
                    if(!after&&y<-3.72){Shot("After");after=true;}
                }
                if(ticks%48==0&&fall.State==Fall.Phase.Falling)yield return null;
            }
            Assert(fall.State==Fall.Phase.Stopped&&fall.X==x&&fall.StopFloor==t.PredictStopFloor(x)&&
                fall.StopFloor>rank&&before&&burst&&after&&frames==6,"incomplete archive drop");
            if(enabled)
            {
                var hit=live.HitAt(rank);
                Assert((slot>=0)==hit.Strike.Broken&&!game.Scene.CheckArchiveSmash(rank,out _),"archive witness leaked or was lost");
                if(slot>=0)
                {
                    double slab=0;
                    for(int i=0;i<fall.Count;i++)
                        if(!fall.Events[i].IsFixture&&fall.Events[i].Storey==rank)slab=fall.Events[i].Time;
                    Assert(hit.Strike.Y>0&&hit.Strike.Time>0&&hit.Strike.Time<slab,"archive hit was not before the real slab");
                    Debug.Log($"DROPIT ARCHIVE CONTACT id={hit.Id:x} slot={hit.Slot} x={x:F2} t={hit.Strike.Time:F4} slab={slab:F4}");
                }
            }
            Debug.Log($"DROPIT PROOF PASS mode=archive-smash sample={selection} seed={t.Seed} storey={rank+1} pilot={enabled} "+
                $"parts={(enabled?want:0)} active={bays}/7 peak={peak}/84 contacts={CampaignDecor.Signature(fall):x16} persisted=no");
            void Shot(string beat)
            {
                string name=$"Smash-{t.Seed}-{selection}-{beat}";
                Capture(game,name,1440,900);Capture(game,name+"-compact",640,480);frames+=2;
            }
        }
    }
}

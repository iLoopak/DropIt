using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyClericalSmash(DropGame game,string sample)
        {
            var fall=game.Sim;var tower=fall.Stack;
            bool enabled=Array.IndexOf(Environment.GetCommandLineArgs(),ClericalSmashRoster.Flag)>=0;
            int slot=sample=="clerical-shredder"?0:sample=="clerical-scale"?1:-1;
            Assert(!game.CampaignMicro&&!game.DeveloperMass&&(slot>=0||sample=="clerical-miss"),
                "unrecognized clerical proof route");
            var roster=ClericalSmashRoster.Build(tower);
            var expected=Array.Find(roster,r=>r.Rank>=0&&
                new[]{r.ShredderAim,r.ScaleAim,r.ClearAim}.All(x=>tower.PredictStopFloor(x)>r.Rank+4));
            Assert(expected.Rank>=0,"seed has no certified clerical");
            int rank=expected.Rank;
            double x=slot<0?expected.ClearAim:slot==0?expected.ShredderAim:expected.ScaleAim;
            bool wantsHit=enabled&&slot>=0;
            var shell=tower[rank].Shell;
            Assert(shell==RoomShell.Dispatch||shell==RoomShell.CopyRoom,"wrong Wave07 shell");
            game.Place(x);game.InputStep(Vector2.zero,space:true);
            var live=game.Scene.Clerical;
            Assert(fall.State==Fall.Phase.Falling&&fall.X==x&&(live!=null)==enabled&&
                (!enabled||live.At(rank).Equals(expected)&&!live.HitAt(rank).Strike.Broken),"clerical activation mismatch");
            bool before=false,burst=false,rest=false;
            int ticks=0,frames=0,peak=0,bays=0;
            while(fall.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double bed=Fall.SlabY(rank),y=fall.Bottom-bed;
                game.Step(y<4.2&&y>-5?1d/60:.05);y=fall.Bottom-bed;
                bays=Math.Max(bays,game.Scene.ActiveRooms);peak=Math.Max(peak,game.Scene.CampaignParts);
                Assert(bays<=7&&peak<=84,"clerical pool budget exceeded");
                if(y<=3.25&&y>=-4.1)
                {
                    var found=live?.HitAt(rank)??default;
                    Assert(game.Scene.ClericalStockAt(rank),"stock Wave07 back/chair/plant/cabinet leases changed");
                    if(enabled)
                    {
                        Assert(!found.Strike.Broken||(wantsHit&&found.Prop==slot&&found.Id==expected.Id(tower.Seed,slot)),
                            "clerical broke the wrong object without contact");
                        Assert(game.Scene.CheckClericalSmash(rank,out int count)&&count==(found.Strike.Broken?3:2),
                            $"clerical stock/independent fragment mismatch (Y={y:F3}, count {count})");
                    }
                    if(!before)
                    {
                        Assert(!found.Strike.Broken&&y>2.65,"no intact frame before crossing");
                        Picture("Intact");before=true;
                    }
                    if(!burst&&(wantsHit?found.Strike.Broken&&fall.Time-found.Strike.Time>=.17:y<.2))
                    {Picture("Impact");burst=true;}
                    if(!rest&&y<-3.72)
                    {
                        Assert(found.Strike.Broken==wantsHit,"missed true breakup or broke during bypass");
                        Picture("After");rest=true;
                    }
                }
                if(ticks%48==0&&fall.State==Fall.Phase.Falling)yield return null;
            }
            Assert(fall.State==Fall.Phase.Stopped&&fall.X==x&&fall.StopFloor==tower.PredictStopFloor(x)&&
                fall.StopFloor>rank&&before&&burst&&rest&&frames==6,"incomplete clerical drop");
            if(enabled)
            {
                var hit=live.HitAt(rank);
                Assert(hit.Strike.Broken==wantsHit&&!game.Scene.CheckClericalSmash(rank,out _),"clerical mark leaked into recycled room");
                if(wantsHit)
                {
                    double slab=0;
                    for(int i=0;i<fall.Count;i++)
                        if(!fall.Events[i].IsFixture&&fall.Events[i].Storey==rank)slab=fall.Events[i].Time;
                    Assert(hit.Strike.Time>0&&hit.Strike.Time<slab&&hit.Strike.X==x&&hit.Strike.Y>0&&
                        Math.Abs(hit.Strike.Y-ClericalSmashRoster.ArtContactHeight(slot,x-expected.Layout.X(slot)))<1e-8,
                        "clerical trigger was not a swept authored solid before the real slab");
                    Debug.Log($"DROPIT CLERICAL CONTACT id={hit.Id:x} prop={hit.Prop} x={x:F2} t={hit.Strike.Time:F5} slab={slab:F5}.");
                }
            }
            Debug.Log($"DROPIT PROOF PASS mode=clerical-smash sample={sample} seed={tower.Seed} storey={rank+1} {expected.Template} "+
                $"pilot={enabled} breaks={(wantsHit?1:0)} parts={(enabled?wantsHit?3:2:0)} active={bays}/7 peak={peak}/84 "+
                $"contacts={CampaignDecor.Signature(fall):x16} stop={fall.StopFloor+1} persisted=no");
            void Picture(string beat)
            {
                string name=$"Clerical-{tower.Seed}-{sample}-{beat}";
                Capture(game,name,1440,900);
                Capture(game,name+"-compact",640,480);
                frames+=2;
            }
        }
    }
}

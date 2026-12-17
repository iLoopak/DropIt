using System;
using System.Collections;
using UnityEngine;
using Prop=DropIt.CampaignSmash.Prop;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        // Explicit read-only diagnostics in the actual game. No warp, direct
        // contact injection or developer mass. A/B control omits the pilot.
        static IEnumerator VerifySmash(DropGame game,string sample)
        {
            if(sample.StartsWith("cave-",StringComparison.Ordinal)||sample.StartsWith("fossil-",StringComparison.Ordinal))
            {
                var cave=VerifyCaveSmash(game,sample);
                while(cave.MoveNext())yield return cave.Current;
                yield break;
            }
            if(sample.StartsWith("clerical-",StringComparison.Ordinal))
            {
                var clerical=VerifyClericalSmash(game,sample);
                while(clerical.MoveNext())yield return clerical.Current;
                yield break;
            }
            if(sample.StartsWith("garage-",StringComparison.Ordinal))
            {
                var garage=VerifyGarageSmash(game,sample);
                while(garage.MoveNext())yield return garage.Current;
                yield break;
            }
            if(sample.StartsWith("hotel-",StringComparison.Ordinal))
            {
                var hotel=VerifyHotelSmash(game,sample);
                while(hotel.MoveNext())yield return hotel.Current;
                yield break;
            }
            if(sample.StartsWith("plant-",StringComparison.Ordinal))
            {
                var plant=VerifyPlantSmash(game,sample);
                while(plant.MoveNext())yield return plant.Current;
                yield break;
            }
            if(sample.StartsWith("archive-",StringComparison.Ordinal))
            {
                var archive=VerifyArchiveSmash(game,sample);
                while(archive.MoveNext())yield return archive.Current;
                yield break;
            }
            if(sample.StartsWith("residential-",StringComparison.Ordinal))
            {
                var residential=VerifyResidential(game,sample);
                while(residential.MoveNext())yield return residential.Current;
                yield break;
            }
            var f=game.Sim;var t=f.Stack;
            bool enabled=Array.IndexOf(Environment.GetCommandLineArgs(),CampaignSmash.Flag)>=0;
            bool home=sample.StartsWith("home-",StringComparison.Ordinal);
            string lane=home?sample.Substring(5):sample;
            bool seed=home?t.Seed==41||t.Seed==9:t.Seed==41||t.Seed==73104581;
            Assert(!game.CampaignMicro&&!game.DeveloperMass&&seed&&
                (lane=="left"||lane=="right"||lane=="miss"&&(home||t.Seed==41)),"unrecognized smash witness");
            int rank=home?(t.Seed==9?1:7):(t.Seed==41?306:299);
            var pair=home?CampaignSmash.ChooseHome(t):CampaignSmash.Choose(t);
            Assert(pair.Rank==rank,"authored-shell or seed drift");
            double x=home?(lane=="left"?(t.Seed==41?-1.2:-2.4):lane=="right"?2.4:0)
                :t.Seed==41?(lane=="left"?.98:lane=="right"?2.62:2.18):(lane=="left"?-2.4:2.4);
            bool hit=enabled&&lane!="miss";
            var target=home?(lane=="left"?Prop.Hamper:Prop.DishRack):(lane=="left"?Prop.HollowStone:Prop.FossilJaw);
            int expected=hit?(home||lane=="left"?5:4):2;
            game.Place(x);
            game.InputStep(Vector2.zero,space:true);
            var events=home?game.Scene.Kitchen:game.Scene.Smash;
            Assert(f.State==Fall.Phase.Falling&&f.X==x&&((events!=null)==enabled)&&
                (!enabled||events.Layout.Equals(pair)&&events.Count==0),"optional sensor not mounted cleanly");
            int ticks=0,frames=0,bays=0,parts=0;
            bool before=false,burst=false,settled=false;
            while(f.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double y=f.Bottom-Fall.SlabY(rank);
                game.Step(y<4.2&&y>-5?1d/60:.05);
                y=f.Bottom-Fall.SlabY(rank);
                bays=Math.Max(bays,game.Scene.ActiveRooms);parts=Math.Max(parts,game.Scene.CampaignParts);
                Assert(bays<=7&&parts<=7*CampaignArt.PiecesPerLiveBay,"active bay or render slot overflow");
                if(y<=3.25&&y>=-4.1)
                {
                    bool broken=events!=null&&events.At(target).Broken;
                    if(enabled)
                    {
                        Assert(events.Count==(broken?1:0)&&(!broken||hit),"double, opposite or unsolicited trigger");
                        Assert(game.Scene.CheckSmash(out int count,home)&&count==(broken?expected:2),
                            $"real prop or fragment mesh mismatch: {sample}, y={y:F3}, count={count}");
                    }
                    if(!before)
                    {
                        Assert(!broken&&y>2.65,"no intact frame before crossing");
                        Picture("Intact");before=true;
                    }
                    if(!burst&&(hit?broken&&f.Time-events.At(target).Time>=(home?.25:.126):y<.2))
                    {Picture("Impact");burst=true;}
                    if(!settled&&y< -3.72)
                    {
                        Assert(broken==hit,"missing breakup or incorrect miss");
                        Picture("After");settled=true;
                    }
                }
                if(ticks%48==0&&f.State==Fall.Phase.Falling)yield return null;
            }
            Assert(f.State==Fall.Phase.Stopped&&f.X==x&&f.StopFloor==t.PredictStopFloor(x)&&
                f.StopFloor>rank&&before&&burst&&settled&&frames==6,"did not exercise the entire real witness");
            if(enabled)
            {
                Assert(events.Count==(hit?1:0)&&!game.Scene.CheckSmash(out _,home),"prop leaked into recycled room");
                if(hit)
                {
                    var strike=events.At(target);double slab=0;
                    for(int i=0;i<f.Count;i++)if(!f.Events[i].IsFixture&&f.Events[i].Storey==rank)slab=f.Events[i].Time;
                    Assert(strike.Broken&&strike.Time>0&&strike.Time<slab&&strike.X==x&&strike.Y>0&&strike.Y<1.66,
                        "object did not break on its own swept contact before the slab");
                    Debug.Log($"DROPIT SMASH HIT {target} x={strike.X:F2} y={strike.Y:F3} t={strike.Time:F4} slab={slab:F4}");
                }
            }
            Debug.Log($"DROPIT PROOF PASS mode=smash seed={t.Seed} storey={rank+1} sample={sample} " +
                $"pilot={enabled} breaks={events?.Count??0} parts={(enabled?expected:0)} active={bays}/7 peak={parts}/84 " +
                $"contacts={CampaignDecor.Signature(f):x16} stop={f.StopFloor+1} persisted=no");
            void Picture(string beat)
            {
                string label=$"Smash-{t.Seed}-{sample}-{beat}";
                Capture(game,label,1440,900);
                Capture(game,label+"-compact",640,480);
                frames+=2;
            }
        }
    }
}

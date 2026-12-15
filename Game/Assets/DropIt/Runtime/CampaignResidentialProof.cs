using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyResidential(DropGame game,string sample)
        {
            var fall=game.Sim;var t=fall.Stack;
            bool enabled=Array.IndexOf(Environment.GetCommandLineArgs(),CampaignSmash.Flag)>=0;
            int side=sample=="residential-hamper"?0:sample=="residential-dishes"?1:-1;
            Assert(t.Seed==41&&!game.CampaignMicro&&!game.DeveloperMass&&(side>=0||sample=="residential-miss"),
                "unrecognized residential catalogue witness");
            const int rank=13;
            var plan=Array.Find(CampaignSmash.PlanApartments(t),r=>r.Rank==rank);
            Assert(plan.Rank==rank&&plan.RearDressing&&game.CampaignModels.At(rank).Length==1,
                "catalogue witness requires the original optional rear chaise");
            double x=side<0?plan.BypassX:side==0?plan.HamperX:plan.DishesX;
            game.Place(x);game.InputStep(Vector2.zero,space:true);
            var view=game.Scene.Kitchen;
            Assert(fall.State==Fall.Phase.Falling&&fall.X==x&&((view!=null)==enabled)&&
                (!enabled||view.ResidentialAt(rank).Equals(plan)),"residential witness is not on the stocked layout");
            bool before=false,burst=false,after=false,shouldBreak=enabled&&side>=0;
            int ticks=0,frames=0,bays=0,peak=0;
            while(fall.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double bed=Fall.SlabY(rank),y=fall.Bottom-bed;
                game.Step(y<4.2&&y>-5?1d/60:.05);y=fall.Bottom-bed;
                bays=Math.Max(bays,game.Scene.ActiveRooms);peak=Math.Max(peak,game.Scene.CampaignParts);
                Assert(bays<=7&&peak<=84,"simultaneous residential breakups exceeded the original render pool");
                if(y<=3.25&&y>=-4.1)
                {
                    bool a=view?.ResidentialHit(rank,0).Broken??false,b=view?.ResidentialHit(rank,1).Broken??false;
                    bool hit=a||b;
                    if(enabled)
                    {
                        Assert(!hit||shouldBreak&&(side==0?a&&!b:!a&&b),"wrong or duplicate break");
                        Assert(game.Scene.CheckApartmentSmash(rank,out int count)&&count==(hit?5:2),
                            $"residential foreground or fragment mesh mismatch at {y:F3}m / {count}");
                    }
                    if(!before){Assert(!hit,"fragment appeared before contact");Shot("Intact");before=true;}
                    if(!burst&&(shouldBreak?hit&&fall.Time-view.ResidentialHit(rank,side).Time>=.25:y<.2))
                    {Shot("Impact");burst=true;}
                    if(!after&&y<-3.72){Assert(hit==shouldBreak,"actual late witness missing");Shot("After");after=true;}
                }
                if(ticks%48==0&&fall.State==Fall.Phase.Falling)yield return null;
            }
            Assert(fall.State==Fall.Phase.Stopped&&fall.X==x&&fall.StopFloor==t.PredictStopFloor(x)&&
                fall.StopFloor>rank&&before&&burst&&after&&frames==6,"did not exercise residential witness");
            if(enabled)
            {
                Assert(!game.Scene.CheckApartmentSmash(rank,out _),"old residential mount leaked into recycled room");
                if(shouldBreak)
                {
                    var strike=view.ResidentialHit(rank,side);double slab=0;
                    for(int i=0;i<fall.Count;i++)
                        if(!fall.Events[i].IsFixture&&fall.Events[i].Storey==rank)slab=fall.Events[i].Time;
                    Assert(strike.Broken&&strike.Y>0&&strike.Time>0&&strike.Time<slab,"no genuine pre-slab contact");
                    Debug.Log($"DROPIT RESIDENTIAL CONTACT id={plan.Id(t.Seed,side):x} slot={side} x={x:F2} t={strike.Time:F4} slab={slab:F4}");
                }
            }
            Debug.Log($"DROPIT PROOF PASS mode=residential-smash sample={sample} seed={t.Seed} storey={rank+1} pilot={enabled} "+
                $"parts={(enabled?shouldBreak?5:2:0)} active={bays}/7 peak={peak}/84 contacts={CampaignDecor.Signature(fall):x16} persisted=no");
            void Shot(string beat)
            {
                string name=$"Smash-{t.Seed}-{sample}-{beat}";
                Capture(game,name,1440,900);Capture(game,name+"-compact",640,480);frames+=2;
            }
        }
    }
}

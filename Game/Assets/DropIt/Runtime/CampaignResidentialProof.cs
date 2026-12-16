using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyResidential(DropGame game,string sample)
        {
            var fall=game.Sim;var t=fall.Stack;var args=Environment.GetCommandLineArgs();
            bool stock=Array.IndexOf(args,CampaignSmash.Flag)>=0;
            bool enabled=stock&&Array.IndexOf(args,CampaignSmash.ResidentialFlag)>=0;
            bool compact=sample.StartsWith("residential-pair-",StringComparison.Ordinal);
            int want=sample.EndsWith("-hamper",StringComparison.Ordinal)?1:
                sample.EndsWith("-dishes",StringComparison.Ordinal)?2:
                sample.EndsWith("-miss",StringComparison.Ordinal)?0:sample=="residential-pair-both"?3:-1;
            Assert(t.Seed==(compact?0u:41u)&&!game.CampaignMicro&&!game.DeveloperMass&&want>=0,
                "unrecognized residential catalogue witness");
            int rank=compact?39:13;
            var plan=Array.Find(CampaignSmash.PlanApartments(t,true),r=>r.Rank==rank);
            Assert(plan.Rank==rank&&plan.Compact==compact&&plan.RearDressing&&game.CampaignModels.At(rank).Length==1,
                "catalogue witness requires the original optional rear chaise");
            double x=want==3?plan.DoubleX:want==2?plan.DishesX:want==1?plan.HamperX:plan.BypassX;
            game.Place(x);game.InputStep(Vector2.zero,space:true);
            var view=game.Scene.Kitchen;
            Assert(fall.State==Fall.Phase.Falling&&fall.X==x&&((view!=null)==stock)&&
                (!stock||view.ResidentialAt(rank).Equals(enabled?plan:default)),"incorrect roster activation");
            bool before=false,burst=false,after=false;
            int ticks=0,frames=0,bays=0,peak=0,breaks=Pieces(want);
            int expected=enabled?want:0;
            while(fall.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double bed=Fall.SlabY(rank),y=fall.Bottom-bed;
                game.Step(y<4.2&&y>-5?1d/60:.05);y=fall.Bottom-bed;
                bays=Math.Max(bays,game.Scene.ActiveRooms);peak=Math.Max(peak,game.Scene.CampaignParts);
                Assert(bays<=7&&peak<=84,"residential breakups exceeded the original render pool");
                if(y<=3.35&&y>=-4.1)
                {
                    var a=view?.ResidentialHit(rank,0)??default;
                    var b=view?.ResidentialHit(rank,1)??default;
                    int seen=(a.Broken?1:0)+(b.Broken?2:0);
                    Assert((seen&~expected)==0,"target broke without its own swept contact");
                    if(enabled)
                        Assert(game.Scene.CheckApartmentSmash(rank,out int count)&&count==2+3*Pieces(seen),
                            $"mesh, fragment or protected slot mismatch at y={y:F3}, count={count}");
                    if(!before){Assert(seen==0,"need an intact view");Shot("Intact");before=true;}
                    if(!burst&&(expected==0?y<.2:seen==expected&&fall.Time-Math.Max(a.Time,b.Time)>.16))
                    {Shot("Impact");burst=true;}
                    if(!after&&y<-3.72)
                    {Assert(seen==expected,"lost contact at retirement");Shot("After");after=true;}
                }
                if(ticks%48==0&&fall.State==Fall.Phase.Falling)yield return null;
            }
            Assert(fall.State==Fall.Phase.Stopped&&fall.X==x&&fall.StopFloor==t.PredictStopFloor(x)&&
                fall.StopFloor>rank&&before&&burst&&after&&frames==6,"incomplete residential route");
            if(enabled)
            {
                Assert(!game.Scene.CheckApartmentSmash(rank,out _),"old residential mount leaked into recycled room");
                double slab=0;
                for(int i=0;i<fall.Count;i++)
                    if(!fall.Events[i].IsFixture&&fall.Events[i].Storey==rank)slab=fall.Events[i].Time;
                for(int side=0;side<2;side++)
                {
                    var strike=view.ResidentialHit(rank,side);
                    Assert(strike.Broken==((expected&(1<<side))!=0),"stale or missing contact");
                    if(!strike.Broken)continue;
                    Assert(strike.Y>0&&strike.Time>0&&strike.Time<slab,"no genuine pre-slab contact");
                    Debug.Log($"DROPIT RESIDENTIAL CONTACT id={plan.Id(t.Seed,side):x} slot={side} x={x:F2} t={strike.Time:F4} slab={slab:F4}");
                }
                if(expected==3)Assert(view.ResidentialHit(rank,0).Time-view.ResidentialHit(rank,1).Time>.02,
                    "double was not two distinct sweeps");
            }
            Debug.Log($"DROPIT PROOF PASS mode=residential-smash sample={sample} seed={t.Seed} storey={rank+1} pilot={enabled} "+
                $"parts={(enabled?2+3*breaks:0)} active={bays}/7 peak={peak}/84 contacts={CampaignDecor.Signature(fall):x16} persisted=no");
            int Pieces(int mask)=>(mask&1)+(mask>>1);
            void Shot(string beat)
            {
                string name=$"Smash-{t.Seed}-{sample}-{beat}";
                Capture(game,name,1440,900);Capture(game,name+"-compact",640,480);frames+=2;
            }
        }
    }
}

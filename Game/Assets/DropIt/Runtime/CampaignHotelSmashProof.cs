using System;
using System.Collections;
using UnityEngine;

namespace DropIt
{
    internal static partial class PlayerProof
    {
        static IEnumerator VerifyHotelSmash(DropGame game,string sample)
        {
            var fall=game.Sim;var t=fall.Stack;var args=Environment.GetCommandLineArgs();
            bool enabled=Array.IndexOf(args,CampaignSmash.Flag)>=0&&Array.IndexOf(args,HotelSmashRoster.Flag)>=0;
            int want=sample switch{"hotel-miss"=>0,"hotel-rack"=>1,"hotel-caddy"=>2,"hotel-both"=>3,_=>-1};
            const int rank=38;
            Assert(t.Seed==0&&t.Campaign?.DetachedCore==true&&!game.CampaignMicro&&!game.DeveloperMass&&want>=0,
                "unrecognized hotel guest-room witness");
            var plan=HotelSmashRoster.Build(t)[rank];
            var rear=game.CampaignModels.At(rank)?.Length??0;
            Assert(plan.Rank==rank&&t[rank].Shell==RoomShell.HotelRoom&&
                rear==(game.CampaignModels.HasDecor?1:0),"stock hotel room or optional rear niche changed");
            double x=want==3?plan.Rail:want==2?plan.SoloCaddy:want==1?plan.SoloRack:plan.Bypass;
            game.Place(x);game.InputStep(Vector2.zero,space:true);
            var view=game.Scene.Hotel;
            Assert(fall.State==Fall.Phase.Falling&&fall.X==x&&((view!=null)==enabled)&&
                (!enabled||view.At(rank).Equals(plan)),"hotel witness incorrectly armed");
            bool before=false,burst=false,after=false;
            int ticks=0,frames=0,bays=0,peak=0,expected=enabled?want:0;
            while(fall.State==Fall.Phase.Falling&&ticks++<21000)
            {
                double bed=Fall.SlabY(rank),y=fall.Bottom-bed;
                game.Step(y<4.4&&y>-5?1d/60:.05);y=fall.Bottom-bed;
                bays=Math.Max(bays,game.Scene.ActiveRooms);peak=Math.Max(peak,game.Scene.CampaignParts);
                Assert(bays<=7&&peak<=84,"hotel breakups exceeded the original render pool");
                if(y<=3.65&&y>=-4.1)
                {
                    var marks=view?.HitAt(rank)??default;
                    Assert((marks.Mask&~expected)==0,"target broke without its own swept contact");
                    Assert(game.Scene.HotelFurnishingsAt(rank)&&game.Scene.RoomStyle(rank)==t[rank].Style,
                        "the bed/niche, console, luggage or lamp was displaced");
                    if(enabled)
                        Assert(game.Scene.CheckHotelSmash(rank,out int count)&&count==2+marks.Count,
                            $"mesh, fragment or protected slot mismatch at y={y:F3}, count={count}");
                    if(!before){Assert(marks.Mask==0,"need an intact view");Shot("Intact");before=true;}
                    if(!burst&&(expected==0?y<.2:marks.Mask==expected&&fall.Time-Math.Max(marks.Rack.Time,marks.Caddy.Time)>.16))
                    {Shot("Impact");burst=true;}
                    if(!after&&y<-3.72)
                    {Assert(marks.Mask==expected,"lost contact at retirement");Shot("After");after=true;}
                }
                if(ticks%48==0&&fall.State==Fall.Phase.Falling)yield return null;
            }
            Assert(fall.State==Fall.Phase.Stopped&&fall.X==x&&fall.StopFloor==t.PredictStopFloor(x)&&
                fall.StopFloor>rank&&before&&burst&&after&&frames==6,"incomplete natural hotel route");
            if(enabled)
            {
                Assert(!game.Scene.CheckHotelSmash(rank,out _),"old hotel mount leaked into a recycled room");
                double slab=0;
                for(int i=0;i<fall.Count;i++)
                    if(!fall.Events[i].IsFixture&&fall.Events[i].Storey==rank)slab=fall.Events[i].Time;
                var hit=view.HitAt(rank);
                Assert(hit.Mask==expected,"stale or missing contact");
                Show("RobeRack",hit.Rack,HotelSmashRoster.RackTop);
                Show("Caddy",hit.Caddy,HotelSmashRoster.CaddyTop);
                if(expected==3)Assert(hit.Caddy.Time-hit.Rack.Time>.20,"two objects did not have distinct vertical sweeps");
                void Show(string name,CampaignSmash.Strike s,double h)
                {
                    if(!s.Broken)return;
                    Assert(s.Time>0&&s.Time<slab&&Math.Abs(s.Y-h)<1e-8,"no genuine pre-slab contact");
                    Debug.Log($"DROPIT HOTEL CONTACT slot={name} x={x:F2} t={s.Time:F4} slab={slab:F4}");
                }
            }
            Debug.Log($"DROPIT PROOF PASS mode=hotel-smash sample={sample} seed={t.Seed} storey={rank+1} pilot={enabled} "+
                $"parts={(enabled?2+(expected&1)+(expected>>1):0)} active={bays}/7 peak={peak}/84 contacts={CampaignDecor.Signature(fall):x16} persisted=no");
            void Shot(string beat)
            {
                string name=$"Smash-{t.Seed}-{sample}-{beat}";
                Capture(game,name,1440,900);Capture(game,name+"-compact",640,480);frames+=2;
            }
        }
    }
}

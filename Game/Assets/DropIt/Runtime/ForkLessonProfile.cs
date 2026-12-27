using System;

namespace DropIt
{
    // One opt-in teaching overlay over a real authored Mixed24 layout.
    // The first blocking gate, moderate stop and timed stop are solid
    // swept slabs. Everything from the next bay down is the original plan.
    internal static class ForkLessonProfile
    {
        // The small playable practice starts from rest on its own three
        // bays, never from an arbitrary depth in the campaign's Fall.
        internal static TowerStack ThreeFloors(TowerStack source)
        {
            if(!UpperTower.IsMixed(source)||source.Fork.Enabled)
                throw new ArgumentException("Only a real authored Mixed24 catalog can host the practice.");
            uint h=SupportSockets.Salt(source.Seed^0x5bc190f9u);
            int direction=(h&1)==0?-1:1;
            int side=(h&2)==0?-1:1;
            int inside=2-side, safe=2+2*side;
            double dock=TowerStack.LaneX(safe), opening=TowerStack.LaneX(inside);
            var practice=ForkLessonPlan.ThreeFloors(direction,dock,opening-direction*.50);
            var first=source[0];
            var middle=source[1];
            var floors=new[]{
                new FloorModule(first.Shell,first.Role,FloorMaterial.Plaster,FloorFixture.None,0,0,9,7,0,-1,
                    first.Section,first.Style),
                new FloorModule(middle.Shell,middle.Role,FloorMaterial.Braced,FloorFixture.None,0,0,43,8,
                    (1<<inside)|(1<<safe),-1,middle.Section,middle.Style),
                // The straight path meets a real reinforced training counter
                // above the lowest slab. The timed path clears that fixture
                // horizontally and lands on the same lowest protected slab.
                new FloorModule(RoomShell.Meeting,FloorRole.Arrival,FloorMaterial.Terminal,FloorFixture.Conference,
                    dock,43,48,48,0,-1,FloorSection.Catch)
            };
            return TowerStack.ComposePractice(source.Seed,floors,opening,practice);
        }
        // Historical deterministic reference remains available to offline tests.
        internal static TowerStack Apply(TowerStack source)
        {
            if(!UpperTower.IsMixed(source)||source.Fork.Enabled)
                throw new ArgumentException("Only a real, unmodified Mixed24 layout can host the fork.");
            int certified=(int)Math.Round(source.CertifiedX/1.2)+2;
            uint h=SupportSockets.Salt(source.Seed^0x7d571e83u);
            int risk=1+(int)(h%3);
            while(risk==certified)risk=1+risk%3;
            int direction=(h&32)!=0?1:-1;
            if(risk-direction==certified)direction=-direction;
            int shoulder=risk-direction; // a wrong shove must not enter another live seam
            int safe=(int)((h>>6)%TowerStack.Lanes);
            while(safe==certified||safe==risk||safe==shoulder)safe=(safe+1)%TowerStack.Lanes;
            var fork=new ForkLessonPlan(2+(int)((h>>15)&1),direction,TowerStack.LaneX(safe),
                TowerStack.LaneX(risk)-direction*.50);
            var floors=new FloorModule[source.FloorCount];
            for(int i=0;i<floors.Length;i++)
            {
                var old=source[i];
                floors[i]=old;
                if(i<2||i>fork.TimedStop)continue;
                int mask=(1<<certified) | (i<fork.TimedStop?1<<risk:0) | (i<fork.SafeStop?1<<safe:0);
                bool branch=i==fork.Gate||i==fork.SafeStop||i==fork.TimedStop;
                floors[i]=new FloorModule(old.Shell,old.Role,branch?FloorMaterial.Braced:FloorMaterial.Plaster,
                    old.Fixture,old.FixtureX,old.FixtureResistance,
                    branch?43:Math.Min(13,old.Strong),Math.Min(8,old.Weak),mask,-1,old.Section,old.Style);
            }
            return TowerStack.Compose(source.Seed,source.Recipe,floors,source.CertifiedX,fork);
        }
    }
}

using System;

namespace DropIt
{
    // One opt-in teaching overlay over a real authored Mixed24 layout.
    // The first blocking gate, moderate stop and timed stop are solid
    // swept slabs. Everything from the next bay down is the original plan.
    internal static class ForkLessonProfile
    {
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

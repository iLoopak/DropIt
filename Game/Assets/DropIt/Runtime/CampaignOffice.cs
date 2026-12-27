using System;

namespace DropIt
{
    // One opt-in art pilot, no additional unlocks/switches. The two shells
    // reuse existing anchors and only *absent* tables are safe:
    // a tipping Conference can intersect the rear cabinet on all three rails.
    internal static class CampaignOffice
    {
        internal enum Kind { None,BoardLink,MediaEdit }
        internal static float ChairAdvance(Kind kind)=>kind==Kind.BoardLink?.180f:.145f;
        internal static Kind Shell(RoomShell shell)=>shell switch
        {
            RoomShell.Meeting=>Kind.BoardLink,RoomShell.Workbench=>Kind.MediaEdit,_=>Kind.None
        };

        // See ArtSource/MediaOffice/verify_live_mounts.py. Accept only the
        // certified nudge pairs with margin even at peak chair kick / yaw.
        internal static bool Fits(Kind kind,FloorDressing d)=>kind switch
        {
            Kind.BoardLink=>(uint)d.SlotA<=3&&(uint)d.SlotB<=3,
            Kind.MediaEdit=>(uint)d.SlotA<=2&&d.SlotB>=1&&d.SlotB<=4,
            _=>false
        };

        internal static Kind[] Plan(TowerStack tower)
        {
            var map=tower?.Campaign;
            if(map==null||!map.DetachedCore||map.Count!=CampaignFull.FloorCount||
                tower.Fork.Enabled)return Array.Empty<Kind>();
            var plan=new Kind[map.Ground];
            // Minimum separation limits the seven-bay peak to two. Use only
            // the immutable dressing already chosen for this seed + rank.
            for(int i=1;i<plan.Length-1;i++)
            {
                var f=tower[i];
                if(f.Fixture!=FloorFixture.None||f.Section!=FloorSection.Business||
                    f.Material!=FloorMaterial.Plaster||map.Preview(i,tower))continue;
                var kind=Shell(f.Shell);
                if(kind==Kind.None||f.Role!=(kind==Kind.BoardLink?FloorRole.Meeting:FloorRole.Workplace)||
                    !Fits(kind,tower.Dressing(i)))continue;
                plan[i]=kind;
                i+=3;
            }
            return plan;
        }
    }
}

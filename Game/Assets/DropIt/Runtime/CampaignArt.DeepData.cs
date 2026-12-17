namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        // Original validated DeepJourney socket placements from Blender.
        static readonly uint[] DeepSalt={0x116fe4d3u,0x9de001a7u,0x783c25b9u,0x6910cef5u,0x13ba9465u,0xd4410ba7u};
        static readonly Mount[][] DeepPlacements =
        {
            new Mount[]{new("DY_Drain",3.41f,0f,1.814f),new("DY_Drain",-4.23f,0f,1.824f)},
            new Mount[]{new("DY_RootFan",3.61f,0f,1.937f),new("DY_RootFan",-4.18f,0f,1.928f)},
            new Mount[]{new("DY_CrystalClump",1.91f,0f,1.967f),new("DY_CrystalClump",-1.88f,0f,1.919f)},
            new Mount[]{new("DY_FossilRib",4.25f,0f,1.899f),new("DY_FossilRib",-1.3f,0f,1.854f)},
            new Mount[]{new("DY_MantleVent",0.21f,0f,1.912f),new("DY_MantleVent",-1.96f,0f,1.954f)},
            new Mount[]{new("DY_CoreCoil",2.83f,0f,1.887f),new("DY_CoreCoil",-2.87f,0f,1.861f)},
        };
    }
}

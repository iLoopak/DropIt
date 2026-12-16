namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        static uint Hash(uint x)
        {
            unchecked {x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;return x^(x>>16);}
        }

        // Renderer and optional foreclip must plan the exact same real bay.
        static Mount[] SelectPlant(uint seed,int ordinal,out int variant,out bool mirror)
        {
            var order=ordinal%PlantPlacements.Length;
            uint hash=Hash(seed^unchecked((uint)ordinal*0xa61ed439u));
            var variants=PlantPlacements[order];
            variant=(int)(hash%(uint)variants.Length);
            mirror=(hash&8)!=0;
            return variants[variant];
        }

        internal static string ServiceBay(uint seed,int ordinal,out bool mirror)
        {
            var mounts=SelectPlant(seed,ordinal,out int variant,out mirror);
            if(mounts.Length!=PlantSmashRoster.StockBaySize)return null;
            if(variant==0&&mounts[0].Name=="PT_PlantShell")return "pressure";
            if(variant==3&&mounts[0].Name=="PT_ServerShell")return "console";
            return null;
        }
    }
}

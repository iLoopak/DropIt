using System.IO;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    const string JourneyArt=Root+"Art/DeepJourney/";
    const string InfernalArt=Root+"Art/InfernalOffice/";
    const string JourneyBindings=Out+"Resources/"+CampaignResourceKeys.RoomDirectory;
    static void CampaignArtwork()
    {
        // Separate resources only shared with the explicitly requested
        // gameplay mode. Missing source never gets a substitute prefab.
        if(!File.Exists(JourneyArt+"DeepJourney.fbx"))
        {
            foreach(var name in new[]{"PlantRooms","DeepJourney","InfernalOffice"})
            {
                var path=JourneyBindings+name+".prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
            }
            return;
        }
        Directory.CreateDirectory(JourneyBindings);
        AssetDatabase.Refresh();
        var plant=Bind("PlantRooms",PaletteFromArt(PlantArt),PlantArt,output:JourneyBindings);
        var deep=Bind("DeepJourney",PaletteFromArt(JourneyArt),JourneyArt,output:JourneyBindings);
        var infernal=File.Exists(InfernalArt+"InfernalOffice.fbx")?
            Bind("InfernalOffice",PaletteFromArt(InfernalArt),InfernalArt,output:JourneyBindings):null;
        if(!infernal)
        {
            var unused=JourneyBindings+"InfernalOffice.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(unused))AssetDatabase.DeleteAsset(unused);
        }
        foreach(var src in infernal?new[]{plant,deep,infernal}:new[]{plant,deep})
        {
            Check(src&&src.GetComponentsInChildren<Collider>(true).Length==0&&
                src.GetComponentsInChildren<Rigidbody>(true).Length==0,"Campaign room pack contains a physics object");
            Inventory(src);
        }
    }
}

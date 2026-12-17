using System;
using System.IO;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    static void CaveContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/CaveContactPair/";
        const string name=CampaignResourceKeys.CavePair;
        const string path=JourneyBindings+name+".prefab";
        void RemoveStale()
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
        }
        if(!enabled){RemoveStale();return;}
        try
        {
            Check(File.Exists(folder+name+".fbx")&&File.Exists(folder+"palette.json"),"missing cave foreclip art");
            var asset=Bind(name,PaletteFromArt(folder),folder,output:JourneyBindings);
            Check(CampaignResourceKeys.ValidCaveContact(asset),"invalid original meshes, pieces, palette or measured cave envelope");
            Inventory(asset);
            Debug.Log("DROPIT CAVE CONTACT IMPORT: two real sweeps, four separate shards, no collider.");
        }
        catch(Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
        {
            RemoveStale();
            Debug.LogWarning("DROPIT CAVE CONTACT skipped: "+ex.Message);
        }
    }
}

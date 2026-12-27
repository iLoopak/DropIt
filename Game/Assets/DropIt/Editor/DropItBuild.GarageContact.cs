using System;
using System.IO;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    static void GarageContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/GarageContactPair/";
        const string name=CampaignResourceKeys.GaragePair;
        const string path=JourneyBindings+name+".prefab";
        void RemoveStale()
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
        }
        if(!enabled){RemoveStale();return;}
        try
        {
            Check(File.Exists(folder+name+".fbx")&&File.Exists(folder+"palette.json"),"missing garage foreclip art");
            var asset=Bind(name,PaletteFromArt(folder),folder,output:JourneyBindings);
            Check(CampaignResourceKeys.ValidGarageContact(asset),"invalid original meshes, pieces, palette or measured garage envelope");
            Inventory(asset);
            Debug.Log("DROPIT GARAGE CONTACT IMPORT: two real sweeps, four separate shards, no collider.");
        }
        catch(Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
        {
            RemoveStale();
            Debug.LogWarning("DROPIT GARAGE CONTACT skipped: "+ex.Message);
        }
    }
}

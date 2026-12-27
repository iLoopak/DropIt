using System;
using System.IO;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    static void FossilContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/FossilContactPair/";
        const string name=CampaignResourceKeys.FossilPair;
        const string path=JourneyBindings+name+".prefab";
        void RemoveStale()
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
        }
        if(!enabled){RemoveStale();return;}
        try
        {
            Check(File.Exists(folder+name+".fbx")&&File.Exists(folder+"palette.json"),"missing fossil foreclip art");
            var asset=Bind(name,PaletteFromArt(folder),folder,output:JourneyBindings);
            Check(CampaignResourceKeys.ValidFossilContact(asset),"invalid original meshes, pieces, palette or measured fossil envelope");
            Inventory(asset);
            Debug.Log("DROPIT FOSSIL CONTACT IMPORT: two real sweeps, four separate shards, no collider.");
        }
        catch(Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
        {
            RemoveStale();
            Debug.LogWarning("DROPIT FOSSIL CONTACT skipped: "+ex.Message);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    static void InfernalRoomPreviewArtwork(bool enabled)
    {
        const string pack=CampaignResourceKeys.InfernalRoomPreviewPack;
        const string folder=Root+"Art/InfernalRoomPreview/";
        var bound=JourneyBindings+pack+".prefab";
        // Never allow a previous optional install to leak into a later stock build.
        if(AssetDatabase.LoadAssetAtPath<GameObject>(bound))AssetDatabase.DeleteAsset(bound);
        if(!enabled)return;

        var model=AssetImporter.GetAtPath(folder+pack+".fbx") as ModelImporter;
        if(!model||!File.Exists(folder+"palette.json"))
        {
            Debug.LogWarning("DROPIT INFERNAL ROOM IMPORT missing model/palette; stock is unchanged.");
            return;
        }
        Check(!model.addCollider&&!model.importCameras&&!model.importLights&&!model.importAnimation,
            "infernal rear-room FBX must import only inert mesh art");
        var paint=PaletteFromArt(folder);
        var art=Bind(pack,paint,folder,output:JourneyBindings);
        if(!CampaignResourceKeys.ValidInfernalRoomPreview(art))
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(bound))AssetDatabase.DeleteAsset(bound);
            throw new InvalidOperationException("Infernal room import left the measured bounds or was incomplete.");
        }
        var light=new Dictionary<string,float>(StringComparer.Ordinal)
        {
            ["IFVEmber"]=.35f,["IFRHeat"]=.16f,["IFRLava"]=.58f,["IFRSpark"]=.82f,["IFRSign"]=.22f
        };
        foreach(var entry in light)
        {
            Check(paint.TryGetValue(entry.Key,out var material)&&material.HasProperty("_EmissionColor"),
                "infernal room losing small practical paint "+entry.Key);
            material.SetColor("_EmissionColor",material.GetColor("_BaseColor")*entry.Value);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
        }
        Debug.Log("DROPIT INFERNAL ROOM IMPORT five inert rear modules verified; runtime still requires -campaignInfernalRoomPreview.");
    }
}

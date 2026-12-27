using System;
using System.IO;
using System.Collections.Generic;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    const string ArchiveRareArt=Root+"Art/ArchiveRare/";

    static void ArchiveRareArtwork(bool enabled)
    {
        var name=CampaignArchiveRare.Pack;
        var path=JourneyBindings+name+".prefab";
        void RemoveStale()
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
        }
        if(!enabled)
        {
            RemoveStale();
            return;
        }
        if(!File.Exists(ArchiveRareArt+name+".fbx")||!File.Exists(ArchiveRareArt+"palette.json"))
        {
            RemoveStale();
            Debug.LogWarning("DROPIT CAMPAIGN ARCHIVE RARE source missing: original evidence case retained.");
            return;
        }
        try
        {
            // BelowDeckArtwork ran earlier and already bound the original
            // palette. Reuse those six swatches without rewriting any of them.
            var data=JsonUtility.FromJson<Palette>(File.ReadAllText(ArchiveRareArt+"palette.json"));
            var expected=new HashSet<string>(CampaignArchiveRare.SockPaints,StringComparer.Ordinal);
            Check(data?.materials?.Length==expected.Count&&Array.TrueForAll(data.materials,p=>p!=null&&
                expected.Remove(p.name)&&ColorUtility.TryParseHtmlString(p.hex,out _)&&
                p.smoothness>=0&&p.smoothness<=1&&p.metallic>=0&&p.metallic<=1),"malformed optional archive palette");
            var palette=new Dictionary<string,Material>(StringComparer.Ordinal);
            foreach(string swatch in CampaignArchiveRare.StockPaints)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(Out+"Paint/"+swatch+".mat");
                Check(material,"missing stock archive swatch "+swatch);
                palette.Add(swatch,material);
            }
            foreach(var p in data.materials)palette.Add(p.name,Paint(p.name,p.hex,p.smoothness,p.metallic));
            var preview=Bind(name,palette,ArchiveRareArt,output:JourneyBindings);
            Check(CampaignArchiveRare.Valid(preview),"malformed optional archive case");
            Inventory(preview);
            Debug.Log("DROPIT CAMPAIGN ARCHIVE RARE IMPORT: one inert evidence case.");
        }
        catch(Exception e) when (e is IOException or InvalidOperationException or ArgumentException)
        {
            RemoveStale();
            Debug.LogWarning("DROPIT CAMPAIGN ARCHIVE RARE skipped: "+e.Message);
        }
    }
}

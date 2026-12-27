using System;
using System.IO;
using System.Collections.Generic;
using DropIt;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    static void PlantContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/PlantServicePair/";
        const string name=CampaignResourceKeys.PlantService;
        const string path=JourneyBindings+name+".prefab";
        void RemoveStale()
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
        }
        if(!enabled){RemoveStale();return;}
        try
        {
            Check(File.Exists(folder+name+".fbx")&&File.Exists(folder+"palette.json"),"missing Plant contact art");
            var data=JsonUtility.FromJson<Palette>(File.ReadAllText(folder+"palette.json"));
            var expected=new HashSet<string>(StringComparer.Ordinal)
                {"PSCEnamel","PSCRust","PSCBrass","PSCBone","PSCInk","PSCAlloy","PSCPetrol"};
            Check(data?.materials?.Length==expected.Count&&Array.TrueForAll(data.materials,p=>p!=null&&
                expected.Remove(p.name)&&ColorUtility.TryParseHtmlString(p.hex,out _)&&
                p.smoothness>=0&&p.smoothness<=1&&p.metallic>=0&&p.metallic<=1),"invalid Plant service palette");
            // ArchiveContactArtwork has already mounted the stock cases.
            // Their upper tier uses the same material assets, not copies.
            var palette=new Dictionary<string,Material>(StringComparer.Ordinal);
            foreach(string swatch in new[]{"GSBPetrolShade","GSBGraphite","GSBPetrol","GSBSteel","GSBOil","GSBOchre","GSBAsh"})
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(Out+"Paint/"+swatch+".mat");
                Check(material,"missing stock case paint "+swatch);
                palette.Add(swatch,material);
            }
            foreach(var p in data.materials)palette.Add(p.name,Paint(p.name,p.hex,p.smoothness,p.metallic));
            var pair=Bind(name,palette,folder,output:JourneyBindings);
            var cases=AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBindings+CampaignResourceKeys.ArchiveCase+".prefab");
            Check(CampaignResourceKeys.ValidPlantContact(cases,pair),"invalid service pair, arm or envelope");
            Inventory(pair);
            Debug.Log("DROPIT PLANT CONTACT IMPORT: two real sweeps, four fragments, one stationary boom.");
        }
        catch(Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
        {
            RemoveStale();
            Debug.LogWarning("DROPIT PLANT CONTACT skipped: "+ex.Message);
        }
    }
}

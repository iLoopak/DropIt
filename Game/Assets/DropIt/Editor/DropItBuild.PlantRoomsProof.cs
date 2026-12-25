using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static partial class DropItBuild
{
    const string PlantProofApp="Build/PlantRoomsProof/DropIt.app";
    const string PlantPrefabPath=PlantPreview+"PlantRooms.prefab";
    const string LegacyGalleryPath=ReviewOut+"BelowDeck.prefab";
    const string LegacyGalleryDeck=ReviewOut+"BelowDeckDisplayConcrete.mat";

    static bool IsPlantPath(string p)=>p.StartsWith(PlantArt,StringComparison.Ordinal)||
        p.StartsWith(PlantPreview,StringComparison.Ordinal)||
        p.StartsWith(Out+"Paint/PT",StringComparison.Ordinal);

    static void CheckPlantIsolationScene()
    {
        var paths=AssetDatabase.GetDependencies(ScenePath,true);
        Check(paths.Contains(Art+"Washer.fbx"),"PlantRooms proof read the wrong gameplay scene");
        Check(!paths.Any(IsPlantPath)&&!paths.Contains(LegacyGalleryPath)&&!paths.Contains(ArtBelowDeck+"BelowDeck.fbx"),
            "Gameplay scene now directly references optional art");
    }

    static void CheckPlantMaterialsOnDisk(GameObject entry)
    {
        var expected=JsonUtility.FromJson<Palette>(File.ReadAllText(PlantArt+"palette.json"))
            .materials.ToDictionary(p=>p.name,StringComparer.Ordinal);
        var mats=entry.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
        Check(expected.Count>0&&expected.Count==mats.Length,"PlantRooms paint cardinality after prefab import");
        foreach(var m in mats)
        {
            Check(m&&m.shader&&m.shader.name=="Universal Render Pipeline/Lit"&&
                AssetDatabase.GetAssetPath(m)==Out+"Paint/"+m.name+".mat","PlantRooms material not bound from persisted palette");
            Check(expected.TryGetValue(m.name,out var swatch),"PlantRooms missing swatch "+m.name);
            Check(ColorUtility.TryParseHtmlString(swatch.hex,out Color color),"PlantRooms invalid swatch "+m.name);
            var actual=m.GetColor("_BaseColor");
            Check(Mathf.Abs(color.r-actual.r)<.006f&&Mathf.Abs(color.g-actual.g)<.006f&&Mathf.Abs(color.b-actual.b)<.006f&&
                Mathf.Abs(swatch.smoothness-m.GetFloat("_Smoothness"))<.002f&&
                Mathf.Abs(swatch.metallic-m.GetFloat("_Metallic"))<.002f,"PlantRooms paint changed after save: "+m.name);
        }
        var meshes=entry.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToArray();
        Check(meshes.Length==15&&meshes.All(m=>m&&AssetDatabase.GetAssetPath(m)==PlantArt+"PlantRooms.fbx"),
            "PlantRooms proof mesh references not from the original imported asset");
        Check(AssetDatabase.GetDependencies(PlantPrefabPath,true).All(p=>!p.Contains("/Resources/")),
            "PlantRooms review prefab must not reference always-packed Resources art");
    }

    // Explicit isolated QA only. Uses the identical normal authoring scene and
    // target; the extra report option exposes on-disk player asset inventory.
    public static void BuildPlantRoomsIsolationProof()
    {
        string existing=File.Exists(PlantPrefabPath)?AssetDatabase.GetAssetDependencyHash(PlantPrefabPath).ToString():null;
        Prepare();
        string afterPrepare=File.Exists(PlantPrefabPath)?AssetDatabase.GetAssetDependencyHash(PlantPrefabPath).ToString():null;
        Check(existing==afterPrepare,"normal Prepare unexpectedly authored the technical art prefab");
        CheckPlantIsolationScene();
        var gallery=AssetDatabase.LoadAssetAtPath<GameObject>(LegacyGalleryPath);
        Check(gallery&&AssetDatabase.LoadAssetAtPath<Material>(LegacyGalleryDeck),"existing BelowDeck gallery missing");
        var legacyHash=AssetDatabase.GetAssetDependencyHash(LegacyGalleryPath);
        var copy=UnityEngine.Object.Instantiate(gallery);
        try { DropIt.BelowDeckPrefabCheck.Inventory(copy,true); }
        finally { UnityEngine.Object.DestroyImmediate(copy); }

        PreparePlantRoomsArtwork();
        AssetDatabase.ImportAsset(PlantPrefabPath,ImportAssetOptions.ForceSynchronousImport);
        var plant=AssetDatabase.LoadAssetAtPath<GameObject>(PlantPrefabPath);
        Check(plant&&PrefabUtility.IsPartOfPrefabAsset(plant),"PlantRooms review prefab did not persist");
        CheckPlantMaterialsOnDisk(plant);
        CheckPlantIsolationScene();
        Check(legacyHash==AssetDatabase.GetAssetDependencyHash(LegacyGalleryPath),"PlantRooms import modified the old gallery");

        Directory.CreateDirectory(Path.GetDirectoryName(PlantProofApp));
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{ScenePath},target=BuildTarget.StandaloneOSX,locationPathName=PlantProofApp,
            options=BuildOptions.DetailedBuildReport
        });
        Check(result.summary.result==BuildResult.Succeeded,"PlantRooms isolation player build failed");
        var packed=result.packedAssets.SelectMany(p=>p.contents).Select(p=>p.sourceAssetPath)
            .Where(p=>!string.IsNullOrEmpty(p)).Distinct(StringComparer.Ordinal).ToArray();
        Check(packed.Length>20&&packed.Contains(Art+"Washer.fbx"),"player build did not expose a populated asset inventory");
        Check(packed.Contains(ArtBelowDeck+"BelowDeck.fbx")&&packed.Contains(LegacyGalleryDeck),
            "previous BelowDeck gallery dependencies are missing from the player");
        Check(!packed.Any(IsPlantPath),"unreferenced PlantRooms art was bundled into the normal player");
        Debug.Log($"DROPIT PLANT ROOMS ISOLATION PASS packedPaths={packed.Length} plantPacked=0 sceneReference=false originalGallery=true app={PlantProofApp}");
    }
}

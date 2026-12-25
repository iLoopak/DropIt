using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class DropItBuild
{
    const string PlantArt=Root+"Art/PlantRooms/";
    const string PlantPreview=Out+"PlantRoomsReview/"; // intentionally not Resources
    [Serializable] sealed class PlantRow
    {
        public string name="";
        public float[] pivot=Array.Empty<float>(),min=Array.Empty<float>(),max=Array.Empty<float>();
        public string[] slots=Array.Empty<string>();
        public int tris=0;
    }
    [Serializable] sealed class PlantAudit { public PlantRow[] parts=Array.Empty<PlantRow>(); }
    static Vector3 PlantVec(float[] p)=>new Vector3(p[0],p[1],p[2]);

    // Explicit editor import only. This is intentionally never called by Warm,
    // Prepare, Build, runtime tower code, or any of the current gameplay pilots.
    public static void PreparePlantRoomsArtwork()
    {
        Directory.CreateDirectory(PlantPreview);
        Directory.CreateDirectory(Out+"Paint");
        AssetDatabase.Refresh();
        var entry=Bind("PlantRooms",PaletteFromArt(PlantArt),PlantArt,output:PlantPreview);
        Check(entry,"PlantRooms: source FBX did not produce a review prefab");
        Inventory(entry);
        var projectRoot=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        var spec=File.ReadAllText(Path.Combine(projectRoot,"ArtSource/PlantRooms/PlantRooms-audit.json"));
        var parts=JsonUtility.FromJson<PlantAudit>("{\"parts\":"+spec+"}").parts;
        var pose=Object.Instantiate(entry);
        try
        {
            Check(pose.GetComponentsInChildren<Collider>(true).Length==0&&pose.GetComponentsInChildren<Rigidbody>(true).Length==0,
                "PlantRooms parts must be inert art");
            var by=pose.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(k=>k.name,StringComparer.Ordinal);
            Check(by.Count==15&&parts.Length==15,"PlantRooms model list was not the authored set");
            foreach(var p in parts)
            {
                Check(by.TryGetValue(p.name,out var r),"PlantRooms missing part "+p.name);
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                uint indices=0;
                for(int s=0;s<mesh.subMeshCount;s++)indices+=mesh.GetIndexCount(s);
                Check(indices==p.tris*3,"PlantRooms topology mismatch "+p.name);
                Check(r.sharedMaterials.Select(m=>m.name).ToHashSet().SetEquals(p.slots),"PlantRooms paint IDs "+p.name);
                Check((r.bounds.min-PlantVec(p.min)).magnitude<.024f&&(r.bounds.max-PlantVec(p.max)).magnitude<.024f&&
                    (r.transform.position-PlantVec(p.pivot)).magnitude<.024f,"PlantRooms axis/units/pivot mismatch "+p.name);
            }
        }
        finally { Object.DestroyImmediate(pose); }
        AssetDatabase.SaveAssets();
        Debug.Log("DROPIT PLANT ROOMS IMPORT PASS parts=15 inert=true prefab="+PlantPreview+"PlantRooms.prefab");
    }
}

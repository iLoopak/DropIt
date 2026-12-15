using System.IO;
using DropIt;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    const string JourneyArt=Root+"Art/DeepJourney/";
    const string CoreArt=Root+"Art/CoreTarget/";
    const string InfernalArt=Root+"Art/InfernalOffice/";
    const string JourneyBindings=Out+"Resources/"+CampaignResourceKeys.RoomDirectory;
    static void CoreTargetShape(GameObject prefab)
    {
        var temp=Object.Instantiate(prefab);
        try
        {
            var skin=System.Linq.Enumerable.Single(temp.GetComponentsInChildren<MeshRenderer>(true),r=>r.name=="CT_Core");
            var bounds=skin.bounds;
            var expected=new Vector3((float)CampaignCoreShape.RadiusX,(float)CampaignCoreShape.RadiusY,
                (float)CampaignCoreShape.RadiusZ);
            Check(bounds.center.magnitude<.035f&&(bounds.extents-expected).magnitude<.045f,
                $"Core target art/sweep envelope differs: {bounds.center} vs origin, {bounds.extents} vs {expected}");
            // Verify top contact against the ACTUAL imported triangles, not
            // just a bounding box or a pretty Blender screenshot.
            var mesh=skin.GetComponent<MeshFilter>().sharedMesh;
            using var readable=MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices=new NativeArray<Vector3>(mesh.vertexCount,Allocator.Temp);
            readable[0].GetVertices(vertices);
            var triangleWords=new System.Collections.Generic.List<int>();
            for(int set=0;set<mesh.subMeshCount;set++)
            {
                using var indices=new NativeArray<int>((int)mesh.GetIndexCount(set),Allocator.Temp);
                readable[0].GetIndices(indices,set);
                Check(indices.Length%3==0,"Core target must be triangulated");
                for(int i=0;i<indices.Length;i++)triangleWords.Add(indices[i]);
            }
            var world=new Vector3[vertices.Length];
            for(int i=0;i<vertices.Length;i++)world[i]=skin.transform.TransformPoint(vertices[i]);
            float worst=0;
            for(int ix=-22;ix<=22;ix++)
            {
                float x=.1f*ix, top=float.NegativeInfinity;
                for(int i=0;i<triangleWords.Count;i+=3)
                {
                    var a=world[triangleWords[i]];var b=world[triangleWords[i+1]]-a;
                    var c=world[triangleWords[i+2]]-a;
                    float det=b.x*c.z-b.z*c.x;
                    if(Mathf.Abs(det)<1e-8f)continue;
                    float u=((x-a.x)*c.z+a.z*c.x)/det;
                    float v=(-a.z*b.x-(x-a.x)*b.z)/det;
                    if(u>=-1e-5f&&v>=-1e-5f&&u+v<=1.00001f)top=Mathf.Max(top,a.y+b.y*u+c.y*v);
                }
                worst=Mathf.Max(worst,Mathf.Abs(top-(float)CampaignCoreShape.PointY(x,0)));
            }
            Check(worst<=.035f,$"True core target mesh differs from the solver surface by {worst:F4}m");
            Debug.Log($"DROPIT CORE geometry authored shell, 45 vertical centre samples ±{worst:F4}m");
        }
        finally { Object.DestroyImmediate(temp); }
    }

    static void CoreEmbers(GameObject target)
    {
        // Palette colours are shared with the authored FBX. Only hot fissures
        // emit; keep the outer crust tactile and don't add any dynamic lights.
        foreach(var skin in target.GetComponentsInChildren<MeshRenderer>(true))
            foreach(var material in skin.sharedMaterials)
            {
                float heat=material.name=="CTSeam"?.42f:material.name=="CTLava"?.27f:0f;
                if(heat==0)continue;
                Check(material.HasProperty("_EmissionColor"),"core fissure paint has no emission property");
                material.SetColor("_EmissionColor",material.GetColor("_BaseColor")*heat);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(material);
            }
    }

    static void CampaignArtwork()
    {
        // Separate resources only shared with the explicitly requested
        // gameplay mode. Missing source never gets a substitute prefab.
        if(!File.Exists(JourneyArt+"DeepJourney.fbx"))
        {
            foreach(var name in new[]{"PlantRooms","DeepJourney","InfernalOffice","CoreTarget"})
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
        Check(File.Exists(CoreArt+"CoreTarget.fbx"),"Campaign needs the authored ellipsoid that receives the contact");
        var core=Bind("CoreTarget",PaletteFromArt(CoreArt),CoreArt,output:JourneyBindings);
        CoreTargetShape(core);
        CoreEmbers(core);
        foreach(var src in infernal?new[]{plant,deep,infernal,core}:new[]{plant,deep,core})
        {
            Check(src&&src.GetComponentsInChildren<Collider>(true).Length==0&&
                src.GetComponentsInChildren<Rigidbody>(true).Length==0,"Campaign room pack contains a physics object");
            Inventory(src);
        }
    }
}

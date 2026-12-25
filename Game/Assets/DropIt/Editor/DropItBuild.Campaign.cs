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

    const string DominantsArt=Root+"Art/JourneyDominants/";
    const string MediaArt=Root+"Art/MediaOffice/";
    static void MediaRooms(bool enabled)
    {
        var palette=enabled?PaletteFromArt(MediaArt):null;
        foreach(var name in new[]{CampaignResourceKeys.Board,CampaignResourceKeys.Editing})
        {
            var path=JourneyBindings+name+".prefab";
            if(!enabled)
            {
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
                continue;
            }
            var room=Bind(name,palette,MediaArt,output:JourneyBindings);
            Check(CampaignResourceKeys.ValidMediaOffice(room,name),"invalid media office: "+name);
            Inventory(room);
            Debug.Log($"DROPIT CAMPAIGN MEDIA IMPORT {name}");
        }
    }
    static bool includeCampaignDecor;
    // Same scene, existing recipes and output path; call only in a scratch
    // project. A normal Build after this deletes the review-only prefab.
    public static void BuildCampaignDecor()
    {
        includeCampaignDecor=true;
        try {Prepare();BuildCurrent();}
        finally {includeCampaignDecor=false;}
    }
    static void DeepContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/DeepContactPair/";
        const string name=CampaignResourceKeys.DeepContactPack;
        var path=JourneyBindings+name+".prefab";
        if(!enabled)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
            return;
        }
        var kit=Bind(name,PaletteFromArt(folder),folder,output:JourneyBindings);
        Check(CampaignResourceKeys.ValidDeepContact(kit),"invalid deep contact solids or fragment set");
        Inventory(kit);
        Debug.Log("DROPIT SMASH IMPORT two solids, seven authored pieces.");
    }
    static void HomeContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/BreakUpper/";
        const string laundry=CampaignResourceKeys.HomeLaundry,dishes=CampaignResourceKeys.HomeDishes;
        if(!enabled)
        {
            foreach(var name in new[]{laundry,dishes})
            {
                var path=JourneyBindings+name+".prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
            }
            return;
        }
        // Use the canonical Wave07 swatches. No new or overridden paints.
        var basket=Bind(laundry,PaletteFromArt(ArtApartment),folder,output:JourneyBindings);
        var rack=Bind(dishes,PaletteFromArt(ArtBistro),folder,output:JourneyBindings);
        Check(CampaignResourceKeys.ValidHomeContact(basket,rack),"invalid domestic solids or fragment set");
        Inventory(basket);Inventory(rack);
        Debug.Log("DROPIT HOME IMPORT two solids, eight authored pieces.");
    }
    static void ArchiveContactArtwork(bool enabled)
    {
        const string cases=CampaignResourceKeys.ArchiveCase,rack=CampaignResourceKeys.ArchiveRack;
        if(!enabled)
        {
            foreach(var name in new[]{cases,rack})
            {
                var path=JourneyBindings+name+".prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
            }
            return;
        }
        const string caseFolder=Root+"Art/GarageBreakKit/";
        var box=Bind(cases,PaletteFromArt(caseFolder),caseFolder,output:JourneyBindings);
        var shelf=Bind(rack,PaletteFromArt(ArtBelowDeck),Root+"Art/ArchiveReturnRack/",output:JourneyBindings);
        Check(CampaignResourceKeys.ValidArchiveContact(box,shelf),"invalid archive rack or case fracture kit");
        Inventory(box);Inventory(shelf);
        Debug.Log("DROPIT ARCHIVE CONTACT IMPORT two solids, seven authored pieces.");
    }
    static void CampaignDecorArtwork()
    {
        ArchiveRareArtwork(includeCampaignDecor);
        DeepContactArtwork(includeCampaignDecor);
        HomeContactArtwork(includeCampaignDecor);
        ArchiveContactArtwork(includeCampaignDecor);
        PlantContactArtwork(includeCampaignDecor);
        HotelContactArtwork(includeCampaignDecor);
        GarageContactArtwork(includeCampaignDecor);
        ClericalContactArtwork(includeCampaignDecor);
        CaveContactArtwork(includeCampaignDecor);
        FossilContactArtwork(includeCampaignDecor);
        var name=CampaignResourceKeys.DecorPack;
        var path=JourneyBindings+name+".prefab";
        if(!includeCampaignDecor)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
            return;
        }
        Check(File.Exists(DominantsArt+name+".fbx"),"missing authored campaign decor pack");
        var review=Bind(name,PaletteFromArt(DominantsArt),DominantsArt,output:JourneyBindings);
        Check(review&&review.GetComponentsInChildren<Collider>(true).Length==0&&
            review.GetComponentsInChildren<Rigidbody>(true).Length==0,"campaign decor must not contain physics");
        var naming=new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
        long triangles=0,vertices=0,materialSlots=0;
        foreach(var r in review.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            Check(CampaignResourceKeys.IsDecorModel(r.name)&&naming.Add(r.name)&&
                mesh&&r.sharedMaterials.Length==mesh.subMeshCount,"unexpected/invalid campaign decor geometry "+r.name);
            Check(review.transform.InverseTransformPoint(r.transform.position).sqrMagnitude<.0000001f,
                "campaign decor pivot drift "+r.name);
            for(int i=0;i<mesh.subMeshCount;i++)triangles+=mesh.GetIndexCount(i)/3;
            vertices+=mesh.vertexCount;materialSlots+=mesh.subMeshCount;
        }
        Check(naming.Count==CampaignResourceKeys.DecorModelCount&&triangles<=32000&&vertices<=55000,
            "campaign decor inventory/mesh budget mismatch");
        Inventory(review);
        Debug.Log($"DROPIT CAMPAIGN DECOR IMPORT items={naming.Count} verts={vertices} tris={triangles} slots={materialSlots}");
    }
    static void CampaignArtwork()
    {
        // Separate resources only shared with the explicitly requested
        // gameplay mode. Missing source never gets a substitute prefab.
        if(!File.Exists(JourneyArt+"DeepJourney.fbx"))
        {
            ArchiveRareArtwork(false);
            DeepContactArtwork(false);
            HomeContactArtwork(false);
            ArchiveContactArtwork(false);
            PlantContactArtwork(false);
            HotelContactArtwork(false);
            CaveContactArtwork(false);
            FossilContactArtwork(false);
            InfernalRoomPreviewArtwork(false);
            Check(!includeCampaignDecor,"campaign decor requires the existing campaign art");
            MediaRooms(false);
            foreach(var name in new[]{"PlantRooms","DeepJourney","InfernalOffice","CoreTarget",CampaignResourceKeys.DecorPack})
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
        CampaignDecorArtwork();
        InfernalRoomPreviewArtwork(includeCampaignDecor);
        MediaRooms(includeCampaignDecor);
    }
}

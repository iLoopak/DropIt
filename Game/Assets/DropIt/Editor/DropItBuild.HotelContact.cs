using DropIt;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

public static partial class DropItBuild
{
    static void HotelContactArtwork(bool enabled)
    {
        const string folder=Root+"Art/HotelServicePair/",name=CampaignResourceKeys.HotelService;
        var path=JourneyBindings+name+".prefab";
        if(!enabled)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))AssetDatabase.DeleteAsset(path);
            return;
        }
        var kit=Bind(name,PaletteFromArt(ArtExec),folder,output:JourneyBindings);
        Check(CampaignResourceKeys.ValidHotelContact(kit),"invalid hotel service solids or fragment set");
        Inventory(kit);
        CheckRail("HSP_RobeRack_Intact",2.56f);
        CheckRail("HSP_Caddy_Intact",.86f);
        Debug.Log("DROPIT HOTEL CONTACT IMPORT 2 actual rails, 4 authored fragments, existing Hotel palette.");

        void CheckRail(string part,float top)
        {
            foreach(var r in kit.GetComponentsInChildren<MeshFilter>(true))
            {
                if(r.name!=part)continue;
                var mesh=r.sharedMesh;
                using var data=MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var verts=new NativeArray<Vector3>(mesh.vertexCount,Allocator.Temp);
                data[0].GetVertices(verts);
                var points=new Vector3[verts.Length];
                for(int i=0;i<points.Length;i++)points[i]=kit.transform.InverseTransformPoint(r.transform.TransformPoint(verts[i]));
                var covered=new bool[101];
                for(int s=0;s<mesh.subMeshCount;s++)
                {
                    using var indices=new NativeArray<int>((int)mesh.GetIndexCount(s),Allocator.Temp);
                    data[0].GetIndices(indices,s);
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        var a=points[indices[i]];var b=points[indices[i+1]]-a;var c=points[indices[i+2]]-a;
                        if(Mathf.Abs(a.y-top)>.0005f||Mathf.Abs(b.y)>.0005f||Mathf.Abs(c.y)>.0005f)continue;
                        float det=b.x*c.z-b.z*c.x;
                        if(Mathf.Abs(det)<1e-7f)continue;
                        for(int sample=0;sample<covered.Length;sample++)
                        {
                            float x=(sample-50)*.00998f;
                            float u=((x-a.x)*c.z+a.z*c.x)/det,v=(-a.z*b.x-(x-a.x)*b.z)/det;
                            if(u>=-1e-5f&&v>=-1e-5f&&u+v<=1.00001f)covered[sample]=true;
                        }
                    }
                }
                foreach(bool contact in covered)Check(contact,part+" actual imported rail does not cover the claimed swept aperture");
                return;
            }
            Check(false,"missing hotel rail: "+part);
        }
    }
}

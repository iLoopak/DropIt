using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    // One static visual skin for one existing key. This has no floor, recipe,
    // part ID, collider, fixture, save or rarity policy of its own.
    public static class CampaignArchiveRare
    {
        public const string Pack="ArchiveRare";
        internal const string Original="UG_Rare404";
        const string Lit="Universal Render Pipeline/Lit";
        const float Slop=.0006f; // Blender/FBX transform round-off, in metres
        static readonly Vector3 AuthoredMin=new(-.780f,0,-.373f),AuthoredMax=new(.780f,.786f,.3265f);
        public static IReadOnlyList<string> StockPaints {get;}=Array.AsReadOnly(
            new[]{"UGArchiveMetal","UGEgg","UGOlive","UGSteel","UGPaper","UGInk"});
        public static IReadOnlyList<string> SockPaints {get;}=Array.AsReadOnly(
            new[]{"ARSockHeel","ARSockThread","ARSockRed"});
        public static bool Valid(GameObject prefab)=>TryRead(prefab,out _);

        internal static bool TryRead(GameObject prefab,out CampaignArt.Piece piece)
        {
            piece=default;
            if(!prefab||prefab.GetComponentsInChildren<Collider>(true).Length!=0||
                prefab.GetComponentsInChildren<Rigidbody>(true).Length!=0)return false;
            var renders=prefab.GetComponentsInChildren<Renderer>(true);
            if(renders.Length!=1||renders[0] is not MeshRenderer renderer||renderer.name!=Original)return false;
            var filter=renderer.GetComponent<MeshFilter>();
            if(!filter||!filter.sharedMesh)return false;
            var mesh=filter.sharedMesh;
            var paint=renderer.sharedMaterials;
            int slots=StockPaints.Count+SockPaints.Count;
            if(mesh.vertexCount==0||mesh.vertexCount>10800||mesh.subMeshCount!=slots||paint.Length!=slots||
                !mesh.HasVertexAttribute(VertexAttribute.Normal))return false;
            uint indices=0;
            var names=new HashSet<string>(StockPaints,StringComparer.Ordinal);
            names.UnionWith(SockPaints);
            for(int i=0;i<slots;i++)
            {
                if(!paint[i]||!paint[i].shader||paint[i].shader.name!=Lit||
                    !paint[i].HasColor("_BaseColor")||!names.Remove(paint[i].name)||
                    mesh.GetTopology(i)!=MeshTopology.Triangles)return false;
                indices+=mesh.GetIndexCount(i);
            }
            if(indices!=3588*3)return false;
            var t=renderer.transform;var root=prefab.transform;
            var candidate=new CampaignArt.Piece(mesh,paint,root.InverseTransformPoint(t.position),
                Quaternion.Inverse(root.rotation)*t.rotation,t.lossyScale);
            if(!BoundsOf(candidate,out var min,out var max)||
               (min-AuthoredMin).sqrMagnitude>Slop*Slop||(max-AuthoredMax).sqrMagnitude>Slop*Slop)
                return false;
            piece=candidate;
            return true;
        }

        static bool BoundsOf(CampaignArt.Piece piece,out Vector3 min,out Vector3 max)
        {
            min=max=default;
            if(!piece.Geometry||!(piece.Origin.sqrMagnitude<=Slop*Slop)||
                !(piece.Scale.x>0&&piece.Scale.y>0&&piece.Scale.z>0))return false;
            var bounds=piece.Geometry.bounds;
            var lo=bounds.min;var hi=bounds.max;
            var mat=Matrix4x4.TRS(piece.Origin,piece.Rotation,piece.Scale);
            min=max=mat.MultiplyPoint3x4(lo);
            for(int n=1;n<8;n++)
            {
                var point=mat.MultiplyPoint3x4(new Vector3((n&1)==0?lo.x:hi.x,(n&2)==0?lo.y:hi.y,(n&4)==0?lo.z:hi.z));
                min=Vector3.Min(min,point);max=Vector3.Max(max,point);
            }
            return max.x>min.x&&max.y>min.y&&max.z>min.z;
        }

        internal static bool FitsStock(CampaignArt.Piece candidate,CampaignArt.Piece stock)
        {
            if(!BoundsOf(candidate,out var min,out var max)||!BoundsOf(stock,out var lo,out var hi))return false;
            return min.x>=lo.x-Slop&&min.y>=lo.y-Slop&&min.z>=lo.z-Slop&&
                max.x<=hi.x+Slop&&max.y<=hi.y+Slop&&max.z<=hi.z+Slop;
        }
    }

    internal sealed partial class CampaignArt
    {
        void TryArchiveRareSkin()
        {
            var prefab=Resources.Load<GameObject>(CampaignResourceKeys.RoomDirectory+CampaignArchiveRare.Pack);
            string key=CampaignArchiveRare.Original;
            if(models.TryGetValue(key,out var stock)&&CampaignArchiveRare.TryRead(prefab,out var model)&&
                CampaignArchiveRare.FitsStock(model,stock))
            {
                models[key]=model; // Compose still supplies the original, unchanged mount.
                Debug.Log("DROPIT CAMPAIGN ARCHIVE RARE: optional skin ready.");
            }
            else Debug.LogWarning("DROPIT CAMPAIGN ARCHIVE RARE unavailable: original evidence case retained.");
        }
    }
}

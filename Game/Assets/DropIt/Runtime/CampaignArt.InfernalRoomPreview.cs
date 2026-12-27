using System;
using System.Collections.Generic;
using UnityEngine;

namespace DropIt
{
    internal sealed partial class CampaignArt
    {
        bool previewInfernalRoom,verifyInfernalRoom,observedInfernalRoom;
        internal bool HasInfernalRoomPreview=>previewInfernalRoom;

        static Mount PreviewMount(in InfernalRoomPreviewPlan.Spec spec)=>new(spec.Name,spec.X,spec.Y,spec.Z);
        static InfernalRoomPreviewPlan.Box RearBox(Vector3 a,Vector3 b)=>new(a.x,a.y,a.z,b.x,b.y,b.z);

        static bool TryInfernalRoomPack(GameObject asset,out CampaignArt source)
        {
            source=null;
            int count=InfernalRoomPreviewPlan.Models.Length;
            if(!asset||asset.GetComponentsInChildren<MeshRenderer>(true).Length!=count||
                asset.GetComponentsInChildren<MeshFilter>(true).Length!=count)return false;
            // None of these pure art slots is allowed to carry a collider,
            // behaviour, particle renderer, dynamic light, audio or rigidbody.
            foreach(var c in asset.GetComponentsInChildren<Component>(true))
                if(c is not (Transform or MeshRenderer or MeshFilter))return false;
            var kit=new CampaignArt();
            if(!kit.Index(asset,"IF")||kit.models.Count!=count)return false;
            foreach(var spec in InfernalRoomPreviewPlan.Models)
            {
                if(!kit.models.TryGetValue(spec.Name,out var model)||model.Origin.sqrMagnitude>1e-7f||
                    !(model.Scale.x>0&&model.Scale.y>0&&model.Scale.z>0)||
                    model.Geometry.subMeshCount!=spec.Slots)return false;
                long triangles=0;
                for(int i=0;i<model.Geometry.subMeshCount;i++)
                {
                    if(model.Geometry.GetTopology(i)!=MeshTopology.Triangles)return false;
                    triangles+=model.Geometry.GetIndexCount(i)/3;
                    var paint=model.Paint[i].name;
                    if(!paint.StartsWith("IFR",StringComparison.Ordinal)&&!paint.StartsWith("IFV",StringComparison.Ordinal))return false;
                }
                if(triangles!=spec.Triangles)return false;
                var m=new Mounted(model,PreviewMount(spec));
                var matrix=Matrix4x4.TRS(model.Origin+m.Position,m.Rotation,m.Scale);
                var a=model.Geometry.bounds.min;var b=model.Geometry.bounds.max;
                var lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
                var hi=new Vector3(float.MinValue,float.MinValue,float.MinValue);
                for(int n=0;n<8;n++)
                {
                    var v=matrix.MultiplyPoint3x4(new Vector3((n&1)==0?a.x:b.x,(n&2)==0?a.y:b.y,(n&4)==0?a.z:b.z));
                    lo=Vector3.Min(lo,v);hi=Vector3.Max(hi,v);
                }
                if(!RearBox(lo,hi).Matches(spec.Bounds))return false;
            }
            source=kit;return true;
        }

        internal static bool ValidInfernalRoomPreviewArt(GameObject asset)=>TryInfernalRoomPack(asset,out _);
        void OpenInfernalRoomPreview()
        {
            var args=Environment.GetCommandLineArgs();
            verifyInfernalRoom=Array.IndexOf(args,"-campaignProof")>=0;
            if(!InfernalRoomPreviewPlan.Requested(args))return;
            if(!InfernalRoomPreviewPlan.Enabled(true,infernalOffice,true)||
                !TryInfernalRoomPack(Resources.Load<GameObject>(
                    CampaignResourceKeys.RoomDirectory+InfernalRoomPreviewPlan.Pack),out var kit))
            {
                Debug.LogWarning("DROPIT INFERNAL ROOM unavailable: original fossil shell and office retained.");
                return;
            }
            // Entire recipe or none. Two IF_* mount names keep the existing
            // dispatcher bay check honest without a second 3D clerk portrait.
            foreach(var model in kit.models)
                if(models.ContainsKey(model.Key))
                {
                    Debug.LogWarning("DROPIT INFERNAL ROOM duplicate key: original fossil shell and office retained.");
                    return;
                }
            foreach(var model in kit.models)models.Add(model.Key,model.Value);
            previewInfernalRoom=true;
        }

        static void PlanInfernalRoom(List<Mount> mounts)
        {
            foreach(var part in InfernalRoomPreviewPlan.Models)mounts.Add(PreviewMount(part));
        }

        void ObserveInfernalRoom(int rank,CampaignRoomFrame frame)
        {
            if(!verifyInfernalRoom||observedInfernalRoom||!infernalOffice||
                !InfernalRoomPreviewPlan.OriginalBay(displayed?.Campaign,rank))return;
            if(previewInfernalRoom)
            {
                var parts=InfernalRoomPreviewPlan.Models;
                if(frame.ActiveParts!=parts.Length)throw new InvalidOperationException("Infernal preview mounted an incomplete room.");
                for(int i=0;i<parts.Length;i++)
                {
                    var p=parts[i];
                    if(!frame.TrySample(i,out var mesh,out var min,out var max)||
                        mesh!=models[p.Name].Geometry||!RearBox(min,max).Matches(p.Bounds))
                        throw new InvalidOperationException("The live infernal module escaped the audited rear: "+p.Name);
                }
                Debug.Log($"DROPIT INFERNAL ROOM MOUNT mode=preview seed={displayed.Seed} storey={rank+1} slots={frame.ActiveParts}");
            }
            else
            {
                if(frame.ActiveParts!=InfernalOfficeMounts.Length+2||
                    !frame.TrySample(0,out var mesh,out _,out _)||mesh!=models["DY_Fossil"].Geometry)
                    throw new InvalidOperationException("The default infernal bay no longer shows the original fossil shell.");
                Debug.Log($"DROPIT INFERNAL ROOM MOUNT mode=stock seed={displayed.Seed} storey={rank+1} slots={frame.ActiveParts}");
            }
            observedInfernalRoom=true;
        }
    }
}

using System;

namespace DropIt
{
    // Deliberately independent of physics, economy, camera and the optional panorama.
    internal static class InfernalRoomPreviewPlan
    {
        internal const string Switch="-campaignInfernalRoomPreview";
        internal const string Pack="InfernalRoomPreview";
        internal static bool Requested(string[] args)=>args!=null&&Array.IndexOf(args,Switch)>=0;
        internal static bool Enabled(bool explicitRequest,bool stockReady,bool completeAsset)=>
            explicitRequest&&stockReady&&completeAsset;
        internal static bool OriginalBay(CampaignPlan layout,int rank)=>
            layout!=null&&rank>=0&&rank<layout.Count&&rank==layout.At(CampaignPhase.Deep).Last&&
            layout.PhaseAt(rank)==CampaignPhase.Deep;
        internal static bool UsesPreview(CampaignPlan layout,int rank,bool enabled)=>enabled&&OriginalBay(layout,rank);

        internal readonly struct Box
        {
            internal readonly float MinX,MinY,MinZ,MaxX,MaxY,MaxZ;
            internal Box(float x,float y,float z,float X,float Y,float Z)
            {MinX=x;MinY=y;MinZ=z;MaxX=X;MaxY=Y;MaxZ=Z;}
            internal bool InRear=>MinX>=-5.8f&&MinY>=-.003f&&MinZ>=1.24f&&
                MaxX<=5.8f&&MaxY<=5.30f&&MaxZ<=2.75f&&
                MinX<MaxX&&MinY<MaxY&&MinZ<MaxZ;
            internal bool Matches(in Box expected)
            {
                const float epsilon=.015f;
                return InRear&&Math.Abs(MinX-expected.MinX)<=epsilon&&Math.Abs(MinY-expected.MinY)<=epsilon&&
                    Math.Abs(MinZ-expected.MinZ)<=epsilon&&Math.Abs(MaxX-expected.MaxX)<=epsilon&&
                    Math.Abs(MaxY-expected.MaxY)<=epsilon&&Math.Abs(MaxZ-expected.MaxZ)<=epsilon;
            }
        }

        internal readonly struct Spec
        {
            internal readonly string Name;
            internal readonly float X,Y,Z;
            internal readonly int Triangles,Slots;
            internal readonly Box Bounds;
            internal Spec(string name,float x,float y,float z,int tris,int slots,Box bounds)
            {Name=name;X=x;Y=y;Z=z;Triangles=tris;Slots=slots;Bounds=bounds;}
        }

        // Mirrors the versioned Blender export audit after applying Mounts.json.
        // Art changes need new bounds/triangles; CampaignInfernalRoomAudit checks both.
        static readonly Spec[] Poses =
        {
            new("IF_Vestibule",0f,0f,0f,7968,11,new Box(-5.776881f,0.012924f,1.253f,5.776881f,5.268566f,2.73f)),
            new("IF_RecordsGate",0f,0f,0f,4592,10,new Box(-4.88f,0.1485f,1.768f,-0.14f,5.07f,2.478f)),
            new("IFR_AshGate",3.987f,0.574f,1.58f,4618,12,new Box(2.367f,0.5945f,1.269f,5.182155f,2.307f,1.882f)),
            new("IFR_ReturnBank",3.113f,0.885f,1.623f,5188,8,new Box(2.671f,0.885f,1.271422f,3.549f,2.087f,1.818f)),
            new("IFR_Window666",4.688f,1.07f,1.535f,2544,10,new Box(3.617f,0.787f,1.2585f,5.199965f,1.909f,1.72f)),
        };
        internal static ReadOnlySpan<Spec> Models=>Poses;
    }
}

using System;
using System.Collections.Generic;

namespace DropIt
{
    // One world-coordinate geology for the entire deep band. Chunk boundaries
    // are streaming details; no two neighbours restart the strata pattern.
    internal sealed class PetrifiedSeaPlan
    {
        internal readonly TowerStack Tower;
        internal readonly int First,Last,Count;
        internal readonly float OriginY,Height;
        readonly float[] boundaries;
        internal uint Seed=>Tower.Seed;
        internal const int VisibleSlots=3,Palette=6;
        PetrifiedSeaPlan(TowerStack tower)
        {
            Tower=tower;var band=tower.Campaign.At(CampaignPhase.Deep);
            First=band.First;Last=band.Last;int length=Last-First+1;
            Count=length/4;OriginY=(float)tower.BedY(First-1);
            boundaries=new float[Count+1];
            for(int i=1;i<=Count;i++)boundaries[i]=OriginY-(float)tower.BedY(First+length*i/Count-1);
            Height=boundaries[Count];
        }
        internal static PetrifiedSeaPlan For(TowerStack tower,bool ordinary)
        {
            if(!ordinary||tower?.Campaign==null||tower.Recipe!=TowerRecipe.CampaignSlice||!tower.Campaign.DetachedCore)return null;
            var band=tower.Campaign.At(CampaignPhase.Deep);
            if(band.First<1||band.Last-band.First+1<16)return null; // never change proofs or the short slice
            return new PetrifiedSeaPlan(tower);
        }
        internal float Top(int chunk)=>boundaries[chunk];
        internal float Bottom(int chunk)=>boundaries[chunk+1];
        internal int FloorAtChunk(int chunk)=>First+(Last-First+1)*chunk/Count;
        internal int At(int rank)=>rank<First||rank>Last?-1:((rank-First+1)*Count-1)/(Last-First+1);
        internal static int Resident(int a,int b,int slot)
        {
            if(a<0||b<a||b-a>=VisibleSlots||slot<0||slot>=VisibleSlots)return -1;
            int c=a+(slot-a%VisibleSlots+VisibleSlots)%VisibleSlots;
            return c<=b?c:-1;
        }
        internal bool Range(int first,int last,out int a,out int b)
        {
            a=b=-1;if(last<first||last<First||first>Last)return false;
            a=At(Math.Max(First,first));b=At(Math.Min(Last,last));return true;
        }
    }

    internal sealed partial class PetrifiedSeaMesh
    {
        internal readonly List<LandmarkFace> Faces=new(3200);
        // Only the continuous rear cut receives smooth normals; exposed shell
        // edges, fossils and the broken side faces retain their real bevels.
        bool smoothBack;float phase;
        readonly Dictionary<(float,float),V3> rearNormals=new();
        internal V3 Normal(in LandmarkFace face,V3 v,V3 flat)
        {
            if(face.Part==0)return flat;
            var key=(v.x,v.y);if(rearNormals.TryGetValue(key,out var normal))return normal;
            const float e=.18f;float d=-v.y;
            float dx=ReturnRock(v.x+e,d,phase)-ReturnRock(v.x-e,d,phase);
            float dd=ReturnRock(v.x,d+e,phase)-ReturnRock(v.x,d-e,phase);
            // Y points up whereas geological depth goes down.
            normal=new V3(dx,-dd,-2*e).Unit;rearNormals.Add(key,normal);return normal;
        }
        internal static PetrifiedSeaMesh Build(PetrifiedSeaPlan plan,int chunk)
        {
            if(plan==null||chunk<0||chunk>=plan.Count)throw new ArgumentOutOfRangeException(nameof(chunk));
            var mesh=new PetrifiedSeaMesh{phase=SeaPhase(plan.Seed)};mesh.Sculpt(in plan,chunk);return mesh;
        }
        internal static V3 FaceNormal(in LandmarkFace face)
        {
            var n=V3.Cross(face.B-face.A,face.C-face.A);
            return n*(1/(float)Math.Sqrt(Math.Max(1e-28f,n.Dot(n))));
        }
        void Tri(int mat,V3 a,V3 b,V3 c)
        {
            var n=V3.Cross(b-a,c-a);
            // A sediment edge can clip a millimetre-wide corner at a stream join.
            // Reject true degeneracy, not valid thin faces on one of the neighbours.
            if(n.Dot(n)>1e-22f)Faces.Add(new LandmarkFace(smoothBack?1:0,mat,a,b,c));
        }
    }
}

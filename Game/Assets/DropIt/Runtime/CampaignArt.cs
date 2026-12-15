using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    public static class CampaignResourceKeys
    {
        public const string RoomDirectory="DropItJourneyRooms/";
    }

    // Campaign-only, opt-in. Assets are original inert prefabs/mesh references,
    // with no per-floor GameObjects and no instantiation as the washer falls.
    internal sealed partial class CampaignArt
    {
        public const int PiecesPerLiveBay=12;
        readonly Dictionary<string,Piece> models=new(StringComparer.Ordinal);
        Mounted[][] planned;
        TowerStack displayed;
        bool infernalOffice;
        internal readonly struct Mount
        {
            public readonly string Name;
            public readonly Vector3 Offset,Scale;
            public Mount(string name,float x=0,float y=0,float z=0,float sx=1,float sy=1,float sz=1)
            {Name=name;Offset=new Vector3(x,y,z);Scale=new Vector3(sx,sy,sz);}
        }
        internal readonly struct Piece
        {
            public readonly Mesh Geometry;
            public readonly Material[] Paint;
            public readonly Vector3 Origin,Scale;
            public readonly Quaternion Rotation;
            public Piece(Mesh mesh,Material[] paint,Vector3 origin,Quaternion q,Vector3 scale)
            {Geometry=mesh;Paint=paint;Origin=origin;Rotation=q;Scale=scale;}
        }
        internal readonly struct Mounted
        {
            public readonly Piece Source;
            public readonly Vector3 Position,Scale;
            public Mounted(Piece source,in Mount pose)
            {Source=source;Position=pose.Offset;Scale=Vector3.Scale(source.Scale,pose.Scale);}
        }

        static readonly string[] DeepShells={
            "DY_Ground","DY_Roots","DY_Cave","DY_Fossil","DY_Mantle","DY_Core"
        };

        public static CampaignArt Open(bool requireCurvedCore=false)
        {
            var a=new CampaignArt();
            if(!a.Index(BelowDeckPrefabCheck.ResourceDirectory+"BelowDeck","UG_")||
                !a.Index(CampaignResourceKeys.RoomDirectory+"PlantRooms","PT_")||
                !a.Index(CampaignResourceKeys.RoomDirectory+"DeepJourney","DY_"))
            {
                Debug.LogWarning("DROPIT CAMPAIGN unavailable: missing or invalid authored room pack. No placeholder journey opened.");
                return null;
            }
            foreach(string name in DeepShells)
                if(!a.models.ContainsKey(name))
                {
                    Debug.LogWarning("DROPIT CAMPAIGN missing actual zone shell "+name);
                    return null;
                }
            foreach(var spec in BelowDeckCatalog.Modules)
                if(!a.models.ContainsKey(spec.Name))return null;
            foreach(var sockets in DeepPlacements)
                foreach(var socket in sockets)if(!a.models.ContainsKey(socket.Name))return null;
            foreach(var variants in PlantPlacements)
                foreach(var recipe in variants)
                    foreach(var part in recipe)if(!a.models.ContainsKey(part.Name))return null;
            if(requireCurvedCore&&(!a.Index(CampaignResourceKeys.RoomDirectory+"CoreTarget","CT_")||
                !a.models.ContainsKey("CT_Core")))
            {
                Debug.LogWarning("DROPIT CAMPAIGN unavailable: no verified curved core target mesh.");
                return null;
            }
            a.infernalOffice=a.Index(CampaignResourceKeys.RoomDirectory+"InfernalOffice","IF_");
            if(a.infernalOffice)
                foreach(var m in InfernalOfficeMounts)if(!a.models.ContainsKey(m.Name))a.infernalOffice=false;
            Debug.Log($"DROPIT CAMPAIGN room catalog {a.models.Count}; inert modules, {PiecesPerLiveBay} slots/live bay; side diorama={a.infernalOffice}");
            return a;
        }

        bool Index(string resource,string prefix)
        {
            var prefab=Resources.Load<GameObject>(resource);
            if(!prefab||prefab.GetComponentsInChildren<Collider>(true).Length!=0||
               prefab.GetComponentsInChildren<Rigidbody>(true).Length!=0)return false;
            var root=prefab.transform;
            int count=0;
            foreach(var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!r.name.StartsWith(prefix,StringComparison.Ordinal))continue;
                var f=r.GetComponent<MeshFilter>();
                var m=r.sharedMaterials;
                if(!f||!f.sharedMesh||f.sharedMesh.vertexCount==0||m.Length!=f.sharedMesh.subMeshCount)return false;
                foreach(var material in m)
                    if(!material||!material.shader||material.shader.name!="Universal Render Pipeline/Lit")return false;
                var t=r.transform;
                if(!models.TryAdd(r.name,new Piece(f.sharedMesh,m,root.InverseTransformPoint(t.position),
                    Quaternion.Inverse(root.rotation)*t.rotation,t.lossyScale)))return false;
                count++;
            }
            return count>0;
        }

        static uint Hash(uint x)
        {
            unchecked {x=(x^(x>>16))*0x7feb352du;x=(x^(x>>15))*0x846ca68bu;return x^(x>>16);}
        }

        // Assemble actual reviewed modules before release, not padded demo
        // floors. Unused showcase fixtures and fake weak-seam cues stay out.
        public void Plan(TowerStack tower)
        {
            if(ReferenceEquals(displayed,tower))return;
            var layout=tower.Campaign??throw new InvalidOperationException("Not a campaign storey manifest");
            var list=new Mounted[layout.Count][];
            for(int i=layout.Ground;i<layout.Count;i++)
            {
                var mounts=new List<Mount>(PiecesPerLiveBay);
                var phase=layout.PhaseAt(i);
                if(phase==CampaignPhase.Garage||phase==CampaignPhase.Archive)
                {
                    var band=layout.At(phase);
                    var card=BelowDeckCatalog.Compose(tower.Seed,phase==CampaignPhase.Archive,i-band.First,
                        band.Last-band.First+1);
                    foreach(var part in card.Mounts)
                        mounts.Add(new Mount(part.Mesh,part.Pose.X,part.Pose.Y,part.Pose.Z));
                }
                else if(phase==CampaignPhase.Plant)
                {
                    int ordinal=i-layout.At(phase).First;
                    var order=ordinal%PlantPlacements.Length;
                    uint hash=Hash(tower.Seed^unchecked((uint)ordinal*0xa61ed439u));
                    var variants=PlantPlacements[order];
                    foreach(var m in variants[(int)(hash%(uint)variants.Length)])
                        mounts.Add(new Mount(m.Name,(hash&8)!=0?-m.Offset.x:m.Offset.x,m.Offset.y,m.Offset.z));
                }
                else
                {
                    int part=phase switch
                    {
                        CampaignPhase.Ground=>0,
                        CampaignPhase.Shallow=>1,
                        CampaignPhase.Cavern=>2,
                        CampaignPhase.Deep=>3,
                        CampaignPhase.Mantle=>4,
                        CampaignPhase.Core=>5,
                        _=>throw new InvalidOperationException("Unknown phase in the real campaign")
                    };
                    if(layout.Count>64&&tower[i].Style==2&&i!=layout.At(phase).Last)
                    {
                        // Three neighbouring mineral pockets reuse only
                        // previously reviewed whole shells with their own
                        // sockets. Neither the floor phase nor collision
                        // character is changed by a room dressing.
                        if(part==1&&i>layout.At(phase).First+4)part=2;
                        else if(part==2&&i>layout.At(phase).First+3)part=3;
                        else if(part==3&&i>layout.At(phase).First+2)part=2;
                    }
                    if(i==layout.CoreCeiling)part=4; // actual cap is the bottom edge of the mantle before the opening
                    mounts.Add(new Mount(DeepShells[part]));
                    if(layout.IsCoreTarget(i))
                        mounts.Add(new Mount("CT_Core",0,(float)CampaignCoreShape.CentreY,0));
                    // Exact validated socket A or B from Blender; no
                    // procedural mesh intrudes into the shaft/colliders.
                    uint h=Hash(tower.Seed^DeepSalt[part]^unchecked((uint)i*0xb64c8f29u));
                    if(infernalOffice&&i==layout.At(CampaignPhase.Deep).Last)
                    {
                        mounts.Add(DeepPlacements[part][1]); // audited left fossil, right office alcove
                        mounts.AddRange(InfernalOfficeMounts);
                    }
                    else mounts.Add(DeepPlacements[part][h&1]);
                }
                if(mounts.Count==0||mounts.Count>PiecesPerLiveBay)
                    throw new InvalidOperationException("Campaign room exceeded its reusable visual budget.");
                list[i]=new Mounted[mounts.Count];
                for(int p=0;p<mounts.Count;p++)
                {
                    var part=mounts[p];
                    list[i][p]=new Mounted(models[part.Name],part);
                }
            }
            planned=list;displayed=tower;
        }

        public Mounted[] At(int rank)=>planned[rank];
    }

    internal sealed class CampaignRoomFrame
    {
        readonly Transform root;
        readonly MeshFilter[] geometry=new MeshFilter[CampaignArt.PiecesPerLiveBay];
        readonly MeshRenderer[] paint=new MeshRenderer[CampaignArt.PiecesPerLiveBay];
        public int ActiveParts {get; private set;}
        public CampaignRoomFrame(Transform parent)
        {
            root=new GameObject("Reused campaign room mount").transform;
            root.SetParent(parent,false);
            for(int i=0;i<geometry.Length;i++)
            {
                var child=new GameObject("Inert campaign slot",typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(root,false);
                geometry[i]=child.GetComponent<MeshFilter>();
                paint[i]=child.GetComponent<MeshRenderer>();
                paint[i].shadowCastingMode=ShadowCastingMode.Off;
                paint[i].receiveShadows=true;
                child.SetActive(false);
            }
            root.gameObject.SetActive(false);
        }
        public void Bind(CampaignArt.Mounted[] parts)
        {
            for(int i=0;i<geometry.Length;i++)
            {
                var t=geometry[i].transform;
                if(i>=parts.Length){t.gameObject.SetActive(false);continue;}
                var p=parts[i];var art=p.Source;
                geometry[i].sharedMesh=art.Geometry;
                paint[i].sharedMaterials=art.Paint;
                t.localPosition=art.Origin+p.Position;
                t.localRotation=art.Rotation;
                t.localScale=p.Scale;
                t.gameObject.SetActive(true);
            }
            ActiveParts=parts.Length;
            root.gameObject.SetActive(true);
        }
        public void Hide()
        {
            ActiveParts=0;
            root.gameObject.SetActive(false);
        }
    }
}

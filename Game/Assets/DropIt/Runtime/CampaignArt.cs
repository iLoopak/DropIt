using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DropIt
{
    public static class CampaignResourceKeys
    {
        public const string RoomDirectory="DropItJourneyRooms/";
        public const string DeepContactPack="DeepContactPair";
        public const string HomeLaundry="BB_Apartment",HomeDishes="BB_Bistro";
        public static bool ValidHomeContact(GameObject laundry,GameObject dishes)=>
            CampaignArt.HomeContact(laundry,dishes)!=null;
        public static bool ValidDeepContact(GameObject prefab)=>CampaignArt.DeepContact(prefab)!=null;
        public const string HotelService="HotelServicePair";
        public static bool ValidHotelContact(GameObject prefab)=>CampaignArt.HotelContact(prefab)!=null;
        public const string FossilPair="FossilContactPair";
        public static bool ValidFossilContact(GameObject kit)=>CampaignArt.CaveContact(kit,true)!=null;
        public const string CavePair="CaveContactPair";
        public static bool ValidCaveContact(GameObject kit)=>CampaignArt.CaveContact(kit)!=null;
        public const string ClericalPair="ClericalContactPair";
        public static bool ValidClericalContact(GameObject kit)=>CampaignArt.ClericalContact(kit)!=null;
        public const string GaragePair="GarageContactPair";
        public static bool ValidGarageContact(GameObject kit)=>CampaignArt.GarageContact(kit)!=null;
        public const string PlantService="PlantServicePair";
        public static bool ValidPlantContact(GameObject cases,GameObject pair)=>CampaignArt.PlantContact(cases,pair)!=null;
        public const string ArchiveCase="GarageBreakKit",ArchiveRack="ArchiveReturnRack";
        public static bool ValidArchiveContact(GameObject cases,GameObject rack)=>CampaignArt.ArchiveContact(cases,rack)!=null;
        public const string InfernalRoomPreviewPack=InfernalRoomPreviewPlan.Pack;
        public static bool ValidInfernalRoomPreview(GameObject model)=>CampaignArt.ValidInfernalRoomPreviewArt(model);
        public const string DecorPack="JourneyDominants",Board="BoardLink",Editing="MediaEdit";
        public static bool ValidMediaOffice(GameObject prefab,string name)=>
            (name==Board||name==Editing)&&MediaOfficeSkin.From(prefab,name==Board?
                CampaignOffice.Kind.BoardLink:CampaignOffice.Kind.MediaEdit)!=null;
        public static int DecorModelCount=>CampaignDecor.Count;
        public static bool IsDecorModel(string name)=>CampaignDecor.IsKnown(name);
    }

    // Campaign-only, opt-in. Assets are original inert prefabs/mesh references,
    // with no per-floor GameObjects and no instantiation as the washer falls.
    internal sealed partial class CampaignArt
    {
        public const int PiecesPerLiveBay=12;
        readonly Dictionary<string,Piece> models=new(StringComparer.Ordinal);
        Mounted[][] planned;
        TowerStack displayed;
        bool infernalOffice,verifyMounts;
        internal bool HasDecor {get; private set;}
        CampaignDecor.Swap[] substitutions;
        int observedDecor,observedRooms;
        MediaOfficeSkin board,editing;
        CampaignOffice.Kind[] offices;
        bool[] checkedOffice;
        internal bool HasMedia=>board!=null&&editing!=null;
        internal bool VerifiedOffice(int rank)=>checkedOffice!=null&&(uint)rank<checkedOffice.Length&&checkedOffice[rank];
        internal MediaOfficeSkin ForOffice(RoomShell shell)=>shell switch
        {RoomShell.Meeting=>board,RoomShell.Workbench=>editing,_=>null};
        internal MediaOfficeSkin OfficeAt(int rank)=>offices!=null&&(uint)rank<offices.Length&&offices[rank]!=CampaignOffice.Kind.None?
            ForOffice(displayed[rank].Shell):null;
        bool[] checkedIn;
        internal bool VerifiedMount(int rank)=>checkedIn!=null&&checkedIn[rank];
        internal readonly struct Mount
        {
            public readonly string Name;
            public readonly Vector3 Offset,Scale;
            public readonly float Yaw;
            public Mount(string name,float x=0,float y=0,float z=0,float sx=1,float sy=1,float sz=1,float yaw=0)
            {Name=name;Offset=new Vector3(x,y,z);Scale=new Vector3(sx,sy,sz);Yaw=yaw;}
            public Mount(in CampaignDecor.Swap swap):this(swap.Mesh,swap.X,swap.Y,swap.Z,swap.XY,swap.XY,swap.Depth,swap.Yaw){}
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
            public readonly Quaternion Rotation;
            public Mounted(Piece source,in Mount pose)
            {
                Source=source;Position=pose.Offset;Scale=Vector3.Scale(source.Scale,pose.Scale);
                Rotation=pose.Yaw==0?source.Rotation:Quaternion.AngleAxis(pose.Yaw,Vector3.up)*source.Rotation;
            }
        }

        static readonly string[] DeepShells={
            "DY_Ground","DY_Roots","DY_Cave","DY_Fossil","DY_Mantle","DY_Core"
        };

        public static CampaignArt Open(bool requireCurvedCore=false,bool requestDecor=false,bool verifyDecor=false)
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
            a.OpenInfernalRoomPreview();
            Debug.Log($"DROPIT CAMPAIGN room catalog {a.models.Count}; inert modules, {PiecesPerLiveBay} slots/live bay; side diorama={a.infernalOffice}");
            if(requestDecor)
            {
                // Stage in a separate dictionary: missing/partial art leaves
                // the entire base catalogue and route intact, not half-enabled.
                var kit=new CampaignArt();
                if(kit.Index(CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.DecorPack,"DV_")&&
                    kit.ValidDecor())
                {
                    foreach(var p in kit.models)a.models.Add(p.Key,p.Value);
                    a.HasDecor=true;
                    a.verifyMounts=verifyDecor;
                    if(requireCurvedCore)
                    {
                        a.TryArchiveRareSkin();
                        var meeting=MediaOfficeSkin.From(Resources.Load<GameObject>(
                            CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.Board),CampaignOffice.Kind.BoardLink);
                        var edit=MediaOfficeSkin.From(Resources.Load<GameObject>(
                            CampaignResourceKeys.RoomDirectory+CampaignResourceKeys.Editing),CampaignOffice.Kind.MediaEdit);
                        if(meeting!=null&&edit!=null){a.board=meeting;a.editing=edit;}
                        else Debug.LogWarning("DROPIT CAMPAIGN MEDIA unavailable: original offices retained.");
                    }
                }
                if(!a.HasDecor)Debug.LogWarning("DROPIT CAMPAIGN DECOR unavailable: base artwork retained unchanged.");
            }
            return a;
        }

        static bool Rear(Vector3 p)=>p.x>=-5.8f&&p.x<=5.8f&&p.y>=-.003f&&p.y<=5.30f&&p.z>=1.24f&&p.z<=2.75f;

        // Reject the entire optional kit before hiding any stock geometry.
        // Imported mesh axis conversion and local scale are included here.
        bool ValidDecor()
        {
            if(models.Count!=CampaignDecor.Count)return false;
            foreach(var item in CampaignDecor.Poses())
            {
                if(!item.Move.Active||!models.TryGetValue(item.Move.Mesh,out var src)||src.Origin.sqrMagnitude>1e-7f)return false;
                var m=new Mounted(src,new Mount(item.Move));
                var bounds=src.Geometry.bounds;
                if(!(m.Scale.x>0&&m.Scale.y>0&&m.Scale.z>0&&bounds.size.x>0&&bounds.size.y>0&&bounds.size.z>0))return false;
                var matrix=Matrix4x4.TRS(src.Origin+m.Position,m.Rotation,m.Scale);
                var a=bounds.min;var b=bounds.max;
                for(int n=0;n<8;n++)
                    if(!Rear(matrix.MultiplyPoint3x4(new Vector3((n&1)==0?a.x:b.x,(n&2)==0?a.y:b.y,(n&4)==0?a.z:b.z))))return false;
            }
            return true;
        }

        bool Index(string resource,string prefix)=>Index(Resources.Load<GameObject>(resource),prefix);
        bool Index(GameObject prefab,string prefix)
        {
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

        // Assemble actual reviewed modules before release, not padded demo
        // floors. Unused showcase fixtures and fake weak-seam cues stay out.
        public void Plan(TowerStack tower)
        {
            if(ReferenceEquals(displayed,tower))return;
            var layout=tower.Campaign??throw new InvalidOperationException("Not a campaign storey manifest");
            var list=new Mounted[layout.Count][];
            var chosen=HasDecor?new CampaignDecor.Swap[layout.Count]:null;
            if(chosen!=null)
                for(int i=0;i<layout.Ground;i++)
                {
                    var replacement=chosen[i]=CampaignDecor.Choose(tower,i,true);
                    if(replacement.Active)list[i]=new[]{new Mounted(models[replacement.Mesh],new Mount(replacement))};
                }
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
                    var selected=SelectPlant(tower.Seed,ordinal,out _,out bool mirror);
                    foreach(var m in selected)
                        mounts.Add(new Mount(m.Name,mirror?-m.Offset.x:m.Offset.x,m.Offset.y,m.Offset.z));
                }
                else if(InfernalRoomPreviewPlan.UsesPreview(layout,i,previewInfernalRoom))
                    PlanInfernalRoom(mounts);
                else
                {
                    int part=CampaignDecor.ExistingDeepShell(tower,i);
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
                    else
                    {
                        var replacement=chosen!=null?(chosen[i]=CampaignDecor.Choose(tower,i,true)):default;
                        mounts.Add(replacement.Active?new Mount(replacement):DeepPlacements[part][h&1]);
                    }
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
            planned=list;displayed=tower;substitutions=chosen;observedDecor=0;
            checkedIn=verifyMounts?new bool[layout.Count]:null;
            offices=HasMedia?CampaignOffice.Plan(tower):null;
            checkedOffice=verifyMounts&&HasMedia?new bool[offices.Length]:null;
            observedRooms=0;
            observedInfernalRoom=false;
        }

        internal void ReportOffice(int rank,StreamedRoom room,CampaignRoomFrame frame)
        {
            if(checkedOffice==null||rank>=checkedOffice.Length||ForOffice(displayed[rank].Shell)==null)return;
            var target=OfficeAt(rank);
            if(!room.CorrectOffice(target!=null)||frame.ActiveParts!=(target==null?0:2))
                throw new InvalidOperationException("Office skin not mounted or stock geometry not restored.");
            if(target==null)return;
            for(int i=0;i<2;i++)
                if(!frame.TrySample(i,out var mesh,out var min,out var max)||
                   mesh!=target.Stills[i].Source.Geometry||!Rear(min)||!Rear(max))
                    throw new InvalidOperationException("Office visual escaped certified rear socket.");
            checkedOffice[rank]=true;
            int bit=1<<(int)target.Kind;
            if((observedRooms&bit)!=0)return;
            observedRooms|=bit;
            Debug.Log($"DROPIT CAMPAIGN MEDIA MOUNT seed={displayed.Seed} storey={rank+1} {target.Kind} fixture=None");
        }

        internal Mesh VisualMesh(string name)=>models.TryGetValue(name,out var piece)?piece.Geometry:null;
        public Mounted[] At(int rank)=>planned[rank];
        internal string UpperOriginal(int rank)=>substitutions?[rank].OriginalUpper;

        // One native log per genuinely mounted mesh, not a count of the plan.
        // Used to inspect camera samples only in the opt-in A/B build.
        internal void ReportDecorBind(int rank,CampaignRoomFrame frame)
        {
            ObserveInfernalRoom(rank,frame);
            if(!verifyMounts||substitutions==null)return;
            var selected=substitutions[rank];
            if(!selected.Active)return;
            int bit=1<<(int)selected.Type;
            int slot=selected.OriginalUpper!=null?0:1;
            if(!frame.TrySample(slot,out var mesh,out var min,out var max)||mesh!=models[selected.Mesh].Geometry||
                !Rear(min)||!Rear(max))
                throw new InvalidOperationException($"Mounted campaign décor out of certified envelope: {selected.Mesh}.");
            checkedIn[rank]=true;
            if((observedDecor&bit)!=0)return;
            observedDecor|=bit;
            Debug.Log($"DROPIT CAMPAIGN DECOR MOUNT seed={displayed.Seed} storey={rank+1} {selected.Mesh} {min:F3}..{max:F3}");
        }
    }

    internal sealed partial class CampaignRoomFrame
    {
        readonly Transform root,shellHeight;
        readonly MeshFilter[] geometry=new MeshFilter[CampaignArt.PiecesPerLiveBay];
        readonly MeshRenderer[] paint=new MeshRenderer[CampaignArt.PiecesPerLiveBay];
        public int ActiveParts {get; private set;}
        bool excursionHidden,excursionWasActive;
        public CampaignRoomFrame(Transform parent)
        {
            root=new GameObject("Reused campaign room mount").transform;
            root.SetParent(parent,false);
            shellHeight=new GameObject("Bedrock roof fit").transform;
            shellHeight.SetParent(root,false);
            for(int i=0;i<geometry.Length;i++)
            {
                var child=new GameObject("Inert campaign slot",typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(i==0?shellHeight:root,false);
                geometry[i]=child.GetComponent<MeshFilter>();
                paint[i]=child.GetComponent<MeshRenderer>();
                paint[i].shadowCastingMode=ShadowCastingMode.Off;
                paint[i].receiveShadows=true;
                child.SetActive(false);
            }
            root.gameObject.SetActive(false);
        }
        public void Bind(CampaignArt.Mounted[] parts,double bayHeight=Fall.Spacing)
        {
            excursionHidden=false;
            RestoreSeaStock();
            // The authored mantle shell spans 5.35 m between a bed and the underside
            // of the 0.65 m ceiling. Only that shell scales in WORLD-up, independent
            // of FBX import rotation. Vents and other mounted details keep their size.
            shellHeight.localScale=new Vector3(1,(float)((bayHeight-.65)/(Fall.Spacing-.65)),1);
            for(int i=0;i<geometry.Length;i++)
            {
                var t=geometry[i].transform;
                if(i>=parts.Length){t.gameObject.SetActive(false);continue;}
                var p=parts[i];var art=p.Source;
                geometry[i].sharedMesh=art.Geometry;
                paint[i].sharedMaterials=art.Paint;
                t.localPosition=art.Origin+p.Position;
                t.localRotation=p.Rotation;
                t.localScale=p.Scale;
                t.gameObject.SetActive(true);
            }
            ActiveParts=parts.Length;
            root.gameObject.SetActive(true);
        }
        internal MeshFilter LiveVisual(Mesh ownedMesh)
        {
            if(!ownedMesh)return null;
            for(int i=0;i<ActiveParts;i++)
                if(geometry[i].sharedMesh==ownedMesh&&paint[i].enabled&&paint[i].gameObject.activeInHierarchy)return geometry[i];
            return null;
        }
        internal bool TrySample(int slot,out Mesh mesh,out Vector3 min,out Vector3 max)
        {
            mesh=null;min=max=Vector3.zero;
            if((uint)slot>=ActiveParts||!root.gameObject.activeInHierarchy||!paint[slot].enabled||!paint[slot].gameObject.activeInHierarchy)return false;
            mesh=geometry[slot].sharedMesh;
            min=paint[slot].bounds.min-root.position;
            max=paint[slot].bounds.max-root.position;
            return mesh;
        }
        internal void ExcursionVisible(bool show)
        {
            if(!show)
            {
                if(!excursionHidden){excursionWasActive=root.gameObject.activeSelf;excursionHidden=true;}
                if(root.gameObject.activeSelf)root.gameObject.SetActive(false);
            }
            else if(show&&excursionHidden){excursionHidden=false;root.gameObject.SetActive(excursionWasActive);}
        }
        public void Hide()
        {
            excursionHidden=false;
            RestoreSeaStock();
            ActiveParts=0;
            root.gameObject.SetActive(false);
        }
    }
}

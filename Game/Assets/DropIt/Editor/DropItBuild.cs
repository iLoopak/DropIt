using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DropIt;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// Use the FBX as a nested prefab. Material overrides and scene bindings therefore
// retain their GUIDs through a Blender re-export; no scene mesh is baked by hand.
public static partial class DropItBuild
{
    const string Root="Assets/DropIt/";
    const string Art=Root+"Art/Wave0/";
    const string Art06=Root+"Art/Wave06/";
    const string ArtExec=Root+"Art/Wave07Executive/";
    const string ArtOffice=Root+"Art/Wave07Office/";
    const string ArtBistro=Root+"Art/Wave07Bistro/";
    const string ArtApartment=Root+"Art/Wave07Apartment/";
    const string ArtBelowDeck=Root+"Art/BelowDeck/";
    const string Out=Root+"Generated/";
    const string ReviewOut=Out+"Resources/"+BelowDeckPrefabCheck.ResourceDirectory;
    const string ScenePath=Root+"Scenes/Wave0.unity";
    [Serializable] sealed class Swatch { public string name="",hex=""; public float smoothness=0,metallic=0; }
    [Serializable] sealed class Palette { public Swatch[] materials=Array.Empty<Swatch>(); }

    static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("DROPIT: "+message);
    }

    static void Pipeline()
    {
        Directory.CreateDirectory(Out);
        Directory.CreateDirectory(Out+"Paint");
        Directory.CreateDirectory(Root+"Scenes");
        AssetDatabase.Refresh();
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Out+"Cutaway.asset");
        if(!renderer)
        {
            renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer,Out+"Cutaway.asset");
        }
        var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Out+"DropItURP.asset");
        if(!urp)
        {
            urp=UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(urp,Out+"DropItURP.asset");
        }
        urp.msaaSampleCount=4;
        urp.shadowCascadeCount=1;
        urp.shadowDistance=45;
        urp.mainLightShadowmapResolution=4096;
        urp.shadowDepthBias=.35f;
        urp.shadowNormalBias=.32f;
        urp.supportsHDR=false;
        var props=new SerializedObject(urp);
        props.FindProperty("m_SoftShadowsSupported").boolValue=true;
        props.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);
        GraphicsSettings.defaultRenderPipeline=urp;
        QualitySettings.renderPipeline=urp;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.companyName="Drop It";
        PlayerSettings.productName="DropIt";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"cz.dropit.wavezero");
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.usePlayerLog=true;
    }
    static Material Paint(string label,string hex,float smoothness=0,float metallic=0,bool lit=true,string output=null)
    {
        var path=(output??Out+"Paint/")+label+".mat";
        var shader=Shader.Find("Universal Render Pipeline/"+(lit?"Lit":"Unlit"));
        Check(shader!=null,"missing URP shader: "+label);
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(shader);
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.shader=shader;
        mat.name=label;
        Check(ColorUtility.TryParseHtmlString(hex,out var color),"invalid hex: "+hex);
        mat.SetColor("_BaseColor",color);
        if(lit)
        {
            mat.SetFloat("_Smoothness",smoothness);
            mat.SetFloat("_Metallic",metallic);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }
    static GameObject Bind(string name,Dictionary<string,Material> palette,string folder=Art,string source=null,string output=null)
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(folder+(source??name)+".fbx");
        Check(model!=null,"missing Blender FBX: "+folder+(source??name));
        var wrapper=new GameObject(name+" Rig");
        try
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(model,wrapper.transform);
            // The FBX +Z/Y-up exporter is rotated by Unity's right-to-left-handed
            // conversion. Correct all four nested rigs alike, never mirror meshes.
            instance.transform.localRotation=Quaternion.Euler(0,180,0)*instance.transform.localRotation;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            foreach(var r in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    Check(slots[i]!=null && palette.ContainsKey(slots[i].name),
                        name+"/"+r.name+" unexpected material: "+(slots[i]?slots[i].name:"<empty>"));
                    slots[i]=palette[slots[i].name];
                }
                r.sharedMaterials=slots;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            return PrefabUtility.SaveAsPrefabAsset(wrapper,(output??Out)+name+".prefab");
        }
        finally { Object.DestroyImmediate(wrapper); }
    }

    static void Inventory(GameObject src)
    {
        var obj=Object.Instantiate(src);
        try
        {
            foreach(var r in obj.GetComponentsInChildren<MeshRenderer>(true))
            {
                Check(r.sharedMaterials.All(m=>m&&m.shader.name=="Universal Render Pipeline/Lit" &&
                    AssetDatabase.GetAssetPath(m).StartsWith(Out+"Paint/")),r.name+" lost a URP material");
                var f=r.GetComponent<MeshFilter>();
                Check(f && f.sharedMesh && f.sharedMesh.vertexCount>0, r.name+" lost mesh");
                var mesh=f.sharedMesh;
                Check(mesh.HasVertexAttribute(VertexAttribute.Normal),r.name+" missing normals");
                var tr=r.transform;
                Debug.Log($"DROPIT MESH {r.name} pivot={tr.position:F4} bounds={r.bounds.min:F4}..{r.bounds.max:F4} slots={r.sharedMaterials.Length}");
                // Read-only mesh data works with Read/Write disabled in Player.
                using(var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh))
                using(var normals=new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount,Unity.Collections.Allocator.Temp))
                {
                    data[0].GetNormals(normals);
                    for(int i=0;i<normals.Length;i++)
                        Check(Mathf.Abs(normals[i].sqrMagnitude-1)<.01f,"invalid normals: "+r.name);
                }
            }
            Transform Part(string n)=>obj.GetComponentsInChildren<Transform>(true).Single(t=>t.name==n);
            Bounds B(string n)=>Part(n).GetComponent<MeshRenderer>().bounds;
            void Near(Vector3 a,Vector3 b,float tol,string reason)
                =>Check((a-b).magnitude<tol,reason+" got "+a.ToString("F4")+" vs "+b.ToString("F4"));
            if(src.name.StartsWith("Washer"))
            {
                var b=B("Washer_Body");
                Check(Math.Abs(b.size.x-2)<.01f && Math.Abs(b.size.y-2.1f)<.01f,"wrong washer units");
                Near(Part("Washer_Door").position,new Vector3(-.676f,-.127f,-.844f),.03f,"hatch hinge");
                Near(Part("Sock").position,new Vector3(-.267f,-.636f,-.943f),.03f,"sock anchor");
                Check(B("Washer_Door").center.z<-.75f,"hatch not facing camera");
            }
            if(src.name.StartsWith("Slab"))
            {
                var intact=B("Slab_Intact");
                Near(intact.size,new Vector3(2.4f,.65f,4.2f),.011f,"slab dimensions");
                var shards=B("Slab_Shard_00");
                for(int i=0;i<7;i++)
                {
                    var p=Part("Slab_Shard_"+i.ToString("00"));
                    var bounds=p.GetComponent<MeshRenderer>().bounds;
                    Check(bounds.Contains(p.position),"shard pivot outside: "+p.name);
                    shards.Encapsulate(bounds);
                }
                Near(shards.min,intact.min,.025f,"fracture min");
                Near(shards.max,intact.max,.025f,"fracture max");
                Check(B("Slab_Seam").min.z< -1.35f && B("Slab_Seam").max.y>=0f,"seam must face camera");
            }
            if(src.name.StartsWith("Penthouse"))
            {
                var b=B("Office_Back");
                Check(Math.Abs(b.size.x-12)<.025f&&b.max.y<=5.38f&&b.min.y>=-.025f&&b.max.z<=2.88f,
                    "penthouse does not fit the cutaway envelope");
                Check(B("Office_Chair").min.z>1.17f,"executive chair crosses swept body depth");
                Check(B("Office_Plant").min.x>3.64f&&B("Office_Cabinet").max.x< -3.64f,
                    "penthouse furniture is in a drop lane");
            }
            if(src.name.Contains("Fixture Rig"))
            {
                var t=B("Fixture_Top");var p=B("Fixture_Base");
                Check(Math.Abs(t.max.y-Fall.Desk)<.025f&&p.min.y>-.025f&&
                    t.size.x<2.10f&&t.size.z<1.46f,"fixture must fit the authored sweep: "+src.name);
            }
            if(new[]{"ExecutiveKit","Workbench","Dispatch","Meeting","CopyRoom","HotelRoom","HotelTwin","Bistro","Breakfast"}
                .Any(n=>src.name==n+" Rig"))
            {
                var box=new Bounds();
                bool first=true;
                foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())
                {
                    if(first){box=renderer.bounds;first=false;}else box.Encapsulate(renderer.bounds);
                }
                Check(!first&&box.min.x>=-6.03f&&box.max.x<=6.03f&&box.min.y>=-.025f&&box.max.y<=5.4f&&
                    box.min.z>=-1.42f&&box.max.z<=2.90f,"shell outside bay envelope: "+src.name);
            }
            if(src.name=="HotelRoom"||src.name=="HotelRoom Rig")
            {
                var layoutB=new Bounds[HotelGuestSockets.Count];
                for(int i=0;i<layoutB.Length;i++)
                {
                    string name=HotelGuestSockets.PartName(i);
                    var box=B(name);
                    box.center+=Vector3.right*(HotelGuestSockets.Alternate(i)-Part(name).position.x);
                    Check(box.min.x>=-5.62f&&box.max.x<=5.62f&&box.min.y>=-.008f&&box.max.y<=5.07f&&
                        box.min.z>=1.17f&&box.max.z<=2.85f,name+" leaves its safe rear sockets in hotel B");
                    for(int j=0;j<i;j++)
                        Check(!box.Intersects(layoutB[j]),name+" collides with "+HotelGuestSockets.PartName(j)+" in hotel B");
                    layoutB[i]=box;
                }
                Debug.Log("DROPIT HOTEL INVENTORY alternate rear sockets verified");
            }
            if(src.name=="Apartment"||src.name=="Apartment Rig")
            {
                Check(!obj.GetComponentsInChildren<Collider>(true).Any(),"apartment décor cannot enter the physical sweep");
                Check(obj.GetComponentsInChildren<MeshRenderer>(true).Length==ApartmentSockets.PartCount+1,
                    "apartment needs one shell and six individually movable named meshes");
                var shell=B(ApartmentSockets.Back);
                Near(shell.min,new Vector3(-6,0,-1.35f),.015f,"apartment front posts drifted");
                Near(shell.max,new Vector3(6,5.35f,2.85f),.015f,"apartment rear wall drifted");
                for(int layout=0;layout<ApartmentSockets.LayoutCount;layout++)
                {
                    var boxes=new Bounds[ApartmentSockets.PartCount];
                    for(int i=0;i<boxes.Length;i++)
                    {
                        string name=ApartmentSockets.PartName(i);
                        var (x,y,z)=ApartmentSockets.Position(layout,i);
                        var home=new Vector3(x,y,z);
                        var b=B(name);
                        var origin=Part(name).position;
                        if(layout==0)Near(origin,home,.012f,name+" default pivot");
                        // The room root has identity TRS here. Translate the
                        // actual imported bounds, not a fictional collision box.
                        b.center+=home-origin;
                        Check(b.min.x>=-5.62f&&b.max.x<=5.62f&&b.min.y>=-.008f&&b.max.y<=5.07f&&
                            b.min.z>=1.17f&&b.max.z<=2.745f,name+" left its cosmetic room zone for layout "+layout);
                        if(i<4)Check(Mathf.Abs(b.min.y)<.008f,name+" feet no longer meet the floor");
                        for(int j=0;j<i;j++)
                            Check(!b.Intersects(boxes[j]),name+" overlaps "+ApartmentSockets.PartName(j)+" in layout "+layout);
                        boxes[i]=b;
                    }
                }
                Debug.Log($"DROPIT APARTMENT INVENTORY {ApartmentSockets.LayoutCount} layouts; 7 pivots; static meshes, no colliders");
            }
            if(src.name.StartsWith("Desk")||src.name.StartsWith("BoardDesk"))
            {
                foreach(string side in new[]{"Left","Right"})
                {
                    var hinge=Part("Desk_"+side);
                    var leg=Part("Desk_Leg"+side);
                    Check(Mathf.Abs(B(hinge.name).max.y-1.15f)<.03f,"tabletop height");
                    Check(leg.position.y>.8f && hinge.position.y>.95f,"missing desk pivots");
                }
            }
        }
        finally { Object.DestroyImmediate(obj); }
    }
    static Dictionary<string,Material> PaletteFromArt(string folder=Art)
    {
        var path=folder+"palette.json";
        Check(File.Exists(path),"missing material palette: "+path);
        var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(path));
        return palette.materials.ToDictionary(p=>p.name,p=>Paint(p.name,p.hex,p.smoothness,p.metallic));
    }
    static void ExecutiveRooms(DropGame game)
    {
        var paint=PaletteFromArt(Art06);
        var penthouse=Bind("Penthouse",paint,Art06,
            File.Exists(Art06+"Executive.fbx")?"Executive":"Penthouse");
        var desk=Bind("BoardDesk",paint,Art06,
            File.Exists(Art06+"ExecutiveDesk.fbx")?"ExecutiveDesk":"BoardDesk");
        Inventory(penthouse); Inventory(desk);
        if(game)
        {
            game.penthouse=penthouse;
            game.boardDesk=desk;
        }
    }
    static void StackRooms(DropGame game)
    {
        var palette=PaletteFromArt();
        foreach(var folder in new[]{Art06,ArtExec,ArtOffice,ArtBistro,ArtApartment})
        {
            if(!File.Exists(folder+"palette.json"))continue;
            foreach(var pair in PaletteFromArt(folder))palette[pair.Key]=pair.Value;
        }
        var entries=new[]
        {
            (RoomShell.ExecutiveKit,ArtExec,"ExecutiveKit"),
            (RoomShell.Workbench,ArtOffice,"Workbench"),(RoomShell.Dispatch,ArtOffice,"Dispatch"),
            (RoomShell.Meeting,ArtOffice,"Meeting"),(RoomShell.CopyRoom,ArtOffice,"CopyRoom"),
            (RoomShell.HotelRoom,ArtExec,"HotelRoom"),(RoomShell.HotelTwin,ArtExec,"HotelTwin"),
            (RoomShell.Bistro,ArtBistro,"Bistro"),(RoomShell.Breakfast,ArtBistro,"Breakfast"),
            (RoomShell.Apartment,ArtApartment,"Apartment"),
        };
        var rooms=new GameObject[Enum.GetValues(typeof(RoomShell)).Length];
        foreach(var e in entries)
        {
            if(!File.Exists(e.Item2+e.Item3+".fbx"))continue;
            var shell=Bind(e.Item3,palette,e.Item2);
            Inventory(shell);
            rooms[(int)e.Item1]=shell;
        }
        GameObject Fixture(string name,string folder)
        {
            if(!File.Exists(folder+name+".fbx"))return null;
            var prefab=Bind(name,palette,folder);
            Inventory(prefab);
            return prefab;
        }
        var conference=Fixture("ConferenceFixture",ArtOffice);
        var bistro=Fixture("BistroFixture",ArtBistro);
        if(game)
        {
            Check(conference!=null,"Missing ConferenceFixture for current stack recipes.");
            foreach(var mandatory in new[]{RoomShell.Workbench,RoomShell.Dispatch,RoomShell.Meeting,RoomShell.CopyRoom})
                Check(rooms[(int)mandatory]!=null,"Missing authored room "+mandatory);
            game.authoredRooms=rooms;
            game.conferenceFixture=conference;game.bistroFixture=bistro;
            Debug.Log("DROPIT ROOM CATALOG "+string.Join(", ",entries.Where(e=>rooms[(int)e.Item1]).Select(e=>e.Item3)));
        }
    }
    static void BelowDeckArtwork()
    {
        if(!File.Exists(ArtBelowDeck+"BelowDeck.fbx"))return;
        if(!Directory.Exists(ReviewOut)){Directory.CreateDirectory(ReviewOut);AssetDatabase.Refresh();}
        var shell=Bind("BelowDeck",PaletteFromArt(ArtBelowDeck),ArtBelowDeck,output:ReviewOut);
        Inventory(shell);
        var instance=Object.Instantiate(shell);
        try
        {
            int swatches=BelowDeckPrefabCheck.Inventory(instance,true);
            Debug.Log($"DROPIT BELOW DECK IMPORT PASS modules={BelowDeckCatalog.Modules.Count} swatches={swatches}");
        }
        finally { Object.DestroyImmediate(instance); }
        Paint("BelowDeckDisplayConcrete","#938B7B",.16f,0,output:ReviewOut);
    }
    public static void Warm()
    {
        Pipeline();
        var paint=PaletteFromArt();
        foreach(string name in new[]{"Washer","Office","Slab","Desk"})
            if(File.Exists(Art+name+".fbx"))Inventory(Bind(name,paint));
        if(File.Exists(Art06+"palette.json"))ExecutiveRooms(null);
        if(Directory.Exists(ArtOffice))StackRooms(null);
        BelowDeckArtwork();
        CampaignArtwork();
        AssetDatabase.SaveAssets();
        Debug.Log("DROPIT WARM PASS");
    }
    public static void Prepare()
    {
        Pipeline();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var paint=PaletteFromArt();
        var game=new GameObject("DROP IT!").AddComponent<DropGame>();
        game.washer=Bind("Washer",paint);
        game.slab=Bind("Slab",paint);
        game.office=Bind("Office",paint);
        game.desk=Bind("Desk",paint);
        foreach(var prefab in new[]{game.washer,game.slab,game.office,game.desk})Inventory(prefab);
        ExecutiveRooms(game);
        StackRooms(game);
        BelowDeckArtwork();
        CampaignArtwork();
        game.cream=Paint("RibbonCream","#FFF4DC",lit:false);
        game.orange=Paint("RibbonOrange","#FF6008",lit:false);

        var camera=new GameObject("Miniature").AddComponent<Camera>();
        camera.tag="MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        camera.orthographic=true;
        camera.orthographicSize=8.76f;
        camera.nearClipPlane=.1f;
        camera.farClipPlane=65;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color32(9,36,239,255);
        camera.allowHDR=false;
        camera.allowMSAA=true;
        camera.transform.rotation=Quaternion.Euler(4,-9,0);
        camera.transform.position=Vector3.up*1.63f-camera.transform.forward*34;
        game.lens=camera;
        var key=new GameObject("Key • warm window").AddComponent<Light>();
        key.type=LightType.Directional;
        key.transform.rotation=Quaternion.Euler(43,31,0);
        key.color=new Color(1f,.945f,.865f);
        key.intensity=1.14f;
        key.shadows=LightShadows.Soft;
        key.shadowStrength=.66f;
        var fill=new GameObject("Fill • neutral").AddComponent<Light>();
        fill.type=LightType.Directional;
        fill.transform.rotation=Quaternion.Euler(26,-56,0);
        fill.intensity=.39f;
        fill.color=Color.white;
        RenderSettings.skybox=null;
        RenderSettings.sun=key;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.65f,.7f,.79f);
        RenderSettings.ambientEquatorColor=new Color(.54f,.56f,.6f);
        RenderSettings.ambientGroundColor=new Color(.40f,.35f,.31f);
        EditorSceneManager.MarkSceneDirty(scene);
        Check(EditorSceneManager.SaveScene(scene,ScenePath),"save scene");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("DROPIT PREPARE PASS");
    }
    // The smoke test runs without Bind/Prepare between import and comparison:
    // generated references cannot be silently fixed up by the authoring step.
    static string Snapshot()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var game=GameObject.Find("DROP IT!").GetComponent<DropGame>();
        Check(game && game.washer && game.slab && game.desk && game.office && game.penthouse && game.boardDesk,"scene binding");
        Inventory(game.washer);
        string ID(Object a)
        {
            Check(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a,out string guid,out long id),"not persistent: "+a.name);
            return guid+":"+id;
        }
        var result=new List<string>{ID(game.washer),ID(game.slab),ID(game.office),ID(game.desk),ID(game.penthouse),ID(game.boardDesk)};
        foreach(var renderer in game.washer.GetComponentsInChildren<MeshRenderer>(true))
        {
            result.Add(renderer.name+" "+ID(renderer.GetComponent<MeshFilter>().sharedMesh));
            result.AddRange(renderer.sharedMaterials.Select(ID));
        }
        foreach(double x in new[]{0,2.4,-2.4})
        {
            var sim=new Fall();
            sim.Aim(x); sim.Release(); sim.Tick(12);
            Check(sim.State==Fall.Phase.Stopped && sim.Count==3 &&
                  sim.OpenMask==(x==0?1:3) && sim.StopFloor==(x==0?1:2),"post-import route "+x);
            result.Add(sim.StopFloor+":"+sim.OpenMask+":"+sim.Events[2].Energy.ToString("F4"));
        }
        return string.Join(";",result);
    }
    public static void Reimport()
    {
        string src=Path.GetFullPath("../Proof/Reexport/Washer.fbx");
        Check(File.Exists(src),"export Washer.fbx to ../Proof/Reexport first");
        string before=Snapshot();
        var fbx=Art+"Washer.fbx";
        File.Copy(src,fbx,true);
        AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        Check(before==Snapshot(),"reimport changed material, mesh, prefab, or route");
        Debug.Log("DROPIT REIMPORT PASS original prefab and mesh IDs, slots and 3 trajectories preserved");
        BuildCurrent();
    }
    public static void Build() { Prepare(); BuildCurrent(); }
    static void BuildCurrent()
    {
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{ScenePath},
            target=BuildTarget.StandaloneOSX,
            locationPathName="Build/DropIt.app",
            options=BuildOptions.None
        });
        Check(result.summary.result==BuildResult.Succeeded,"player build failed");
        Debug.Log($"DROPIT BUILD PASS Unity={Application.unityVersion} size={result.summary.totalSize}");
    }
}

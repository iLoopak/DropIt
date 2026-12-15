"""Bake original depth bands and camera-locked proof compositions in Blender 4.5.

    Blender -b --factory-startup --threads 2 --python-exit-code 1 \
      -P ArtSource/JourneyBackdrops/bake_journey.py -- --proof

No outputs under Game/ or runtime. Proof needs the committed foreground
references listed in README, but the art-only bake is self contained.
"""
from pathlib import Path
import bpy
import hashlib
import json
import math
import sys
from mathutils import Matrix, Vector as V

HERE = Path(__file__).resolve().parent
BASE = HERE.parents[1]
OUT = HERE / "Plates"
PROOF = BASE / "Proof"
REFERENCE = BASE / "Reference/ArtSource"
OUT.mkdir(exist_ok=True)
PROOF.mkdir(exist_ok=True)
sys.path.insert(0,str(HERE))
from plates import MOODS, MOTION, PIXELS, STAGE_SETS, WIDTH, HEIGHT

WARM = "--warm-study" in sys.argv
DEEP = "--deep-study" in sys.argv
if DEEP:
    from deep_plates import MOODS, MOTION
    MOODS={k:MOODS[k] for k in ("Cavern","Deep")}
    OUT=HERE/"DeepPlates"
    OUT.mkdir(parents=True,exist_ok=True)
    PIXELS=(768,504)
if WARM:
    from warm_midtown import draw as draw_warm
    MOODS = {"WarmMidtown": draw_warm}
    MOTION = {"WarmMidtown": MOTION["Midtown"]}
    OUT=HERE/"Optional/WarmMidtown"
    OUT.mkdir(parents=True,exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0


def rgba(c):
    v=[int(c[i:i+2],16)/255 for i in (1,3,5)]
    return tuple(x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in v)+(1.,)

def settings(s, transparent=False):
    s.render.engine="CYCLES"
    s.cycles.samples=20 if transparent else 12
    s.cycles.use_denoising=not transparent
    s.cycles.transparent_max_bounces=40
    s.view_settings.view_transform="Standard"
    s.render.resolution_percentage=100
    s.render.image_settings.file_format="PNG"
    s.render.image_settings.color_mode="RGBA" if transparent else "RGB"
    s.render.image_settings.color_depth="8"
    s.render.image_settings.compression=73
    s.render.film_transparent=transparent
    s.render.filter_size=1.6
    s.render.dither_intensity=.10
    s.unit_settings.system="METRIC"

def collection(s,label):
    c=bpy.data.collections.new(label)
    s.collection.children.link(c)
    return c

def emitting(name, transparency=False, cam_only=False):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    ns=m.node_tree.nodes; ls=m.node_tree.links;ns.clear()
    public=ns.new("ShaderNodeEmission")
    cut=None
    dest=ns.new("ShaderNodeOutputMaterial")
    if transparency or cam_only:
        mix=ns.new("ShaderNodeMixShader")
        ls.new(ns.new("ShaderNodeBsdfTransparent").outputs[0],mix.inputs[1])
        ls.new(public.outputs[0],mix.inputs[2])
        ls.new(mix.outputs[0],dest.inputs[0])
        if cam_only:
            cut=ns.new("ShaderNodeMath");cut.operation="MULTIPLY"
            light=ns.new("ShaderNodeLightPath")
            ls.new(light.outputs["Is Camera Ray"],cut.inputs[0])
            ls.new(cut.outputs[0],mix.inputs[0])
            a=cut.inputs[1];a.default_value=1
        else:a=mix.inputs[0]
    else:
        ls.new(public.outputs[0],dest.inputs[0])
        a=None
    return m,public.inputs["Color"],a

def mesh_ink(label,c,shapes):
    groups=([],[])
    # Lay polygons in order just as layers of cut paper. Use batched meshes
    # rather than making thousands of objects.
    for i,shape in enumerate(shapes):
        groups[shape.opacity < 1].append((i,shape))
    for ink_group,entries in enumerate(groups):
        if not entries:continue
        vs=[]; ps=[]; inks=[]; material,to_color,to_alpha=emitting(label+str(ink_group),bool(ink_group))
        ns=material.node_tree.nodes
        ls=material.node_tree.links
        attrs=ns.new("ShaderNodeVertexColor");attrs.layer_name="Ink"
        ls.new(attrs.outputs["Color"],to_color)
        if to_alpha:ls.new(attrs.outputs["Alpha"],to_alpha)
        for i,shape in entries:
            pts=shape.points
            ps.append(tuple(range(len(vs),len(vs)+len(pts))))
            vs.extend((x,-i*.0012,z) for x,z in pts)
            inks.extend((*rgba(h)[:3],shape.opacity) for h in shape.inks)
        mesh=bpy.data.meshes.new(label+str(ink_group))
        mesh.from_pydata(vs,[],ps);mesh.update()
        col=mesh.color_attributes.new(name="Ink",type="FLOAT_COLOR",domain="CORNER")
        for j,d in enumerate(col.data):d.color=inks[j]
        mesh.materials.append(material)
        o=bpy.data.objects.new(label+(" / glaze" if ink_group else " / forms"),mesh)
        c.objects.link(o)

def camera(s,name,target=(0,0,0),az=0,el=0,half=HEIGHT/2,aspect=WIDTH/HEIGHT,distance=11):
    d=bpy.data.cameras.new(name);d.type="ORTHO";d.ortho_scale=2*half*aspect;d.clip_end=90
    o=bpy.data.objects.new(name,d);s.collection.objects.link(o)
    a,e=map(math.radians,(az,el))
    delta=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    o.location=V(target)+delta*distance
    o.rotation_euler=(-delta).to_track_quat("-Z","Y").to_euler()
    s.camera=o
    return o

def save_render(s,f):
    s.render.filepath=str(f)
    bpy.ops.render.render(write_still=True,scene=s.name)

# Narrow source-only rebuild of the distant visual Archive shelves. Same
# original atlas camera and 1024×672 resources, no current game file edits.
if "--archive-far" in sys.argv:
    from plates import under
    out=HERE/"Optional/ArchiveRead"
    out.mkdir(parents=True,exist_ok=True)
    scene=bpy.data.scenes.new("Archive · distant shelf tiers")
    settings(scene,True)
    scene.render.resolution_x,scene.render.resolution_y=(1024,672)
    camera(scene,"Camera · same atlas registration")
    mesh_ink("Archive / Far",collection(scene,"Far"),under(True)[1])
    save_render(scene,out/"Archive-Far.png")
    print("PASS: only the Archive far study was baked; no gameplay or resource files written.")
    sys.exit(0)


def pack_images():
    atlas = {}
    manifest = {}
    all_layers = {}
    pixel_budget = 1_700_000
    for mood,draw in MOODS.items():
        scene=bpy.data.scenes.new(mood+" · Bake plates")
        settings(scene,True)
        scene.render.resolution_x,scene.render.resolution_y=PIXELS
        camera(scene,"Camera · camera-coordinate plates")
        layers = {}
        shapes = draw()
        all_layers[mood]=layers
        manifest[mood]={"layers":{},"motion":MOTION[mood]}
        for section,ss in zip(STAGE_SETS,shapes):
            layers[section]=collection(scene,section)
            mesh_ink(mood+" / "+section,layers[section],ss)
            layers[section].hide_render=True
        for section,c in layers.items():
            c.hide_render=False
            f=OUT/(mood+"-"+section+".png")
            if "--reuse-plates" not in sys.argv:save_render(scene,f)
            elif not f.is_file():raise FileNotFoundError(f)
            image=bpy.data.images.load(str(f),check_existing=True)
            image.alpha_mode="STRAIGHT"
            assert tuple(image.size)==PIXELS and image.channels==4, (mood,section,image.size)
            image.pack()
            image.filepath=("//"+f.name) if WARM or DEEP else ("//Plates/"+f.name)
            atlas[(mood,section)]=image
            c.hide_render=True
            manifest[mood]["layers"][section]={"file":f.name,"sha256":hashlib.sha256(f.read_bytes()).hexdigest(),
                   "bytes":f.stat().st_size,"polygons":len(shapes[STAGE_SETS.index(section)])}
            p=image.pixels[:]
            if section=="Base":assert min(p[3::4])>.995, f"{f.name} has an alpha hole"
            else:
                assert min(p[3::4])<.001 and max(p[3::4])>.99, f"{f.name} no useful opacity range"
        for c in layers.values():c.hide_render=False
    actual=sum(q["bytes"] for m in manifest.values() for q in m["layers"].values())
    assert actual<=pixel_budget, (actual,pixel_budget)
    return atlas,manifest,actual


def original_objects(path,names):
    with bpy.data.libraries.load(str(path),link=False) as (available,batch):
        names=list(names(available.objects) if callable(names) else names)
        assert names and all(k in available.objects for k in names),(path,names)
        batch.objects=list(names)
    return dict(zip(names,batch.objects))

def copy_object(c,o,x=0,z=0,arm=None):
    if arm is None:arm=Matrix.Identity(3)
    p=o.copy();p.name="Preview · "+o.name
    c.objects.link(p)
    p.parent=None
    p.location=V((x,0,z))+arm@o.location
    p.rotation_mode="XYZ"
    p.rotation_euler=(arm@o.rotation_euler.to_matrix()).to_euler()
    p.hide_viewport=False;p.hide_render=False
    return p

def paint_material(mood,color):
    name="Comparison shell · "+mood
    m=bpy.data.materials.get(name)
    if m is None:
        m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=rgba(color)
        bsdf=m.node_tree.nodes["Principled BSDF"]
        bsdf.inputs["Base Color"].default_value=m.diffuse_color
        bsdf.inputs["Roughness"].default_value=.84
    return m

def basic_box(c,p,size,name,material,bevel=.015):
    x,y,z=(v/2 for v in size)
    pts=[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
    faces=[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    m=bpy.data.meshes.new(name);m.from_pydata(pts,[],faces);m.update();m.materials.append(material)
    o=bpy.data.objects.new(name,m);c.objects.link(o);o.location=p
    if bevel:
        b=o.modifiers.new("Finish radius","BEVEL");b.width=bevel;b.segments=2
    return o

def comparator_utility(c,z,archive):
    # Neutral reference mock. Intentionally not the independent garage
    # gameplay asset or archive floor; generic scale brackets for the picture.
    shell=paint_material("mortar","#c8ba9e" if archive else "#c5b7a5")
    band=paint_material("scuffed jade","#8a998e")
    recess=paint_material("field","#aaa18c")
    for x in (-5.85,5.85):
        basic_box(c,(x,-.3,z+2.70),(.31,2.38,5.20),"Scale: jamb",shell,.03)
        basic_box(c,(x,-.64,z+.67),(.35,1.31,1.20),"Scale: base protection",band,.031)
    basic_box(c,(0,1.90,z+2.67),(11.95,.28,5.19),"Scale: rear plane",shell,.026)
    basic_box(c,(0,1.71,z+.67),(11.22,.13,1.17),"Scale: dado",band,.028)
    basic_box(c,(0,1.67,z+1.285),(11.74,.073,.060),"Scale: wall joint",recess,.01)
    basic_box(c,(0,1.29,z+5.19),(11.90,.54,.208),"Scale: rear soffit",recess,.035)

def area(s,name,pos,point,size,power,rgb):
    d=bpy.data.lights.new(name,"AREA");d.energy=power;d.shape="DISK";d.size=size;d.color=rgb
    o=bpy.data.objects.new(name,d);s.collection.objects.link(o)
    o.location=pos;o.rotation_euler=(V(point)-V(pos)).to_track_quat("-Z","Y").to_euler()

def stage_lighting(s,z,archive):
    w=bpy.data.worlds.new("Journey proof · ambient");s.world=w;w.use_nodes=True
    bg=w.node_tree.nodes["Background"];bg.inputs["Color"].default_value=(.85,.89,1,1)
    bg.inputs["Strength"].default_value=.57
    area(s,"Key",(-7,-8.8,z+12.7),(0,0,z+1),10.0,1120,(1,.881,.759))
    area(s,"Fill",(7,-7,z+5),(0,0,z+.7),9.2,535,(.82,.91,1) if not archive else (.94,.88,.79))
    area(s,"Edge",(3.4,4.0,z+10.1),(0,0,z+.7),10.9,610,(1,.96,.85))

def plate_plane(c,cam,img,name,half,d,shx,shy):
    material,tint,a=emitting(img.name+" · composition only",True,True)
    ns=material.node_tree.nodes;ls=material.node_tree.links
    src=ns.new("ShaderNodeTexImage");src.image=img;src.extension="EXTEND"
    ls.new(src.outputs["Color"],tint);ls.new(src.outputs["Alpha"],a)
    m=bpy.data.meshes.new(name)
    m.from_pydata([(-WIDTH/2,-HEIGHT/2,0),(WIDTH/2,-HEIGHT/2,0),(WIDTH/2,HEIGHT/2,0),(-WIDTH/2,HEIGHT/2,0)],[],[(0,1,2,3)])
    uv=m.uv_layers.new()
    for v,(u,w) in zip(uv.data,[(0.,0.),(1.,0.),(1.,1.),(0.,1.)]):v.uv=(u,w)
    m.materials.append(material);m.update()
    o=bpy.data.objects.new(name,m);c.objects.link(o);o.parent=cam
    o.location=(shx*half,shy*half,-d);o.scale=(half,half,1.)

def setup_proof(atlas,mood,filename,nx=1440,ny=900,phase=.45,drag=0.0,launch=False):
    s=bpy.data.scenes.new(mood+" · Close orthographic study")
    settings(s)
    s.render.resolution_x=nx;s.render.resolution_y=ny
    tower=collection(s,"Proof only · existing original DropIt references")
    backdrop=collection(s,"Reusable layered sky/earth")
    z= -.62 if launch else 1.48
    half=10.72 if launch else 9.02
    cam=camera(s,"Proof · PR9 aligned",(0,0,z),9,4,half,nx/ny,29)
    for i,k in enumerate(STAGE_SETS):
        y0,y1=MOTION[mood]["y"][k]
        plate_plane(backdrop,cam,atlas[(mood,k)],mood+" · "+k,half,57-2*i,
                    drag*MOTION[mood]["x"][k],y0+(y1-y0)*phase)
    wave0=original_objects(REFERENCE/"Wave0/DropIt.blend",
        lambda n: [q for q in n if q in ("Washer_Body","Washer_Door","Sock","Slab_Intact") or q.startswith(("Office_","Desk_"))])
    interiors = {"office":wave0}
    if mood in ("Midtown","WarmMidtown","Podium"):
        path=REFERENCE/"Wave07Apartment/Apartment.blend"
        interiors["apartment"]=original_objects(path,lambda n: [q for q in n
            if q in ("Apartment_Back","Apartment_Settee","Apartment_Bookcase","Apartment_Tea",
                     "Apartment_Lamp","Apartment_Window","Apartment_Gallery")])
    if mood in ("Midtown","WarmMidtown"):
        path=REFERENCE/"Wave06/ExecutiveSuite.blend"
        interiors["executive"]=original_objects(path,lambda n:[q for q in n if q.startswith(("Office_","Desk_"))])
    if mood=="Podium":
        path=REFERENCE/"Wave07Bistro/BistroSuite.blend"
        interiors["bistro"]=original_objects(path,lambda n:[
            q for q in n if q.startswith("Bistro_") and not q.startswith("BistroFixture_")])
    for h in range(12,-18,-6):
        # One deliberate negative-space shaft next to the washer in the center
        # row establishes silhouette contrast, not a playable seam.
        for j in range(-2,3):
            if not launch and h==0 and j==0:continue
            copy_object(tower,wave0["Slab_Intact"],j*2.4,h)
        if DEEP or mood in ("Garage","Archive"):
            comparator_utility(tower,h,mood in ("Archive","Shallow","Mantle","Core"))
            continue
        if mood in ("Midtown","WarmMidtown"):room=interiors["executive" if h in (6,12) else "apartment" if h in (0,-6) else "office"]
        else:room=interiors["bistro" if h==0 else "apartment" if h in (6,-6,-12) else "office"]
        for k,o in room.items():
            if k.startswith(("Apartment_","Office_","Desk_","Bistro_")):copy_object(tower,o,z=h)
    R=Matrix.Rotation(math.radians(-18 if mood=="Garage" else -11),3,"Y")@Matrix.Rotation(math.radians(-9),3,"Z")
    for k in ("Washer_Body","Washer_Door","Sock"):
        copy_object(tower,wave0[k],x=-.7 if mood=="Podium" else .1,z=7.21 if launch else .68,arm=R)
    stage_lighting(s,z,mood in ("Archive","Shallow","Mantle","Core"))
    save_render(s,PROOF/filename)
    return s


def write_metadata(moods,bake_bytes):
    # Ordinals describe future metadata only. The art ships without any code that
    # can infer altitude from a camera, floor index, max depth or saved attempt.
    data={
        "baseCommit":"85c8ac480494e8de735f95d28bc16ccf9c5ced6e",
        "owner":"DropIt original art. No downloaded content, licensed signs or footage.",
        "status":"Offline art proposal, no native Unity build, no runtime bindings",
        "atlas":{"units":[WIDTH,HEIGHT],"pixels":list(PIXELS),"format":"sRGB straight RGBA8 alpha",
                 "sampling":"clamp bilinear; non-mipped in current approved renderer",
                 "aspectBounds":[4/3,2.4],"ndcOverscan":1.002,"cameraDragXMax":.40,
                 "layers":list(STAGE_SETS),"oneActiveMoodUncompressedBytes":3*PIXELS[0]*PIXELS[1]*4,
                 "twoMoodCrossfadeUncompressedBytes":6*PIXELS[0]*PIXELS[1]*4},
        "moods":moods,
        "bakePngBytes":bake_bytes,
        "campaignExample":{
            "logic":"example metadata only, require physical tower and district altitude or persistent geology-zone ordinals, not active shelf count / percent of loaded run",
            "legacyDefault":"PR9 high-altitude skyline across all 24 test floors",
            "assumedAuthoredAboveGroundFloors":150,
            "assumedAuthoredServiceFloors":60,
            "bands":[
                {"phase":"High","key":"PR9 TowerSky","realFloorsAboveStreet":[150,112]},
                {"phase":"Midtown","key":"Midtown","realFloorsAboveStreet":[111,14],"blendFromPriorOverFloors":6},
                {"phase":"Street","key":"Podium","realFloorsAboveStreet":[13,0],"blendFromPriorOverFloors":5},
                {"phase":"Sublevel","key":"Garage","realFloorsBelowStreet":[1,18],"blendFromPriorOverFloors":4},
                {"phase":"Sublevel","key":"Archive","realFloorsBelowStreet":[19,44],"blendFromPriorOverFloors":4},
                {"phase":"Next below","key":None,"realFloorsBelowStreet":[45,60],
                 "note":"Further man-made like plant/servers then distinct geology packs; not authored here."},
            ],
            "catchSafety":"Band transitions composite whole plates in linear light; seed/load/tower hop must not change style solely because active scene/floor span changed."
        }
    }
    if WARM or DEEP:
        data.pop("campaignExample")
        data["status"]="Original campaign-only offline plates" if DEEP else "Alternative warm offline art grade, not selected or used at runtime"
    if DEEP:
        data["baseCommit"]="908fa4724efe1bc2dcb7adb4f73ca1f6d90e795a"
    ((OUT if WARM or DEEP else HERE)/"BackdropAtlas.json").write_text(json.dumps(data,indent=2)+"\n")
    return data


# Narrow source-only rebuild of the Technika readability plate. We never
# overwrite installed resources from the baker; inspect the file first.
if "--plant-near" in sys.argv:
    from deep_plates import plant
    out=HERE/"Optional/PlantRead"
    out.mkdir(parents=True,exist_ok=True)
    scene=bpy.data.scenes.new("Plant · cooling cut paper")
    settings(scene,True)
    scene.render.resolution_x,scene.render.resolution_y=(768,504)
    camera(scene,"Camera · same atlas registration")
    mesh_ink("Plant / Near",collection(scene,"Near"),plant()[2])
    save_render(scene,out/"Plant-Near.png")
    print("PASS: only the Plant near study was baked; no gameplay or resource files written.")
    sys.exit(0)


atlas,moods,bake_bytes=pack_images()
manifest=write_metadata(moods,bake_bytes)
bake_context=bpy.context.window.scene
bpy.data.scenes.remove(bake_context)
if DEEP and "--proof" in sys.argv:
    for t,name in enumerate(MOODS):
        bpy.context.window.scene=setup_proof(atlas,name, f"{t+1:02d}-{name}-Blender.png",
                                             nx=1280,ny=800,phase=.41+.06*(t%3))
elif WARM and "--proof" in sys.argv:
    bpy.context.window.scene=setup_proof(atlas,"WarmMidtown","05-Midtown-warm-Blender.png",phase=.34)
elif "--proof" in sys.argv:
    s=setup_proof(atlas,"Midtown","01-Midtown-facades-Blender.png",phase=.34)
    s=setup_proof(atlas,"Podium","02-Podium-street-Blender.png",phase=.57)
    s=setup_proof(atlas,"Garage","03-Garage-section-Blender.png",phase=.51)
    s=setup_proof(atlas,"Archive","04-Archive-section-Blender.png",phase=.57)
    bpy.context.window.scene=s
else:bpy.context.window.scene=bpy.data.scenes.get(("Cavern" if DEEP else "WarmMidtown" if WARM else "Midtown")+" · Bake plates")
for s in bpy.data.scenes:s.render.filepath=("//../../../Proof/" if DEEP else "//../../Proof/")+s.name+".png"
for area in bpy.context.screen.areas:
    if area.type=="VIEW_3D":area.spaces.active.region_3d.view_perspective="CAMERA"
path=(OUT/"FossilImprints.blend") if DEEP else (OUT/"WarmMidtown.blend") if WARM else HERE/"JourneyBackdrops.blend"
bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
print(f"PASS: {len(atlas)} stand-alone transparent plates, {bake_bytes} total compressed PNG bytes; no Unity.")

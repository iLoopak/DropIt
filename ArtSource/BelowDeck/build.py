"""Build/edit the independent BelowDeck modules and optional Blender concept captures."""
from pathlib import Path
import bpy,sys,json,math,uuid,itertools
from mathutils import Matrix
SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
OUT=BASE/'Game/Assets/DropIt/Art/BelowDeck'
PRF=BASE/'Proof'/'BelowDeck'
for p in (OUT,PRF):p.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(SRC),str(SRC.parent/'Wave07Apartment')]
from meshkit import linear, group_export, Part, V, rot
from kit import all_parts,SWATCH,METAL,SMOOTH,B,C
from placement import compose,schema,validate

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
materials=[];mats={}
for label,colour in SWATCH.items():
    n='UG'+label;rough=1-SMOOTH.get(label,.28);metal=.08 if label in METAL else 0
    m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=linear(colour);m.roughness=rough;m.metallic=metal
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=m.metallic;bs.inputs['Roughness'].default_value=m.roughness
    if label=='Light':bs.inputs['Emission Color'].default_value=linear(colour);bs.inputs['Emission Strength'].default_value=.21
    mats[n]=m;materials.append(dict(name=n,hex=colour,metallic=metal,smoothness=1-rough))
objs={p.name:p.final(mats) for p in all_parts()}
assert len(objs)==19
model='BelowDeck'
mesh_col=group_export(model,list(objs.values()),OUT,SRC)
source_collection=sc.collection.children[model]
used={p.name for o in objs.values() for p in o.data.materials}
(OUT/'palette.json').write_text(json.dumps({'materials':[m for m in materials if m['name'] in used]},indent=2)+'\n')
(SRC/'BelowDeck-sockets.json').write_text(json.dumps(schema(),ensure_ascii=False,indent=2)+'\n')
palette_file=OUT/'palette.json'
ref=BASE/'Game/Assets/DropIt/Art/Wave07Apartment/Apartment.fbx.meta'

def guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:below-deck-v1/'+path.name).hex

importer=ref.read_text().splitlines();importer[1]='guid: '+guid(OUT/'BelowDeck.fbx')
for i in range(len(importer)):
    if importer[i].strip() in ('importCameras: 1','importLights: 1','importBlendShapes: 1'):
        importer[i]=importer[i][:-1]+'0'
(OUT/'BelowDeck.fbx.meta').write_text('\n'.join(importer)+'\n')
(OUT/'palette.json.meta').write_text('fileFormatVersion: 2\nguid: '+guid(palette_file)+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(OUT.parent/'BelowDeck.meta').write_text('fileFormatVersion: 2\nguid: '+guid(OUT)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
# Pure audit is written to a separate proof folder. It parses FBX export bounds, not design estimates.
geom=json.loads((SRC/'BelowDeck-audit.json').read_text())
report=validate(geom)
print('ASSET CORE:',report,flush=True)
(PRF/'Placement.json').write_text(json.dumps(report,indent=2)+'\n')

# Stage unrelated to shipped FBX: selected module copies, licensed to the same repo,
# actual unchanged washer source for scale and gray deck proxies that are NOT playable slabs.
source_collection.hide_render=True;source_collection.hide_viewport=True
show=bpy.data.collections.new('Proof only - placement quick look');sc.collection.children.link(show)
def stage_obj(o,name,p):
    n=o.copy();n.name=name;show.objects.link(n);n.location=p;n.hide_viewport=False;n.hide_render=False
    return n

def fill(pairs):
    for ob in list(show.objects):bpy.data.objects.remove(ob,do_unlink=True)
    arr=[]
    for rise,name,poses in pairs:
        for p in poses:
            x,y,z=p['pose']
            arr.append(stage_obj(objs[p['asset']],name+'.'+p['id'],(x,z,rise+y)))
        deck=Part('Proof gray shared deck')
        B(deck,(0,.75,rise-.327),(12,4.2,.65),'Mineral',.027)
        B(deck,(0,.75,rise-.056),(12,4.2,.102),'Putty',.011)
        B(deck,(0,-1.345,rise-.534),(11.94,.035,.025),'Grout',.003)
        for i in range(-4,5):
            x=i*1.25
            C(deck,(x,-1.362,rise-.31),.023,.020,'Wall',(0,1,0),n=10,b=.002)
        d=deck.final(mats);show.objects.link(d);sc.collection.objects.unlink(d)
        arr.append(d)
    return arr

def pick(phase, choose, *, rare=False, mirror=False, fixt=False, weak=None):
    for seed,ordinal in itertools.product(range(768),range(8 if phase=='garage' else 12)):
        k,mir,placed=compose(seed,phase,ordinal,12,fixture=fixt,true_weak_x=weak)
        if choose==k and mir==mirror and rare==any(v['role']=='rareAmbient' for v in placed):return placed,(seed,ordinal)
    raise ValueError((phase,choose,rare,mirror))

def stage_for(main_room,main_name, add_washer=False, washer_y=0):
    fill([(0,main_name,main_room)])
    if add_washer:
        shift=V((.15,0,washer_y));tilt=rot('Y',7)
        for w in washer:
            n=stage_obj(w,'Proof '+w.name,shift+tilt@w.location)
            n.rotation_euler=tilt.to_euler()

reference=SRC.parent/'Wave0'/'DropIt.blend'
with bpy.data.libraries.load(str(reference),link=False) as (available,load):load.objects=['Washer_Body','Washer_Door','Sock']
washer=load.objects

sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=True
sc.render.image_settings.file_format='PNG';sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('BelowDeck slate studio background');sc.world=world;world.use_nodes=True
nodes=world.node_tree.nodes; links=world.node_tree.links
bg=nodes.get('Background');bg.inputs[0].default_value=(.51,.59,.65,1);bg.inputs[1].default_value=.46
view=nodes.new('ShaderNodeBackground'); view.inputs[0].default_value=linear('#2F4248');view.inputs[1].default_value=.78
mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1]);links.new(view.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes['World Output'].inputs[0])
for n,p,t,size,power,rgb in (
 ('Fluorescent soft key',(-4.3,-4.7,8.0),(0,1.3,1.9),6,1280,(1,.91,.76)),
 ('Cool concrete edge',(5.8,-1.8,5.6),(0,1.54,2.1),6.5,930,(.77,.94,1.0)),
 ('Warm rear key',(.6,3.8,10.2),(0,2.2,0),5.7,1200,(1,.91,.69))):
    d=bpy.data.lights.new(n,'AREA');d.shape='DISK';d.size=size;d.energy=power;d.color=rgb
    o=bpy.data.objects.new(n,d);sc.collection.objects.link(o);o.location=p;o.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Gameplay-matched cutaway');cam.type='ORTHO'
co=bpy.data.objects.new(cam.name,cam);sc.collection.objects.link(co);sc.camera=co

def shot(name, target=(0,.7,2.34),width=13.88,x=1380,y=730,az=9,el=4,do_render=True):
    a=math.radians(az);e=math.radians(el);v=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    co.location=V(target)+v*36;co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=width
    sc.render.resolution_x=x;sc.render.resolution_y=y
    sc.render.filepath=str(PRF/(name+'.png'))
    if do_render:bpy.ops.render.render(write_still=True)

g,p1=pick('garage','arrival',fixt=True,weak=-1.52)
a,p2=pick('archive','compactus',rare=True)
m,p3=pick('garage','maintenance',fixt=True,mirror=True)
d,p4=pick('archive','intake',fixt=True,mirror=True)
(PRF/'CaptureSeeds.json').write_text(json.dumps(dict(arrival=p1,compactus=p2,maintenance=p3,intake=p4),indent=2)+'\n')
if 'preview' in sys.argv:
    stage_for(g,'GarageArrival',True,2.40);shot('BelowDeck-01-Garage')
    stage_for(a,'ArchiveCompactus');shot('BelowDeck-02-Archive')
    shot('BelowDeck-05-Spis-404',target=(-.48,1.96,.565),width=2.92,x=1120,y=654,az=5,el=11)
    stage_for(m,'GarageMaintenance');shot('BelowDeck-03-Maintenance',x=1050,y=555)
    stage_for(d,'ArchiveIntake');shot('BelowDeck-04-Intake',x=1050,y=555)

stage_for(g,'GarageArrival',True,2.40);shot('BelowDeck-01-Garage',do_render=False)
sc.render.filepath='//../../Proof/BelowDeck/BelowDeck-01-Garage.png'
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.overlay.show_overlays=False;space.shading.type='MATERIAL'
            space.region_3d.view_perspective='CAMERA';space.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'BelowDeck.blend'),compress=True)

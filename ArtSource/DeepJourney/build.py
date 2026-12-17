"""Headless original DropIt geology, 6 shells/6 modular add-ons; optional review renders."""
from pathlib import Path
import bpy,sys,json,uuid,math
S=Path(__file__).resolve().parent
B=S.parent.parent
O=B/'Game/Assets/DropIt/Art/DeepJourney';P=B/'Proof/DeepJourney'
for out in (O,P):out.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S),str(S.parent/'Wave07Apartment')]
from meshkit import Part, V, linear, group_export, rot
from kit import all_parts,PAINT,METAL,SMOOTH

bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
mats={};sw=[]
for key,value in PAINT.items():
    n='DY'+key;m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=linear(value)
    q=SMOOTH.get(key,.20);metal=.08 if key in METAL else 0
    m.roughness=1-q;m.metallic=metal
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-q
    mats[n]=m;sw.append(dict(name=n,hex=value,smoothness=q,metallic=metal))
parts={}
for model in all_parts():
    # Geology starts inside the physical ledge, never through it. Lower embedded
    # pebbles seat flat without floating or adding a 3D collider.
    for v in model.v:
        v.z=max(0,min(5.35,v.z))
    parts[model.name]=model.final(mats)
assert len(parts)==12
used={m.name for o in parts.values() for m in o.data.materials}
group_export('DeepJourney',list(parts.values()),O,S)
(O/'palette.json').write_text(json.dumps({'materials':[m for m in sw if m['name'] in used]},ensure_ascii=False,indent=2)+'\n')

def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:deep-journey-v1/'+name).hex

original=B/'Game/Assets/DropIt/Art/PlantRooms/PlantRooms.fbx.meta'
lines=original.read_text().splitlines();lines[1]='guid: '+guid('DeepJourney.fbx')
(O/'DeepJourney.fbx.meta').write_text('\n'.join(lines)+'\n')
(O/'palette.json.meta').write_text('fileFormatVersion: 2\nguid: '+guid('palette.json')+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(O.parent/'DeepJourney.meta').write_text('fileFormatVersion: 2\nguid: '+guid('DeepJourney')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')

from verify_data import document,positions,validate
(S/'DeepJourney-sockets.json').write_text(json.dumps(document(),ensure_ascii=False,indent=2)+'\n')
metrics=validate()
(P/'Placement.json').write_text(json.dumps(metrics,ensure_ascii=False,indent=2)+'\n')
print('DEEP JOURNEY:',metrics,flush=True)
# Existing washer and deck silhouette for scale only; the new FBX simply has
# twelve named shapes, no scene, baked Sky, copied paint brands, light or cameras.
source=scene.collection.children['DeepJourney'];source.hide_viewport=True;source.hide_render=True
stage=bpy.data.collections.new('Contact sheet staging · never exported');scene.collection.children.link(stage)
with bpy.data.libraries.load(str(S.parent/'Wave0/DropIt.blend'),link=False) as (available,load):
    load.objects=['Washer_Body','Washer_Door','Sock']
washer=load.objects
families=list(document()['families'])
def place(f,hero=True):
    for obj in list(stage.objects):bpy.data.objects.remove(obj,do_unlink=True)
    def add(o,n,p):
        c=o.copy();c.name=n;c.location=p;c.hide_render=False;c.hide_viewport=False;stage.objects.link(c);return c
    data=positions(41,f,0)
    add(parts[data[0]],'Stage · '+data[0],(0,0,0))
    x,y,z=data[2];add(parts[data[1]],'Stage · '+data[1],(x,z,y))
    deck=Part('Proof concrete ledge')
    deck.box((0,.75,-.318),(12,4.2,.65),'DYKerb',.024,2)
    deck.box((0,.752,-.052),(12,4.2,.102),'DYChalk',.009,2)
    deck.box((0,-1.342,-.502),(11.94,.035,.025),'DYMortar',.005,2)
    k=deck.final(mats);stage.objects.link(k);scene.collection.objects.unlink(k)
    if hero:
        angle=rot('Y',7);shift=V((-2.31 if f=='core' else .14,0,2.58))
        for w in washer:
            h=add(w,'Stage · '+w.name,shift+angle@w.location);h.rotation_euler=angle.to_euler()

scene.render.engine='CYCLES';scene.cycles.samples=6;scene.cycles.use_denoising=True
scene.render.image_settings.file_format='PNG';scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('Journey render only / pale window fill');scene.world=world;world.use_nodes=True
nodes=world.node_tree.nodes;links=world.node_tree.links
bg=nodes.get('Background');bg.inputs[0].default_value=(.51,.59,.65,1);bg.inputs[1].default_value=.45
color=nodes.new('ShaderNodeBackground');color.inputs[0].default_value=linear('#2C363F');color.inputs[1].default_value=.82
mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1]);links.new(color.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes['World Output'].inputs[0])
for n,p,t,size,power,rgb in (
 ('Soft ledge key',(-4.3,-4.7,8.0),(0,1.3,1.9),6,1110,(1,.90,.76)),
 ('Cool mineral light',(5.8,-1.8,5.6),(0,1.54,2.1),6.5,860,(.72,.91,1.0)),
 ('Back rock grade',(.6,3.8,10.2),(0,2.2,0),5.7,850,(1,.83,.62))):
    d=bpy.data.lights.new(n,'AREA');d.shape='DISK';d.size=size;d.energy=power;d.color=rgb
    o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.location=p
    o.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
camera=bpy.data.cameras.new('Original location preview');camera.type='ORTHO'
co=bpy.data.objects.new(camera.name,camera);scene.collection.objects.link(co);scene.camera=co

def shot(name, target=(0,.7,2.36), width=13.45, w=1010,h=560,az=8,el=4,run=False):
    a=math.radians(az);e=math.radians(el);v=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    co.location=V(target)+v*36;co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();camera.ortho_scale=width
    scene.render.resolution_x=w;scene.render.resolution_y=h
    scene.render.filepath=str(P/(name+'.png'))
    if run:bpy.ops.render.render(write_still=True)

place('ground');shot('Deep-01-ground')
scene.render.filepath='//../../Proof/DeepJourney/Deep-01-ground.png'
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active;v.overlay.show_overlays=False;v.shading.type='MATERIAL'
            v.region_3d.view_perspective='CAMERA';v.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(S/'DeepJourney.blend'),compress=True)
print('PORTABLE FBX READY',flush=True)
if 'preview' in sys.argv:
    for i,f in enumerate(families):
        place(f,hero=i in (0,1,2,5));shot(f'Deep-{i+1:02d}-{f}',run=True)

"""Real named Unity-ready assets and optional original Blender study images; no Unity launch."""
from pathlib import Path
import bpy,sys,json,uuid,math
S=Path(__file__).resolve().parent
B=S.parent.parent
O=B/'Game/Assets/DropIt/Art/JourneyDominants';P=B/'Proof/JourneyDominants'
O.mkdir(parents=True,exist_ok=True);P.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S),str(S.parent/'Wave07Apartment')]
from meshkit import Part, V, linear, group_export, rot
from kit import PAINT,METAL,SMOOTH,build_parts
from placement import validate,encoded,MODES

bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
mats={};sw=[]
for key,value in PAINT.items():
    n='DV'+key;m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=linear(value)
    q=SMOOTH.get(key,.22);metal=.08 if key in METAL else 0
    m.roughness=1-q;m.metallic=metal
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-q
    mats[n]=m;sw.append(dict(name=n,hex=value,smoothness=q,metallic=metal))
parts={}
for shape in build_parts():
    # Existing surface at zero: bases are grounded, with overlap permitted only
    # within each deliberate furniture/rock assembly.
    for v in shape.v:v.z=max(v.z,0)
    parts[shape.name]=shape.final(mats)
assert len(parts)==9
group_export('JourneyDominants',list(parts.values()),O,S)
used={m.name for o in parts.values() for m in o.data.materials}
(O/'palette.json').write_text(json.dumps({'materials':[m for m in sw if m['name'] in used]},ensure_ascii=False,indent=2)+'\n')

def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:journey-dominants-v1/'+name).hex

original=B/'Game/Assets/DropIt/Art/PlantRooms/PlantRooms.fbx.meta'
lines=original.read_text().splitlines();lines[1]='guid: '+guid('JourneyDominants.fbx')
(O/'JourneyDominants.fbx.meta').write_text('\n'.join(lines)+'\n')
(O/'palette.json.meta').write_text('fileFormatVersion: 2\nguid: '+guid('palette.json')+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(O.parent/'JourneyDominants.meta').write_text('fileFormatVersion: 2\nguid: '+guid('JourneyDominants')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(S/'JourneyDominants-sockets.json').write_text(json.dumps(encoded(),ensure_ascii=False,indent=2)+'\n')
validated=validate();(P/'Placement.json').write_text(json.dumps(validated,ensure_ascii=False,indent=2)+'\n')
print('JOURNEY DOMINANTS:',validated,flush=True)
source=scene.collection.children['JourneyDominants'];source.hide_viewport=True;source.hide_render=True
stage=bpy.data.collections.new('Design camera staging (never exported)');scene.collection.children.link(stage)
with bpy.data.libraries.load(str(S.parent/'Wave0/DropIt.blend'),link=False) as (available,load):
    load.objects=['Washer_Body','Washer_Door','Sock']
washer=load.objects

def place(name,scale=False):
    for obj in list(stage.objects):bpy.data.objects.remove(obj,do_unlink=True)
    def add(o,n,p):
        c=o.copy();c.name=n;c.location=p;c.hide_render=False;c.hide_viewport=False;stage.objects.link(c);return c
    add(parts[MODES[name][1]],'Proof '+name,(0,0,0))
    floor=Part('Proof cutaway footing')
    floor.box((0,.07,-.118),(6.1,3.8,.22),'DVCaveRim',.026,3)
    f=floor.final(mats);stage.objects.link(f);scene.collection.objects.unlink(f)
    if scale:
        angle=rot('Y',7);shift=V((-2.66,.47,1.047))
        for w in washer:
            h=add(w,'Scale '+w.name,shift+angle@w.location);h.rotation_euler=angle.to_euler()

scene.render.engine='CYCLES';scene.cycles.samples=6;scene.cycles.use_denoising=True
scene.render.image_settings.file_format='PNG';scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('DropIt design preview only');scene.world=world;world.use_nodes=True
nodes=world.node_tree.nodes;links=world.node_tree.links
bg=nodes.get('Background');bg.inputs[0].default_value=(.51,.59,.65,1);bg.inputs[1].default_value=.44
color=nodes.new('ShaderNodeBackground');color.inputs[0].default_value=linear('#2C363F');color.inputs[1].default_value=.82
mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1]);links.new(color.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes['World Output'].inputs[0])
for n,p,t,size,power,rgb in (
 ('Warm key',(-4.3,-4.7,7.0),(0,0,1.01),4.4,920,(1,.90,.76)),
 ('Mineral side',(5.8,-1.8,5.6),(0,.2,1.31),6.5,720,(.72,.91,1.0)),
 ('Matte edge',(.6,3.8,6.2),(0,.2,1.01),4.7,680,(1,.83,.62))):
    d=bpy.data.lights.new(n,'AREA');d.shape='DISK';d.size=size;d.energy=power;d.color=rgb
    o=bpy.data.objects.new(n,d);scene.collection.objects.link(o)
    o.location=p;o.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Dominants 3D review');cam.type='ORTHO';co=bpy.data.objects.new(cam.name,cam)
scene.collection.objects.link(co);scene.camera=co

def shot(name,target=(0,0,1.04),width=4.4,w=900,h=580,az=22,el=11,run=False):
    a=math.radians(az);e=math.radians(el);v=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    co.location=V(target)+v*36;co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=width
    scene.render.resolution_x=w;scene.render.resolution_y=h;scene.render.filepath=str(P/(name+'.png'))
    if run:bpy.ops.render.render(write_still=True)

place('office');shot('Dominants-01-office')
scene.render.filepath='//../../Proof/JourneyDominants/Dominants-01-office.png'
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active;v.overlay.show_overlays=False;v.shading.type='MATERIAL'
            v.region_3d.view_perspective='CAMERA';v.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(S/'JourneyDominants.blend'),compress=True)
print('DOMINANTS ORIGINAL FBX READY',flush=True)
if 'preview' in sys.argv:
    for i,name in enumerate(MODES):
        place(name);shot(f'Dominants-{i+1:02d}-{name}',target=(0,0,1.20 if name in ('soil','basalt') else 1.03),
                      width=4.64 if name in ('soil','basalt') else 4.4,az=22 if name!='find' else 27,el=13,run=True)
    place('find',scale=True);shot('Dominants-10-fossil-side-and-scale',target=(-.72,.27,1.05),width=6.9,w=1110,h=650,az=-36,el=13,run=True)

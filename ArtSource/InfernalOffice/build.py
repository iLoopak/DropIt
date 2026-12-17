"""Original add-on geometry; preview uses the existing real Deep and Archive kit meshes."""
from pathlib import Path
import bpy,sys,json,uuid,math
S=Path(__file__).resolve().parent
B=S.parent.parent
O=B/'Game/Assets/DropIt/Art/InfernalOffice';P=B/'Proof/InfernalOffice'
O.mkdir(parents=True,exist_ok=True);P.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S),str(S.parent/'Wave07Apartment')]
from meshkit import Part, V, linear, group_export, rot
from kit import PAINT,all_parts
from poses import document,validate,F

bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
mats={};sw=[]
for key,value in PAINT.items():
    n='IF'+key;m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=linear(value)
    q=.29 if key in ('Iron','Signal','Heat') else .19;metal=.07 if key=='Iron' else 0
    m.roughness=1-q;m.metallic=metal
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-q
    mats[n]=m;sw.append(dict(name=n,hex=value,smoothness=q,metallic=metal))
parts={p.name:p.final(mats) for p in all_parts()}
assert len(parts)==4
group_export('InfernalOffice',list(parts.values()),O,S)
used={m.name for o in parts.values() for m in o.data.materials}
(O/'palette.json').write_text(json.dumps({'materials':[m for m in sw if m['name'] in used]},ensure_ascii=False,indent=2)+'\n')

def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:infernal-office-v1/'+name).hex

original=B/'Game/Assets/DropIt/Art/PlantRooms/PlantRooms.fbx.meta'
lines=original.read_text().splitlines();lines[1]='guid: '+guid('InfernalOffice.fbx')
(O/'InfernalOffice.fbx.meta').write_text('\n'.join(lines)+'\n')
(O/'palette.json.meta').write_text('fileFormatVersion: 2\nguid: '+guid('palette.json')+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(O.parent/'InfernalOffice.meta').write_text('fileFormatVersion: 2\nguid: '+guid('InfernalOffice')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(S/'InfernalOffice-sockets.json').write_text(json.dumps(document(),ensure_ascii=False,indent=2)+'\n')
proof=validate();(P/'Placement.json').write_text(json.dumps(proof,ensure_ascii=False,indent=2)+'\n')
print('INFERNAL PORTABLE:',proof,flush=True)
source=scene.collection.children['InfernalOffice'];source.hide_viewport=True;source.hide_render=True
stage=bpy.data.collections.new('Proof set · actual Deep / Archive geometry, not exported')
scene.collection.children.link(stage)

def original_parts(pack,names):
    with bpy.data.libraries.load(str(S.parent/pack/(pack+'.blend')),link=False) as (available,load):
        assert set(names)<=set(available.objects)
        load.objects=names
    return {o.name:o for o in load.objects}

shared=original_parts('BelowDeck',['UG_ArchiveBank','UG_ArchiveDesk','UG_ArchiveTrolley'])
deep=original_parts('DeepJourney',['DY_Fossil','DY_FossilRib'])
with bpy.data.libraries.load(str(S.parent/'Wave0/DropIt.blend'),link=False) as (available,load):
    load.objects=['Washer_Body','Washer_Door','Sock']
washer=load.objects

def add(o,n,p,s=(1,1,1)):
    c=o.copy();c.name=n;c.location=(p[0],p[2],p[1]);c.scale=(s[0],s[2],s[1]);c.hide_render=False;c.hide_viewport=False
    stage.objects.link(c);return c

add(deep['DY_Fossil'],'Proof old Deep bay',(0,0,0))
add(deep['DY_FossilRib'],'Proof old rib lock',(-1.3,0,1.854))
scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=True
scene.render.image_settings.file_format='PNG';scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('Fossil preview only / slate grade');scene.world=world;world.use_nodes=True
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
    o=bpy.data.objects.new(n,d);scene.collection.objects.link(o)
    o.location=p;o.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Infernal inset proof');cam.type='ORTHO';co=bpy.data.objects.new(cam.name,cam)
scene.collection.objects.link(co);scene.camera=co

def shot(name,target=(0,.7,2.36),width=13.45,w=1280,h=685,az=8,el=4,run=False):
    a=math.radians(az);e=math.radians(el);v=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    co.location=V(target)+v*36;co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=width
    scene.render.resolution_x=w;scene.render.resolution_y=h;scene.render.filepath=str(P/(name+'.png'))
    if run:bpy.ops.render.render(write_still=True)

deck=Part('Proof concrete ledge')
deck.box((0,.75,-.318),(12,4.2,.65),'IFLedge',.024,2)
deck.box((0,.752,-.052),(12,4.2,.102),'IFStone',.009,2)
obj=deck.final(mats);stage.objects.link(obj);scene.collection.objects.unlink(obj)
angle=rot('Y',7);shift=V((-1.16,0,2.57))
for w in washer:
    p=shift+angle@w.location;h=add(w,'Proof '+w.name,(p.x,p.z,p.y));h.rotation_euler=angle.to_euler()
if 'preview' in sys.argv:shot('InfernalOffice-A-fossil',run=True)
for name,p,s in F:add((parts|shared)[name],'Proof '+name,p,s)
shot('InfernalOffice-B-side-peek')
scene.render.filepath='//../../Proof/InfernalOffice/InfernalOffice-B-side-peek.png'
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active;v.overlay.show_overlays=False;v.shading.type='MATERIAL'
            v.region_3d.view_perspective='CAMERA';v.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(S/'InfernalOffice.blend'),compress=True)
print('INFERNAL PORTABLE FBX READY',flush=True)
if 'preview' in sys.argv:
    shot('InfernalOffice-B-side-peek',run=True)
    shot('InfernalOffice-C-ticket',target=(4.035,1.635,1.435),width=4.03,w=1110,h=680,az=4,el=1,run=True)

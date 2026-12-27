"""Blender asset-only CoreTarget rig; all stage objects remain outside the FBX."""
from pathlib import Path
from math import radians,sin,cos
import bpy,sys,json,uuid
S=Path(__file__).resolve().parent;ROOT=S.parent.parent
O=ROOT/'Game/Assets/DropIt/Art/CoreTarget';P=ROOT/'Proof/CoreTarget'
for out in (O,P):out.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S),str(S.parent/'Wave07Apartment')]
from meshkit import Part,V,linear,group_export,rot
from kit import PAINT,shell,RADIUS

bpy.ops.wm.read_factory_settings(use_empty=True);scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
mats={};sw=[]
for name,(hex,polish,glow) in PAINT.items():
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=linear(hex);m.roughness=1-polish
    n=m.node_tree.nodes.get('Principled BSDF');n.inputs['Base Color'].default_value=m.diffuse_color
    n.inputs['Roughness'].default_value=1-polish
    n.inputs['Emission Color'].default_value=m.diffuse_color;n.inputs['Emission Strength'].default_value=glow
    mats[name]=m;sw.append(dict(name=name,hex=hex,smoothness=polish,metallic=0))
core=shell().final(mats);group_export('CoreTarget',[core],O,S)
(O/'palette.json').write_text(json.dumps({'materials':sw},indent=2)+'\n')
def guid(label):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:core-target-v1/'+label).hex
meta=(O.parent/'DeepJourney/DeepJourney.fbx.meta').read_text().splitlines();meta[1]='guid: '+guid('CoreTarget.fbx')
(O/'CoreTarget.fbx.meta').write_text('\n'.join(meta)+'\n')
(O/'palette.json.meta').write_text(f'fileFormatVersion: 2\nguid: {guid("palette.json")}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(O.parent/'CoreTarget.meta').write_text(f'fileFormatVersion: 2\nguid: {guid("CoreTarget")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(S/'CoreTarget-socket.json').write_text(json.dumps(dict(schema=1,axis='Unity X/Y/Z metres, front at -Z',model='CT_Core',
    source='Game/Assets/DropIt/Art/CoreTarget/CoreTarget.fbx',pivot=[0,0,0],nominalRadius=[4.60,1.65,1.85],
    proposedVisualCentre=[0,.38,0],terminalOnly=True,routeTop='centreY+1.65*sqrt(1-(X/4.60)^2) at Z=0',
    collision='Game solver only, no collider or texture-based contact in this FBX',
    materialHints={n:{'blenderPreviewEmission':g} for n,(_,_,g) in PAINT.items() if g>=.11}),indent=2)+'\n')

with bpy.data.libraries.load(str(S.parent/'Wave0/DropIt.blend'),link=False) as (available,load):
    load.objects=['Washer_Body','Washer_Door','Sock']
comparison=bpy.data.collections.new('Review only · washer and scale');scene.collection.children.link(comparison)
angle=rot('Z',19);m=V((1.1,-.04,3.18))
for w in load.objects:
    old=w.location.copy();w.parent=None
    w.name='REFERENCE · '+w.name;w.location=m+angle@old;w.rotation_euler=angle.to_euler();comparison.objects.link(w)
    w.hide_render=False;w.hide_viewport=False;w.hide_set(False)

world=bpy.data.worlds.new('Core review chamber only');scene.world=world;world.use_nodes=True
nodes=world.node_tree.nodes;links=world.node_tree.links
bg=nodes.get('Background');bg.inputs[0].default_value=linear('#2E2531');bg.inputs[1].default_value=.65
black=nodes.new('ShaderNodeBackground');black.inputs[0].default_value=linear('#1C1B22');black.inputs[1].default_value=.63
mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1]);links.new(black.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes['World Output'].inputs[0])
for label,position,target,size,energy,rgb in (
 ('Broad moon dust',(-4.3,-4.7,7.2),(0,0,1.2),7.6,1000,(.97,.78,.65)),
 ('Soft reverse glow',(3.0,2.1,3.9),(0,-.8,.4),4.4,410,(1,.68,.39)),
 ('Blue edge scaler',(5.8,-1.8,5.6),(0,0,1.06),6.5,460,(.72,.87,1.0))):
    light=bpy.data.lights.new(label,'AREA');light.energy=energy;light.shape='DISK';light.size=size;light.color=rgb
    o=bpy.data.objects.new(label,light);scene.collection.objects.link(o)
    o.location=position;o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Contact review only');cam.type='ORTHO';c=bpy.data.objects.new(cam.name,cam);scene.collection.objects.link(c);scene.camera=c
scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=True
scene.render.image_settings.file_format='PNG';scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX';scene.view_settings.look='AgX - Medium High Contrast'

def shot(name,scale,hero=True,width=1060,height=600,el=11,az=12):
    comparison.hide_render=not hero;comparison.hide_viewport=not hero
    a,e=(radians(v) for v in (az,el));look=V((0,0,1.04 if hero else 0));d=V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
    c.location=look+d*27;c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=scale
    scene.render.resolution_x=width;scene.render.resolution_y=height
    scene.render.filepath=str(P/(name+'.png'))
    if 'preview' in sys.argv:bpy.ops.render.render(write_still=True)

shot('CoreTarget-contact',11.70);scene.render.filepath='//../../Proof/CoreTarget/CoreTarget-contact.png'
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            s=area.spaces.active;s.overlay.show_overlays=False;s.shading.type='MATERIAL'
            s.region_3d.view_perspective='CAMERA';s.region_3d.view_camera_zoom=13
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(S/'CoreTarget.blend'),compress=True)
if 'preview' in sys.argv:shot('CoreTarget-front',10.50,False,width=840,height=450,el=18,az=-15)

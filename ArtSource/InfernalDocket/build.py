"""Create/update the three original reusable meshes and their edit-ready Blender proof.
Run Blender -b --factory-startup --threads 6 --python-exit-code 1 -P build.py -- [preview [draft]]
"""
from pathlib import Path
from math import radians,cos,sin
import bpy,sys,json
from mathutils import Vector as V, Matrix
S=Path(__file__).resolve().parent
ROOT=S.parent.parent
OUT=ROOT/'Proof'/'InfernalDocket'
OUT.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S),str(S.parent/'Wave07Apartment')]
from meshkit import Part, linear, group_export
from kit import PAINT, PREFIX, parts
from stage import manifest,CLERK,FOSSIL,F

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
render='preview' in args
draft='draft' in args
mats={}
for k,(hex,sm,metal,eff) in PAINT.items():
    n=PREFIX+k;m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=linear(hex)
    m.roughness=1-sm;m.metallic=metal
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=metal
    bs.inputs['Roughness'].default_value=1-sm
    if eff:
        bs.inputs['Emission Color'].default_value=m.diffuse_color
        bs.inputs['Emission Strength'].default_value=eff
    mats[n]=m
built={p.name:p.final(mats) for p in parts()}
assert len(built)==3
group_export('InfernalDocket',list(built.values()),S,S)
(S/'palette.json').write_text(json.dumps({'materials':[
    dict(name=PREFIX+k,hex=hex,smoothness=sm,metallic=metal,emissionMultiplier=eff)
    for k,(hex,sm,metal,eff) in PAINT.items() if any(PREFIX+k in {x.name for x in o.data.materials} for o in built.values())
]},indent=2)+'\n')
(S/'InfernalDocket-sockets.json').write_text(json.dumps(manifest(),ensure_ascii=False,indent=2)+'\n')
asset=sc.collection.children['InfernalDocket'];asset.hide_render=True
bpy.context.view_layer.layer_collection.children[asset.name].hide_viewport=True

def scene_collection(name):
    col=bpy.data.collections.new(name);sc.collection.children.link(col);return col
common=scene_collection('Proof Context • Original Fossil, washer and slab')
before=scene_collection('Proof A • Current rear office mounts')
after=scene_collection('Proof B • Infernal Docket preview mounts')
lighting=scene_collection('Proof Camera / not an exported rig')
optional=scene_collection('Proof Close-up Warm Bounce / not for engine')

def load(pack,names):
    fn=ROOT/'ArtSource'/pack/('DropIt.blend' if pack=='Wave0' else pack+'.blend')
    with bpy.data.libraries.load(str(fn),link=False) as (available,baked):
        assert all(n in available.objects for n in names),(pack,names)
        baked.objects=list(names)
    return dict(zip(names,baked.objects))

def add(o,collection,name,u,s=(1,1,1)):
    c=o.copy();c.name=name;c.location=(u[0],u[2],u[1]);c.scale=(s[0],s[2],s[1]);c.hide_render=False;c.hide_viewport=False
    collection.objects.link(c);return c

de=load('DeepJourney',['DY_Fossil','DY_FossilRib','DY_Mantle','DY_MantleVent'])
add(de['DY_Fossil'],common,'Real DY_Fossil',(0,0,0))
add(de['DY_FossilRib'],common,'Real DY_FossilRib',FOSSIL[1],FOSSIL[2])
add(de['DY_Fossil'],common,'One stock deep bay above',(0,6,0))
add(de['DY_Mantle'],common,'Stock mantle bay below',(0,-6,0))
add(de['DY_MantleVent'],common,'Stock mantle vent',(.21,-6,1.912))
stocks=json.loads((S.parent/'InfernalOffice'/'InfernalOffice-sockets.json').read_text())['assets']
old={p:m for d in ('InfernalOffice','BelowDeck')
    for p,m in load(d,[x['mesh'] for x in stocks if x['assetPack']==d]).items()}
for s in stocks:
    name=s['mesh']
    if name==CLERK[0]:add(old[name],common,'Retained '+name,s['xyz'],s['scale'])
    else:add(old[name],before,'Current '+name,s['xyz'],s['scale'])
for name,position in F:add(built[name],after,'Proposed '+name,position)

# Real five-tile slab geometry and body for scale on both shots; never
# incorporate either in the export or claim this is a runtime pose.
wf=load('Wave0',['Slab_Intact','Slab_Seam','Washer_Body','Washer_Door','Sock'])
for y in (-6,0,6):
    for ix in range(-2,3):
        at=(ix*2.4,y,0)
        add(wf['Slab_Intact'],common,f'Original slab {y},{ix}',at)
    add(wf['Slab_Seam'],common,'Real seam for scale at %.0f'%y,(0,y,0))
tilt=Matrix.Rotation(radians(-10),4,'Y')
for n in ('Washer_Body','Washer_Door','Sock'):
    z=wf[n];c=add(z,common,'Original '+n,(0,0,0))
    c.matrix_world=Matrix.Translation((-1.03,-.20,2.1))@tilt@z.matrix_basis

sc.render.engine='CYCLES';sc.cycles.samples=12 if draft else 42
sc.cycles.use_denoising=False
sc.render.image_settings.file_format='PNG';sc.render.resolution_percentage=100
sc.view_settings.view_transform='Standard'
sc.world=bpy.data.worlds.new('Neutral dusty spill');sc.world.use_nodes=True
nodes=sc.world.node_tree.nodes;links=sc.world.node_tree.links
bg=nodes.get('Background');bg.inputs[0].default_value=(.51,.49,.59,1);bg.inputs[1].default_value=.31
dark=nodes.new('ShaderNodeBackground');dark.inputs[0].default_value=linear('#211423');dark.inputs[1].default_value=.77
mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1])
links.new(dark.outputs[0],mix.inputs[2]);links.new(mix.outputs[0],nodes['World Output'].inputs[0])

def disk(label,pos,target,energy,size,color,collection=lighting):
    l=bpy.data.lights.new(label,'AREA');l.shape='DISK';l.energy=energy;l.size=size;l.color=color
    obj=bpy.data.objects.new(l.name,l);collection.objects.link(obj)
    obj.location=pos;obj.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler()
    return obj

disk('Existing-like pale key',(-4.3,-4.7,8.0),(1.2,1.3,1.25),760,6,(1,.922,.856))
disk('Existing-like cool fill',(5.8,-1.8,5.6),(1.1,1.54,1.38),400,6.6,(.86,.93,1.0))
disk('Subtle study-only trough bounce',(4.15,1.13,.73),(4.25,1.89,1.18),14,1.1,(1,.34,.16),optional)
c=bpy.data.cameras.new('Stock cutaway scale and study');c.type='ORTHO'
cam=bpy.data.objects.new(c.name,c);lighting.objects.link(cam);sc.camera=cam

def frame(after_state=True,crop=False,compact=False,close_bounce=False):
    before.hide_render=after_state;after.hide_render=not after_state
    bpy.context.view_layer.layer_collection.children[before.name].hide_viewport=after_state
    bpy.context.view_layer.layer_collection.children[after.name].hide_viewport=not after_state
    optional.hide_render=not close_bounce
    bpy.context.view_layer.layer_collection.children[optional.name].hide_viewport=not close_bounce
    if crop:
        a,e=(-7,12) if close_bounce else (9,4)
        width=4.60 if not close_bounce else 4.26
        focus=(3.945,1.535,1.422)
        w,h=(1260,790)
    else:
        a,e=9,4
        focus=(0,0,1.44)
        w,h=(640,480) if compact else (1600,900)
        width=2*7.44*w/h   # Miniature.Track on a deep fall before settle, 4/-9 camera
    a,e=radians(a),radians(e);u=V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
    cam.location=V(focus)+u*34;cam.rotation_euler=(-u).to_track_quat('-Z','Y').to_euler();c.ortho_scale=width
    sc.render.resolution_x=w;sc.render.resolution_y=h

def shot(path,**config):
    frame(**config)
    sc.render.filepath=str(OUT/path)
    bpy.ops.render.render(write_still=True)

frame()
bpy.ops.object.select_all(action='DESELECT')
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active;v.region_3d.view_perspective='CAMERA';v.overlay.show_overlays=False;v.shading.color_type='MATERIAL'
sc.render.filepath='//../../Proof/InfernalDocket/InfernalDocket-Context.png'
bpy.ops.wm.save_as_mainfile(filepath=str(S/'InfernalDocket.blend'),compress=True)
if render:
    shot('InfernalDocket-Context.png')
    shot('InfernalDocket-Detail.png',crop=True)
    if not draft:
        shot('InfernalDocket-Stock.png',after_state=False)
        shot('InfernalDocket-Stock-Detail.png',after_state=False,crop=True)
        shot('InfernalDocket-Compact.png',compact=True)
        shot('InfernalDocket-Gallery.png',crop=True,close_bounce=True)

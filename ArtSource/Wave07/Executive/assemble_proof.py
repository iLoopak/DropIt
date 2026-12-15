"""Pack the editable source and render local reusable mock placements, never change FBX assets."""
from pathlib import Path
import bpy, math, sys
from mathutils import Vector as V, Matrix
from math import sin,cos,pi
src=Path(__file__).resolve().parent
base=src.parent.parent.parent
proof=base/'Proof'
reference=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else base/'ArtSource'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
def collection(file,name):
    with bpy.data.libraries.load(str(file),link=False) as (available,load):load.collections=[name]
    col=load.collections[0];sc.collection.children.link(col)
    return list(col.objects)
def objects(file,names):
    with bpy.data.libraries.load(str(file),link=False) as (available,load):load.objects=list(names)
    return dict(zip(names,load.objects))
kits={ 'ExecutiveKit':collection(proof/'SourceChunks/ExecutiveLounge.blend','ExecutiveKit'),
       'HotelRoom':collection(proof/'SourceChunks/HotelRoom.blend','HotelRoom')}
old=objects(reference/'Wave0/DropIt.blend',['Slab_Intact','Washer_Body','Washer_Door','Sock'])
desk=objects(reference/'Wave06/ExecutiveSuite.blend',[
    'Desk_Left','Desk_Right','Desk_LegLeft','Desk_LegRight','Desk_Lamp','Desk_Mug','Desk_Papers'])
def linear(h):
    x=[int(h[i:i+2],16)/255 for i in [1,3,5]]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in x)+(1,)
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True
sc.view_settings.view_transform='Standard'
sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG'
world=bpy.data.worlds.new('DROP IT! violet-blue sweep');sc.world=world;world.use_nodes=True
ns=world.node_tree.nodes; ls=world.node_tree.links
fill=ns.get('Background');fill.inputs[0].default_value=(.85,.89,1,1);fill.inputs[1].default_value=.48
bg=ns.new('ShaderNodeBackground');bg.inputs[0].default_value=linear('#0924EF');bg.inputs[1].default_value=1
mix=ns.new('ShaderNodeMixShader')
ls.new(ns.new('ShaderNodeLightPath').outputs['Is Camera Ray'],mix.inputs[0])
ls.new(fill.outputs[0],mix.inputs[1]);ls.new(bg.outputs[0],mix.inputs[2])
ls.new(mix.outputs[0],ns['World Output'].inputs[0])
for name,loc,at,w,power,col in [
    ('Warm front',(-6.3,-7.2,9.2),(0,.7,1.71),6.2,1250,(1,.89,.73)),
    ('Indigo fill',(5.8,-7.7,4.2),(0,.0,1.2),6.6,680,(.74,.90,1)),
    ('Sky spill',(4.2,2.5,7.4),(0,.3,1.9),4.4,495,(.72,.89,1))]:
    d=bpy.data.lights.new(name,'AREA');d.shape='DISK';d.size=w;d.energy=power;d.color=col
    o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=loc
    o.rotation_euler=(V(at)-V(loc)).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Cutaway');cam.type='ORTHO'
c=bpy.data.objects.new('Cutaway',cam);sc.collection.objects.link(c);sc.camera=c
def frame(target,w,nx,ny):
    a=9*pi/180;e=4*pi/180;v=V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
    c.location=V(target)+v*36;c.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=w
    sc.render.resolution_x=nx;sc.render.resolution_y=ny
def shot(name,target,w,nx,ny):
    frame(target,w,nx,ny)
    sc.render.filepath=str(proof/(name+'.png'));bpy.ops.render.render(write_still=True)
stage=bpy.data.collections.new('Proof only - placement copies, not FBX')
sc.collection.children.link(stage)
def show(items,yes):
    for o in items:o.hide_render=not yes;o.hide_set(not yes)
def copy(o,delta=(0,0,0),R=None):
    v=o.copy();v.name='Proof_'+o.name;stage.objects.link(v)
    R=R if R is not None else Matrix.Identity(3)
    v.location=V(delta)+R@o.location;v.rotation_euler=R.to_euler()
    v.hide_viewport=False;v.hide_set(False);v.hide_render=False;return v
show(kits['ExecutiveKit']+kits['HotelRoom'],False)
a=[copy(o) for o in kits['ExecutiveKit']]+[copy(o) for o in desk.values()]
floor=[copy(old['Slab_Intact'],(i*2.4,0,0)) for i in range(-2,3)]
R=Matrix.Rotation(math.radians(-13),3,'Z')@Matrix.Rotation(math.radians(-9),3,'Y')
washer=[copy(old[n],(-.02,.02,3.54),R) for n in ('Washer_Body','Washer_Door','Sock')]
shot('Reading-lounge-game-framing',(0,.4,2.28),13.84,1420,750)
b=[copy(o) for o in kits['HotelRoom']]
show(a+washer,False)
shot('Hotel-room-A-game-framing',(0,.4,2.28),13.84,1420,750)
for o in b:
    if 'Hotel_Back' not in o.name:o.location.x*=-1
shot('Hotel-room-B-placement',(0,.4,2.28),13.84,1420,750)
for o in b:
    if 'Hotel_Back' not in o.name:o.location.x*=-1
    o.location.z-=6
floor+= [copy(old['Slab_Intact'],(i*2.4,0,-6)) for i in range(-2,3)]
show(a+washer,True)
shot('Executive-over-hotel-comparison',(0,.3,-.56),13.88,1180,1200)
sc.render.filepath='//../../../Proof/Executive-over-hotel-comparison.png'
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active;sp.overlay.show_overlays=False
        sp.shading.type='SOLID';sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
        sp.region_3d.view_perspective='CAMERA';sp.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'UpperFloorKits.blend'),compress=True)

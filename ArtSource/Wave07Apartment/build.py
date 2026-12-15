"""Generate the apartment modules, socket recipes and Blender look-dev views."""
from pathlib import Path
import bpy, sys, json, math
from math import sin, cos
from mathutils import Matrix

SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
OUT=BASE/'Game/Assets/DropIt/Art/Wave07Apartment'
PROOF=BASE/'Proof'
OUT.mkdir(parents=True,exist_ok=True)
PROOF.mkdir(exist_ok=True)
sys.path.insert(0,str(SRC))
from meshkit import V, rot, linear, group_export
from apartment import parts, palette, layouts
from emit_sockets import generated_code, DESTINATION

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
mats={}
for item in palette:
    m=bpy.data.materials.new(item['name'])
    m.use_nodes=True; m.diffuse_color=linear(item['hex'])
    m.metallic=item['metallic']; m.roughness=1-item['smoothness']
    bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=m.roughness
    bs.inputs['Metallic'].default_value=m.metallic
    mats[item['name']]=m

objects=[part.final(mats) for part in parts()]
def place(layout):
    for o in objects:
        x,h,d=layouts[layout][o.name.removeprefix('Apartment_')]
        o.location=(x,d,h)
    bpy.context.view_layer.update()
place('reader')
group_export('Apartment',objects,OUT,SRC)
(OUT/'palette.json').write_text(json.dumps({'materials':palette},indent=2)+'\n')
recipes={name:{'Apartment_'+key:list(v) for key,v in poses.items()} for name,poses in layouts.items()}
(SRC/'Apartment-layouts.json').write_text(json.dumps({
    'frame':'Unity metres, absolute pivot XYZ from room centre at slab top, Y up, camera from -Z',
    'default':'reader','cosmeticOnly':True,'layouts':recipes}, indent=2)+'\n')
DESTINATION.write_text(generated_code(), encoding='utf-8')

# Proof objects are linked from the baseline game source, never exported as apartment furniture.
reference=SRC.parent/'Wave0/DropIt.blend'
gallery=bpy.data.collections.new('Proof only - baseline washer and floor')
sc.collection.children.link(gallery)
with bpy.data.libraries.load(str(reference),link=False) as (available,load):
    load.objects=['Slab_Intact','Washer_Body','Washer_Door','Sock']
def duplicate(o,delta,R=Matrix.Identity(3)):
    c=o.copy();c.name='Proof_'+o.name;gallery.objects.link(c)
    c.location=V(delta)+R@o.location;c.rotation_euler=R.to_euler()
    c.hide_set(False);c.hide_render=False;c.hide_viewport=False
    return c
for j in range(-2,3):duplicate(load.objects[0],(2.4*j,0,0))
hero=[duplicate(o,(-.03,.02,3.61), rot('Y',-9)@rot('Z',-12)) for o in load.objects[1:]]
studio_src=SRC.parent/'Wave0/studio.py'
exec(compile(studio_src.read_text(),str(studio_src),'exec'))
shot=studio()
sc.cycles.samples=6
if 'preview' in sys.argv:
    for name in layouts:
        place(name)
        shot('Apartment-'+name,(0,.4,2.28),9,4,13.84,1530,807)
    place('reader')
    for o in hero:o.hide_render=True
    shot('Apartment-detail',(-1.39,1.83,.863),16,16,5.08,1016,544)
    for o in hero:o.hide_render=False
place('reader')
camera=sc.camera
v=V((sin(math.pi/20)*cos(math.pi/45),-cos(math.pi/20)*cos(math.pi/45),sin(math.pi/45)))
camera.location=V((0,.4,2.28))+v*36;camera.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
camera.data.ortho_scale=13.84;sc.render.resolution_x=1530;sc.render.resolution_y=807
sc.render.filepath='//../../Proof/Apartment-reader.png'
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        space=area.spaces.active;space.overlay.show_overlays=False
        space.shading.type='SOLID';space.shading.color_type='MATERIAL';space.shading.show_cavity=True
        space.region_3d.view_perspective='CAMERA';space.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'Apartment.blend'),compress=True)

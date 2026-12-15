"""Regenerate Office07 exports from source in Blender. For manual edits, use reexport.py."""
import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import geometry, kit, rooms
from publish import art,names,src,export
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
art.mkdir(parents=True,exist_ok=True)
geometry.materials()
(art/'palette.json').write_text(json.dumps({'materials':[
    dict(name=geometry.prefix+name,hex=h,smoothness=s,metallic=m)
    for name,(h,s,m) in geometry.PALETTE.items()]},indent=2)+'\n')
for name in names:
    if args and name not in args: continue
    members=kit.table() if name=='ConferenceFixture' else getattr(rooms,name.lower())()
    col=bpy.data.collections.new(name)
    sc.collection.children.link(col)
    for part in members: part.mesh(col)
    bpy.context.view_layer.update()
    export(name,art,True)
    for obj in col.objects: obj.hide_set(name!='Meeting')
if not args:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.overlay.show_overlays=False
            space.shading.type='SOLID'
            space.shading.color_type='MATERIAL'
            space.shading.show_cavity=True
            view=space.region_3d
            view.view_perspective='ORTHO'
            view.view_location=(0,.7,2.6)
            view.view_distance=10
            view.view_rotation=(geometry.rot(9)@geometry.rot(86,'X')).to_quaternion()
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'OfficePack.blend'),compress=True)

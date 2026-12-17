"""Re-export without dependencies from the included artist Blender file."""
import bpy,sys
from pathlib import Path
src=Path(__file__).with_name('ArchiveReturnRack.blend')
dest=Path(sys.argv[sys.argv.index('--')+1]);dest.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False)
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects:
    if o.type!='MESH':raise RuntimeError('not an authored asset')
    o.hide_viewport=False;o.hide_render=False;o.hide_set(False);o.select_set(True)
assert len(bpy.context.selected_objects)==4
bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
bpy.ops.export_scene.fbx(filepath=str(dest),use_selection=True,object_types={'MESH'},
    axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,
    bake_anim=False,path_mode='RELATIVE')

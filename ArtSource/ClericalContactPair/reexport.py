"""Fresh FBX from the editable original; do not overwrite unless requested."""
from pathlib import Path
import sys,bpy
src=Path(__file__).with_name('ClericalContactPair.blend')
dest=Path(sys.argv[sys.argv.index('--')+1]);dest.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False)
bpy.ops.object.select_all(action='DESELECT')
for ob in bpy.context.scene.objects:
    ob.hide_viewport=False;ob.hide_render=False;ob.hide_set(False);ob.select_set(True)
assert len(bpy.context.selected_objects)==6
bpy.ops.export_scene.fbx(filepath=str(dest),use_selection=True,object_types={'MESH'},
    axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,
    bake_anim=False,path_mode='RELATIVE')

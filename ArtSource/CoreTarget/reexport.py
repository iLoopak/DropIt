"""Cold authored-Blend re-export into a separate verification directory."""
from pathlib import Path
import bpy,sys
S=Path(__file__).resolve().parent
O=Path(sys.argv[sys.argv.index('--')+1]);O.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(S/'CoreTarget.blend'))
bpy.ops.object.select_all(action='DESELECT');o=bpy.data.objects['CT_Core'];o.hide_set(False);o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(O/'CoreTarget.fbx'),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,
    add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')

"""Re-export one named asset collection from the open original scene; edits stay in place."""
from pathlib import Path
import bpy, sys
asset, output = sys.argv[sys.argv.index('--')+1:]
out=Path(output).resolve()
out.mkdir(parents=True,exist_ok=True)
assert asset in {'Washer','Desk','Office','Slab'}
objects=list(bpy.data.collections[asset].objects)
assert all(o.type=='MESH' for o in objects)
for o in bpy.context.scene.objects: o.select_set(False)
for o in objects:
    o.hide_viewport=False
    o.hide_set(False)
    o.select_set(True)
bpy.context.view_layer.objects.active=objects[0]
bpy.ops.export_scene.fbx(filepath=str(out/(asset+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
print('Re-exported',asset,sorted(o.name for o in objects))

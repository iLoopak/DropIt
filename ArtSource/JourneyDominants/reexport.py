"""Clean FBX export of the original kit only, excluding shared room/washer staging."""
from pathlib import Path
import bpy,sys
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
c=bpy.data.collections['JourneyDominants'];c.hide_render=False;c.hide_viewport=False
for o in bpy.context.scene.objects:o.select_set(False)
parts=sorted(c.objects,key=lambda o:o.name)
assert len(parts)==9
for o in parts:
    assert o.type=='MESH' and o.name.startswith('DV_')
    o.hide_viewport=False;o.hide_set(False);o.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.export_scene.fbx(filepath=str(out/'JourneyDominants.fbx'),use_selection=True,object_types={'MESH'},
    axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
print('Re-exported',len(parts),'independent dominant art meshes')

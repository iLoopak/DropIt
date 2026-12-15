"""Re-export both collections only. Usage: Blender -b ExecutiveSuite.blend -P reexport.py -- OUTPUT."""
from pathlib import Path
import bpy,sys
out=Path(sys.argv[sys.argv.index('--')+1]).resolve();out.mkdir(parents=True,exist_ok=True)
for label in ('Executive','ExecutiveDesk'):
    objects=list(bpy.data.collections[label].objects)
    assert all(o.type=='MESH' for o in objects)
    for o in bpy.context.scene.objects:o.select_set(False)
    for o in objects:
        o.hide_viewport=False;o.hide_set(False);o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(out/(label+'.fbx')),use_selection=True,object_types={'MESH'},
        axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,
        bake_anim=False,path_mode='RELATIVE')
    print('Executive source re-export:',label,sorted(o.name for o in objects))

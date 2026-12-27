"""Use identical FBX settings for from-scratch and editable-source export."""
from pathlib import Path
import json
import bpy

def export(name,out,src=None):
    objs=list(bpy.data.collections[name].objects)
    for o in list(bpy.context.selected_objects): o.select_set(False)
    names=[o.name for o in objs]
    recs=[]
    try:
        for o in objs:
            assert o.type=='MESH' and o.name.startswith(name+'__')
            o.hide_set(False)
            o.select_set(True)
            o.name=o.name.split('__',1)[1]
        bpy.context.view_layer.update()
        for o in objs:
            co=[o.matrix_world@v.co for v in o.data.vertices]
            o.data.calc_loop_triangles()
            recs.append(dict(name=o.name,min=[round(min(q[i] for q in co),6) for i in (0,2,1)],
                             max=[round(max(q[i] for q in co),6) for i in (0,2,1)],
                             pivot=[round(o.matrix_world.translation[i],6) for i in (0,2,1)],
                             slots=[m.name for m in o.data.materials],vertices=len(co),
                             tris=len(o.data.loop_triangles)))
        bpy.context.view_layer.objects.active=objs[0]
        bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),
            use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',
            apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,
            mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
        if src:
            (src/(name+'-audit.json')).write_text(json.dumps(recs,indent=2)+'\n')
    finally:
        for o,n in zip(objs,names):
            o.name=n; o.select_set(False)
    print(f'{name}: {len(recs)} renderer(s), {sum(r["tris"] for r in recs):,} triangles')

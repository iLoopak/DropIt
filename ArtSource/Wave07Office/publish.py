"""DropIt Office07: stable engine slot names without hidden object-name suffixes."""
import bpy
import json
from pathlib import Path
src=Path(__file__).resolve().parent
repo=src.parent.parent
art=repo/'Game/Assets/DropIt/Art/Wave07Office'
names=('ConferenceFixture','Workbench','Dispatch','Meeting','CopyRoom')

def export(label,out,write_audit=False):
    collection=bpy.data.collections[label]
    objects=list(collection.objects)
    assert all(o.type=='MESH' and o.name.startswith(label+'__') for o in objects)
    for o in bpy.context.scene.objects: o.select_set(False)
    old=[o.name for o in objects]
    records=[]
    try:
        for obj in objects:
            obj.hide_set(False)
            obj.select_set(True)
            obj.name=obj.name.split('__',1)[1]
            me=obj.data
            me.calc_loop_triangles()
            xyz=[obj.matrix_world@v.co for v in me.vertices]
            records.append(dict(name=obj.name,pivot=[round(obj.location[i],6) for i in (0,2,1)],
                                slots=[m.name for m in me.materials],
                                min=[round(min(v[i] for v in xyz),6) for i in (0,2,1)],
                                max=[round(max(v[i] for v in xyz),6) for i in (0,2,1)],
                                tris=len(me.loop_triangles),vertices=len(xyz)))
        bpy.context.view_layer.objects.active=objects[0]
        bpy.ops.export_scene.fbx(filepath=str(out/(label+'.fbx')),
            use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',
            apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,
            mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
        if write_audit:
            (src/(label+'-audit.json')).write_text(json.dumps(records,indent=2)+'\n')
        print(label,sum(r['tris'] for r in records),'triangles')
    finally:
        for o,name in zip(objects,old):
            o.name=name
            o.select_set(False)

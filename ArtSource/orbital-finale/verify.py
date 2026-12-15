"""Independent Blender FBX round-trip audit of the actual exported meshes."""
import argparse
import bmesh
import bpy
from collections import Counter
import json
from math import isfinite
from pathlib import Path
import sys

p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,required=True)
opt=p.parse_args(sys.argv[sys.argv.index('--')+1:]);base=opt.stage.resolve()
baseline=json.loads((base/'OrbitalGeometry.json').read_text())
manifest={r['name']:r for r in baseline['objects']}
observed=[]
for src,expect in [('OrbitalGlobe.fbx',3),('OrbitalPlates.fbx',15)]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(base/src),use_custom_normals=True)
    obs=sorted((o for o in bpy.context.scene.objects if o.type=='MESH'),key=lambda o:o.name)
    assert len(obs)==expect,(src,len(obs),expect)
    for o in obs:
        mesh=o.data;mesh.calc_loop_triangles()
        bm=bmesh.new();bm.from_mesh(mesh)
        disconnected=sum(1 for v in bm.verts if not v.link_edges)
        volume=abs(bm.calc_volume());bad=sum(not e.is_manifold for e in bm.edges);bm.free()
        slots=[s.material.name for s in o.material_slots]
        ref=manifest[o.name]
        point=o.matrix_world.translation
        assert all(isfinite(x) for vertex in mesh.vertices for x in vertex.co),o.name
        assert bad==ref['boundary_edges']==0 and disconnected==0 and volume>.0001,(o.name,bad,disconnected,volume)
        assert abs(volume-ref['volume'])<.00015 and len(mesh.loop_triangles)==ref['tris'],(o.name,volume,ref['volume'],len(mesh.loop_triangles),ref['tris'])
        assert all(abs(a-b)<.00015 for a,b in zip(point,ref['center'])),(o.name,list(point),ref['center'])
        assert slots==ref['slots'] and len(mesh.uv_layers)>=1,(o.name,slots,ref['slots'])
        materialUse=dict(Counter(mesh.materials[f.material_index].name for f in mesh.polygons))
        assert ('Plate' not in o.name or len(materialUse)==5),o.name
        observed.append(dict(src=src,name=o.name,tris=len(mesh.loop_triangles),edge_fail=bad,isolated=disconnected,
            volume=round(volume,8),pivots=[round(x,7) for x in point],uv=len(mesh.uv_layers),material_use=materialUse))
assert len({r['volume'] for r in observed if 'Plate' in r['name']})==15
(base/'OrbitalReimport.json').write_text(json.dumps({'status':'PASS','blender_version':bpy.app.version_string,'objects':observed,
    'triangles':sum(r['tris'] for r in observed),'native_unity':False},indent=2)+'\n')
print('PASS',len(observed),'Blender FBX round-trip solids;',sum(r['tris'] for r in observed),'triangles; no native Unity claim')

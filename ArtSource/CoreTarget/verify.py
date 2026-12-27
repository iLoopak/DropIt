"""Compare cold Blender exports and both authored and swept target crown geometry."""
from pathlib import Path
from math import sqrt
from collections import Counter
import bpy,bmesh,json,sys,hashlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S=Path(__file__).resolve().parent
O=S.parent.parent/'Game/Assets/DropIt/Art/CoreTarget'
E=json.loads((S/'CoreTarget-audit.json').read_text())[0]
P=json.loads((O/'palette.json').read_text())['materials']
assert len(P)==9 and all(r['name'].startswith('CT') and 0<r['smoothness']<.35 and r['metallic']==0 for r in P)
expected={'CTNight','CTCoal','CTOxide','CTCrust','CTLava','CTSeam','CTEmber','CTGold','CTHeart'}
meta=(O/'CoreTarget.fbx.meta').read_text()
assert '  importAnimation: 0' in meta and '    addColliders: 0' in meta and '    importCameras: 0' in meta and '    importLights: 0' in meta


def audit(file):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(file));bpy.context.view_layer.update()
    assert {o.name for o in bpy.context.scene.objects}=={'CT_Core'},'a stage prop leaked from Blender'
    o=bpy.context.scene.objects['CT_Core'];m=o.data
    assert o.type=='MESH' and not o.animation_data and o.matrix_world.translation.length<1e-6
    assert max(abs(j-1) for j in o.scale)<1e-6
    assert {a.name for a in m.materials}==expected
    def to_u(v):return (v.x,v.z,v.y)
    v=[to_u(o.matrix_world@q.co) for q in m.vertices]
    lo=[min(q[k] for q in v) for k in range(3)];hi=[max(q[k] for q in v) for k in range(3)]
    for key,ext in [('min',lo),('max',hi)]:assert max(abs(i-j) for i,j in zip(E[key],ext))<2e-6
    assert max(abs(a-b) for a,b in zip(hi,(4.60,1.65,1.85)))<.03
    assert max(abs(a+b) for a,b in zip(lo,(4.60,1.65,1.85)))<.03
    m.calc_loop_triangles();tris=[tuple(reversed(t.vertices)) for t in m.loop_triangles]
    assert len(tris)==E['tris'] and len(v)==E['vertices'] and len(tris)<=17000
    bm=bmesh.new();bm.from_mesh(m)
    assert all(g.is_manifold and g.is_contiguous for g in bm.edges)
    assert all(f.calc_area()>1e-11 for f in bm.faces)
    bm.free()
    tree=BVHTree.FromPolygons(v,tris,all_triangles=True)
    errors=[];legal=[]
    for i in range(121):
        x=-3+i*.05
        for k in range(25):
            z=-1.2+.10*k
            radial=1-(x/4.60)**2-(z/1.85)**2
            if radial<.08:continue
            point=tree.ray_cast(Vector((x,4.,z)),Vector((0,-1,0)),8.)[0]
            assert point is not None,(x,z)
            delta=abs(point.y-1.65*sqrt(radial));errors.append(delta)
            if k==12:legal.append(delta)
    assert max(legal)<.015 and max(errors)<.036,(max(legal),max(errors))
    ids=list(q.name for q in m.materials);use=Counter(ids[t.material_index] for t in m.loop_triangles)
    assert all(use[q]>15 for q in expected)
    g=hashlib.sha256()
    for q in v:g.update(repr(tuple(round(t*10**5) for t in q)).encode())
    for t in m.loop_triangles:g.update(repr((tuple(t.vertices),t.material_index)).encode())
    return dict(pivot=[0,0,0],boundsMin=[round(t,6) for t in lo],boundsMax=[round(t,6) for t in hi],
                meshHash=g.hexdigest(),tris=len(tris),vertices=len(v),rays=len(errors),centrelineRays=len(legal),
                maxCrownErrorM=round(max(errors),6),maxCentrelineErrorM=round(max(legal),6),materialTriangles=dict(sorted(use.items())))

f=O/'CoreTarget.fbx';result=audit(f)
new=Path(sys.argv[sys.argv.index('--')+1])/'CoreTarget.fbx'
assert result==audit(new),'fresh FBX changed geometry/materials/pivot/target profile'
result.update(fbxSha=hashlib.sha256(f.read_bytes()).hexdigest(),fbxBytes=f.stat().st_size,freshExportIdenticalGeometry=True,testedNativeUnity=False)
(S/'CoreTargetCheck.json').write_text(json.dumps(result,indent=2)+'\n')
print('PASS watertight imported original core and unchanged fresh source export, actual crown rays')
print(json.dumps(result,indent=2))

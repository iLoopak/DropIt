"""Fresh FBX imports. Compare rendered-surface identity, not file hashes (FBX timestamps change)."""
from pathlib import Path
from collections import defaultdict
import bpy, bmesh, json, sys, math, hashlib
from mathutils import Vector
src=Path(__file__).resolve().parent
out=src.parent.parent/'Game/Assets/DropIt/Art/Wave0'
proof=src.parent.parent/'Proof'
palette={m['name'] for m in json.loads((out/'palette.json').read_text())['materials']}
def coords(v):
    return [v[0],v[2],v[1]]
def match(a,b):
    return max(abs(q-r) for q,r in zip(a,b))<.00001
def stamp(v,nd=5):
    return tuple(round(c*10**nd) for c in v)
def import_asset(file):
    key=file.stem
    expected={o['name']:o for o in json.loads((src/(key+'-audit.json')).read_text())}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file))
    bpy.context.view_layer.update()
    assert set(o.name for o in bpy.context.scene.objects)==set(expected),set(o.name for o in bpy.context.scene.objects)
    records={};vols={};bounds=[]; faces=defaultdict(list);exterior={};caps=[0,0];refcaps=[0,0]
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        me=o.data;bm=bmesh.new();bm.from_mesh(me);me.calc_loop_triangles()
        exp=expected[o.name]
        assert match(o.scale,[1,1,1]) and match(coords(o.matrix_world.translation),exp['pivot']),o.name
        assert me.name and len(me.loop_triangles)==exp['tris'],o.name
        slots=[m.name for m in me.materials]
        assert slots==exp['slots'] and set(slots)<=palette,(o.name,slots,exp['slots'])
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges),o.name
        assert all(f.calc_area()>1e-10 for f in bm.faces),o.name
        # A winding error on a small disconnected part should not vanish in the body volume.
        visited=set();shells=0
        for f in bm.faces:
            if f in visited:continue
            shells+=1;todo=[f];shellvol=0
            while todo:
                r=todo.pop()
                if r in visited:continue
                visited.add(r)
                shellvol+=r.verts[0].co.dot(r.normal)*r.calc_area()/3
                for e in r.edges:
                    for q in e.link_faces:
                        if q not in visited:todo.append(q)
            assert shellvol>0,(o.name,shells,shellvol)
        vols[o.name]=bm.calc_volume(signed=True);bm.free()
        world=[o.matrix_world@v.co for v in me.vertices]
        low=coords([min(q[i] for q in world) for i in range(3)])
        high=coords([max(q[i] for q in world) for i in range(3)])
        assert match(low,exp['min']) and match(high,exp['max']),(o.name,low,high)
        bounds.append((low,high))
        digest=hashlib.sha256()
        for v in world:digest.update(repr(stamp(v)).encode())
        for tri in me.loop_triangles:
            digest.update(repr((tuple(tri.vertices),tri.material_index)).encode())
            if key=='Slab' and o.name!='Slab_Seam':
                whole=o.name=='Slab_Intact'
                m=[world[i] for i in tri.vertices]
                k=tuple(sorted(stamp(v,4) for v in m))
                norm=(m[1]-m[0]).cross(m[2]-m[0])
                if max(v.z for v in m)-min(v.z for v in m)<1e-5:
                    assert abs(m[0].z)<1e-5 or abs(m[0].z+.65)<1e-5
                    (refcaps if whole else caps)[0 if m[0].z>-.15 else 1]+=norm.z*.5
                elif whole:exterior[k]=norm
                else:faces[k].append(norm)
        records[o.name]=dict(tris=len(me.loop_triangles),closedOrientedComponents=shells,meshDigest=digest.hexdigest())
    report=dict(meshes=records)
    if key=='Slab':
        v=sum(v for n,v in vols.items() if 'Shard' in n)
        assert abs(v-vols['Slab_Intact'])<1e-5 and match(caps,refcaps)
        assert len(exterior)==108
        for k,normal in exterior.items():
            assert k in faces and len(faces[k])==1 and (faces[k][0]-normal).length<1e-5,(k,faces[k],normal)
            faces.pop(k)
        assert len(faces)==198,len(faces)
        for k,n in faces.items():
            assert len(n)==2 and (n[0]+n[1]).length<1e-5,(k,n)
        report.update(fracturePairs=len(faces),matchingOuterTriangles=len(exterior),
                      capAreas=[round(abs(s),6) for s in caps],
                      intactVolume=round(vols['Slab_Intact'],8),sumOfShardVolumes=round(v,8))
    if key=='Washer':
        width=max(b[0] for a,b in bounds)-min(a[0] for a,b in bounds)
        height=max(b[1] for a,b in bounds)-min(a[1] for a,b in bounds)
        assert match([width,height],[2.,2.1]) and expected['Washer_Door']['max'][2]<-.75
        report.update(width=round(width,6),height=round(height,6),doorFacesNegativeZ=True)
    print(key,len(records),'meshes verified',flush=True)
    return report
report={'blender':bpy.app.version_string}
for name in ['Washer','Desk','Office','Slab']:report[name]=import_asset(out/(name+'.fbx'))
if '--' in sys.argv:
    check=Path(sys.argv[sys.argv.index('--')+1])/'Washer.fbx'
    assert import_asset(check)==report['Washer'],'Washer roundtrip differs'
    report['freshWasherReexportMatches']=True
proof.mkdir(exist_ok=True)
(proof/'BlenderCheck.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS: closed aligned meshes, ordered palette, hinge pivots, exterior skin, shared fracture planes and volumes.')

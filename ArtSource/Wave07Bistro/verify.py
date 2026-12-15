"""Blender roundtrip, shapes, surface, draw/bounds budget and static-free fall volume."""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
src=Path(__file__).resolve().parent
proof=src.parent.parent/'Proof'
proof.mkdir(exist_ok=True)
root=src.parent.parent/'Game/Assets/DropIt/Art/Wave07Bistro'
swatches=json.loads((root/'palette.json').read_text())['materials']
palette={item['name'] for item in swatches}
assert len(palette)==len(swatches) and all(c.startswith('Bistro') for c in palette)
check=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else None
def near(a,b):
    return max(abs(v-w) for v,w in zip(a,b))<.000015
def unity(v):
    return [v[0],v[2],v[1]]
def sample(f):
    label=f.stem
    expected={row['name']:row for row in json.loads((src/(label+'-audit.json')).read_text())}
    shell=label!='BistroFixture'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(f))
    bpy.context.view_layer.update()
    assert {o.name for o in bpy.context.scene.objects}==set(expected)==(
        {'Office_Back','Bistro_Pendants'} if shell else {'Fixture_Top','Fixture_Base'})
    results={}
    for o in sorted(bpy.context.scene.objects,key=lambda o:o.name):
        geo=o.data;geo.calc_loop_triangles()
        row=expected[o.name]
        piv=unity(o.matrix_world.translation)
        world=[unity(o.matrix_world@v.co) for v in geo.vertices]
        low=[min(q[j] for q in world) for j in range(3)]
        high=[max(q[j] for q in world) for j in range(3)]
        slots=[c.name for c in geo.materials]
        assert near(o.scale,(1,1,1)) and near(piv,row['pivot']),(f,o.name,'pivot',piv)
        assert slots==row['slots'] and set(slots)<=palette and len(slots)<=15,(o.name,slots)
        assert near(low,row['min']) and near(high,row['max']),(f,o.name,low,high)
        assert len(geo.loop_triangles)==row['tris'] and len(geo.vertices)==row['vertices'],o.name
        assert all(abs(n.vector.length-1)<.01 for n in geo.corner_normals),o.name
        if o.name=='Office_Back':
            assert near(piv,(0,0,0))
            assert near(low,(-6,0,-1.35)) and near(high,(6,5.35,2.85))
        if o.name=='Bistro_Pendants':
            assert near(piv, (3.495,5.35,1.744) if label=='Bistro' else (-3.2,5.35,1.788))
            assert low[0]>-6 and high[0]<6 and low[1]>2.5 and high[1]<5.35001
        if o.name=='Fixture_Top':
            assert near(low,(-1,1.005,-.675)) and near(high,(1,1.15,.675))
            assert near(piv,(0,1.075,0))
        if o.name=='Fixture_Base':
            assert near(piv,(0,0,0)) and near((low[1],high[1]),(0,1.005))
            assert min(low[0],-high[0])>-1 and min(low[2],-high[2])>-.675
        # The complete triangle, not just the vertices inside the lateral stripe,
        # must clear the swept body. AABB of each triangle is deliberately conservative.
        depth=3.
        if shell:
            for face in geo.loop_triangles:
                p=[world[j] for j in face.vertices]
                if max(q[0] for q in p)<-4.15 or min(q[0] for q in p)>4.15:continue
                depth=min(depth,*(q[2] for q in p))
            assert depth>1.17,(f,o.name,'sweep',depth)
        bm=bmesh.new();bm.from_mesh(geo)
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges),o.name
        assert all(face.calc_area()>1e-10 for face in bm.faces),o.name
        seen=set();count=0
        for face in bm.faces:
            if face in seen:continue
            todo=[face];volume=0;count+=1
            while todo:
                sub=todo.pop()
                if sub in seen:continue
                seen.add(sub)
                volume+=sub.verts[0].co.dot(sub.normal)*sub.calc_area()/3
                for e in sub.edges:
                    todo.extend(other for other in e.link_faces if other not in seen)
            assert volume>0,(o.name,count,volume)
        bm.free()
        digest=hashlib.sha256()
        for v in world:digest.update(repr(tuple(round(c*100000) for c in v)).encode())
        for tri in geo.loop_triangles:digest.update(repr((tuple(tri.vertices),tri.material_index)).encode())
        results[o.name]=dict(meshDigest=digest.hexdigest(),closedPositiveShells=count,
            minimumZAcrossFallLanes=round(depth,6) if shell else None,
            triangles=len(geo.loop_triangles),slots=slots)
    total=sum(item['triangles'] for item in results.values())
    assert total < (28000 if shell else 5000)
    return results

report=dict(blender=bpy.app.version_string,units='metres, Y up / -Z front',fallPass='X ±4.15m, Z > 1.17m (fixed scenery)')
for label in ('Bistro','Breakfast','BistroFixture'):
    file=root/(label+'.fbx')
    meshes=sample(file)
    if check:assert sample(check/file.name)==meshes,(label,'reexport mesh mismatch')
    report[label]=dict(meshes=meshes,stableFreshReexport=bool(check),sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print('PASS:',label,flush=True)
(proof/'BistroCheck.json').write_text(json.dumps(report,indent=2)+'\n')

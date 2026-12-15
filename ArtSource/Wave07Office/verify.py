"""Fresh FBX imports and semantic-equality proof. No Unity or external assets needed."""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
src=Path(__file__).resolve().parent
base=src.parent.parent
out=base/'Game/Assets/DropIt/Art/Wave07Office'
pal={s['name'] for s in json.loads((out/'palette.json').read_text())['materials']}
assert all(s.startswith('Bay07') for s in pal)
def stamp(v):return tuple(round(c*10**5) for c in v)
def coords(v):return [v[0],v[2],v[1]]
def match(a,b):return max(abs(q-r) for q,r in zip(a,b))<.000015
def read(file):
    exp={item['name']:item for item in json.loads((src/(file.stem+'-audit.json')).read_text())}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file))
    bpy.context.view_layer.update()
    assert set(o.name for o in bpy.context.scene.objects)==set(exp)
    records={};fixtures={}
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        e=exp[o.name]; me=o.data;me.calc_loop_triangles()
        pivot=coords(o.matrix_world.translation);world=[o.matrix_world@v.co for v in me.vertices]
        if file.stem!='ConferenceFixture':
            # Each individual triangle's box must miss the entire playable vertical prism.
            for tri in me.loop_triangles:
                p=[world[j] for j in tri.vertices]
                assert (max(v.x for v in p)<-4.15 or min(v.x for v in p)>4.15 or
                        min(v.y for v in p)>=1.17),(file.name,o.name,list(map(tuple,p)))
        low=coords([min(q[i] for q in world) for i in range(3)])
        high=coords([max(q[i] for q in world) for i in range(3)])
        slots=[m.name for m in me.materials]
        assert match(o.scale,[1,1,1]) and match(pivot,e['pivot']),(o.name,pivot)
        assert match(low,e['min']) and match(high,e['max']),(o.name,low,high)
        assert len(me.loop_triangles)==e['tris'] and slots==e['slots'] and set(slots)<=pal,o.name
        bm=bmesh.new();bm.from_mesh(me)
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges),o.name
        assert all(f.calc_area()>1e-10 for f in bm.faces),o.name
        visited=set();shells=0
        for f in bm.faces:
            if f in visited:continue
            shells+=1;todo=[f];shellvol=0
            while todo:
                face=todo.pop()
                if face in visited:continue
                visited.add(face)
                shellvol+=face.verts[0].co.dot(face.normal)*face.calc_area()/3
                for edge in face.edges:
                    todo.extend(other for other in edge.link_faces if other not in visited)
            assert shellvol>0,(o.name,shells,shellvol)
        bm.free()
        digest=hashlib.sha256()
        for v in world:digest.update(repr(stamp(v)).encode())
        for tri in me.loop_triangles:digest.update(repr((tuple(tri.vertices),tri.material_index)).encode())
        fixtures[o.name]=(low,high,pivot)
        records[o.name]=dict(orderedSlots=slots,triangles=len(me.loop_triangles),
                             closedOrientedComponents=shells,meshDigest=digest.hexdigest())
    if file.stem=='ConferenceFixture':
        assert set(records)=={'Fixture_Top','Fixture_Base'}
        low,high,pivot=fixtures['Fixture_Top']
        assert match(pivot,[0,1,0]) and match(high,[1,1.15,.675]) and match(low,[-1,.84,-.675])
        assert match(fixtures['Fixture_Base'][2],[0,0,0]) and abs(fixtures['Fixture_Base'][0][1])<.001
    else:
        assert set(records)=={'Office_Back','Office_Chair','Office_Plant','Office_Cabinet'}
        low,high,pivot=fixtures['Office_Back']
        assert match(pivot,[0,0,0]) and match(low,[-6,0,-1.35]) and match(high,[6,5.35,2.85])
        for name,(low,high,pivot) in fixtures.items():
            assert abs(low[1])<.003 and abs(pivot[1])<.000015,(name,low,high,pivot)
            assert all(lo>=-limit-.00002 and hi<=limit+.00002 for lo,hi,limit in zip(low,high,[6,5.35,2.85]))
            assert low[2]>=-1.35002
    print(file.name,len(records),'meshes verified',flush=True)
    return records

reexport=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else base/'Proof/reexport'
report={'blender':bpy.app.version_string,'contracts':'metres, Y-up, -Z camera; drop corridor clear at X ±4.15, Z <1.17'}
for label in ('ConferenceFixture','Workbench','Dispatch','Meeting','CopyRoom'):
    file=out/(label+'.fbx')
    records=read(file)
    assert read(reexport/file.name)==records,(label,'re-export changed semantic mesh data')
    report[label]=dict(meshes=records,sha256=hashlib.sha256(file.read_bytes()).hexdigest(),
                       stableFreshReexport=True)
report['sourceSha256']=hashlib.sha256((src/'OfficePack.blend').read_bytes()).hexdigest()
report['paletteSha256']=hashlib.sha256((out/'palette.json').read_bytes()).hexdigest()
(base/'Proof'/'OfficeCheck.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS: closed oriented geometry, aperture, swept clearance, ordered slots, pivots, independent re-export.')

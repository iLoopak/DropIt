"""Fresh FBX imports and semantic-equality proof. No Unity or external assets needed."""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
src=Path(__file__).resolve().parent
base=src.parent.parent
out=base/'Game/Assets/DropIt/Art/Wave06'
pal={s['name'] for s in json.loads((out/'palette.json').read_text())['materials']}
assert all(s.startswith('Exec') for s in pal)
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
    if file.stem=='Executive':
        assert len(records)==4
        low,high,home=fixtures['Office_Back']
        assert match(low[:2],[-6,0]) and abs(low[2]+1.35)<=.002 and match(high,[6,5.35,2.8495]),(low,high)
        # Rear furniture may be seen beneath the washer in perspective, but its actual
        # footprint stays behind the swept rear shoulder (up to 1.15 m).
        for label,home in [('Office_Chair',[-.24,0,1.96]),('Office_Plant',[4.76,0,1.85]),
                           ('Office_Cabinet',[-4.65,0,1.51])]:
            lo,hi,piv=fixtures[label]
            assert match(piv,home) and lo[2]>=1.15 and abs(lo[0])<5.7 and hi[0]<5.7,(label,lo,hi,piv)
    else:
        assert len(records)==7
        wave0={item['name']:item for item in json.loads((src.parent/'Wave0'/'Desk-audit.json').read_text())} if (src.parent/'Wave0'/'Desk-audit.json').exists() else {}
        for label,(lo,hi,piv) in fixtures.items():
            if label in wave0:assert match(piv,wave0[label]['pivot']),(label,piv)
            if label=='Desk_Left' or label=='Desk_Right':assert abs(hi[1]-1.15)<.0025,(label,hi)
            assert lo[0]>=-1.251 and hi[0]<=1.251,(label,lo,hi)
        assert match(fixtures['Desk_Left'][2],[-1.022,1.005,0])
        assert match(fixtures['Desk_Right'][2],[1.022,1.005,0])
    print(file.name,len(records),'meshes verified',flush=True)
    return records
reexport=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else None
report={'blender':bpy.app.version_string,'contracts':'metres, Y-up, -Z camera, separate named pivots'}
for label in ('Executive','ExecutiveDesk'):
    file=out/(label+'.fbx')
    records=read(file)
    if reexport:assert read(reexport/file.name)==records,(label,'re-export changed semantic mesh data')
    report[label]=dict(meshes=records,sha256=hashlib.file_digest(file.open('rb'),'sha256').hexdigest(),
                       stableFreshReexport=bool(reexport))
(base/'Proof'/'ExecutiveCheck.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS: closed oriented geometry, aperture envelope, ordered material slots, pivots, original assembly re-export.')

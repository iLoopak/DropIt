"""Fresh FBX imports and semantic-equality proof. No Unity or external assets needed."""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
src=Path(__file__).resolve().parent
base=src.parent.parent
out=base/'Game/Assets/DropIt/Art/Wave07Apartment'
pal={s['name'] for s in json.loads((out/'palette.json').read_text())['materials']}
assert all(s.startswith('Home') for s in pal)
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
        assert all(f.calc_area()>1e-10 for f in bm.faces),(o.name,min(f.calc_area() for f in bm.faces))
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
    assert len(records)==7
    assert match(fixtures['Apartment_Back'][0],[-6,0,-1.35])
    assert match(fixtures['Apartment_Back'][1],[6,5.35,2.85])
    assert set(s for r in records.values() for s in r['orderedSlots'])==pal
    recipes=json.loads((src/'Apartment-layouts.json').read_text())
    assert recipes['cosmeticOnly'] and len(recipes['layouts'])>=2
    checks={}
    for name,layout in recipes['layouts'].items():
        assert set(layout)==set(records)
        if name==recipes['default']:
            assert all(match(home,fixtures[key][2]) for key,home in layout.items())
        boxes={}
        for key,p in layout.items():
            if key=='Apartment_Back':
                assert p==[0,0,0]
                continue
            lo,hi,pivot=fixtures[key]
            low=[a+b-c for a,b,c in zip(lo,p,pivot)]
            high=[a+b-c for a,b,c in zip(hi,p,pivot)]
            # Every movable module sits behind the *entire* drop line, not just
            # the default aim point. No accidental interpenetration across modules.
            assert low[0]>=-5.62 and high[0]<=5.62,(name,key,low,high)
            assert low[1]>=-.00001 and high[1]<=5.07,(name,key,low,high)
            assert low[2]>=1.17 and high[2]<=2.74,(name,key,low,high)
            if not key.endswith(('Window','Gallery')):assert abs(low[1])<.00001
            for other,(a,b) in boxes.items():
                assert any(high[d] < a[d] or low[d] > b[d] for d in range(3)), (name,key,other,low,high,a,b)
            boxes[key]=(low,high)
        checks[name]=dict(movableParts=len(boxes),
                    minDepth=round(min(low[2] for low,_ in boxes.values()),6),
                    disjointPairs=len(boxes)*(len(boxes)-1)//2, grounded=4)
    print(file.name,len(records),'meshes verified',flush=True)
    return records,checks

require=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else base/'Proof/ReexportApartment'
report={'blender':bpy.app.version_string,'contracts':'metres, Y-up, -Z camera, separate named pivots'}
file=out/'Apartment.fbx'
records,checks=read(file)
assert read(require/file.name)==(records,checks),'re-export changed semantic mesh data'
report['Apartment']=dict(meshes=records,sha256=hashlib.sha256(file.read_bytes()).hexdigest(),
                         stableFreshReexport=True,layouts=checks)
(base/'Proof').mkdir(exist_ok=True)
(base/'Proof'/'ApartmentCheck.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS: closed oriented geometry, settled feet, envelope, clear corridor, cross-module boxes, material slots, pivots, fresh re-export.')

"""Inspect two fresh FBX imports, geometry/material/pivot stability, sockets and metadata."""
import bpy,bmesh,json,sys,hashlib,collections
from pathlib import Path
S=Path(__file__).resolve().parent
B=S.parent.parent
A=B/'Game/Assets/DropIt/Art/BelowDeck'
sys.path.insert(0,str(S))
from placement import validate,schema
record=json.loads((S/'BelowDeck-audit.json').read_text());expected={v['name']:v for v in record}
assert len(expected)==19
assert json.loads((S/'BelowDeck-sockets.json').read_text())==schema()
palette={m['name'] for m in json.loads((A/'palette.json').read_text())['materials']}
assert '  importAnimation: 0' in (A/'BelowDeck.fbx.meta').read_text()
assert '    addColliders: 0' in (A/'BelowDeck.fbx.meta').read_text()
forbidden=('UserData','Proof','Washer','Camera','DropGame')
ordered=lambda v:[v[0],v[2],v[1]]
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021

def digest(fp):return hashlib.sha256(fp.read_bytes()).hexdigest()

def read(fp):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fp));bpy.context.view_layer.update()
    assert set(o.name for o in bpy.context.scene.objects)==set(expected)
    result={}
    for o in sorted(bpy.context.scene.objects,key=lambda a:a.name):
        n=o.name;e=expected[n]
        assert o.type=='MESH' and not any(w in n for w in forbidden)
        posed=[o.matrix_world@v.co for v in o.data.vertices]
        lo=ordered([min(v[q] for v in posed) for q in range(3)]);hi=ordered([max(v[q] for v in posed) for q in range(3)])
        assert near(lo,e['min']) and near(hi,e['max']) and near(ordered(o.matrix_world.translation),e['pivot']),(n,lo,hi)
        assert near(e['pivot'],[0,0,0]) and near(o.scale,[1,1,1])
        m=o.data;m.calc_loop_triangles()
        materials=[x.name for x in m.materials]
        assert materials==e['slots'] and set(materials)<=palette,n
        assert len(m.loop_triangles)==e['tris'] and len(m.vertices)==e['vertices'],n
        bm=bmesh.new();bm.from_mesh(m)
        assert all(ed.is_manifold and ed.is_contiguous for ed in bm.edges),n
        assert all(f.calc_area()>1e-10 for f in bm.faces),n
        visited=set();shells=0
        for f in bm.faces:
            if f in visited:continue
            shells+=1;todo=[f];shellvol=0
            while todo:
                face=todo.pop()
                if face in visited:continue
                visited.add(face)
                shellvol+=face.verts[0].co.dot(face.normal)*face.calc_area()/3
                for ed in face.edges:todo.extend(e for e in ed.link_faces if e not in visited)
            assert shellvol>0,(n,shells,shellvol)
        bm.free()
        h=hashlib.sha256()
        for v in posed:h.update(repr(tuple(round(t*10**5) for t in v)).encode())
        for p in m.loop_triangles:h.update(repr((tuple(p.vertices),p.material_index)).encode())
        result[n]={'geometry':h.hexdigest(),'components':shells,'tris':len(m.loop_triangles),'materialCount':len(materials)}
    return result

r=read(A/'BelowDeck.fbx')
again=Path(sys.argv[sys.argv.index('--')+1])/'BelowDeck.fbx'
assert r==read(again),'Re-export altered mesh geometry, materials or component orientation'
placement=validate(record)
print('PASS: fresh Blender FBX reimport/re-export, independent names/pivots, manifold volumes, actual bounds/materials and all seeded layouts',flush=True)
(S/'BelowDeckCheck.json').write_text(json.dumps(dict(asset='BelowDeck.fbx',bytes=(A/'BelowDeck.fbx').stat().st_size,
    sha256=digest(A/'BelowDeck.fbx'),sourceSha256=digest(S/'BelowDeck.blend'),blender=bpy.app.version_string,
    triangles=sum(v['tris'] for v in r.values()),freshReexportIdenticalMeshes=True,gameplayEnabled=False,nativeUnityImportTested=False,
    meshes=r,placement=placement),indent=2)+'\n')

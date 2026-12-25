"""FBX proof: original-only assets, import/pose/geometric equivalence and palettes."""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
S=Path(__file__).resolve().parent
B=S.parent.parent
A=B/'Game/Assets/DropIt/Art/PlantRooms'
old=B/'Game/Assets/DropIt/Art/BelowDeck'
sys.path.insert(0,str(S))
from placement import validate,document,SHARED

record=json.loads((S/'PlantRooms-audit.json').read_text());expected={v['name']:v for v in record}
shared=json.loads((S.parent/'BelowDeck/BelowDeck-audit.json').read_text())
verified=json.loads((S.parent/'BelowDeck/BelowDeckCheck.json').read_text())
assert len(expected)==15
assert json.loads((S/'PlantRooms-sockets.json').read_text())==document()
palette={m['name']:m for m in json.loads((A/'palette.json').read_text())['materials']}
assert len(palette)>=25
for label,r in palette.items():
    assert label.startswith('PT') and len(r['hex'])==7 and int(r['hex'][1:],16)>0
    assert 0<r['smoothness']<.45 and 0<=r['metallic']<=.09,r
    assert 1-r['smoothness']>=.55,r
meta=(A/'PlantRooms.fbx.meta').read_text()
assert '  importAnimation: 0' in meta and '    addColliders: 0' in meta
assert '    importCameras: 0' in meta and '    importLights: 0' in meta
forbidden=('Proof','Washer','Camera','DropGame','UG_')
ordered=lambda v:[v[0],v[2],v[1]]
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021

def digest(fp):return hashlib.sha256(fp.read_bytes()).hexdigest()

assert digest(old/'BelowDeck.fbx')==verified['sha256'],'Shared original asset no longer the audited BelowDeck'
assert set(SHARED)<=set(verified['meshes'])

def lumen(name):
    xx=palette[name]['hex'][1:];channels=[int(xx[i:i+2],16)/255 for i in (0,2,4)]
    linear=[v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in channels]
    return sum(a*b for a,b in zip(linear,(.2126,.7152,.0722)))

surface_checks={
 'rear-server-vs-rack':round(lumen('PTRear')-lumen('PTThread'),5),
 'warm-mineral-vs-oxidation':round(lumen('PTWarm')-lumen('PTOxide'),5),
 'warm-mineral-vs-server-coal':round(lumen('PTWarm')-lumen('PTSmoke'),5),
 'cool-status-vs-server-face':round(lumen('PTSignal')-lumen('PTSeal'),5),
 'minRoughness':min(1-m['smoothness'] for m in palette.values()),
 'maxRoughness':max(1-m['smoothness'] for m in palette.values())
}
assert min(v for k,v in surface_checks.items() if not k.endswith('Roughness'))>.12,surface_checks


def read(fp):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fp));bpy.context.view_layer.update()
    assert set(o.name for o in bpy.context.scene.objects)==set(expected)
    records={}
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        n=o.name;e=expected[n]
        assert o.type=='MESH' and not any(w in n for w in forbidden)
        posed=[o.matrix_world@v.co for v in o.data.vertices]
        lo=ordered([min(v[q] for v in posed) for q in range(3)]);hi=ordered([max(v[q] for v in posed) for q in range(3)])
        assert near(lo,e['min']) and near(hi,e['max']) and near(ordered(o.matrix_world.translation),e['pivot']),(n,lo,hi)
        assert near(e['pivot'],[0,0,0]) and near(o.scale,[1,1,1])
        m=o.data;m.calc_loop_triangles();materials=[x.name for x in m.materials]
        assert materials==e['slots'] and set(materials)<=set(palette),n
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
        records[n]={'geometry':h.hexdigest(),'components':shells,'tris':len(m.loop_triangles),'paints':materials}
    return records

m=read(A/'PlantRooms.fbx'); again=Path(sys.argv[sys.argv.index('--')+1])/'PlantRooms.fbx'
assert m==read(again),'Re-export altered mesh geometry, paint slots or oriented components'
layout=validate(record,shared)
print('PASS: closed original FBX parts and palettes, stable pivots/start boundaries, material contrast, shared add-on integrity, no staged solids in new path.',flush=True)
(S/'PlantRoomsCheck.json').write_text(json.dumps(dict(asset='PlantRooms.fbx',bytes=(A/'PlantRooms.fbx').stat().st_size,
    sha256=digest(A/'PlantRooms.fbx'),sourceSha256=digest(S/'PlantRooms.blend'),blender=bpy.app.version_string,
    triangles=sum(v['tris'] for v in m.values()),freshReexportIdenticalMeshes=True,gameplayEnabled=False,nativeUnityImportTested=False,
    meshes=m,sharedFBXsha256=verified['sha256'],sharedNames=SHARED,surfaceChecks=surface_checks,placement=layout),indent=2)+'\n')

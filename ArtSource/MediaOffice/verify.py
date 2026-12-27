"""Fresh FBX imports, geometry budget and art-placement contract validation."""
from pathlib import Path
from math import radians
import math
import sys
import json
import hashlib
import bpy
import bmesh
from mathutils import Matrix, Vector as V

SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
ART=BASE/'Game/Assets/DropIt/Art/MediaOffice'
PROOF=BASE/'Proof'
REEXPORT=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else PROOF/'reexport'
PLACEMENTS={
    'BoardLink':{'TelepresenceWall':('Media_Screen',(-2.14,2.166,2.256),0),
                 'ConferenceCart':('Media_Camera',(2.616,0,1.932),-8)},
    'MediaEdit':{'EditConsole':('Media_Console',(-2.704,0,1.939),0),
                 'ReelRack':('Media_Rack',(3.619,0,2.006),-2)},
}
FBXS=tuple(PLACEMENTS)+tuple(loose for room in PLACEMENTS.values() for loose in room)
ROOM_NAMES={name:{v[0] for v in group.values()}|{'Office_Back','Office_Chair','Office_Plant','Office_Cabinet'}
            for name,group in PLACEMENTS.items()}
LOOSE_NAMES={loose:part[0] for room in PLACEMENTS.values() for loose,part in room.items()}
PALETTE=[m['name'] for m in json.loads((ART/'palette.json').read_text())['materials']]
assert len(set(PALETTE))==len(PALETTE) and all(n.startswith('AvRoom') for n in PALETTE)
sha=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()

def close(a,b,tol=2.e-5): return max(abs(q-r) for q,r in zip(a,b))<tol
def game(v): return (v[0],v[2],v[1])
def stamp(v): return tuple(round(c*10**5) for c in v)
def overlap(lo,hi,low,high,tol=.001):
    return all(a<d-tol and c<b-tol for a,b,c,d in zip(lo,hi,low,high))

def geom(path):
    name=path.stem
    audit={j['name']:j for j in json.loads((SRC/(name+'-audit.json')).read_text())}
    assert set(audit)==(ROOM_NAMES.get(name) or {LOOSE_NAMES[name]})
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    bpy.context.view_layer.update()
    assert {ob.name for ob in bpy.context.scene.objects}==set(audit),name
    reports={}; worlds={}
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        assert o.type=='MESH',o.name
        m=o.data;m.calc_loop_triangles()
        xyz=[o.matrix_world@v.co for v in m.vertices]
        assert all(math.isfinite(x) for v in xyz for x in v),o.name
        lo=game([min(v[i] for v in xyz) for i in range(3)])
        hi=game([max(v[i] for v in xyz) for i in range(3)])
        p=game(o.matrix_world.translation)
        slots=[s.name for s in m.materials]
        a=audit[o.name]
        assert close(o.scale,[1,1,1]) and close(p,a['pivot']),o.name
        assert close(lo,a['min']) and close(hi,a['max']),o.name
        assert len(m.loop_triangles)==a['tris'] and len(m.vertices)==a['vertices'],o.name
        assert slots==a['slots'] and set(slots)<=set(PALETTE),o.name
        assert len(m.corner_normals)==len(m.loops),o.name
        assert all(abs(n.vector.length_squared-1)<.01 for n in m.corner_normals),o.name
        if name in PLACEMENTS:
            # Sufficient worst-case AABB separation for every triangle, not a Unity collision test.
            for tri in m.loop_triangles:
                vv=[xyz[j] for j in tri.vertices]
                assert (max(v.x for v in vv)<-4.15 or min(v.x for v in vv)>4.15 or
                        min(v.y for v in vv)>=1.17),(name,o.name,tuple(map(tuple,vv)))
            if o.name=='Office_Back':
                assert close(lo,(-6,0,-1.35)) and close(hi,(6,5.35,2.85)),name
            elif o.name.startswith('Media_'):
                assert lo[2]>=1.24 and hi[2]<=2.74,(o.name,lo,hi)
            assert all(a>=l-.00002 and b<=h+.00002 for a,b,l,h in zip(lo,hi,(-6,0,-1.35),(6,5.35,2.85)))
        else:
            assert close(p,(0,0,0)) and abs(lo[1])<.003,(name,p,lo)
        # Interlock check: grouped decorative solids may interpenetrate by design within a model,
        # but are never open, degenerate, inconsistently wound or zero-volume.
        bm=bmesh.new();bm.from_mesh(m)
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges),o.name
        assert all(f.calc_area()>1e-10 for f in bm.faces),o.name
        visited=set();shells=0
        for f in bm.faces:
            if f in visited:continue
            vol=0.;shells+=1;todo=[f]
            while todo:
                face=todo.pop()
                if face in visited:continue
                visited.add(face)
                vol+=face.calc_center_median().dot(face.normal)*face.calc_area()/3
                for e in face.edges:
                    todo.extend(a for a in e.link_faces if a not in visited)
            assert vol>1e-11,(path.name,o.name,shells,vol)
        bm.free()
        data=hashlib.sha256()
        for v in xyz:data.update(repr(stamp(v)).encode())
        for tri in m.loop_triangles:data.update(repr((tuple(tri.vertices),tri.material_index)).encode())
        for n in m.corner_normals:data.update(repr(stamp(n.vector)).encode())
        worlds[o.name]=xyz
        reports[o.name]={"slots":slots,"triangles":len(m.loop_triangles),"closedShells":shells,
                         "min":a["min"],"max":a["max"],"pivot":a["pivot"],"meshDigest":data.hexdigest()}
    objs=[o for key,o in reports.items() if key!='Office_Back']
    for i,one in enumerate(objs):
        for two in objs[i+1:]:
            assert not overlap(one['min'],one['max'],two['min'],two['max']),(name,'overlap',one['min'],two['min'])
    tri=sum(j['triangles'] for j in reports.values()); slot=sum(len(j['slots']) for j in reports.values())
    assert tri<=(30000 if name in PLACEMENTS else 10000) and slot<=(46 if name in PLACEMENTS else 12), (name,tri,slot)
    print(f'{name}: {tri:,} triangles / {slot} slots, {len(reports)} named meshes')
    return reports,worlds


def validate_base_dressing(name,bounds):
    # Mirrors c41aa73 FloorDressing and Bay.SafeNudge for the streamed
    # shell's untranslated own meshes. Not the post-impact cosmetics.
    def shifted(rec,dx):
        p,q=rec['min'],rec['max']
        return [p[0]+dx,*p[1:]],[q[0]+dx,*q[1:]]
    def position(rec,x):
        lo,hi=rec['min'],rec['max']
        d=min(5.8-hi[0],max(-5.8-lo[0],x))
        if lo[2]<1.17 and lo[0]+d<4.15 and hi[0]+d> -4.15:
            d=0
        return shifted(rec,d)
    stock=[
        (SRC.parent/'Wave0/Desk-audit.json',(-1.2,0,1.2)),
    ] if name=='MediaEdit' else [
        (SRC.parent/'Wave07Office/ConferenceFixture-audit.json',(-1.2,0,1.2)),
        (SRC.parent/'Wave06/ExecutiveDesk-audit.json',(-.52,0,.52)),
    ]
    furniture=[o for k,o in bounds.items() if k not in ('Office_Back','Office_Chair','Office_Plant')]
    cases=0
    for a in range(-2,3):
        for b in range(-2,3):
            place=[position(bounds['Office_Chair'],.34*a),position(bounds['Office_Plant'],.27*b)]
            assert not overlap(*place[0],*place[1])
            for lo,hi in place:
                assert lo[0]>=-5.603 and hi[0]<=5.603,(name,a,b,lo,hi,'inside wall')
                assert lo[2]>=1.17 or hi[0]<=-4.15 or lo[0]>=4.15,(name,lo,hi)
                assert all(not overlap(lo,hi,k['min'],k['max']) for k in furniture),(name,a,b,lo,hi)
            place.extend((f['min'],f['max']) for f in furniture)
            for fab,rail in stock:
                parts=json.loads(fab.read_text())
                for x in rail:
                    for part in parts:
                        orig=shifted(part,x)
                        assert all(not overlap(lo,hi,*orig) for lo,hi in place),(name,part['name'],a,b,x)
                    cases+=1
    return {'dressingCases':25,'stockRestingFixtureCases':cases,
            'proven':'untransformed prefab rest envelopes; no simulated animation'}

report={'baseline':'c41aa738caa09ed3dae79b3ffe8830b6890de665','blender':bpy.app.version_string,
        'test':'Offline Blender import/manual-source re-export; no assertion about Unity',
        'originalSourceSha256':sha(SRC/'MediaOffice.blend'),'paletteSha256':sha(ART/'palette.json'),'exports':{}}
points={}
for label in FBXS:
    file=ART/(label+'.fbx')
    meta=(ART/(label+'.fbx.meta')).read_text()
    assert all(x in meta for x in ('addColliders: 0','globalScale: 1','bakeAxisConversion: 0','importAnimation: 0'))
    assert b'/Users/' not in file.read_bytes()
    r,p=geom(file)
    again,_=geom(REEXPORT/file.name)
    assert r==again,(label,'re-export changed semantic data')
    report['exports'][label]={'sha256':sha(file),'stableReexport':True,'meshes':r}
    points[label]=p

for label,modules in PLACEMENTS.items():
    for loose,(part,pitch,yaw) in modules.items():
        offset=V(game(pitch)); m=Matrix.Rotation(radians(yaw),3,'Z')
        original=points[loose][part]
        embedded=points[label][part]
        assert len(original)==len(embedded)
        error=max((offset+m@from_o-to_o).length for from_o,to_o in zip(original,embedded))
        assert error<3e-5,(loose,error)
        report['exports'][label]['meshes'][part]['placementVerification']={'looseExport':loose,'maxVertexDeltaM':round(error,9)}
    report['exports'][label]['restingDressing']=validate_base_dressing(label,report['exports'][label]['meshes'])
    print(label+' assembly matches independent props; 25 base-dressing pairs clear stock resting fixture(s).')
PROOF.mkdir(exist_ok=True)
(PROOF/'MediaOfficeCheck.json').write_text(json.dumps(report,indent=2)+'\n')
print('PASS: FBX ×6, repeatable import, 4 embedded mesh equivalences, valid norms, metre pivots, bounded slots.')

"""Fresh FBX, exact opening geometry and optional side lane analysis (no hit solver)."""
from pathlib import Path
import math
import sys
import json
import hashlib
import bpy
import bmesh
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
ART=BASE/'Game/Assets/DropIt/Art/GarageBreakKit'
PROOF=BASE/'Proof'
OUT='GarageBreakKit.fbx'
REEXPORT=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else PROOF/'reexport'
SPEC=json.loads((SRC/'ContactCandidate.json').read_text())
NAMES=[SPEC['intact'],*SPEC['authoredBreakPieces']]
ROWS={r['name']:r for r in json.loads((SRC/'GarageBreakKit-audit.json').read_text())}
PALETTE={o['name'] for o in json.loads((ART/'palette.json').read_text())['materials']}
sha=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<2e-5
stamp=lambda v:tuple(round(q*1e5) for q in v)
game=lambda v:(v[0],v[2],v[1])

def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path));bpy.context.view_layer.update()
    assert {o.name for o in bpy.context.scene.objects}==set(NAMES)
    record={}; geometry={}
    for o in sorted(bpy.context.scene.objects,key=lambda o:o.name):
        assert o.type=='MESH',o.name
        m=o.data;m.calc_loop_triangles()
        xyz=[o.matrix_world@v.co for v in m.vertices]
        faces=[tuple(t.vertices) for t in m.loop_triangles]
        keep=[m.materials[t.material_index].name!='GSBFracture' for t in m.loop_triangles]
        row=ROWS[o.name]
        lo=game([min(v[i] for v in xyz) for i in range(3)])
        hi=game([max(v[i] for v in xyz) for i in range(3)])
        p=game(o.matrix_world.translation)
        assert near(o.scale,(1,1,1)) and near(p,row['pivot']) and near(lo,row['min']) and near(hi,row['max'])
        assert all(lo[i]-1e-5<=p[i]<=hi[i]+1e-5 for i in range(3)),o.name
        assert len(m.vertices)==row['vertices'] and len(m.loop_triangles)==row['tris']
        slots=[s.name for s in m.materials]
        assert slots==row['slots'] and set(slots)<=PALETTE
        assert len(m.corner_normals)==len(m.loops) and all(abs(n.vector.length_squared-1)<.01 for n in m.corner_normals)
        bm=bmesh.new();bm.from_mesh(m);seen=set();closed=0;volume=0.
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges),o.name
        assert all(f.calc_area()>1e-10 for f in bm.faces),o.name
        for f in bm.faces:
            if f in seen:continue
            local_v=0.;closed+=1;todo=[f]
            while todo:
                face=todo.pop()
                if face in seen:continue
                seen.add(face)
                local_v+=face.calc_center_median().dot(face.normal)*face.calc_area()/3
                for e in face.edges:todo.extend(f for f in e.link_faces if f not in seen)
            assert local_v>1e-11,(o.name,closed,local_v)
            volume+=local_v
        bm.free()
        d=hashlib.sha256()
        for v in xyz:d.update(repr(stamp(v)).encode())
        for t in m.loop_triangles:d.update(repr((tuple(t.vertices),t.material_index)).encode())
        for n in m.corner_normals:d.update(repr(stamp(n.vector)).encode())
        record[o.name]={**row,'closedComponents':closed,'sumOfComponentVolumesM3':volume,'semanticDigest':d.hexdigest()}
        geometry[o.name]=(xyz,faces,keep)
    return record,geometry

def face_surface(geometry):
    vs=[]; fs=[]
    for coords,faces,keep in geometry:
        start=len(vs); vs.extend(coords)
        fs.extend(tuple(start+i for i in face) for face,k in zip(faces,keep) if k)
    return vs,fs

def nearest_surface_distance(first,other):
    vs,faces=first
    hull=BVHTree.FromPolygons(*other,all_triangles=True,epsilon=1e-6)
    max_gap=0.;n=0
    for face in faces:
        a,b,c=(vs[j] for j in face)
        queries=(a,b,c,(a+b)*.5,(b+c)*.5,(c+a)*.5,(a+b+c)*(1./3))
        for p in queries:
            loc,normal,index,gap=hull.find_nearest(p,1e-4)
            assert gap is not None,('reconstructed surface gap',tuple(p))
            max_gap=max(max_gap,gap);n+=1
    return n,max_gap

def seam(d):
    x,faces,keep=d
    seams=[face for face,k in zip(faces,keep) if not k]
    pts={stamp(x[i]) for face in seams for i in face}
    vec=V((0,0,0));area=0
    for face in seams:
        a,b,c=(x[i] for i in face)
        v=(b-a).cross(c-a)*.5
        area+=v.length;vec+=v
    return pts,area,vec

def reconstruct(record,g):
    original=face_surface([g[NAMES[0]]]); split=face_surface([g[k] for k in NAMES[1:]])
    verts_a,area_a,normal_a=seam(g[NAMES[2]])
    verts_b,area_b,normal_b=seam(g[NAMES[3]])
    assert verts_a==verts_b and len(verts_a)>=6 and abs(area_a-area_b)<3e-7
    assert (normal_a+normal_b).length<3e-7
    forward=nearest_surface_distance(original,split)
    back=nearest_surface_distance(split,original)
    volumes={k:v['sumOfComponentVolumesM3'] for k,v in record.items()}
    difference=abs(volumes[NAMES[0]]-sum(volumes[k] for k in NAMES[1:]))
    assert difference<3e-6,volumes
    return {'matchingJointVertices':len(verts_a),'jointAreaM2':area_a,'sumOfComponentVolumesDeltaM3':difference,
            'nearestSurfaceQueries':forward[0]+back[0],'maxExteriorSampleDeltaM':max(forward[1],back[1])}

def point_in_triangle(px,pz,vs):
    (x1,y1),(x2,y2),(x3,y3)=vs
    det=(y2-y3)*(x1-x3)+(x3-x2)*(y1-y3)
    if abs(det)<1e-9:return False
    a=((y2-y3)*(px-x3)+(x3-x2)*(pz-y3))/det
    b=((y3-y1)*(px-x3)+(x1-x3)*(pz-y3))/det
    return min(a,b,1-a-b)>=-1e-5

def clearance(record,geometry):
    bounds=record[NAMES[0]]
    lo,hi=bounds['min'],bounds['max']
    assert max(abs(lo[0]),abs(hi[0]))<=.55 and max(abs(lo[2]),abs(hi[2]))<=.38+1e-6
    assert abs(lo[1])<.001 and abs(hi[1]-1.15)<1e-5
    xyz,faces,_=geometry[NAMES[0]]
    top=[]
    for f in faces:
        coords=[xyz[k] for k in f]
        if all(abs(q.z-1.15)<=2e-5 for q in coords):top.append([(x,y) for x,y,z in coords])
    points=[(x/20,z/20) for x in range(-9,10) for z in range(-6,7)]
    assert all(any(point_in_triangle(x,z,f) for f in top) for x,z in points)
    old=SRC.parent/'BelowDeck'
    kit=json.loads((old/'BelowDeck-sockets.json').read_text())['kits']['garage']['maintenance']
    dims={r['name']:r for r in json.loads((old/'BelowDeck-audit.json').read_text())}
    washer=json.loads((SRC.parent/'Wave0/Washer-audit.json').read_text())
    wash_half=max(abs(r[k][0]) for r in washer for k in ('min','max'))
    # Worst sphere for an arbitrary rotation about the authored washer pivot,
    # conservative for the visual straight-line test. No gameplay solver.
    wash_sphere=max(math.sqrt(sum(max(abs(r['min'][i]),abs(r['max'][i]))**2 for i in range(3))) for r in washer)
    layouts=[]
    for m in SPEC['mounts']:
        x,y,z=m['pose'];sign=1 if x>0 else -1
        art_lo=[o+d for o,d in zip(lo,m['pose'])];art_hi=[o+d for o,d in zip(hi,m['pose'])]
        bounds_clear={r['id']:max(max(l-b,a-h) for l,b,a,h in zip(art_lo,
            [u+d for u,d in zip(dims[r['asset']]['max'],(sign*r['pose'][0],r['pose'][1],r['pose'][2]))],
            [u+d for u,d in zip(dims[r['asset']]['min'],(sign*r['pose'][0],r['pose'][1],r['pose'][2]))],
            art_hi)) for r in kit['modules']}
        assert min(bounds_clear.values())>.6
        lane=2.4*sign
        overlap=min(art_hi[0],lane+wash_half)-max(art_lo[0],lane-wash_half)
        centerGap=min(abs(art_lo[0]),abs(art_hi[0]))-wash_half
        farGap=min(abs(art_lo[0]+lane),abs(art_hi[0]+lane))-wash_sphere
        assert overlap>.40 and centerGap>.2 and farGap>1.5,(overlap,centerGap,farGap)
        layouts.append(dict(side=m['side'],mount=m['pose'],intendedNearLaneX=lane,nearLaneUprightXOverlapM=overlap,
            centeredUprightBypassGapM=centerGap,farSideAnyVisualRotationGapM=farGap,minDistanceFromExistingRearAABBsM=min(bounds_clear.values())))
    return {'uprightWasherArtHalfWidthM':wash_half,'conservativeRotatingWasherSphereRadiusM':wash_sphere,
            'actualFlatLidSupportSamples':len(points),'mounts':layouts,'solverCheck':False}

def main():
    for flag in ('addColliders: 0','preserveHierarchy: 1','importAnimation: 0','bakeAxisConversion: 0'):
        assert flag in (ART/(OUT+'.meta')).read_text(),flag
    a,g=read(ART/OUT)
    b,_=read(REEXPORT/OUT)
    assert a==b
    assert a[NAMES[0]]['tris']<=4300 and sum(a[n]['tris'] for n in NAMES[1:])<=4400
    result=dict(blender=bpy.app.version_string,nativeUnity=False,solverPresent=False,stableFreshReexport=True,
        exportSha256=sha(ART/OUT),sourceSha256=sha(SRC/'GarageBreakKit.blend'),paletteSha256=sha(ART/'palette.json'),
        geometry=a,reconstruction=reconstruct(a,g),laneEnvelope=clearance(a,g))
    PROOF.mkdir(exist_ok=True)
    (PROOF/'GarageBreakKitCheck.json').write_text(json.dumps(result,indent=2)+'\n')
    print('PASS:',result['reconstruction'],result['laneEnvelope'],flush=True)
if __name__=='__main__':main()

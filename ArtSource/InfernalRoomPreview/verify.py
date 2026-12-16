"""Independent authored mesh, replacement bounds and source-parity check."""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S=Path(__file__).resolve().parent
R=S.parent.parent
D=S.parent/'InfernalDocket'
G=R/'Game/Assets/DropIt/Art/InfernalRoomPreview'
N='InfernalRoomPreview'
F={x['mesh']:x['xyz'] for x in json.loads((S/'Mounts.json').read_text())['mounts']}
E={s['name']:s for s in json.loads((S/(N+'-audit.json')).read_text())}
assert set(E)==set(F)=={'IF_Vestibule','IF_RecordsGate','IFR_AshGate','IFR_ReturnBank','IFR_Window666'}
P=G/(N+'.fbx')
M={s['name']:s for s in json.loads((G/'palette.json').read_text())['materials']}
assert set(M)==set(x for q in E.values() for x in q['slots'])
assert all(0<=m['emissionMultiplier']<=.85 for m in M.values())
assert all(x in (G/(N+'.fbx.meta')).read_text() for x in ('addColliders: 0','importLights: 0','importCameras: 0','importAnimation: 0'))
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021
digest=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(S/(N+'.blend')))
sc=bpy.context.scene
assets=sc.collection.children[N]
bpy.ops.object.select_all(action='DESELECT')
for o in sorted(assets.objects,key=lambda o:o.name):
    assert o.name in E and o.type=='MESH' and not o.constraints and not o.modifiers and not o.animation_data,o
    assert near(o.location,(0,0,0)) and near(o.scale,(1,1,1)),o
    o.select_set(True);bpy.context.view_layer.objects.active=o
test=out/'InfernalRoomPreview-reimport.fbx'
bpy.ops.export_scene.fbx(filepath=str(test),use_selection=True,object_types={'MESH'},
    axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,
    bake_anim=False,path_mode='RELATIVE')
def load(p):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(p))
    bpy.context.view_layer.update()
    return bpy.context.scene.objects

def verts(o):
    v=[o.matrix_world@q.co for q in o.data.vertices]
    return [Vector((p.x,p.z,p.y)) for p in v]

def tris(o):
    o.data.calc_loop_triangles()
    return [tuple(t.vertices) for t in o.data.loop_triangles]

def moved(v,pos,scale=(1,1,1)):
    return [Vector(tuple(o+p*q for o,p,q in zip(pos,scale,a))) for a in v]

def bounds(v):
    return [min(p[i] for p in v) for i in range(3)]+[max(p[i] for p in v) for i in range(3)]

def mesh_read(path):
    stamp={};geometry={};os=load(path)
    assert set(o.name for o in os)==set(E)
    for o in sorted(os,key=lambda o:o.name):
        n=o.name
        assert o.type=='MESH' and near(o.location,(0,0,0)) and near(o.scale,(1,1,1)),n
        v,t=verts(o),tris(o)
        a=bounds(v);ref=E[n]
        paint=[m.name for m in o.data.materials]
        assert len(t)==ref['tris'] and len(v)==ref['vertices'] and set(paint)==set(ref['slots']) and near(a,ref['min']+ref['max']),(n,len(t),len(v),paint,a,ref)
        bm=bmesh.new();bm.from_mesh(o.data)
        assert all(g.is_manifold and g.is_contiguous for g in bm.edges),n
        assert all(f.calc_area()>1e-10 for f in bm.faces),n
        read=set();comp=0
        for f in bm.faces:
            if f in read:continue
            stack=[f];vol=0;comp+=1
            while stack:
                x=stack.pop()
                if x in read:continue
                read.add(x);vol+=x.verts[0].co.dot(x.normal)*x.calc_area()/3
                for g in x.edges:stack.extend(g.link_faces)
            assert vol>0,(n,comp,vol)
        bm.free()
        d=hashlib.sha256()
        vv=[tuple(round(c*10**5) for c in p) for p in v]
        faces=[]
        for q in o.data.loop_triangles:
            face=tuple(vv[i] for i in q.vertices)
            faces.append((min(face[j:]+face[:j] for j in range(3)),paint[q.material_index]))
        for term in sorted(faces):d.update(repr(term).encode())
        stamp[n]=dict(tris=len(t),components=comp,slots=sorted(paint),vertices=len(v),geometry=d.hexdigest())
        geometry[n]=(v,t)
    return stamp,geometry

stamp,meshes=mesh_read(P)
assert stamp==mesh_read(test)[0],'FBX geometry, paint or axes were changed on re-export'
old=json.loads((D/'InfernalDocketCheck.json').read_text())['parts']
for n in old:assert old[n]==stamp[n],('verified original alcove changed',n)
poses={}
bv={}
for key,xyz in F.items():
    v,t=meshes[key];w=moved(v,xyz);a=bounds(w)
    lo,hi=a[:3],a[3:]
    assert -.003<=lo[1]<hi[1]<=5.30 and -5.8<=lo[0]<hi[0]<=5.8 and 1.24<=lo[2]<hi[2]<=2.75,(key,a)
    poses[key]=a;bv[key]=BVHTree.FromPolygons(w,t,all_triangles=True)
checks=0
for n in ('IF_Vestibule','IF_RecordsGate'):
    for small in old:
        checks+=1;a=bv[n].overlap(bv[small])
        assert not a,('interior façade occludes preserved module geometry',n,small,len(a),a[:4])
budget=sum(item['tris'] for item in stamp.values())
assert budget<=26000,budget
data=dict(base='0867d6f981024ab3950e87376ab273ea3170657d',parts=stamp,placedAabbs=poses,
    baseKitFingerprint=digest(D/'InfernalDocket.fbx'),sha256=digest(P),sourceBlendSha256=digest(S/(N+'.blend')),
    bytes=P.stat().st_size,exactAlcoveMeshes=3,componentCount=len(F),firstPartyWallModules=2,
    wallToAlcovePairsWithoutIntersection=checks,decorativeTriangles=budget,
    physicsChanges=False,nativeUnity=False)
(S/'InfernalRoomPreviewCheck.json').write_text(json.dumps(data,indent=2)+'\n')
print(f'PASS five real meshes, {budget} triangles, inherited exact three docket meshes; {checks} wall-to-docket clearance checks, bounded rear placement and matching FBX')

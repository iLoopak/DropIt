"""Verify the shipped candidate .blend/FBX against the real stock fossil bay.

No Unity, collisions, currencies, user data or trial activation are evaluated
or changed. Exceptions abort with --python-exit-code 1.
"""
import bpy,bmesh,json,sys,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S=Path(__file__).resolve().parent
R=S.parent.parent
sys.path.insert(0,str(S))
from stage import manifest,F,OPEN,CLERK,FOSSIL
E={s['name']:s for s in json.loads((S/'InfernalDocket-audit.json').read_text())}
assert set(n for n,v in F)==set(E)
assert set(E)=={'IFR_AshGate','IFR_ReturnBank','IFR_Window666'}
assert json.loads((S/'InfernalDocket-sockets.json').read_text())==json.loads(json.dumps(manifest()))
P=S/'InfernalDocket.fbx'
M={s['name']:s for s in json.loads((S/'palette.json').read_text())['materials']}
assert set(M)==set(x for q in E.values() for x in q['slots'])
assert len(M)<=15 and all(k.startswith('IFR') and 0<=m['emissionMultiplier']<=.85 for k,m in M.items())
hot=list(sorted(k for k,m in M.items() if m['emissionMultiplier']>0))
assert hot==['IFRHeat','IFRLava','IFRSign','IFRSpark'],hot
hash_of=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021
# Inspect / re-export baked geometry, never interact with authoring source data.
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(S/'InfernalDocket.blend'))
sc=bpy.context.scene
assets=sc.collection.children['InfernalDocket']
lc=bpy.context.view_layer.layer_collection.children[assets.name];lc.hide_viewport=False
bpy.ops.object.select_all(action='DESELECT')
for o in sorted(assets.objects,key=lambda o:o.name):
    assert o.name in E and o.type=='MESH' and not o.constraints and not o.modifiers and not o.animation_data,o
    assert o.name.startswith('IFR_') and near(o.location,(0,0,0)) and near(o.scale,(1,1,1)),o
    o.select_set(True);bpy.context.view_layer.objects.active=o
test=out/'InfernalDocket-reimport.fbx'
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
assert stamp==mesh_read(test)[0],'re-export changed paint, coordinates, topology, or scaling'
poses={}
trees={}
for n,p in F:
    v,t=meshes[n]
    vv=moved(v,p);a=bounds(vv)
    assert all(v>=bound+.002 for v,bound in zip(a[:3],OPEN[:3])) and all(v<=bound-.002 for v,bound in zip(a[3:],OPEN[3:])),(n,a)
    poses[n]=a
    trees[n]=BVHTree.FromPolygons(vv,t,all_triangles=True)

def clip(v,axis,at,sgn):
    result=[]
    if not v:return result
    for p,q in zip(v,v[1:]+v[:1]):
        a=(p[axis]-at)*sgn>=0;b=(q[axis]-at)*sgn>=0
        if a:result.append(p)
        if a!=b:result.append(p.lerp(q,(at-p[axis])/(q[axis]-p[axis])))
    return result

def intersects(v,box):
    padding=.0006
    for i in range(3):
        v=clip(v,i,box[i]-padding,1)
        v=clip(v,i,box[i+3]+padding,-1)
        if not v:return False
    return True

deep=R/'Game/Assets/DropIt/Art/DeepJourney/DeepJourney.fbx'
deepsha=hash_of(deep)
assert deepsha==json.loads((S.parent/'DeepJourney/DeepJourneyCheck.json').read_text())['sha256']
os=load(deep);total=0
for n,p,s in (('DY_Fossil',(0,0,0),(1,1,1)),FOSSIL):
    v=moved(verts(os[n]),p,s)
    for t in tris(os[n]):
        u=[v[k] for k in t];a=bounds(u);total+=1
        for name,b in poses.items():
            if any(a[i+3]<b[i]-.0006 or a[i]>b[i+3]+.0006 for i in range(3)):continue
            assert not intersects(u,b),('stock shell intersects mounted envelope',n,name,[list(q) for q in u])
old=R/'Game/Assets/DropIt/Art/InfernalOffice/InfernalOffice.fbx'
os=load(old);n,p,s=CLERK
o=os[n]
clerk=BVHTree.FromPolygons(moved(verts(o),p,s),tris(o),all_triangles=True)
for name,tree in trees.items():
    pairs=clerk.overlap(tree)
    assert not pairs,('retained clerk overlap',name,len(pairs),pairs[:6])

def y(k):
    s=M[k]['hex'];vals=[int(s[i:i+2],16)/255 for i in (1,3,5)]
    lin=[c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in vals]
    return sum(a*b for a,b in zip(lin,(.2126,.7152,.0722)))
contrast={
    'number/background':round((y('IFRSign')+.05)/(y('IFRSoot')+.05),2),
    'lava/grating':round((y('IFRLava')+.05)/(y('IFRIron')+.05),2)
}
assert min(contrast.values())>=4.0,contrast
tot=sum(item['tris'] for item in stamp.values())
assert tot<14000,tot
report=dict(base=manifest()['witnessBase'],parts=stamp,placedAabbs=poses,
    bytes=P.stat().st_size,sha256=hash_of(P),sourceBlendSha256=hash_of(S/'InfernalDocket.blend'),
    deepSha256=deepsha,stockClerkSha256=hash_of(old),unchangedStockTrianglesChecked=total,
    legacyClerkOverlaps=0,integrated=False,rebuiltMeshEquivalent=True,unityTested=False,
    decorativeTriangles=tot,contrastInSourceSwatches=contrast)
(S/'InfernalDocketCheck.json').write_text(json.dumps(report,indent=2,ensure_ascii=False)+'\n')
print(f'PASS {tot} triangles, 3 closed-mesh assets, matching re-export, {total} stock shell/rib triangles clear, retained clerk clear, palette ratios {contrast}',flush=True)

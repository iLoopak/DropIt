"""Fresh FBX, same assembled parts, exact foreclip pocket and emitted X silhouettes."""
from pathlib import Path
from collections import Counter
import bisect,bmesh,bpy,hashlib,json,math,sys,itertools

S=Path(__file__).resolve().parent
R=S.parents[1]
A=R/'Game/Assets/DropIt/Art'
file=A/'ClericalContactPair/ClericalContactPair.fbx'
out=R/'Game/Assets/DropIt/Runtime/ClericalSmashRoster.Profile.cs'
audit={x['name']:x for x in json.loads((S/'ClericalContactPair-audit.json').read_text())}
palette={x['name'] for x in json.loads((file.parent/'palette.json').read_text())['materials']}
sha=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<3e-5
stamp=lambda p:tuple(round(q*1e6) for q in p)

def read(fbx,check=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx));bpy.context.view_layer.update()
    result={}
    for ob in bpy.context.scene.objects:
        assert ob.type=='MESH',ob.name
        mesh=ob.data;mesh.calc_loop_triangles()
        xyz=[tuple((v.x,v.z,v.y)) for v in (ob.matrix_world@v.co for v in mesh.vertices)]
        loc=ob.matrix_world.translation;origin=(loc.x,loc.z,loc.y)
        tris=[tuple(xyz[i] for i in t.vertices) for t in mesh.loop_triangles]
        mats=[m.name for m in mesh.materials]
        bounds=[[round(reduce(q[i] for q in xyz),7) for i in range(3)] for reduce in (min,max)]
        counter=Counter((mats[t.material_index],tuple(sorted(stamp(xyz[i]) for i in t.vertices))) for t in mesh.loop_triangles)
        if check:
            row=audit[ob.name]
            assert near(origin,row['pivot']) and near(ob.scale,(1,1,1)),ob.name
            assert near(bounds[0],row['min']) and near(bounds[1],row['max']),(ob.name,bounds)
            assert len(tris)==row['tris'] and set(mats)==set(row['slots']) and set(mats)<=palette,(ob.name,len(tris),row['tris'],mats)
            bm=bmesh.new();bm.from_mesh(mesh)
            assert all(e.is_contiguous and e.is_manifold for e in bm.edges),ob.name
            assert all(f.calc_area()>1e-10 for f in bm.faces),ob.name
            assert bm.calc_volume(signed=True)>0
            bm.free()
        result[ob.name]=(bounds,tris,counter)
    return result

def clip(points,axis,pos,direction):
    out=[]
    for a,b in zip(points,points[1:]+points[:1]):
        p=(a[axis]-pos)*direction>=0;q=(b[axis]-pos)*direction>=0
        if p:out.append(a)
        if p!=q:
            t=(pos-a[axis])/(b[axis]-a[axis])
            out.append(tuple(x+(y-x)*t for x,y in zip(a,b)))
    return out

def prefix(tris,sign):
    vertices={};arcs=set()
    for tri in tris:
        p=[(sign*x,y) for x,y,z in tri]
        for x,y in p:vertices[x]=max(vertices.get(x,0),y)
        for a,b in zip(p,p[1:]+p[:1]):
            if b[0]<a[0]:a,b=b,a
            if a[0]<b[0] and a[1]<b[1]:arcs.add((*a,*b))
    best=0;records=[]
    for x,y in sorted(vertices.items()):
        if y>best:records.append((x,y));best=y
    xs=[x for x,y in records]
    # A rising edge whose high endpoint is already at or under a solid
    # vertex to its left can never control any half-plane cut.
    def step(x):
        i=bisect.bisect_right(xs,x)-1
        return records[i][1] if i>=0 else 0
    arcs=sorted(a for a in arcs if a[3]>step(a[0]))
    def find(u):
        b=step(u)
        for x,y,z,w in arcs:
            if x<=u<=z and w>b:b=max(b,y+(u-x)*(w-y)/(z-x))
        return b
    return records,arcs,find

def prove_stock():
    # Static back and cabinets cannot enter the new foreground. In the
    # actual StreamedRoom the chair drifts only in X plus yaw, and plant rolls
    # about its Z pivot after the slab impact. Bound those animations even
    # with the largest allowed shove rather than assuming a parked chair.
    maxyaw=math.radians(23.25) # .26*(33 + 1.88*(19+11))
    maxroll=math.radians(2.286) # 1.8*(1+.27)
    # Independently tie the conservative transform constants to source code.
    runtime=R/'Game/Assets/DropIt/Runtime'
    assert 'seat.Yaw*.26f' in (runtime/'StreamedCutaway.cs').read_text()
    assert '1.8f*motion.Leaves(t)' in (runtime/'StreamedCutaway.cs').read_text()
    assert 'if(b.min.z+relative.z<1.17f' in (runtime/'Miniature.cs').read_text()
    proof=[]
    for shell in ('CopyRoom','Dispatch'):
        data=read(A/'Wave07Office'/f'{shell}.fbx')
        source={a['name']:a for a in json.loads((S.parent/'Wave07Office'/f'{shell}-audit.json').read_text())}
        assert data.keys()==source.keys()
        chair=source['Office_Chair']['pivot']
        chair_min=float('inf')
        for tri in data['Office_Chair'][1]:
            for x,y,z in tri:
                a=x-chair[0];b=z-chair[2]
                # Actual analytic extrema of the yaw transform of every
                # imported vertex; X nudge and shove have no effect on Z.
                phases=[-maxyaw,maxyaw]
                q=(math.atan2(a,b)+2*math.pi)%(2*math.pi)-math.pi
                if -maxyaw<=q<=maxyaw:phases.append(q)
                chair_min=min(chair_min,chair[2]+min(a*math.sin(t)+b*math.cos(t) for t in phases))
        assert chair_min>1.075,(shell,chair_min)
        plant=source['Office_Plant']
        inward=(plant['max'][1]-plant['pivot'][1])*math.sin(maxroll)+max(abs(plant[k][0]-plant['pivot'][0]) for k in ('min','max'))*(1-math.cos(maxroll))
        assert 4.15-inward>4.023,(shell,inward)
        assert plant['min'][0]>4.15 or plant['max'][0]<-4.15
        static=0
        for name in ('Office_Back','Office_Cabinet'):
            for tri in data[name][1]:
                front=tri
                for a,b,d in [(0,-4.02,1),(0,4.02,-1),(1,.006,1),(1,3.8,-1),(2,-1.35,1),(2,1.07,-1)]:
                    if not front:break
                    front=clip(front,a,b,d)
                assert not front,(shell,name,tri)
                static+=1
        proof.append(dict(shell=shell,staticTrianglesChecked=static,
            minimumChairZDuringYawM=round(chair_min,7),minimumPlantXWithNudgeAndRollM=round(4.15-inward,7)))
    return proof

def equals_pose(a,b):
    # Re-imported piece pivots may round a point across an integer micro-metre
    # boundary. Match the small residual by material and exact same triangle
    # within 1 micro-metre per coordinate; no Hausdorff shortcut/relabelling.
    remaining=b-a
    delta=0
    for (mat,pts),n in (a-b).items():
        for _ in range(n):
            key=None
            for other,count in remaining.items():
                om,op=other
                if count<1 or om!=mat:continue
                for perm in itertools.permutations(op):
                    d=max(abs(x-y) for v,w in zip(pts,perm) for x,y in zip(v,w))
                    if d<=1:key=other;delta=max(delta,d);break
                if key is not None:break
            assert key is not None,(mat,pts)
            remaining[key]-=1
    assert remaining.total()==0
    return delta

def generated(models):
    checks=0
    rows=['// Generated from the native-metric FBX by ArtSource/ClericalContactPair/verify.py.',
      'namespace DropIt','{','    internal sealed partial class ClericalSmashRoster','    {']
    families=(('CCP_Shredder','Bin','Head'),('CCP_Scale','Stand','Parcel'))
    rows+=['        internal static readonly string[][] KitNames=',
        '        {']+['            new[]{'+','.join('"'+pre+'_'+q+'"' for q in ('Intact',a,b))+'},' for pre,a,b in families]+['        };']
    names=[pre+'_'+suffix for pre,a,b in families for suffix in ('Intact',a,b)]
    rows+=['        internal static readonly int[] Triangles={'+','.join(str(len(models[n][1])) for n in names)+'};']
    fmt=lambda seq:','.join(repr(float(v)) for v in seq)
    rows+=['        internal static readonly double[,] AssetBounds=',
        '        {']+['            {'+fmt(sum(models[n][0],[]))+'},' for n in names]+['        };']
    rows+=['        static readonly double[,] IntactX=',
        '        {']+['            {'+fmt([models[p+'_Intact'][0][k][0] for k in (0,1)])+'},' for p,a,b in families]+['        };']
    rows+=['        static readonly GarageSmashRoster.Envelope[] Shapes=', '        {']
    size=0;delta=0
    for prefix_name,a,b in families:
        intact=prefix_name+'_Intact';parts=(prefix_name+'_'+a,prefix_name+'_'+b)
        bounds,tris,sig=models[intact]
        delta=max(delta,equals_pose(sig,models[parts[0]][2]+models[parts[1]][2]))
        assert .00<=bounds[0][1]<.006 and bounds[1][1]<1.4 and bounds[1][0]-bounds[0][0]<1.1
        assert max(abs(p[2]) for p in bounds)<.43
        lo=min(p[0] for tri in tris for p in tri);hi=max(p[0] for tri in tris for p in tri)
        top=max(p[1] for tri in tris for p in tri)
        left=prefix(tris,1);right=prefix(tris,-1)
        # Compare the baked envelope with direct 3D triangle clips from both
        # sides, including silhouette extrema, horizontal holes and the exact
        # .145 m launch windows. Code only consumes the compact upper trace.
        for i in range(math.floor((lo-1)*100)-1,math.ceil((hi+1)*100)+2):
            x=i*.01;l=x-1;r=x+1
            if r<=lo+1e-7 or l>=hi-1e-7:fast=0
            elif l<=lo and r>=hi:fast=top
            else:fast=left[2](r) if l<=lo else right[2](-l)
            truth=0.
            # Exact tangency deliberately does not fire; below 0.1 micrometre
            # the FBX float pivot re-import noise is larger than the overlap.
            if r>lo+1e-7 and l<hi-1e-7:
                for tri in tris:
                    poly=clip(clip(tri,0,l,1),0,r,-1)
                    if poly:truth=max(truth,max(y for x,y,z in poly))
            assert abs(fast-truth)<1e-5,(prefix_name,x,fast,truth)
            checks+=1
        rows.append('            new GarageSmashRoster.Envelope('+fmt([lo,hi,top])+',')
        for side in (left,right):
            rows.append('                new double[][]')
            rows.append('                {')
            for seq in side[:2]:
                size+=len(seq);flat=[x for p in seq for x in p]
                rows.append('                    new double[]{')
                for i in range(0,len(flat),12):rows.append('                        '+fmt(flat[i:i+12])+',')
                rows.append('                    },')
            rows.append('                }'+(',' if side is left else '),'))
    rows+=['        };','    }','}','']
    return '\n'.join(rows),checks,size,delta

models=read(file,True)
assert models.keys()==audit.keys()
if '--write' in sys.argv: rebase=Path(sys.argv[-1])
elif '--' in sys.argv: rebase=Path(sys.argv[-1])
else: raise SystemExit('pass fresh re-export path after --')
again=read(rebase,True)
for name in models:assert models[name][2]==again[name][2],name
source,checks,runs,delta=generated(models)
if '--write' in sys.argv:out.write_text(source)
else:assert out.read_text()==source
stock=prove_stock()
# Our basin camera regards any rendered point this far forward as shallow. The
# static carrier field is also shallower than the body geometry by design.
wash=read(A/'Wave0/Washer.fbx')
zb=[p[2] for b,_,_ in wash.values() for p in b]
assert max(zb)>.50 and min(zb)<-.50
report={'blender':bpy.app.version_string,'fbxSha256':sha(file),'sourceSha256':sha(S/'ClericalContactPair.blend'),
        'sameAssembledTrianglesAndMaterials':True,'maxRoundedAssembledCoordinateDeltaM':delta*1e-6,'exactClippedSilhouetteSamples':checks,'envelopeRecords':runs,
        'stockForeclipProof':stock,'variants':2,'guardedMirrors':2,
        'artOnlyEvidence':True,'nativeUnityTested':False}
print('PASS clerical art',json.dumps(report),flush=True)
if '--write' in sys.argv:(S/'ClericalContactPairCheck.json').write_text(json.dumps(report,indent=2)+'\n')

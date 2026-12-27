"""Verify true export, shared provenance, and clearance against the existing Fossil cutaway."""
from pathlib import Path
import bpy,bmesh,json,sys,hashlib
S=Path(__file__).resolve().parent
B=S.parent.parent
sys.path.insert(0,str(S))
from poses import document,validate,model_bounds,moved,F,SOURCE,OLD,DEEP
P=B/SOURCE
E=model_bounds(S/'InfernalOffice-audit.json')
assert set(E)=={'IF_Alcove','IF_Clerk','IF_Ticket','IF_Strip'}
assert json.loads((S/'InfernalOffice-sockets.json').read_text())==document()
swatches={s['name']:s for s in json.loads((P.parent/'palette.json').read_text())['materials']}
for n,r in swatches.items():assert n.startswith('IF') and 0<r['smoothness']<.45 and 0<=r['metallic']<=.08 and len(r['hex'])==7
meta=(P.parent/'InfernalOffice.fbx.meta').read_text()
assert '  importAnimation: 0' in meta and '    addColliders: 0' in meta
assert '    importCameras: 0' in meta and '    importLights: 0' in meta

def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
assert digest(B/OLD)==json.loads((S.parent/'BelowDeck/BelowDeckCheck.json').read_text())['sha256']
assert digest(B/DEEP)==json.loads((S.parent/'DeepJourney/DeepJourneyCheck.json').read_text())['sha256']
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021
u=lambda v:(v[0],v[2],v[1])

def load(p):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));bpy.context.view_layer.update()

def current_geometry(o):
    v=[u(o.matrix_world@q.co) for q in o.data.vertices]
    o.data.calc_loop_triangles()
    return v,[tuple(t.vertices) for t in o.data.loop_triangles]

def audit(p):
    load(p);assert {o.name for o in bpy.context.scene.objects}==set(E)
    stamps={}
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        n=o.name;e=E[n];m=o.data
        assert o.type=='MESH' and near(o.scale,[1,1,1]) and near(u(o.matrix_world.translation),[0,0,0])
        v,ts=current_geometry(o)
        lo=[min(q[k] for q in v) for k in range(3)];hi=[max(q[k] for q in v) for k in range(3)]
        assert near(lo,e['min']) and near(hi,e['max']),(n,lo,hi)
        sm=[s.name for s in m.materials]
        assert len(v)==e['vertices'] and len(ts)==e['tris'] and sm==e['slots'] and set(sm)<=set(swatches),n
        bm=bmesh.new();bm.from_mesh(m)
        assert all(g.is_manifold and g.is_contiguous for g in bm.edges),n
        assert all(f.calc_area()>1e-10 for f in bm.faces),n
        read=set();comp=0
        for f in bm.faces:
            if f in read:continue
            stack=[f];volume=0;comp+=1
            while stack:
                x=stack.pop()
                if x in read:continue
                read.add(x);volume+=x.verts[0].co.dot(x.normal)*x.calc_area()/3
                for g in x.edges:stack.extend(g.link_faces)
            assert volume>0,(n,comp,volume)
        bm.free()
        g=hashlib.sha256()
        for spot in v:g.update(repr(tuple(round(t*10**5) for t in spot)).encode())
        for q in m.loop_triangles:g.update(repr((tuple(q.vertices),q.material_index)).encode())
        stamps[n]=dict(tris=e['tris'],geometry=g.hexdigest(),components=comp,paints=sm)
    return stamps

def clip(v,axis,at,sgn):
    out=[]
    if not v:return out
    for p,q in zip(v,v[1:]+v[:1]):
        a=(p[axis]-at)*sgn>=0;b=(q[axis]-at)*sgn>=0
        if a:out.append(p)
        if a!=b:
            d=(at-p[axis])/(q[axis]-p[axis]);out.append(tuple(x+(y-x)*d for x,y in zip(p,q)))
    return out

def inside(tri,lo,hi):
    for i in range(3):
        tri=clip(tri,i,lo[i]-.0007,1)
        tri=clip(tri,i,hi[i]+.0007,-1)
        if not tri:return False
    return True

source=audit(P)
new=Path(sys.argv[sys.argv.index('--')+1])/'InfernalOffice.fbx'
assert source==audit(new),'fresh FBX changed geometry or paint'
report=validate()
load(B/DEEP)
old_counts=0;overlap=[]
for model in ['DY_Fossil','DY_FossilRib']:
    o=bpy.context.scene.objects.get(model);assert o
    v,t=current_geometry(o)
    if model=='DY_FossilRib':v=[(x-1.3,y,z+1.854) for x,y,z in v]
    for i,tri in enumerate(t):
        old_counts+=1;verts=[v[k] for k in tri]
        for n,(lo,hi) in report['poses'].items():
            if all(max(q[k] for q in verts)>=lo[k]-.0007 and min(q[k] for q in verts)<=hi[k]+.0007 for k in range(3)) and inside(verts,lo,hi):
                overlap.append((model,i,n,[tuple(round(k,3) for k in x) for x in verts]))
assert not overlap,(len(overlap),overlap[:8])

def y(name):
    s=swatches['IF'+name]['hex'];vals=[int(s[i:i+2],16)/255 for i in (1,3,5)]
    lin=[c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in vals]
    return sum(a*b for a,b in zip(lin,(.2126,.7152,.0722)))
key={'ticket_ink':round(y('Ticket')-y('Ink'),5),'luminous_strip':round(y('Heat')-y('Soot'),5),
     'horn_silhouette':round(y('Horn')-y('Shadow'),5)}
assert key['ticket_ink']>.40 and key['luminous_strip']>.26 and key['horn_silhouette']>.07,key
report.update(sha256=digest(P),bytes=P.stat().st_size,geometryEquivalent=True,temporalGameplayChanged=False,
    previousDeepTriangles=old_counts,overlapsPreviousArt=0,contrast=key,nativeUnity=False,
    originalExportNames=source,archiveSha256=digest(B/OLD),fossilSha256=digest(B/DEEP))
(S/'InfernalOfficeCheck.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n')
print('PASS independent original meshes, reused Archives roster, no overlaps with existing Fossil wall or left display, inert at run')
print(json.dumps({k:v for k,v in report.items() if k not in ('poses','originalExportNames')},ensure_ascii=False,indent=2))

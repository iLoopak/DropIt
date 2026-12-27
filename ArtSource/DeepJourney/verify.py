"""Import the actual FBX twice; check geometry, materials and complete central safety band."""
from pathlib import Path
import bpy,bmesh,json,sys,hashlib
S=Path(__file__).resolve().parent
B=S.parent.parent
A=B/'Game/Assets/DropIt/Art/DeepJourney'
sys.path.insert(0,str(S))
from verify_data import document,positions,validate,FAMILIES
E={r['name']:r for r in json.loads((S/'DeepJourney-audit.json').read_text())}
assert len(E)==12
assert json.loads((S/'DeepJourney-sockets.json').read_text())==document()
P={p['name']:p for p in json.loads((A/'palette.json').read_text())['materials']}
for n,p in P.items():assert n.startswith('DY') and 0<p['smoothness']<.45 and 0<=p['metallic']<=.08 and len(p['hex'])==7
meta=(A/'DeepJourney.fbx.meta').read_text()
assert '  importAnimation: 0' in meta and '    addColliders: 0' in meta
assert '    importCameras: 0' in meta and '    importLights: 0' in meta

near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021
u=lambda v:(v[0],v[2],v[1]) # Blender (horizontal,depth,height) → stated Unity frame
shells={'DY_'+d[0] for d in FAMILIES.values()}

def band(a,b,c):
    z=[p[2] for p in (a,b,c) if -4.15<=p[0]<=4.15]
    for p,q in ((a,b),(b,c),(c,a)):
        for x in (-4.15,4.15):
            if p[0]<x<q[0] or q[0]<x<p[0]:
                k=(x-p[0])/(q[0]-p[0]);z.append(p[2]+k*(q[2]-p[2]))
    return min(z) if z else 3

def audit(file):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(file));bpy.context.view_layer.update()
    assert {o.name for o in bpy.context.scene.objects}==set(E),'unexpected model objects'
    rec={}
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        n=o.name;e=E[n];m=o.data
        assert o.type=='MESH' and near(o.scale,[1,1,1]) and near(u(o.matrix_world.translation),[0,0,0])
        v=[u(o.matrix_world@q.co) for q in m.vertices]
        lo=[min(q[k] for q in v) for k in range(3)];hi=[max(q[k] for q in v) for k in range(3)]
        assert near(lo,e['min']) and near(hi,e['max']),(n,lo,hi)
        m.calc_loop_triangles();sm=[s.name for s in m.materials]
        assert len(m.vertices)==e['vertices'] and len(m.loop_triangles)==e['tris'] and sm==e['slots'] and set(sm)<=set(P),n
        bm=bmesh.new();bm.from_mesh(m)
        assert all(g.is_manifold and g.is_contiguous for g in bm.edges),n
        assert all(f.calc_area()>1e-10 for f in bm.faces),n
        read=set();components=0
        for f in bm.faces:
            if f in read:continue
            stack=[f];volume=0;components+=1
            while stack:
                x=stack.pop()
                if x in read:continue
                read.add(x);volume+=x.verts[0].co.dot(x.normal)*x.calc_area()/3
                for g in x.edges:stack.extend(g.link_faces)
            assert volume>0,(n,components,volume)
        bm.free()
        cent=min(band(*(v[i] for i in t.vertices)) for t in m.loop_triangles) if n in shells else None
        if cent is not None:assert cent>=1.24,(n,cent)
        digest=hashlib.sha256()
        for x in v:digest.update(repr(tuple(round(t*10**5) for t in x)).encode())
        for q in m.loop_triangles:digest.update(repr((tuple(q.vertices),q.material_index)).encode())
        rec[n]=dict(tris=e['tris'],bounds=[lo,hi],components=components,centralZ=cent,geometry=digest.hexdigest(),paints=sm)
    return rec

original=A/'DeepJourney.fbx';r=audit(original)
new=Path(sys.argv[sys.argv.index('--')+1])/'DeepJourney.fbx'
assert r==audit(new),'fresh FBX did not preserve component, fits or color ordering'

def y(name):
    s=P['DY'+name]['hex']; vals=[int(s[i:i+2],16)/255 for i in (1,3,5)]
    lin=[c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in vals]
    return sum(a*b for a,b in zip(lin,(.2126,.7152,.0722)))
contrast={k:round(y(a)-y(b),5) for k,a,b in (('fossil','BoneRidge','FossilMatrix'),('cave','GeodeFace','CaveFog'),
          ('core','CoreHot','MantleDark'),('ground','Chalk','Kerb'),('roots','Silt','Damp'),('mantle','GlowVein','Basalt'))}
assert contrast['fossil']>.25 and contrast['core']>.40 and min(contrast.values())>.06,contrast
rollup=validate();rollup.update(authorAsset=original.name,size=original.stat().st_size,blender=bpy.app.version_string,
    sha256=hashlib.sha256(original.read_bytes()).hexdigest(),geometryEquivalent=True,
    closestCentralTriangle=round(min(x['centralZ'] for x in r.values() if x['centralZ'] is not None),6),
    testedUnity=False,collisionEnabled=False,keyPaintContrast=contrast,meshes=r)
(S/'DeepJourneyCheck.json').write_text(json.dumps(rollup,ensure_ascii=False,indent=2)+'\n')
print('PASS journey FBX: all individual solids closed, stable transforms, matched re-export, unobstructed central 3D band, clear palettes')
print(json.dumps({k:v for k,v in rollup.items() if k!='meshes'},ensure_ascii=False,indent=2))

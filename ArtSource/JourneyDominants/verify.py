"""Rigid shape/pivot/material audits of the actual original and fresh project FBX."""
from pathlib import Path
from itertools import combinations
import bpy,bmesh,json,sys,hashlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
S=Path(__file__).resolve().parent
B=S.parent.parent
A=B/'Game/Assets/DropIt/Art/JourneyDominants'
sys.path.insert(0,str(S))
from placement import validate,encoded,MODES,GROUPS
E={r['name']:r for r in json.loads((S/'JourneyDominants-audit.json').read_text())}
assert len(E)==9 and set(E)=={m[1] for m in MODES.values()}
assert json.loads((S/'JourneyDominants-sockets.json').read_text())==encoded()
P={p['name']:p for p in json.loads((A/'palette.json').read_text())['materials']}
for n,p in P.items():assert n.startswith('DV') and 0<p['smoothness']<.45 and 0<=p['metallic']<=.08 and len(p['hex'])==7
meta=(A/'JourneyDominants.fbx.meta').read_text()
assert '  importAnimation: 0' in meta and '    addColliders: 0' in meta
assert '    importCameras: 0' in meta and '    importLights: 0' in meta
near=lambda a,b:max(abs(x-y) for x,y in zip(a,b))<.000021
u=lambda v:(v[0],v[2],v[1]) # Blender (horizontal,depth,height) → stated Unity frame


def silhouettes(v,tri,lo,hi):
    tree=BVHTree.FromPolygons(v,tri,all_triangles=True)
    front=Vector((0,0,1));side=Vector((1,0,0));masks={}
    for key,axes,d in [('front',(0,1,2),front),('side',(2,1,0),side)]:
        a,b,ch=axes;m=[]
        for j in range(31):
            for i in range(31):
                p=Vector((0,0,0));p[a]=lo[a]+(i+.5)*(hi[a]-lo[a])/31;p[b]=lo[b]+(j+.5)*(hi[b]-lo[b])/31
                p[ch]=lo[ch]-.05
                m.append(tree.ray_cast(p,d,4.0)[0] is not None)
        masks[key]=m
    return masks,tree


def aperture(tree):
    # The fossil gap is measured against imported triangles, not image color.
    def struck(x,y):return tree.ray_cast(Vector((x,y,-2.0)),Vector((0,0,1)),4.0)[0] is not None
    openings=[]
    for i in range(21):
        x=.32+i*.035
        for j in range(13):
            y=.934+j*.019
            if not struck(x,y) and any(struck(x,y+q) for q in (.14,.21,.28)) and any(struck(x,y-q) for q in (.095,.17,.24)):
                openings.append((x,y))
    assert len(openings)>=20,('no measurable opening in the modeled jaw',len(openings))
    return len(openings)


def audit(file):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(file));bpy.context.view_layer.update()
    assert {o.name for o in bpy.context.scene.objects}==set(E),'unexpected scenery/collider/light objects included'
    rec={};outline={}
    for o in sorted(bpy.context.scene.objects,key=lambda q:q.name):
        n=o.name;e=E[n];m=o.data
        assert o.type=='MESH' and near(o.scale,[1,1,1]) and near(u(o.matrix_world.translation),[0,0,0])
        assert len(o.material_slots)>=3 and not o.animation_data
        v=[u(o.matrix_world@q.co) for q in m.vertices]
        lo=[min(q[k] for q in v) for k in range(3)];hi=[max(q[k] for q in v) for k in range(3)]
        assert near(lo,e['min']) and near(hi,e['max']),(n,lo,hi)
        assert lo[1]>=-.000021 and lo[1]<=.05 and hi[1]>.95,(n,lo,hi)
        m.calc_loop_triangles();sm=[s.name for s in m.materials];tri=[tuple(t.vertices) for t in m.loop_triangles]
        assert len(m.vertices)==e['vertices'] and len(tri)==e['tris'] and sm==e['slots'] and set(sm)<=set(P),n
        bm=bmesh.new();bm.from_mesh(m)
        assert all(g.is_manifold and g.is_contiguous for g in bm.edges),n
        assert all(f.calc_area()>1e-10 for f in bm.faces),n
        read=set();comp=0;volume=0
        for f in bm.faces:
            if f in read:continue
            stack=[f];sub=0;comp+=1
            while stack:
                x=stack.pop()
                if x in read:continue
                read.add(x);sub+=x.verts[0].co.dot(x.normal)*x.calc_area()/3
                for g in x.edges:stack.extend(g.link_faces)
            assert sub>0,(n,comp,sub)
            volume+=sub
        bm.free()
        masks,tree=silhouettes(v,tri,lo,hi)
        outline[n]=masks
        measures={}
        if n=='DV_FossilSkull':
            measures['depthMetres']=round(hi[2]-lo[2],6)
            measures['airBetweenJawsProbes']=aperture(tree)
            measures['closedMeshVolumeCubicMetres']=round(volume,6)
            assert measures['depthMetres']>=.90 and volume>.21,measures
        if n=='DV_LavaSlot':
            # Convex hull of every triangle must lie wholly on a single bank.
            signs=[(min(v[i][0] for i in t),max(v[i][0] for i in t)) for t in tri]
            assert all(x>0 or y<0 for x,y in signs),'a mesh face crosses the visual lava reserve'
            measures['emptyWidthMetres']=round(2*min(min(abs(x),abs(y)) for x,y in signs),6)
            assert measures['emptyWidthMetres']>=.78,measures
        g=hashlib.sha256()
        for q in v:g.update(repr(tuple(round(t*10**5) for t in q)).encode())
        for t in m.loop_triangles:g.update(repr((tuple(t.vertices),t.material_index)).encode())
        rec[n]=dict(tris=e['tris'],geometry=g.hexdigest(),components=comp,paints=sm,extra=measures)
    difference={}
    for group,keys in GROUPS.items():
        pair=[]
        for a,b in combinations([MODES[k][1] for k in keys],2):
            ds=[sum(x!=y for x,y in zip(outline[a][j],outline[b][j])) for j in ('front','side')]
            pair.append(round(max(ds)/(31*31),5))
        assert min(pair)>=.10,(group,pair)
        difference[group]=pair
    return rec,difference

original=A/'JourneyDominants.fbx';result,diff=audit(original)
new=Path(sys.argv[sys.argv.index('--')+1])/'JourneyDominants.fbx'
assert (result,diff)==audit(new),'fresh FBX changed transforms/materials/topology or visual silhouette'
report=validate();report.update(sha256=hashlib.sha256(original.read_bytes()).hexdigest(),bytes=original.stat().st_size,
    distinctSilhouettePairs31Grid=diff,geometryEquivalent=True,testedUnity=False,physicalContacts=False,
    originalExportNames=result)
(S/'JourneyDominantsCheck.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n')
print('PASS all nine authored parts and palettes; family outlines differ; true hollow fossil jaw and clear mantle corridor')
print(json.dumps({k:v for k,v in report.items() if k!='originalExportNames'},ensure_ascii=False,indent=2))
print('FOSSIL',result['DV_FossilSkull']['extra']);print('LAVA',result['DV_LavaSlot']['extra'])

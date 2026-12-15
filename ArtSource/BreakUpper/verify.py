"""Audit imported faces, pivots, paint map, silhouettes and stock room clearances."""
from collections import Counter
import hashlib, itertools, json, math, sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

src=Path(__file__).resolve().parent
repo=src.parents[1]
art=repo/'Game/Assets/DropIt/Art'
floor=art/'BreakUpper'
expected=('BB_Bistro','BB_Apartment')
plane=1.15
tol=.000015
room_pad=.013
positions=(-3.64,-2.70,-2.4,-1.80,0,1.80,2.4,2.70,3.64)

def doc(path):return json.loads(Path(path).read_text())
def set_file(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    bpy.context.view_layer.update()
    return bpy.context.scene.objects

def gid(v):return tuple(round(x*100000) for x in v)
def canonical(verts, paint):
    g=tuple(gid(v) for v in verts)
    return (min(g,g[1:]+g[:1],g[2:]+g[:2]),paint)
def geometry(node, override=None):
    mesh=node.data
    mesh.calc_loop_triangles()
    v=node.matrix_world.translation
    off=(v.x,v.z,v.y)
    dx,dy,dz=(0,0,0) if not override else tuple(a-b for a,b in zip(override,off))
    coords=[(t.x+dx,t.z+dy,t.y+dz) for t in (node.matrix_world@x.co for x in mesh.vertices)]
    tri=[tuple(x.vertices) for x in mesh.loop_triangles]
    paint=tuple(m.name for m in mesh.materials)
    materials=[paint[x.material_index] for x in mesh.loop_triangles]
    return coords,tri,paint,off,materials

def limits(coords):
    return tuple(tuple(round(fn(q[d] for q in coords),6) for d in range(3)) for fn in (min,max))

def triangles_in_band(coords,tri,y):
    # Clip each rendered face on the true upper edge, not its broad AABB.
    pts=[]
    for f in tri:
        for i,j in zip(f,(f[1],f[2],f[0])):
            a,b=coords[i],coords[j]
            if a[1]>=y:
                pts.append(a)
            if (a[1]>y)!=(b[1]>y):
                t=(y-a[1])/(b[1]-a[1])
                pts.append(tuple(x+(z-x)*t for x,z in zip(a,b)))
    return limits(pts)

def named_prop(path, key):
    nodes=set_file(path)
    names=[key+'_Intact']+[f'{key}_Piece{k:02d}' for k in range(1,5)]
    assert {node.name for node in nodes}==set(names)
    rows={}; alltri={}; full=None;tint=[]
    for name in names:
        node=nodes[name]
        assert node.type=='MESH' and all(abs(x-1)<tol for x in node.scale)
        verts,tri,slots,pivot,mat=geometry(node)
        assert not any(abs(v)>tol for v in pivot), name
        assert all(abs(n.vector.length-1)<.01 for n in node.data.corner_normals), name
        bm=bmesh.new();bm.from_mesh(node.data)
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges), name
        seen=set(); shells=0
        for f in bm.faces:
            assert f.calc_area()>1e-10
            if f in seen:continue
            q=[f];vol=0
            while q:
                t=q.pop()
                if t in seen:continue
                seen.add(t)
                vol+=t.normal.dot(t.verts[0].co)*t.calc_area()/3
                for e in t.edges:q.extend(r for r in e.link_faces if r not in seen)
            assert vol>0,name
            shells+=1
        bm.free()
        box=limits(verts)
        round_norm=[tuple(round(v,5) for v in x) for x in box]
        h=hashlib.sha256()
        facemap=Counter(canonical([verts[i] for i in f],m) for f,m in zip(tri,mat))
        for row in sorted(facemap.items()):h.update(repr(row).encode())
        alltri[name]=facemap
        assert max(abs(box[0][0]),abs(box[1][0]))<=.55 and box[0][1]>=0 and box[1][1]<=1.15001
        assert box[0][2]>=-.36 and box[1][2]<=.402
        if name==names[0]:
            assert abs(box[0][1])<tol and abs(box[1][1]-plane)<tol and len(tri)<=4300
            full=(verts,tri,pivot,box)
            tint=slots
        else:
            assert 180<=len(tri)<=1750,name
            assert tuple(m for m in tint if m in slots)==slots
        rows[name]=dict(bounds=round_norm,pivot=pivot,triangles=len(tri),paints=slots,closedShells=shells,
            triangleColorsDigest=h.hexdigest())
    combined=Counter()
    for name in names[1:]:combined.update(alltri[name])
    assert combined==alltri[names[0]], f'{key}: intact/shards face map mismatch'
    return rows,triangles_in_band(full[0],full[1],1.09)

def export_verify(key, before):
    # Re-export the authored .blend without committing temp Blender output.
    bpy.ops.wm.open_mainfile(filepath=str(src/'BreakUpper.blend'))
    objects=bpy.data.collections[key]
    objects.hide_viewport=False
    for node in bpy.context.scene.objects:node.select_set(False)
    for node in objects.objects:
        node.hide_set(False);node.select_set(True)
    bpy.context.view_layer.objects.active=objects.objects[key+'_Intact']
    with TemporaryDirectory() as d:
        p=Path(d)/(key+'.fbx')
        bpy.ops.export_scene.fbx(filepath=str(p),use_selection=True,object_types={'MESH'},
            axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
            bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,
            bake_anim=False,path_mode='RELATIVE')
        assert named_prop(p,key)==before

# Checked stock-room appearances. Renderer bounds relative to its own
# prefab are not enough: test existing mounted room surfaces at each X.
def grove(path, poses=None):
    roots=set_file(path)
    world=[]
    for variant, placements in (poses or {'default':{}}).items():
        v=[];f=[]
        for node in roots:
            if node.type!='MESH':continue
            a,b,*_=geometry(node,placements.get(node.name))
            f.extend(tuple(len(v)+k for k in q) for q in b);v.extend(a)
        world.append((variant,BVHTree.FromPolygons(v,f,all_triangles=True,epsilon=1e-5)))
    return world

def box_solid(lo,hi):
    pts=[Vector((x,y,z)) for x,y,z in itertools.product((lo[0],hi[0]),(lo[1],hi[1]),(lo[2],hi[2]))]
    quads=((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3))
    return BVHTree.FromPolygons(pts,quads,epsilon=1e-5)

def expansion(bounds,x):
    lo,hi=bounds
    return ((x+lo[0]-room_pad,lo[1]+.045,lo[2]-room_pad),
            (x+hi[0]+room_pad,hi[1]+room_pad,hi[2]+room_pad))

results={}
reference=doc(floor/'palette-reference.json')['materials']
old={}
for p in ('Wave07Bistro','Wave07Apartment'):
    old.update((m['name'],m) for m in doc(art/p/'palette.json')['materials'])
assert all(old[row['name']]==row for row in reference)
actual={}
for key in expected:
    p=floor/(key+'.fbx')
    result=named_prop(p,key)
    export_verify(key,result)
    data,top=result
    actual[key]=data[key+'_Intact']['bounds']
    results[key]=dict(sha256=hashlib.sha256(p.read_bytes()).hexdigest(),bytes=p.stat().st_size,
        identityAssemblyExact=True,sourceReexportMatches=True,meshes=data,
        localVisualBiasTop1_09=top, contactPlane=1.15, coordinates='game XYZ')

layouts=doc(src.parent/'Wave07Apartment/Apartment-layouts.json')['layouts']
mounted={'BB_Bistro':[(prefix,tree) for prefix in ('Bistro','Breakfast')
       for _,tree in grove(art/'Wave07Bistro'/(prefix+'.fbx'))],
       'BB_Apartment':grove(art/'Wave07Apartment/Apartment.fbx',layouts)}
checked=0
for key,shells in mounted.items():
    for shape,tree in shells:
        for x in positions:
            box=box_solid(*expansion(actual[key],x))
            assert not tree.overlap(box),(key,shape,x,'new AABB touches stock room surface')
            # Some BVHs only return crossed surfaces, not containment. Verify
            # center stays outside solids by agreeing first entry/exit normals.
            a,b=expansion(actual[key],x)
            inside=Vector(tuple((i+j)*.5 for i,j in zip(a,b)))
            hit,normal,_,_=tree.ray_cast(inside,Vector((0,0,1)),4)
            assert not hit or normal.z<0 or hit.z-inside.z>1.0,(key,shape,x,'center inside source solid')
            checked+=1

# Stock fixture and washer axes are measured artifacts; solver remains unrelated.
stock_bistro=doc(src.parent/'Wave07Bistro/BistroFixture-audit.json')
assert {m['name'] for m in stock_bistro}=={'Fixture_Top','Fixture_Base'}
assert max(m['max'][1] for m in stock_bistro)==plane
washer_bounds=doc(src.parent/'Wave0/Washer-audit.json')[0]
assert washer_bounds['min'][2]<-.36 and washer_bounds['max'][2]>.402
possible={}
for oldx in (-1.20,0,1.20):
    choices=[]
    for x in positions:
        if abs(oldx-x)<1.95+1+.55+.02:continue
        assert abs(oldx-x)>1+.55+.013
        aim=max(-3,min(3,x))
        assert abs(aim-x)<1+.53,(aim,x)
        choices.append(x)
    possible[str(oldx)]=choices
    assert choices
proof=dict(base='254390a',models=results,stockSurfacesChecked=checked,staticRoomClearances=True,
    existingBistroFixture=dict(names=['Fixture_Top','Fixture_Base'],height=plane,authoredTriangles=3868,
        stockContactHalfwidth=1.95,nominalGeometryHalfwidth=1,
        disjointTheoreticalCenters=possible, restChecksOnly=True),
    washerRestBounds=washer_bounds['min']+washer_bounds['max'],testedX=positions,
    note='Semantic material geometry, broad rest boxes and analytic contact envelope only. No Unity, solver or rewards proof.')
print(json.dumps(proof,indent=2))
if '--' in sys.argv:
    Path(sys.argv[sys.argv.index('--')+1]).write_text(json.dumps(proof,indent=2)+'\n')

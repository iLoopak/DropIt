"""Read-only Blender FBX audit; optional path after -- writes the JSON receipt."""
from pathlib import Path
from tempfile import TemporaryDirectory
import hashlib, itertools, json, sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

src = Path(__file__).resolve().parent
art = src.parents[1] / 'Game/Assets/DropIt/Art'
mesh_name = 'UG_Rare404'

def room_mesh(file, alone):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file))
    bpy.context.view_layer.update()
    things = bpy.context.scene.objects
    assert not alone or len(things) == 1, 'pack must contain exactly one object'
    obj = things[mesh_name]
    assert obj.type == 'MESH' and obj.matrix_world.translation.length < 1e-6
    assert all(abs(q-1) < 1e-6 for q in obj.scale), 'unit or scale drift'
    geo = obj.data
    geo.calc_loop_triangles()
    vertices = [(p.x,p.z,p.y) for p in (obj.matrix_world @ q.co for q in geo.vertices)]
    minmax = [[round(fn(a[i] for a in vertices),6) for i in range(3)] for fn in (min,max)]
    assert minmax[0][1] == 0, 'not grounded'
    names = [m.name for m in geo.materials]
    faces = [tuple(f.vertices) for f in geo.loop_triangles]
    paints = [f.material_index for f in geo.loop_triangles]
    digest = hashlib.sha256()
    for v in vertices:
        digest.update(repr(tuple(round(c*100000) for c in v)).encode())
    for f, m in zip(faces, paints):
        digest.update(repr((f,m)).encode())
    result = dict(name=obj.name, pivot=[round(v,5) for v in obj.matrix_world.translation],
        min=minmax[0], max=minmax[1], slots=names, tris=len(faces), meshDigest=digest.hexdigest())
    if not alone:
        return result
    assert all(abs(n.vector.length-1) < .01 for n in geo.corner_normals)
    bm = bmesh.new()
    bm.from_mesh(geo)
    assert all(e.is_contiguous and e.is_manifold for e in bm.edges), 'open or flipped mesh'
    assert all(f.calc_area()>1e-10 for f in bm.faces), 'degenerate geometry'
    bm.free()
    bvh = BVHTree.FromPolygons(vertices, faces, all_triangles=True)
    cloth = {p:0 for p in ('ARSockHeel','ARSockThread','ARSockRed')}
    for i,j in itertools.product(range(59),range(27)):
        x=-.55+i*1.10/58
        y=.231+j*.369/26
        _,_,index,_=bvh.ray_cast(Vector((x,y,-1.7)),Vector((0,0,1)),4.)
        if index is not None and names[paints[index]] in cloth:
            cloth[names[paints[index]]]+=1
    assert cloth['ARSockHeel']>60 and cloth['ARSockThread']>25 and cloth['ARSockRed']>140, cloth
    result.update(frontVisibleClothCells=cloth)
    return result

stock = room_mesh(art / 'BelowDeck/BelowDeck.fbx', False)
file = art / 'ArchiveRare/ArchiveRare.fbx'
rare = room_mesh(file, True)
expected = json.loads((src / 'ArchiveRare-audit.json').read_text())[0]
assert all(rare[k] == expected[k] for k in ('name','pivot','min','max','slots','tris'))
assert all(v>=b for v,b in zip(rare['min'],stock['min']))
assert all(v<=b for v,b in zip(rare['max'],stock['max']))
assert stock['tris']==2928 and rare['tris']==3588 and len(rare['slots'])==9

# Re-export the authored .blend (not the already triangulated FBX).
# This tests source parity without changing checked-in art.
with TemporaryDirectory() as d:
    scratch=Path(d)/file.name
    bpy.ops.wm.open_mainfile(filepath=str(src / 'ArchiveRare.blend'))
    for node in bpy.context.scene.objects: node.select_set(node.name == mesh_name)
    bpy.context.view_layer.objects.active=bpy.context.scene.objects[mesh_name]
    bpy.ops.export_scene.fbx(filepath=str(scratch), use_selection=True, object_types={'MESH'},
        axis_forward='Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        bake_space_transform=True, mesh_smooth_type='OFF', use_triangles=True, add_leaf_bones=False,
        bake_anim=False, path_mode='RELATIVE')
    assert rare == room_mesh(scratch, True), 'axis, face or paint slot changed on re-export'

stock_palette=json.loads((art/'BelowDeck/palette.json').read_text())['materials']
rare_palette=json.loads((art/'ArchiveRare/palette.json').read_text())['materials']
stock_names={sw['name'] for sw in stock_palette}
new_names={sw['name'] for sw in rare_palette}
assert not stock_names&new_names and len(new_names)==3 and new_names<set(rare['slots'])
assert not (set(rare['slots'])-stock_names-new_names)
proof=dict(artifactName=file.name, sha256=hashlib.sha256(file.read_bytes()).hexdigest(),
    bytes=file.stat().st_size, blender=bpy.app.version_string, madeInBlender=True,
    geometricUnits='metres, gameplay axes X/Y/Z', stock=stock, rare=rare,
    identicalOnFreshReexport=True, unityNativeImportTested=False)
print(json.dumps(proof,indent=2))
if '--' in sys.argv:
    Path(sys.argv[sys.argv.index('--')+1]).write_text(json.dumps(proof,indent=2)+'\n')

"""Audit fresh FBX triangles. Optional '-- preview' stages the seed-0 Hotel B props in Blender."""
from collections import Counter
import json
from math import sin, cos, radians
from pathlib import Path
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix

here=Path(__file__).resolve().parent
repo=here.parents[1]
art=repo/'Game/Assets/DropIt/Art'
kit='HotelServicePair'
palette={m['name'] for m in json.loads((art/'Wave07Executive/palette.json').read_text())['materials']
         if m['name'].startswith('Hotel')}
rows={r['name']:r for r in json.loads((here/(kit+'-audit.json')).read_text())}
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'


def read(path):
    bpy.ops.import_scene.fbx(filepath=str(path))
    bpy.context.view_layer.update()
    return {o.name:o for o in bpy.context.selected_objects}


def near(a,b):
    return max(abs(q-r) for q,r in zip(a,b))<1e-5


nodes=read(art/kit/(kit+'.fbx'))
assert set(rows)==set(nodes) and len(nodes)==6
tris={}
for name,obj in nodes.items():
    record=rows[name]
    mesh=obj.data
    mesh.calc_loop_triangles()
    vs=[obj.matrix_world@v.co for v in mesh.vertices]
    assert near((1,1,1),obj.scale) and near((0,0,0),obj.matrix_world.translation)
    assert near([min(p[k] for p in vs) for k in (0,2,1)],record['min'])
    assert near([max(p[k] for p in vs) for k in (0,2,1)],record['max'])
    assert len(mesh.materials)==len(record['slots']) and {m.name for m in mesh.materials}==set(record['slots'])<=palette
    assert len(vs)==record['vertices'] and len(mesh.loop_triangles)==record['tris']
    assert all(abs(n.vector.length_squared-1)<.01 for n in mesh.corner_normals)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    assert all(e.is_contiguous and e.is_manifold for e in bm.edges)
    assert all(f.calc_area()>1e-10 for f in bm.faces)
    seen=set()
    for f in bm.faces:
        if f in seen:continue
        queue,volume=[f],0.
        while queue:
            face=queue.pop()
            if face in seen:continue
            seen.add(face)
            volume+=face.calc_center_median().dot(face.normal)*face.calc_area()/3
            for edge in face.edges:
                queue.extend(neighbour for neighbour in edge.link_faces if neighbour not in seen)
        assert volume>1e-11,(name,volume)
    bm.free()
    def signature(tri):
        points=tuple(tuple(round(c,6) for c in vs[i]) for i in tri.vertices)
        return mesh.materials[tri.material_index].name,min(points[k:]+points[:k] for k in range(3))
    tris[name]=Counter(signature(t) for t in mesh.loop_triangles)
    if name.endswith('_Intact'):
        top=record['max'][1]
        face=[tri for tri in mesh.loop_triangles if all(abs(vs[i].z-top)<1e-5 for i in tri.vertices)]
        cap={(round(vs[i].x,5),round(vs[i].y,5)) for t in face for i in t.vertices}
        assert len(face)==2 and len(cap)==4 and {a for a,_ in cap}=={-.5,.5}
        assert min(b for _,b in cap)<-.02 and max(b for _,b in cap)>.02
        assert record['min'][0]==-.5 and record['max'][0]==.5 and record['min'][1]==0
for key,first,second in [('RobeRack','Frame','Robe'),('Caddy','Tub','Linen')]:
    p='HSP_'+key+'_'
    assert tris[p+'Intact']==tris[p+'Shard_'+first]+tris[p+'Shard_'+second],key
print('PASS: 6 unit FBX, all shells closed + outward; intact surfaces and paint match both shard pairs, full flat top rails.',flush=True)


def preview():
    proof=repo/'Proof'
    proof.mkdir(exist_ok=True)
    room=read(art/'Wave07Executive/HotelRoom.fbx')
    # Storey 39 art preview only: mirrored guest sockets, rear art and
    # foreground pair. The runtime alone determines eligibility and contact.
    for name,x in zip(('Hotel_Bed','Hotel_Console','Hotel_Luggage','Hotel_Lamp'),
                      (-2.59,3.72,2.03,-4.38)):
        room[name].location.x=x
    room['Hotel_Bed'].hide_render=True
    rear=read(art/'JourneyDominants/JourneyDominants.fbx')
    for o in rear.values():o.hide_render=o.name!='DV_HotelNiche'
    rear['DV_HotelNiche'].location=(-2.555,2.01,.014)
    rear['DV_HotelNiche'].scale=(.75,.70,.75)
    slab=read(art/'Wave0/Slab.fbx')
    washer=read(art/'Wave0/Washer.fbx')
    for o in slab.values():o.hide_render=o.name!='Slab_Intact'
    for x in (-4.8,-2.4,2.4,4.8):
        copy=slab['Slab_Intact'].copy()
        copy.location.x+=x
        sc.collection.objects.link(copy)
    for o in nodes.values():
        o.hide_render=not o.name.endswith('Intact')
        o.location.x=.40 if 'RobeRack' in o.name else 2.00
    for o in washer.values():
        o.hide_render=True
        o.matrix_world=Matrix.Translation((1.2,0,4.12))@Matrix.Rotation(radians(-17),4,'Z')@o.matrix_world
    sc.render.engine='CYCLES'
    sc.cycles.samples=16
    sc.cycles.use_denoising=False
    sc.view_settings.view_transform='Standard'
    sc.render.resolution_percentage=100
    sc.render.image_settings.file_format='PNG'
    sc.world=bpy.data.worlds.new('Studio spill')
    sc.world.use_nodes=True
    bg=sc.world.node_tree.nodes.get('Background')
    bg.inputs[0].default_value=(.85,.89,1,1)
    bg.inputs[1].default_value=.43
    for name,p,watts,size,rgb in (
        ('Key',(-6.3,-7.2,9.2),1250,6.2,(1,.89,.73)),
        ('Fill',(5.8,-7.7,4.2),680,6.6,(.74,.90,1)),
        ('Sky',(4.2,2.5,7.4),495,4.4,(.72,.89,1))):
        light=bpy.data.lights.new(name,'AREA')
        light.energy=watts
        light.shape='DISK'
        light.size=size
        light.color=rgb
        o=bpy.data.objects.new(name,light)
        sc.collection.objects.link(o)
        o.location=p
        o.rotation_euler=(Vector((0,.4,1.58))-o.location).to_track_quat('-Z','Y').to_euler()
    data=bpy.data.cameras.new('Cutaway')
    data.type='ORTHO'
    cam=bpy.data.objects.new('Cutaway',data)
    sc.collection.objects.link(cam)
    sc.camera=cam
    a,e=radians(9),radians(4)
    v=Vector((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
    cam.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler()
    def render(tag,target,w,nx,ny):
        cam.location=Vector(target)+34*v
        data.ortho_scale=w
        sc.render.resolution_x=nx
        sc.render.resolution_y=ny
        sc.render.filepath=str(proof/(tag+'.png'))
        bpy.ops.render.render(write_still=True)
    render('Hotel-Blender-B-close',(1.2,0,1.27),3.7,930,780)
    for o in washer.values():o.hide_render=False
    render('Hotel-Blender-B-context',(0,.4,2.28),13.84,1420,750)
    render('Hotel-Blender-B-track-crop',(0,.4,2.28),13.84,837,442)


if '--' in sys.argv and 'preview' in sys.argv:
    preview()

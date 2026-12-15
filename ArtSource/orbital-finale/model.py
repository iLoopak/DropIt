"""DropIt original orbital model pack. Blender metres, one globe, one cloud
layer and closed standalone irregular 3-D planet plates. No external assets."""

import argparse
import bmesh
import bpy
from mathutils import Vector
import itertools
import json
import math
from pathlib import Path
import random
import sys

TAU = math.tau


def args():
    p = argparse.ArgumentParser()
    p.add_argument("--stage", type=Path, required=True)
    p.add_argument("--render", choices=("none", "orbit", "fire", "all"), default="none")
    p.add_argument("--resolution", type=int, default=672)
    p.add_argument("--samples", type=int, default=16)
    return p.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])


def rgb(hexadecimal):
    def c(v):
        x = int(v, 16) / 255
        return x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4
    return tuple(c(hexadecimal[i:i+2]) for i in (0, 2, 4)) + (1,)


def set_ramp(ramp, points):
    while len(ramp.elements) > 2:
        ramp.elements.remove(ramp.elements[-1])
    ramp.interpolation = 'EASE'
    for i, (p, color) in enumerate(points):
        e = ramp.elements[i] if i < 2 else ramp.elements.new(p)
        e.position = p
        e.color = rgb(color)


def material(name, fallback):
    m = bpy.data.materials.new(name)
    m.diffuse_color = rgb(fallback)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = rgb(fallback)
    p.inputs['Roughness'].default_value = .79
    return m, p


def source(m, p):
    n, l = m.node_tree.nodes, m.node_tree.links
    attr = n.new('ShaderNodeAttribute'); attr.attribute_name = 'UndeformedPlanetVector'; attr.label = 'Seams follow true rest-space shell positions'
    attr.location = (-960, 210)
    return n, l, attr.outputs['Vector']


def noise(n, l, vector, scale, detail, row, x=-720):
    t = n.new('ShaderNodeTexNoise'); t.location = (x, row)
    t.inputs['Scale'].default_value = scale
    t.inputs['Detail'].default_value = detail
    t.inputs['Roughness'].default_value = .67
    l.new(vector, t.inputs['Vector'])
    return t


def ramp(n, l, value, stops, x, y):
    t = n.new('ShaderNodeValToRGB'); t.location = (x, y)
    set_ramp(t.color_ramp, stops); l.new(value, t.inputs[0]); return t


def mathnode(n,l,kind,a,b,x,y):
    t = n.new('ShaderNodeMath'); t.operation=kind;t.location=(x,y)
    for value,target in zip((a,b),t.inputs):
        if isinstance(value,(int,float)):target.default_value=value
        else:l.new(value,target)
    return t.outputs[0]


def rocky_materials():
    m,p=material('Orbit_Crust','8F554B')
    n,l,v=source(m,p)
    broad=noise(n,l,v,2.52,5.1,390)
    grain=noise(n,l,v,22,3.8,96)
    ridge=mathnode(n,l,'MULTIPLY',grain.outputs['Fac'],.16,-500,80)
    terrain=mathnode(n,l,'ADD',broad.outputs['Fac'],ridge,-320,206)
    palette=ramp(n,l,terrain,[(.26,'252841'),(.45,'42567C'),(.525,'427489'),(.555,'667C77'),
        (.573,'B98469'),(.604,'E0A577'),(.656,'B87356'),(.726,'B75752'),(.84,'F2AD79')],-85,440)
    l.new(palette.outputs['Color'],p.inputs['Base Color'])
    l.new(palette.outputs['Color'],p.inputs['Emission Color']);p.inputs['Emission Strength'].default_value=.21
    bump=n.new('ShaderNodeBump'); bump.location=(210,20);bump.inputs['Strength'].default_value=.20
    bump.inputs['Distance'].default_value=.047;l.new(grain.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
    p.location=(520,295);n.get('Material Output').location=(885,295)

    materials=[m]
    for name,color,lo,mid,hi,power in [("Orbit_Scorch","594340","251A24","492D33","AB6347",.07),
            ("Orbit_Shale","A35B45","522437","8C423B","E37947",.26),
            ("Orbit_HeatVein","FF9B4F","621D2F","E7603E","FFD886",1.30),
            ("Orbit_LavaInterior","A5443D","342134","893849","F18853",.51)]:
        m,p=material(name,color); n,l,v=source(m,p)
        h=noise(n,l,v,11.0,4.2,230);swatch=ramp(n,l,h.outputs['Fac'],[(.21,lo),(.525,mid),(.72,hi)],-420,240)
        l.new(swatch.outputs['Color'],p.inputs['Base Color']);l.new(swatch.outputs['Color'],p.inputs['Emission Color'])
        p.inputs['Emission Strength'].default_value=power
        b=n.new('ShaderNodeBump');b.location=(-24,-30);b.inputs['Strength'].default_value=.43
        b.inputs['Distance'].default_value=.10;l.new(h.outputs['Fac'],b.inputs['Height']);l.new(b.outputs['Normal'],p.inputs['Normal'])
        materials.append(m)
    return materials


def envelope_material(name, cloud):
    m,_=material(name,'DBBAAC' if cloud else 'B3C9C9')
    m.surface_render_method='DITHERED'
    n,l=m.node_tree.nodes,m.node_tree.links
    n.remove(n.get('Principled BSDF'))
    out=n.get('Material Output');out.location=(560,100)
    mix=n.new('ShaderNodeMixShader');mix.location=(340,118);l.new(mix.outputs[0],out.inputs['Surface'])
    clear=n.new('ShaderNodeBsdfTransparent');clear.location=(110,185);l.new(clear.outputs[0],mix.inputs[1]);
    emission=n.new('ShaderNodeEmission');emission.location=(106,-14);emission.inputs['Color'].default_value=rgb('FFE2C9' if cloud else 'B6D7EA')
    emission.inputs['Strength'].default_value=.60 if cloud else 1.0;l.new(emission.outputs[0],mix.inputs[2])
    tex=n.new('ShaderNodeTexCoord');tex.location=(-970,180);v=tex.outputs['Object']
    if cloud:
        stretch=n.new('ShaderNodeVectorMath');stretch.operation='MULTIPLY';stretch.location=(-780,222)
        stretch.inputs[1].default_value=(.82,1.08,1.75);l.new(v,stretch.inputs[0])
        a=noise(n,l,stretch.outputs[0],3.7,5.7,250,-560)
        a.inputs['Distortion'].default_value=2.2
        mask=ramp(n,l,a.outputs['Fac'],[(.40,'000000'),(.50,'000000'),(.576,'938382'),(.677,'F4E9DE'),(.792,'F9F1E3')],-325,250)
        rim=n.new('ShaderNodeFresnel');rim.inputs['IOR'].default_value=1.16;rim.location=(-320,-30)
        fac=mathnode(n,l,'MULTIPLY',mask.outputs['Color'],.70,0,320)
        l.new(fac,mix.inputs[0])
    else:
        rim=n.new('ShaderNodeFresnel');rim.inputs['IOR'].default_value=1.085;rim.location=(-220,240)
        fac=mathnode(n,l,'POWER',rim.outputs['Fac'],.49,-18,320)
        fac=mathnode(n,l,'MULTIPLY',fac,.49,156,322)
        l.new(fac,mix.inputs[0])
    return m


def attr(mesh, points):
    a=mesh.attributes.new('UndeformedPlanetVector','FLOAT_VECTOR','POINT')
    a.data.foreach_set('vector',[component for co in points for component in co])


def sphere(name, radius, m, segments=112, rings=56):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,radius=radius)
    o=bpy.context.object;o.name=name;o.data.name=name+'_Mesh';o.data.materials.append(m)
    for p in o.data.polygons:p.use_smooth=True
    attr(o.data,[(v.co/radius+Vector((1,1,1)))*.5 for v in o.data.vertices])
    return o


def sites(n):
    rng=random.Random(24310)
    pts=[]
    for i in range(n):
        z=1-2*(i+.54)/n;lon=(2.39996323*i+.37)+rng.uniform(-.17,.17)
        lateral=math.sqrt(max(0,1-z*z));p=Vector((lateral*math.cos(lon),lateral*math.sin(lon),z+rng.uniform(-.096,.096)))
        pts.append(p.normalized())
    return pts


def boundary(points,i):
    s=points[i];planes=[s-other for j,other in enumerate(points) if j!=i]
    corners=[]
    for a,b in itertools.combinations(planes,2):
        v=a.cross(b)
        if v.length_squared<1e-12:continue
        v.normalize()
        for d in (v,-v):
            if all(p.dot(d)>-1e-5 for p in planes) and all((c-d).length_squared>1e-10 for c in corners):corners.append(d)
    t=s.cross(Vector((0,0,1))).normalized()
    t2=s.cross(t).normalized()
    return sorted(corners,key=lambda v:math.atan2(v.dot(t2),v.dot(t)))


def plate(i, s, corners, mats):
    rng=random.Random(870+i*37)
    inside=.56+rng.random()*.226
    steps=8
    pivot=(s*.69+sum(corners,Vector((0,0,0)))*(0.31/len(corners))).normalized()*.845
    world=[];fs=[];roles=[];fpos={}
    white=Vector((1,1,1))
    def pos(key,d,depth):
        if key in fpos:return fpos[key]
        fpos[key]=len(world);world.append(d*depth)
        return fpos[key]
    def face(ids,kind):fs.append(list(ids));roles.append(kind)
    M=len(corners)
    # Each geodesic edge is tessellated, reused across two radial fans and
    # reconstructed as one topological edge over all five depth shells.
    links=[]
    for j in range(M):
        a,b=corners[j],corners[(j+1)%M]
        for k in range(steps):
            t=k/steps
            p=a.lerp(b,t).normalized()
            if k not in (0,steps) and 0<k<steps:
                waves=math.sin(t*math.pi)**2
                # Physical edge chips are tiny on the assembled globe, but
                # each piece has an authored non-cylindrical inner border.
                p=p.lerp(s,waves*(.012+.012*math.sin(k*2.7+j*3+i*1.1))).normalized()
            links.append(p)
    L=len(links)
    for level in (0,4):
        R=.998 if level==0 else inside
        c=pos((level,-1),s,R)
        for k in range(L):
            j=(k+1)%L
            # Ring strips on the outer face give a continuously smooth shell;
            # no single flat fan triangle across the small visible chunks.
            a=c;b=c
            for u in range(1,steps+1):
                f=u/steps
                def at(index):
                    h=s.lerp(links[index],f).normalized()
                    rip=math.sin(index*.89+i*.61)*math.sin(f*3.1)*.005
                    th=R-rip if level==0 else inside+rip*2.2
                    return pos((level,index,u),h,th)
                aa,bb=at(k),at(j)
                if u==1:face((c,aa,bb) if level==0 else (c,bb,aa),0 if level==0 else 4)
                else:face((a,aa,bb,b) if level==0 else (b,bb,aa,a),0 if level==0 else 4)
                a,b=aa,bb
    for k in range(L):
        for layer in (1,2,3):
            phase=math.sin(k*.53+1.6*i)+.43*math.sin(k*1.74+.37*i)
            rad=(.963,.882,.829)[layer-1]+phase*(.013,.018,.020)[layer-1]
            u=links[k].lerp(s,(.012,.024,.031)[layer-1]+.010*phase).normalized()
            pos((layer,k,steps),u,rad)
    for k in range(L):
        j=(k+1)%L
        for layer in range(4):
            face((fpos[(layer,k,steps)],fpos[(layer+1,k,steps)],fpos[(layer+1,j,steps)],fpos[(layer,j,steps)]),layer+1)
    name=f'Orbit_Plate_{i+1:02}'
    mesh=bpy.data.meshes.new(name+'_Mesh');mesh.from_pydata([v-pivot for v in world],[],fs);mesh.update()
    for m in mats:mesh.materials.append(m)
    for f,role in zip(mesh.polygons,roles):f.material_index=role;f.use_smooth=role in (0,4)
    # Force outward normals of the independent, watertight volume.
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
    attr(mesh,[(v+white)*.5 for v in world])
    uv=mesh.uv_layers.new(name='SphericalRest');uvdat=uv.data
    for poly in mesh.polygons:
        vals=[]
        for j in poly.loop_indices:
            h=world[mesh.loops[j].vertex_index].normalized()
            vals.append((j,.5+math.atan2(h.y,h.x)/TAU,.5+math.asin(max(-1,min(1,h.z)))/math.pi))
        wrap=max(x[1] for x in vals)-min(x[1] for x in vals)>.5
        for j,u,w in vals:uvdat[j].uv=(u+int(wrap and u<.5),w)
    ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);ob.location=pivot
    ob['RestRadius']=float(pivot.length);ob['PresentationOnly']=True;ob['TriangularCornerCount']=len(corners)
    return ob


def geom_check(o):
    mesh=o.data;mesh.calc_loop_triangles()
    bm=bmesh.new();bm.from_mesh(mesh)
    r=dict(name=o.name,verts=len(bm.verts),edges=len(bm.edges),tris=len(mesh.loop_triangles),
           boundary_edges=sum(not e.is_manifold for e in bm.edges),volume=round(abs(bm.calc_volume()),8),
           center=[round(x,7) for x in o.location],slots=[s.material.name for s in o.material_slots], uv_layers=len(mesh.uv_layers))
    bm.free();return r


def fbx(path,obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_space_transform=True,add_leaf_bones=False,
        use_mesh_modifiers=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='AUTO')


def collection(name,objects):
    coll=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(coll)
    for o in objects:
        for host in tuple(o.users_collection):host.objects.unlink(o)
        coll.objects.link(o)
    return coll


def aimed(obj,at):obj.rotation_euler=(Vector(at)-obj.location).to_track_quat('-Z','Y').to_euler()


def light(name,color,power,position,size):
    data=bpy.data.lights.new(name,'AREA');data.color=rgb(color)[:3];data.energy=power;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=position;aimed(o,(0,0,0));return o


def setup_stage():
    sc=bpy.context.scene
    sc.render.engine='CYCLES';sc.cycles.device='CPU';sc.cycles.use_denoising=True
    sc.cycles.max_bounces=4;sc.cycles.diffuse_bounces=2;sc.cycles.transmission_bounces=3
    sc.render.film_transparent=True
    sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
    sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
    sc.world=bpy.data.worlds.new('Faint ultraviolet ambient');sc.world.use_nodes=True
    world=sc.world.node_tree.nodes.get('Background');world.inputs['Color'].default_value=rgb('A896C3');world.inputs['Strength'].default_value=.28
    c=bpy.data.cameras.new('Orbit orthographic plate'); c.type='ORTHO';c.ortho_scale=2.36
    ob=bpy.data.objects.new('Orbit orthographic plate',c);bpy.context.collection.objects.link(ob)
    ob.location=(3.45,-8.70,3.11);aimed(ob,(0,0,0));sc.camera=ob
    light('Soft warm sun','FFDAAD',507,(-3.3,-4.4,4.9),4.4)
    light('Reflected blue edge','A9C9F5',222,(3.7,1.8,1.5),2.7)
    light('Dusty low return','E390AF',79,(-1,-1.7,-3.7),3.7)
    return sc


def laid_pieces(plates,b):
    for i,o in enumerate(plates):
        anchor=o.location.copy()
        radial=anchor.normalized()
        stride=(.33+((i*19+73)%23)*.019)*b
        o.location=anchor+radial*stride+Vector((0,0,.074*math.sin(i*1.88)*b))
        o.rotation_euler=(b*.45*math.sin(i*2.13+.7),b*.32*math.sin(i*2.71+.1),b*.30*math.cos(i*1.96))


def main():
    opt=args();opt.stage.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system='METRIC'
    mats=rocky_materials();cloud=envelope_material('Orbit_CloudSilk',True);rim=envelope_material('Orbit_IceRim',False)
    core=[sphere('Orbit_Globe',1,mats[0]),sphere('Orbit_Clouds',1.012,cloud),sphere('Orbit_Rim',1.028,rim,96,48)]
    points=sites(15)
    pieces=[plate(i,s,boundary(points,i),mats) for i,s in enumerate(points)]
    obs=core+pieces
    proof=[geom_check(o) for o in obs]
    assert len(pieces)==15
    assert all(p['boundary_edges']==0 and p['volume']>1e-4 and p['uv_layers']>=1 for p in proof),proof
    fbx(opt.stage/'OrbitalGlobe.fbx',core);fbx(opt.stage/'OrbitalPlates.fbx',pieces)
    A=collection('01 · Orbit / three authentic spheres',core)
    B=collection('02 · Fifteen independent closed tectonic bodies',pieces);B.hide_render=True;B.hide_viewport=True
    sc=setup_stage();sc.render.resolution_x=sc.render.resolution_y=opt.resolution;sc.cycles.samples=opt.samples
    bpy.ops.wm.save_as_mainfile(filepath=str(opt.stage/'DropIt-Orbital.blend'),compress=True)
    opt.stage.joinpath('OrbitalGeometry.json').write_text(json.dumps({'contract':'original Blender metres / no physics',
        'objects':proof,'atlas':{'globe':len(core),'solid_plates':len(pieces),
        'tris_globe_with_air':sum(p['tris'] for p in proof[:3]),'tris_plates':sum(p['tris'] for p in proof[3:])}},indent=2)+'\n')
    if opt.render in ('orbit','all'):
        sc.render.filepath=str(opt.stage/'OrbitalWhole.png');bpy.ops.render.render(write_still=True)
    if opt.render in ('fire','all'):
        A.hide_render=True;B.hide_render=False;B.hide_viewport=False
        laid_pieces(pieces,.92)
        sc.camera.data.ortho_scale=3.325
        light('Break heated core','FF7640',161,(.0,.10,.03),1.0)
        light('Rim fill at broken plates','F2A08B',82,(1.9,-1.6,-1.5),2.2)
        sc.render.filepath=str(opt.stage/'OrbitalBroken.png');bpy.ops.render.render(write_still=True)
    print('ORBIT MODELS SAVED',len(obs), sum(p['tris'] for p in proof))


if __name__=='__main__':main()

"""Reconstruct selected *ordinary* campaign frames from dotnet sea exports using Blender.
blender -b -t 3 -P ArtSource/PetrifiedCut/contact_sheet.py -- <before exports> <after exports> <out>
Same camera and geometry. No claim that this is a native Player capture; no HUD/particles.
Inputs/outputs live outside the repo. Blender 4.3+; Numpy ships with Blender.
"""
import bpy,sys,math,csv
from pathlib import Path
import numpy as np
from mathutils import Vector as V,Matrix,Quaternion
repo=Path(__file__).resolve().parents[2];before,after,out=[Path(x).resolve() for x in sys.argv[sys.argv.index('--')+1:]][:3]
out.mkdir(parents=True,exist_ok=True)
root=repo/'Game/Assets/DropIt/Resources/DropIt/PetrifiedCut';sc=bpy.context.scene
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete()
sc.render.engine='CYCLES';sc.cycles.samples=36;sc.cycles.use_denoising=False;sc.render.threads_mode='FIXED';sc.render.threads=3
sc.render.resolution_x=800;sc.render.resolution_y=600;sc.render.resolution_percentage=100
sc.view_settings.view_transform='Standard';sc.view_settings.exposure=-.25
world=sc.world or bpy.data.worlds.new('Studio');sc.world=world;world.use_nodes=True
world.node_tree.nodes.get('Background').inputs[0].default_value=(.235,.259,.297,1)
world.node_tree.nodes.get('Background').inputs[1].default_value=.84
# Scene's orthographic camera, key, fill direction and colours. Neutral world is
# shared in both halves; native sky, HUD, particles and parked rubble are omitted.
conv=Matrix(((1,0,0),(0,0,1),(0,1,0)))
def bm(a):return V((a[0],a[2],a[1]))
def forward(x,y,z,w):return bm(Quaternion((w,x,y,z))@V((0,0,1)))
def lamp(name,quat,energy,rgb):
    light=bpy.data.lights.new(name,'SUN');light.energy=energy;light.angle=math.radians(3);light.color=rgb
    o=bpy.data.objects.new(name,light);sc.collection.objects.link(o);o.rotation_euler=forward(*quat).to_track_quat('-Z','Y').to_euler()
lamp('Key',(.35317174,.24864330,-.09794319,.8965787),2.75,(1,.945,.865));lamp('Fill',(.19861999,-.45743906,.10560813,.8603177),.94,(1,1,1))
lens=bpy.data.cameras.new('Miniature');cam=bpy.data.objects.new('Miniature',lens);sc.collection.objects.link(cam);sc.camera=cam
lens.type='ORTHO';lens.ortho_scale=2*7.44*sc.render.resolution_x/sc.render.resolution_y
view=forward(.034791913,-.0784113,.002738183,.99631006);cam.rotation_euler=view.to_track_quat('-Z','Y').to_euler()

def srgb(a):
    x=a/255;return x/12.92 if x<.04045 else ((x+.055)/1.055)**2.4
names=('slate','marl','chlorite','sandstone','calcite','coquina')
oldinks=((52,70,84),(98,121,132),(118,166,161),(190,147,102),(229,201,158),(199,127,115))
def mats(new):
    out=[]
    for i,name in enumerate(names):
        m=bpy.data.materials.new(name+(' detail' if new else ' old'));m.use_nodes=True;n=m.node_tree.nodes;l=m.node_tree.links
        p=n.get('Principled BSDF');p.inputs['Roughness'].default_value=1-([.18,.26,.38,.16,.66,.28][i] if new else .22)
        p.inputs['Base Color'].default_value=tuple(srgb(v) for v in oldinks[i])+(1,)
        if new:
            col=n.new('ShaderNodeTexImage');col.image=bpy.data.images.load(str(root/(name+'.png')))
            nr=n.new('ShaderNodeTexImage');nr.image=bpy.data.images.load(str(root/(name+'-n.png')));nr.image.colorspace_settings.name='Non-Color'
            normal=n.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=[.54,.48,.62,.56,.58,.67][i]
            l.new(col.outputs['Color'],p.inputs['Base Color']);l.new(nr.outputs['Color'],normal.inputs['Color']);l.new(normal.outputs['Normal'],p.inputs['Normal'])
        out.append(m)
    return out
materials=[mats(False),mats(True)]
def obj(data,name,position=(0,0,0),scale=(1,1,1)):
    o=bpy.data.objects.new(name,data);sc.collection.objects.link(o);o.location=position;o.scale=scale;return o
def geometry(tris,face,matidx,normal,inks,new,salt,name):
    n=len(tris);pts=tris.reshape(-1,3)
    # Axis permutation changes handedness; reverse winding to retain actual face normals.
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(pts[:,[0,2,1]].tolist(),[],np.arange(3*n).reshape(n,3)[:,[0,2,1]].tolist())
    for m in inks:mesh.materials.append(m)
    mesh.polygons.foreach_set('material_index',matidx.astype(np.int32))
    mesh.update()
    if normal is not None:
        mesh.polygons.foreach_set('use_smooth',np.ones(n,dtype='bool'));mesh.normals_split_custom_set_from_vertices(normal.reshape(-1,3)[:,[0,2,1]].tolist())
    if new:
        flat=np.cross(tris[:,1,:]-tris[:,0,:],tris[:,2,:]-tris[:,0,:]);flat[face!=0]=[0,0,-1];ax,ay,az=np.abs(flat).T
        x,y,z=tris.transpose(2,0,1)
        v=np.where((ay>az*1.12)[:,None]&(ay>ax)[:,None],z,y)
        u=np.where(((ax>az*1.12)&~((ay>az*1.12)&(ay>ax)))[:,None],z,x)
        pitch=np.choose(matidx,[.14,.055,.055,.22,.055,-.14])[:,None]
        uu=(u+v*pitch)*.29+matidx[:,None]*.341+salt*.223;vv=(v-u*pitch)*.29+matidx[:,None]*.117+salt*.319
        uv=mesh.uv_layers.new(name='World-scale stone cut')
        uv.data.foreach_set('uv',np.stack([uu,vv],axis=2)[:,[0,2,1],:].astype('float32').ravel())
    return mesh

with bpy.data.libraries.load(str(repo/'ArtSource/Wave0/DropIt.blend'),link=False) as (src,dst):
    dst.objects=[n for n in src.objects if n in ('Sock','Washer_Body','Washer_Door','Slab_Intact','Slab_Seam')]
stock={o.name:o for o in dst.objects}
def stock_obj(name,dx,dz,scalex=1,rotation=None):
    o=stock[name];bb=(rotation or Matrix.Identity(3));s=obj(o.data,'actual '+name)
    s.location=V((dx,0,dz))+bb@V((o.location.x*scalex,o.location.y,o.location.z));s.scale=(scalex,1,1)
    s.rotation_euler=(bb@o.rotation_euler.to_matrix()).to_euler();return s
def rows(path):
    with open(path) as f:return list(csv.DictReader(f,delimiter='\t'))
fl=rows(after/'flight.tsv');beds=rows(after/'floors.tsv');keys=rows(after/'bed-keys.tsv');hits=rows(after/'hits.tsv')
def real_frame(depth):
    row=min(fl,key=lambda r:abs(float(r['washer_center_d'])-depth));now=float(row['time_s']);bottom=float(row['washer_bottom_d'])
    hit_time=max((float(r['time_s']) for r in hits if float(r['time_s'])<=now),default=-1e9)
    nxt=min((f for f in fl if float(f['time_s'])>now),key=lambda f:float(f['time_s']),default=row)
    dt=float(nxt['time_s'])-now;vel=(float(nxt['washer_bottom_d'])-bottom)/max(.001,dt)
    j=math.exp(-max(0,now-hit_time)*12) if now-hit_time<.34 else 0
    ang=math.sin(now*3.1)*vel*1.25+j*9*math.sin((now-hit_time)*30)
    rot=conv@((Matrix.Rotation(math.radians(17),3,'Y')@Matrix.Rotation(math.radians(1),3,'X')@Matrix.Rotation(math.radians(ang),3,'Z')))@conv
    return row,rot
cache={}
for tag,d in [('reef',134.5),('geode',225.3),('shale',268.4)]:
    frame,rotation=real_frame(d);now=float(frame['time_s']);cx=float(frame['x']);cy=-float(frame['washer_center_d'])
    # Centre = live bottom minus 0.70 m in the deep band (Miniature.Track).
    focus=V((0,0,-float(frame['washer_bottom_d'])-.70));cam.location=focus-view*34
    for new,src in enumerate((before,after)):
        placed=[]
        for fname in sorted(src.glob('mesh-*.tsv')):
            try:vertices=np.loadtxt(fname)
            except ValueError:continue
            pp=vertices[:,2:].reshape(-1,3,3)
            if pp[:,:,1].max()<cy-12 or pp[:,:,1].min()>cy+12:continue
            key=(new,fname.name)
            if key not in cache:
                norms=np.loadtxt(src/fname.name.replace('mesh-','normals-')).reshape(-1,3,3)
                cache[key]=geometry(pp,vertices[:,0],vertices[:,1].astype(int),norms,materials[new],new,0,fname.name)
            placed.append(obj(cache[key],fname.name))
        for floor,krow in zip(beds,keys):
            r=int(floor['floor']);level=-float(floor['bed_d'])
            if abs(level-cy)>11:continue
            strike=next((x for x in hits if int(x['floor'])==r and x['open']=='True' and x['fixture']=='False' and now-float(x['time_s'])>.04),None)
            gap=float(strike['impact_x']) if strike else 0;left=(gap+4.8)/2;right=(4.8-gap)/2
            for i in range(5):
                if strike and i==2:continue
                center=(-6+(i+.5)*left if i<2 else 6-(4.5-i)*right if i>2 else gap) if strike else (i-2)*2.4
                sx=(left/2.4 if i<2 else right/2.4 if i>2 else 1) if strike else 1
                if not new:
                    placed.append(stock_obj('Slab_Intact',center,level,sx));continue
                design=int(krow['ABCDE'[i]]);key=('bed',design)
                if key not in cache:
                    v=np.loadtxt(after/f'bed-{design}-whole.tsv');cache[key]=geometry(v[:,1:].reshape(-1,3,3),v[:,0]*0,v[:,0].astype(int),None,materials[1],1,design,'True breakable slab')
                placed.append(obj(cache[key],'Actual bed geometry',(center,0,level),(sx,1,1)))
            for lane in range(5):
                x=(lane-2)*1.2+float(floor['shift'])
                if (int(floor['weak_mask'])&(1<<lane)) and not (strike and abs(x-gap)<=1.2):placed.append(stock_obj('Slab_Seam',x,level))
        for n in ('Washer_Body','Washer_Door','Sock'):placed.append(stock_obj(n,cx,cy,1,rotation))
        sc.render.filepath=str(out/(tag+('-after' if new else '-before')+'.png'));bpy.ops.render.render(write_still=True)
        for o in placed:bpy.data.objects.remove(o,do_unlink=True)

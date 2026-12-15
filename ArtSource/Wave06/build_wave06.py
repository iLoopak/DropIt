"""Original executive cutaway for DROP IT! Wave 0.6. Asset outputs only."""
from pathlib import Path
import bpy, bmesh, json, math, sys
from math import cos,sin,pi,sqrt
from mathutils import Vector as V, Matrix
from mathutils.geometry import tessellate_polygon
SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
OUT=BASE/'Game/Assets/DropIt/Art/Wave06'
PROOF=BASE/'Proof'
OUT.mkdir(parents=True,exist_ok=True)
PROOF.mkdir(parents=True,exist_ok=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['all']
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
def linear(h):
    x=[int(h[i:i+2],16)/255 for i in [1,3,5]]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in x)+(1,)
# sRGB, Unity smoothness, metallic; no imported images or translucent shader dependence.
pal={
    'ExecOak':('#B37B4A',.28,0), 'ExecOakLight':('#C9985E',.30,0),
    'ExecOakDark':('#825036',.26,0), 'ExecWalnut':('#51352A',.22,0),
    'ExecBrass':('#C89355',.42,.48), 'ExecGlint':('#E0B786',.53,.38),
    'ExecBlack':('#202C2D',.26,.08), 'ExecSlate':('#314746',.27,0),
    'ExecForest':('#214D42',.22,.02), 'ExecLeather':('#194039',.26,.02),
    'ExecLeatherEdge':('#356C56',.31,0), 'ExecSuede':('#233735',.20,0),
    'ExecPorcelain':('#F4DFB4',.43,0), 'ExecCrema':('#D7BE92',.30,0),
    'ExecPaper':('#F0E0C0',.18,0), 'ExecEspresso':('#513022',.46,0),
    'ExecPlaster':('#BFAD87',.19,0), 'ExecFelt':('#5A6252',.18,0),
    'ExecCutClay':('#E7C599',.26,0), 'ExecCutEdge':('#F2D8A5',.34,0),
    'ExecSky':('#93AEBB',.17,0), 'ExecHaze':('#BAC1B8',.13,0),
    'ExecSun':('#EBCB8A',.36,0), 'ExecDistant':('#7B96A6',.19,0),
    'ExecMidrise':('#577F8D',.22,0), 'ExecCity':('#415F70',.19,0),
    'ExecRoof':('#668C97',.23,.03), 'ExecWindow':('#98A8A2',.32,0),
    'ExecRib':('#6F4A38',.25,0), 'ExecVein':('#DFAC73',.25,0),
    'ExecLeaf':('#4A7653',.24,0), 'ExecLeafLight':('#7B9C64',.24,0),
    'ExecLeafDark':('#27483B',.22,0), 'ExecSoil':('#44382B',.13,0),
}
mats={}
for k,(h,s,m) in pal.items():
    ma=bpy.data.materials.new(k);ma.use_nodes=True;ma.diffuse_color=linear(h)
    bs=ma.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=linear(h)
    bs.inputs['Metallic'].default_value=m;bs.inputs['Roughness'].default_value=1-s
    ma.metallic=m;ma.roughness=1-s;mats[k]=ma
def palette():
    (OUT/'palette.json').write_text(json.dumps({'materials':[
        dict(name=k,hex=h,smoothness=s,metallic=m) for k,(h,s,m) in pal.items()
    ]},indent=2)+'\n')
stats={}
def rot(axis,deg):
    return Matrix.Rotation(math.radians(deg),3,axis)
def aim(d):
    return V((0,0,1)).rotation_difference(V(d).normalized()).to_matrix()
def empty_geometry():
    return [],[],[]
class Part:
    def __init__(self,name,piv=(0,0,0)):
        self.name=name;self.p=V(piv)
        self.v,self.f,self.m=empty_geometry()
    def add(self,p,v,f,col,R=None):
        base=len(self.v);p=V(p)-self.p
        if R is None: self.v.extend(p+V(q) for q in v)
        else: self.v.extend(p+R@V(q) for q in v)
        self.f.extend(tuple(i+base for i in face) for face in f)
        self.m.extend([col]*len(f) if isinstance(col,str) else col)
    def box(self,p,size,col,b=.02,n=3,R=None):
        bm=bmesh.new();bmesh.ops.create_cube(bm,size=1)
        for v in bm.verts:
            for j in range(3): v.co[j]*=size[j]
        if b>0:
            bmesh.ops.bevel(bm,geom=list(bm.edges),offset=min(min(size)*.477,b),segments=n,profile=.5,affect='EDGES')
        bm.verts.index_update();self.add(p,[v.co.copy() for v in bm.verts],[[v.index for v in f.verts] for f in bm.faces],col,R)
        bm.free()
    def revolve(self,p,profile,col,n=48,d=(0,0,1),ring=False,ph=0):
        v=[];f=[];c=[]
        for r,h in profile:
            for i in range(n):
                a=(i+ph)*2*pi/n;v.append((r*cos(a),r*sin(a),h))
        k=len(profile)
        for s in range(k if ring else k-1):
            t=(s+1)%k
            for i in range(n):
                j=(i+1)%n;f.append((s*n+i,s*n+j,t*n+j,t*n+i))
                c.append(col if isinstance(col,str) else col[s])
        if not ring:
            f.extend([tuple(reversed(range(n))),tuple(range((k-1)*n,k*n))])
            c.extend([col,col] if isinstance(col,str) else [col[0],col[-1]])
        self.add(p,v,f,c,aim(d))
    def cyl(self,p,r,h,col,d=(0,0,1),n=32,b=.0,rt=None):
        rt=r if rt is None else rt
        if b:
            b=min(b,h*.48,r*.48,rt*.48);q=.29289*b
            profile=[(r-b,-h/2),(r-q,-h/2+q),(r,-h/2+b),(rt,h/2-b),(rt-q,h/2-q),(rt-b,h/2)]
        else: profile=[(r,-h/2),(rt,h/2)]
        self.revolve(p,profile,col,n,d)
    def rod(self,a,b,r,col,n=16,rb=None,edge=0):
        a,b=V(a),V(b);self.cyl((a+b)*.5,r,(b-a).length,col,b-a,n,edge,rb)
    def ball(self,p,rad,col,n=20,k=10,R=None):
        v=[(0,0,-rad[2])];f=[]
        for j in range(1,k):
            a=pi*(j/k-.5)
            v.extend((rad[0]*cos(a)*cos(2*pi*i/n),rad[1]*cos(a)*sin(2*pi*i/n),rad[2]*sin(a)) for i in range(n))
        top=len(v);v.append((0,0,rad[2]))
        for i in range(n):
            t=(i+1)%n
            f.extend([(0,t+1,i+1),(top,top-n+i,top-n+t)])
            for j in range(k-2): f.append((j*n+1+i,j*n+1+t,(j+1)*n+1+t,(j+1)*n+1+i))
        self.add(p,v,f,col,R)
    def tube(self,ps,rs,col,n=12,orient=(0,1,0)):
        pts=list(map(V,ps));v=[];f=[];cs=[];m=len(pts)
        if isinstance(rs,(float,int)): rs=[rs]*m
        last=V(orient)
        for i,c in enumerate(pts):
            q=(pts[min(m-1,i+1)]-pts[max(i-1,0)]).normalized()
            u=q.cross(last)
            if u.length<1e-5:u=q.orthogonal()
            u.normalize();w=u.cross(q).normalized();last=w
            r=rs[i];a,b=(r,r) if isinstance(r,(float,int)) else r
            for j in range(n):
                t=2*pi*j/n;v.append(c+u*(a*cos(t))+w*(b*sin(t)))
            if i:
                for j in range(n):
                    t=(j+1)%n;f.append(((i-1)*n+j,i*n+j,i*n+t,(i-1)*n+t))
                    cs.append(col if isinstance(col,str) else col[i-1])
        f.extend([tuple(range(n)),tuple(reversed(range((m-1)*n,m*n)))])
        cs.extend([col,col] if isinstance(col,str) else [col[0],col[-1]])
        self.add((0,0,0),v,f,cs)
    def poly(self,poly2,z0,z1,col,p=(0,0,0),R=None,side=None):
        k=len(poly2);v=[(x,y,z) for z in [z0,z1] for x,y in poly2]
        f=[tuple(reversed(range(k))),tuple(range(k,k*2))];cs=[col,col]
        for j in range(k):
            t=(j+1)%k;f.append((j,t,t+k,j+k));cs.append(side or col)
        self.add(p,v,f,cs,R)
    def final(self):
        names=list(dict.fromkeys(self.m))
        mesh=bpy.data.meshes.new(self.name+'Mesh')
        mesh.from_pydata(self.v,[],self.f)
        for name in names: mesh.materials.append(mats[name])
        for r,c in zip(mesh.polygons,self.m):r.material_index=names.index(c)
        mesh.update()
        bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        for f in bm.faces:f.smooth=True
        for edge in bm.edges: edge.smooth=edge.is_manifold and edge.calc_face_angle(2)<.75
        bm.to_mesh(mesh);bm.free()
        mesh.update()
        o=bpy.data.objects.new(self.name,mesh);sc.collection.objects.link(o);o.location=self.p
        mod=o.modifiers.new('Soft enamel normals','WEIGHTED_NORMAL');mod.keep_sharp=True;mod.weight=45
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
        return o

def group_export(name,parts):
    bpy.ops.object.select_all(action='DESELECT')
    paths=[]
    for o in parts:
        o.select_set(True);bpy.context.view_layer.objects.active=o
        m=o.data;m.calc_loop_triangles()
        verts=[o.location+v.co for v in m.vertices]
        paths.append(dict(name=o.name,pivot=[round(o.location[i],6) for i in (0,2,1)],slots=[s.name for s in m.materials],
                          min=[round(min(q[i] for q in verts),6) for i in (0,2,1)],
                          max=[round(max(q[i] for q in verts),6) for i in (0,2,1)],
                          tris=len(m.loop_triangles),vertices=len(verts)))
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='OFF',use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
    col=bpy.data.collections.new(name);sc.collection.children.link(col)
    for o in parts:
        col.objects.link(o);sc.collection.objects.unlink(o)
    stats[name]=paths
    print(name,sum(q['tris'] for q in paths),'triangles',flush=True)
    (SRC/(name+'-audit.json')).write_text(json.dumps(paths,indent=2)+'\n')
    return parts


for module in ['executive','boarddesk','preview']:
    path=SRC/(module+'.py')
    if path.exists(): exec(compile(path.read_text(),module+'.py','exec'))
palette()
assets={}
if 'Executive' in args or 'all' in args: assets['Executive']=executive()
if 'ExecutiveDesk' in args or 'all' in args: assets['ExecutiveDesk']=executive_desk()
if 'preview' in args: proof_views(assets)
if 'all' in args: bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'ExecutiveSuite.blend'),compress=True)

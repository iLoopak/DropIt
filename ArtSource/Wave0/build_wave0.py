"""DROP IT! Original, parameterised Blender kit. Run Blender -b --factory-startup --python-exit-code 1 -P build_wave0.py -- all preview."""
from pathlib import Path
import bpy, bmesh, json, math, sys
from math import cos,sin,pi,sqrt
from mathutils import Vector as V, Matrix
from mathutils.geometry import tessellate_polygon
SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
OUT=BASE/'Game/Assets/DropIt/Art/Wave0'
PROOF=BASE/'Proof'
OUT.mkdir(parents=True,exist_ok=True); PROOF.mkdir(parents=True,exist_ok=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['all']
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
def linear(hex):
    rgb=[int(hex[i:i+2],16)/255 for i in [1,3,5]]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in rgb)+(1,)
# sRGB, Unity smoothness, metallic. The art is independent of textures and font installation.
pal={
'Enamel': ('#FF6008',.72,.06), 'HotTrim': ('#F97713',.59,.05), 'DeepLip': ('#AD370F',.38,.05),
'Ivory': ('#FFF4DC',.47,.05), 'Alu': ('#B5C9CB',.61,.42), 'Tin': ('#6F8586',.53,.39),
'Gasket': ('#192735',.24,.03), 'Midnight': ('#102347',.74,.06), 'GlassEdge': ('#234166',.72,.05),
'Glint': ('#99D9E7',.47,0), 'Ice': ('#DDF9F3',.52,0), 'LED': ('#B6F9AE',.55,0),
'SockRed': ('#D72832',.20,0), 'SockToe': ('#B2132D',.23,0), 'SockTrim': ('#FFDDC0',.26,0),
'Sage': ('#94AD83',.16,0), 'SageBase': ('#789578',.21,0), 'SageEdge': ('#BBD0A2',.24,0),
'Pine': ('#164F42',.22,.02), 'PineLight': ('#2D7162',.25,0), 'PineDeep': ('#113B35',.19,.06),
'Custard': ('#EDD0A3',.25,0), 'Break': ('#C69B70',.14,0), 'Oat': ('#F6E2BD',.28,0),
'Toffee': ('#D99B22',.31,0), 'Caramel': ('#A36625',.27,0), 'Honey': ('#E7B347',.36,0),
'Walnut': ('#80462C',.24,0), 'Pot': ('#B5593E',.28,0), 'Soil': ('#4A352A',.15,0),
'Leaf': ('#448253',.17,0), 'LeafTip': ('#779F42',.25,0), 'LeafDark': ('#1A6250',.17,0),
'BackGlass': ('#5C8F8B',.39,0), 'LightGlass': ('#A9CCC0',.32,0), 'Paper': ('#F3EFCD',.20,0),
'Bolt': ('#364944',.29,.35), 'SeamDark': ('#795944',.15,0), 'SeamLight': ('#FCECB6',.19,0),
'Teal': ('#346660',.28,.04), 'Sand': ('#D4C198',.21,0), 'Rubber': ('#233631',.14,0),
'Copper': ('#A75630',.39,.14), 'Tangerine': ('#FF8344',.39,0), 'Turq': ('#80B9A6',.22,.03),
}
(OUT/'palette.json').write_text(json.dumps({'materials':[dict(name=k,hex=h,smoothness=s,metallic=m) for k,(h,s,m) in pal.items()]},indent=2)+'\n')
mats={}
for k,(h,s,m) in pal.items():
    ma=bpy.data.materials.new(k);ma.use_nodes=True;ma.diffuse_color=linear(h)
    bs=ma.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=linear(h)
    bs.inputs['Metallic'].default_value=m;bs.inputs['Roughness'].default_value=1-s
    ma.metallic=m;ma.roughness=1-s;mats[k]=ma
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

def washer():
    F=(0,-1,0)
    b=Part('Washer_Body')
    b.box((0,.01,.022),(1.992,1.56,2.045),'Enamel',.074,6)
    b.box((0,.00,1.006),(1.99,1.56,.088),'HotTrim',.041,4)
    b.box((0,-.013,1.01),(1.974,1.565,.077),'Enamel',.035,4)
    b.box((0,-.761,.775),(1.974,.090,.425),'DeepLip',.044,5)
    b.box((0,-.773,.783),(1.967,.087,.399),'Enamel',.043,5)
    b.box((0,-.777,-.904),(1.91,.039,.159),'DeepLip',.017,3)
    b.box((0,-.790,-.908),(1.907,.036,.15),'Enamel',.015,3)
    # Detergent drawer with inset grip and two enamel rails
    b.box((-.583,-.819,.791),(.604,.023,.255),'DeepLip',.011,3)
    b.box((-.583,-.83,.792),(.578,.036,.228),'HotTrim',.016,3)
    b.box((-.583,-.843,.796),(.573,.024,.218),'Enamel',.011,3)
    b.box((-.583,-.858,.817),(.405,.027,.059),'DeepLip',.013,3)
    b.box((-.583,-.869,.846),(.408,.027,.027),'Ivory',.011,3)
    for j in range(3):
        b.cyl((-.727+j*.047,-.859,.735),.012,.011,'Ivory',F,n=14)
    # Scalloped selector with enamel index
    b.cyl((-.022,-.821,.792),.159,.062,'DeepLip',F,n=64,b=.018)
    b.cyl((-.022,-.859,.792),.140,.038,'Tin',F,n=64,b=.009)
    b.cyl((-.022,-.886,.792),.128,.074,'Ivory',F,n=64,b=.018)
    b.cyl((-.022,-.923,.792),.096,.008,'Alu',F,n=48,b=.003)
    b.box((.008,-.932,.855),(.022,.016,.063),'Midnight',.007,2,rot('Y',26))
    for j in range(11):
        a=pi*(.02+.096*j)
        b.box((-.022+.179*cos(a),-.824,.792+.17*sin(a)),(.012,.012,.026 if j%5==0 else .015),'Ivory',.004,2,rot('Y',90-math.degrees(a)))
    # E-ink-like status. Bars imply progress instead of a score.
    b.box((.521,-.818,.794),(.711,.035,.231),'DeepLip',.017,3)
    b.box((.521,-.83,.794),(.676,.038,.203),'Gasket',.018,3)
    b.box((.459,-.849,.796),(.45,.01,.119),'Midnight',.004,2)
    for j in range(8):
        b.box((.275+.047*j,-.859,.809),(.03,.014,.042 if j<=4 else .012),'LED' if j<=4 else 'Tin',.005,2)
    b.box((.345,-.857,.767),(.166,.013,.01),'Alu',.002,2)
    b.cyl((.757,-.855,.796),.056,.026,'Ivory',F,n=36,b=.01)
    b.cyl((.757,-.875,.796),.031,.017,'Pine',F,n=36)
    # Feet and lower access cap
    for x in (-.79,.79):
        for y in (-.61,.61):
            b.cyl((x,y,-1.007),.105,.086,'Gasket',b=.017)
    b.cyl((.781,-.811,-.904),.064,.019,'DeepLip',F,n=32,b=.008)
    b.cyl((.781,-.82,-.904),.051,.019,'HotTrim',F,n=32,b=.006)
    # Pressed side panels and raised arrow (Blender local X on the right, game local +X)
    for side in (-1,1):
        for y in (-.57,.57):
            b.box((side*.997,y,-.066),(.006,.048,1.582),'DeepLip',.002,2)
        for z in (-.856,.76):
            b.box((side*.997,0,z),(.006,1.18,.042),'HotTrim',.002,2)
    # cut into overall envelope: footprint remains exactly two metres
    arrow=[(-.213,.605),(.213,.605),(.213,-.139),(.478,-.139),(0,-.716),(-.478,-.139),(-.213,-.139)]
    b.poly(arrow,.993,1.0,'Ivory',R=rot('X',90)@rot('Y',90))
    # hinge hidden behind rim
    b.box((-.669,-.84,-.121),(.138,.142,.255),'Gasket',.031,4)
    b.box((-.688,-.902,-.121),(.124,.094,.2),'Alu',.028,3)
    # Circular seal and nested ceramic door bezels
    c=(0,-.762,-.127)
    b.revolve(c,[(.675,.001),(.702,.026),(.701,.052),(.69,.067),(.666,.076),(.584,.076),(.57,.011)],'DeepLip',88,F,True)
    h=Part('Washer_Door',(-.676,-.844,-.127))
    h.revolve(c,[(.655,.028),(.68,.052),(.68,.095),(.672,.13),(.644,.149),(.559,.149),(.541,.132),(.521,.081),(.52,.026)],['Gasket','Tin','Ivory','Ivory','Ivory','Alu','Gasket','Gasket','Gasket'],96,F,True)
    h.revolve(c,[(.588,.13),(.607,.149),(.607,.16),(.602,.168),(.58,.168),(.574,.154),(.57,.13)],'Alu',96,F,True)
    h.revolve(c,[(.546,.101),(.546,.155),(.54,.172),(.519,.188),(.485,.181),(.48,.149),(.483,.122)],'Gasket',96,F,True)
    h.revolve(c,[(.48,.093),(.492,.153),(.481,.182),(.452,.211),(.39,.236),(.29,.259),(.17,.271),(.059,.275)],['Midnight','GlassEdge','GlassEdge','Midnight','Midnight','Midnight','Midnight'],96,F)
    # graphic highlights hugging the glass, flattened at grazing angles
    for i,(r0,r1,start,end,color) in enumerate([(.353,.418,106,158,'Glint'),(.343,.411,91,101,'Ice'),(.36,.383,255,325,'GlassEdge')]):
        def shine(r,a):
            d=.282-.275*r*r
            return V((r*cos(a),c[1]-d,c[2]+r*sin(a)))
        points=[shine((r0+r1)*.5,math.radians(start+(end-start)*k/24)) for k in range(25)]
        widths=[((r1-r0)*.5*min(1,.38+.39*min(k,24-k)),.008) for k in range(25)]
        h.tube(points,widths,color,8)
    h.box((.633,-.909,-.127),(.083,.074,.209),'Ivory',.035,4)
    # Ribbed sock, pale double stripe, darker toe, bent heel and a real hanging pivot.
    s=Part('Sock',(-.267,-.943,-.636))
    ps=[(-.246,-.897,-.582),(-.263,-.948,-.604),(-.28,-.968,-.629),(-.295,-.978,-.663),(-.301,-.99,-.685),(-.305,-.998,-.711),(-.312,-1.003,-.736),(-.321,-1.008,-.791),(-.341,-1.005,-.871),(-.355,-.998,-.918),(-.382,-.989,-.949),(-.421,-.986,-.955),(-.477,-.981,-.941),(-.519,-.98,-.923),(-.55,-.979,-.909),(-.574,-.975,-.898)]
    widths=[.083,.095,.102,.105,.106,.102,.095,.09,.09,.094,.09,.08,.079,.077,.055,.014]
    cols=['SockTrim' if i in (3,5) else ('SockToe' if i>=12 else 'SockRed') for i in range(15)]
    s.tube(ps,[(w,w*.49) for w in widths],cols,20)
    s.tube([(-.257,-.946,-.594),(-.272,-.963,-.613),(-.283,-.973,-.634)],[(.102,.045),(.113,.052),(.109,.052)],'SockRed',20)
    return group_export('Washer',[b.final(),h.final(),s.final()])

exec(compile((SRC/'export.py').read_text(),'export.py','exec'))

"""Small closed-shell model kit. Z up, +Y toward the back wall. Dimensions in metres."""
import bpy, bmesh, json
from pathlib import Path
from math import sin, cos, pi, radians
from mathutils import Vector as V, Matrix

# Key, sRGB, gloss, metal. The washer owns the saturated orange and darkest glass.
SWATCHES = {
    'Ink':   ('#22393C',.24,.04), 'Lagoon': ('#246163',.31,.04),
    'Tile':  ('#548986',.36,.00), 'Mist':   ('#96B9AE',.24,.00),
    'Glass': ('#ACCAD0',.29,.00), 'Blue':   ('#628995',.22,.00),
    'Berry': ('#913946',.30,.00), 'Jam':    ('#C45859',.28,.01),
    'Wood':  ('#734338',.23,.00), 'Oak':    ('#BB7F56',.25,.00),
    'Brass': ('#D6A557',.42,.37), 'Crust':  ('#E9B96C',.25,.00),
    'Oat':   ('#ECD1A5',.25,.00), 'Milk':   ('#FFF0CC',.34,.00),
    'Tin':   ('#A5BDC0',.52,.38)
}
def linear(code):
    vals = (int(code[i:i+2],16)/255 for i in [1,3,5])
    return tuple(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in vals)+(1,)
def paint(path):
    colors=[]
    for token,(s,g,m) in SWATCHES.items():
        name='Bistro'+token
        c=bpy.data.materials.new(name)
        c.use_nodes=True
        c.diffuse_color=linear(s)
        c.metallic=m
        c.roughness=1-g
        ns=c.node_tree.nodes['Principled BSDF'].inputs
        ns['Base Color'].default_value=linear(s)
        ns['Roughness'].default_value=1-g
        ns['Metallic'].default_value=m
        colors.append(dict(name=name,hex=s,smoothness=g,metallic=m))
    path.write_text(json.dumps(dict(materials=colors),indent=2)+'\n')

def angle(axis,d):
    return Matrix.Rotation(radians(d),3,axis)

class Batch:
    """One renderer per pivot. Each disjoint island stays separately editable with L."""
    def __init__(self,name,piv=(0,0,0)):
        self.name,self.p=name,V(piv)
        self.v,self.f,self.c=[],[],[]
    def island(self,vs,fs,c):
        n=len(self.v)
        self.v.extend(V(q)-self.p for q in vs)
        self.f.extend(tuple(i+n for i in f) for f in fs)
        self.c.extend([c]*len(fs) if isinstance(c,str) else c)
    def box(self,p,size,c,b=.018,n=2,rot=None):
        mesh=bmesh.new()
        bmesh.ops.create_cube(mesh,size=1)
        for v in mesh.verts:
            for i,l in enumerate(size):v.co[i]*=l
        if b:
            bmesh.ops.bevel(mesh,geom=list(mesh.edges),offset=min(min(size)*.48,b),
                             segments=n,profile=.5,affect='EDGES')
        mesh.verts.index_update()
        self.island((V(p)+(rot@v.co if rot else v.co) for v in mesh.verts),
                    [[v.index for v in f.verts] for f in mesh.faces],c)
        mesh.free()
    def loft(self,rings,c):
        # Caps close every stack. Ring order is bottom to top.
        n=len(rings[0]); end=(len(rings)-1)*n
        fs=[(a+j,a+(j+1)%n,a+(j+1)%n+n,a+j+n)
            for a in range(0,end,n) for j in range(n)]
        fs.extend([tuple(range(n-1,-1,-1)),tuple(range(end,end+n))])
        colors=c if isinstance(c,str) else [shade for shade in c for _ in range(n)]+[c[0],c[-1]]
        self.island([v for ring in rings for v in ring],fs,colors)
    def lathe(self,p,profile,c,n=18,axis=(0,0,1),stretch=1,yaw=0):
        rot=V((0,0,1)).rotation_difference(V(axis).normalized()).to_matrix()@angle('Z',yaw)
        vs=[(cos(2*pi*j/n),stretch*sin(2*pi*j/n)) for j in range(n)]
        self.loft([[V(p)+rot@V((r*x,r*y,h)) for x,y in vs] for r,h in profile],c)
    def rod(self,a,b,r,c,n=10):
        self.lathe(a,[(r,0),(r,(V(b)-V(a)).length)],c,n,V(b)-V(a))
    def border(self,pts,r,c,n=8):
        pts=[V(p) for p in pts]; rings=[]
        side=V((0,1,0))
        for i,p in enumerate(pts):
            tangent=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]
            normal=side.cross(tangent).normalized()
            side=tangent.cross(normal).normalized()
            rings.append([p+r*(cos(2*pi*j/n)*normal+sin(2*pi*j/n)*side) for j in range(n)])
        self.loft(rings,c)
    def cameo(self,x,y,z,depth,points,c):
        self.loft([[(x+i,d,z+j) for i,j in points] for d in (y,y-depth)],c)
    def mesh(self,collection):
        geo=bpy.data.meshes.new(collection.name+'__'+self.name)
        geo.from_pydata(self.v,[],self.f)
        slots=list(dict.fromkeys(self.c))
        for col in slots:geo.materials.append(bpy.data.materials['Bistro'+col])
        for f,col in zip(geo.polygons,self.c):f.material_index=slots.index(col)
        geo.update()
        bm=bmesh.new();bm.from_mesh(geo)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        for face in bm.faces: face.smooth=True
        for edge in bm.edges: edge.smooth=edge.is_manifold and edge.calc_face_angle(2)<.75
        bm.to_mesh(geo);bm.free()
        geo.update()
        obj=bpy.data.objects.new(geo.name,geo)
        collection.objects.link(obj)
        obj.location=self.p
        bpy.context.view_layer.objects.active=obj
        norm=obj.modifiers.new('Porcelain edges','WEIGHTED_NORMAL')
        norm.weight=45;norm.keep_sharp=True
        bpy.ops.object.modifier_apply(modifier=norm.name)
        return obj

def export(col,out):
    for o in bpy.context.scene.objects:o.select_set(False)
    before={}
    try:
        for obj in col.objects:
            before[obj]=(obj.name,obj.hide_get(),obj.hide_viewport)
            obj.name=obj.name.split('__')[-1]
            obj.hide_viewport=False;obj.hide_set(False);obj.select_set(True)
            bpy.context.view_layer.objects.active=obj
        bpy.ops.export_scene.fbx(filepath=str(out/(col.name+'.fbx')),use_selection=True,
            object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='OFF',
            use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
    finally:
        for obj,(name,hidden,hide) in before.items():
            obj.name=name;obj.select_set(False);obj.hide_set(hidden);obj.hide_viewport=hide

def bake(name,batches,out,src):
    col=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    audit=[]
    for part in batches:
        obj=part.mesh(col)
        geo=obj.data;geo.calc_loop_triangles()
        points=[obj.location+v.co for v in geo.vertices]
        audit.append(dict(name=part.name,pivot=[round(obj.location[i],6) for i in (0,2,1)],
            slots=[s.name for s in geo.materials],
            min=[round(min(q[i] for q in points),6) for i in (0,2,1)],
            max=[round(max(q[i] for q in points),6) for i in (0,2,1)],
            tris=len(geo.loop_triangles),vertices=len(geo.vertices)))
    export(col,out)
    (src/(name+'-audit.json')).write_text(json.dumps(audit,indent=2)+'\n')
    print(name,sum(q['tris'] for q in audit),'triangles',flush=True)
    return col

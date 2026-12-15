"""Wave 0.7 office toy kit. Coordinates in metres, Blender +Z up / +Y back."""
from math import cos, sin, radians, pi
import bpy
import bmesh
from mathutils import Vector as V, Matrix

# A small shared swatch book. No textures, lights or text are needed by the FBX.
PALETTE = {
    'Ink':   ('#213940', .22, .04), 'Ocean': ('#315A73', .24, .03),
    'Blue':  ('#668CA3', .26, .00), 'Steel': ('#9AB8BD', .45, .26),
    'Mint':  ('#9FC5B8', .18, .00), 'Wash':  ('#D2E0C8', .23, .00),
    'Pine':  ('#24605A', .26, .01), 'Teal':  ('#548C80', .21, .00),
    'Leaf':  ('#83A94E', .21, .00), 'Clay':  ('#AF5746', .26, .00),
    'Honey': ('#E4B448', .31, .06), 'Ash':   ('#D5AD7D', .25, .00),
    'Kraft': ('#A27450', .21, .00), 'Oat':   ('#EFD0A0', .24, .00),
    'Milk':  ('#F5EDD1', .32, .03), 'Mist':  ('#A5C4D0', .22, .00),
}
prefix = 'Bay07'
front = (0, -1, 0)
def rot(degrees, axis='Z'):
    return Matrix.Rotation(radians(degrees), 3, axis)

def linear(h):
    x = [int(h[i:i+2],16)/255 for i in [1,3,5]]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in x)+(1,)

def materials():
    for name,(h,smooth,metal) in PALETTE.items():
        m = bpy.data.materials.new(prefix+name)
        m.use_nodes = True
        m.diffuse_color, m.metallic, m.roughness = linear(h), metal, 1-smooth
        bs = m.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value = linear(h)
        bs.inputs['Metallic'].default_value = metal
        bs.inputs['Roughness'].default_value = 1-smooth

class Part:
    """An assembly of watertight shells, batched into one mesh per reaction pivot."""
    def __init__(self, slot, pivot=(0,0,0)):
        self.slot, self.p = slot, V(pivot)
        self.vertices, self.faces, self.paint = [], [], []

    def shape(self, origin, verts, faces, color, R=None):
        idx = len(self.vertices)
        off = V(origin)-self.p
        if R is None:
            self.vertices.extend(off+V(v) for v in verts)
        else:
            self.vertices.extend(off+R@V(v) for v in verts)
        self.faces.extend(tuple(j+idx for j in face) for face in faces)
        self.paint.extend([color]*len(faces))

    def box(self, at, size, color, bevel=.022, steps=2, R=None):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm,size=1)
        for v in bm.verts:
            for i,edge in enumerate(size):
                v.co[i] *= edge
        if bevel:
            bmesh.ops.bevel(bm,geom=list(bm.edges),offset=min(bevel,.48*min(size)),
                            segments=steps,profile=.5,affect='EDGES')
        bm.verts.index_update()
        self.shape(at,[v.co.copy() for v in bm.verts],
                   [[v.index for v in f.verts] for f in bm.faces],color,R)
        bm.free()

    def cylinder(self, at, radius, length, color, axis=(0,0,1), n=18, r2=None, b=0):
        r2 = radius if r2 is None else r2
        h = length*.5
        rings = [(radius,-h),(r2,h)]
        if b:
            b=min(.45*radius,.45*r2,.94*h,b)
            rings = [(radius-b,-h),(radius,-h+b),(r2,h-b),(r2-b,h)]
        verts = [(r*cos(2*pi*j/n),r*sin(2*pi*j/n),z) for r,z in rings for j in range(n)]
        faces = [(a+j,a+(j+1)%n,a+(j+1)%n+n,a+j+n)
                 for a in range(0,len(verts)-n,n) for j in range(n)]
        faces += [tuple(range(n-1,-1,-1)),tuple(range(len(verts)-n,len(verts)))]
        self.shape(at,verts,faces,color,V((0,0,1)).rotation_difference(V(axis).normalized()).to_matrix())

    def rod(self, a, b, r, color, n=10):
        a,b = V(a),V(b)
        self.cylinder((a+b)*.5,r,(b-a).length,color,b-a,n)

    def mesh(self, collection):
        mesh = bpy.data.meshes.new(collection.name+'__'+self.slot)
        mesh.from_pydata(self.vertices,[],self.faces)
        slots = list(dict.fromkeys(self.paint))
        for name in slots:
            mesh.materials.append(bpy.data.materials[prefix+name])
        for f,c in zip(mesh.polygons,self.paint):
            f.material_index=slots.index(c)
        mesh.update()
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        for f in bm.faces:
            f.smooth=True
        for edge in bm.edges:
            edge.smooth=edge.is_manifold and edge.calc_face_angle(2)<.75
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        o=bpy.data.objects.new(collection.name+'__'+self.slot,mesh)
        collection.objects.link(o)
        o.location=self.p
        mod=o.modifiers.new('Enamel highlights','WEIGHTED_NORMAL')
        mod.keep_sharp=True
        mod.weight=45
        bpy.context.view_layer.objects.active=o
        bpy.ops.object.modifier_apply(modifier=mod.name)
        return o

class Frame:
    """A local station on a Part; same mesh, different yaw and floor contact."""
    def __init__(self, part, p, yaw=0):
        self.a, self.p, self.R=part,V(p),rot(yaw)
    def __call__(self,x,y,z):
        return self.p+self.R@V((x,y,z))
    def box(self, p, size, color, b=.022, n=2, R=None):
        self.a.box(self(*p),size,color,b,n,self.R if R is None else self.R@R)
    def cyl(self,p,r,h,color,axis=(0,0,1),n=18,r2=None,b=0):
        self.a.cylinder(self(*p),r,h,color,self.R@V(axis),n,r2,b)
    def rod(self,p,q,r,color,n=10):
        self.a.rod(self(*p),self(*q),r,color,n)

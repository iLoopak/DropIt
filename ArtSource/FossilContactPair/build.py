"""Original fossils in the stock native-metre foreground pocket."""
from pathlib import Path
import math,random,sys,json
import bpy
from mathutils import Vector
SRC=Path(__file__).resolve().parent
OUT=SRC.parents[1]/'Game/Assets/DropIt/Art/FossilContactPair'
sys.path.insert(0,str(SRC.parent/'ArchiveReturnRack'))
from meshkit import Part,linear,rot,group_export

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
palette=[('FSPBasalt','#464347',.05,.23),('FSPSlate','#70616C',.06,.31),
         ('FSPMatrix','#A27A61',.11,.34),('FSPFault','#BE9477',.08,.29),
         ('FSPIvory','#F4D6A4',.16,.45),('FSPPearl','#F9E8C4',.18,.53),
         ('FSPOchre','#C6A076',.07,.33),('FSPChalk','#E1BDA0',.09,.34),
         ('FSPCopper','#BD7D56',.36,.41),('FSPInk','#3E3540',.08,.29),
         ('FSPHoney','#E7BF86',.28,.48),('FSPLamina','#937959',.08,.38)]
mats={}
for name,hex,metal,smooth in palette:
    m=bpy.data.materials.new(name);m.diffuse_color=linear(hex);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=1-smooth;mats[name]=m

def assemble(prefix,*pieces):
    whole=Part(prefix+'_Intact')
    models=[]
    for p in pieces:
        ob=p.final(mats);models.append(ob)
        bpy.context.view_layer.objects.active=ob
        mod=ob.modifiers.new('Freeze assembly triangulation','TRIANGULATE');mod.keep_custom_normals=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
        whole.add(ob.location,[v.co.copy() for v in ob.data.vertices],[tuple(f.vertices) for f in ob.data.polygons],
                  [ob.data.materials[f.material_index].name for f in ob.data.polygons])
    return [whole.final(mats),*models]

# A mineralised nest with a visibly hollow cracked egg. Its fine nonlinear
# fault completely partitions the actual shell, not a projected decal.
nest=Part('FSP_Egg_Nest',(0,0,.29))
cap=Part('FSP_Egg_Cap',(0,0,.94))
rng=random.Random(714)
n=28
angles=[math.tau*i/n for i in range(n)]
edges=[1+.035*math.cos(3*a)+.019*math.sin(5.5*a) for a in angles]
lip=[.706+.069*math.cos(a+.50)+.024*math.cos(4*a-1) for a in angles]
def loft(dst,rows,colors,ends):
    v=[];f=[];m=[]
    for z,rx,ry,cx,cy in rows:
        for i,a in enumerate(angles):
            v.append((cx+rx*waves(i,a)*math.cos(a),cy+ry*waves(i,a)*math.sin(a),z[i] if isinstance(z,list) else z))
    for k,color in enumerate(colors):
        for i in range(n):
            j=(i+1)%n;f.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
            m.append(color[(i//3+k//2)%len(color)] if isinstance(color,tuple) else color)
    f.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))])
    m.extend(ends);dst.add((0,0,0),v,f,m)
def waves(i,a):return edges[i]
loft(nest,[(.003,.446,.223,0,0),(.043,.573,.277,-.016,0),(.108,.588,.290,0,0),
 (.151,.520,.274,-.018,.009),(.194,.503,.261,-.008,.015)],
 [('FSPSlate','FSPBasalt'),'FSPMatrix',('FSPBasalt','FSPSlate'),'FSPMatrix'],['FSPBasalt','FSPFault'])
for i in range(13):
    a=angles[(i*7)%n];r=rng.uniform(.36,.52)
    y=.42*r*math.sin(a)
    nest.ball((r*math.cos(a),y,.156+rng.uniform(0,.067)),
      (rng.uniform(.047,.105),.047,rng.uniform(.044,.075)),['FSPInk','FSPLamina','FSPFault'][i%3],10,5,rot('Z',i*19))
loft(nest,[
    (.157,.22,.141,-.032,0),(.238,.292,.203,-.025,0),(.360,.363,.245,-.018,-.003),
    (.497,.391,.257,-.008,0),(.581,.395,.258,-.005,0),
    (lip,.378,.251,0,0),([h+.001 for h in lip],.330,.208,0,0),
    ([h-.048 for h in lip],.312,.187,0,0),(.486,.282,.171,-.009,0),
    (.401,.218,.122,-.015,0),(.364,.090,.043,-.021,0),
],['FSPOchre',('FSPChalk','FSPIvory'),'FSPIvory',('FSPPearl','FSPIvory'),'FSPIvory',
   'FSPPearl','FSPFault','FSPOchre','FSPHoney','FSPCopper'],['FSPOchre','FSPCopper'])
upper=[h+.006 for h in lip]
loft(cap,[
    (.812,.074,.054,.084,0),(.882,.163,.093,.072,0),(.837,.253,.157,.040,0),
    ([h+.037 for h in lip],.310,.193,0,0),(upper,.330,.208,0,0),(upper,.378,.251,0,0),
    (.839,.347,.223,.023,0),(.923,.303,.196,.044,0),(1.023,.246,.163,.072,0),
    (1.100,.179,.124,.091,0),(1.167,.106,.074,.113,0),(1.188,.044,.036,.122,0),
],['FSPCopper','FSPOchre','FSPFault','FSPFault','FSPPearl','FSPIvory',
   ('FSPPearl','FSPIvory'),'FSPIvory',('FSPPearl','FSPChalk'),'FSPPearl','FSPPearl'],['FSPCopper','FSPPearl'])
for i,a in enumerate(angles):
    if i%2==0:
        q=.346*(1+.025*math.cos(3*a));y=.233*math.sin(a)
        nest.ball((q*math.cos(a),y*1.07,.419+.072*math.sin(i*1.96)),(.035,.024,.016),
            ('FSPOchre','FSPChalk','FSPIvory')[i%3],9,4)

# A golden spiral embedded in an irregular split lithographic slab.
# The separate shells retain their own ribs and the real chipped edge.
sl=Part('FSP_Ammonite_Left',(-.269,0,.51))
sr=Part('FSP_Ammonite_Right',(.269,0,.55))
fault=[(-.043,.005),(-.108,.156),(-.061,.355),(-.139,.497),
       (.022,.652),(.069,.802),(.147,.968),(.204,1.121)]
outline=[(-.292,.028),(-.516,.109),(-.583,.279),(-.601,.533),(-.545,.758),
         (-.396,.984),(-.217,1.102),(-.031,1.163),(.204,1.121),(.381,1.031),
         (.528,.903),(.605,.719),(.594,.526),(.516,.285),(.468,.164),(.303,.039)]
left_outline=fault+list(reversed(outline[:8]))
right_outline=[outline[8],*outline[9:],*fault[:-1]]
for side,p,profile in [(-1,sl,left_outline),(1,sr,right_outline)]:
    # Negative local depth faces the viewer after the X rotation.
    r=rot('X',90)
    p.poly(profile,-.243,.041,'FSPBasalt',R=r,side='FSPSlate')
    inset=[(x*.976+side*.007,.017+z*.968) for x,z in profile]
    p.poly(inset,.040,.092,'FSPSlate',R=r,side='FSPMatrix')
    p.poly([(x*.955+side*.009,.020+z*.949) for x,z in profile],.092,.133,'FSPMatrix',
        R=r,side='FSPFault')
    # Distinct mineral chips kept on the proper shale plate.
    for i in range(8):
        x=side*rng.uniform(.198,.482);z=rng.uniform(.20,.83)
        p.ball((x,-.128,z),(.047,.024,.024),'FSPInk',9,4,rot('Y',17*i))
def line(z):
    for (x0,z0),(x1,z1) in zip(fault,fault[1:]):
        if z0<=z<=z1:return x0+(x1-x0)*(z-z0)/(z1-z0)
    return fault[0 if z<fault[0][1] else -1][0]
def spiral(i):
    t=i/95*math.tau*2.15+.66
    r=.053*math.exp((t-.66)*.158)
    return (.012+r*math.cos(t),-.170,.593+r*.96*math.sin(t),.037+.083*(i/95)**1.5)
path=[spiral(i) for i in range(96)]
snips=[]
for x,y,z,r in path:
    side=x<line(z)
    if not snips or snips[-1][0]!=side:snips.append((side,[]))
    snips[-1][1].append((x,y,z,r))
for left,seg in snips:
    if len(seg)<2:continue
    p=sl if left else sr
    p.tube([(x,y,z) for x,y,z,r in seg],[(r*.88,r*.54) for x,y,z,r in seg],'FSPHoney',13,orient=(0,1,0))
for i,(x,y,z,r) in enumerate(path[::2]):
    p=sl if x<line(z) else sr
    a=math.atan2(z-.593,x-.012)
    p.ball((x-.013*math.cos(a),y-.021,z-.013*math.sin(a)),(r*.89,r*.27,.013+i*.00024),
        'FSPIvory' if i%4==0 else 'FSPLamina',10,5,rot('Y',-math.degrees(a)))
for side,p in [(-1,sl),(1,sr)]:
    p.box((side*.263,.013,.047),(.310,.370,.087),'FSPBasalt',.024,2,rot('Z',side*13))
models=assemble('FSP_Egg',nest,cap)+assemble('FSP_Ammonite',sl,sr)
group_export('FossilContactPair',models,OUT,SRC)
for ob in models:
    ob.hide_set(not ob.name.endswith('_Intact'));ob.hide_render=not ob.name.endswith('_Intact')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'FossilContactPair.blend'),compress=True)
(OUT/'palette.json').write_text(json.dumps({'materials':[dict(name=n,hex=h,metallic=m,smoothness=s) for n,h,m,s in palette]},indent=2)+'\n')

"""Original cave contact props; build with Blender's Python in native metre coordinates."""
from pathlib import Path
import math,random,sys,json
import bpy
from mathutils import Vector
SRC=Path(__file__).resolve().parent
OUT=SRC.parents[1]/'Game/Assets/DropIt/Art/CaveContactPair'
sys.path.insert(0,str(SRC.parent/'ArchiveReturnRack'))
from meshkit import Part,linear,rot,group_export

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
palette=[('CVPFloor','#4F484D',.06,.23),('CVPPith','#90703D',.10,.35),
         ('CVPCalcite','#F8C57C',.21,.57),('CVPQuartz','#FDE7AD',.18,.54),
         ('CVPIron','#573F45',.13,.30),('CVPOxide','#C15645',.22,.39),
         ('CVPBrass','#CDA15E',.55,.47),('CVPPaint','#D67D4C',.24,.44),
         ('CVPInset','#273743',.09,.34),('CVPLens','#78C4B8',.34,.73),
         ('CVPAlidade','#595565',.29,.40),('CVPPrint','#EDE5C4',.01,.22)]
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

# Amber flowstone in a dark matrix. Two imperfect layered halves deliberately
# share a sloping fault, with a bright exposed cleavage surface. No geode
# repaint: the low thick base and tapering pseudostalagmite are new silhouettes.
base=Part('CVP_Flowstone_Base',(0,0,.26))
crown=Part('CVP_Flowstone_Crown',(0,0,.79))
rng=random.Random(926)
turn=math.tau/13
ridge=[rng.uniform(.86,1.08) for i in range(13)]
fault=[.57+.087*math.cos(i*turn+1.1)+.027*math.sin(3*i*turn) for i in range(13)]
def apron(o,rows,colors,cap0,cap1):
    vs=[];fs=[];ms=[]
    for z,rx,ry,cx,cy,phase in rows:
        for i,k in enumerate(ridge):
            a=i*turn+phase
            y=z[i] if isinstance(z,list) else z
            vs.append((cx+k*rx*math.cos(a),cy+k*ry*math.sin(a),y))
    n=len(ridge)
    for k,color in enumerate(colors):
        for i in range(n):
            j=(i+1)%n;fs.append((n*k+i,n*k+j,n*(k+1)+j,n*(k+1)+i))
            ms.append(color[1 if (i+k)%5==0 else 0] if isinstance(color,tuple) else color)
    fs.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))])
    ms.extend([cap0,cap1]);o.add((0,0,0),vs,fs,ms)
apron(base,[
    (.004,.48,.259,0,0,.03),(.085,.59,.312,0,0,.03),(.162,.507,.266,.019,.01,.03),
    (.287,.479,.278,-.014,-.015,.03),(.323,.462,.266,-.006,-.012,.03),
    (.383,.437,.242,.008,-.013,.03),(.442,.417,.235,.011,-.008,.03),
    (fault,.343,.215,.015,.008,.03),
],['CVPFloor',('CVPFloor','CVPIron'),'CVPPith','CVPQuartz',
   ('CVPCalcite','CVPPith'),'CVPQuartz',('CVPPith','CVPCalcite')],'CVPFloor','CVPQuartz')
apron(crown,[
    ([y+.007 for y in fault],.339,.212,.015,.008,.03),
    (.707,.316,.191,.031,.003,.035),(.745,.294,.172,.037,-.011,.036),
    (.832,.264,.157,.052,-.015,.052),(.900,.236,.153,.069,-.01,.055),
    (.948,.215,.142,.077,-.017,.086),(1.016,.158,.113,.08,-.028,.105),
    (1.087,.098,.064,.101,-.025,.092),(1.143,.029,.028,.115,-.018,.081),
],['CVPCalcite','CVPQuartz',('CVPCalcite','CVPPith'),'CVPQuartz',
   ('CVPCalcite','CVPPith'),'CVPCalcite','CVPQuartz','CVPCalcite'],'CVPQuartz','CVPQuartz')
for z,s in [(.178,-1),(.272,-1),(.395,1),(.46,-1)]:
    base.ball((s*(.42+.026*math.cos(z*21)),-.101,z),(.105,.076,.073),'CVPPith',9,4)

# Old shaft surveyor: lacquered tripod plus optical head with a separate
# brass gimbal, ring dial, sights and glass. Head comes off; feet fold apart.
legs=Part('CVP_Transit_Tripod',(0,0,.43))
head=Part('CVP_Transit_Head',(0,0,1.04))
for side in [-1,1]:
    shoe=(side*.492,-.154,.041); foot=(side*.436,-.134,.132); knee=(side*.279,-.094,.455)
    pivot=(side*.087,-.024,.851)
    legs.box(shoe,(.158,.183,.076),'CVPIron',.019,2,rot('Z',-side*15))
    legs.rod(foot,knee,.075,'CVPBrass',10,edge=.009)
    legs.rod(knee,pivot,.059,'CVPPaint',10,edge=.012)
    legs.cyl(knee,.091,.077,'CVPAlidade',(0,1,0),14,.010)
    legs.rod((side*.057,-.031,.430),knee,.027,'CVPIron',10,edge=.005)
    legs.rod((side*.319,-.112,.377),(side*.172,-.058,.696),.028,'CVPOxide',10,edge=.007)
    for h in [.204,.268,.330]:
        x=side*(.436-.157*(h-.132)/(.455-.132))
        legs.box((x,-.192,h),(.039,.010,.017),'CVPInset',.002,1,rot('Y',-side*20))
legs.rod((.003,.252,.077),(0,.037,.812),.066,'CVPPaint',10,edge=.013)
legs.box((.008,.250,.039),(.134,.157,.073),'CVPIron',.018,2)
legs.cyl((0,0,.827),.184,.084,'CVPAlidade',(0,0,1),18,.010)
legs.cyl((0,0,.881),.157,.041,'CVPBrass',(0,0,1),18,.006)
head.cyl((0,0,.923),.119,.043,'CVPInset',(0,0,1),18,.006)
head.cyl((0,0,.964),.170,.043,'CVPBrass',(0,0,1),20,.008)
for i in range(15):
    a=1.6+i*.21
    head.box((.158*math.cos(a),.158*math.sin(a),.979),(.021,.009,.009),'CVPInset',.001,1,rot('Z',math.degrees(a)))
for side in [-1,1]:
    head.box((.148*side,0,1.058),(.093,.155,.171),'CVPOxide',.026,2,rot('Y',side*7))
    head.cyl((.202*side,0,1.058),.064,.042,'CVPBrass',(1,0,0),16,.008)
head.box((0,.003,1.104),(.291,.158,.156),'CVPPaint',.035,2,rot('Z',-10))
head.cyl((-.059,-.075,1.104),.082,.166,'CVPBrass',(.50,1,0),20,.014)
head.cyl((-.108,-.164,1.104),.079,.062,'CVPInset',(.49,1,0),20,.008)
head.cyl((-.123,-.195,1.104),.062,.019,'CVPLens',(.49,1,0),20,.004)
head.cyl((-.132,-.203,1.111),.023,.008,'CVPPrint',(.49,1,0),12,.001)
head.cyl((.166,.164,1.114),.069,.093,'CVPAlidade',(.5,1,0),18,.009)
head.box((.012,-.021,1.203),(.143,.055,.039),'CVPBrass',.010,2,rot('Z',9))
head.box((.012,-.025,1.224),(.108,.029,.012),'CVPLens',.004,1,rot('Z',9))
head.box((.024,-.023,1.231),(.012,.030,.007),'CVPPrint',.002,1,rot('Z',9))
head.box((-.165,-.095,1.062),(.050,.021,.044),'CVPPrint',.005,1)
models=assemble('CVP_Flowstone',base,crown)+assemble('CVP_Transit',legs,head)
group_export('CaveContactPair',models,OUT,SRC)
for ob in models:
    ob.hide_set(not ob.name.endswith('_Intact'));ob.hide_render=not ob.name.endswith('_Intact')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'CaveContactPair.blend'),compress=True)
(OUT/'palette.json').write_text(json.dumps({'materials':[dict(name=n,hex=h,metallic=m,smoothness=s) for n,h,m,s in palette]},indent=2)+'\n')

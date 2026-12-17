"""Author the clerical foreground pair in metres. Execute with Blender background Python."""
from pathlib import Path
import math,sys,json
import bpy
from mathutils import Vector as V
ROOT=Path(__file__).resolve().parents[2]
SRC=Path(__file__).resolve().parent
OUT=ROOT/'Game/Assets/DropIt/Art/ClericalContactPair'
sys.path.insert(0,str(SRC.parent/'ArchiveReturnRack'))
from meshkit import Part as Detailed,linear,rot,group_export

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
palette=[('CCPTeal','#438D84',.12,.36),('CCPEnamel','#85C2AE',.09,.36),
         ('CCPInk','#28353B',.02,.27),('CCPAlloy','#9DAEB3',.48,.42),
         ('CCPPaper','#FCF0CF',.01,.22),('CCPKraft','#C28146',.02,.25),
         ('CCPTape','#CC5336',.08,.32),('CCPGold','#F4BF62',.13,.37),
         ('CCPLamp','#DDE3A1',.02,.35)]
mats={}
for name,hex,metal,smooth in palette:
    m=bpy.data.materials.new(name);m.diffuse_color=linear(hex);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=1-smooth;mats[name]=m

class Part(Detailed):
    # Sidewall silhouette stays smooth; underside and micro tooling budget
    # follows projected size in the miniature view, not hero-screen closeness.
    def box(self,p,size,col,b=.02,n=2,R=None):
        return super().box(p,size,col,b,min(n,1 if min(size)<.119 else 2),R)
    def cyl(self,p,r,h,col,d=(0,0,1),n=24,b=0.,rt=None):
        rt=r if rt is None else rt
        n=min(n,8 if r<.061 else 12 if r<.164 else 22)
        b=min(b,h*.31,r*.37,rt*.37)
        prof=[(r,-h/2),(rt,h/2)] if b<.006 else [(r-b,-h/2),(r,-h/2+b),(rt,h/2-b),(rt-b,h/2)]
        self.revolve(p,prof,col,n,d)

def axle(o,p,q,r,mat):
    o.rod(p,q,r,mat,n=12,edge=.008)

def compose(prefix,first,second):
    # Triangulate once on the split source. Exporting translated, subtly
    # non-planar quads independently could choose different diagonals.
    whole=Part(prefix+'_Intact')
    pieces=[]
    for shard in (first,second):
        ob=shard.final(mats);pieces.append(ob)
        bpy.context.view_layer.objects.active=ob
        mod=ob.modifiers.new('Lock the assembled triangulation','TRIANGULATE')
        mod.keep_custom_normals=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
        whole.add(ob.location,[v.co.copy() for v in ob.data.vertices],
            [tuple(f.vertices) for f in ob.data.polygons],
            [ob.data.materials[f.material_index].name for f in ob.data.polygons])
    return [whole.final(mats),*pieces]

# Paper shredder on casters: turquoise drum, vented sides, amber controls and
# curled sheets at the top. A seam between the power head and its waste bin.
bin=Part('CCP_Shredder_Bin',(0,0,.395))
head=Part('CCP_Shredder_Head',(0,0,.89))
for x in [-.341,.341]:
    for y in [-.221,.221]:
        bin.cyl((x,y,.076),.073,.081,'CCPInk',(0,1,0),12,.008)
        bin.cyl((x,y+(-.042 if y<0 else .042),.075),.034,.016,'CCPAlloy',(0,1,0),10,.003)
        bin.box((x,y,.146),(.108,.105,.087),'CCPTeal',.014,2)
bin.box((0,0,.425),(.929,.568,.600),'CCPTeal',.060,2)
bin.box((0,-.282,.412),(.852,.035,.480),'CCPEnamel',.017,2)
bin.box((0,-.304,.293),(.670,.020,.071),'CCPInk',.010,2)
bin.box((0,-.313,.291),(.372,.016,.026),'CCPAlloy',.006,2)
bin.box((0,-.305,.499),(.456,.023,.172),'CCPTeal',.010,2)
bin.box((0,-.32,.499),(.291,.016,.102),'CCPInk',.006,2)
for i in range(-2,3):
    bin.box((i*.048,-.332,.512+(i%2)*.013),(.033,.016,.060+i*.004),'CCPPaper',.004,1,rot('Y',7*i))
for x in [-.37,.37]:
    bin.box((x,-.313,.657),(.063,.014,.025),'CCPAlloy',.004,1)
for x in [-.463,.463]:
    for i in range(5):bin.box((x,.137-i*.051,.572),(.016,.029,.103),'CCPInk',.003,1)
head.box((0,0,.814),(.967,.605,.182),'CCPInk',.043,2)
head.box((0,-.014,.883),(.882,.551,.096),'CCPEnamel',.032,2)
head.box((-.039,.038,.932),(.646,.121,.023),'CCPInk',.010,2)
head.box((-.042,-.030,.943),(.672,.018,.024),'CCPGold',.005,1)
head.box((.321,-.170,.938),(.134,.107,.017),'CCPAlloy',.006,1)
for i,m in enumerate(['CCPTape','CCPLamp']):
    head.cyl((.293+i*.054,-.171,.952),.018,.027,m,(0,0,1),12,.004)
# Each page is a closed thin angled solid anchored in the feed throat.
head.poly([(-.33,.047),(.21,.047),(.204,.090),(-.324,.093)],.936,.970,'CCPPaper')
head.box((-.054,.069,1.065),(.530,.017,.278),'CCPPaper',.004,1,rot('X',-13))
head.box((-.046,.10,1.058),(.477,.014,.266),'CCPPaper',.003,1,rot('X',-20))
for w,y,z in [(0.23,.052,1.143),(.31,.038,1.103),(.20,.031,1.080),(.28,.023,1.041)]:
    head.box((-.079,y,z),(w,.009,.012),'CCPAlloy',.001,1,rot('X',-13))
head.box((.132,.05,1.156),(.077,.006,.053),'CCPTape',.002,1,rot('X',-13))

# Analog parcel scale on a low pedestal. Oxide-orange collar, cream dial and
# tape/label/hanging tag on a real separate cardboard box.
stand=Part('CCP_Scale_Stand',(0,0,.375))
parcel=Part('CCP_Scale_Parcel',(0,0,.91))
for x in [-.38,.38]:
    for y in [-.21,.21]:
        stand.box((x,y,.014),(.14,.115,.028),'CCPInk',.010,2)
        stand.box((x,y,.249),(.096,.090,.473),'CCPTeal',.018,2,rot('Y',-6 if x>0 else 6))
stand.box((0,0,.175),(.829,.416,.047),'CCPInk',.017,2)
stand.box((0,0,.528),(.909,.549,.186),'CCPTape',.038,2)
stand.box((0,0,.631),(1.024,.583,.069),'CCPGold',.017,2)
stand.box((0,-.278,.536),(.709,.035,.135),'CCPInk',.014,2)
wheel=(0,-.306,.49)
stand.cyl(wheel,.159,.064,'CCPAlloy',(0,1,0),24,.013)
stand.cyl((0,-.343,.49),.138,.018,'CCPPaper',(0,1,0),24,.003)
for i in range(11):
    a=math.radians(26+i*13)
    x=.106*math.cos(a);z=.49+.106*math.sin(a)
    stand.box((x,-.355,z),(.028,.008,.009 if i%5 else .014),'CCPInk',.002,1,rot('Y',-math.degrees(a)))
stand.rod((0,-.359,.49),(-.059,-.360,.555),.006,'CCPTape',8,edge=.002)
stand.cyl((0,-.363,.49),.021,.014,'CCPInk',(0,1,0),10,.004)
for x in [-.345,.345]:
    stand.box((x,-.302,.492),(.029,.012,.042),'CCPPaper',.005,1)
# Main carton, taut straps and a print-ready address plaque in closed relief.
parcel.box((-.02,.02,.892),(.760,.514,.454),'CCPKraft',.023,2)
parcel.box((-.02,-.242,.992),(.716,.012,.025),'CCPTape',.003,1)
parcel.box((-.02,.018,1.121),(.741,.031,.009),'CCPTape',.002,1)
parcel.box((-.061,.017,1.124),(.094,.516,.012),'CCPTape',.003,1)
for y in [-.243,.281]:
    parcel.box((-.065,y,.89),(.094,.012,.455),'CCPTape',.004,1)
parcel.box((.155,-.253,.899),(.337,.023,.184),'CCPPaper',.007,2)
for i in range(5):
    parcel.box((.129,-.267,.954-i*.023),(.168+i*.019,.009,.006),'CCPInk',.002,1)
parcel.box((.264,-.269,.961),(.054,.008,.037),'CCPGold',.003,1)
parcel.box((-.245,-.25,.78),(.193,.015,.086),'CCPInk',.003,1)
for i in range(6):
    parcel.box((-.312+i*.027,-.26,.782),(.010+(i%2)*.006,.007,.063),'CCPGold',.001,1)
for x in [-.374,.338]:
    parcel.box((x,.016,.892),(.018,.488,.411),'CCPTape',.003,1)

parts=compose('CCP_Shredder',bin,head)+compose('CCP_Scale',stand,parcel)
OUT.mkdir(parents=True,exist_ok=True)
group_export('ClericalContactPair',parts,OUT,SRC)
for ob in parts:
    ob.hide_set(not ob.name.endswith('_Intact'));ob.hide_render=not ob.name.endswith('_Intact')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'ClericalContactPair.blend'),compress=True)
data={'materials':[dict(name=n,hex=h,metallic=m,smoothness=s) for n,h,m,s in palette]}
(OUT/'palette.json').write_text(json.dumps(data,indent=2)+'\n')

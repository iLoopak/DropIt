"""Author the garage foreground pair in metres. Execute with Blender background Python."""
from pathlib import Path
import math,sys,json
import bpy
from mathutils import Vector as V
ROOT=Path(__file__).resolve().parents[2]
SRC=Path(__file__).resolve().parent
OUT=ROOT/'Game/Assets/DropIt/Art/GarageContactPair'
sys.path.insert(0,str(SRC.parent/'ArchiveReturnRack'))
from meshkit import Part as Detailed,linear,rot,group_export

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
palette=[('GCPEnamel','#CB4E32',.16,.41),('GCPBurnt','#832E29',.09,.29),
         ('GCPTeal','#4C9387',.18,.37),('GCPCarbon','#242F38',.04,.22),
         ('GCPRubber','#343D44',.01,.22),('GCPTread','#46515C',.02,.29),
         ('GCPSteel','#AFBFC0',.62,.49),('GCPBrass','#E9AE57',.36,.40),
         ('GCPLabel','#FCDF9E',.05,.26)]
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

jack=Part('GCP_Jack_Deck',(0,0,.225))
lever=Part('GCP_Jack_Lever',(.045,0,.65))
# A raised cast garage jack: red U-rails, pins, hydraulic core, yellow lift saddle.
for y in [-.27,.27]:
    jack.box((0,y,.145),(.96,.11,.14),'GCPEnamel',.036,3)
    jack.box((-.037,y,.227),(.74,.092,.032),'GCPBurnt',.009,2)
    jack.box((.332,y,.315),(.22,.122,.19),'GCPEnamel',.029,3)
    for x,z,r in [(-.368,.109,.106),(.377,.128,.126)]:
        s=1 if y>0 else -1
        jack.cyl((x,y+s*.064,z),r,.081,'GCPRubber',(0,1,0),24,.014)
        jack.cyl((x,y+s*.113,z),r*.60,.034,'GCPSteel',(0,1,0),20,.007)
        jack.cyl((x,y+s*.135,z),r*.221,.014,'GCPBrass',(0,1,0),12,.003)
    jack.box((.06,y+(-.06 if y<0 else .06),.173),(.278,.015,.087),'GCPLabel',.006,2)
    for j in range(5):jack.box((-.043+j*.037,y+(-.071 if y<0 else .071),.166),(.015,.006,.04+(j%3)*.008),'GCPBurnt',.002,1)
jack.box((.083,0,.193),(.74,.47,.108),'GCPBurnt',.039,3)
jack.box((-.321,0,.226),(.181,.427,.094),'GCPEnamel',.024,3)
for y in [-.139,.139]:
    axle(jack,(-.253,y,.265),(.176,y,.674),.051,'GCPBurnt')
    axle(jack,(.213,y,.289),(-.116,y,.665),.044,'GCPEnamel')
axle(jack,(.192,0,.275),(-.017,0,.481),.087,'GCPCarbon')
axle(jack,(.089,0,.386),(-.066,0,.604),.046,'GCPSteel')
jack.cyl((.028,0,.69),.216,.058,'GCPBrass',(0,0,1),30,.012)
for i in range(-2,3):jack.box((i*.065,0,.727),(.028,.274-abs(i)*.036,.016),'GCPCarbon',.006,2)
for y in [-.17,.17]:jack.cyl((-.166,y,.383),.07,.049,'GCPSteel',(0,1,0),20,.007)
# Offset, chunky safety handle on a separate pivot breaks away from the deck.
lever.cyl((.275,0,.348),.083,.315,'GCPSteel',(0,1,0),24,.011)
for y in [-.109,.109]:
    lever.tube([(.264,y,.358),(.305,y,.496),(.256,y,.69),(.18,y,.94),(.108,y,1.151)],
               [.052,.043,.033,.031,.034],'GCPEnamel',12)
lever.rod((.109,-.15,1.16),(.109,.15,1.16),.051,'GCPRubber',18,edge=.012)
lever.rod((.11,-.084,1.162),(.11,.084,1.162),.055,'GCPRubber',16,edge=.009)
for y in [-.128,.128]:
    lever.cyl((.109,y,1.16),.054,.031,'GCPBrass',(0,1,0),16,.005)

bed=Part('GCP_Wheel_Bed',(0,0,.227))
wheel=Part('GCP_Wheel_Tyre',(0,0,.733))
# A blue steel wheel trolley; one deep-profile tyre with contrasting rim,
# raised rust collar and embossed pale dotted inspection glyphs.
bed.box((0,0,.143),(.88,.73,.11),'GCPTeal',.036,3)
bed.box((0,0,.204),(.61,.55,.033),'GCPRubber',.014,2)
for x in [-.351,.351]:
    for y in [-.274,.274]:
        bed.cyl((x,y,.11),.108,.066,'GCPRubber',(0,1,0),22,.010)
        bed.cyl((x,y+(-.042 if y<0 else .042),.111),.051,.023,'GCPSteel',(0,1,0),16,.006)
        bed.box((x,y,.207),(.115,.13,.142),'GCPBrass',.027,3)
for y in [-.29,.29]:
    bed.box((0,y,.272),(.81,.057,.092),'GCPTeal',.026,3)
    for x in [-.27,.0,.27]:bed.cyl((x,y,.325),.023,.020,'GCPSteel',(0,0,1),13,.004)
bed.box((0,-.331,.278),(.262,.013,.072),'GCPLabel',.006,2)
for q in range(4):bed.box((-.078+.047*q,-.340,.277),(.019,.007,.029+.008*(q%3)),'GCPTeal',.002,1)
bed.tube([(-.285,.202,.193),(-.45,.205,.228),(-.50,.205,.287),(-.511,.204,.433)],.025,'GCPTeal')
bed.tube([(.285,.202,.193),(.45,.205,.228),(.50,.205,.287),(.511,.204,.433)],.025,'GCPTeal')
center=(0,0,.733)
p=[(.322,-.125),(.384,-.179),(.438,-.185),(.494,-.144),(.517,-.090),
   (.524,-.045),(.525,.045),(.517,.090),(.494,.144),(.438,.185),(.384,.179),(.322,.125)]
wheel.revolve(center,p,['GCPRubber']*4+['GCPTread']*4+['GCPRubber']*4,48,(0,1,0),True)
# Alternating shallow tread inserts are closed enamel solids rather than a texture.
for i in range(22):
    a=math.tau*i/22
    for s in [-1,1]:
        a0=a+s*.052
        wheel.box((.52*math.cos(a0),s*.092,.733+.52*math.sin(a0)),(.043,.058,.020),
                  'GCPRubber',0,1,rot('Y',90-math.degrees(a0)))
wheel.revolve(center,[(.221,-.093),(.329,-.148),(.341,-.126),(.338,.126),(.329,.148),(.221,.093)],
              ['GCPCarbon','GCPSteel','GCPCarbon','GCPSteel','GCPCarbon','GCPSteel'],32,(0,1,0),True)
for s in [-1,1]:
    wheel.cyl((0,s*.14,.733),.079,.054,'GCPSteel',(0,1,0),24,.01)
    wheel.cyl((0,s*.17,.733),.043,.013,'GCPBurnt',(0,1,0),16,.005)
    for j in range(6):
        a=j*math.tau/6
        home=(.10*math.cos(a),s*.148,.733+.10*math.sin(a))
        tip=(.294*math.cos(a+.215),s*.137,.733+.294*math.sin(a+.215))
        axle(wheel,home,tip,.037,'GCPSteel')
        wheel.cyl((.138*math.cos(a),s*.164,.733+.138*math.sin(a)),.021,.020,'GCPCarbon',(0,1,0),12,.003)
    for j in range(7):
        a=.57+j*.08
        wheel.box((.446*math.cos(a),s*.187,.733+.446*math.sin(a)),(.02,.012,.014),'GCPLabel',.004,1,rot('Y',-math.degrees(a)))

parts=compose('GCP_Jack',jack,lever)+compose('GCP_Wheel',bed,wheel)
OUT.mkdir(parents=True,exist_ok=True)
group_export('GarageContactPair',parts,OUT,SRC)
for ob in parts:
    ob.hide_set(not ob.name.endswith('_Intact'));ob.hide_render=not ob.name.endswith('_Intact')
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'GarageContactPair.blend'),compress=True)
data={'materials':[dict(name=n,hex=h,metallic=m,smoothness=s) for n,h,m,s in palette]}
(OUT/'palette.json').write_text(json.dumps(data,indent=2)+'\n')

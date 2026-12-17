"""Blender 4.3+: regenerate the optional two-piece hotel service contacts in metres."""
import json
from math import cos, sin, tau, copysign
from pathlib import Path
import sys
import bpy
import bmesh

here = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(here.parent / x) for x in ('Wave07Office','GarageBreakKit')]
import geometry as g
from export import export

kit = 'HotelServicePair'
art = here.parents[1] / 'Game/Assets/DropIt/Art'
stock = json.loads((art/'Wave07Executive/palette.json').read_text())['materials']


def soft(p, rows, color, n=16, power=.64, fold=0, hollow=False):
    """Ring loft. Rows are (height, x, depth, half-width, half-depth)."""
    verts, faces = [], []
    def q(t):
        return copysign(abs(t)**power, t)
    for h, x, d, w, r in rows:
        for i in range(n):
            angle = tau*i/n
            pleat = 1+fold*cos(6*angle+.4*h)
            verts.append((x+w*q(cos(angle)), d+r*pleat*q(sin(angle)), h))
    for j in range(len(rows)-1):
        for i in range(n):
            a, b = n*j+i, n*j+(i+1)%n
            faces.append((a,b,b+n,a+n))
    if hollow:
        top=len(verts)-n
        for i in range(n):
            j=(i+1)%n
            faces.append((i,j,top+j,top+i))
    else:
        faces += [tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))]
    p.shape((0,0,0),verts,faces,color)


def bar(p,height,radius,color):
    """Octagonal grip with real flat cap at Y=height, full width across Z=0."""
    verts=[(x,d,height+y) for x in (-.5,.5)
           for d,y in ((-.55*radius,0),(.55*radius,0),(radius,-.45*radius),
                       (radius,-1.55*radius),(.55*radius,-2*radius),
                       (-.55*radius,-2*radius),(-radius,-1.55*radius),(-radius,-.45*radius))]
    faces=[(i,(i+1)%8,(i+1)%8+8,i+8) for i in range(8)]
    p.shape((0,0,0),verts,faces+[tuple(range(8)),tuple(range(15,7,-1))],color)


def rails(p):
    # Square-ended brass tube: the entire top line is a real collision witness.
    bar(p,2.56,.05,'Glint')
    p.box((0,0,.255),(.93,.65,.092),'Wood',.036,2)
    p.box((0,0,.309),(.87,.615,.036),'Garnet',.015,1)
    p.box((0,-.324,.257),(.817,.012,.022),'Glint',.004,1)
    for s in (-1,1):
        x=s*.443
        p.cylinder((x,0,1.396),.032,2.23,'Gold',n=10)
        for h in (.37,2.437):
            p.cylinder((x,0,h),.052,.102,'Wood',n=10)
            p.cylinder((x,0,h),.056,.058,'Glint',n=10)
        p.rod((x,0,2.222),(s*.261,0,2.49),.022,'Gold',8)
        p.rod((x,0,.554),(x,-.21,.293),.022,'Gold',8)
        p.rod((x,0,.554),(x,.21,.293),.022,'Gold',8)
        for y in (-.244,.244):
            p.cylinder((s*.336,y,.087),.087,.076,'Dark',g.front,16,b=.012)
            p.cylinder((s*.336,y,.087),.047,.083,'Glint',g.front,12)
            p.box((s*.336,y,.173),(.103,.061,.099),'Gold',.015,1)


def robe(p):
    # A bent, broad wooden hanger carries the wrap, not a floating garment.
    p.cylinder((0,0,2.451),.045,.074,'Garnet',n=12)
    p.rod((0,0,2.457),(0,0,2.322),.021,'Glint',10)
    for s in (-1,1):
        p.rod((0,0,2.34),(.288*s,0,2.087),.036,'Wood',10)
    # Continuous sculpted folds: heavy hem, pinch at belt, full shoulders.
    soft(p,[(.506,-.014,.015,.279,.133),(.529,-.014,.015,.292,.147),
            (.603,-.013,.018,.287,.145),(.923,-.002,.013,.253,.133),
            (1.328,.017,.007,.211,.12),(1.386,.022,.005,.209,.118),
            (1.481,.014,0,.233,.119),(1.962,-.008,0,.257,.16),
            (2.051,-.011,0,.263,.159),(2.112,-.01,0,.196,.144),
            (2.169,-.008,.01,.101,.091)],'BedWhite',24,.81,.128)
    soft(p,[(.533,-.014,.015,.294,.15),(.563,-.014,.015,.294,.15)],
         'Rose',24,.81,.128)
    # Two sleeves, turned cuffs and contrast piping. Lift one cuff slightly.
    for s in (-1,1):
        x=s*.305
        h=1.255+.06*s
        soft(p,[(h,x,-.036,.084,.116),(h+.078,x,-.033,.079,.114),
                (1.645,.312*s,0,.072,.097),(1.938,.255*s,.007,.098,.123),
                (2.041,.232*s,.012,.093,.122),(2.101,.188*s,.014,.077,.082)],
             'Linen',12,.7,.047)
        soft(p,[(h-.010,x,-.034,.088,.12),(h+.022,x,-.034,.093,.122),
                (h+.113,x,-.032,.085,.118)],'Cream',12)
        soft(p,[(h+.05,x,-.034,.093,.123),(h+.081,x,-.034,.091,.122)],'Garnet',12)
    # Open V collar, warm satin lapels with a narrow darker edge.
    soft(p,[(1.661,-.018,-.14,.02,.025),(2.084,0,-.149,.124,.041),
            (2.159,0,-.113,.092,.057)],'Garnet',12,.84)
    for s in (-1,1):
        rows=[(1.40,.082*s,-.123,.042,.03),(1.686,.009*s,-.158,.048,.03),
              (2.076,-.131*s,-.149,.057,.063),(2.159,-.103*s,-.103,.059,.059),
              (2.196,-.071*s,-.044,.045,.047)]
        soft(p,rows,'Cream',10)
        soft(p,[(h,x+s*.027,d-r,.013,.012) for h,x,d,_,r in rows],'Gold',8)
    soft(p,[(.54,.064,-.096,.037,.033),(1.326,.081,-.095,.033,.03)],'Cream',8)
    # Tufted belt knot and unequal free ends attached to the wrap.
    soft(p,[(1.329,.017,.005,.222,.135),(1.402,.017,.005,.223,.142),
            (1.467,.017,.005,.234,.135)],'Garnet',16)
    for s in (-1,1):
        soft(p,[(.962+s*.084,.038+s*.121,-.164,.036,.023),
                (1.239,.065+s*.065,-.183,.041,.018),
                (1.387,.081,-.156,.042,.029)],'Rose' if s==1 else 'Garnet',10)
    p.box((.081,-.16,1.394),(.147,.098,.118),'Rust',.037,2,g.rot(14,'Y'))
    p.box((-.145,-.113,1.031),(.146,.048,.173),'Cream',.018,1,g.rot(4,'Y'))
    p.box((-.145,-.14,1.106),(.156,.021,.027),'Gold',.006,1,g.rot(4,'Y'))


def tub(p):
    # Enamel caddy with rolled rim, hotel key plaque and folding bail.
    soft(p,[(0,0,0,.367,.221),(.038,0,0,.401,.251),(.304,0,0,.46,.294),
            (.337,0,0,.459,.293),(.337,0,0,.421,.247),
            (.29,0,0,.413,.24),(.088,0,0,.355,.195)],'Carry',20,.45)
    soft(p,[(.295,0,0,.462,.302),(.31,0,0,.478,.318),(.34,0,0,.48,.32),
            (.356,0,0,.464,.304),(.356,0,0,.415,.247),
            (.33,0,0,.414,.244)],'Glint',20,.45,hollow=True)
    # An unbroken top witness across the same physical aperture as the rack.
    bar(p,.86,.044,'Wood')
    for s in (-1,1):
        p.rod((s*.458,0,.24),(s*.458,0,.817),.027,'Gold',10)
        p.cylinder((s*.449,0,.24),.066,.064,'Glint',(1,0,0),12)
    p.box((0,-.284,.184),(.316,.041,.144),'Glint',.019,2,g.rot(9,'X'))
    p.box((0,-.301,.182),(.275,.023,.102),'Dark',.008,1,g.rot(9,'X'))
    for i in (-1,0,1):
        p.box((i*.059,-.316,.182),(.027,.011,.078-.029*abs(i)),'Cream',0)


def linen(p):
    # Folded spa towels, one rolled edge and two pump dispensers in relief.
    for z,col in ((.346,'Rose'),(.472,'BedWhite'),(.585,'Cream')):
        p.box((-.15,.003,z),(.443,.416,.128),col,.057,3)
        p.box((-.15,-.205,z),(.346,.014,.018),'Garnet' if col=='Rose' else 'Linen',.007,1)
    p.box((-.245,-.205,.527),(.059,.026,.172),'Glint',.012,1)
    for y,h,body,cap in ((.111,.69,'Rust','Gold'),(-.107,.534,'BedWhite','Garnet')):
        x=.243
        p.cylinder((x,y,(h+.088)*.5),.09,h-.088,body,n=16,b=.017)
        p.cylinder((x,y,h-.108),.092,.107,cap,n=16)
        p.cylinder((x,y,h+.018),.052,.058,'Dark',n=12,b=.005)
        p.box((x+.021,y,h+.061),(.114,.042,.037),'Glint',.011,1)


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system='METRIC'
    bpy.context.preferences.filepaths.save_version=0
    g.prefix='Hotel'
    g.PALETTE={m['name'][5:]:(m['hex'],m['smoothness'],m['metallic'])
               for m in stock if m['name'].startswith('Hotel')}
    g.materials()
    col=bpy.data.collections.new(kit)
    bpy.context.scene.collection.children.link(col)
    for key,pieces in (('RobeRack',[('Frame',rails),('Robe',robe)]),('Caddy',[('Tub',tub),('Linen',linen)])):
        prefix='HSP_'+key+'_'
        intact=g.Part(prefix+'Intact')
        for part,make in pieces:
            make(intact)
            shard=g.Part(prefix+'Shard_'+part)
            make(shard)
            shard.mesh(col)
        intact.mesh(col)
    bpy.context.view_layer.update()
    for obj in col.objects:
        mesh=bmesh.new()
        mesh.from_mesh(obj.data)
        assert all(e.is_manifold and e.is_contiguous for e in mesh.edges),obj.name
        assert mesh.calc_volume(signed=True)>0,obj.name
        mesh.free()
    out=art/kit
    out.mkdir(parents=True,exist_ok=True)
    export(kit,out,src=here)
    records=json.loads((here/(kit+'-audit.json')).read_text())
    for name in ('RobeRack','Caddy'):
        parts=[r for r in records if r['name'].startswith('HSP_'+name+'_')]
        assert parts[2]['tris']==sum(r['tris'] for r in parts[:2])
        for r in parts:
            print(r['name'],r['min'],r['max'],r['tris'])
    assert sum(r['tris'] for r in records if r['name'].endswith('Intact'))<=7000


if __name__=='__main__':
    build()

"""DropIt · six tactile journey silhouettes, in X/depth/height (metres)."""
from random import Random
from math import sin,cos,pi
from meshkit import Part, V, rot

# Chalk concrete → damp ochre → mineral steel → bone → basalt → enclosed amber.
PAINT={
 'Chalk':'#B7AB95','Mortar':'#8C8378','Kerb':'#676C68','Rubber':'#38474A','Rust':'#8D5340',
 'Brick':'#9C6250','Glass':'#526C73','Ivory':'#DCD4B2','Grass':'#73785B',
 'Loam':'#796353','Damp':'#56443C','Silt':'#92785E','Pebble':'#AC8E6B','Bark':'#6A4D3D',
 'RootCut':'#AB7855','DarkRoot':'#4F3A33','Leaf':'#82745A',
 'CaveFog':'#435961','CaveShale':'#687783','CaveRim':'#7C8582','CaveVein':'#526E74',
 'Carbon':'#343D48','Geode':'#6C9CA2','GeodeFace':'#86ABB0','GeodeShade':'#567787',
 'FossilMatrix':'#8C7A66','FossilShadow':'#64584F','FossilClay':'#A79373','Bone':'#D3B68C',
 'BoneRidge':'#E3C99E','BoneShade':'#A68C6C','Slate':'#535366','Basalt':'#50434D',
 'MantleDark':'#392F3D','Pumice':'#796062','Cored':'#6D4A55','GlowVein':'#C47455',
 'CoilCase':'#5C4B50','RimHot':'#F0944D','CoreHot':'#FFC578','CoreDeep':'#BC6049','CoreHalo':'#F5AD61'
}
METAL={'Kerb','Rubber','Rust','Glass','CoilCase'}
SMOOTH={'Glass':.35,'Kerb':.28,'Geode':.38,'GeodeFace':.34,'GeodeShade':.36,'CoreHalo':.39,'CoreHot':.31,'BoneRidge':.23}

def B(o,p,s,c,b=.020,n=2,R=None):o.box(p,s,'DY'+c,b,n,R)
def C(o,p,r,l,c,d=(0,0,1),n=16,b=.012,rt=None):o.cyl(p,r,l,'DY'+c,d,n,b,rt)
def T(o,ps,rs,c,n=8):o.tube(ps,rs,'DY'+c,n)
def S(o,p,r,c,n=11,k=6,R=None):o.ball(p,r,'DY'+c,n,k,R)
def P(o,rim,z,col,depth=.014):o.poly(rim,-z-depth*.5,-z+depth*.5,'DY'+col,R=rot('X',90))

def cut(o,back,side,lip=None):
    B(o,(0,2.733,2.675),(12,.234,5.35),back,.015)
    for sign in (-1,1):
        B(o,(sign*5.844,.763,2.675),(.312,4.174,5.35),side,.017)
        if lip:B(o,(sign*5.851,-1.299,2.675),(.287,.084,5.28),lip,.010)

def strata(o,seed,colors,facing,delta,hills=.10):
    """One contiguous closed stone face; stochastic variation only on the baked surface."""
    r=Random(seed);nx=17;ny=len(colors)+1
    xs=[-5.67+i*(11.34/(nx-1)) for i in range(nx)]
    front=[]
    for j in range(ny):
        base=.07+5.23*j/(ny-1)
        for i,x in enumerate(xs):
            end=j in (0,ny-1)
            h=base+(0 if end else hills*(sin(x*.58+j*.73)+.5*sin(x*1.12-j)))
            h+=0 if end else r.uniform(-.041,.041)
            z=facing+delta*(.68*sin(x*.72+j*.59)+r.uniform(-.42,.42))
            front.append((x,z,h))
    n=len(front);v=front+[(x,2.77,h) for x,_,h in front];f=[];c=[]
    def face(j,k,color):
        a=j*nx+k;b=a+1;d=a+nx;e=d+1
        f.extend(((a,b,e),(a,e,d)));c.extend((color,color))
        f.append((n+a,n+d,n+e,n+b));c.append(colors[j])
    for j in range(ny-1):
        for k in range(nx-1):
            color=colors[j]
            face(j,k,color)
    rims=[list(range(nx)),[j*nx+nx-1 for j in range(ny)],
          list(range(n-nx,n)),[j*nx for j in range(ny)]]
    for rim in rims:
        for a,b in zip(rim,rim[1:]):f.append((a,b,n+b,n+a));c.append(colors[0])
    o.add((0,0,0),v,f,['DY'+t for t in c])

def fault(o,pts,paint,depth=.016):
    """Small raised fractured bands of differing depth, not UI marks."""
    T(o,[(x,depth,y) for x,y,w in pts],[w for x,y,w in pts],paint,7)

def rock(o,p,size,seed,palette):
    """Nine-sided solid with uneven facet orientation and a dark skirt."""
    r=Random(seed);n=9;x,y,z=size
    levels=((-z*.50,.69),(-z*.31,.95),(z*.055,1),(z*.47,.52))
    v=[];f=[];m=[]
    for h,k in levels:
        for i in range(n):
            t=i*2*pi/n
            noise=r.uniform(.83,1.04)
            v.append((x*.50*k*noise*cos(t),y*.50*k*noise*sin(t),h+r.uniform(-.073,.073)*z))
    for row in range(len(levels)-1):
        for i in range(n):
            j=(i+1)%n;a=row*n+i;b=row*n+j;c=(row+1)*n+i;d=(row+1)*n+j
            f+=((a,b,c),(b,d,c));m += ['DY'+palette[min(row,len(palette)-1)]]*2
    f.extend((tuple(reversed(range(n))),tuple(range((len(levels)-1)*n,len(levels)*n))))
    m.extend(('DY'+palette[0],'DY'+palette[-1]))
    o.add(p,v,f,m)

def ground():
    o=Part('DY_Ground');cut(o,'Mortar','Kerb','Rust')
    # Full street read from the side: a deep asphalt curb and a glass lobby
    # opening, but only rear dressing; the visible cut deck is the real slab.
    B(o,(0,2.390,.30),(11.55,.27,.54),'Kerb',.028)
    B(o,(0,2.271,.584),(11.43,.585,.15),'Chalk',.026)
    for i in range(13):B(o,((i-6)*.855,2.075,.650),(.011,.38,.012),'Mortar',.003)
    for x,w in ((-4.01,2.99),(3.96,2.91)):
        B(o,(x,2.58,2.48),(w,.15,3.54),'Brick',.037)
        col=1 if x>0 else -1
        for i in range(8):
            h=.91+i*.392;B(o,(x,2.485,h),(w-.12,.039,.020),'Mortar',.004)
            for j in range(4):
                xx=x+(j-1.6)*.691+.15*(i%2)
                B(o,(xx,2.481,h+.203),(.021,.027,.358),'Mortar',.004)
        y=2.61
        B(o,(x+col*.15,2.415,y),(1.54,.103,1.65),'Rubber',.032)
        B(o,(x+col*.15,2.348,y),(1.43,.055,1.51),'Glass',.030)
        B(o,(x+col*.15,2.303,y),(1.39,.028,.055),'Chalk',.007)
    B(o,(0,2.451,2.31),(4.65,.18,3.36),'Rubber',.054,3)
    B(o,(0,2.334,2.29),(4.37,.078,3.04),'Glass',.017)
    for x in (-2.15,-1.01,0,1.01,2.15):
        B(o,(x,2.27,2.30),(.060,.11,3.04),'Kerb',.009)
    for y in (1.51,3.39):B(o,(0,2.27,y),(4.30,.100,.071),'Kerb',.016)
    for x in (-.185,.185):B(o,(x,2.170,1.83),(.061,.069,.29),'Ivory',.021)
    B(o,(0,2.161,4.161),(11.46,.863,.37),'Chalk',.074,3)
    B(o,(0,1.736,4.126),(10.91,.039,.20),'Rust',.009)
    for x in (-1.75,1.75):
        C(o,(x,1.875,.355),.10,.71,'Rubber',n=16,b=.021)
        C(o,(x,1.875,.580),.101,.078,'Ivory',n=16,b=.009)
    B(o,(0,2.536,4.84),(11.64,.144,.757),'Mortar',.019)
    return o

def root_paths(o,shift=0,depth=2.12,height=0,seed=8):
    r=Random(seed);paths=[
        [(-4.72,5.30),(-4.46,4.64),(-3.88,4.00),(-3.58,3.43),(-3.22,2.53),(-2.87,1.92)],
        [(-3.88,4.02),(-3.11,4.01),(-2.53,3.64),(-1.77,3.11),(-1.28,3.05)],
        [(4.42,5.30),(4.31,4.73),(3.82,4.16),(3.30,3.78),(2.70,2.98),(2.31,2.21),(1.93,1.85)],
        [(3.49,3.92),(4.04,3.23),(4.61,2.81),(5.21,2.39)],
        [(1.26,5.30),(1.08,4.99),(.91,4.57),(.54,4.12),(.04,3.84)],
    ]
    for i,branch in enumerate(paths):
        points=[(x+shift,depth+.045*sin(j*1.1+i)+r.uniform(-.017,.017),y+height) for j,(x,y) in enumerate(branch)]
        rs=[(.135+.03*(i%3))*(1-j/len(points))**1.25+.009 for j in range(len(points))]
        if i in (1,3):rs=[s*.68 for s in rs]
        T(o,points,rs,'Bark' if i%2 else 'RootCut',8)
        for j in (1,2):
            p=points[j];x,y,z=p
            s=(-1)**(j+i);twig=[p,(x+s*.23,y-.018,z-.159),(x+s*.50,y-.028,z-.349)]
            T(o,twig,[.042,.024,.009],'DarkRoot',7)

def roots():
    o=Part('DY_Roots');cut(o,'Loam','Damp','Silt')
    strata(o,351,['Damp','Loam','Silt','Loam','Grass'],2.391,.108,.122)
    root_paths(o)
    rng=Random(353)
    for k in range(18):
        x=rng.uniform(-5.3,5.3);y=rng.uniform(.28,3.79);w=rng.uniform(.08,.33);h=rng.uniform(.12,.34)
        rock(o,(x,2.275,y),(w,w*.39,h),k*17+2,('Damp','Loam','Pebble') if k%4==0 else ('Damp','Loam','Silt'))
    return o

def gallery_rock(o,fossil=False):
    aura='FossilShadow' if fossil else 'Carbon';top='FossilMatrix' if fossil else 'CaveShale'
    rim='FossilClay' if fossil else 'CaveRim';crumble='FossilMatrix' if fossil else 'CaveFog'
    cut(o,aura,crumble,rim)
    strata(o,911 if fossil else 318,[aura,crumble,top,crumble,aura] if fossil else
        ['CaveFog','CaveVein','CaveFog','CaveShale','CaveFog'],2.480,.098,.152)
    # Broken rim supports the open chamber silhouette. Tighter, flatter rock
    # in the fossil bed; unusual hanging teeth read as a different room.
    r=Random(71 if fossil else 81)
    for sign in (-1,1):
        for i in range(5):
            h=4.75-i*.91;cx=sign*(4.88+.20*sin(i))
            rock(o,(cx,2.250,h),(1.21,.66,1.05),r.randrange(10000),(aura,top,rim))
        for i in range(3):
            x=sign*(1.9+i*.91);h=.23+i*.02
            rock(o,(x,2.145,h),(1.1,.69,.52+.07*i),r.randrange(10000),(aura,crumble,top))
    nx=8 if not fossil else 5
    for i in range(nx):
        x=-4.85+i*(9.7/(nx-1));t=.35+.33*sin(i*1.54)**2
        rock(o,(x,2.28,4.93),(1.62,.75,.70),r.randrange(10000),(aura,top,rim))
        if not fossil:
            y=4.63;bottom=y-.61-t
            T(o,[(x,2.296,4.92),(x-.107,2.286,y),(x-.041,2.23,bottom)],
                [.215+t*.12,.127+t*.10,.027],top,9)

def crystal(o,x=0,z=0,y=0,scale=1,tilt=1):
    for i,(dx,dh,rad) in enumerate(((-.43,.56,.154),(-.17,.73,.208),(.095,1.16,.194),(.37,.69,.189),(.55,.41,.122))):
        direction=V((dx*.50*tilt,-.024,dh)).normalized();anchor=V((x+dx*scale,z+.09*cos(i),y))
        q=scale*dh
        o.revolve(anchor,[(rad*scale*.9,.02),(rad*scale*.95,q*.62),(rad*scale,q*.79),(rad*scale*.33,q)],
            ['DYGeodeShade','DYGeode','DYGeodeFace'],n=5,d=direction,ph=i*.156)
        rock(o,(x+dx*scale,z,y+.11*scale),(rad*.99,rad*.92,scale*.19),80+i,('Carbon','CaveShale','CaveRim'))

def cave():
    o=Part('DY_Cave');gallery_rock(o)
    crystal(o,-3.69,2.157,.13,.86,-1)
    crystal(o,4.28,2.175,.33,.62,1)
    return o

def fossil():
    o=Part('DY_Fossil');gallery_rock(o,True)
    # Legible lateral skeleton relief: tail → backbone/ribs → large orbit.
    # Organic matte solid contours; illustration no labelled scientific specimen.
    z=1.997
    T(o,[(-4.56,z-.011,2.25),(-3.85,z,2.07),(-3.14,z+.012,2.04),(-2.27,z,2.24),(-1.38,z,2.65),
        (-.54,z,2.88),(.38,z,3.01),(1.05,z,3.13),(1.89,z-.011,3.37)],
        [.068,.075,.097,.129,.169,.189,.173,.155,.132],'Bone',12)
    for i in range(6):
        x=-1.87+i*.53;y=2.57+i*.111
        S(o,(x,z-.063,y),(.159,.102,.127),'BoneRidge',10,5)
        T(o,[(x,z,y),(x+.093,z-.033,y-.31),(x+.054,z-.023,y-.61),
             (x-.129,z,y-.93),(x-.29,z+.035,y-1.08)], [.067,.078,.073,.047,.03], 'BoneShade' if i%2 else 'Bone',9)
    for x,y in ((-1.18,2.28),(.26,2.52)):
        S(o,(x,z+.06,y),(.53,.137,.29),'Bone',12,6,R=rot('Y',17))
        T(o,[(x,z-.014,y),(x-.29,z,.5+y-1.10),(x+.23,z-.017,.60),(x+.69,z,.55)],[.114,.105,.068,.054],'Bone',10)
        for j in range(3):C(o,(x+.51+j*.131,z-.011,.51-j*.029),.053,.22,'BoneRidge',(1,0,-.32),n=8,b=.009)
    skull=[(1.59,3.17),(1.75,3.60),(2.27,3.88),(2.91,3.85),(3.17,3.58),(3.69,3.45),
           (3.99,3.13),(3.82,2.89),(3.21,2.85),(2.65,2.90),(2.30,2.70),(1.89,2.77)]
    P(o,skull,z-.013,'Bone',.155)
    P(o,[(1.94,3.17),(2.12,3.48),(2.45,3.52),(2.69,3.34),(2.54,3.07),(2.23,3.04)],z-.103,'FossilShadow',.040)
    P(o,[(3.09,3.30),(3.46,3.32),(3.71,3.18),(3.43,3.05),(3.10,3.098)],z-.107,'FossilShadow',.022)
    P(o,[(2.04,2.74),(2.46,2.63),(2.91,2.66),(3.66,2.72),(3.83,2.80),(3.51,2.42),(2.75,2.37),(2.20,2.54)], z-.026,'BoneShade',.126)
    for i in range(8):
        x=2.56+i*.145;y=2.85+.023*sin(i*.46)
        P(o,[(x-.051,y),(x+.069,y),(x+.02,y-.165+(i%3)*.035)],z-.095,'BoneRidge',.068)
    return o

def mantle_family(core=False):
    o=Part('DY_Core' if core else 'DY_Mantle')
    cut(o,'Cored' if core else 'Basalt','MantleDark','Slate')
    strata(o,3405 if core else 375,['MantleDark','Basalt','Cored','Slate','Basalt'],2.468,.108,.121)
    r=Random(38 if core else 52)
    for sign in (-1,1):
        for i in range(7):
            x=sign*(3.25+.31*i if core else 2.92+.40*i)
            scale=.78+i*.06
            angle=sign*(8+5*(i%3)); h=2.28+.28*i+.18*sin(i)
            rock(o,(x,2.265,h*.56),(scale,.68,h),r.randrange(1000),('MantleDark','Basalt','Slate'))
        for j in range(3):
            x=sign*(4.05+.43*j)
            pts=[(x+.16*sin(j*1.5),4.6-.61*j,.011),(x-.156,3.99-.55*j,.028),
                 (x-.017,3.71-.70*j,.049),(x-.324,3.29-.70*j,.035),(x-.35,3.03-.71*j,.013)]
            fault(o,pts,'GlowVein',2.068-.03*j)
    if not core:
        p=[(-5.21,.42,.019),(-3.04,.52,.057),(-1.95,.49,.075),(-.12,.62,.086),
           (1.34,.59,.049),(2.81,.61,.077),(4.93,.48,.034)]
        fault(o,p,'GlowVein',2.026)
        for j in range(12):
            x=-4.9+j*.80;y=.21+(.13*sin(j*.81))
            rock(o,(x,2.11,y),(.67,.54,.42),63+j,('MantleDark','Basalt','Pumice'))
        for j in range(4):
            x=-1.66+j*1.12;h=.94+.54*sin(j+1)**2
            C(o,(x,2.26,h*.5),.38,h,'Basalt',n=6,b=.058,rt=.31)
    else:
        y=2.625
        # Behind player, dark insulated strata around a heat-lit, slightly
        # faceted sphere. No trigger or armed effect is authored into geometry.
        for radius,position,depth,paint,n in ((2.285,2.426,.32,'MantleDark',51),(2.092,2.332,.229,'Cored',49),
                                    (1.915,2.261,.186,'CoilCase',48),(1.753,2.177,.179,'CoreDeep',48),(1.586,2.101,.142,'RimHot',48)):
            C(o,(0,position,y),radius,depth,paint,(0,1,0),n=n,b=.033)
        S(o,(0,2.206,y),(1.47,.626,1.42),'CoreHalo',42,17)
        # Incomplete internal arcs give scale as molten stone, not a featureless bulb.
        for w in range(3):
            yy=-.66+.48*w;points=[]
            for i in range(7):
                x=-.94+.273*i+.06*sin(w+i);h=yy+.40*sin(i*.36+.45*w)
                surface=2.206-.626*(max(.04,1-(x/1.47)**2-(h/1.42)**2)**.5)
                points.append((x,surface-.012,h+y))
            T(o,points,[.017,.030,.037,.035,.027,.019,.011],'CoreHot' if w!=1 else 'RimHot',8)
        for i in range(11):
            a=i*2*pi/11+.17
            pts=[]
            for k in range(5):
                u=i*.41+k*.125;t=a+.07*sin(k);r1=1.67+.12*sin(u)
                pts.append((r1*cos(t),2.02+.043*sin(k+i),y-r1*sin(t)))
            T(o,pts,[.037,.053,.058,.035,.017],'CoreHalo' if i%3 else 'CoreDeep',9)
        for i in range(3):
            a=1.05+i*.76
            x=.86*cos(a);h=.90*sin(a)
            S(o,(x,1.622,y+h),(.127,.030,.057),'Ivory',12,6,R=rot('Y',-a*180/pi+35))
    return o


def prop(kind):
    o=Part(kind)
    if kind=='DY_Drain':
        B(o,(0,0,.074),(1.32,.62,.143),'Kerb',.033)
        B(o,(0,-.002,.145),(1.17,.49,.045),'Rubber',.016)
        for i in range(11):B(o,((i-5)*.099,-.005,.168),(.027,.42,.043),'Mortar',.007)
    elif kind=='DY_RootFan':
        for i in range(5):
            x=(i-2)*.13;s=(-1)**i
            T(o,[(x,0,.89-.1*abs(i-2)),(x+s*.173,-.084,.51),(x+s*.274,.04,.35),(x+s*.42,.14,.035)],
              [.069,.061,.038,.02],'RootCut' if i%2 else 'Bark',8)
        rock(o,(0,.01,.10),(1.15,.42,.20),64,('Damp','Loam','Silt'))
    elif kind=='DY_CrystalClump':crystal(o,0,.027,.12,.87)
    elif kind=='DY_FossilRib':
        for i in range(4):
            x=-.51+i*.21
            T(o,[(x,-.013,.11),(x+.092,.01,.49),(x+.21,.031,.75),(x+.44,.06,.80)],
              [.078,.075,.055,.032],'Bone',8)
        rock(o,(0,.13,.115),(1.39,.482,.23),62,('FossilShadow','FossilMatrix','FossilClay'))
    elif kind=='DY_MantleVent':
        for i,(x,h) in enumerate(((-.38,.50),(-.13,.91),(.25,.68),(.48,.43))):
            C(o,(x,0,h*.5),.21,h,'Pumice' if i%2 else 'Basalt',n=7,b=.039,rt=.17)
            C(o,(x,0,h+.002),.116,.013,'GlowVein',n=7,b=0)
    elif kind=='DY_CoreCoil':
        for i in range(3):
            x=-.37+i*.34;h=.58+.179*sin(i+1)
            T(o,[(x,0,.09),(x-.014,.01,h*.59),(x+.165,.05,h),(x+.245,.101,h*.82)],
              [.064,.066,.049,.034],'CoilCase',9)
            S(o,(x+.245,.101,h*.82),(.056,.067,.053),'RimHot',11,5)
        B(o,(.022,.03,.067),(1.23,.42,.131),'Basalt',.035)
    else: raise ValueError(kind)
    return o

PROPS=('DY_Drain','DY_RootFan','DY_CrystalClump','DY_FossilRib','DY_MantleVent','DY_CoreCoil')
def all_parts():return [ground(),roots(),cave(),fossil(),mantle_family(),mantle_family(True)]+[prop(n) for n in PROPS]

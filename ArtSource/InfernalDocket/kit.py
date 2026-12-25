"""DropIt: original 3-part ‘Reklamace věčnosti’ inert cutaway kit.

Model metres. Blender XYZ map to Unity XZY. The front is −Blender Y.
No generated images, textures, fonts, or third-party models in these meshes.
"""
from math import cos, sin, tau
from random import Random
from meshkit import Part, V, rot

PREFIX='IFR'
# sRGB, Unity smoothness, metallic, optional explicit emission multiplier.
PAINT={
 'Soot':('#241525',.28,.07,0),
 'Ink':('#301A2A',.28,.10,0),
 'Stone':('#492839',.15,.02,0),
 'Basalt':('#653341',.17,.02,0),
 'Scale':('#843D43',.34,.20,0),
 'Iron':('#4A3543',.37,.23,0),
 'Rim':('#78515A',.34,.20,0),
 'Forge':('#AA5450',.32,.18,0),
 'Heat':('#C75131',.24,.04,.16),
 'Lava':('#FF952E',.28,.01,.58),
 'Spark':('#FFD07A',.28,.01,.82),
 'Paper':('#F3D28C',.21,.01,0),
 'Char':('#B37D60',.16,.01,0),
 'Sign':('#FFD32F',.38,.05,.22),
 'Mint':('#7EB796',.39,.05,0),
}

def label(k):return PREFIX+k
def B(o,p,s,c,b=.011,n=2,R=None):o.box(p,s,label(c),b,n,R)
def C(o,p,r,l,c,d=(0,0,1),n=10,b=.003):o.cyl(p,r,l,label(c),d,n,b)
def T(o,ps,rs,c,n=8):o.tube(ps,rs,label(c),n)
def face(o,shape,front,back,paint,edge=None):
    """Solid cut sheet seen from negative depth; make explicit side paint."""
    o.poly(shape,-back,-front,label(paint),R=rot('X',90),side=label(edge or paint))
def plate(o,shape,front,back,paint,edge='Ink',b=.017):
    """Convex, dressed/forged profile with a dark side band and a narrow rim."""
    n=len(shape)
    ax=sum(x for x,z in shape)/n;az=sum(z for x,z in shape)/n
    size=max(max(abs(x-ax) for x,z in shape),max(abs(z-az) for x,z in shape))
    s=min(.1,b/max(size,.01))
    inner=[(ax+(x-ax)*(1-s),az+(z-az)*(1-s)) for x,z in shape]
    v=[(x,y,z) for ring,y in ((inner,front),(shape,front+b),(shape,back-b),(inner,back)) for x,z in ring]
    fs=[tuple(reversed(range(n)))];cs=[label(paint)]
    for k in range(3):
        for i in range(n):
            j=(i+1)%n;fs.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
            cs.append(label(edge if k==1 else paint))
    fs.append(tuple(range(3*n,4*n)));cs.append(label(edge))
    o.add((0,0,0),v,fs,cs)
def rivets(o,pts,front,r=.015,c='Rim'):
    for x,z in pts:C(o,(x,front,z),r,.012,c,(0,1,0),8,0)
def flow(o,xs,z,c,depth):
    """Extruded hand-authored ash and lava bands, tilted to remain legible front-on."""
    points=[(x,d-w*.50,z(d-w*.50)) for x,d,w in xs]+[(x,d+w*.50,z(d+w*.50)) for x,d,w in reversed(xs)]
    n=len(points);v=[(x,y,z0-d) for d in (depth,0) for x,y,z0 in points]
    faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    o.add((0,0,0),v,faces,label(c))
def link(o,p,w,h,r,twist,c):
    """Closed heavy cast link, front/back alternating. The throat is modeled."""
    sp=[];v=[];f=[];d=18;m=6
    R=rot('Z',twist)
    for i in range(d):
        a=tau*i/d;sp.append(V((w*cos(a),0,h*sin(a))))
    for i,pt in enumerate(sp):
        t=(sp[(i+1)%d]-sp[i-1]).normalized()
        out=V((t.z,0,-t.x)).normalized()
        for j in range(m):
            a=tau*j/m;q=pt+r*(cos(a)*out+V((0,sin(a),0)))
            v.append(R@q)
    for i in range(d):
        for j in range(m):
            f.append((i*m+j,((i+1)%d)*m+j,((i+1)%d)*m+(j+1)%m,i*m+(j+1)%m))
    o.add(p,v,f,label(c))
def glyph(o,x,z,w,h,front,strokes,c):
    for (x0,y0),(x1,y1) in strokes:
        dx=w*(x1-x0);dy=h*(y1-y0);d=(dx*dx+dy*dy)**.5
        a=min(w*.208,h*.158)
        u=(dx/d,dy/d)
        nx=-u[1]*a*.49;ny=u[0]*a*.49
        l=x+w*x0;lo=z+h*y0;r=x+w*x1;hi=z+h*y1
        e=min(a*.25,d*.22)
        p=[(l-nx,lo-ny),(r-nx,hi-ny),(r-nx*.48+e*u[0],hi-ny*.48+e*u[1]),
           (r+nx*.48+e*u[0],hi+ny*.48+e*u[1]),(r+nx,hi+ny),(l+nx,lo+ny),
           (l+nx*.48-e*u[0],lo+ny*.48-e*u[1]),(l-nx*.48-e*u[0],lo-ny*.48-e*u[1])]
        face(o,p,front,front+.009,c)
SEG=[
 ((.14,.91),(.86,.91)),((.9,.83),(.9,.55)),((.9,.43),(.9,.15)),
 ((.14,.08),(.86,.08)),((.10,.15),(.10,.43)),((.10,.55),(.10,.83)),
 ((.18,.49),(.82,.49))]
BANK_FONT={
 'P':[((0,0),(0,1)),((0,1),(.72,1)),((.72,1),(1,.78)),((1,.78),(1,.61)),((1,.61),(.72,.45)),((.72,.45),(0,.45))],
 'O':[((.18,0),(0,.16)),((0,.16),(0,.84)),((0,.84),(.18,1)),((.18,1),(.82,1)),((.82,1),(1,.84)),((1,.84),(1,.16)),((1,.16),(.82,0)),((.82,0),(.18,0))],
 'D':[((0,0),(0,1)),((0,1),(.63,1)),((.63,1),(1,.76)),((1,.76),(1,.24)),((1,.24),(.64,0)),((.64,0),(0,0))],
 'A':[((0,0),(.38,.98)),((.38,.98),(.64,.98)),((.64,.98),(1,0)),((.2,.37),(.8,.37))],
 'T':[((0,1),(1,1)),((.51,0),(.51,1))],
 'E':[((1,1),(0,1)),((0,1),(0,0)),((0,0),(1,0)),((0,.5),(.77,.5))],
 'L':[((0,1),(0,0)),((0,0),(1,0))],
 'N':[((0,0),(0,1)),((0,1),(1,0)),((1,0),(1,1))],
}

def gate():
    o=Part('IFR_AshGate')
    # Thick basalt quoins around an asymmetrical, blackened iron doorway;
    # every y/depth terminates before the fossil wall begins.
    silhouette=[(-1.61,.083),(-1.61,1.135),(-1.48,1.497),(-1.21,1.727),
                (1.13,1.727),(1.54,1.497),(1.649,1.19),(1.656,.083)]
    plate(o,silhouette,.258,.302,'Stone','Ink',.016)
    plate(o,[(-1.31,.255),(-1.31,1.263),(-1.06,1.514),(1.04,1.514),
             (1.315,1.292),(1.31,.255)],.256,.283,'Ink','Soot',.007)
    # Interior mortared stones and hot seams at the sides, not a generic tiled wall.
    ri=Random(66613)
    for s in (-1,1):
        for i in range(5):
            z=.329+i*.213; span=.164+ri.uniform(-.015,.010)
            xa=s*(1.343+.023*sin(i));xb=xa+s*span
            p=[(xa,z-.038),(xb-s*.012,z-.070),(xb+s*.013,z+.020),
               (xb,z+.157),(xa+s*.006,z+.133)]
            plate(o,p,-.176-ri.uniform(.0,.018),.146,'Basalt' if i%3==1 else 'Stone','Ink',.016)
        T(o,[(s*1.347,-.142,.310),(s*1.341,-.157,.405),(s*1.370,-.171,.492),
             (s*1.342,-.167,.531),(s*1.359,-.168,.650),(s*1.355,-.162,.726)],
             [.012,.017,.013,.012,.008,.002],'Heat',5)
        T(o,[(s*1.50,-.19,.751),(s*1.533,-.193,.818),(s*1.489,-.189,.895),(s*1.502,-.196,.96)],
             [.006,.010,.008,.003],'Heat',5)
    # Stepped angular head with a crown of steel braces and scorched ends.
    plate(o,[(-1.48,1.32),(-1.327,1.56),(-1.04,1.733),(1.006,1.733),(1.54,1.50),
             (1.382,1.324),(1.193,1.411),(.983,1.553),(-1.008,1.553),(-1.28,1.300)],
          -.188,.198,'Basalt','Soot',.027)
    plate(o,[(-1.251,1.377),(-1.08,1.550),(1.079,1.550),(1.295,1.425),(1.23,1.355),
             (1.074,1.459),(-1.021,1.459),(-1.192,1.313)],-.226,.13,'Iron','Ink',.013)
    # Hanging stamped enamel plaque shares typography/colours with the dispatcher.
    plate(o,[(-.74,1.408),(-.78,1.486),(-.70,1.628),(.64,1.628),(.75,1.487),(.705,1.408)],
          -.267,-.216,'Soot','Iron',.009)
    B(o,(-.012,-.279,1.525),(1.336,.020,.185),'Scale',.014)
    for i,k in enumerate('PODATELNA'):
        glyph(o,-.610+i*.140,1.476,.094,.093,-.294,BANK_FONT[k],'Paper')
    rivets(o,[(-.711,1.512),(.675,1.512)],-.297,.017,c='Forge')
    # Local baking and clinker at the upper fault: no all-over neon.
    T(o,[(-1.22,-.202,1.492),(-1.18,-.21,1.525),(-1.152,-.211,1.582),
         (-1.099,-.209,1.591),(-1.068,-.207,1.626)], [.01,.009,.012,.007,.002],'Heat',5)
    T(o,[(.912,-.208,1.630),(1.028,-.203,1.606),(1.083,-.207,1.581),(1.117,-.208,1.582)],
         [.003,.008,.009,.003],'Heat',5)
    # Visible cavity with bent gratings and orange lava seen behind them.
    B(o,(-.032,-.039,.053),(3.10,.527,.065),'Ink',.022)
    B(o,(-.049,-.055,.248),(3.142,.512,.077),'Iron',.026)
    B(o,(-1.115,-.069,.148),(.992,.468,.165),'Stone',.023)
    B(o,(1.390,-.009,.143),(.273,.459,.171),'Basalt',.024)
    B(o,(.294,.211,.158),(1.986,.081,.217),'Ink',.013)
    # Alternating molten current and crust, not a flat glowing window.
    z=lambda y:.105+(y+.248)*.36
    flow(o,[(-.672,-.06,.29),(-.48,-.043,.31),(-.16,-.042,.32),
            (.21,-.055,.30),(.52,-.026,.33),(.85,-.055,.325),(1.25,-.056,.301)],z,'Heat',.019)
    flow(o,[(-.661,-.118,.08),(-.425,-.128,.104),(-.144,-.038,.133),(.068,-.031,.076),
            (.278,-.119,.100),(.411,-.127,.106),(.716,-.126,.077),(.964,-.047,.143),
            (1.248,-.022,.127)],lambda y:z(y)+.008,'Lava',.013)
    flow(o,[(-.572,-.104,.013),(-.443,-.112,.044),(-.122,-.012,.025),(.02,.015,.026),
            (.172,-.055,.022),(.293,-.136,.032),(.483,-.132,.032),(.7,-.093,.040),
            (.952,-.075,.046),(1.235,-.008,.034)],lambda y:z(y)+.017,'Spark',.010)
    for i in range(6):
        x=-.545+i*.272
        plate(o,[(x-.068,.108),(x-.014,.097),(x+.075,.190),(x+.061,.216),(x+.023,.225)],
              -.285,-.224,'Iron' if i%3!=2 else 'Forge','Ink',.012)
    rivets(o,[(i*.267-.52,.217) for i in range(6)],-.293,.013,c='Rim')
    # Raised straps and chain at the intake, not in the live route.
    B(o,(1.460,-.247,1.241),(.171,.125,.301),'Iron',.025)
    C(o,(1.460,-.280,1.298),.049,.051,'Rim',(0,1,0),10,.006)
    for i in range(5):
        link(o,(1.46-.016*i+.012*sin(i*1.4),-.241+.003*i,1.177-.130*i),
             .049,.081,.018,8 if i%2==0 else 69,'Iron' if i%2==0 else 'Scale')
    plate(o,[(-1.562,.270),(-1.423,.275),(-1.456,.381),(-1.543,.414)],-.284,-.204,'Rim','Ink',.008)
    return o

def return_bank():
    o=Part('IFR_ReturnBank')
    # Left door sealed, right bay unlocked with varied sloping returned dossiers.
    plate(o,[(-.428,0),(-.442,.944),(-.348,1.147),(.304,1.147),(.421,1.052),(.436,.005)],
          -.112,.195,'Scale','Ink',.028)
    plate(o,[(-.397,.070),(-.397,.959),(-.317,1.077),(.262,1.077),(.376,.961),(.382,.073)],
          -.151,-.099,'Iron','Ink',.016)
    B(o,(-.172,-.158,.540),(.389,.041,.813),'Soot',.012)
    B(o,(.225,-.155,.548),(.245,.039,.805),'Ink',.014)
    for i in range(3):
        z=.268+i*.234;x=-.179+.014*(i%2)
        d=.069 if i==0 else 0
        # Coarse recessed face and metal pull contrast at game distance.
        B(o,(x,-.184-d,z),(.370,.103,.188),'Rim' if i==1 else 'Iron',.020)
        B(o,(x,-.234-d,z-.009),(.311,.022,.142),'Scale',.015)
        B(o,(x+.067,-.244-d,z+.047),(.115,.015,.040),'Char',.005)
        B(o,(x+.075,-.255-d,z+.050),(.079,.009,.019),'Paper',.002)
        T(o,[(x-.072,-.239-d,z-.011),(x-.058,-.272-d,z-.034),
             (x+.040,-.272-d,z-.034),(x+.057,-.239-d,z-.011)],.012,'Rim',7)
        rivets(o,[(x-.138,z+.058),(x+.146,z-.062)],-.247-d,.010,c='Forge')
    for j in range(3):
        z=.226+j*.241
        B(o,(.224,-.170,z-.106),(.255,.255,.029),'Rim',.006)
        for i in range(3+j%2):
            c=['Char','Scale','Paper','Forge'][i%4]; x=.126+.055*i
            h=.116+.022*((i+j)%3); tilt=(i-1)*3+j*2
            B(o,(x,-.204-.016*sin(i),z-.089+h/2),(.043,.115,h),c,.008,2,rot('Y',tilt))
            if i%2==0:B(o,(x,-.270,z-.041+h/3),(.025,.010,.026),'Ink',.003,2,rot('Y',tilt))
    # Clasp and one scorched loose docket on the open lower drawer.
    face(o,[(-.291,.364),(-.172,.399),(-.031,.384),(-.007,.337),(-.109,.322),(-.213,.35)],
         -.258,-.207,'Char','Soot')
    B(o,(-.164,-.276,.364),(.092,.014,.025),'Paper',.002,2,rot('Y',-13))
    B(o,(.06,-.194,.539),(.048,.092,.872),'Ink',.011)
    B(o,(-.356,-.195,.998),(.096,.099,.206),'Scale',.016,2,rot('Y',-17))
    B(o,(.321,-.2,1.023),(.087,.099,.198),'Scale',.016,2,rot('Y',17))
    rivets(o,[(-.324,1.039),(.306,1.025),(-.382,.102),(.348,.102)],-.245,.015)
    B(o,(.005,-.133,1.137),(.347,.079,.13),'Soot',.014)
    B(o,(.005,-.173,1.14),(.250,.013,.056),'Char',.007)
    for i in range(4):B(o,(-.065+i*.042,-.183,1.142),(.020,.010,.027),'Ink',.003)
    return o

def window():
    o=Part('IFR_Window666')
    # Massive recessed intake: center dark mouth, pale return envelope,
    # angled gussets and casting seams, no shiny pickup silhouette.
    plate(o,[(-1.026,-.283),(-1.071,.024),(-.966,.133),(.758,.137),
             (.976,-.046),(.902,-.278)],-.164,.076,'Scale','Soot',.027)
    plate(o,[(-1.045,-.068),(-1.071,.038),(-1.009,.135),(.843,.138),
             (.981,.070),(.918,-.043)],-.206,.080,'Rim','Soot',.019)
    plate(o,[(-.963,-.258),(-.990,-.118),(-.935,-.046),(.426,-.048),
             (.403,-.080),(.284,-.239)],-.193,-.127,'Iron','Ink',.014)
    plate(o,[(-.908,-.214),(-.951,-.14),(-.904,-.093),(.011,-.1),
             (-.055,-.146),(-.049,-.201)],-.225,-.188,'Soot','Iron',.012)
    B(o,(-.459,-.237,-.181),(.682,.050,.036),'Forge',.010)
    plate(o,[(-.793,-.165),(-.810,-.140),(-.662,-.125),(-.630,-.151),
             (-.438,-.142),(-.458,-.101),(-.186,-.094),(-.145,-.143),(-.179,-.166)],
          -.258,-.225,'Char','Ink',.011)
    # An authored burned dossier fed across the intake lip.
    face(o,[(-.668,-.155),(-.690,-.103),(-.561,-.104),(-.557,-.111),
            (-.477,-.109),(-.488,-.152),(-.570,-.144)],-.270,-.253,'Paper','Char')
    B(o,(-.576,-.273,-.13),(.088,.007,.012),'Ink',.001)
    for x in (-.945,.44,.758):
        plate(o,[(x-.050,-.262),(x-.076,-.084),(x-.016,-.041),(x+.064,-.075),
                 (x+.049,-.235)],-.204,-.166,'Forge' if x>.7 else 'Scale','Ink',.010)
    rivets(o,[(-.985,.045),(-.783,-.211),(.348,-.146),(.785,.055),(.841,-.197),
              (-.89,-.267),(.538,-.249)],-.249,.013)
    # Thumb rest, speaker and muted minted cable echo the dispatcher, not a guide pin.
    B(o,(-.702,-.050,.170),(.277,.209,.072),'Soot',.020)
    B(o,(-.706,-.069,.212),(.226,.096,.039),'Iron',.016)
    for i in (-1,1):B(o,(-.707+i*.088,-.078,.221),(.046,.108,.053),'Mint',.015)
    T(o,[(-.602,-.099,.196),(-.521,-.107,.145),(-.445,-.144,.125),(-.431,-.185,.101)],
         [.014,.013,.012,.007],'Mint',6)
    # The long-suffering queue number. Broad amber segments; no UI action.
    first=len(o.v)
    plate(o,[(.495,.129),(.557,.413),(.718,.412),(.851,.099)],-.107,.174,'Iron','Soot',.026)
    B(o,(.651,-.012,.377),(.117,.246,.151),'Scale',.025)
    plate(o,[(.242,.367),(.224,.713),(.323,.839),(.894,.822),(.985,.730),
             (.986,.404),(.918,.365)],-.152,.185,'Iron','Soot',.027)
    plate(o,[(.300,.408),(.278,.708),(.357,.783),(.862,.768),(.930,.696),(.934,.435)],
          -.182,-.132,'Rim','Soot',.015)
    B(o,(.610,-.194,.590),(.593,.020,.275),'Soot',.019)
    for i in range(3):
        x=.358+i*.165
        glyph(o,x,.485,.127,.209,-.208,[SEG[k] for k in (0,2,3,4,5,6)],'Sign')
        if i<2:B(o,(x+.145,-.208,.588),(.008,.010,.218),'Scale',.001)
    rivets(o,[(.31,.436),(.915,.447),(.353,.744),(.887,.728)],-.212,.011)
    # Worn corner rim and bent number-stamp handle.
    B(o,(.881,-.095,.786),(.113,.079,.065),'Forge',.009,2,rot('Y',-19))
    for q in o.v[first:]:q.x-=.289 # keep the digits outside the right pier and chain
    return o

def parts():
    g,b,w=gate(),return_bank(),window()
    # Shape the east reveal inside the 9° stock camera’s stone pillar.
    # This profile is baked into the two source meshes; mounts remain at
    # positive unit scale. Do not stretch assets at runtime.
    reveal=4.18
    for o,origin_x in ((g,3.987),(w,4.688)):
        for p in o.v:
            dx=p.x+origin_x-reveal
            if dx>0:p.x-=dx*.315
    return [g,b,w]

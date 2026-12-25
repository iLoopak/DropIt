"""DropIt · matte enamel and mineral relief, reusable full-volume dominant props."""
from random import Random
from math import cos,sin,pi
from meshkit import Part, V, rot

# Existing art language: honey veneer, chalk, putty, petrol fabric. Deeper,
# change hue by material rather than paint the same silhouettes a different tint.
PAINT={
 'Oat':'#D7CCAF','Wood':'#AA8564','Grain':'#806751','Steel':'#627A7B','Ink':'#323A42',
 'Petrol':'#4E7779','Seam':'#AAC1AF','Sage':'#789082','Felt':'#667276','Paper':'#E3D8B9',
 'Glass':'#3E606B','Amber':'#D5A867','Bed':'#768E94','Duvet':'#BCBAB6','Cloth':'#DDD0B3',
 'Rust':'#AA745D','Tawny':'#C39B76','Peach':'#B78A73','Earth':'#796252','Umber':'#4A3835',
 'Bark':'#785443','BarkLight':'#A17456','Soil':'#90745D','Clay':'#A98B73','Moss':'#737956',
 'Bone':'#D6BA93','BoneDark':'#A38B70','BoneTip':'#E2CBA5','Agate':'#84AEB0','AgateDull':'#61888D',
 'Ice':'#B2C4B8','Cave':'#596677','CaveRim':'#7D828B','Basalt':'#504450','Violet':'#6D5869',
 'Obsidian':'#393644','Speckle':'#996C70','Coal':'#33323B','Mineral':'#756781','Ash':'#8A7681',
 'HotEdge':'#BB7259','Cinder':'#755853','Sulfur':'#BD9371'
}
METAL={'Steel','Ink','Glass','Felt'}
SMOOTH={'Wood':.31,'Petrol':.27,'Steel':.34,'Glass':.37,'Agate':.41,'Ice':.37,'Obsidian':.29,'Mineral':.29,'BoneTip':.24}

def B(o,p,s,c,b=.021,n=2,Rt=None):o.box(p,s,'DV'+c,b,n,Rt)
def C(o,p,r,l,c,d=(0,0,1),n=14,b=.012,rt=None):o.cyl(p,r,l,'DV'+c,d,n,b,rt)
def R(o,a,b,r,c,rb=None,n=9):o.rod(a,b,r,'DV'+c,n,rb,.004)
def T(o,ps,rs,c,n=10):o.tube(ps,rs,'DV'+c,n)
def S(o,p,r,c,n=14,k=7,Rt=None):o.ball(p,r,'DV'+c,n,k,Rt)
def P(o,rim,z,c,depth=.014):o.poly(rim,-z-depth*.5,-z+depth*.5,'DV'+c,R=rot('X',90))

def pad(o,p,size,col,angle=0,roll=0,squash=.64,n=24,k=12):
    """Puffy superellipse with asymmetric piping, not repeated box seats."""
    def pwr(v,s):return (1 if v>=0 else -1)*abs(v)**s
    p=list(p);a,b,c=(v*.5 for v in size)
    verts=[(0,0,-c)];faces=[]
    for i in range(1,k):
        lat=pi*(i/k-.5);r=pwr(cos(lat),squash)
        z=c*pwr(sin(lat),squash)
        for j in range(n):
            u=2*pi*j/n
            x=a*r*pwr(cos(u),squash);y=b*r*pwr(sin(u),squash)
            bulge=(1-abs(sin(lat)))*sin(u*3+lat)*.022
            verts.append((x*(1+bulge),y*(1-bulge*.7),z+(x/a)*c*.10*(r**3)))
    top=len(verts); verts.append((0,0,c))
    for j in range(n):
        t=(j+1)%n;faces.extend([(0,t+1,j+1),(top,top-n+j,top-n+t)])
        for i in range(k-2):faces.append((i*n+1+j,i*n+1+t,(i+1)*n+1+t,(i+1)*n+1+j))
    o.add(p,verts,faces,'DV'+col,rot('Z',angle)@rot('Y',roll))


def top(o,rim,y,depth,a='Wood',b='Grain'):
    """Genuine shaped sheet with a bevel, extruded edge and different underside."""
    n=len(rim);v=[];f=[];m=[]
    for h,s in ((y-depth,.952),(y-depth*.73,1),(y-depth*.24,1),(y,.966)):
        v.extend((x*s,z*s,h) for x,z in rim)
    for i in range(3):
        for k in range(n):
            j=(k+1)%n; f.append((i*n+k,i*n+j,(i+1)*n+j,(i+1)*n+k));m.append('DV'+(b if i<2 else a))
    f.extend([tuple(reversed(range(n))),tuple(range(3*n,4*n))]);m.extend(['DV'+b,'DV'+a]);o.add((0,0,0),v,f,m)


def task_lamp(o,x,z,y,p='Oat'):
    B(o,(x,z,y+.036),(.289,.260,.075),'Ink',.030,3)
    T(o,[(x,z,y+.07),(x+.012,z+.039,y+.213),(x-.058,z+.102,y+.485),(x-.15,z+.06,y+.656)],
      [.022,.022,.018,.016],'Steel',9)
    C(o,(x-.154,z+.039,y+.631),.116,.114,p,(.23,.09,1),n=23,b=.009,rt=.071)
    C(o,(x-.176,z+.031,y+.566),.085,.021,'Amber',(.23,.09,1),n=22,b=.003)


def office():
    o=Part('DV_OfficeIsland')
    outline=[(-1.43,-.338),(-1.31,-.479),(-1.045,-.552),(-.39,-.576),(.08,-.493),(.265,-.369),
       (.635,-.333),(1.095,-.466),(1.399,-.388),(1.47,-.213),(1.384,.088),(1.238,.323),
       (.995,.491),(.58,.536),(.175,.505),(-.061,.446),(-.631,.414),(-1.084,.427),(-1.321,.29),(-1.43,.123)]
    top(o,outline,1.08,.121)
    for s,xx in ((-1,-1.05),(1,1.0)):
        for z in (-.26,.27):
            R(o,(xx+s*.035,z,-.006),(xx-s*.055,z*.80,1.03),.047,'Felt',.036,n=13)
            C(o,(xx+s*.037,z,.021),.065,.044,'Ink',n=14,b=.011)
        R(o,(xx-s*.02,-.26,.36),(xx-s*.02,.27,.39),.035,'Steel',.035)
    B(o,(-.823,.158,.743),(.68,.569,.531),'Petrol',.062,3,Rt=rot('Z',-4))
    for i in range(3):
        y=.581+i*.159
        B(o,(-.813,-.145,y),(.586,.056,.127),'Sage',.025,2,Rt=rot('Z',-4))
        B(o,(-.79,-.193,y+.026),(.228,.042,.022),'Ink',.007,2,Rt=rot('Z',-4))
    for x,z,w,h,yaw in ((-.58,.19,.85,.58,-11),(.236,.252,.662,.462,14)):
        B(o,(x,z,1.128),(.341,.238,.077),'Ink',.026,3,Rt=rot('Z',yaw))
        R(o,(x,z,1.16),(x-.037,z+.041,1.47),.039,'Felt',.046,n=13)
        B(o,(x-.037,z+.049,1.61),(w,.136,h),'Ink',.057,3,Rt=rot('Z',yaw))
        B(o,(x-.045,z-.028,1.611),(w*.861,.035,h*.819),'Glass',.026,3,Rt=rot('Z',yaw))
        for i in range(3):
            B(o,(x-.101,z-.056,1.53+i*.055),(w*(.46-.069*i),.008,.015),'Seam' if i==0 else 'Petrol',.003,Rt=rot('Z',yaw))
    B(o,(-.19,-.252,1.104),(.72,.214,.054),'Ink',.022,3,Rt=rot('Z',6))
    for j in range(3):B(o,(-.19,-.303+.058*j,1.132),(.61,.021,.009),'Felt',.002,Rt=rot('Z',6))
    S(o,(.501,-.229,1.125),(.083,.121,.046),'Steel',15,8,Rt=rot('Z',-13))
    task_lamp(o,.954,.131,1.083,'Oat')
    C(o,(.677,.123,1.21),.074,.243,'Paper',n=19,b=.017)
    C(o,(.677,.123,1.339),.058,.012,'Grain',n=19,b=.003)
    T(o,[(.20,.406,1.46),(.15,.435,1.15),(.087,.442,.94),(-.326,.371,.888),(-.81,.393,.946)],.018,'Ink',8)
    # Its low front corner is a deliberately different silhouette from a dining table.
    return o


def hotel():
    o=Part('DV_HotelNiche')
    rim=[(-1.28,-.282),(-1.20,-.473),(-.945,-.527),(.68,-.509),(1.10,-.394),(1.173,-.207),
         (1.107,.203),(.888,.375),(-.79,.402),(-1.146,.338),(-1.283,.174)]
    top(o,rim,.481,.229,'Grain','Ink')
    for x in (-1.011,.888):
        for z in (-.28,.287):C(o,(x,z,.130),.075,.26,'Grain',(.062,0,1),n=15,b=.012,rt=.05)
    pad(o,(-.068,-.042,.565),(2.28,.899,.225),'Bed',1,-1,squash=.72)
    # Headboard is a tapered wing with visible ribs, offset from the bed's own axis.
    panel=[(-1.174,.413),(-1.233,.832),(-1.247,1.514),(-1.126,1.893),(-.801,2.025),(-.327,2.049),
           (.124,1.978),(.491,1.832),(.685,1.570),(.798,1.24),(.875,.449)]
    P(o,panel,.347,'Grain',.159)
    for i in range(8):
        x=-1.047+.213*i;y=.986+.048*sin(i*.91)
        pad(o,(x,.254,y),(.238,.174,1.67-.08*i+.12*sin(i)), 'Petrol' if i%3 else 'Sage',0,2.5*sin(i*.61),.65,n=17,k=10)
    pad(o,(-.493,-.019,.794),(.828,.529,.267),'Duvet',-6,9,.54)
    pad(o,(.339,-.094,.752),(.725,.533,.215),'Oat',11,-5,.56)
    pad(o,(.668,-.426,.682),(.624,.240,.101),'Cloth',17,1,.60)
    for j in range(3):
        B(o,(.694,-.49+.043*j,.725),(.47,.012,.014),'Sage',.004,2,Rt=rot('Z',16))
    # Bedside cantilever and broad contrasting shade: recognizable hotel vignette.
    for x in (1.14,1.47):R(o,(x,.17,.002),(x-.015,.167,.718),.035,'Steel',.035,n=13)
    B(o,(1.292,.171,.735),(.552,.542,.127),'Wood',.088,3,Rt=rot('Z',-7))
    C(o,(1.296,.167,.829),.137,.061,'Ink',n=21,b=.018)
    R(o,(1.298,.169,.833),(1.29,.165,1.511),.035,'Felt',.029,n=13)
    o.revolve((1.29,.168,1.56),[(.211,-.151),(.212,-.129),(.138,.133),(.139,.15)],'DVOat',24)
    C(o,(1.293,.165,1.42),.182,.018,'Amber',n=24,b=.003)
    return o


def home():
    o=Part('DV_HomeChaise')
    # Angular floor footprint, separate bumper and asymmetrical chaise extension.
    rim=[(-1.409,-.22),(-1.29,-.527),(-.985,-.579),(-.110,-.437),(.158,-.529),(.61,-.627),(.995,-.596),
         (1.306,-.369),(1.398,-.121),(1.305,.23),(1.047,.368),(.558,.426),(-.153,.372),(-1.136,.398),(-1.362,.23)]
    top(o,rim,.438,.233,'Grain','Ink')
    for x,z,yaw in ((-1.11,-.291,-1),(-1.10,.195,3),(.94,-.381,2),(1.1,.204,-1)):
        R(o,(x,yaw*.022+z,0),(x-.042*z,z,.244),.038,'Grain',.029,n=12)
    pad(o,(-.631,-.102,.457),(1.346,.781,.253),'Rust',-7,1,.64)
    pad(o,(.693,-.168,.493),(1.220,.888,.309),'Peach',13,-3,.58)
    pad(o,(-1.105,.171,1.054),(.547,.397,1.28),'Rust',-10,12,.64)
    pad(o,(-.598,.231,1.086),(1.08,.409,1.197),'Rust',-8,5,.59)
    pad(o,(.337,.236,.974),(1.05,.435,.966),'Tawny',12,9,.62)
    pad(o,(-.99,-.119,.762),(.361,.735,.399),'Tawny',-8,3,.62)
    pad(o,(.938,-.294,.700),(.581,.563,.216),'Sage',18,-12,.57)
    pad(o,(-.496,.136,1.062),(.548,.208,.491),'Cloth',-13,17,.62)
    # Handled cup/table and receding scarf strip sell a lived-in home at game distance.
    for x in (1.18,1.52):R(o,(x,.233,.001),(x-.038,.288,.427),.041,'Grain',.031,n=11)
    C(o,(1.383,.256,.452),.251,.116,'Wood',n=31,b=.031)
    B(o,(1.321,.220,.536),(.22,.241,.077),'Sage',.017,2,Rt=rot('Z',14))
    B(o,(1.327,.174,.555),(.182,.072,.011),'Cloth',.003,Rt=rot('Z',14))
    C(o,(1.481,.342,.572),.074,.16,'Oat',n=19,b=.012)
    T(o,[(1.541,.347,.623),(1.601,.343,.605),(1.606,.343,.567),(1.550,.347,.548)],.018,'Oat',10)
    return o


def rock(o,p,size,seed,palette,lean=0,points=8):
    r=Random(seed);n=points;x,y,z=size
    levels=((-z*.50,.69),(-z*.31,.95),(z*.055,1),(z*.47,.52))
    v=[];f=[];m=[]
    for row,(h,k) in enumerate(levels):
        for i in range(n):
            t=i*2*pi/n+.075*row
            noise=r.uniform(.79,1.07)
            v.append((x*.50*k*noise*cos(t)+lean*row/3,y*.50*k*noise*sin(t),h+r.uniform(-.067,.067)*z))
    for j in range(len(levels)-1):
        for i in range(n):
            q=(i+1)%n;a=j*n+i;b=j*n+q;c=(j+1)*n+i;d=(j+1)*n+q
            f+=((a,b,c),(b,d,c));m += ['DV'+palette[min(j,len(palette)-1)]]*2
    f.extend((tuple(reversed(range(n))),tuple(range((len(levels)-1)*n,len(levels)*n))))
    m.extend(('DV'+palette[0],'DV'+palette[-1]))
    o.add(p,v,f,m)


def roots():
    o=Part('DV_RootUndercut')
    rock(o,(-.648,.053,.313),(1.68,.78,.681),815,('Umber','Earth','Soil'),lean=.102,points=11)
    rock(o,(.809,.021,.217),(1.36,.91,.486),820,('Umber','Earth','Soil'),lean=-.080,points=10)
    points=[(-1.267,.1,.047),(-1.014,-.028,.393),(-.697,-.018,.739),(-.317,.041,1.094),
            (-.17,.142,1.544),(-.262,.187,1.941),(-.526,.223,2.379)]
    T(o,points,[(.22,.28),(.209,.219),(.164,.201),(.138,.156),(.117,.149),(.104,.126),(.069,.10)],'Bark',14)
    T(o,[(-1.371,-.109,.088),(-1.111,-.165,.414),(-.75,-.175,.735),(-.403,-.094,1.162),
         (-.287,.017,1.636),(-.329,.056,1.982)],[.035,.037,.027,.014,.025,.014],'BarkLight',8)
    T(o,[points[4],(.172,.027,1.393),(.603,-.061,1.175),(.889,-.112,.643),(1.079,-.139,.172),(1.315,-.161,.056)],
        [.116,.093,.092,.057,.032,.011],'BarkLight',11)
    for i,(x,y,z) in enumerate(points[1:5]):
        t=(-1)**i
        T(o,[(x,y,z),(x+t*.279,y-.092,z-.122),(x+t*.439,y-.101,z-.334),(x+t*.64,y+.12,z-.56)],
            [.057-i*.004,.049-i*.004,.028,.007],'Umber',8)
    # Layered bark folds at the main fork, with a round knot and organic
    # relief crossing the base instead of one flat plank against the wall.
    T(o,[(-1.06,-.154,.128),(-.841,-.160,.376),(-.524,-.103,.676),(-.217,-.073,1.083),
         (-.126,-.002,1.489),(-.146,.017,1.751),(-.191,.046,1.964)],
        [.043,.040,.034,.027,.023,.019,.011],'BarkLight',8)
    T(o,[(-.932,.096,.014),(-.812,-.224,.162),(-.443,-.242,.225),(-.118,-.156,.194),
       (.263,-.112,.119),(.574,-.018,.034)],[.108,.104,.082,.061,.041,.013],'Bark',10)
    S(o,(-.257,-.077,1.128),(.094,.047,.16),'Umber',15,8,Rt=rot('Y',17))
    S(o,(-.225,-.116,1.172),(.050,.021,.081),'Bark',14,7,Rt=rot('Y',13))
    for k in range(7):
        x=-.493+.12*k;y=-.13+.024*sin(k);z=.07+.038*sin(k*1.1)
        rock(o,(x,y,z),(.23,.227,.232),22+k,('Umber','Earth','Moss'),points=6)
    return o


def fossil():
    o=Part('DV_FossilSkull')
    # Separate genuine skull vault, both cheeks, upper rostrum, and both
    # mandibles. The orbit and open mouth remain holes from side and 3/4.
    S(o,(-.703,.060,1.570),(.603,.457,.502),'Bone',27,15,Rt=rot('Y',-15))
    S(o,(-.855,.055,1.299),(.440,.402,.292),'BoneDark',22,12,Rt=rot('Y',12))
    T(o,[(-.609,.062,1.916),(-.331,.068,1.905),(.002,.059,1.805),(.353,.076,1.676),
         (.763,.135,1.554),(1.161,.152,1.472),(1.392,.163,1.354)],
        [(.204,.216),(.212,.202),(.198,.149),(.177,.133),(.149,.113),(.127,.095),(.076,.070)],'Bone',16)
    for s in (-1,1):
        dz=s*.228
        cheek=[(-.861,dz,1.429),(-.619,dz+s*.026,1.284),(-.369,dz+s*.068,1.248),(-.172,dz+s*.094,1.266),
               (.104,dz+s*.067,1.341),(.501,dz+s*.007,1.322),(.937,dz-s*.060,1.298),(1.363,dz-s*.109,1.29)]
        T(o,cheek,[.159,.126,.112,.098,.096,.088,.079,.065],'BoneDark',13)
        T(o,[(-.612,dz,1.819),(-.371,dz+s*.094,1.917),(-.131,dz+s*.126,1.853),(.088,dz+s*.092,1.719),
             (.086,dz+s*.101,1.569),(-.064,dz+s*.101,1.404),(-.172,dz+s*.094,1.266)],
             [.105,.107,.079,.071,.070,.078,.073],'BoneTip',12)
        # Distinct lower jaw: receding from the upper teeth, not a cut plane.
        jaw=[(-.865,dz,1.338),(-.668,dz+s*.072,1.024),(-.347,dz+s*.095,.781),(-.008,dz+s*.119,.716),
             (.331,dz+s*.097,.749),(.759,dz+s*.018,.841),(1.046,dz-s*.024,.914),(1.277,dz-s*.08,1.016)]
        T(o,jaw,[.131,.117,.127,.108,.103,.086,.080,.062],'Bone',12)
        for k in range(8):
            x=.207+k*.143;h=1.293-.003*k+.028*sin(k*.7);z=dz+s*(.08-.015*k)
            root=.043 if k<5 else .030
            T(o,[(x,z,h),(x+.013,z+s*.014,h-.097),(x-.023,z+s*.010,h-.182+.006*k)],
                [root,root*.57,.006],'BoneTip',10)
        for k in range(6):
            x=.09+k*.169;h=.714+k*.046;z=dz+s*(.10-.014*k)
            T(o,[(x,z,h),(x-.004,z,h+.085),(x-.043,z+s*.009,h+.152)], [.034,.019,.005],'BoneTip',9)
    S(o,(1.306,.127,1.379),(.251,.257,.153),'Bone',18,10,Rt=rot('Y',21))
    # Silt plinth and socket support are base details, not a plane masking the profile.
    rock(o,(-.647,.182,.251),(1.084,.768,.532),54,('Umber','Earth','Soil'),lean=.102)
    rock(o,(.284,.186,.157),(1.096,.645,.327),57,('Umber','Earth','Clay'),lean=-.079)
    T(o,[(-.745,.080,.262),(-.678,.073,.624),(-.655,.076,.967)],[.125,.099,.063],'BoneDark',12)
    return o


def crystal(o,base,dx,ht,r,group):
    x,y,z=base;p=(x+dx,y+.074*sin(dx*6),z)
    o.revolve(p,[(r*.88,.007),(r,ht*.155),(r*.91,ht*.72),(r*.73,ht*.85),(r*.094,ht)],
        ['DVAgateDull','DVAgate','DVIce' if group%3 else 'DVAgateDull','DVIce'],n=5+(group%2),
        d=(dx*.52,-.092,ht),ph=.23*group)


def geode():
    o=Part('DV_GeodeFins')
    # Two positions can exchange the whole open mineral silhouette. Tiny crystals
    # buried between large shards never line the player corridor with a false cue.
    for i,(x,y,z,w,dp,h,hue) in enumerate(((-1.025,.105,.478,.741,.662,.972,'CaveRim'),
                  (-.638,.215,.318,.751,.635,.679,'Cave'),(.621,.174,.420,1.045,.771,.912,'CaveRim'),
                  (.983,.131,.575,.670,.717,1.224,'Mineral'),(.216,.220,.184,.733,.778,.422,'CaveRim'))):
        rock(o,(x,y,z),(w,dp,h),218+i*31,('Obsidian','Cave',hue),lean=x*.245,points=10+i%3)
    for i,(dx,h,r) in enumerate(((-.632,.479,.106),(-.377,.748,.179),(-.115,1.143,.190),
            (.122,.823,.151),(.297,1.525,.265),(.505,.934,.172),(.713,.542,.107))):
        crystal(o,(0,-.077,.270),dx,h,r,i)
    for i,(x,y) in enumerate(((-1.182,-.132),(-.902,-.233),(.719,-.201),(1.175,-.109))):
        rock(o,(x,y,.098),(.347,.329,.234),915+i,('Obsidian','Cave','CaveRim'),points=7)
    return o


def basalt():
    o=Part('DV_BasaltFan')
    for i,(x,y,h,r,lean) in enumerate(((-1.077,.12,1.22,.392,-.278),(-.721,.012,1.869,.462,-.414),
                      (-.312,.085,2.64,.498,-.155),(.127,.184,2.284,.412,.292),(.555,.134,1.74,.359,.295),(.923,.062,1.316,.371,.273))):
        rock(o,(x,y,h*.485),(r*1.77,.628+.12*sin(i),h),615+i*471,
             ('Obsidian','Basalt','Mineral' if i%3==0 else 'Violet'),lean=lean,points=6+(i%2))
        # Mineral cap cuts are geometry, not emissive tape on a repeated rim.
        if i%2==0:
            h1=h*.816
            T(o,[(x+lean*.71,y-.307,h1),(x+lean*.81+.131,y-.313,h1-.143),
                 (x+lean*.64+.239,y-.305,h1-.239)],[.027,.023,.009],'Speckle',8)
    rock(o,(-.441,.012,.149),(1.64,.695,.324),648,('Coal','Basalt','Violet'),lean=-.08,points=9)
    rock(o,(.65,.046,.179),(1.41,.577,.378),655,('Coal','Basalt','Ash'),lean=.12,points=9)
    return o


def pumice():
    o=Part('DV_PumiceCliff')
    # A bridge-shaped clinker block with real void below the arch.
    for i,p in enumerate(((-.974,.088,.49,.79,.625,.97),(-.778,.187,.984,.67,.611,.941),
        (-.516,.044,1.508,.721,.651,.823),(-.161,.084,1.906,.825,.604,.51),
        (.242,.111,1.894,.865,.603,.537),(.607,.049,1.594,.691,.627,.76),
        (.876,.117,1.098,.691,.663,.894),(1.119,.088,.592,.741,.733,1.213))):
        x,y,h,w,z,k=p
        rock(o,(x,y,h),(w,z,k),54+i*113,('Basalt','Violet','Ash' if i%3==0 else 'Cinder'),lean=.086*sin(i*1.6),points=11)
    # A continuous rough spine bridges the facets. The centre remains a true
    # opening, but individually chunked cliff blocks no longer look suspended.
    arc=[(-1.015,.227,.259),(-.903,.194,.613),(-.721,.145,1.129),(-.530,.186,1.515),
         (-.282,.204,1.740),(.047,.208,1.814),(.387,.185,1.748),(.674,.141,1.442),
         (.839,.192,1.038),(.945,.211,.655),(1.095,.187,.251)]
    o.tube(arc,[(.315,.266),(.312,.291),(.306,.275),(.284,.242),(.276,.246),(.28,.225),
         (.279,.236),(.284,.273),(.303,.278),(.324,.281),(.318,.28)],
         ['DVCoal','DVCinder','DVViolet','DVViolet','DVAsh','DVAsh','DVViolet','DVCinder','DVBasalt','DVCoal'],11)
    for i,(x,y,z) in enumerate(arc[1:-1:2]):
        rock(o,(x,y-.122,z-.018),(.274,.166,.231),760+i,('Cinder','Mineral','Speckle'),lean=.030,points=7)
    for j in range(3):
        x=-.91+j*.89;y=-.191-.025*j
        rock(o,(x,y,.207),(.611,.596,.471),346+j,('Coal','Cinder','Speckle'),lean=.031*sin(j),points=8)
    return o


def lava():
    o=Part('DV_LavaSlot')
    # Two independent banks; absolutely no vertex/face crosses the empty
    # centre. Later VFX can occupy a separately authored matte lava trough.
    for s in (-1,1):
        for i,(cx,y,h,size,dy) in enumerate(((.799,-.053,.416,.665,.824),(1.092,.131,.681,.599,.692),
            (1.294,.109,1.08,.529,.521),(.694,.126,.265,.527,.616),(.911,.03,.934,.447,.489))):
            x=s*(cx+.045*sin(i));
            if i==3:x=s*.829
            rock(o,(x,y,h*.55),(size,dy,h),631+i*26+(0 if s<0 else 124),('Coal','Basalt','Cinder' if i%2==0 else 'Ash'),lean=s*.099,points=9)
        for j in range(4):
            x=s*(.630+j*.142);y=-.087+.044*sin(j);h=.095+.046*j
            rock(o,(x,y,h),(.195,.161,.182),558+j*11,('Obsidian','Cinder','HotEdge' if j%2==0 else 'Sulfur'),lean=s*.029,points=7)
        T(o,[(s*.556,.003,.121),(s*.598,.122,.157),(s*.699,.231,.241),(s*.791,.269,.292)],
            [.020,.036,.027,.012],'HotEdge',8)
    return o


def build_parts():return [office(),hotel(),home(),roots(),fossil(),geode(),basalt(),pumice(),lava()]

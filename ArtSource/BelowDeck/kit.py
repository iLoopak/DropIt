"""Original DROP IT! underground mesh kit. Blender coordinates (X, depth, height)."""
from math import cos, sin, pi
from meshkit import Part, V, rot

# Matte scale-model materials: warm gray mineral, petrol infrastructure and amber
# parking wear; archive shifts to paper, olive cabinet enamel and oxide red.
SWATCH={
 'Mineral':'#85847A','Wall':'#6D726D','Lower':'#58666A','Putty':'#A1977F',
 'Shadow':'#2C3437','Graphite':'#333D40','Steel':'#657C7E','Petrol':'#437B7E',
 'Light':'#F0E7BC','Ivory':'#D7D0AD','Yellow':'#D8AE56','DullYellow':'#9D8454',
 'Red':'#A45D4C','Rust':'#824C3C','Copper':'#AE7354','Archive':'#727969',
 'Olive':'#67766A','OliveLight':'#879584','Card':'#AC825D','CardLight':'#C09A71',
 'Paper':'#D5C9A6','Filed':'#A59A80','Ink':'#43443C','Indigo':'#486471',
 'Glass':'#354B51','Lens':'#CDCDAC','Black':'#262B2B','Tire':'#333735',
 'Vehicle':'#AFB2A0','VehicleTrim':'#54665F','Egg':'#A1BAC1',
 'ArchiveMetal':'#515E57','Crack':'#4F4A40','Grout':'#626760','Fern':'#6C8A88'
}
METAL={'Steel','Petrol','Copper','Olive','OliveLight','ArchiveMetal','Vehicle','VehicleTrim','Graphite'}
SMOOTH={'Steel':.35,'Glass':.39,'Petrol':.37,'Vehicle':.49,'Olive':.32,'Lens':.38,'Tire':.16,'Black':.17,'Card':.14,'Wall':.16,'Mineral':.18,'Light':.32,'Yellow':.24}

def B(o,p,s,c,b=.025,n=2,R=None):o.box(p,s,'UG'+c,b,n,R)
def C(o,p,r,length,c,d=(0,0,1),n=14,b=.012):o.cyl(p,r,length,'UG'+c,d,n,b)
def R(o,a,b,r,c,n=12):o.rod(a,b,r,'UG'+c,n,edge=.005)
def T(o,ps,rs,c,n=10):o.tube(ps,rs,'UG'+c,n)

def polyface(o,rim,p,d,sz,col):
    a,b=p;r=[(a+x*sz,b+y*sz) for x,y in rim]
    o.poly(r,-d-.009,-d+.009,'UG'+col,R=rot('X',90))

ARROWS=[(-.47,.07),(.06,.07),(.06,.24),(.48,0),(.06,-.24),(.06,-.07),(-.47,-.07)]
DOWN=[(-.35,.17),(0,-.015),(.35,.17),(.35,-.02),(0,-.21),(-.35,-.02)]

FONT={
 'A':['01110','11011','10001','10001','11111','10001','10001'],
 'E':['11111','10000','10000','11110','10000','10000','11111'],
 'G':['01111','10000','10000','10111','10001','10001','01111'],
 'I':['111','010','010','010','010','010','111'],
 'K':['10001','10010','10100','11000','10100','10010','10001'],
 'L':['10000','10000','10000','10000','10000','10000','11111'],
 'N':['10001','11001','11001','10101','10011','10011','10001'],
 'O':['01110','10001','10001','10001','10001','10001','01110'],
 'P':['11110','10001','10001','11110','10000','10000','10000'],
 'R':['11110','10001','10001','11110','10100','10010','10001'],
 'S':['01111','10000','10000','01110','00001','00001','11110'],
 'Y':['10001','10001','01010','00100','00100','00100','00100'],
 'V':['10001','10001','10001','10001','10001','01010','00100'],
 'Z':['11111','00001','00010','00100','01000','10000','11111'],
 '0':['01110','10001','10011','10101','11001','10001','01110'],
 '1':['00100','01100','00100','00100','00100','00100','01110'],
 '2':['01110','10001','00001','00010','00100','01000','11111'],
 '3':['11110','00001','00001','01110','00001','00001','11110'],
 '4':['00010','00110','01010','10010','11111','00010','00010'],
 '7':['11111','00001','00010','00100','01000','01000','01000'],
 ' ':['000']*7,'-':['000','000','000','111','000','000','000']
}

def stencil(o,text,center,z,h,unit,color='Ink'):
    widths=[len(FONT.get({'Á':'A','Ž':'Z'}.get(c,c))[0]) for c in text]
    left=center-(sum(widths)+len(text)-1)*unit/2
    for c,w in zip(text,widths):
        rows=FONT[{'Á':'A','Ž':'Z'}.get(c,c)]
        for ri,row in enumerate(rows):
            x=0
            while x<len(row):
                if row[x]=='0':x+=1;continue
                start=x
                while x<len(row) and row[x]=='1':x+=1
                B(o,(left+(start+x)*unit/2,z,h+(3-ri)*unit),((x-start)*unit*.95,.009,unit*.85),color,0)
        if c=='Á':B(o,(left+2.7*unit,z,h+4.65*unit),(2.35*unit,.009,.68*unit),color,0,R=rot('Y',-35))
        if c=='Ž':
            for i,a in ((1.65,-35),(2.65,35)):
                B(o,(left+i*unit,z,h+4.65*unit),(1.72*unit,.009,.63*unit),color,0,R=rot('Y',a))
        left+=(w+1)*unit


def shell(archive=False):
    o=Part('UG_ArchiveShell' if archive else 'UG_GarageShell')
    # Common raw reveal reveals the same 12m wide slicing convention above/below.
    B(o,(0,2.733,2.675),(12,.234,5.35),'Wall' if not archive else 'Putty',.022)
    B(o,(0,2.525,.46),(11.57,.14,.92),'Lower' if not archive else 'Archive',.021)
    B(o,(0,2.44,.92),(11.57,.047,.061),'Steel' if not archive else 'OliveLight',.008)
    B(o,(0,2.53,5.125),(11.7,.274,.45),'Mineral',.027)
    for side in (-1,1):
        x=side*5.865
        B(o,(x,.75,2.675),(.27,4.2,5.35),'Mineral',.017)
        # At camera-facing cut reveal the sleeve concrete in warm blocks, not one flat dark wall.
        B(o,(side*5.862,-1.288,2.675),(.28,.11,5.33),'Putty',.013)
        B(o,(side*5.825,1.95,.36),(.12,1.19,.67),'Graphite',.02)
        for y in (.22,1.87,3.54,5.06):
            B(o,(side*5.705,2.245,y),(.1,.45,.04),'Grout',.006)
        for y in (.215,2.625,4.92):
            C(o,(side*5.78,-1.344,y),.030,.015,'Grout',(0,1,0),n=10,b=.002)
    # Panel lines at cast-back only: nothing in the Z>=1.15 furnishing move lanes.
    for x in (-5.10,-3.45,-1.72,0,1.72,3.45,5.1):
        for y in ((1.18,4.78) if not archive else (1.15,4.45)):
            C(o,(x,2.614,y),.021,.014,'Grout',(0,1,0),n=10,b=.002)
    if not archive:
        B(o,(0,2.61,1.47),(11.23,.019,.17),'DullYellow',.004)
        # Suggest horizontal cast joints, individually modeled, not a texture sheet.
        for y in (2.12,3.47,4.59):B(o,(0,2.612,y),(11.47,.022,.032),'Grout',.004)
    else:
        B(o,(0,2.609,.46),(11.6,.015,.069),'Ivory',.004)
        for x in (-4.65,-2.62,-.52,1.66,3.59,5.51):
            B(o,(x,2.612,3.05),(.027,.021,3.56),'Filed',.004)
        for y in (1.09,4.89):B(o,(0,2.597,y),(11.63,.022,.056),'Filed',.004)
    return o


def column():
    o=Part('UG_Column')
    B(o,(0,0,.13),(.67,.66,.26),'Graphite',.041)
    B(o,(0,0,2.682),(.51,.48,5.314),'Mineral',.031)
    B(o,(0,0,5.14),(.66,.62,.155),'Putty',.038)
    B(o,(0,-.251,.77),(.469,.057,.96),'Petrol',.025)
    for y in (.43,.87):
        B(o,(0,-.285,y),(.43,.025,.13),'Yellow',.012)
        B(o,(.105,-.30,y+.014),(.17,.010,.032),'DullYellow',.002,R=rot('Y',7))
    B(o,(0,-.25,2.48),(.34,.084,.62),'Shadow',.02)
    B(o,(0,-.30,2.48),(.29,.023,.55),'Ivory',.012)
    stencil(o,'P',0,-.320,2.48,.052,'Petrol')
    return o


def vent():
    o=Part('UG_Vent')
    B(o,(0,.02,0),(2.6,.34,.64),'Graphite',.065)
    B(o,(0,-.165,0),(2.46,.06,.49),'Steel',.029)
    B(o,(0,-.215,0),(2.23,.05,.374),'Black',.019)
    for i in range(-9,10):B(o,(i*.116,-.246,0),(.034,.12,.343),'Graphite',.008,R=rot('Z',19))
    for x in (-1.19,1.19):
        for h in (-.208,.208):C(o,(x,-.214,h),.025,.036,'Putty',(0,1,0),n=10,b=.005)
    return o


def conduit():
    o=Part('UG_Conduit')
    # Two radii and offset elbow shapes. Actual mesh bends, not angular cylinders that clip.
    for off,r,c in ((0,.079,'Petrol'),(.21,.045,'Rust')):
        ps=[(-2.87,.02,0+off),(-2.58,.02,0+off),(-2.42,.02,.03+off),(-2.28,.02,.14+off),(-2.15,.02,.20+off),(1.67,.02,.20+off),(1.82,.02,.173+off),(1.97,.02,.045+off),(2.10,.02,-.015+off),(2.82,.02,-.015+off)]
        T(o,ps,r,c,12)
        for x in (-1.83,-.47,.93,1.57):C(o,(x,.02,.20+off),r+.028,.123,'Steel',(1,0,0),n=14,b=.008)
    for x in (-2.62,-.96,.84,2.46):
        B(o,(x,.11,.14),(.104,.25,.51),'Graphite',.018)
        for h in (-.04,.34): C(o,(x,-.026,h),.027,.023,'Putty',(0,1,0),n=10,b=.003)
    C(o,(-.59,-.068,.43),.111,.079,'Steel',(0,1,0),n=19,b=.016)
    C(o,(-.59,-.125,.43),.087,.026,'Ivory',(0,1,0),n=20,b=.009)
    B(o,(-.584,-.143,.448),(.018,.012,.091),'Rust',.006,R=rot('Y',-23))
    return o


def door(archive=False):
    o=Part('UG_ArchiveDoor' if archive else 'UG_ServiceDoor')
    B(o,(0,.06,1.52),(1.92,.22,3.04),'Shadow',.06)
    B(o,(0,-.076,1.47),(1.64,.15,2.94),'Steel',.052)
    B(o,(0,-.161,1.45),(1.46,.075,2.83),'OliveLight' if archive else 'Petrol',.047)
    B(o,(0,-.211,.25),(1.42,.033,.38),'Graphite',.023)
    B(o,(-.025,-.205,1.96),(.84,.043,.48),'Shadow',.044)
    B(o,(-.025,-.233,1.97),(.70,.022,.35),'Glass',.03)
    for x in (-.227,-.03,.168):B(o,(x,-.247,1.969),(.019,.011,.323),'Steel',.002)
    B(o,(.491,-.25,1.20),(.14,.07,.29),'Mineral',.027)
    B(o,(.429,-.298,1.188),(.221,.055,.063),'Steel',.021)
    for h in (.40,1.46,2.56):C(o,(-.754,-.185,h),.069,.207,'Graphite',n=16,b=.012)
    B(o,(0,-.322,.045),(1.87,.24,.09),'Graphite',.02)
    B(o,(0,-.055,3.18),(1.05,.116,.27),'Ivory',.032)
    stencil(o,'SPISY' if archive else 'SERVIS',0,-.132,3.18,.026,'Graphite')
    if archive:
        B(o,(-.415,-.239,1.285),(.261,.065,.222),'ArchiveMetal',.022)
        B(o,(-.415,-.279,1.284),(.175,.027,.049),'Ivory',.011)
    return o


def strip():
    o=Part('UG_StripLight')
    B(o,(0,.046,.017),(2.11,.36,.25),'Graphite',.064)
    B(o,(0,-.063,-.057),(1.91,.198,.136),'Light',.057)
    B(o,(0,-.168,-.068),(1.77,.028,.052),'Ivory',.014)
    for x in (-1,1):
        B(o,(x,-.086,-.035),(.149,.23,.201),'Steel',.038)
        C(o,(x,-.217,-.024),.025,.017,'Putty',(0,1,0),n=10,b=.003)
    return o


def direction():
    o=Part('UG_Wayfinding')
    B(o,(0,.03,0),(2.00,.094,.6),'Graphite',.035)
    B(o,(0,-.027,0),(1.89,.038,.49),'Indigo',.030)
    stencil(o,'P',-.55,-.051,0,.048,'Ivory')
    polyface(o,ARROWS,(.26,0),-.052,.94,'Light')
    return o


def parked():
    o=Part('UG_ParkedCompact')
    # Single independent prop: side-readable Czech-ish liftback, wing mirrors,
    # molding, B pillar and suspension reveal geometry rather than a stretched crate.
    for x in (-.926,.916):
        for y in (-.454,.454):
            C(o,(x,y,.263),.263,.187,'Tire',(0,1,0),24,.030)
            C(o,(x,y+(-.112 if y<0 else .112),.258),.164,.036,'Steel',(0,1,0),24,.01)
            side=-1 if y<0 else 1
            for i in range(6):
                a=i*pi/3
                C(o,(x+cos(a)*.091,y+side*.133,.26+sin(a)*.091),.024,.012,'Shadow',(0,1,0),n=8,b=.002)
    outline=[(-1.59,.41),(-1.41,.655),(-.76,.742),(-.43,1.12),(.42,1.14),(.85,.96),(1.12,.743),(1.48,.66),(1.54,.48),(1.48,.363),(1.19,.33),(1.166,.386),(1.079,.477),(.926,.515),(.774,.471),(.688,.374),(.675,.332),(-.676,.332),(-.702,.391),(-.79,.477),(-.932,.515),(-1.07,.471),(-1.15,.392),(-1.17,.339),(-1.46,.349)]
    o.poly(outline,-.50,.50,'UGVehicle',R=rot('X',90),side='UGVehicleTrim')
    B(o,(0,.01,1.094),(.91,.855,.126),'Vehicle',.062,3,R=rot('Y',2))
    for side in (-1,1):
        d=side*.516
        polyface(o,[(-.706,.785),(-.396,1.038),(-.15,1.046),(-.146,.782)],(0,0),d,.99,'Glass')
        polyface(o,[(-.084,.782),(-.091,1.045),(.382,1.043),(.745,.79)],(0,0),d,.99,'Glass')
        polyface(o,[(-.693,.787),(-.386,1.013),(-.2,1.022),(-.467,.878)],(0,0),d+side*.013,.99,'Steel')
        B(o,(-.155,side*.526,.908),(.075,.019,.301),'Graphite',.006)
        B(o,(-.07,side*.519,.685),(.169,.031,.033),'Graphite',.009)
        B(o,(.525,side*.509,.684),(.161,.031,.034),'Graphite',.010)
        B(o,(-.678,side*.507,.68),(.062,.019,.06),'Yellow',.012)
        B(o,(-1.45,side*.487,.539),(.236,.088,.128),'Lens',.041)
        B(o,(1.404,side*.471,.543),(.193,.097,.139),'Red',.038)
        B(o,(-.661,side*.56,.792),(.19,.178,.083),'VehicleTrim',.029,3)
    B(o,(-1.571,0,.432),(.088,.922,.128),'Graphite',.028)
    B(o,(1.525,0,.425),(.082,.890,.121),'Graphite',.024)
    B(o,(-1.617,0,.446),(.026,.327,.105),'Ivory',.013)
    B(o,(1.57,0,.425),(.019,.327,.101),'Ivory',.013)
    return o


def gates():
    o=Part('UG_GateArm')
    # Asymmetric center pivot authored with the arm's safely supported mass at X≈0.
    # Behavior requires a genuine future solver fixture assignment; the FBX stays inert.
    B(o,(-.82,0,.06),(.62,.44,.12),'Graphite',.031)
    B(o,(-.82,0,.57),(.46,.38,1.08),'Petrol',.063,3)
    B(o,(-.82,-.215,.62),(.31,.065,.69),'Graphite',.026)
    B(o,(-.82,-.254,.807),(.20,.03,.105),'Ivory',.010)
    B(o,(-.82,-.275,.81),(.086,.015,.032),'Red',.006)
    B(o,(-.82,-.24,.306),(.18,.034,.064),'Steel',.010)
    B(o,(.15,-.149,1.078),(2.30,.158,.145),'Ivory',.032)
    for i in range(6):
        x=-.65+.37*i
        polyface(o,[(-.13,-.072),(.05,-.072),(.13,.072),(-.05,.072)],(x,1.078),-.237,1,'Red')
    B(o,(1.289,-.137,1.078),(.117,.18,.153),'Graphite',.031)
    C(o,(-.885,-.246,1.082),.102,.141,'Graphite',(0,1,0),18,.009)
    C(o,(-.82,-.018,1.172),.072,.066,'Yellow',n=14,b=.011)
    return o


def crate(o,x,z,y,w,d,h,kind=0):
    # Lightweight, independent paper/board boxes; closed shells and attached label relief.
    B(o,(x,z,y+h*.49),(w,d,h*.98),'Card' if kind%2 else 'CardLight',.037)
    B(o,(x,z,y+h*.947),(w*1.031,d*1.045,h*.121),'CardLight' if kind%2 else 'Card',.024)
    B(o,(x-d*.14,z-d*.525,y+h*.56),(w*.42,.023,h*.29),'Paper',.016)
    B(o,(x-d*.14,z-d*.548,y+h*.56),(w*.122,.014,h*.075),'Filed',.006)
    if kind%3==0:
        B(o,(x+w*.204,z-d*.522,y+h*.78),(w*.18,.017,h*.332),'Filed',.006)
        B(o,(x+w*.204,z,y+h*.989),(w*.18,d,.024),'Filed',.007)


def cage():
    o=Part('UG_CrateCage')
    B(o,(0,0,.115),(1.66,1.02,.16),'Graphite',.037)
    for x in (-.77,.77):
        for z in (-.45,.45):
            B(o,(x,z,.091),(.15,.16,.182),'Shadow',.024)
            R(o,(x,z,.15),(x,z,1.15),.041,'Petrol')
    for z in (-.45,.45):
        for h in (.257,1.10):R(o,(-.78,z,h),(.78,z,h),.033,'Steel')
        for i in range(-4,5):R(o,(i*.137,z,.27),(i*.137,z,1.08),.018,'Steel',8)
    for x in (-.78,.78):
        for h in (.258,1.096):R(o,(x,-.45,h),(x,.45,h),.033,'Steel')
    crate(o,-.30,.025,.194,.61,.58,.48,1); crate(o,.355,.17,.194,.49,.59,.63,2)
    crate(o,-.16,.145,.689,.47,.49,.266,0)
    return o


def rail():
    o=Part('UG_ParkingRail')
    for i in range(4):
        B(o,(-1.02+i*.68,0,.015),(.55,.114,.03),'DullYellow' if i in (0,3) else 'Yellow',.005)
    for x in (-1.12,1.12):
        B(o,(x,.16,.078),(.31,.48,.156),'Graphite',.057)
        B(o,(x,.20,.153),(.197,.26,.033),'Yellow',.010)
        B(o,(x-.023,.14,.172),(.15,.015,.012),'Grout',.003)
    return o


def bank():
    o=Part('UG_ArchiveBank')
    B(o,(0,0,.13),(3.36,.98,.168),'ArchiveMetal',.043)
    for x in (-1.54,1.54):
        for y in (-.38,.38):B(o,(x,y,.063),(.205,.159,.126),'Shadow',.030)
    # Three sliding bays are set on rails. Front edge separated in y; rear lockbars drawn.
    for j in range(3):
        x=-1.074+j*1.068;z=(.05,-.027,.054)[j]
        B(o,(x,z,1.65),(1.041,.88,2.92),'OliveLight' if j==1 else 'Olive',.043)
        B(o,(x,z-(.414 if j==1 else .451),1.69),(.906,.082,2.63),'Shadow',.042)
        # Open grid on middle, closed olive edges on others. Boxes help archive silhouette.
        if j==1:
            for y in (.72,1.33,1.93,2.54):
                B(o,(x,z-.507,y),(.834,.062,.047),'Steel',.008)
                for h in range(3):
                    off=(-.27,0,.27)[h]; height=[.38,.45,.34][(j+h+int(y*10))%3]
                    crate(o,x+off,z-.53,y+.032,.213,.075,height,j+h)
        else:
            for k in range(5):
                y=.51+.49*k
                B(o,(x,z-.515,y),(.824,.081,.451),'OliveLight' if (k+j)%4==0 else 'ArchiveMetal',.034)
                B(o,(x,z-.563,y+.045),(.36,.038,.106),'Steel',.020)
                B(o,(x,z-.587,y+.046),(.266,.018,.062),'Paper',.008)
                for i in range(3):B(o,(x-.088+.055*i,z-.60,y+.046),(.032,.009,.009),'Filed',.001)
        B(o,(x,z-.471,3.01),(.69,.08,.105),'Ivory',.011)
        stencil(o,str(j+1),x,z-.525,3.01,.012,'Ink')
    B(o,(0,.012,3.144),(3.321,.94,.13),'ArchiveMetal',.038)
    return o


def desk():
    o=Part('UG_ArchiveDesk')
    for x in (-1.12,1.12):
        for z in (-.419,.415):
            B(o,(x,z,.54),(.106,.092,1.08),'ArchiveMetal',.027)
            B(o,(x,z,.052),(.146,.151,.104),'Shadow',.019)
        R(o,(x,-.417,.28),(x,.419,.28),.032,'ArchiveMetal')
    B(o,(0,0,1.11),(2.513,1.025,.219),'Card',.086,3)
    B(o,(0,-.006,1.213),(2.427,.944,.062),'Putty',.025)
    B(o,(.851,-.276,.875),(.535,.411,.329),'ArchiveMetal',.050)
    B(o,(.851,-.501,.864),(.475,.053,.29),'Olive',.025)
    B(o,(.851,-.545,.889),(.183,.049,.072),'Steel',.018)
    # Paper organizer and small conservation loupe.
    B(o,(-.60,-.04,1.279),(.716,.58,.093),'Petrol',.025)
    for i in range(5):B(o,(-.55+i*.008,-.03,1.331+i*.016),(.648,.460,.015),'Paper' if i%2 else 'Filed',.002,R=rot('Z',(i-2)*3))
    for i in range(3):B(o,(-.601,-.18+i*.052,1.404),(.29-.025*i,.01,.004),'Filed',0,R=rot('Z',-4))
    R(o,(.67,.21,1.222),(.72,.16,1.94),.034,'Graphite')
    R(o,(.72,.16,1.94),(.65,-.107,1.988),.027,'Graphite')
    C(o,(.64,-.183,1.96),.167,.078,'Olive',n=26,b=.019)
    C(o,(.64,-.184,1.925),.139,.028,'Light',n=24,b=.015)
    C(o,(.67,.21,1.234),.13,.052,'Graphite',n=20,b=.017)
    return o


def trolley():
    o=Part('UG_ArchiveTrolley')
    B(o,(0,0,.24),(1.40,.81,.149),'Olive',.067,3)
    for x in (-.54,.54):
        for z in (-.285,.285):
            C(o,(x,z,.115),.115,.102,'Tire',(0,1,0),n=17,b=.015)
            C(o,(x,z-.055,.117),.068,.022,'Steel',(0,1,0),n=16,b=.009)
        R(o,(x,.32,.271),(x,.32,1.08),.049,'Steel')
    R(o,(-.535,.32,1.08),(.535,.32,1.08),.049,'Steel')
    C(o,(0,.319,1.08),.066,.546,'Graphite',(1,0,0),n=14,b=.011)
    crate(o,-.285,.005,.315,.542,.64,.565,0);crate(o,.259,.095,.315,.432,.493,.385,1)
    B(o,(-.251,.038,.895),(.413,.455,.072),'Paper',.021,R=rot('Z',-7))
    return o


def bundles():
    o=Part('UG_ArchiveBundles')
    crate(o,-.39,.017,0,.749,.829,.577,0)
    crate(o,.371,.086,0,.651,.665,.487,2)
    crate(o,-.255,.047,.605,.621,.653,.412,1)
    B(o,(.43,.101,.509),(.51,.467,.072),'Filed',.016,R=rot('Z',-10))
    B(o,(.419,.114,.554),(.49,.43,.031),'Paper',.008,R=rot('Z',14))
    return o


def special():
    o=Part('UG_Rare404')
    B(o,(0,0,.36),(1.53,.61,.72),'Egg',.065,3)
    B(o,(0,0,.705),(1.583,.656,.134),'ArchiveMetal',.037,3)
    B(o,(0,-.318,.35),(1.37,.075,.53),'Paper',.032)
    stencil(o,'SPIS 404',-.135,-.365,.474,.024,'Ink')
    stencil(o,'LEVÁ PONOŽKA',.0,-.365,.245,.0173,'Ink')
    # A tiny embossed bent sock beside the stamp is NOT a pickup icon.
    sock=[(-.28,.48),(.075,.48),(.11,.08),(.36,-.105),(.30,-.31),(.10,-.415),(-.28,-.225),(-.36,-.085),(-.25,.04)]
    polyface(o,sock,(.502,.46),-.368,.242,'Rust')
    for x in (-.45,.45):B(o,(x,.034,.77),(.293,.34,.036),'Steel',.011)
    return o


def weak():
    o=Part('UG_WeakSeam')
    # No slab geometry. Slot plaque/paint fragment snapped onto a verified existing weak seam.
    # Pivot at top of slab. Extents remain inside the front-face (-Z) placement in recipes.
    B(o,(0,0,-.316),(.757,.028,.458),'Crack',.054,3)
    for x in (-.337,.337):
        B(o,(x,-.02,-.312),(.074,.029,.326),'DullYellow',.015)
        C(o,(x,-.038,-.434),.023,.017,'Putty',(0,1,0),n=10,b=.003)
    for h in (-.235,-.362):polyface(o,DOWN,(0,h),-.033,.621,'Yellow')
    return o


def all_parts():
    return [shell(False),shell(True),column(),vent(),conduit(),door(),door(True),strip(),direction(),parked(),gates(),cage(),rail(),bank(),desk(),trolley(),bundles(),special(),weak()]

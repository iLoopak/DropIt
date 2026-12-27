"""Original shape-only DropIt service modules (X, depth, height). No textures/brands."""
from math import cos,sin,pi
from random import Random
from meshkit import Part, V, rot

# Same warm putty concrete, metal trims and petrol confidence as BelowDeck.
# Operational rooms cool toward charcoal-blue; moving plant shifts toward warm soot/oxide.
SWATCH={
 'Seal':'#48585C','Smoke':'#3A484F','Thread':'#283339','Lead':'#658089',
 'BlueGray':'#708B92','ServerGum':'#394D56','Signal':'#7CA6A7','Quiet':'#BBC7BA',
 'DullSignal':'#536364','Frame':'#657578','Door':'#5A716B','Plant':'#5A776F',
 'Steam':'#C3AF8D','Warm':'#938879','Rock':'#736C61','Coal':'#474844',
 'Rear':'#6D7671','Drip':'#67625B','Deposit':'#9B8C75','Tin':'#85847A',
 'Copper':'#AE7255','Oxide':'#885849','OldRed':'#A46658','Tread':'#303A38',
 'Wood':'#AA8C69','Tawny':'#B9A17E','Paper':'#D8CEAE','Ink':'#3A4B49',
 'Paint':'#B7A164','Glass':'#3C5257','Screen':'#506C71','White':'#D7D1AD',
 'Dry':'#998A79','Rubber':'#343E41','Plug':'#5B6870'
}
METAL={'Seal','Smoke','Lead','BlueGray','Frame','Door','Copper','OldRed','Plant','ServerGum','Tin','Plug'}
SMOOTH={'Seal':.27,'Smoke':.29,'Lead':.38,'BlueGray':.34,'Door':.30,'Copper':.30,'Oxide':.20,
        'OldRed':.24,'Dry':.15,'Steam':.20,'Signal':.33,'Rock':.14,'Coal':.13,
        'Screen':.37,'Glass':.36,'Plant':.35,'Tread':.15,'Quiet':.21,'Paper':.13}

def B(o,p,s,c,b=.021,n=2,R=None):o.box(p,s,'PT'+c,b,n,R)
def C(o,p,r,l,c,d=(0,0,1),n=14,b=.009):o.cyl(p,r,l,'PT'+c,d,n,b)
def R(o,a,b,r,c,n=10):o.rod(a,b,r,'PT'+c,n,edge=.005)
def T(o,ps,rs,c,n=10):o.tube(ps,rs,'PT'+c,n)
def P(o,rim,z,col):o.poly(rim,-z-.008,-z+.008,'PT'+col,R=rot('X',90))

def flecks(o,seed,xlim,ylims,z,cols,n):
    # Shallow, individually keyed wear fragments, not all-over photo grunge.
    a=Random(seed)
    for i in range(n):
        x=a.uniform(*xlim);y=a.choice(ylims)+a.uniform(-.041,.041)
        w=a.uniform(.025,.205);h=a.uniform(.009,.051)
        P(o,[(x-w,y),(x-w*.72,y+h*.7),(x+w*.49,y+h),(x+w,y),(x+w*.28,y-h)],z+a.uniform(-.0009,.0009),a.choice(cols))


def shell(server):
    o=Part('PT_ServerShell' if server else 'PT_PlantShell')
    wall='Rear' if server else 'Warm';base='Smoke' if server else 'Tin';trim='BlueGray' if server else 'Steam'
    B(o,(0,2.733,2.675),(12,.234,5.35),wall,.022)
    B(o,(0,2.562,5.115),(11.69,.258,.45),base,.025)
    B(o,(0,2.554,.318),(11.60,.114,.624),base,.020)
    B(o,(0,2.485,.635),(11.60,.036,.057),trim,.006)
    for sign in (-1,1):
        x=sign*5.865
        B(o,(x,.75,2.675),(.27,4.2,5.35),'Rock' if not server else 'Tin',.018)
        B(o,(x,-1.288,2.675),(.273,.11,5.31),'Dry',.013)
        B(o,(sign*5.721,2.37,2.663),(.141,.32,5.275),base,.036)
        for y in (.22,2.61,4.89):C(o,(sign*5.86,-1.343,y),.027,.012,'Drip',(0,1,0),n=12,b=.002)
    if server:
        for x in (-5.45,-3.91,-2.36,-.78,.78,2.36,3.91,5.45):
            B(o,(x,2.608,2.85),(.037,.022,4.356),'Lead',.006)
            for y in (.92,3.07,4.66):C(o,(x-.09,2.597,y),.016,.009,'Seal',(0,1,0),n=8,b=0)
        B(o,(0,2.606,4.23),(11.51,.021,.083),'Seal',.005)
        # One asymmetric access vent field, a recessed shadow rather than a marker.
        B(o,(3.94,2.612,1.264),(1.59,.024,.522),'Seal',.029)
        for i in range(10):B(o,(3.377+i*.124,2.583,1.266),(.034,.042,.376),'Lead',.013,R=rot('X',12))
        flecks(o,76,(-5.3,5.3),(.30,.64,.65),2.484,('Lead','Seal','BlueGray'),26)
    else:
        for y in (1.13,3.52,4.56):B(o,(0,2.611,y),(11.45,.019,.036),'Rock',.005)
        for x in (-4.65,-2.58,-.52,1.61,3.68,5.10):
            B(o,(x,2.614,2.174),(.026,.015,2.039),'Dry',.003)
            C(o,(x,2.603,3.88),.017,.017,'Drip',(0,1,0),n=11,b=.002)
        for x,y,w in ((-3.1,3.65,1.6),(1.83,1.25,1.24),(4.33,3.95,.44)):
            h=.56;P(o,[(x-w/2,y),(x-w*.397,y+h*.88),(x+w*.12,y+h),(x+w*.41,y+h*.37),
              (x+w*.5,y+.03),(x+w*.123,y-.065),(x-w*.22,y-.10)],2.611,'Dry')
        a=Random(72)
        for j in range(18):
            x=(2.88 if j<9 else -3.58)+a.uniform(-.27,.27);h=a.uniform(.11,.378);y=(4.22 if j<9 else 2.99)-h
            P(o,[(x-.015,y),(x-.025,y+h),(x+.032,y+h+.035),(x+.015,y+h*.32),(x+.028,y)],2.588,'Drip')
        flecks(o,31,(-5.4,5.4),(.56,.64,1.12,3.53),2.591,('Rock','Deposit','Drip'),47)
    return o


def grille(o,p,w,d,h,colour='Thread'):
    x,z,y=p
    B(o,p,(w,d,h),colour,.019)
    step=w/8.5
    for k in range(-3,4):B(o,(x+step*k,z-d*.59,y),(.032,d*.31,h*.75),'Lead',.008,R=rot('Z',19))


def cabinet(patch=False):
    o=Part('PT_PatchCabinet' if patch else 'PT_ServerCabinet')
    w=1.36 if patch else 1.07; h=3.14 if patch else 3.23
    B(o,(0,0,.113),(w+.11,.98,.145),'Thread',.038)
    for x in (-w*.37,w*.37):
        for z in (-.35,.35):B(o,(x,z,.065),(.17,.18,.13),'Rubber',.035)
    B(o,(0,0,h*.53),(w,.98,h*.93),'Smoke',.057,3)
    B(o,(0,-.485,h*.53),(w*.95,.122,h*.90),'Lead',.035)
    B(o,(0,-.551,h*.52),(w*.80,.058,h*.843),'Thread',.024)
    B(o,(0,-.588,h-.08),(w*.86,.062,.141),'Seal',.026)
    for x in (-w*.43,w*.43):
        B(o,(x,-.59,1.62),(.074,.05,2.66),'BlueGray',.015)
        for y in (.43,.96,1.49,2.02,2.55):C(o,(x,-.627,y),.021,.021,'Quiet',(0,1,0),n=8,b=0)
    if patch:
        for rank in range(4):
            y=1.24+rank*.36
            B(o,(0,-.620,y),(w*.765,.095,.269),'Seal' if rank%2 else 'ServerGum',.021)
            for lane in range(8):
                x=(lane-3.5)*.117
                B(o,(x,-.672,y-.008),(.076,.03,.075),'Rubber',0)
                B(o,(x,-.691,y+.021),(.054,.012,.013),'Lead',0)
        for i,c in enumerate(('Signal','Copper','Quiet','Lead')):
            x=-.396+i*.075
            T(o,[(x,-.704,2.27),(x-.038,-.74,2.172),(x+.031,-.762,2.02),(.08+i*.1,-.745,1.80),(.19+i*.081,-.71,1.61)],.0195,c,9)
        grille(o,(0,-.609,.62),.82,.095,.48)
    else:
        for k in range(6):
            y=.472+k*.416
            B(o,(0,-.625,y),(w*.78,.093,.341),'ServerGum' if k%3==0 else 'Seal',.023,n=1)
            for j in range(3):
                B(o,(-.107,-.681,y-.070+j*.050),(.46,.018,.017),'Thread',0)
                B(o,(.205+j*.060,-.681,y+.084),(.021,.017,.024),'Signal' if (j+k)%3 else 'DullSignal',0)
            B(o,(-.195,-.682,y+.091),(.218,.017,.033),'Lead',0)
            B(o,(-.223,-.695,y+.090),(.050,.012,.010),'Quiet',0)
    for side in (-1,1):
        for row in range(14):
            B(o,(side*(w*.501),.062,2.06+row*.052),(.017,.432,.022),'Seal',0)
    B(o,(-w*.372,-.650,2.68),(.081,.085,.317),'Thread',.022)
    return o


def cooler():
    o=Part('PT_Cooler')
    B(o,(0,0,.128),(1.641,1.003,.192),'Thread',.047)
    for x,z in ((-.67,-.39),(.67,-.39),(-.67,.39),(.67,.39)):B(o,(x,z,.065),(.198,.19,.130),'Rubber',.034)
    B(o,(0,0,1.26),(1.58,.942,2.345),'BlueGray',.072,3)
    B(o,(0,-.486,1.43),(1.428,.173,1.485),'Seal',.091,3)
    for cy in (.87,1.79):
        C(o,(0,-.584,cy),.385,.140,'Thread',(0,1,0),n=34,b=.026)
        C(o,(0,-.66,cy),.316,.083,'Lead',(0,1,0),n=30,b=.009)
        C(o,(0,-.706,cy),.272,.059,'Rubber',(0,1,0),n=28,b=.008)
        for i in range(5):
            a=i*2*pi/5+cy
            B(o,(.13*cos(a),-.745,cy+.13*sin(a)),(.194,.046,.069),'BlueGray',.018,2,R=rot('Y',-a*180/pi+23))
        C(o,(0,-.764,cy),.081,.039,'Seal',(0,1,0),n=18,b=.008)
        for row in (-.171,-.091,.091,.171):
            B(o,(0,-.781,cy+row),(.431,.022,.026),'Lead',.008)
    B(o,(.515,-.575,2.211),(.319,.047,.094),'Quiet',.016)
    for i in range(9):B(o,(.469,-.564,.69+i*.127),(.298,.041,.045),'Thread',.009)
    return o


def ops():
    o=Part('PT_OperationsDesk')
    for x in (-1.145,1.145):
        for z in (-.418,.42):
            B(o,(x,z,.551),(.105,.114,1.10),'Seal',.028)
            B(o,(x,z,.05),(.166,.174,.10),'Thread',.020)
        R(o,(x,-.415,.25),(x,.415,.25),.031,'Lead')
    B(o,(0,0,1.145),(2.536,1.013,.199),'Wood',.049,3)
    B(o,(0,-.009,1.244),(2.465,.899,.058),'Tawny',.021)
    B(o,(.862,.06,.881),(.671,.628,.442),'BlueGray',.029)
    for y in (.79,.988):
        B(o,(.861,-.276,y),(.618,.055,.174),'Door',.021)
        B(o,(.86,-.316,y+.03),(.264,.047,.047),'Lead',.014)
    for x,size in ((-.516,1.12),(.455,.754)):
        B(o,(x,.247,1.303),(.389,.335,.106),'Seal',.037)
        R(o,(x,.22,1.28),(x,.251,1.68),.054,'Seal')
        B(o,(x,.208,1.83),(size,.167,.592),'Thread',.064,3)
        B(o,(x,.11,1.835),(size*.858,.047,.47),'Screen',.032)
        for j in range(3):B(o,(x-size*.168,.080,1.748+.061*j),(size*(.40-.07*j),.008,.020),'Signal' if j==0 else 'Lead',.002)
    B(o,(-.55,-.224,1.318),(.71,.232,.054),'Thread',.022,R=rot('Z',-9))
    for i in range(2):B(o,(-.556,-.188-i*.052,1.348),(.59,.024,.009),'Rubber',.002,R=rot('Z',-9))
    B(o,(.362,-.25,1.328),(.455,.249,.040),'Paper',.015,R=rot('Z',13))
    for j in range(3):B(o,(.369,-.32+.045*j,1.350),(.25-.021*j,.014,.006),'Dry',.001,R=rot('Z',13))
    return o


def tray():
    o=Part('PT_CableTray')
    for z in (-.101,.259):B(o,(0,z,0),(5.670,.082,.166),'Lead',.022)
    for j in range(-8,9):B(o,(j*.327,.079,-.065),(.089,.342,.085),'Seal',.015)
    for x in (-2.44,-.89,.83,2.46):
        B(o,(x,.256,-.076),(.122,.218,.088),'Frame',.011)
        B(o,(x,.305,-.005),(.128,.102,.285),'Frame',.013)
        C(o,(x,.245,.069),.022,.025,'Quiet',(0,1,0),n=10,b=.002)
    for i,c in enumerate(('Thread','ServerGum','Copper','Thread','Lead')):
        z=-.123+.052*i
        T(o,[(-2.87,z,.028),(-2.43,z,.035),(-1.88,z,.058),(-.49,z+.023,.078),(1.24,z+.017,.067),(2.28,z,.045),(2.70,z-.032,.002)],.026 if i!=0 else .037,c,10)
    for z in (-.104,.216):B(o,(2.70,z,-.11),(.088,.063,.149),'OldRed',.012)
    return o


def dial(o,x,z,y,r):
    C(o,(x,z,y),r,.116,'Seal',(0,1,0),n=23,b=.009)
    C(o,(x,z-.073,y),r*.84,.041,'Paper',(0,1,0),n=23,b=.009)
    for n in range(6):
        a=n*pi/5
        B(o,(x+r*.62*cos(a),z-.098,y+r*.62*sin(a)),(.030,.012,.009),'Ink',.002,R=rot('Y',-a*180/pi))
    B(o,(x-r*.17,z-.110,y+r*.17),(r*.59,.012,.017),'OldRed',.003,R=rot('Y',42))
    C(o,(x,z-.116,y),r*.108,.015,'Tin',(0,1,0),n=12,b=.002)


def pump():
    o=Part('PT_PumpSkid')
    B(o,(0,0,.10),(2.76,.99,.20),'Rock',.074,3)
    B(o,(0,0,.19),(2.63,.90,.10),'Lead',.042)
    for x in (-1.13,1.13):
        for z in (-.377,.377):C(o,(x,z,.258),.053,.074,'Coal',n=12,b=.008)
    # Motor housing and the recognizable larger eccentric pump volute.
    B(o,(-.684,0,.34),(.92,.641,.24),'Plant',.039)
    C(o,(-.76,0,.645),.326,1.03,'Plant',(1,0,0),n=28,b=.043)
    C(o,(-1.276,0,.643),.267,.128,'Lead',(1,0,0),n=24,b=.029)
    for k in range(10):
        a=2*pi*k/10
        B(o,(-.828,.316*cos(a),.64+.316*sin(a)),(.681,.036,.082),'Door',.008,R=rot('X',a*180/pi))
    C(o,(-.197,0,.642),.245,.203,'Tin',(1,0,0),n=24,b=.025)
    C(o,(.351,0,.666),.432,.651,'Plant',(1,0,0),n=27,b=.044)
    for x in (.094,.607):C(o,(x,0,.665),.453,.084,'Door',(1,0,0),n=30,b=.02)
    for k in range(8):
        a=k*pi/4
        C(o,(.658,.396*cos(a),.666+.396*sin(a)),.044,.081,'Tin',(1,0,0),n=10,b=.008)
    T(o,[(.664,0,.667),(.908,0,.667),(1.072,0,.723),(1.152,0,.852),(1.184,0,1.056),(1.202,0,1.344)],.179,'Lead',15)
    C(o,(1.203,0,1.332),.225,.129,'Tin',n=18,b=.026)
    T(o,[(.389,0,1.038),(.389,0,1.25),(.419,0,1.40),(.537,0,1.483),(.683,0,1.49)],.097,'Tin',12)
    dial(o,.459,-.335,1.292,.136)
    B(o,(-.43,-.344,.755),(.267,.069,.171),'Quiet',.022)
    B(o,(-.43,-.395,.760),(.182,.024,.027),'Ink',.004)
    flecks(o,432,(-1.19,1.21),(.13,.21),-.499,('Oxide','Tawny','Coal'),13)
    return o


def valves():
    o=Part('PT_ValveRail')
    B(o,(0,.218,0),(3.689,.135,.99),'Tin',.036)
    T(o,[(-1.853,.159,-.146),(-1.66,.08,-.145),(-1.46,0,.013),(-1.28,0,.192),(-1.06,0,.236),(1.147,0,.23),(1.39,.018,.19),(1.56,.071,.032),(1.77,.096,-.102)],.096,'Copper',14)
    T(o,[(-1.85,.115,-.315),(-1.31,.062,-.315),(-1.14,.005,-.246),(1.31,.011,-.245),(1.52,.045,-.313),(1.84,.12,-.313)],.054,'Lead',12)
    for j,x in enumerate((-1.021,-.088,1.004)):
        C(o,(x,-.039,.213),.159,.24,'Oxide' if j==2 else 'Tin',(0,1,0),n=16,b=.017)
        C(o,(x,-.205,.213),.058,.174,'Seal',(0,1,0),n=11,b=.013)
        r=(.192,.215,.173)[j]
        pts=[(x+r*cos(a*2*pi/24),-.309,.214+r*sin(a*2*pi/24)) for a in range(25)]
        T(o,pts,.035,'OldRed' if j!=1 else 'Plant',9)
        for a in (0,2*pi/3,4*pi/3):R(o,(x,-.309,.212),(x+r*cos(a),-.309,.212+r*sin(a)),.018,'Tin')
        C(o,(x,-.333,.212),.066,.055,'Seal',(0,1,0),n=14,b=.012)
    for x in (-1.65,-.605,.515,1.62):
        B(o,(x,.065,.24),(.078,.282,.28),'Seal',.013)
        C(o,(x,.084,.433),.024,.016,'Quiet',(0,1,0),n=9,b=.003)
    return o


def tank():
    o=Part('PT_HeatTank')
    B(o,(0,0,.112),(1.589,1.02,.224),'Rock',.064)
    for x in (-.49,.49):B(o,(x,0,.375),(.28,.692,.443),'Tin',.039)
    # Pair of asymmetric roots and hulls, not an engineering specification.
    for x,r,col,h in ((-.328,.38,'Steam',1.68),(.422,.286,'Plant',1.42)):
        C(o,(x,0,.616+h*.50),r,h,col,n=31,b=.113)
        for y in (.82,.85+h*.69):C(o,(x,0,y),r+.028,.08,'Lead',n=27,b=.015)
        C(o,(x,0,.646+h),r*.57,.172,'Tin',n=24,b=.016)
        C(o,(x,0,.793+h),.073,.164,'Copper',n=14,b=.013)
    dial(o,-.316,-.406,1.43,.144)
    R(o,(-.325,.03,2.511),(.379,.03,2.511),.077,'Lead',n=14)
    B(o,(.421,-.306,1.31),(.237,.039,.127),'Paper',.024)
    B(o,(.421,-.328,1.312),(.116,.018,.023),'Dry',.006)
    flecks(o,93,(-.599,-.067),(.84,.977,1.0),-.382,('Oxide','Dry','Tawny'),11)
    return o


def toolbox():
    o=Part('PT_ToolLocker')
    for x in (-.499,.499):
        for z in (-.382,.382):B(o,(x,z,.068),(.183,.186,.136),'Coal',.037)
    B(o,(0,.026,1.346),(1.304,.954,2.57),'Tin',.062,3)
    B(o,(0,-.466,1.395),(1.19,.102,2.404),'Door',.049)
    for x in (-.303,.303):
        B(o,(x,-.536,1.448),(.561,.088,2.301),'Plant',.041)
        B(o,(x,-.587,1.806),(.394,.045,.086),'Paper',.014)
        for h in (.725,.818,.911,2.193,2.286):
            B(o,(x,-.588,h),(.371,.047,.023),'Ink',.005)
            B(o,(x,-.605,h+.019),(.348,.023,.013),'Tin',.003)
        B(o,(x+( .182 if x<0 else -.182),-.602,1.326),(.075,.067,.244),'Tin',.018)
    flecks(o,576,(-.53,.54),(.379,.595,1.43,2.267),-.597,('Oxide','Tin','Dry'),27)
    return o


def workbench():
    o=Part('PT_ToolBench')
    for x in (-.969,.969):
        for z in (-.416,.416):
            B(o,(x,z,.541),(.128,.138,1.082),'Seal',.022)
            B(o,(x,z,.047),(.159,.178,.094),'Tread',.014)
        B(o,(x,0,.229),(.112,.882,.109),'Tin',.024)
    B(o,(0,0,1.155),(2.218,.990,.253),'Wood',.069,3)
    B(o,(0,-.005,1.286),(2.10,.922,.056),'Tawny',.025)
    B(o,(-.638,.027,.819),(.521,.650,.454),'OldRed',.043)
    for y in (.702,.835,.974):
        B(o,(-.647,-.322,y),(.473,.066,.119),'Oxide',.024)
        B(o,(-.648,-.371,y+.017),(.247,.045,.032),'Tin',.009)
    # One chunky vise and two paper-white rag silhouettes on the work surface.
    B(o,(.667,-.243,1.362),(.41,.309,.136),'Lead',.066,3)
    C(o,(.672,-.227,1.50),.119,.333,'Seal',(1,0,0),n=18,b=.033)
    for x in (.578,.782):
        B(o,(x,-.221,1.587),(.098,.307,.173),'Lead',.027)
        B(o,(x,-.222,1.677),(.080,.278,.047),'Tin',.011)
    R(o,(.675,-.436,1.490),(.675,-.621,1.333),.026,'Quiet')
    for x,z in ((-.31,-.162),(-.371,.341)):
        B(o,(x,z,1.328),(.344,.241,.045),'Steam',.016,R=rot('Z',-20))
    B(o,(-.63,.186,1.404),(.484,.346,.273),'Plant',.045,3)
    B(o,(-.63,.193,1.543),(.477,.345,.053),'Door',.020)
    R(o,(-.739,.185,1.605),(-.519,.185,1.605),.027,'Tin')
    flecks(o,71,(-1.01,1.017),(1.10,1.136),-.498,('Dry','Oxide','Lead'),12)
    return o


def cart():
    o=Part('PT_ServiceCart')
    for x in (-.486,.486):
        for z in (-.304,.289):
            C(o,(x,z,.1116),.1116,.100,'Tread',(0,1,0),n=20,b=.014)
            C(o,(x,z-.063,.1116),.064,.024,'Tin',(0,1,0),n=14,b=.007)
            R(o,(x,z,.151),(x,z,1.099),.040,'Lead')
    for y in (.29,.651,1.061):
        B(o,(0,0,y),(1.114,.765,.090),'Plant',.050)
        for z in (-.344,.334):B(o,(0,z,y+.055),(1.102,.058,.103),'Door',.018)
    R(o,(-.489,.287,1.185),(.489,.287,1.185),.033,'Lead')
    C(o,(0,.287,1.187),.061,.515,'Tread',(1,0,0),n=13,b=.010)
    for x in (-.279,.127):
        C(o,(x,-.05,1.134),.113,.09,'Tin',n=20,b=.017)
        C(o,(x,-.05,1.183),.089,.026,'Seal',n=18,b=.007)
    B(o,(.274,.115,.85),(.311,.379,.311),'Steam',.033)
    B(o,(.274,-.091,.863),(.174,.032,.088),'Paper',.013)
    return o


def meter():
    o=Part('PT_ServicePanel')
    B(o,(0,0,0),(.72,.296,1.041),'Seal',.085,3)
    B(o,(0,-.192,.05),(.581,.127,.868),'Lead',.048)
    B(o,(0,-.268,.256),(.468,.048,.347),'Thread',.029)
    dial(o,0,-.304,.244,.124)
    for i in range(5):
        B(o,(-.198+i*.091,-.283,-.178),(.059,.047,.096),'Tin',.009)
        B(o,(-.198+i*.091,-.317,-.157),(.047,.031,.044),'Copper' if i in (0,2) else 'Door',.008)
    B(o,(.149,-.263,-.386),(.202,.026,.057),'Paper',.011)
    return o


def service_duct():
    o=Part('PT_ServiceDuct')
    # Wall-hung ventilation elbow/junction. Closed skins with inlaid mesh fins.
    B(o,(-.866,.07,.131),(1.453,.447,.503),'Tin',.048)
    B(o,(-1.608,.09,.133),(.139,.501,.594),'Lead',.037)
    B(o,(.014,.078,.018),(.398,.432,.741),'Lead',.059)
    B(o,(.592,.071,-.326),(.969,.444,.353),'Tin',.059)
    B(o,(1.079,.066,-.326),(.098,.497,.412),'Lead',.027)
    grille(o,(-.944,-.163,.131),1.099,.110,.360,'Seal')
    for x,y in ((-.215,-.027),(.207,.18),(.654,-.313)):
        B(o,(x,-.208,y),(.117,.079,.211),'Frame',.017)
        C(o,(x,-.264,y+.057),.027,.014,'Quiet',(0,1,0),n=11,b=.003)
    return o


def all_parts():
    return [shell(True),shell(False),cabinet(False),cabinet(True),cooler(),ops(),tray(),pump(),valves(),tank(),toolbox(),workbench(),cart(),meter(),service_duct()]

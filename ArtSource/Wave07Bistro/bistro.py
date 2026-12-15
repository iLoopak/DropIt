"""One hospitality kit. Switch service type, not just the colour of the walls."""
from ceramic import Batch, angle
from math import cos,sin,pi
FRONT=(0,-1,0)

def walls(a,morning):
    wall,trim=('Oat','Tile') if morning else ('Tile','Lagoon')
    a.box((0,2.73,2.675),(11.9,.24,5.35),wall,.038,3)
    a.box((0,2.566,.67),(11.61,.135,1.34),trim,.025)
    for i in range(-10,11):
        a.box((.542*i,2.49,.67),(.03,.036,1.17),wall,.007,1)
    for z,col,w,d in ((.09,'Ink',.18,.135),(1.32,'Wood',.103,.21),(1.38,'Brass',.04,.215),
                      (5.16,trim,.18,.24),(5.09,'Brass',.045,.29),(5.278,'Wood',.143,.38)):
        a.box((0,2.564-d*.5,z),(11.64,d,w),col,.014)
    for s in (-1,1):
        a.box((s*5.849,.762,2.675),(.272,4.114,5.338),wall,.038,3)
        a.box((s*5.716,.72,.663),(.133,3.98,1.324),trim)
        for z,col,h in ((.09,'Ink',.18),(1.32,'Wood',.125),(5.255,'Wood',.19)):
            a.box((s*5.68,.74,z),(.125,4.01,h),col,.02)
        a.box((s*5.81,-1.207,2.675),(.38,.263,5.31),'Oat',.035,3)
        a.box((s*5.81,-1.337,2.675),(.253,.026,5.21),'Milk',.011)
        a.box((s*5.81,-1.185,.122),(.38,.321,.244),'Oak',.023)
        a.box((s*5.81,-1.185,5.276),(.38,.321,.148),'Oak',.023)

def bay(a,x,width,serving=False,morning=False,sun=False):
    # A low segmental arch: channel frame, radial fanlight and paired glazing.
    bottom=1.38;spring=3.68;rise=1.01
    def path(d):
        radius=width*.5-d
        return [(-radius,bottom+d),(radius,bottom+d)]+[
            (radius*cos(pi*k/24),spring+(rise-d)*sin(pi*k/24)) for k in range(25)]
    a.cameo(x,2.616,0,.145,path(0),'Wood')
    a.cameo(x,2.489,0,.056,path(.068),'Brass' if not morning else 'Milk')
    a.cameo(x,2.446,0,.052,path(.112),'Ink')
    a.cameo(x,2.405,0,.024,path(.16),'Ink' if serving else 'Glass')
    a.box((x,2.336,spring),(width-.23,.119,.099),'Wood',.013)
    for i in [-2,-1,0,1,2]:
        t=(i+3)*pi/6
        a.rod((x,2.333,spring),(x+(width*.5-.11)*cos(t),2.333,spring+.90*sin(t)),
              .026,'Brass' if not morning else 'Wood',8)
    if not serving:
        a.box((x,2.361,1.86),(width-.32,.053,.62),'Mist' if morning else 'Blue',0)
        for i in (-1,1):
            a.box((x+i*width*.156,2.321,2.571),(.069,.129,2.191),'Wood')
        for j in (0,.16):
            a.cameo(x-.30*width+j,2.36,2.75,.033,
                     [(-.08,0),(0,0),(.48,.643),(.4,.643)],'Milk' if morning else 'Mist')
        a.box((x,2.289,1.488),(width+.085,.34,.135),'Oak',.028)
        if sun:
            a.lathe((x+width*.299,2.35,2.86),[(.229,0),(.229,.014)],'Crust',26,FRONT)
        return
    # Subdued tiles and copper pans on a rail inside the kitchen pass.
    a.box((x,2.34,2.52),(width-.36,.09,1.99),'Lagoon',0)
    for i in range(-4,5):a.box((x+i*.396,2.289,2.52),(.017,.015,1.965),'Tile',0)
    for i in range(5):a.box((x,2.29,1.766+.38*i),(width-.376,.013,.017),'Tile',0)
    a.rod((x-width*.44,2.16,3.21),(x+width*.44,2.16,3.21),.045,'Brass')
    for j in range(3):
        q=x-.95+.89*j;r=(.255,.327,.224)[j];h=2.57-.10*(j%2)
        a.rod((q,2.136,h),(q,2.136,3.282),.045,'Wood',8)
        a.lathe((q,2.145,h),[(r*.81,0),(r,.104),(r,.165),(r*.89,.165),(r*.79,.083)],
                ['Oak','Brass','Crust','Oak'],22,FRONT)
    # Striped calico blind with a real scalloped edge, never a texture.
    step=(width-.20)/9
    for i in range(-4,5):
        cx=x+i*step
        tint='Jam' if i%2==0 else 'Milk'
        a.box((cx,2.177,3.625),(step-.003,.58,.084),tint,.008,1,angle('X',24))
        a.cameo(cx,1.963,3.456,.073,
                  [(step*.5*cos(j*pi/10),-.15*sin(j*pi/10)-.149) for j in range(10,-1,-1)]+
                  [(step*.5,.101),(-step*.5,.101)],tint)
    a.box((x,2.067,1.538),(width+.14,.77,.145),'Oak',.037,3)

def pendant(a,x,y,h,s,yaw):
    # Pleat groups turn around an opal drop; offset folds remain visible in profile.
    a.lathe((x,y,5.35),[(.055,-.15),(.135,-.105),(.171,-.036),(.171,0)],'Brass',16)
    a.rod((x,y,h+.38*s),(x,y,5.258),.024,'Ink')
    a.lathe((x,y,h),[(r*s,z*s) for r,z in [(.056,-.102),(.197,-.049),(.232,.054),
        (.190,.195),(.097,.254)]],'Milk',18)
    a.lathe((x,y,h),[(r*s,z*s) for r,z in [(.423,.069),(.501,.069),(.502,.106),(.412,.26),
        (.218,.41),(.135,.429),(.132,.513),(.082,.55),(.072,.61)]],
        ['Brass','Brass','Oat','Milk','Brass','Brass','Ink','Ink'],18,yaw=yaw)
    for k in range(6):
        t=yaw*pi/180+k*pi/3
        a.rod((x+.48*s*cos(t),y+.48*s*sin(t),h+.102*s),
              (x+.207*s*cos(t),y+.207*s*sin(t),h+.425*s),.016,'Brass',6)

def plate(a,x,y,h,r=.235,c='Milk'):
    a.lathe((x,y,h),[(r*.63,0),(r*.91,.019),(r,.056),(r*.969,.074),(r*.62,.04)],c,18)

def cup(a,x,y,h,sign=1,c='Milk'):
    plate(a,x,y,h,.20)
    a.lathe((x,y,h+.041),[(.074,0),(.119,.058),(.136,.194),(.123,.202),(.108,.151)],
            [c,c,c,'Wood'],16)
    a.border([(x+sign*(.103+.098*sin(i*pi/7)),y,h+.168+.065*cos(i*pi/7))
              for i in range(8)],.021,c,7)

def cloche(a,x,y,h,s=1):
    a.lathe((x,y,h),[(s*r,s*z) for r,z in ((.319,0),(.427,.026),(.438,.070),(.369,.100),
        (.349,.189),(.296,.272),(.217,.336),(.144,.372),(.043,.389),(.041,.435),
        (.083,.447),(.083,.493),(.059,.51))],
        ['Ink','Brass','Tin','Tin','Tin','Tin','Tin','Tin','Brass','Brass','Brass','Brass'],20)

def booth(a,x,w,count,morning):
    dark,light=('Lagoon','Tile') if morning else ('Berry','Jam')
    a.box((x,2.06,.223),(w-.116,.66,.446),'Wood',.052)
    a.box((x,2.04,.16),(w-.044,.716,.058),'Brass')
    a.box((x,2.318,.962),(w,.247,1.199),dark,.118,4)
    for i in range(count):
        cx=x+w*((i+.5)/count-.5)
        a.box((cx,2.182,1.072),(w/count-.006,.214,.919),light,.101,3,angle('X',-6))
    for k in (-1,1):
        a.box((x+k*w*.25,1.983,.54),(w*.50-.016,.775,.225),light,.106,4)
        a.box((x+k*w*.25,1.593,.531),(w*.5-.103,.026,.037),'Oat')
    a.box((x,2.222,1.538),(w-.114,.108,.056),'Oat')
    for sign in (-1,1):
        a.box((x+sign*(w*.5-.062),2.03,.718),(.19,.698,.46),dark,.085,3)

def cafe_table(a,x,d,details):
    a.lathe((x,d,0),[(.301,0),(.319,.044),(.29,.089),(.117,.157),(.067,.237),(.067,.875),
        (.261,.949),(.262,.997)],['Ink','Brass','Ink','Ink','Ink','Ink','Brass'],20,stretch=.66)
    a.lathe((x,d,0),[(.588,.94),(.631,.97),(.631,1.023),(.612,1.059)],
        ['Wood','Brass','Milk'],26,stretch=.459)
    cup(a,x+.268,d,1.059)
    if details=='tea': cup(a,x-.246,d,1.059,-1,'Lagoon')
    else:
        plate(a,x-.23,d,1.059)
        a.lathe((x-.23,d,1.10),[(.125,0),(.163,.035),(.154,.104),(.11,.141),(.044,.144)],
                ['Oak','Crust','Crust','Jam'],16)

def service_counter(a,x,width):
    a.box((x,1.732,.186),(width-.24,.71,.37),'Ink',.037)
    a.box((x,1.727,.619),(width-.10,.789,.973),'Berry',.083,3)
    for i in range(-10,11):
        a.box((x+i*(width-.32)/21,1.327,.61),((width-.385)/27,.077,.805),'Jam',.033,2)
    a.box((x,1.71,1.103),(width,.948,.169),'Wood',.07,3)
    a.box((x,1.709,1.177),(width+.05,.974,.092),'Oat',.04,3)
    a.box((x,1.28,.203),(width-.23,.046,.054),'Brass')
    for j in range(3):plate(a,x-1.11,2,1.611+j*.055,.323)
    cloche(a,x-.18,1.96,1.611)
    cup(a,x+.83,1.943,1.611)
    # Small stool forward of the counter, well outside the washer's sweep.
    q=x-1.114
    a.lathe((q,.408,0),[(.301,0),(.325,.067),(.149,.132),(.068,.234),
        (.067,.684),(.282,.751),(.342,.789),(.333,.900),(.254,.949)],
        ['Ink','Ink','Brass','Brass','Ink','Brass','Lagoon','Tile'],22)
    a.rod((q,.408,.317),(q,.185,.317),.035,'Ink')
    a.rod((q-.219,.185,.317),(q+.219,.185,.317),.034,'Brass')
    a.box((x,1.271,.633),(.874,.081,.529),'Brass',.039)
    a.box((x,1.215,.633),(.782,.048,.449),'Lagoon',.024)
    a.cameo(x,1.194,.638,.029,[(-.22,.047),(.203,.047),(.159,-.095),(-.116,-.095)],'Milk')
    a.border([(x+.176+.11*sin(i*pi/9),1.173,.005+.63+.063*cos(i*pi/9)) for i in range(10)],.022,'Milk')
    a.rod((x-.253,1.173,.487),(x+.248,1.173,.487),.021,'Milk')

def bistro():
    a=Batch('Office_Back'); lights=Batch('Bistro_Pendants',(3.495,1.744,5.35))
    walls(a,False)
    bay(a,-3.523,3.999,True)
    bay(a,3.49,4.026)
    counter_start=len(a.v)
    service_counter(a,-3.538,3.91)
    # Keep even the decorative coffee badge clear of the swept rear corner.
    for vertex in a.v[counter_start:]: vertex.y+=.074
    booth(a,3.512,3.924,11,False)
    cafe_table(a,2.58,1.497,'tea')
    cafe_table(a,4.396,1.497,'cake')
    pendant(lights,2.536,1.744,3.286,.93,21)
    pendant(lights,4.454,1.744,3.547,.98,2)
    return [a,lights]

def trolley():
    # The cloche and linen ride BELOW the clear, flush hit surface.
    base=Batch('Fixture_Base')
    top=Batch('Fixture_Top',(0,0,1.075))
    top.box((0,0,1.066),(2.,1.35,.122),'Wood',.058,4)
    top.box((0,0,1.10),(1.986,1.342,.052),'Brass',.024,2)
    top.box((0,0,1.123),(1.948,1.302,.054),'Milk',.026,3)
    for sx in (-1,1):
        for sy in (-1,1):
            x=sx*.781; d=sy*.464
            base.lathe((x,d,.115),[(.089,-.052),(.115,-.04),(.115,.04),(.089,.052)],'Ink',20,FRONT)
            base.rod((x,d-.06,.115),(x,d+.06,.115),.052,'Brass',14)
            base.box((x,d,.219),(.106,.06,.114),'Brass')
            base.lathe((x,d,0),[(.087,.308),(.08,.414),(.052,.447),(.049,.856),(.068,.92),(.078,1.005)],
                       ['Brass','Wood','Lagoon','Wood','Brass'],12)
        base.rod((sx*.782,-.47,.66),(sx*.782,.47,.66),.027,'Brass')
    base.box((0,0,.302),(1.842,1.164,.106),'Lagoon',.048,3)
    base.box((0,0,.297),(1.851,1.174,.043),'Brass',.018)
    cloche(base,-.318,-.099,.355,1.114)
    for i in range(3):
        base.box((.444,-.096,.415+i*.107),(.461,.727,.115),'Oat' if i!=1 else 'Jam',.05,3,angle('Z',-4+5*i))
    return [top,base]

def hot_drink(a,x,d,h):
    # Samovar, tap and folding dark handles.
    a.lathe((x,d,h),[(.31,0),(.331,.053),(.30,.12),(.219,.161),(.223,.355),
        (.344,.39),(.367,.543),(.367,1.062),(.389,1.094),(.385,1.136),
        (.203,1.204),(.052,1.215),(.066,1.312),(.041,1.339)],
        ['Ink','Brass','Brass','Wood','Tin','Tin','Tin','Brass','Brass','Lagoon','Lagoon','Ink','Ink'],22)
    a.rod((x,d-.319,h+.473),(x,d-.469,h+.473),.045,'Brass')
    a.rod((x,d-.442,h+.412),(x,d-.442,h+.606),.038,'Ink')
    a.rod((x-.093,d-.442,h+.606),(x+.093,d-.442,h+.606),.038,'Wood')
    for s in (-1,1):
        a.border([(x+s*w,d,h+z) for w,z in ((.344,.964),(.474,.964),(.514,.91),(.514,.815),(.412,.77),(.334,.77))],.036,'Ink')

def fruit_bowl(a,x,y,h):
    a.lathe((x,y,h),[(.141,0),(.217,.044),(.372,.175),(.394,.26),
        (.37,.278),(.324,.183),(.266,.133)],'Milk',18)
    for j in range(6):
        t=j*2*pi/5
        r,h1=(.204,.263) if j<5 else (0,.392)
        a.lathe((x+r*cos(t),y+r*sin(t),h+h1),
            [(.063,-.133),(.129,-.078),(.144,.044),(.113,.114),(.028,.126)],
            'Jam' if j in (1,3,5) else 'Crust',10)

def breakfast():
    a=Batch('Office_Back'); lights=Batch('Bistro_Pendants',(-3.2,1.788,5.35))
    walls(a,True)
    # Morning: narrower paired sunrise windows, shared brunch seating, a service buffet.
    for x in (-4.375,-2.015): bay(a,x,2.218,morning=True,sun=x<-3)
    booth(a,-3.18,4.522,10,True)
    for x,kind in [(-4.37,'cake'),(-2.01,'tea')]:cafe_table(a,x,1.497,kind)
    for x,yaw in [(-4.4,11),(-2.00,29)]:pendant(lights,x,1.788,3.966,.776,yaw)
    # A scalloped morning canopy, not a reskin of lunch service.
    x=3.184
    a.box((x,2.559,2.748),(4.18,.11,2.832),'Wood',.051)
    a.box((x,2.459,2.748),(4.019,.11,2.72),'Mist',.038)
    for j in range(-4,5):a.box((x+j*.45,2.395,2.74),(.019,.024,2.671),'Tile',0)
    for j in range(6):a.box((x,2.394,1.706+j*.437),(4.,.027,.023),'Tile',0)
    for j in range(-5,6):
        q=x+j*.395;c='Lagoon' if j%2 else 'Milk'
        a.box((q,2.111,4.029),(.393,1.041,.114),c,.008,1,angle('X',27))
        a.cameo(q,1.692,3.823,.088,[(.197*cos(i*pi/10),-.202*sin(i*pi/10)-.198)
                for i in range(10,-1,-1)]+[(.197,.028),(-.197,.028)],c)
    a.box((x,1.861,.177),(3.89,.842,.35),'Wood',.05)
    a.box((x,1.881,.657),(4.,1.01,1.098),'Oak',.052,3)
    for j in range(-1,2):
        q=x+j*1.287
        a.box((q,1.375,.657),(1.229,.089,.908),'Wood',.044)
        a.box((q,1.328,.655),(1.108,.039,.781),'Oak')
        a.box((q,1.271,.862),(.39,.101,.063),'Brass')
    a.box((x,1.844,1.248),(4.226,1.172,.163),'Milk',.07,3)
    a.box((x,1.851,1.176),(4.184,1.181,.055),'Brass')
    hot_drink(a,4.403,1.93,1.33)
    fruit_bowl(a,1.839,1.628,1.332)
    for u in range(4):plate(a,3.601,1.79,1.33+u*.061,.26)
    # Two-tier cake stand and individual breakfast rolls.
    a.lathe((2.766,1.823,1.33),[(.197,0),(.215,.04),(.051,.128),(.038,1.049),
        (.075,1.103),(.067,1.166),(.023,1.2)],'Brass',14)
    for q,r in ((1.553,.49),(1.988,.398)):
        plate(a,2.766,1.823,q,r)
        for i in range(5):
            phi=2*pi*i/5
            cx=2.766+.619*r*cos(phi);d=1.823+.619*r*sin(phi)
            a.lathe((cx,d,q+.049),[(.092,0),(.128,.049),(.125,.106),(.068,.156)],
                    ['Oak','Crust','Crust'],10,stretch=.833,yaw=22*i)
    return [a,lights]

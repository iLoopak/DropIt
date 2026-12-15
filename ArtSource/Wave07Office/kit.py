"""Shared architectural construction, reactive furniture and contact table."""
from math import cos, sin, pi
from geometry import V, rot, front, Part, Frame

def room(wall, dado, trim):
    a=Part('Office_Back')
    # Identical framing across floors: cream edge, matching cut line at slab.
    a.box((0,2.71,2.675),(11.94,.28,5.35),wall,.038)
    a.box((0,2.534,.58),(11.48,.10,1.16),dado)
    for h,d,c,w in ((.09,.15,trim,.18),(1.17,.145,trim,.075),
                    (5.16,.22,dado,.15),(5.28,.32,trim,.14)):
        a.box((0,2.535-d/2,h),(11.64,d,w),c,.018)
    for side in (-1,1):
        a.box((side*5.854,.775,2.675),(.292,4.14,5.35),wall,.04,3)
        a.box((side*5.735,.735,.58),(.12,3.98,1.16),dado)
        for h,w,c in ((.09,.18,trim),(1.17,.075,trim),(5.28,.14,trim)):
            a.box((side*5.67,.70,h),(.14,3.90,w),c,.018)
        a.box((side*5.81,-1.208,2.675),(.38,.256,5.35),'Oat',.032,3)
        a.box((side*5.81,-1.33,2.675),(.245,.039,5.21),'Milk',.015)
        a.box((side*5.81,-1.19,.125),(.38,.32,.25),'Ash')
    return a

def window(a,x,w,z=3.45,h=2.50,sun='Wash',trim='Milk',half=0):
    a.box((x,2.50,z),(w+.11,.15,h+.12),trim,.052,3)
    a.box((x,2.405,z),(w-.11,.085,h-.095),'Blue',.015)
    for sign in (-1,1):
        cx=x+sign*w*.241
        a.box((cx,2.36,z),(.46*w,.041,h-.157),sun,.015)
        a.box((cx,2.334,z-.301*h),(.46*w,.025,.306*h),'Mist',.009,1)
    a.box((x,2.295,z),(.058,.17,h-.023),trim,.012)
    a.box((x,2.347,z-h*.5),(w+.22,.315,.11),trim)
    if half:
        a.box((x,2.30,z+h*.5),(w+.22,.271,.16),trim,.035)
        for k in range(half):
            a.box((x,2.284,z+.5*h-.175-.156*k),(w,.18,.045),trim,.012,1,rot(22,'X'))
        a.box((x,2.275,z+.5*h-.155-.156*half),(w,.207,.066),trim,.017)

def clock(a,x,z,r=.47):
    a.cylinder((x,2.38,z),r,.245,'Ink',front,32,b=.025)
    a.cylinder((x,2.258,z),r-.055,.050,'Milk',front,32,b=.014)
    for j in range(12):
        t=j*pi/6
        a.box((x+.765*r*sin(t),2.220,z+.765*r*cos(t)),
              (.022,.025,.08 if j%3==0 else .035),'Ink',0,1,rot(30*j,'Y'))
    for ux,uz in ((.52,.38),(-.39,.26)):
        a.rod((x,2.199,z),(x+ux*r,2.199,z+uz*r),.022,'Ink')
    a.cylinder((x,2.182,z),.051,.045,'Clay',front,12)

def chair(x,d,yaw=0,c='Ocean',back='Blue',swivel=True):
    a=Part('Office_Chair',(x,d,0))
    seat(a,x,d,yaw,c,back,swivel)
    return a

def seat(a,x,d,yaw,c,back,swivel=True):
    f=Frame(a,(x,d,0),yaw)
    if swivel:
        for i in range(5):
            t=i*2*pi/5+pi/2
            q=(.43*cos(t),.43*sin(t),.14)
            f.rod((0,0,.235),q,.046,'Ink')
            f.cyl((q[0],q[1],.083),.083,.112,'Ink',(sin(t),-cos(t),0),12,b=.013)
            f.cyl((q[0],q[1],.083),.032,.121,'Steel',(sin(t),-cos(t),0),10)
        f.cyl((0,0,.40),.078,.44,'Steel')
        f.cyl((0,0,.28),.103,.218,'Ink',b=.017)
        f.cyl((0,0,.50),.096,.05,'Honey')
    else:
        for s in (-1,1):
            f.rod((s*.401,-.305,.65),(s*.401,-.322,.051),.043,'Ink')
            f.rod((s*.401,-.321,.046),(s*.401,.341,.046),.046,'Ink')
            f.rod((s*.401,.334,.046),(s*.401,.333,.63),.041,'Ink')
    f.box((0,0,.609),(.841,.71,.123),'Ink',.056,3)
    f.box((0,0,.69),(.921,.737,.169),c,.082,4)
    for sign in (-1,1):
        f.rod((sign*.306,.298,.61),(sign*.306,.401,1.37),.038,'Ink')
    f.box((0,.375,1.176),(.97,.168,.582),c,.08,4,rot(-7,'X'))
    f.box((0,.303,1.176),(.890,.151,.51),back,.073,4,rot(-7,'X'))
    if swivel:
        for s in (-1,1):
            f.rod((s*.461,.097,.634),(s*.514,.125,.907),.035,'Steel')
            f.box((s*.517,.057,.927),(.126,.465,.092),'Ink',.044,3)

def plant(x,d,scale=1,yaw=0,clay='Clay',fan=False):
    a=Part('Office_Plant',(x,d,0))
    f=Frame(a,(x,d,0),yaw)
    s=scale
    f.cyl((0,0,.30*s),.285*s,.60*s,clay,n=24,r2=.39*s,b=.031*s)
    f.cyl((0,0,.56*s),.41*s,.122*s,clay,n=24,b=.022*s)
    f.cyl((0,0,.625*s),.337*s,.034*s,'Ink',n=24)
    f.cyl((0,0,.11*s),.315*s,.054*s,'Ash',n=24)
    # A ribbed, closed blade: separate arcs arranged around the base, not spheres.
    for j,(reach,high,curl) in enumerate(((.70,1.84,.49),(.59,2.29,.40),(.56,2.45,.31),
                                         (.52,1.58,.27),(.63,1.90,.34),(.28,2.73,.19),
                                         (.39,2.28,.08),(.20,1.70,.22),(.64,2.02,.52))):
        ang=j*2.39
        pts=[]; faces=[]; n=8
        for i in range(n+1):
            k=i/n
            r=(.064+reach*(k if fan else k**1.55))*s
            z=(.586+(high-.586)*k-curl*k**4*(1.15 if fan else .49))*s
            w=(.012+.142*sin(pi*k**(1.46 if fan else 1.1)))*s
            # The leaf section turns with the drooping tip instead of folding inside out.
            dr=reach*(1 if fan else 1.55*k**.55)
            dz=high-.586-4*curl*k**3*(1.15 if fan else .49)
            normal=V((dz,0,-dr)).normalized()
            for u,v in ((-w,0),(0,.045*s),(w,0),(0,-.038*s)):
                radius=r+v*normal.x
                pts.append(f(radius*cos(ang)-u*sin(ang),radius*sin(ang)+u*cos(ang),z+v*normal.z))
            if i:
                for t in range(4):
                    m=i*4+t; b=i*4+(t+1)%4
                    faces.append((m-4,b-4,b,m))
        faces += [(3,2,1,0),tuple(range(4*n,4*n+4))]
        a.shape((0,0,0),pts,faces,('Pine','Leaf','Teal')[j%3])
    return a

def binders(a,x,d,z,colors):
    for i,c in enumerate(colors):
        p=x+.155*i
        h=.664 if i%3 else .704
        a.box((p,d,z+h*.5),(.146,.41,h),c,.012,1)
        a.box((p,d-.21,z+h*.73),(.112,.021,.185),'Milk',.006,1)
        a.cylinder((p,d-.223,z+.138),.031,.021,'Ink',front,10)

def filing(x,d,width=1.5,rows=3,color='Ocean'):
    a=Part('Office_Cabinet',(x,d,0))
    h=.09+.46*rows
    a.box((x,d,.083),(width-.09,.821,.166),'Ink')
    a.box((x,d,.09+h/2),(width,.888,h),color,.04,3)
    for j in range(rows):
        z=.354+j*.46
        a.box((x,d-.447,z),(width-.108,.086,.416),'Teal',.027)
        a.box((x,d-.504,z+.011),(.396,.063,.151),'Ink',.021)
        a.box((x,d-.531,z+.04),(.334,.042,.062),'Milk',.012)
        a.box((x,d-.547,z-.038),(.436,.121,.046),'Steel',.019)
    a.box((x,d,h+.125),(width+.08,.945,.083),'Ash')
    return a,h+.1665

def table():
    # A folding conference table; top contact at 1.15. Strong contrast under the lip.
    top=Part('Fixture_Top',(0,0,1))
    top.box((0,0,1.035),(1.989,1.339,.150),'Ash',.064,4)
    top.box((0,0,1.023),(1.994,1.346,.108),'Kraft',.044,3)
    top.box((0,0,1.098),(2,1.35,.104),'Oat',.041,3)
    top.box((0,0,.926),(1.72,.91,.112),'Ocean',.041)
    for x in (-.632,.632):
        top.cylinder((x,0,.941),.101,.955,'Ink',(0,1,0),20,b=.02)
        top.cylinder((x,0,.941),.062,.971,'Honey',(0,1,0),16,b=.012)
    base=Part('Fixture_Base')
    for s in (-1,1):
        x=.642*s
        base.box((x,0,.136),(.188,1.101,.116),'Ocean',.046,3)
        for end in (-1,1):
            base.cylinder((x,end*.47,.065),.079,.13,'Ink',n=16,b=.018)
            base.box((x,end*.451,.176),(.191,.17,.061),'Steel')
        base.box((x,0,.51),(.145,.259,.72),'Steel',.041,3)
        base.box((x,0,.30),(.182,.291,.312),'Ocean',.036,3)
        base.cylinder((x,0,.873),.123,.34,'Ocean',(0,1,0),20,b=.02)
    base.box((0,0,.474),(1.232,.101,.267),'Ocean')
    for x in (-.4,-.2,0,.2,.4):
        base.box((x,-.052,.473),(.116,.018,.048),'Ink',.008)
    return top,base

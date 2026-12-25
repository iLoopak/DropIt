"""Original 3D audiovisual office furniture for DropIt.

All positions in Blender X/right, Y/toward wall, Z/up. Pass a cabinet's
ground anchor, or the screen's lower mount, to make the same design reusable.
"""
from math import cos, sin, pi
from geometry import V, Part, Frame, rot, front

def oval(f,p,r,col,n=24,rings=12):
    """Closed softly rounded body, including a single vertex at each pole."""
    rx,ry,rz=r
    v=[(0,0,-rz)]
    for j in range(1,rings):
        t=pi*(j/rings-.5)
        v.extend((rx*cos(t)*cos(2*pi*i/n),ry*cos(t)*sin(2*pi*i/n),rz*sin(t)) for i in range(n))
    k=len(v)
    v.append((0,0,rz))
    faces=[]
    for i in range(n):
        q=(i+1)%n
        faces.extend(((0,q+1,i+1),(k,k-n+i,k-n+q)))
        for j in range(rings-2):
            s=1+j*n
            faces.append((s+i,s+q,s+n+q,s+n+i))
    f.a.shape(f(*p),v,faces,col,f.R)

def ring(f,p,r,ri,length,col,axis=front,n=32):
    """Annular bevelled metal ring; an actual hole, not a painted circle."""
    align=V((0,0,1)).rotation_difference(V(axis).normalized()).to_matrix()
    h=length*.50
    b=min(h*.55,(r-ri)*.29)
    profile=[(r-b,-h),(r,-h+b),(r,h-b),(r-b,h),(ri+b,h),(ri,h-b),(ri,-h+b),(ri+b,-h)]
    verts=[(rr*cos(2*pi*j/n),rr*sin(2*pi*j/n),z) for rr,z in profile for j in range(n)]
    faces=[]
    for i in range(len(profile)):
        a,b=i*n,((i+1)%len(profile))*n
        for j in range(n):
            k=(j+1)%n
            faces.append((a+j,a+k,b+k,b+j))
    f.a.shape(f(*p),verts,faces,col,f.R@align)

def screen(anchor=(0,0,0),yaw=0):
    a=Part('Media_Screen',anchor)
    f=Frame(a,anchor,yaw)
    f.box((0,.078,1.138),(5.390,.216,2.276),'Walnut',.100,4)
    f.box((0,-.015,1.159),(5.294,.158,2.212),'Ink',.080,4)
    f.box((0,-.100,1.231),(5.116,.069,1.941),'Glass',.029,3)
    # Large participant and two paired tiles. No maps, branding, text or named people.
    for index,(x,z,w,h,bg,jacket,skin,hair) in enumerate((
        (-.948,1.310,3.090,1.684,'Pine','Teal','Oat','Ink'),
        (1.544,1.728,1.775,.804,'Ocean','Blue','Clay','Ink'),
        (1.544,.869,1.775,.804,'Fog','Ocean','Ash','Walnut'))):
        scale=1 if index==0 else .50
        f.box((x,-.144,z),(w,.041,h),bg,.026,3)
        f.cyl((x-.393*w,-.174,z+.377*h),.039 if index else .045,.032,'Mint',front,12)
        f.box((x+.348*w,-.165,z-.351*h),(.136 if index else .268,.013,.043),'Mist',.009,1)
        local_x=x+(0 if index==0 else -.067)
        st=z-.303*h
        oval(f,(local_x,-.176,st+.075*scale),(.798*scale,.024,.306*scale),jacket,20,10)
        oval(f,(local_x,-.201,st+.566*scale),(.300*scale,.017,.350*scale),skin,20,12)
        oval(f,(local_x-.017*scale,-.213,st+.770*scale),(.307*scale,.016,.183*scale),hair,20,10)
    f.box((0,-.117,.274),(4.928,.036,.125),'Ink',.024)
    for x,col in ((-.36,'Steel'),(-.12,'Steel'),(.12,'Honey'),(.36,'Steel')):
        f.cyl((x,-.150,.273),.046,.029,col,front,14)
    f.box((-.108,-.199,.091),(4.604,.227,.162),'Ink',.058,3)
    f.box((-.108,-.313,.089),(4.210,.034,.077),'Walnut',.015)
    for x in (-1.986,-1.709,-1.432,-1.155,-.878,-.601,.613,.890,1.167,1.444,1.721):
        f.box((x,-.334,.090),(.169,.018,.036),'Steel',.006,1)
    f.cyl((.002,-.343,.083),.029,.026,'Leaf',front,12)
    return a

def camera(anchor=(0,0,0),yaw=0):
    a=Part('Media_Camera',anchor); f=Frame(a,anchor,yaw)
    for s in (-1,1):
        for d in (-1,1):
            # Footprints are limited by the cart, not a hidden gameplay collider.
            f.rod((0,0,.257),(s*.464,d*.409,.198),.063,'Ink',12)
            f.cyl((s*.464,d*.409,.106),.106,.102,'Ink',(1,0,0),20,b=.017)
            f.cyl((s*.464+.043,d*.409,.106),.052,.023,'Steel',(1,0,0),14,b=.004)
    f.cyl((0,0,.260),.265,.204,'Dusk',n=24,b=.034)
    f.cyl((0,0,.924),.092,1.236,'Steel',n=20,b=.013)
    f.cyl((0,0,.849),.119,.450,'Ink',n=20,b=.021)
    f.cyl((0,0,1.512),.16,.182,'Walnut',n=20,b=.021)
    f.cyl((0,0,1.715),.102,.379,'Steel',n=20,b=.011)
    f.box((0,0,1.918),(.821,.653,.238),'Dusk',.086,4)
    f.box((0,-.026,1.992),(.716,.580,.161),'Ink',.059,3)
    # Motorised U with actual fork arms, separate concentric pivots and a forward lens barrel.
    for s in (-1,1):
        f.box((s*.437,.042,2.371),(.167,.376,.765),'Walnut',.057,3)
        f.cyl((s*.447,.049,2.587),.192,.243,'Ink',(1,0,0),24,b=.019)
        f.cyl((s*.559,.049,2.587),.115,.037,'Honey',(1,0,0),24,b=.010)
        f.cyl((s*.592,.049,2.587),.058,.061,'Ink',(1,0,0),16,b=.008)
    f.box((0,.053,2.643),(.816,.648,.697),'Ash',.161,5,rot(-6,'X'))
    f.box((0,.233,2.499),(.579,.255,.262),'Walnut',.056,3)
    f.box((0,-.217,2.667),(.713,.223,.638),'Ink',.104,4)
    for r,d,z,l,col in ((.322,-.315,2.683,.258,'Dusk'),(.281,-.462,2.692,.109,'Ink')):
        f.cyl((-.015,d,z),r,l,col,front,32,b=.025)
    ring(f,(-.015,-.521,2.690),.264,.206,.094,'Steel')
    f.cyl((-.015,-.555,2.69),.210,.065,'Glass',front,32,b=.014)
    f.cyl((.05,-.589,2.753),.066,.015,'Mist',front,20,b=.004)
    f.cyl((.087,-.595,2.710),.029,.015,'Blue',front,12,b=.005)
    f.cyl((.212,-.247,2.925),.066,.046,'Clay',front,16,b=.01)
    f.rod((-.474,.172,1.414),(-.477,.293,1.626),.041,'Ink')
    f.rod((-.477,.293,1.626),(.474,.293,1.626),.049,'Ink')
    f.rod((.474,.293,1.626),(.474,.172,1.414),.041,'Ink')
    return a

def editor(anchor=(0,0,0),yaw=0):
    a=Part('Media_Console',anchor); f=Frame(a,anchor,yaw)
    # Sled feet, sculpted cheek blocks and an upright monitoring bridge.
    for s in (-1,1):
        x=s*1.602
        f.box((x,.035,.075),(.298,.846,.15),'Ink',.046,3)
        f.box((x,.107,.695),(.220,.563,1.262),'Walnut',.052,3,R=rot(6*s,'Y'))
        f.box((x,.010,1.422),(.258,.981,.501),'Ash',.082,3,rot(18,'X'))
    f.box((0,.091,.738),(2.848,.458,.344),'Dusk',.041,3)
    for x in (-1.012,-.506,0,.506,1.012):
        f.box((x,-.146,.778),(.366,.037,.063),'Ink',.015)
    f.box((0,.116,1.419),(3.357,.924,.366),'Walnut',.087,4,rot(22,'X'))
    f.box((0,-.092,1.496),(3.162,.709,.263),'Ink',.058,3,rot(23,'X'))
    f.box((0,-.393,1.364),(3.29,.223,.104),'Walnut',.033,3)
    f.box((0,-.466,1.400),(3.262,.113,.091),'Ash',.030,3)
    # Tented control surface is intentionally pitched towards the real game camera.
    p=(0,-.073,1.650)
    pitch=rot(30,'X')
    def key(x,y,z,sz,m,r=.015):
        q=V(p)+pitch@V((x,y,z))
        f.box(q,sz,m,r,2,pitch)
    key(0,.01,0,(3.062,.690,.13),'Dusk',.035)
    for i in range(9):
        x=-1.328+(.241*i)
        key(x,.007,.079,(.107,.401,.032),'Ink',.013)
        key(x,-.151+(i*7%8)*.039,.109,(.148,.091,.065),'Steel' if i%4 else 'Honey',.015)
        key(x,.269,.079,(.081,.031,.034),'Teal',.008)
    for i in range(3):
        key(.916+i*.188,.208,.099,(.127,.087,.067),'Mint' if i==0 else 'Ash',.018)
    f.cyl((1.104,-.158,1.747),.207,.13,'Ink',(0,-.50,.866),24,b=.017)
    f.cyl((1.104,-.198,1.811),.153,.070,'Steel',(0,-.50,.866),24,b=.018)
    # Separate twin displays, joined as one mesh only after authoring.
    for j,(x,turn) in enumerate(((-.799,5),(.812,-8))):
        q=Frame(a,f(x,.268,1.715),yaw+turn)
        q.box((0,0,.059),(.559,.343,.118),'Ink',.048,3)
        q.box((0,.015,.284),(.156,.148,.429),'Steel')
        q.box((0,.015,.790),(1.432,.263,.863),'Ash' if j==0 else 'Walnut',.093,4)
        q.box((0,-.123,.786),(1.403,.101,.832),'Ink',.073,3)
        q.box((0,-.181,.791),(1.264,.061,.678),'Glass',.046,3)
        if j==0:
            # Simplified waveform with twelve diagonal connecting rods.
            points=[(-.512+i*.093,-.220,.781+h*.065) for i,h in enumerate((0,.1,.4,-1.8,2,.8,-2.62,1.9,-1.1,.35,0,0))]
            q.box((0,-.211,.781),(1.078,.013,.013),'Blue',0)
            for x1,x2 in zip(points,points[1:]):
                q.rod(x1,x2,.015,'Mint',8)
        else:
            q.box((-.265,-.221,.903),(.576,.020,.276),'Blue',.019)
            q.box((-.352,-.235,.898),(.163,.020,.205),'Teal',.016)
            q.box((.332,-.218,.851),(.363,.021,.408),'Ocean',.019)
            for i in range(3):
                q.box((-.364+i*.228,-.231,.625),(.197,.021,.088),('Honey','Mint','Teal')[i],.013)
        q.cyl((.515,-.185,.411),.027,.023,'Leaf',front,12)
    return a

def rack(anchor=(0,0,0),yaw=0):
    a=Part('Media_Rack',anchor); f=Frame(a,anchor,yaw)
    f.box((0,0,.095),(2.135,.91,.19),'Ink',.062,3)
    f.box((0,.036,2.024),(2.155,.978,3.775),'Walnut',.078,4)
    f.box((0,-.457,2.068),(1.947,.147,3.542),'Ink',.052,3)
    f.box((0,.013,3.937),(2.184,.991,.134),'Ash',.045,3)
    f.box((0,-.512,2.936),(1.848,.137,1.657),'Dusk',.034,3)
    for side in (-1,1):
        x=.457*side; center=(x,-.616,3.190)
        f.cyl((x,-.584,3.190),.400,.099,'Ink',front,36,b=.018)
        ring(f,center,.400,.258,.102,'Steel',n=36)
        for k in range(3):
            ang=2*pi*k/3+.21*side
            f.rod((x,-.617,3.19),(x+.306*cos(ang),-.619,3.19+.306*sin(ang)),.053,'Steel',12)
        f.cyl((x,-.672,3.191),.096,.080,'Honey',front,18,b=.019)
        f.cyl((x,-.719,3.191),.043,.032,'Walnut',front,14,b=.005)
    for x,z in ((-.432,2.754),(-.258,2.593),(.00,2.563),(.273,2.59),(.428,2.75)):
        f.cyl((x,-.608,z),.044,.125,'Ink',front,16,b=.009)
    tape=[(-.6,-.680,2.852),(-.432,-.686,2.755),(-.258,-.687,2.598),(.00,-.687,2.568),(.273,-.687,2.594),(.428,-.686,2.751),(.604,-.684,2.851)]
    for p,q in zip(tape,tape[1:]): f.rod(p,q,.017,'Ash',8)
    f.box((0,-.525,2.107),(1.826,.139,.353),'Ocean',.032)
    f.box((-.293,-.604,2.121),(1.043,.041,.191),'Ink',.022)
    for j in range(10):
        f.box((-.753+j*.099,-.630,2.123),(.062,.025,.113 if j<7 else .064),
              'Mint' if j<6 else 'Honey',.009,1)
    f.cyl((.595,-.633,2.112),.116,.139,'Steel',front,24,b=.024)
    f.cyl((.595,-.713,2.112),.076,.046,'Dusk',front,24,b=.009)
    for j,h in enumerate((.563,1.126,1.654)):
        f.box((0,-.515,h),(1.850,.152,.449),'Dusk' if j!=1 else 'Ocean',.031)
        for k in range(7):
            f.box((-.696+k*.224,-.602,h+.071),(.118,.027,.039),'Ink',.008,1)
        f.box((0,-.616,h-.082),(.647,.125,.061),'Steel',.025)
    return a

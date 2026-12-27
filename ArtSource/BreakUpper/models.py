"""Model the actual four solids that fit together, then use their union intact."""
from math import cos, sin, pi, hypot
from meshkit import Part, rot

PREFIX = ('BB_Bistro', 'BB_Apartment')
FRAGMENTS = ('Frame', 'Rack', 'Porcelain', 'Cups'), ('LeftWicker', 'RightWicker', 'Rim', 'Linen')
F = (0,-1,0)

def B(o,p,s,c,b=.021,n=1,R=None):
    o.box(p,s,c,b,n,R)
def C(o,p,r,l,c,d=(0,0,1),n=14,b=.008):
    o.cyl(p,r,l,c,d,n,0 if r<.02 else b)
def R(o,a,b,r,c,n=8):
    o.rod(a,b,r,c,n,edge=0)

def plate(o,x,d,z,r,shell,bead):
    # Small tapered foot, gently shallow ceramic, real profile and rim.
    h=[(.04,.04),(.13,.04),(.50,.048),(.74,.055),(.90,.046),(.985,.012),
       (1,-.002),(.99,-.019),(.954,-.023),(.91,-.017),(.83,.002),(.68,.023),(.08,.034)]
    p=[(r*a,b) for a,b in h]
    o.revolve((x,d,z),p,[shell,shell,shell,bead,shell,shell,shell,bead,shell,bead,shell,shell],16,F)

def cup(o,x,d,z,body,line):
    prof=[(.047,-.103),(.067,-.104),(.083,-.085),(.103,-.030),(.106,.06),
          (.104,.081),(.097,.084),(.087,.074),(.089,.043),(.074,-.061),(.03,-.076)]
    o.revolve((x,d,z),prof,[body]*4+[line]+[body]*5,12)
    # Named components, no detached eyelets or small confetti.
    points=[(x+.086,d,z+.051),(x+.124,d,z+.051),(x+.144,d,z+.023),(x+.147,d,z-.015),
            (x+.128,d,z-.043),(x+.089,d,z-.058)]
    o.tube(points,.019,body,7)
    C(o,(x,d,z-.108),.124,.022,'BistroOat',n=14,b=.006)

def bistro(parts):
    frame,rack,dishes,cups=parts
    for s in (-1,1):
        for d in (-1,1):
            foot=(s*.428,.034+d*.236,.035)
            shoulder=(s*.384,.034+d*.185,.654)
            R(frame,foot,shoulder,.045,'BistroWood',10)
            B(frame,(s*.428,.034+d*.236,.029),(.129,.128,.058),'BistroLagoon',.011)
            C(frame,(s*.394,.034+d*.200,.54),.050,.075,'BistroBrass',n=10,b=.004)
    B(frame,(0,.034,.608),(.946,.622,.091),'BistroLagoon',.031,2)
    B(frame,(0,.030,.684),(1.08,.738,.095),'BistroOak',.037,2)
    B(frame,(0,-.310,.602),(.928,.055,.073),'BistroBerry',.018)
    B(frame,(0,.034,.213),(.772,.411,.069),'BistroLagoon',.024,2)
    for x in (-.287,0,.287):
        B(frame,(x,.034,.255),(.198,.417,.031),'BistroOak',.012)
    for s in (-1,1):
        B(frame,(s*.38,.034,.367),(.073,.491,.061),'BistroBrass',.011)
    # Removable shallow wash-rack with visible carrying holes.
    B(rack,(0,.016,.762),(.952,.566,.061),'BistroBerry',.023,2)
    B(rack,(0,-.251,.822),(.928,.041,.080),'BistroJam',.013,2)
    B(rack,(0,.257,.809),(.928,.040,.066),'BistroJam',.013,2)
    for side in (-1,1):
        R(rack,(side*.441,-.201,.79),(side*.441,-.095,.91),.026,'BistroBerry',8)
        R(rack,(side*.441,-.095,.91),(side*.441,.114,.91),.027,'BistroBerry',8)
        R(rack,(side*.441,.114,.91),(side*.441,.224,.792),.026,'BistroBerry',8)
    for d in (-.153,-.003,.145):
        B(rack,(-.156,d,.806),(.352,.047,.045),'BistroTin',.010)
    plate(dishes,-.162,.174,.907,.243,'BistroMilk','BistroBlue') # exact Y = 1.15
    plate(dishes,-.194,.036,.902,.223,'BistroOat','BistroLagoon')
    plate(dishes,-.212,-.113,.898,.204,'BistroMilk','BistroLagoon')
    cup(cups,.226,.139,.907,'BistroLagoon','BistroBrass')
    cup(cups,.282,-.126,.905,'BistroMilk','BistroLagoon')
    # Stand and lift-out rack touch, cups sit on the tray, and the tallest
    # disc touches the same base rather than intersecting the wood block.
    for p in frame.v:p.z*=.823
    for p in rack.v:p.z-=.129
    for p in cups.v:p.z-=.122

def arcBand(o,theta0,theta1,y,w,d,h,thickness,c,steps):
    # Four closed cross-section corners swept over an elliptical basket arc.
    v=[]; f=[]
    for i in range(steps+1):
        q=theta0+(theta1-theta0)*i/steps
        for radx,radd,yy in ((w,d,y-h*.5),(w+thickness,d+thickness,y-h*.5),
                             (w+thickness,d+thickness,y+h*.5),(w,d,y+h*.5)):
            v.append((radx*cos(q),.028+radd*sin(q),yy))
    for k in range(steps):
        for j in range(4):
            q=(j+1)%4;i=k*4
            f.append((i+j,i+q,i+q+4,i+j+4))
    f+=[tuple(reversed(range(4))),tuple(range(steps*4,steps*4+4))]
    o.add((0,0,0),v,f,c)

def curvedLinen(o):
    # Uneven weighted drape, two solid faces and a closed textile border.
    rows=[(.086,1.103,.020),(-.082,1.099,.022),(-.297,1.059,.024),
          (-.361,.988,.022),(-.361,.914,.025),(-.361,.839,.018),(-.361,.778,.024)]
    n=7
    v=[]; f=[]; paint=[]
    for q in (0,-1):
        for r,(d,y,w) in enumerate(rows):
            # Offset along the local cloth normal, not diagonally through
            # this curve: a constant extension can flip at the folded lip.
            a,b=rows[max(0,r-1)],rows[min(len(rows)-1,r+1)]
            dd,dy=b[0]-a[0],b[1]-a[1]
            length=hypot(dd,dy)
            for i in range(n):
                u=i/(n-1)
                v.append((-.322+.564*u+.016*r,.012+d+q*.023*dy/length,
                    y+w*sin(5*pi*u+.56*r)+.027*u-q*.023*dd/length))
    end=len(rows)*n
    for l in (0,end):
        for row in range(len(rows)-1):
            for j in range(n-1):
                k=l+row*n+j
                f.append((k,k+1,k+n+1,k+n))
                paint.append('HomeCream' if row==4 else 'HomeLake')
    ring=(list(range(n))+[i*n+n-1 for i in range(1,len(rows))]+
          [i for i in range(end-2,end-n-1,-1)]+[(r*n) for r in range(len(rows)-2,0,-1)])
    for i,k in enumerate(ring):
        j=ring[(i+1)%len(ring)]
        f.append((k,j,j+end,k+end));paint.append('HomeLake')
    o.add((0,0,0),v,f,paint)

def apartment(parts):
    left,right,rim,linen=parts
    for side,o,start,end in ((-1,left,pi/2+.011,3*pi/2-.011),(1,right,-pi/2+.011,pi/2-.011)):
        # Open slats read from the actual cutaway distance; the lightly
        # irregular weave does not read as uniform noise or opaque boxes.
        for i in range(9):
            q=start+(end-start)*(i+.48)/9
            a=(.386*cos(q),.028+.246*sin(q),.121+.009*(i%2))
            b=(.478*cos(q),.028+.293*sin(q),.919+.008*(i%3))
            o.tube([a,((a[0]+b[0])*.5+.009*side,(a[1]+b[1])*.5,.53),b],
                [(.033,.023),(.035,.025),(.034,.026)],'HomeBirch' if (i%3)==0 else 'HomeOak',7)
        for k,(y,w,d,h) in enumerate(((.168,.399,.254,.067),(.365,.422,.267,.045),
                                     (.595,.444,.282,.052),(.838,.480,.295,.088))):
            arcBand(o,start,end,y,w,d,h,.025,'HomeWalnut' if k%3==0 else 'HomeBirch',12)
        for dep in (-1,1):
            B(o,(side*.263,.028+dep*.191,.054),(.129,.108,.108),'HomeWalnut',.019)
        B(o,(side*.179,.028,.125),(.345,.457,.069),'HomeWalnut',.022,3)
        B(o,(side*.159,.034,.281),(.273,.313,.288),'HomeSage',.040,2) # linen seen through weave
        B(o,(side*.234,.042,.679),(.283,.230,.055),'HomeMint',.017)
    for i in range(4):
        # Four independently cut lips create a deliberate corner join.
        q=i*pi*.5
        arcBand(rim,q+.003,q+pi*.5-.003,.944,.477,.299,.082,.056,'HomeBirch',10)
    for side in (-1,1):
        pts=[(side*.511,-.110,.941),(side*.522,-.071,1.006),(side*.522,.021,1.032),
             (side*.521,.136,1.000),(side*.511,.178,.942)]
        rim.tube(pts,.017,'HomeWalnut',9)
    B(linen,(-.018,.034,.988),(.763,.477,.130),'HomeMint',.056,3,R=rot('Z',-4))
    B(linen,(.041,.124,1.075),(.668,.353,.150),'HomeLake',.064,3)
    B(linen,(.151,.153,1.049),(.102,.314,.161),'HomeCream',.025,3)
    curvedLinen(linen)

def author():
    for idx,assemble in enumerate((bistro,apartment)):
        key=PREFIX[idx]
        parts=[Part(f'{key}_Piece{k:02d}') for k in range(1,5)]
        assemble(parts)
        # Intact is not a visual approximation of its spawned pieces. The
        # rest pose is the exact same triangles, colors and local frame.
        whole=Part(key+'_Intact')
        for p in parts:
            whole.add((0,0,0),p.v,p.f,p.m)
        yield key,[whole,*parts]

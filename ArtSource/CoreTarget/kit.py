"""One original DropIt hot core with an independently certified contact crown."""
from meshkit import Part, V
from math import cos,sin,pi,sqrt,acos
from random import Random

RADIUS=(4.60,1.85,1.65) # Blender X, depth, height. Export Unity X/Y/Z.
PAINT={
 'CTNight':('#301A22',.18,0),
 'CTCoal':('#53262A',.21,0),
 'CTOxide':('#7D3530',.26,0),
 'CTCrust':('#A5412F',.26,0),
 'CTLava':('#D35026',.23,.025),
 'CTSeam':('#ED681E',.22,.11),
 'CTEmber':('#FF9632',.21,.26),
 'CTGold':('#FFC358',.18,.38),
 'CTHeart':('#FFE196',.17,.54),
}

rng=Random(51380)
a=pi*(3-sqrt(5))
CELLS=[]
for i in range(32):
    z=(2*(i+.51)/32-1)*.92+rng.uniform(-.041,.041)
    t=i*a+rng.uniform(-.14,.14);r=sqrt(1-z*z)
    CELLS.append((r*cos(t),r*sin(t),z,rng.uniform(-.06,.07)))

def melt(x,y,z):
    # Coarsely folded, warped tectonic cells. Only the exposed edges are
    # bright; a tighter planar pattern would look like a glowing golf ball.
    a=x+.086*sin(8*y+2*z)+.039*sin(19*y-5*z)
    b=y+.107*sin(7*x-3*z)+.038*sin(16*z+4*x)
    c=z+.098*sin(8*x+7*y)+.034*sin(18*x+z)
    scores=sorted((-(a*cx+b*cy+c*cz)+w for cx,cy,cz,w in CELLS))
    crust=scores[1]-scores[0]
    ribbon=abs(.89*sin(5.2*x+8.1*z+3.1*y+1.35*sin(x*5-y*3))+.29*cos(12.0*y-6.1*z+3*x))
    pulse=.53+.21*sin(11*x+5*y-z)+.13*sin(21*z-7*x)+.10*cos(43*y+11*x)+.04*sin(73*z)
    crown=.30+.34*z+.13*sin(3*x-4*y)+.10*cos(7*x+1.4*z)
    special=max(0,(.123-crust)*4.3)+max(0,(.144-ribbon)*1.8)
    return .31*pulse+.26*crown+special,crust

def shell():
    out=Part('CT_Core');n=112;k=56
    unit=[];verts=[];faces=[]
    def vertex(x,y,z):
        _,edge=melt(x,y,z)
        # Only shallow indentations, never growing a false contact horn.
        notch=min(1.,edge/.05)*.0057
        d=1-notch*(1-z*z)*(0.75+.25*sin(16*x+3*y))
        unit.append((x,y,z));verts.append((d*x*RADIUS[0],d*y*RADIUS[1],d*z*RADIUS[2]))
    vertex(0,0,-1)
    for j in range(1,k):
        t=pi*(j/k-.5)
        for i in range(n):
            ph=i*2*pi/n
            vertex(cos(t)*cos(ph),cos(t)*sin(ph),sin(t))
    top=len(verts);vertex(0,0,1)
    for i in range(n):
        q=(i+1)%n
        faces.append((0,q+1,i+1));faces.append((top,top-n+i,top-n+q))
        for j in range(k-2):
            b=j*n+1;corners=(b+i,b+q,b+n+q,b+n+i)
            if (i+j)&1:faces.extend(((corners[0],corners[1],corners[3]),(corners[1],corners[2],corners[3])))
            else:faces.extend(((corners[0],corners[1],corners[2]),(corners[0],corners[2],corners[3])))
    ids=list(PAINT);marks=[]
    for f in faces:
        x,y,z=(sum(unit[i][a] for i in f)/len(f) for a in range(3));q,e=melt(x,y,z)
        plate=q+z*.10+.061*sin(15*(x+z)+9*y)
        cut=(.16,.228,.307,.426,.541,.665,.776,.893)
        paint=sum(plate>w for w in cut)
        if e>.15 and z<-.22 and paint<5:paint=max(0,paint-1)
        marks.append(ids[paint])
    out.add((0,0,0),verts,faces,marks)
    # A few three-dimensional cooling rims crown the frontal side and low
    # flanks. These minute welded-style tubes are part of the one visual mesh,
    # never on the central crown over which the actual washer can impact.
    def section(x,h):
        u=x/RADIUS[0];w=h/RADIUS[2]
        depth=-RADIUS[1]*sqrt(max(.001,1-u*u-w*w))
        # The radii are honoured: put each seam less than 2cm outboard.
        return (x,depth*.992-.018,h)
    for i,(l,r,h,scale) in enumerate(((-3.92,-2.62,-.13,.45),(2.65,3.98,-.19,.43),
                                      (-2.65,.18,-1.02,.16),(-1.22,1.12,-.67,.31),(.98,2.52,-.96,.14))):
        steps=37;ps=[];rs=[];cs=[]
        for j in range(steps):
            t=j/(steps-1);x=l+(r-l)*t
            y=h+scale*(sin(pi*t)**.8)*(sin(5.3*t+.57*i)*.67+.26*cos(13.5*t+1.2*i))
            ps.append(section(x,y));rs.append((.007+.030*sin(pi*t)**.74)*(1+.19*sin(31*t+i)))
            cs.append('CTGold' if (j*7+i)%19<5 else 'CTEmber' if (j+i)%7<5 else 'CTSeam')
        out.tube(ps,rs,cs,7)
    return out

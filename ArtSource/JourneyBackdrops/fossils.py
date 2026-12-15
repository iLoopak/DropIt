"""Recessed authored fossil stamps. Geometry is emission ink, not part of play."""
from math import cos,sin,pi,tau
from plates import interpolate


def stamp(p,origin,scale,tilt,colors,kind):
    rock,shadow,bone,light=colors
    x,z=origin
    a,b=cos(tilt),sin(tilt)
    def t(u,v):
        return x+scale*(u*a-v*b),z+scale*(u*b+v*a)
    def stroke(points,width,color,alpha=1.):
        p.seam([t(u,v) for u,v in points],width*scale,color,alpha)
    def shape(points,color,alpha=1.):
        p.add([t(u,v) for u,v in points],color,alpha)
    def lozenge(cx,cy,w,h,c,n=22):
        shape([(cx+w*cos(tau*j/n),cy+h*sin(tau*j/n)) for j in range(n)],c)
    if kind=="ammonite":
        # Surface rim is broken and skewed, with low silt tone at the outer edge.
        lozenge(-.03,.026,.64,.447,rock,26)
        q=[]
        for i in range(81):
            u=i/80
            ang=-.49+5.0*pi*u
            radius=.595*(.079+.921*(1-u)**1.37)
            q.append((radius*cos(ang),.68*radius*sin(ang)))
        stroke(q,.114,shadow,.94)
        stroke([(u+.008,v+.014) for u,v in q],.082,bone,.72)
        stroke([(u+.009,v+.027) for u,v in q],.022,light,.61)
        # Riblets follow the larger whorl; fade them inward as fossil thins.
        for i in range(19):
            u=(.038+i*.028)
            ang=-.49+5*pi*u
            radius=.595*(.079+.921*(1-u)**1.37)
            w=.067*(1-.66*u)
            d1=[((radius-w)*cos(ang-.11),.68*(radius-w)*sin(ang-.11)),
                (radius*cos(ang),.68*radius*sin(ang)),
                ((radius+w)*cos(ang+.057),.68*(radius+w)*sin(ang+.057))]
            stroke(d1,.025,light,.62)
        # Groove interrupted by a subtle unrelated fracture in the host shale.
        stroke([(-.54,-.27),(-.32,-.22),(-.234,-.125),(-.12,-.17),(.024,-.07)],.023,shadow,.42)
    else:
        # Weathered ribs emerge from an incomplete spine, not a fully isolated
        # white skeleton. Rotated to recede into the surrounding rock face.
        shape([(-.98,.12),(-.70,.47),(-.35,.61),(.27,.53),(.76,.38),(.91,.18),
               (.67,-.14),(.16,-.28),(-.45,-.27),(-.88,-.11)], rock,.87)
        q=[(-.81,.294),(-.655,.36),(-.47,.38),(-.29,.34),(-.108,.284),(.059,.267),
           (.228,.29),(.413,.369),(.566,.374),(.715,.324)]
        stroke(q,.091,shadow,.92)
        stroke([(u+.013,v+.018) for u,v in q],.050,bone,.76)
        for i,(u,v) in enumerate(q[1:9]):
            lozenge(u,v+.013,.067,.039,bone,14)
            if i==0:continue
            k=1-.065*abs(3-i)
            arc=[(u,v),(u+.05*k,v-.13*k),(u+.11*k,v-.247*k),
                 (u+.111*k,v-.381*k),(u+.044*k,v-.495*k),
                 (u-.068*k,v-.541*k+(.05 if i==6 else .0))]
            if i in (3,6):arc=arc[:-1]
            stroke(arc,.052,shadow,.90)
            stroke([(j+.012,l+.014) for j,l in arc],.023,light,.58)
        stroke([(-.42,-.237),(-.27,-.191),(-.033,-.253),(.276,-.203),(.48,-.165)],.019,shadow,.59)


def deposit(far,deep):
    """Applied to Far only; near cliffs may naturally occlude parts of the print."""
    if deep:
        molds=[((-1.326,.086),.543,-.202,("#5b5360","#483f50","#887572","#a68c7f"),"ribs"),
               ((1.281,-.042),.519,.23,("#595361","#484050","#847475","#a4897d"),"ammonite"),
               ((-2.092,-.44),.314,-.284,("#575060","#463d48","#7c6a69","#9b827a"),"ammonite")]
    else:
        molds=[((1.378,.045),.432,-.291,("#43606a","#344e59","#637b7c","#879897"),"ammonite"),
               ((-1.383,-.097),.331,.22,("#405b64","#324953","#526a70","#748b87"),"ribs")]
    for p,s,a,c,k in molds:
        stamp(far,p,s,a,c,k)

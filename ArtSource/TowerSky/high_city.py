"""Original tower silhouettes for an elevated a.m. view; the ground is out of frame."""
import math
import random

WIDTH, HEIGHT = 5.12,3.36
SIZE = (1024,672)
LOW = -1.70
colors={
    'Veil': '#ACC0CC', 'FarGlass': '#98B0C0','FarLight': '#ABBCCA','FarShadow': '#88A3B5',
    'FarRoof': '#AABDCB','NearWindow': '#718A9A','NearGlass': '#839CAB','NearGlassLight': '#91A7B4',
    'NearWall': '#A3AAA9','NearRoof': '#ABB8BF','NearBright': '#B6BFC2','NearTint': '#8397A3',
    'Crown': '#879EAD','Shadow': '#738C9E','Stripe': '#A9B6BA','Steel': '#9DAAB3','Glint': '#B6C5CB',
    'Band': '#93A4A9','Ridge': '#8AA4B6','DeepVeil': '#A2B8C6',
}

def front(x0,x1,top,c,y0=LOW):
    return c,[(x0,y0),(x1,y0),(x1,top),(x0,top)]

def tower(cx,w,z,depth,main,side,roof,pattern,spire=False):
    a,b=cx-w*.5,cx+w*.5
    cfg=[]
    dz=.18*depth
    cfg.append(front(a,b,z,main))
    cfg.append((side,[(b,LOW),(b+depth,LOW),(b+depth,z+dz),(b,z)]))
    cfg.append((roof,[(a,z),(b,z),(b+depth,z+dz),(a+depth,z+dz)]))
    if pattern=='stack':
        ra=a+w*.14;rb=b-w*.14
        g=z+.144
        d=depth*.8
        cfg.append(front(ra,rb,g,'NearGlassLight',z-.008))
        cfg.append((side,[(rb,z),(rb+d,z+.16*d),(rb+d,g+.16*d),(rb,g)]))
        cfg.append((roof,[(ra,g),(rb,g),(rb+d,g+.16*d),(ra+d,g+.16*d)]))
        for i in range(5):
            q=ra+(rb-ra)/5*(i+.22)
            cfg.append(front(q,q+.005,g-.014,'NearBright',z+.017))
    if pattern in ('deck','terrace'):
        alt=z+.064 if pattern=='deck' else z+.041
        q=a+.025;r=q+.22*w
        cfg.append(front(q,r,alt,'NearBright',z+.004))
        cfg.append((side,[(r,z),(r+.019,z+.005),(r+.019,alt+.006),(r,alt)]))
        cfg.append((roof,[(q,alt),(r,alt),(r+.019,alt+.006),(q+.019,alt+.006)]))
        if w>.25:
            q=b-.129
            cfg.append(front(q,q+.031,z+.045,'Stripe',z+.007))
            cfg.append((roof,[(q,z+.045),(q+.031,z+.045),(q+.05,z+.05),(q+.019,z+.05)]))
    if spire:
        p=cx+w*.22
        h=z+(.144 if pattern=='stack' else .008)
        cfg.append(front(p-.004,p+.004,h+.105,'Steel',h))
        cfg.append(front(p-.012,p+.011,h+.073,'Stripe',h+.067))
    if pattern in ('faint','shadow'):
        return cfg
    if pattern in ('rail','deck'):
        n=max(3,round(w/.063))
        for k in range(n):
            xa=a+(k+.5)*w/n
            cfg.append(front(xa-.004,xa+.004,z-.022,'NearTint'))
    if pattern in ('deck','terrace','rail','stack'):
        n={'deck':11,'terrace':10,'rail':12,'stack':10}[pattern]
        delta={'deck':.083,'terrace':.093,'rail':.076,'stack':.103}[pattern]
        for j in range(n):
            p=z-.063-(j+.21)*delta
            if pattern=='terrace':
                for i in range(3):
                    a2=a+w*(.1+.30*i)
                    if (j*7+i*3)%11!=0:
                        cfg.append(front(a2,a2+w*.156,p,'NearWindow',p-.031))
            else:
                r=p-.011
                cfg.append(front(a+.012,b-.012,p,'Stripe' if j%4==0 else 'Band',r))
                cfg.append((side,[(b,p),(b+depth,p+.18*depth),(b+depth,r+.18*depth),(b,r)]))
            if j in (3,7) and pattern=='rail':
                cfg.append(front(a,b,p+.002,'NearRoof',p-.019))
    return cfg

def distant_city():
    rng=random.Random(3842682)
    arr=[]
    # Soft distant modern skyline: towers' bases fade behind a high cloud deck.
    for i in range(39):
        x=-2.56+i*.13+rng.uniform(-.038,.037)
        w=rng.uniform(.058,.136)
        z=-.46+.22*rng.random()**1.8
        if i%7==0:z+=.185
        if abs(x)<.79:z-=.076
        arr.extend(tower(x,w,z,.015+.02*rng.random(),'FarGlass','FarShadow','FarRoof','faint',False))
        if i%6==2:arr.append(front(x-.003,x+.003,z+.055,'FarGlass',z))
    for cx,w,z,d in [(-2.10,.19,-.47,.05),(-1.87,.14,-.38,.043),
                    (-.53,.22,-.48,.055),(-.32,.19,-.51,.040),
                    (.35,.205,-.52,.045),(.59,.16,-.45,.042),
                    (1.90,.17,-.48,.045),(2.14,.20,-.35,.043)]:
        arr.extend(tower(cx,w,z,d,'FarLight','FarGlass','FarRoof','faint'))
    return arr

def nearer_roofs():
    arr=[]
    for cx,w,z,d,c,s,r,p,a in [
        (-2.44,.35,-.25,.085,'NearGlassLight','Shadow','NearRoof','rail',True),
        (-1.985,.29,-.39,.073,'NearGlass','NearTint','NearRoof','deck',False),
        (-1.623,.36,-.18,.096,'NearGlassLight','Shadow','NearBright','rail',False),
        (-1.255,.30,.03,.095,'NearGlass','Shadow','NearRoof','stack',True),
        (-.92,.17,-.34,.056,'NearWall','NearTint','NearBright','terrace',False),
        (-.62,.21,-.57,.055,'NearGlass','NearTint','NearRoof','faint',False),
        (.57,.207,-.57,.057,'NearGlassLight','Shadow','NearBright','deck',False),
        (.88,.226,-.34,.072,'NearGlassLight','Shadow','NearRoof','deck',False),
        (1.15,.22,-.275,.06,'NearGlassLight','NearTint','NearBright','rail',True),
        (1.46,.337,.104,.09,'NearGlass','Shadow','NearBright','deck',False),
        (1.86,.30,-.24,.088,'NearWall','NearTint','NearBright','terrace',False),
        (2.19,.24,-.36,.064,'NearGlassLight','Shadow','NearRoof','rail',False),
        (2.48,.31,-.22,.087,'NearGlass','NearTint','NearRoof','stack',True),
    ]:
        arr.extend(tower(cx,w,z,d,c,s,r,p,a))
    return arr

sky_stops = [
    (0.0, '#B1C5D1'), (.34, '#CDDCE0'), (.46, '#B9CFDA'),
    (.56, '#A2BECF'), (.79, '#799EB7'), (1.0, '#648EA9'),
]
# Wisps and a lower cloud bank sell altitude without showing streets.
clouds=[
    (-1.89,.529,.49,.055,.26),(-1.48,.56,.58,.087,.31),(-1.02,.52,.53,.048,.29),
    (.91,.674,.32,.052,.25),(1.21,.70,.46,.076,.27),(1.66,.657,.58,.061,.30),
    (-1.51,-.47,.51,.084,.39),(-1.05,-.42,.51,.057,.37),(-.57,-.46,.65,.081,.40),
    (.46,-.44,.70,.099,.36),(1.16,-.43,.57,.068,.37),(1.68,-.46,.57,.054,.36),
]

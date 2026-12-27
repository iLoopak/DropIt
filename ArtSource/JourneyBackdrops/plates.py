"""Original DropIt parallax ink. Coordinate convention: game viewport height = 2.
No runtime dependencies; shape emission is a render plate, not gameplay geometry.
"""
from __future__ import annotations

from dataclasses import dataclass
from math import cos, sin, tau
from random import Random

from town_day_reference import silhouette as hill_town, colors as town_pigments

WIDTH, HEIGHT = 5.12, 3.36
PIXELS = (1024, 672)
EDGE_X, EDGE_Y = WIDTH / 2 + 0.02, HEIGHT / 2 + 0.02


def interpolate(a: str, b: str, t: float) -> str:
    a, b = a.removeprefix("#"), b.removeprefix("#")
    assert len(a) == len(b) == 6 and 0 <= t <= 1
    return "#" + "".join(f"{round(int(a[i:i+2],16)*(1-t)+int(b[i:i+2],16)*t):02x}" for i in (0, 2, 4))


@dataclass(frozen=True)
class Shape:
    points: tuple[tuple[float, float], ...]
    inks: tuple[str, ...]
    opacity: float


class Plate(list[Shape]):
    def add(self, points, ink, opacity=1.0):
        points = tuple(points)
        if len(points) < 3 or len(set(points)) != len(points):
            raise ValueError(f"degenerate polygon {points}")
        inks = ((ink,) * len(points)) if isinstance(ink, str) else tuple(ink)
        assert len(points) == len(inks) and 0 < opacity <= 1
        self.append(Shape(points, inks, opacity))

    def rect(self, x, y, w, h, ink, opacity=1.0):
        if w > 0 and h > 0:
            self.add(((x,y),(x+w,y),(x+w,y+h),(x,y+h)), ink, opacity)

    def gradient(self, stops):
        assert len(stops) >= 2
        for (z0, p0), (z1, p1) in zip(stops, stops[1:]):
            self.rect(-EDGE_X,z0,EDGE_X*2,z1-z0,(p0,p0,p1,p1))

    def ellipse(self, x, y, w, h, ink, opacity=1.0, n=32, phase=0.0, ripple=0.0):
        points = []
        for i in range(n):
            angle = tau*i/n
            r = 1+ripple*(sin(3*angle+phase)+0.4*cos(7*angle-phase))
            points.append((x+w*r*cos(angle),y+h*r*sin(angle)))
        self.add(points,ink,opacity)

    def stroke(self, a, b, weight, ink, opacity=1.0):
        dx=b[0]-a[0];dy=b[1]-a[1]
        l=(dx*dx+dy*dy)**.5
        if l<.0005:
            return
        nx=-dy*weight/(2*l);ny=dx*weight/(2*l)
        self.add(((a[0]+nx,a[1]+ny),(b[0]+nx,b[1]+ny),(b[0]-nx,b[1]-ny),(a[0]-nx,a[1]-ny)),ink,opacity)

    def seam(self, points, weight, ink, opacity=1.0):
        for a,b in zip(points,points[1:]):
            self.stroke(a,b,weight,ink,opacity)


def airmass(stops, banks):
    p=Plate()
    p.gradient([(-EDGE_Y,stops[0]),(-.51,stops[1]),(.14,stops[2]),(.82,stops[3]),(EDGE_Y,stops[4])])
    for i,(x,y,w,h,k) in enumerate(banks):
        # Subtle wide wisps. No stock haze, noise overlay or spotlight.
        for j in range(3):
            p.ellipse(x+.041*j,y+.012*j,w*(1-.12*j),h*(1-.11*j),
                "#e2e4d7",k*(.19+.078*j),n=38,phase=.7*i,ripple=.075)
    return p


def sloping_face(p,a,b,base,top,d,sun,shadow,roof,low,side=1):
    """Two faces, elevation gradient and a separately lit top; no billboard trick at the base."""
    u=side*d;rise=d*.21
    p.add(((a,base),(b,base),(b,top),(a,top)),(low,low,sun,sun))
    f=b if side>0 else a
    p.add(((f,base),(f+u,base+rise),(f+u,top+rise),(f,top)),(low,low,shadow,shadow))
    p.add(((a,top),(b,top),(b+u,top+rise),(a+u,top+rise)),roof)


def penthouse(p,c,w,h,d,f,main,side,roof,kind):
    ax=c-w/2;bx=c+w/2
    low=interpolate(main,f,.36)
    sloping_face(p,ax,bx,-EDGE_Y,h,d,main,side,roof,low)
    if kind=="atrium":
        # Recessed top floors, with a second smaller mechanical cap.
        sloping_face(p,ax+w*.18,bx-w*.17,h+.001,h+.125,d*.73,
                     interpolate(main,roof,.42),side,roof,low)
        p.rect(c-.012,h+.126,.025,.071,side)
        p.rect(c-.014,h+.185,.049,.008,roof)
    elif kind=="garden":
        p.rect(ax+.008,h+.012,w*.72,.012,roof)
        for t in (.20,.34,.52,.65):
            p.ellipse(ax+w*t,h+.037+.008*cos(28*t),w*.12,.028,"#80978f",n=18,ripple=.14)
        sloping_face(p,ax+w*.65,bx-w*.04,h+.011,h+.098,d*.48,roof,side,main,low)
    elif kind=="stone":
        p.rect(ax,h-.013,w,.019,roof)
        p.rect(c-.041,h+.017,.14,.037,main)

    rows={"atrium":17,"garden":15,"stone":13,"longpane":19,"shadow":0}[kind]
    if not rows:return
    pitch={"atrium":.105,"garden":.116,"stone":.139,"longpane":.083}[kind]
    glass=interpolate(main,"#658698",.45)
    trim=interpolate(main,roof,.57)
    for row in range(rows):
        z=h-.061-row*pitch
        if z< -EDGE_Y:break
        fade=min(.65,row*.036)
        i_glass=interpolate(glass,f,fade)
        i_trim=interpolate(trim,f,fade*.9)
        if kind in ("atrium","longpane"):
            p.rect(ax+w*.035,z-.013,w*.93,.033,i_glass)
            p.rect(ax+.004,z-.021,w-.008,.005,i_trim)
            for i in range(1,5 if kind=="atrium" else 7):
                x=ax+(w*i)/(5 if kind=="atrium" else 7)
                p.rect(x,z-.012,.004,.031,i_trim)
            p.stroke((bx,z-.009),(bx+d,z+.21*d-.009),.010,i_trim)
        if kind in ("garden","stone"):
            for i in range(4 if kind=="stone" else 3):
                x=ax+w*(.121+i*(.213 if kind=="stone" else .28))
                shade=interpolate(i_glass,i_trim,.28) if (row*17+i*7)%23==5 else i_glass
                p.rect(x,z-.022,w*(.102 if kind=="stone" else .171),.038,shade)
                p.rect(x-.004,z-.029,w*(.102 if kind=="stone" else .171)+.010,.007,i_trim)
            if (row+1)%3==0:
                p.rect(ax,z-.058,w,.012,i_trim)


def midtown():
    # Echo the high-rise plate's broad blue upper atmosphere into a closer facade view.
    sky=airmass(("#aebfc6","#c0cfd2","#b4cbd2","#8cacbf","#799eb4"),
        [(-1.95,.68,.67,.092,.24),(-1.52,.62,.56,.054,.21),(1.39,.81,.56,.075,.22),(2.07,.70,.65,.082,.23)])
    far=Plate();near=Plate()
    rng=Random(471968)
    for i in range(32):
        x=-2.62+.168*i+rng.uniform(-.041,.033)
        w=rng.uniform(.122,.214)
        y=rng.uniform(-.66,-.24)+(0.16 if i%7==3 else 0)
        if abs(x)<.57:y-=.08
        c=rng.choice(("#9bb0b9","#aabdc4","#a1b6c0","#a9b5b6"))
        sloping_face(far,x-w/2,x+w/2,-EDGE_Y,y,rng.uniform(.032,.068),
                      c,"#94aab6","#aebec4","#aebfc6")
        if i%7==3:far.rect(x+w*.16,y,.006,.071,"#93aeb9")
    for x,w,y,d,kind in [(-2.28,.37,-.28,.08,"stone"),(-1.77,.24,.135,.06,"longpane"),
        (-1.30,.35,-.242,.077,"stone"),(-.70,.22,-.36,.063,"garden"),(.52,.21,-.37,.074,"shadow"),
        (.94,.37,-.17,.078,"longpane"),(1.47,.36,.069,.077,"longpane"),(1.97,.34,-.16,.071,"stone"),
        (2.43,.34,.076,.067,"garden")]:
        penthouse(far,x,w,y,d,"#a4b9c3","#99afb9","#93a9b5","#acbec5",kind)
    # Different silhouettes and widths at the edges; buildings go out the bottom,
    # visible roofs remain out of reach, the middle stays quiet behind the slice.
    for x,w,y,d,face,dim,roof,kind in [
        (-2.43,.50,.215,.105,"#94a8af","#809aa6","#a5b6b9","stone"),
        (-1.965,.42,-.071,.102,"#859eac","#768f9e","#a5b6bc","longpane"),
        (-1.503,.433,.378,.090,"#8ba2ac","#738f9e","#a1b6bd","atrium"),
        (-1.01,.336,-.285,.067,"#a2afb0","#859da6","#b1bdbb","garden"),
        (-.64,.211,-.64,.050,"#92a7ad","#7e97a2","#a4b7bc","stone"),
        (.55,.267,-.677,.061,"#a5b2b1","#8ca3a9","#b3bfc1","garden"),
        (.812,.282,-.365,.082,"#8ca5b0","#7692a1","#a9b9be","longpane"),
        (1.126,.343,-.219,.095,"#a0aeac","#889fa5","#b0bcb9","stone"),
        (1.579,.39,.272,.106,"#8da6b1","#7593a1","#a1b6be","longpane"),
        (2.069,.402,.138,.101,"#9faaa5","#8298a1","#b2b9ae","garden"),
        (2.448,.43,.464,.080,"#899faa","#738d9e","#a2b3bb","atrium")]:
        penthouse(near,x,w,y,d,"#aabfc7",face,dim,roof,kind)
    return sky,far,near


def czech_block(p,c,w,h,tone,roof,facets=3,arcade=False,pitch=.136):
    a,b=c-w/2,c+w/2
    # Similar width and scale to the TownDay stock of original plastered houses,
    # but now their ground and masonry front are visible from around the podium.
    grade=-.69+.043*cos(4*c)
    side=interpolate(tone,"#72888a",.54)
    body=interpolate(tone,"#8f9d94",.29)
    ridged=.106+w*.15
    p.add(((a,grade),(b,grade),(b,h),(a,h)),(body,body,tone,tone))
    p.add(((b,grade),(b+.1,grade+.03),(b+.1,h+.021),(b,h)),side)
    p.add(((a-.025,h),(b+.016,h),(b-w*.188,h+ridged),(a+w*.213,h+ridged)),roof)
    p.add(((b+.016,h),(b+.109,h+.022),(b-.18*w+.104,h+ridged+.022),(b-w*.188,h+ridged)),
          interpolate(roof,"#7b8886",.33))
    p.rect(a-.009,h-.019,w+.025,.015,interpolate(tone,"#c6c3ad",.4))
    if (round(c*100)%3)!=1:
        x=a+w*.22
        p.rect(x,h+.056,.027,ridged-.016,side)
        p.rect(x-.006,h+ridged+.031,.038,.010,interpolate(roof,tone,.27))
    s=interpolate(tone,"#6e8588",.54)
    n=2 if w<.28 else facets
    for row in range(8):
        z=h-.062-row*pitch
        if z<grade+.12:break
        for j in range(n):
            x=a+w*(.14+j*.76/n)
            v=s if (j*7+row)%5 else interpolate(s,tone,.30)
            p.rect(x,z-.045,w*.47/n,.051,v)
            p.rect(x-.005,z-.048,w*.47/n+.010,.004,side)
    p.rect(a,grade+.02,w,.011,side)
    if arcade:
        for j in range(n):
            x=a+w*(.215+.73*j/n)
            q=w*.32/n
            y=grade+.103
            p.rect(x-q,y-.08,q*2,.087,s)
            p.ellipse(x,y,q,.028,s,n=18)
    else:
        p.rect(a+w*.11,grade+.021,w*.15,.097,s)
        p.rect(a+w*.42,grade+.032,w*.48,.069,interpolate(s,tone,.2))
        if (round(c*500)%2)==0:
            p.add(((a+w*.38,grade+.114),(b-w*.064,grade+.114),(b-w*.021,grade+.082),(a+w*.35,grade+.082)),
                  interpolate(roof,"#a4a189",.35))


def street():
    sky=airmass(("#a9b7ac","#b9c7bc","#c1d0c8","#a0bdc7","#86abbe"),
        [(-1.38,.67,.57,.07,.28),(-1.91,.73,.60,.083,.22),(1.59,.78,.62,.084,.25)])
    far=Plate();near=Plate()
    for k,shape in hill_town():
        # Reuse the proven hill profile, not rooftop objects in a different
        # footprint. Cooler/more atmospheric to lead in from the mid city.
        q=tuple((x,.78*y+.123) for x,y in shape)
        far.add(q,interpolate(town_pigments[k],"#a4bdbb",.25))
    for x,w,y,d,kind,base in [(-2.29,.44,.290,.09,"stone","#a7b6af"),(-1.78,.41,.109,.089,"longpane","#93acb6"),
        (-1.33,.36,-.029,.064,"garden","#acb6ae"),(-.71,.24,-.256,.065,"stone","#a9b6b3"),
        (.54,.27,-.310,.068,"garden","#a9b3ad"),(.92,.24,-.16,.064,"stone","#abb6ac"),
        (1.29,.4,.121,.092,"longpane","#92a9b2"),(1.91,.43,.27,.078,"stone","#a2b1ad"),
        (2.43,.47,.104,.091,"garden","#a8b4af")]:
        penthouse(far,x,w,y,d,"#acb8ae",base,"#91a7a8","#b8bfb6",kind)
    # Two atmospheric depth levels: paving is at the true low podium, not in
    # the 24-floor or facade band; no markings could be confused for pickups.
    near.rect(-EDGE_X,-EDGE_Y,2*EDGE_X,1.085,("#84928e","#84928e","#9ca8a0","#9ca8a0"))
    for q,dy,shade in [
        ([(-2.58,-.566),(-1.6,-.552),(-.94,-.66),(.04,-.77),(.51,-.79),(.96,-.73),(1.61,-.58),(2.58,-.63)],.026,"#afa79a"),
        ([(-2.58,-.631),(-1.51,-.611),(-.91,-.70),(-.05,-.8),(.51,-.833),(.96,-.78),(1.72,-.63),(2.58,-.677)],.008,"#adb3a6")]:
        near.seam(q,dy,shade)
    for x,w,h,t,r,n,a in [(-2.49,.47,-.206,"#b2ad9b","#93928a",4,False),
        (-1.98,.401,-.160,"#b9ae9d","#8f918d",3,True),(-1.56,.337,-.262,"#aaa99a","#918b84",3,False),
        (-1.24,.265,-.351,"#b7b3a5","#94928b",2,True),(-.84,.337,-.38,"#b3b0a0","#918e88",3,False),
        (.72,.281,-.401,"#b3b1a1","#96948c",2,False),(.99,.31,-.321,"#b3a894","#978a80",3,True),
        (1.35,.351,-.226,"#b1b2a1","#8f9388",3,False),(1.76,.438,-.119,"#b0a895","#958980",4,True),
        (2.22,.335,-.153,"#b7b4a1","#8d938b",3,True),(2.53,.252,-.229,"#a8ac9b","#918d86",2,False)]:
        czech_block(near,x,w,h,t,r,n,a)
    rng=Random(625)
    for j,(x,y,w,h) in enumerate([(-2.44,-.38,.15,.166),(-1.71,-.456,.121,.136),(-1.38,-.536,.113,.113),
            (-.97,-.543,.096,.105),(.89,-.53,.121,.115),(1.576,-.46,.126,.159),(2.29,-.40,.177,.169)]):
        near.rect(x-.008,y-h*.96,.016,h*.89,"#829184")
        for i in range(9):
            t=tau*i/9
            dx=.43*cos(t)*w;dy=.41*sin(t)*h
            p="#889a89" if i%4 else "#9bab95"
            near.ellipse(x+dx,y+dy,w*rng.uniform(.43,.64),h*rng.uniform(.47,.59),p,.77,n=18,ripple=.14,phase=j)
    # Quiet sheltered transit stop, with no brand or route marker readable.
    for x in (-1.17,-1.02,-.88):
        near.rect(x,-.682,.011,.118,"#829697")
    near.rect(-1.17,-.584,.30,.061,"#9ca8a2",.55)
    near.add(((-1.213,-.529),(-.856,-.529),(-.817,-.512),(-1.165,-.512)),"#aab4ab")
    near.rect(-1.189,-.54,.339,.012,"#859999")
    return sky,far,near


def crag(p, x0, x1, seed, center, grade, upper=True):
    rng=Random(seed)
    q=[]
    for i in range(24):
        t=i/23
        x=x0+(x1-x0)*t
        z=grade+(.045*sin(8*t)+.047*cos(16*t))*sin(t*3.1416)+rng.uniform(-.027,.023)
        z+=.14*(abs(x)/EDGE_X)**1.56
        if not upper:z=-z
        q.append((x,z))
    smooth=[]
    for i,((x,y),(xx,yy)) in enumerate(zip(q,q[1:])):
        prev=q[max(0,i-1)][1];nxt=q[min(len(q)-1,i+2)][1]
        for j in range(5):
            t=j/5;t2=t*t;t3=t2*t
            sy=(2*t3-3*t2+1)*y+(t3-2*t2+t)*(yy-prev)*.42+(-2*t3+3*t2)*yy+(t3-t2)*(nxt-y)*.42
            smooth.append((x+(xx-x)*t,sy))
    smooth.append(q[-1])
    bound=EDGE_Y if upper else -EDGE_Y
    p.add(((x0,bound),(x1,bound),*smooth[::-1]),center)
    return smooth


def portal(p,x,y,w,h,body,shade,rim,rim2):
    """Distant arch, light only on the lip. Shapes are intentionally empty."""
    def dome(depth=0.0, up=0.0):
        l=x-w*.5+depth;r=x+w*.5-depth
        spring=y+h*.64+up
        a=min(w*.5,h*.32)-depth
        # Curve starts at the east shoulder; leave the central shaft open.
        return [(l,y-.018),(r,y-.018),(r,spring)]+[
            (x+(w*.5-depth)*cos(tau*i/36),spring+a*sin(tau*i/36))
            for i in range(1,19)]
    p.add(dome(),rim2)
    p.add(dome(.011,-.006),rim)
    p.add(dome(.025,-.012),body)
    p.add(dome(.066,-.025),shade)
    if w>.19:
        p.rect(x-w*.18,y+.017,w*.36,.008,interpolate(shade,body,.50))


def archive_stacks(p):
    """Far printed silhouette: tall frame and shelf dividers, not props."""
    ink="#373931"; back="#4c473b"; dull="#655c4a"; end="#574f43"
    rail="#797059"; light="#8a7b5c"; shade="#585548"
    # Slightly staggered rung heights keep the morphology distinct from
    # the garage portals even when the nearby arch covers the lower bays.
    for rank,(x,z,w,h,aisles) in enumerate([
        (-2.57,-1.18,.48,1.44,2),(-2.01,-.96,.42,1.50,2),(-1.51,-.83,.56,1.43,2),
        (.829,-.79,.49,1.46,2),(1.366,-.94,.44,1.51,2),(1.85,-1.08,.56,1.56,2),(2.47,-1.21,.21,1.50,1),
    ]):
        # Tangible sidewall depth, but subdued enough to read as far scenery.
        rise=.032 if rank<3 else .018
        skew=.052 if rank<3 else -.037
        y=z+h
        p.add(((x,z),(x+w,z),(x+w,y),(x,y)),ink)
        t=x+w if skew>0 else x
        p.add(((t,z),(t+skew,z+rise),(t+skew,y+rise),(t,y)),end)
        p.add(((x,y),(x+w,y),(x+w+skew,y+rise),(x+skew,y+rise)),rail,.83)
        p.rect(x+.026,z+.028,w-.052,h-.056,back)
        p.rect(x+.024,z+.027,.014,h-.055,dull,.77)
        p.rect(x+w-.038,z+.03,.016,h-.055,dull,.95)
        if aisles==2:
            p.rect(x+w*.51,z+.027,.018,h-.066,dull)
        dz=h/6.1
        for row in range(1,7):
            yy=z+row*dz
            if yy>=y-.036:continue
            p.rect(x+.014,yy-.019,w-.028,.026,rail)
            if row%3!=1:p.rect(x+.036,yy+.005,w-.077,.008,light,.61)
            # Negative gaps and a handful of offset record spines only;
            # never bright book labels, text or organized loot-like markers.
            for k in range(aisles):
                slot=x+.060+(w/aisles)*k
                run=w/aisles-.111
                if run<=.018:continue
                fill=((rank*5+row*3+k*3)%11)/10
                bar=dz*(.27+.29*fill)
                p.rect(slot+.004*row,yy+.014,run*(.73+.23*fill),bar,shade if row%3==2 else dull)
                if fill>.30:
                    p.rect(slot+.008+run*.49,yy+.019,run*.10,max(.011,bar-.013),light,.57)
        p.rect(x+.009,y-.024,w-.015,.028,rail)


def under(archive: bool):
    # Both rely on the same broad room atmosphere, but use different tones and
    # distinctive facing structures. No actual playable garage/archives are shown.
    s = dict(
        base=("#273238","#354348","#435457","#354348","#222e33"),
        rock="#314448",rock2="#425458",rock3="#303f44",vein="#57645f",
        support="#44595b",brace="#4e6263",horizon="#435659",bend="#27383e",deep="#233137",
        steel="#536765",pipe="#435d60",dark="#32484d",reflection="#607573",
        lamp="#788c7e",wick="#a0a999",plume="#70837b",dist="#475a5b"
    )
    if archive:
        s.update(base=("#353634","#464743","#55544d","#444641","#2c3433"),
                 rock="#3e4641",rock2="#53534a",rock3="#383e39",vein="#666051",
                 support="#56534a",brace="#606052",horizon="#515149",bend="#373932",deep="#303632",
                 steel="#646253",pipe="#5c5a50",dark="#484b44",reflection="#6d6a5a",
                 lamp="#8d7f63",wick="#b2a183",plume="#8b7b63",dist="#54574c")
    base=Plate();far=Plate();near=Plate()
    base.gradient([(-EDGE_Y,s["base"][0]),(-.65,s["base"][1]),(.10,s["base"][2]),
                   (.75,s["base"][3]),(EDGE_Y,s["base"][4])])
    for x,z,w,h in [(-1.80,.05,.54,.27),(1.28,-.20,.61,.32),(.62,.722,.66,.242),(-.58,-.59,.674,.19)]:
        for j in range(3):
            base.ellipse(x+.050*j,z,w*(1-.16*j),h*(1-.18*j),s["plume"],.028+j*.012,n=36,ripple=.025)
    # Distant sloping construction ribbon; no fake platform aligned with the
    # breakable slabs. Smaller portals are noticeably lower contrast than play.
    for k,(x,y,w,h) in enumerate([(-2.44,-.48,.33,.50),(-2.05,-.42,.325,.425),(-1.63,-.37,.278,.38),
        (-1.16,-.33,.255,.32),(-.73,-.29,.205,.28),(.42,-.23,.174,.26),(.72,-.26,.196,.26),
        (1.03,-.31,.27,.31),(1.35,-.36,.298,.36),(1.74,-.41,.295,.408),(2.15,-.48,.351,.48),
        (2.49,-.50,.33,.51)]):
        y+=.102 if archive else .0
        # Preserve small central registration, not another full arcade
        # on the Archive sides where the background must identify the phase.
        if archive and abs(x)>.80:continue
        portal(far,x,y,w,h,s["dark"],s["bend"],s["support"],s["brace"])
        f=s["dist"]
        far.rect(x-w*.632,y+.008,.012,h*.65,f)
        if k%3==1:
            far.rect(x-w*.607,y+h*.54,.020,.008,s["lamp"])
    if archive:archive_stacks(far)
    for j in (0,1,2):
        y=.354-j*.068+(0.10 if archive else 0)
        far.seam([(-2.59,y-.111),(-2.13,y-.06),(-1.39,y-.034),(-.652,y),(.12,y+.01),
                  (.65,y-.011),(1.38,y-.049),(2.08,y-.076),(2.59,y-.133)],.007-j*.001,s["dist"],.49)
    for j,diff in enumerate((.015,-.011)):
        far.stroke((-2.57,-.77+diff),(-.79,-.56+diff),.006,s["horizon"],.65)
        far.stroke((2.57,-.73+diff),(.63,-.53+diff),.006,s["horizon"],.65)
    left=crag(near,-EDGE_X,-.51,9175,s["rock"],.75 if archive else .84,True)
    right=crag(near,.53,EDGE_X,5697,s["rock3"],.81 if archive else .89,True)
    bottom=crag(near,-EDGE_X,EDGE_X,9730,s["rock3"],1.04 if archive else 1.10,False)
    # Fold planes use parent-level low contrast; geometry is purely silhouette.
    for q,amount,tone in [(left,.115,s["rock2"]),(right,.087,s["rock2"]),(bottom,-.069,s["rock"])]:
        if q is bottom:
            v=[(x,z+amount-.022*sin(x*5)) for x,z in q]
        else:
            v=[(x,z+amount+.022*sin(x*4.6)) for x,z in q]
        near.add(tuple(q)+tuple(v[::-1]),tone,.79)
        near.seam(v,.010,s["vein"],.41)
    # Each genre gets one recognizable infrastructure silhouette per side,
    # staggered away from the important left and right HUD text baselines.
    if not archive:
        portal(near,-1.747,-1.135,.91,1.56,s["bend"],s["deep"],s["support"],s["brace"])
        portal(near,1.72,-1.246,.733,1.36,s["dark"],s["bend"],s["rock2"],s["support"])
        # A visible, receding tunnel crown on the extreme left; no roadway
        # shines or bright chevrons that could be mistaken for a pickup.
        for j in range(3):
            portal(near,-1.63+(j+1)*.056,-.985+j*.078,.47-j*.077,1.055-j*.129,
                   s["bend"],s["deep"],s["support"],s["rock2"])
        center=(1.376,-.282)
        diameter=.25
        near.rect(center[0]-.181,center[1]-.128,.373,.38,s["rock"])
        near.rect(center[0]-.152,center[1]-.11,.287,.28,s["rock2"])
        near.ellipse(*center,diameter*.6,diameter*.47,s["steel"],.91)
        near.ellipse(*center,diameter*.52,diameter*.405,s["deep"])
        for j in range(5):
            ry=center[1]-.073+.035*j
            near.rect(center[0]-.095,ry,.187,.016,s["pipe"],.81)
        path=[(2.57,.267),(2.12,.286),(1.72,.260),(1.55,.254),(1.491,.223),
              (1.472,.158),(1.472,.041),(1.44,.004),(1.413,-.01)]
        near.seam(path,.033,s["dark"])
        near.seam([(x,y+.009) for x,y in path],.013,s["reflection"],.72)
        for wx,wy in [(1.472,.092),(1.66,.25),(1.813,.26),(2.015,.264)]:
            near.rect(wx-.015,wy-.013,.029,.028,s["steel"],.64)
        near.rect(1.233,-.115,.272,.009,s["support"])
        near.rect(-2.18,.245,.21,.019,s["lamp"],.64)
        near.rect(1.22,.229,.168,.021,s["lamp"],.59)
    else:
        portal(near,1.68,-1.184,.92,1.53,s["bend"],s["deep"],s["support"],s["brace"])
        # Braced records-wing extraction louvers. Archive's props elsewhere
        # are not repeated on a backdrop, this is distant building fabric only.
        for x,y,w,h in [(-1.68,-.46,.337,.685),(-1.266,-.429,.269,.512),(-.94,-.370,.166,.349)]:
            near.rect(x,y,w,h,s["rock2"])
            near.rect(x+.018,y+.022,w-.036,h-.044,s["dark"])
            for i in range(5):
                near.rect(x+.028,y+.044+i*(h-.078)/5,w-.06,.011,s["reflection"],.75)
            near.seam([(x+.014,y+h+.036),(x+.014,y+h+.106),(x+w*.31,y+h+.14)],.021,s["steel"],.69)
            near.rect(x+w*.28,y+h-.04,w*.37,.011,s["lamp"],.57)
        for offset in (0.,.061):
            path=[(2.578,.621+offset),(2.221,.591+offset),(1.57,.556+offset),
                  (1.478,.489+offset),(1.478,.354+offset),(1.425,.295+offset),(1.164,.269+offset),
                  (1.132,.228+offset),(1.101,.135+offset)]
            near.seam(path,.026,s["pipe"])
            near.seam([(x,y+.008) for x,y in path],.008,s["reflection"],.55)
        near.rect(1.35,.258,.242,.016,s["lamp"],.59)
        near.rect(1.2,.292,.039,.098,s["steel"],.72)
    # Tiny fog pools and two not-quite-white spill sources; keep them below play.
    for x,z,w,k in [(-1.59,.41,.25,.12),(1.48,.40,.22,.115)]:
        z+=.105 if archive else -.127
        near.ellipse(x,z,w,.071,s["plume"],k,n=36)
        near.ellipse(x,z+.01,w*.74,.035,s["plume"],k*.71,n=36)
    return base,far,near


MOODS={
    "Midtown":midtown,
    "Podium":street,
    "Garage":lambda:under(False),
    "Archive":lambda:under(True),
}
STAGE_SETS=("Base","Far","Near")
MOTION={
    # In atlas units, per-band t and x are clamped. No new query into RNG or
    # game state is implied. PR9 uses a different deterministic hero profile.
    "Midtown": {"y":{"Base":[0,0],"Far":[-.02,.13],"Near":[-.03,.21]},"x":{"Base":0,"Far":.09,"Near":.17}},
    "Podium": {"y":{"Base":[0,0],"Far":[-.035,.095],"Near":[-.09,.147]},"x":{"Base":0,"Far":.075,"Near":.137}},
    "Garage": {"y":{"Base":[0,0],"Far":[-.04,.071],"Near":[-.08,.146]},"x":{"Base":0,"Far":.072,"Near":.119}},
    "Archive": {"y":{"Base":[0,0],"Far":[-.05,.06],"Near":[-.065,.12]},"x":{"Base":0,"Far":.072,"Near":.119}},
}

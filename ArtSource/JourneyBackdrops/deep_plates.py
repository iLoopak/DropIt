"""Original earthen bands for the DropIt campaign; decorative atmosphere only."""
from math import cos, sin, tau, pi
from random import Random
from plates import EDGE_X, EDGE_Y, Plate, interpolate, portal

# Each layer is a separately moving original authored scene. Palette and shape
# topology change together; no screen tint is applied to real room art.
MOTION={}
NAMES=("Plant","Shallow","Cavern","Deep","Mantle","Core")
for i,name in enumerate(NAMES):
    MOTION[name]={"y":{"Base":[0,0],"Far":[-.047,.10],"Near":[-.072,.172]},
                  "x":{"Base":0,"Far":.067+.003*i,"Near":.114+.005*i}}


def fog(colors,seed,amber=False):
    plate=Plate()
    plate.gradient(list(zip((-EDGE_Y,-.7,.04,.79,EDGE_Y),colors)))
    rng=Random(seed)
    for x,z,w,h in [(-1.28,-.45,.64,.27),(1.54,.06,.65,.41),(-1.72,.47,.74,.34),(1.38,-.95,.58,.24)]:
        for i in range(3):
            p=interpolate(colors[2],"#e9ad83" if amber else "#90a8a2",.2+i*.075)
            plate.ellipse(x+i*.051,z+i*.011,w*(1-.18*i),h*(1-.12*i),p,.03+.026*i,
                          n=37,ripple=.08,phase=rng.random()*tau)
    return plate


def bend(x,z,a,seed,steps=6):
    wave=[(x,z)]
    rng=Random(seed)
    for i in range(steps):
        x+=rng.uniform(.09,.23)*cos(a)
        z+=rng.uniform(.04,.18)*sin(a)+rng.uniform(-.035,.037)
        wave.append((x,z))
    return wave


def wavy(plate,edge,center,seed,tone,wiggle=.16,ridge=.055,opacity=1,span=(-2.58,2.58)):
    rng=Random(seed)
    phases=[rng.uniform(0,tau) for _ in range(3)]
    run=[]
    for j in range(76):
        w=j/75
        x=span[0]+(span[1]-span[0])*w
        z=center+wiggle*cos(9.3*w+phases[0])+.064*sin(16.5*w+phases[1])+ridge*sin(48*w+phases[2])
        run.append((x,z))
    e=EDGE_Y*edge
    plate.add(((span[0],e),(span[1],e),*run[::-1]),tone,opacity)
    return run


def nodule(p,x,y,w,h,tone,shadow,seed):
    rng=Random(seed)
    points=[]
    for i in range(6):
        a=tau*i/6
        points.append((x+w*cos(a)*rng.uniform(.75,1.08),y+h*sin(a)*rng.uniform(.78,1.12)))
    p.add(points,shadow)
    p.add((points[0],points[1],points[2],(x+.01,y-.004)),tone)


def plant():
    base=fog(("#242b32","#384346","#4b5857","#394940","#29342e"),25)
    far,near=Plate(),Plate()
    for i,x in enumerate((-2.40,-1.89,-1.31,-.85,-.56,.54,.88,1.22,1.67,2.25)):
        y=-1.42+.04*i;w=.23+.088*(i%3)
        far.rect(x,y,w,1.3+(i%4)*.105,"#4f5c57")
        far.rect(x+w-.045,y,.028,1.29+(i%4)*.105,"#394a49")
        for j in range(3+(i%3)):
            far.rect(x+.031,-.58+.123*j,w-.095,.029,"#405551")
    # Archiv is vertical records. Technika reads at a glance as a cutaway
    # cooling network: large asymmetric elbows on the left, bolted pressure
    # vessel on the right. Only the near print plate changes; the base, far
    # machinery and the room props stay exactly as they were.
    cool=(-.04, .035)
    def pipe(path,width,body,shade,rim):
        def line(points,w,ink):
            near.seam(points,w,ink)
            for x,z in points[1:-1]:near.ellipse(x,z,w*.51,w*.51,ink,n=17)
        line(path,width+.026,"#253c39")
        line(path,width,shade)
        # Broad offset planes read as cylindrical shading, not bright wires.
        line([(x+cool[0],z+cool[1]) for x,z in path],width*.56,body)
        line([(x+cool[0]*2,z+cool[1]*2) for x,z in path],width*.13,rim)

    pipe([(-2.62,.77),(-1.67,.77),(-1.45,.75),(-1.28,.65),(-1.21,.51),(-1.21,.35)],
         .143,"#4d6c61","#36554e","#6d8974")
    pipe([(-2.62,.43),(-1.78,.43),(-1.56,.39),(-1.42,.27),(-1.32,.07),(-1.32,-1.72)],
         .372,"#557968","#426355","#6b8d76")
    for z in (-.11,-.62):
        near.rect(-1.541,z,.418,.078,"#304641")
        near.rect(-1.531,z+.055,.399,.025,"#687b66")
        near.rect(-1.524,z+.031,.098,.021,"#928456")
        near.rect(-1.158,z+.010,.018,.052,"#415448")
    near.rect(-1.50,-.27,.082,.016,"#809278",.78)
    near.rect(-1.50,-.321,.082,.016,"#809278",.63)
    left_plates=len(near)

    pipe([(2.62,.818),(1.921,.818),(1.75,.755),(1.63,.65),(1.61,.53),(1.61,.26)],
        .186,"#526f61","#39574e","#708472")
    # Closed silhouette: a round shoulder, flat flange, tapered end below
    # the playable opening. No glow or sharp circular aim marker.
    tank=[(1.05,-1.44),(1.03,.15),(1.085,.319),(1.195,.438),(1.346,.489),
          (1.462,.483),(1.60,.402),(1.68,.289),(1.73,.14),(1.73,-1.42),
          (1.58,-1.53),(1.18,-1.55)]
    near.add(tank,"#263d39")
    near.add([(1.085,-1.435),(1.073,.148),(1.119,.292),(1.215,.407),(1.349,.456),
              (1.467,.445),(1.57,.375),(1.636,.27),(1.686,.136),(1.686,-1.417),
              (1.553,-1.487),(1.20,-1.505)],"#395b52")
    near.add([(1.116,-1.389),(1.104,.15),(1.151,.276),(1.246,.367),(1.365,.401),
              (1.426,.389),(1.491,.329),(1.506,.19),(1.506,-1.443),(1.222,-1.472)],"#507466")
    near.add([(1.13,-1.38),(1.12,.151),(1.168,.26),(1.23,.323),(1.274,.343),
              (1.245,.19),(1.237,-1.409),(1.194,-1.428)],"#648574")
    for z in (.054,-.481,-.829):
        near.rect(1.01,z,.744,.072,"#293f3c")
        near.rect(1.032,z+.055,.693,.022,"#71846f")
        for x in (1.113,1.475,1.647):
            near.ellipse(x,z+.027,.014,.014,"#8d8058",n=10)
    near.rect(1.246,-.249,.188,.095,"#344e46")
    near.rect(1.263,-.227,.150,.047,"#807956")
    near.rect(1.276,-.213,.120,.012,"#9d8760")
    # Bring the elbows and shoulder just inside 4:3 overscan while leaving
    # the complete middle 1.55 atlas units free at all brush heights.
    arranged=Plate()
    for i,shape in enumerate(near):
        xoffset=.205 if i<left_plates else -.155
        arranged.add(((x+xoffset,z) for x,z in shape.points),shape.inks,shape.opacity)
    return base,far,arranged

def shallow():
    base=fog(("#342821","#594335","#6c5340","#594536","#352f29"),527)
    far,near=Plate(),Plate()
    wavy(far,1,.48,139,"#594e3c",.15,.062)
    wavy(far,1,.76,94,"#665343",.17,.085)
    wavy(far,-1,-.60,966,"#513e32",.132,.052)
    wavy(far,-1,-.92,906,"#403c32",.12,.041)
    for bx,bz,span in [(-2.37,.69,.38),(-1.51,.79,.51),(-1.08,1.13,.37),(1.55,.68,.39),(2.13,.89,.34)]:
        r=Random(round(1251+bx*31))
        for i in range(3):
            q=bend(bx+span*.43*i,bz-i*.09,-1.44-(i%2)*.49,r.randrange(65_536),6+i)
            far.seam(q,.024-i*.006,"#94775b",.45)
    for span,seed,level in [((-2.59,-.76),543,.78),((.72,2.59),802,.92)]:
        ledge=wavy(near,1,level,seed,"#614e3a",.09,.046,span=span)
        near.seam(ledge,.011,"#9f805f",.59)
    for j,(x,z) in enumerate([(-2.36,.63),(-1.59,.66),(-1.22,.81),(-.95,.72),(1.07,.75),
                                 (1.37,.61),(1.55,.55),(2.1,.69)]):
        a=-1.22 if j%3 else -1.99
        q=bend(x,z,a,j*73+700,7)
        near.seam(q,.029,"#544135")
        near.seam([(a+.009,b+.016) for a,b in q],.014,"#9a7352",.73)
        for k in (3,5):
            n=bend(*q[k],a+(.57 if k==3 else -.28),j*73+k,3)
            near.seam(n,.013,"#8d6e51",.7)
    r=Random(9787)
    for i in range(34):
        x=r.choice((-1,1))*r.uniform(.82,2.55)
        z=r.uniform(-1.43,.01 if i%4 else .61)
        nodule(near,x,z,r.uniform(.026,.082),r.uniform(.019,.059),"#7e7564","#594a3e",i*59)
    return base,far,near


def stalag(p,x,z,w,h,top,darks):
    t=z-h if top else z+h
    face=[(x-w*.54,z),(x-w*.23,z+(t-z)*.57),(x+w*.02,t),
          (x+w*.14,z+(t-z)*.48),(x+w*.54,z)]
    p.add(face,darks[0])
    p.add((face[0],face[1],face[2],(x-w*.03,z+.22*(t-z))),darks[1])


def rock_crystal(p,x,z,w,h,slant,muted,lit,rim):
    a=x-w*.46;b=x+w*.46;y=z+h
    q=(x+slant+w*.31,y-h*.141)
    p.add(((a,z),(a+slant,y-h*.22),(x+slant,y),q,(b,z)),muted)
    p.add(((x-w*.05,z),(x+slant,y),q,(b,z)),lit)
    p.stroke((x-w*.05,z),(x+slant,y),.006,rim,.62)


def cavern(deep=False):
    if deep:
        sky=("#2d2b37","#43414e","#585563","#483f4b","#32303c")
        rock=("#433d50","#57535d","#686071","#37323e")
        vein=("#6a576a","#856f7c","#c3a491")
    else:
        sky=("#243239","#344850","#42606a","#344e59","#213541")
        rock=("#324954","#3c5a62","#507078","#263b46")
        vein=("#517b82","#619da3","#a2b9ae")
    base=fog(sky,344+deep*57)
    far,near=Plate(),Plate()
    # Ragged supported ribs taper into an open center behind the foreground.
    h=[.48,.65,.86]
    for i,z in enumerate(h):
        wavy(far,1,z,926+i*350,rock[min(2,i)],.14,max(.045,.07-.01*i))
        wavy(far,-1,-.70-i*.22,604+i*127,rock[min(2,i)],.16,.038)
    r=Random(426+deep*35)
    for i in range(29):
        x=-2.58+i*.184;w=r.uniform(.09,.216)
        z=.86+r.uniform(-.052,.106);height=r.uniform(.18,.59)
        if abs(x)<.72:height*=.75
        stalag(far,x,z,w,height,True,(rock[0],rock[1]))
        if i%3==0:stalag(far,x,-.92,w*1.1,height*.7,False,(rock[0],rock[2]))
    for x,z,w,h,sign in [(-1.72,.85,.58,.57,1),(-1.10,.96,.46,.54,-1),(1.32,.82,.59,.56,1),
                          (1.94,.68,.49,.39,-1),(2.47,.91,.39,.61,1)]:
        stalag(near,x,z,w,h,True,(rock[3],rock[1]))
        stalag(near,x-sign*.07,-1.15,w*.78,h*.5,False,(rock[3],rock[1]))
    for j,(x,y,scale) in enumerate([(-2.15,-.63,1.02),(-1.42,-.50,.86),(-1.10,-.73,.63),(1.01,-.74,.44),
                                     (1.39,-.62,.92),(1.79,-.50,1.26),(2.29,-.65,.91)]):
        for i in range(3):
            w=(.079-.013*i)*scale
            h=(.19-.034*i)*scale
            rock_crystal(near,x+i*(.07*scale),y+(i%2)*.042,w,h,
                         (.038 if i%2==0 else -.031)*scale,vein[0],vein[1],vein[2])
        near.ellipse(x+.04,y-.009,.115*scale,.059*scale,vein[1],.12,n=23)
    # Recessed originals in the far slice; never across the washer lane.
    from fossils import deposit
    deposit(far,deep)
    return base,far,near


def heated(core=False):
    if core:
        tone=("#33232a","#5b382e","#714b36","#59362c","#352a2a")
        rock=("#56332b","#704839","#814f3c","#4d2729")
        heat=("#956044","#ae794f","#c99760")
    else:
        tone=("#35283a","#512d3b","#694339","#4b303f","#352533")
        rock=("#573844","#623c48","#744856","#382e3b")
        heat=("#8f4e3d","#b36b49","#c4875a")
    base=fog(tone,339+core*12,True)
    far,near=Plate(),Plate()
    for top,z in ((1,.67),(1,.99),(-1,-.61),(-1,-.97)):
        wavy(far,top,z,930+round(z*275),rock[1 if abs(z)<.8 else 0],.17,.081)
    for i,x in enumerate((-2.26,-1.87,-1.45,-1.11,1.08,1.51,1.86,2.21)):
        sg=-1 if x<0 else 1
        rock_band=[(x-.32,-1.68),(x+.25,-1.68),(x+.18,-.67),(x+.10,-.41),
                   (x+sg*.031,-.22),(x-.176,-.48),(x-.261,-.72)]
        near.add(rock_band,rock[0])
        near.add((rock_band[1],rock_band[2],rock_band[3],rock_band[4],(x-.066,-.85)),rock[2],.71)
    candidates=(
        [(-2.57,.67),(-2.1,.58),(-1.81,.68),(-1.52,.64),(-1.307,.46),(-.99,.436),(-.813,.32)],
        [(2.57,.79),(2.17,.68),(1.81,.77),(1.61,.71),(1.42,.51),(1.19,.47),(.983,.563)],
        [(-2.57,-.872),(-2.06,-.709),(-1.85,-.77),(-1.58,-.57),(-1.23,-.59),(-.887,-.48),(-.721,-.72)],
        [(2.57,-.84),(2.18,-.62),(1.925,-.66),(1.632,-.58),(1.317,-.67),(1.123,-.53),(.84,-.61)],
    )
    for k,q in enumerate(candidates):
        if core:
            # Partial rim arcs remain at the sides, not a second bright core
            # or aim target in front of the washer. The real core owns that.
            q=[(x,z+.065*sin(x*4.0)-(0.01 if k>=2 else .0)) for x,z in q]
        near.seam(q,.073,rock[3],.95)
        near.seam(q,.023 if core else .016,heat[0],.95)
        near.seam([(x,y+.008) for x,y in q],.008,heat[1],.82)
        if core:near.seam([(x,y+.011) for x,y in q[1:-1]],.009,heat[2],.46)
        for i in range(2,len(q)-1,2):
            x,y=q[i]
            p=bend(x,y,(pi*.43 if k%2 else -pi*.65),1697+(k+1)*90+i,3)
            near.seam(p,.024,rock[3],.84)
            near.seam(p,.008,heat[0],.79)
    if core:
        for sg in (-1,1):
            for m,(x,z,w,h) in enumerate(((1.46,.035,.38,.103),(1.96,.208,.49,.09),(2.38,-.18,.44,.168))):
                near.ellipse(sg*x,z,w,h,heat[m%2],.095,n=38,phase=sg*.81+m,ripple=.1)
    else:
        for i,(x,y) in enumerate([(-1.45,-.75),(-.99,-.92),(1.16,-.87),(1.46,-.86),(2.07,-.694)]):
            for j in range(2):
                rock_crystal(near,x+j*.079,y,.075-j*.009,.161-j*.024,
                             .037,"#583d59","#7f5065","#a87379")
    return base,far,near


MOODS={"Plant":plant,"Shallow":shallow,"Cavern":cavern,"Deep":lambda:cavern(True),
       "Mantle":heated,"Core":lambda:heated(True)}

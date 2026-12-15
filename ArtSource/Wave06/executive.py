"""One original executive bay, 12 x 5.35 x 4.2 metres; Blender -Y faces camera."""
def walls():
    a=Part('Office_Back')
    # A two-tone architectural frame around a continuous window gallery.
    a.box((0,2.837,2.675),(11.93,.025,5.35),'ExecOakDark',.011)
    a.box((0,2.52,.553),(11.72,.44,1.103),'ExecWalnut',.035,4)
    a.box((0,2.48,.093),(11.73,.39,.166),'ExecBlack',.02)
    a.box((0,2.45,.931),(11.73,.44,.066),'ExecGlint',.013,3)
    a.box((0,2.54,5.196),(11.79,.61,.296),'ExecWalnut',.049,4)
    a.box((0,2.30,5.027),(11.65,.43,.121),'ExecOak',.029,3)
    a.box((0,2.058,4.997),(11.49,.018,.039),'ExecGlint',.007,2)
    for s in (-1,1):
        a.box((s*5.849,.746,2.675),(.264,4.114,5.35),'ExecFelt',.044,4)
        a.box((s*5.73,.699,.512),(.13,3.98,1.011),'ExecWalnut',.036,4)
        a.box((s*5.66,.657,.996),(.04,3.87,.038),'ExecGlint',.011,3)
        a.box((s*5.715,.72,.071),(.114,3.95,.133),'ExecBlack',.018)
        a.box((s*5.81,-1.206,2.675),(.38,.288,5.35),'ExecCutClay',.04,4)
        a.box((s*5.806,-1.343,2.675),(.264,.014,5.24),'ExecCutEdge',.006,2)
        a.box((s*5.817,-1.345,2.676),(.057,.010,5.159),'ExecOakDark',.004,2)
        a.box((s*5.805,-1.20,.074),(.364,.299,.148),'ExecOakDark',.024,4)
        a.box((s*5.805,-1.20,5.269),(.364,.299,.148),'ExecOakDark',.024,4)
        a.box((s*5.76,.714,5.262),(.208,4.13,.171),'ExecWalnut',.03,4)
        # Tapered walnut slats on side reveals, visible in the near-frontal cutaway.
        for j in range(19):
            y=-.976+.178*j
            a.box((s*5.695,y,2.84),(.085,.091,3.535),
                  'ExecFelt' if j%4 else 'ExecSlate',.015,2)
        a.box((s*5.690,1.48,3.21),(.136,.161,.714),'ExecBlack',.024,3)
        a.box((s*5.611,1.48,3.214),(.027,.124,.597),'ExecPorcelain',.009,3)
        a.box((s*5.592,1.48,3.213),(.021,.071,.644),'ExecBrass',.008,2)
    # Fluted walnut piers, copper datum, stepped one-piece window sill.
    for s in (-1,1):
        a.box((s*5.271,2.487,3.013),(1.028,.523,4.068),'ExecWalnut',.027,3)
        for i in range(11):
            a.box((s*(4.823+i*.0905),2.203,2.988),(.043,.061,3.872),
                  'ExecOakDark' if i%3 else 'ExecRib',.016,3)
        a.box((s*4.819,2.195,3.003),(.034,.037,3.91),'ExecBrass',.012,2)
        a.box((s*5.368,2.159,3.568),(.161,.069,.635),'ExecBlack',.029,4)
        a.box((s*5.368,2.116,3.568),(.061,.026,.441),'ExecPorcelain',.012,3)
    for j in range(22):
        a.box((-5.46+.52*j,2.266,.52),(.013,.015,.784),'ExecRib',.005,2)
    a.box((0,2.537,1.063),(10.204,.442,.194),'ExecOak',.036,4)
    a.box((0,2.311,1.071),(10.043,.030,.041),'ExecGlint',.014,2)
    a.box((0,2.379,4.894),(9.641,.415,.148),'ExecBlack',.027,3)
    a.box((0,2.36,1.21),(9.641,.408,.144),'ExecBlack',.026,3)
    # A modelled skyline in the glazing recess, not a city photo or background plane.
    a.box((0,2.800,3.052),(9.608,.026,3.732),'ExecSky',.02)
    a.box((0,2.782,1.771),(9.606,.013,1.077),'ExecHaze',.012,2)
    a.cyl((3.272,2.770,3.492),.458,.011,'ExecSun',(0,-1,0),n=60,b=.006)
    def line(x,z,w,h,depth,c,b=.01):
        a.box((x,depth,z+h*.5),(w,.012,h),c,min(.004,b),2)
    # Low-contrast distant blocks are massing only, so they don't fight the washer silhouette.
    blocks=[(-4.42,1.24,.57,1.36),(-3.78,1.24,.69,1.18),(-3.22,1.22,.58,.77),(-2.39,1.24,1.07,1.22),(-1.18,1.24,.88,.84),
                    (-.36,1.24,.93,.95),(.45,1.24,.61,1.01),(1.06,1.24,.75,.91),(1.97,1.24,.43,1.12),(2.47,1.24,.73,.77),
                    (3.09,1.24,.65,.85),(3.86,1.24,.96,1.12),(4.5,1.24,.51,1.36)]
    edges=sorted({r for x,z,w,h in blocks for r in (x-w/2,x+w/2)})
    roof=[]
    for xl,xr in zip(edges,edges[1:]):
        centre=(xl+xr)*.5
        h=max((z+h for x,z,w,h in blocks if abs(x-centre)<w/2),default=1.38)
        if not roof:roof.append((xl,h))
        elif roof[-1][1]!=h:roof.append((xl,h))
        roof.append((xr,h))
    a.poly([(edges[0],1.22),(edges[-1],1.22)]+roof[::-1],0,.010,'ExecDistant',
           p=(0,2.770,0),R=rot('X',90))
    # Two distinct tower accents frame the view. Foreground dominates; windows stay sparse.
    line(-3.633,1.244,.74,1.451,2.655,'ExecMidrise')
    line(-3.633,2.69,.55,.365,2.653,'ExecMidrise',.02)
    line(-3.633,3.047,.31,.248,2.65,'ExecRoof')
    a.rod((-3.633,2.64,3.282),(-3.633,2.64,3.561),.018,'ExecRoof',10)
    line(2.264,1.26,.55,1.30,2.652,'ExecCity')
    line(2.264,2.545,.406,.095,2.653,'ExecRoof')
    line(3.77,1.25,1.008,.55,2.654,'ExecMidrise')
    line(-.933,1.25,.84,.475,2.655,'ExecRoof')
    line(-2.862,1.26,1.19,.687,2.647,'ExecCity')
    line(4.321,1.24,.741,.683,2.648,'ExecCity')
    for x,z,count in [(-3.63,1.74,5),(2.265,1.48,4),(-2.86,1.42,2),(4.31,1.36,3)]:
        for i in range(count):
            for j in (-1,1):
                line(x+j*.128,z+i*.195,.08,.056,2.626,'ExecWindow',.003)
    # Broad daylight bands and a short glint cut. Mullions cover the corners of the silhouette.
    for x in (-4.78,-2.86,-.94,.98,2.90,4.78):
        a.box((x,2.393,3.016),(.102,.306,3.752),'ExecBlack',.016,3)
        a.box((x,2.226,3.02),(.021,.052,3.674),'ExecBrass',.009,2)
        a.box((x,2.546,2.998),(.034,.077,3.625),'ExecSlate',.009,2)
    for x,z in [(-4.319,3.858),(-.398,4.114),(4.044,3.948)]:
        a.poly([(x-.024,z-.34),(x+.474,z+.38),(x+.527,z+.38),(x+.022,z-.34)],0,.006,'ExecWindow',
               p=(0,2.601,0),R=rot('X',90))
    return a.final()

def armchair():
    home=V((-.24,1.96,0));a=Part('Office_Chair',home)
    R=rot('Z',13)
    def p(x,y,z):return home+R@V((x,y,z))
    for j in range(5):
        d=(j+.083)*2*pi/5;u=V((cos(d),sin(d),0));w=V((-sin(d),cos(d),0))
        c=home+u*.415
        a.rod(home+V((0,0,.225)),c+V((0,0,.142)),.052,'ExecBlack',14,rb=.035,edge=.013)
        a.rod(home+u*.13+V((0,0,.248)),c+V((0,0,.167)),.017,'ExecBrass',10)
        for s in (-1,1):
            o=c+s*w*.025+V((0,0,.063))
            a.cyl(o,.063,.050,'ExecBlack',w,n=24,b=.012)
            a.cyl(o+s*w*.025,.026,.017,'ExecBrass',w,n=16,b=.006)
    a.cyl(p(0,0,.361),.075,.382,'ExecBlack',b=.017)
    a.cyl(p(0,0,.455),.079,.232,'ExecBrass',b=.017)
    a.cyl(p(0,0,.269),.104,.219,'ExecSlate',b=.017)
    a.box(p(0,-.035,.590),(.961,.889,.143),'ExecBlack',.070,5,R)
    a.box(p(0,-.054,.679),(.98,.908,.184),'ExecLeather',.089,5,R)
    a.box(p(0,-.059,.738),(.961,.882,.042),'ExecLeatherEdge',.018,3,R)
    a.box(p(0,-.087,.766),(.813,.704,.058),'ExecForest',.027,3,R)
    # A tapered curved shell: different section every eight centimetres, not another box.
    rows=[(.794,.365,.303,.063),(.868,.451,.325,.098),(.998,.474,.354,.112),
          (1.145,.455,.376,.107),(1.29,.425,.397,.088),(1.433,.375,.414,.086),
          (1.565,.349,.425,.092),(1.666,.303,.435,.089),(1.702,.24,.439,.052)]
    n=36;v=[];fs=[];cols=[]
    for j,(z,x,y,d) in enumerate(rows):
        for k in range(n):
            t=2*pi*k/n; c=cos(t); ss=sin(t)
            v.append(p(x*c,y+d*ss-.103*c*c,z))
        if j:
            for k in range(n):
                b=(j-1)*n+k; c=(j-1)*n+(k+1)%n
                printColor='ExecBlack' if n*.1<k<n*.45 else 'ExecLeather'
                fs.append((b,c,c+n,b+n));cols.append(printColor)
    fs.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))])
    cols.extend(['ExecLeather','ExecLeather'])
    a.add((0,0,0),v,fs,cols)
    for s in (-1,1):
        a.tube([p(s*(x*.986),y-.103,z) for z,x,y,d in rows],.016,'ExecLeatherEdge',10)
        a.tube([p(s*.398,.092,.606),p(s*.56,.092,.643),p(s*.585,.092,.705),p(s*.585,.092,.946)],
               [.024,.026,.029,.03],'ExecBrass',12)
        a.box(p(s*.575,.069,.966),(.14,.571,.091),'ExecLeather',.039,4,R)
    for i in (-1,0,1):
        a.tube([p(i*.22,.267,1.035),p(i*.203,.299,1.183),p(i*.171,.322,1.379)],
               .008,'ExecLeatherEdge',7)
    # The chair is visually behind the washer radius but in front of the window ledge.
    # Slim the tactile silhouette in depth; the physical origin stays on its caster hub.
    a.v=[V((v.x,v.y*.71-.069,v.z)) for v in a.v]
    return a.final()

def sideboard():
    root=V((-4.65,1.51,0));a=Part('Office_Cabinet',root)
    def p(x,y,z):return root+V((x,y,z))
    a.box(p(0,0,.188),(1.638,.687,.142),'ExecBlack',.034,4)
    a.box(p(0,0,.622),(1.755,.884,.836),'ExecWalnut',.051,5)
    a.box(p(0,-.002,1.053),(1.829,.947,.095),'ExecOak',.042,5)
    a.box(p(0,-.467,1.029),(1.718,.019,.049),'ExecBrass',.008,2)
    for s in (-1,1):
        for y in (-.292,.276):
            a.cyl(p(s*.732,y,.116),.055,.231,'ExecBrass',n=20,b=.012,rt=.071)
        a.box(p(s*.429,-.464,.633),(.82,.088,.705),'ExecOakDark',.034,4)
        for j in range(12):
            xx=s*.429-.368+j*.067
            a.box(p(xx,-.517,.628),(.030,.033,.626),
                  'ExecOak' if j%5==1 else 'ExecRib',.012,3)
        a.box(p(s*.437,-.543,.793),(.264,.054,.06),'ExecGlint',.025,4)
    # Brass orrery on stone, with three real metal bands and one ceramic centre.
    ctr=p(-.481,.082,1.59)
    a.box(p(-.484,.075,1.177),(.43,.412,.153),'ExecBlack',.04,4)
    a.rod(p(-.484,.075,1.241),ctr-V((0,0,.06)),.028,'ExecBrass',18)
    a.ball(ctr,(.108,.108,.108),'ExecCrema',n=26,k=17)
    for t,d in enumerate([(0,1,.3),(1,-.28,.76),(.34,1,-.70)]):
        r=.250+.028*t
        a.revolve(ctr,[(r-.017,-.015),(r+.008,-.015),(r+.018,-.003),(r+.011,.019),(r-.018,.014)],
                  'ExecBrass' if t!=1 else 'ExecSlate',n=44,d=d,ring=True)
    for i,r in enumerate((-3,8,-10)):
        a.box(p(.36,-.093,1.128+.069*i),(.448-.024*i,.458,.052),
              ['ExecSlate','ExecPaper','ExecForest'][i],.01,2,rot('Z',r))
    a.box(p(.347,-.139,1.298),(.273,.099,.012),'ExecBrass',.006,2,rot('Z',-10))
    # Ease the edge of the sideboard behind the swept outer-aim envelope.
    a.v=[v+V((0,.245,0)) for v in a.v]
    return a.final()

def rubberplant():
    root=V((4.76,1.85,0));a=Part('Office_Plant',root)
    def p(x,y,z):return root+V((x,y,z))
    a.revolve(root,[(.335,0),(.366,.028),(.39,.181),(.414,.559),(.43,.595),(.427,.625),(.402,.63),(.366,.608),(.345,.565),(.309,.096)],'ExecSlate',56)
    a.revolve(root,[(.387,.136),(.403,.149),(.405,.213),(.399,.223),(.376,.181)],
              'ExecBrass',52,ring=True)
    a.revolve(root,[(.39,.559),(.423,.565),(.437,.589),(.431,.628),(.403,.639),(.38,.618),(.371,.594)],
              'ExecBrass',56,ring=True)
    a.cyl(p(0,0,.569),.363,.030,'ExecSoil',n=48,b=.007)
    for j in range(21):
        t=j*2*pi/21
        a.rod(p(.39*cos(t),.39*sin(t),.245),p(.414*cos(t),.414*sin(t),.539),
              .013,'ExecLeatherEdge',8,rb=.010)
    a.tube([p(0,0,.57),p(-.036,-.006,.91),p(.069,.018,1.25),p(-.036,.018,1.817),p(-.148,-.025,2.311),p(-.163,-.001,2.587)],
           [.059,.045,.048,.036,.03,.017],'ExecOakDark',15)
    specs=[
        (.04,.03,1.16,198,.61,.328,.145),(.084,.02,1.28,7,.60,.48,.167),(-.00,.054,1.48,277,.48,.44,.177),
        (-.038,.017,1.72,139,.57,.45,.16),(-.07,.019,1.89,23,.64,.59,.19),(-.105,-.023,2.059,219,.54,.49,.155),
        (-.14,-.024,2.23,333,.53,.42,.176),(-.147,-.023,2.414,108,.38,.38,.136),(-.163,-.007,2.537,10,.34,.417,.114)
    ]
    for j,(x,y,z,ang,span,h,w) in enumerate(specs):
        u=V((cos(math.radians(ang)),sin(math.radians(ang)),0))
        v=V((-u.y,u.x,0)); base=p(x,y,z)
        start=base+u*.118+V((0,0,.12))
        a.rod(base,start,.019,'ExecLeafDark',11,rb=.014)
        verts=[];f=[];cols=[];veins=[]
        for k in range(13):
            q=k/12
            center=start+u*(span*q**1.15)+V((0,0,h*(1.9*q-1.10*q*q)))
            n=V((0,0,span*1.15*q**.15))-u*h*(1.90-2.20*q)
            n.normalize()
            radius=max(.007,w*(sin(pi*q**.78)**.706))
            side=v+V((0,0,.16*sin(j*.91+q) ))
            edges=[center+side*radius+n*radius*.21,center+n*.011,
                   center-side*radius+n*radius*.24,
                   center-side*radius+n*(radius*.24-.016),center-n*.012,center+side*radius+n*(radius*.21-.016)]
            verts.extend(edges);veins.append(center+n*.017)
            if k:
                for i in range(6):
                    a0=(k-1)*6+i;a1=(k-1)*6+(i+1)%6;f.append((a0,a1,a1+6,a0+6))
                    cols.append('ExecLeafLight' if i==0 and j%2==0 else 'ExecLeaf' if i<2 or i in (2,5) else 'ExecLeafDark')
        f.extend([tuple(reversed(range(6))),tuple(range(72,78))]);cols.extend(['ExecLeaf','ExecLeaf'])
        a.add((0,0,0),verts,f,cols)
        a.tube(veins[:-1],[.012-.00083*j for j in range(12)],'ExecLeafLight',9)
    return a.final()

def executive():
    return group_export('Executive',[walls(),armchair(),rubberplant(),sideboard()])

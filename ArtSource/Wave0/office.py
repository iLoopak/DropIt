"""One cutaway office. Keep the centre muted: the machine and the contact point own it."""
def shell():
    a=Part('Office_Back')
    # Exposed cut pillars, continuous lower wainscot across the rear and window reveals
    a.box((0,2.71,2.675),(11.90,.28,5.35),'Sage',.042,4)
    a.box((0,2.546,.617),(11.63,.068,1.22),'SageBase',.03)
    for z,col,w,d in [(.09,'PineLight',.18,.13),(.174,'SageBase',.034,.137),(1.21,'SageEdge',.107,.145),(5.15,'SageBase',.19,.13),(5.27,'SageEdge',.145,.24)]:
        a.box((0,2.544-d*.5,z),(11.7,d,w),col,.018)
    for i in [-5,-4,-3,-2,-1,0,1,2,3,4,5]:
        a.box((1.06*i,2.5,.67),(.03,.036,.99),'Sage',.012,2)
    for s in (-1,1):
        a.box((s*5.849,.746,2.675),(.265,4.114,5.35),'Sage',.045,4)
        a.box((s*5.824,.658,.61),(.27,3.8,1.22),'SageBase',.026,3)
        a.box((s*5.69,.67,1.21),(.13,3.83,.106),'SageEdge',.02)
        a.box((s*5.69,.67,.085),(.13,3.83,.17),'PineLight',.02)
        a.box((s*5.69,.67,5.27),(.17,3.86,.145),'SageEdge',.02)
        a.box((s*5.81,-1.215,2.675),(.38,.27,5.35),'Custard',.04,4)
        a.box((s*5.812,-1.342,2.675),(.258,.023,5.21),'Oat',.011,2)
        a.box((s*5.81,-1.19,.14),(.376,.312,.27),'Break',.025)
    # Large inset venetian windows with two counterweight tassels.
    for s in (-1,1):
        x=s*3.13
        a.box((x,2.519,3.063),(3.774,.13,3.255),'SageBase',.062,4)
        a.box((x,2.466,3.072),(3.667,.148,3.137),'SageEdge',.054,4)
        a.box((x,2.395,3.079),(3.46,.089,2.92),'BackGlass',.035)
        for j in (-1,1):
            a.box((x+j*.853,2.349,3.08),(1.655,.028,2.795),'LightGlass',.01)
            a.box((x+j*.853,2.334,1.952),(1.654,.021,.549),'Turq',.007,2)
        for dz in [1.737,2.084,2.431,2.778,3.125]:
            a.box((x+.05,2.321,dz),(3.26,.012,.075),'LightGlass',.005,1)
        a.box((x,2.30,3.08),(.092,.13,2.91),'SageEdge',.022,3)
        a.box((x,2.277,1.543),(3.89,.52,.138),'SageEdge',.038,4)
        for j in (-1,1):
            a.box((x+j*1.685,2.27,3.089),(.088,.192,2.995),'SageEdge',.026)
        a.box((x,2.162,4.562),(3.76,.345,.216),'SageEdge',.045,4)
        a.box((x,2.135,4.462),(3.53,.145,.081),'Teal',.026)
        low=4.343
        for l in range(7 if s<0 else 10):
            low=4.322-l*.19
            a.box((x,2.172,low),(3.467,.241,.046),'Oat' if s<0 else 'SageEdge',.018,2,rot('X',27 if s<0 else 35))
        a.box((x,2.186,low-.16),(3.49,.222,.103),'SageEdge',.027)
        for j in (-1,1):
            a.rod((x+j*1.272,2.044,low-.16),(x+j*1.272,2.044,4.48),.015,'Sand',8)
        xp=x+s*1.618
        a.rod((xp,2.005,2.217),(xp,2.005,4.48),.012,'Sand',8)
        a.cyl((xp,2.005,2.175),.045,.147,'Teal',n=16,b=.011,rt=.026)
    return a.final()

def chair():
    # A softly upholstered swivel shell, with a brass lever and twin castors.
    base=V((-1.64,1.36,0))
    a=Part('Office_Chair',base)
    for j in range(5):
        t=(j+.21)*2*pi/5;u=V((cos(t),sin(t),0));v=V((-sin(t),cos(t),0))
        c=base+u*.44
        a.rod(base+V((0,0,.237)),c+V((0,0,.16)),.061,'PineDeep',12,rb=.047)
        a.cyl(c+V((0,0,.142)),.04,.111,'Bolt',n=12)
        for s in (-1,1):
            p=c+v*(.026*s)+V((0,0,.075))
            a.cyl(p,.075,.05,'Rubber',v,n=18,b=.008)
            a.cyl(p+s*v*.025,.034,.013,'Tin',v,n=12)
    a.cyl(base+V((0,0,.371)),.073,.432,'Tin',b=.017)
    a.cyl(base+V((0,0,.268)),.11,.243,'PineDeep',b=.015,rt=.09)
    a.cyl(base+V((0,0,.375)),.102,.045,'Honey',b=.012)
    R=rot('Z',19)
    def p(x,y,z): return base+R@V((x,y,z))
    a.box(p(0,0,.546),(.44,.401,.139),'Bolt',.05,3,R)
    a.box(p(0,0,.62),(.948,.843,.113),'PineDeep',.054,5,R)
    a.box(p(0,0,.704),(.963,.839,.193),'Pine',.09,5,R)
    a.box(p(0,-.015,.718),(.969,.838,.028),'PineLight',.013,3,R)
    a.rod(p(.15,0,.548),p(.495,-.04,.488),.018,'Tin')
    a.box(p(.52,-.04,.489),(.123,.117,.037),'Honey',.018,3,R)
    a.box(p(0,.388,.79),(.24,.119,.44),'PineDeep',.032,3,R@rot('X',-12))
    a.box(p(0,.415,1.113),(.917,.174,.541),'PineDeep',.084,4,R@rot('X',-10))
    a.box(p(0,.354,1.115),(.91,.18,.548),'Pine',.086,5,R@rot('X',-10))
    for j in (-1,0,1):
        a.cyl(p(j*.245,.267,1.149),.029,.026,'PineLight',R@V((0,-1,.17)),16,.006)
    for s in (-1,1):
        a.tube([p(s*.391,.042,.613),p(s*.52,.042,.62),p(s*.579,.042,.667),p(s*.579,.042,.906)],.034,'Tin',10)
        a.box(p(s*.572,.008,.924),(.143,.589,.093),'PineDeep',.041,4,R)
    return a.final()

def plant():
    base=V((-4.605,.20,0));a=Part('Office_Plant',base)
    def p(x,y,z): return base+V((x,y,z))
    a.revolve(base,[(.333,0),(.36,.012),(.382,.064),(.389,.092),(.433,.51),(.431,.593),(.407,.625),(.385,.624),(.347,.529),(.295,.09)],'Pot',40)
    a.cyl(p(0,0,.051),.396,.101,'Walnut',n=40,b=.025,rt=.420)
    a.revolve(base,[(.412,.503),(.452,.51),(.465,.528),(.465,.623),(.453,.646),(.425,.65),(.385,.647),(.374,.627),(.373,.521)],'Copper',40,ring=True)
    a.cyl(p(0,0,.581),.372,.038,'Soil',n=36)
    # Each leaf is a closed ribbed lance, curving from its own branch towards the light.
    for j,(angle,rad,high,bend,width) in enumerate([(5,.92,1.83,.29,.232),(64,.87,2.23,.32,.246),(149,1.02,1.68,.37,.229),(195,.86,2.278,.446,.223),(240,.82,1.55,.381,.258),(302,.879,1.42,.34,.207),(176,.42,2.761,.17,.142),(334,.622,2.309,.35,.191),(119,.579,2.472,.27,.189),(40,.265,2.934,.032,.136),(274,.391,2.025,.274,.197)]):
        t=math.radians(angle)
        d=V((cos(t),sin(t),0)); side=V((-sin(t),cos(t),0))
        stem=p(0,0,.562)+d*(.08 if j<6 else .05)
        root=stem+d*.071+V((0,0,(high-.56)*.31))
        a.rod(stem,root,.028,'LeafDark',10,rb=.021)
        v=[];f=[];cols=[]
        col=['Leaf','LeafTip','LeafDark','Leaf','LeafTip'][j%5]
        for k in range(11):
            q=k*.1
            cen=root+d*((rad-.143)*q**1.79)+V((0,0,(high-root.z)*q*(1.60-.60*q)-bend*q**5))
            w=max(.011,width*(sin(q**1.56*pi)**.69))
            dz=(high-root.z)*(1.60-1.20*q)-5*bend*q**4
            n=V((0,0,1.79*(rad-.143)*q**.79))-d*dz;n.normalize()
            h=side+V((0,0,.31*sin(.82*j+q)))
            v.extend([cen-h*w+n*.3*w,cen+n*.017,cen+h*w+n*.25*w,cen+h*w+n*(.25*w-.017),cen-n*.013,cen-h*w+n*(.3*w-.017)])
            if k:
                for i in range(6):
                    a0=(k-1)*6+i;a1=(k-1)*6+(i+1)%6;f.append((a0,a1,a1+6,a0+6));cols.append(col if i<2 else 'LeafDark' if i in (3,4) and j%2==0 else col)
        f.extend([tuple(reversed(range(6))),tuple(range(60,66))]);cols.extend([col,col])
        a.add((0,0,0),v,f,cols)
    return a.final()

def filing():
    base=V((4.63,.798,0));a=Part('Office_Cabinet',base)
    def p(x,y,z):return base+V((x,y,z))
    a.box(p(0,.02,.067),(1.492,.818,.134),'PineDeep',.034)
    a.box(p(0,0,.905),(1.592,.93,1.633),'Teal',.058,4)
    a.box(p(0,0,1.744),(1.64,1.021,.096),'PineLight',.04,4)
    for i in range(3):
        z=.382+i*.502
        a.box(p(0,-.476,z),(1.483,.072,.46),'PineLight',.032,3)
        a.box(p(0,-.51,z+.083),(.421,.048,.155),'Alu',.021,3)
        a.box(p(0,-.54,z+.083),(.364,.017,.101),'Oat',.007,2)
        for s in [-1,1]:
            a.rod(p(.246*s,-.506,z-.054),p(.246*s,-.592,z-.054),.031,'Tin',14)
        a.box(p(0,-.576,z-.063),(.559,.085,.081),'Alu',.031,3)
    # Three filing folders flank a squat, rounded clock. No generated text.
    for i,col in enumerate(('Sand','Caramel','SageEdge')):
        x=-.622+i*.185; h=[.805,.749,.801][i]
        a.box(p(x,0,1.795+h*.5),(.177,.529,h),col,.022,2)
        a.box(p(x,-.272,1.76+h*.758),(.128,.017,.237),'Paper',.008,2)
        a.cyl(p(x,-.272,1.942),.038,.017,'Bolt',(0,-1,0),n=18)
    a.box(p(.368,-.038,1.85),(.576,.34,.118),'Walnut',.034)
    ctr=p(.37,-.074,2.205)
    a.cyl(ctr,.352,.237,'Teal',(0,-1,0),n=48,b=.038)
    a.cyl(ctr+V((0,-.113,0)),.322,.073,'Honey',(0,-1,0),n=48,b=.021)
    a.cyl(ctr+V((0,-.15,0)),.283,.028,'Paper',(0,-1,0),n=48,b=.01)
    for j in range(12):
        t=j*pi/6
        a.box(ctr+V((.237*sin(t),-.167,.237*cos(t))),(.019,.011,.036 if j%3==0 else .021),'Teal',.003,2,rot('Y',j*30))
    a.rod(ctr+V((0,-.178,0)),ctr+V((.148,-.178,.128)),.017,'PineDeep',10)
    a.rod(ctr+V((0,-.177,0)),ctr+V((-.113,-.177,.066)),.019,'PineDeep',10)
    a.cyl(ctr+V((0,-.19,0)),.032,.043,'Honey',(0,-1,0),n=18,b=.008)
    return a.final()

def office():
    return group_export('Office',[shell(),chair(),plant(),filing()])

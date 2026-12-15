"""Reading salon, the second executive layout. Shared runtime envelope, different use and silhouette."""
def architecture():
    a=Part('Office_Back')
    # Unbroken cut rims mate to the current slab. The architecture keeps all depth in the 4.2 m bay.
    a.box((0,2.837,2.675),(11.94,.025,5.35),'ExecOakDark',.012)
    a.box((0,2.621,.110),(11.77,.379,.219),'ExecWalnut',.019)
    a.box((0,2.345,5.224),(11.77,.805,.252),'ExecWalnut',.038,4)
    a.box((0,1.961,5.147),(11.63,.080,.098),'ExecOak',.029,3)
    a.box((0,1.917,5.149),(11.53,.022,.035),'ExecGlint',.008,2)
    for s in (-1,1):
        a.box((s*5.844,.751,2.675),(.274,4.088,5.35),'ExecFelt',.037,4)
        a.box((s*5.798,-1.207,2.675),(.401,.284,5.35),'ExecCutClay',.034,4)
        a.box((s*5.800,-1.341,2.675),(.270,.018,5.236),'ExecCutEdge',.006,2)
        a.box((s*5.801,-1.347,2.674),(.034,.007,5.219),'ExecOakDark',.003,2)
        a.box((s*5.727,.778,.494),(.105,3.91,.934),'ExecWalnut',.026,3)
        a.box((s*5.659,.739,.933),(.046,3.85,.039),'ExecBrass',.011,2)
        a.box((s*5.728,.771,5.234),(.169,4.078,.171),'ExecWalnut',.032,4)
        # One slim outward wall light at each end, not part of the central route.
        a.box((s*5.696,1.029,3.064),(.163,.160,.701),'ExecBlack',.029,4)
        a.box((s*5.602,1.029,3.081),(.035,.099,.527),'ExecPorcelain',.015,3)
        a.box((s*5.584,1.029,3.089),(.022,.048,.586),'ExecBrass',.008,2)
    # Left glazing band: three generous bays rather than five symmetrical office panes.
    a.box((-1.732,2.664,.622),(7.13,.286,1.066),'ExecWalnut',.035)
    a.box((-1.732,2.438,1.116),(7.086,.362,.151),'ExecOak',.036,4)
    a.box((-1.731,2.255,1.111),(6.994,.043,.039),'ExecGlint',.010,3)
    a.box((-1.74,2.545,4.907),(7.071,.388,.18),'ExecBlack',.032)
    a.box((-1.732,2.812,3.039),(7.02,.022,3.61),'ExecLoungeSky',.009,3)
    a.box((-1.732,2.795,1.691),(7.020,.012,.856),'ExecLoungeCloud',.005,2)
    # Original skyline massing, shallow real mesh aligned behind the glass divider.
    terrain=[(-5.235,1.245),(1.777,1.245),(1.777,2.42),(1.178,2.48),(.82,2.32),(.223,2.46),
             (-.133,2.36),(-.594,2.57),(-1.28,2.47),(-1.77,2.68),(-2.328,2.6),(-2.934,2.77),
             (-3.46,2.56),(-4.18,2.38),(-4.64,2.50),(-5.235,2.40)]
    a.poly(terrain,0,.012,'ExecDistant',p=(0,2.781,0),R=rot('X',90))
    def tower(poly,depth,swatch): a.poly(poly,0,.014,swatch,p=(0,depth,0),R=rot('X',90))
    tower([(-4.89,1.21),(-3.625,1.21),(-3.625,2.33),(-3.81,2.33),(-3.81,2.53),
           (-4.65,2.53),(-4.65,2.32),(-4.89,2.32)],2.744,'ExecMidrise')
    tower([(-2.96,1.21),(-2.25,1.21),(-2.25,3.297),(-2.40,3.37),(-2.40,3.55),
           (-2.80,3.55),(-2.80,3.40),(-2.96,3.258)],2.731,'ExecCity')
    tower([(-.83,1.21),(.375,1.21),(.375,2.66),(.203,2.66),(.203,2.795),(-.57,2.795),(-.57,2.66),(-.83,2.66)],
          2.720,'ExecMidrise')
    tower([(1.02,1.21),(1.69,1.21),(1.69,2.09),(1.02,2.09)],2.714,'ExecCity')
    for x,z,w,count in [(-4.27,1.55,.29,4),(-2.61,1.63,.24,7),(-.2,1.52,.23,5),(1.376,1.52,.133,3)]:
        for i in range(count):
            for j in (-1,1):
                a.box((x+w*j,2.702,z+i*.195),(.075,.011,.052),'ExecWindow',.003,2)
    a.cyl((-.772,2.759,4.29),.246,.013,'ExecSun',(0,-1,0),n=44,b=.004)
    for x in (-5.285,-2.957,-.633,1.736):
        a.box((x,2.498,3.05),(.12,.27,3.862),'ExecBlack',.024,4)
        a.box((x,2.343,3.046),(.029,.044,3.739),'ExecBrass',.011,2)
    a.box((-1.74,2.563,4.742),(6.956,.126,.082),'ExecBrass',.020,2)
    # One partially lowered honey shade identifies a room used for informal reading.
    a.box((-4.103,2.506,4.412),(2.146,.089,.581),'ExecLoungeCloud',.018,3)
    for w in range(13):
        a.box((-5.096+w*.167,2.454,4.414),(.009,.015,.568),'ExecCrema',.003,2)
    a.box((-4.104,2.471,4.106),(2.111,.155,.066),'ExecCrema',.024,4)
    a.tube([(-5.04,2.421,4.777),(-5.063,2.419,4.394),(-5.057,2.419,3.963)],.013,'ExecBrass',9)
    a.ball((-5.057,2.419,3.936),(.022,.022,.058),'ExecCrema',n=14,k=7)
    a.poly([(0.352,3.591),(.811,4.196),(.859,4.196),(.399,3.591)],0,.009,'ExecWindow',
           p=(0,2.688,0),R=rot('X',90))
    # Library wall on the right, with functioning depth as individual shelving.
    a.box((3.704,2.727,2.996),(3.935,.216,3.976),'ExecSlate',.037,4)
    a.box((3.706,2.554,1.608),(3.924,.484,.129),'ExecOak',.027,3)
    for x in (1.785,3.074,4.307,5.676):
        a.box((x,2.543,3.03),(.137,.477,3.874),'ExecWalnut',.032,4)
        a.box((x,2.291,3.035),(.028,.041,3.725),'ExecBrass',.009,2)
    for z in (2.286,2.956,3.642,4.311,4.942):
        a.box((3.717,2.523,z),(3.832,.469,.118),'ExecOak',.024,3)
        a.box((3.72,2.277,z),(3.755,.036,.045),'ExecGlint',.013,3)
    # Varied broad book blocks with visible gaps; no cover textures or logos.
    groups=[(1.95,1.673,5,.100,.38),(3.19,1.673,6,.116,.44),(4.59,1.673,6,.098,.39),
            (2.08,2.349,5,.113,.44),(3.50,2.349,4,.119,.45),(4.48,2.349,6,.103,.42),
            (1.906,3.014,8,.084,.45),(3.23,3.014,5,.113,.47),(4.71,3.014,6,.087,.38),
            (2.18,3.702,4,.126,.43),(3.41,3.702,5,.101,.48),(4.51,3.702,5,.106,.42),
            (2.02,4.369,5,.098,.36),(3.21,4.369,5,.102,.41),(4.76,4.369,5,.098,.40)]
    tones=['ExecLoungeBooks','ExecForest','ExecPaper','ExecRoof','ExecWalnut','ExecOakLight','ExecSlate']
    for i,(x,z,n,w,h) in enumerate(groups):
        for j in range(n):
            col=tones[(i*3+j*2)%len(tones)]
            xx=x+(w+.022)*j; h0=h+.064*cos(i+1.23*j)
            y=2.483+.019*sin(i+j)
            a.box((xx,y,z+h0*.5),(w,.267,h0),col,.012,2)
            if (i+j)%3==0:
                a.box((xx,y-.139,z+h0*.76),(w*.75,.013,.036),'ExecCrema',.005,2)
            if (i+j)%3==1:
                a.box((xx,y-.139,z+.082),(w*.76,.012,.022),'ExecBrass',.005,2)
    # Open shelf sculpture, an asymmetrical interlocking pair of bent copper rings.
    loc=(4.011,2.419,4.594)
    for i,d in enumerate([(0,1,.6),(1,.42,.3)]):
        r=.166+i*.026
        a.revolve(loc,[(r-.017,-.011),(r+.006,-.013),(r+.016,.001),(r+.003,.014),(r-.018,.012)],
                  'ExecBrass' if not i else 'ExecBlack',n=34,d=d,ring=True)
    a.box((4.013,2.396,4.396),(.474,.281,.054),'ExecBlack',.021,3)
    return a.final()

def seat_shell(a,root,rows,colors,R=None):
    R=R if R is not None else Matrix.Identity(3)
    n=48; v=[]; f=[]; cols=[]
    for j,(z,x,y,d) in enumerate(rows):
        for k in range(n):
            ang=2*pi*k/n; c=cos(ang); s=sin(ang)
            v.append(root+R@V((x*math.copysign(abs(c)**.63,c),y+d*s-.074*c*c,z)))
        if j:
            for k in range(n):
                b=(j-1)*n+k; c=(j-1)*n+(k+1)%n
                f.append((b,c,c+n,b+n));cols.append(colors[0 if .1*n<k<.42*n else 1])
    f.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))])
    cols.extend([colors[0],colors[1]])
    a.add((0,0,0),v,f,cols)

def lounge():
    base=V((-4.33,1.90,0));a=Part('Office_Lounge',base)
    def p(x,y,z):return base+V((x,y,z))
    # Low, rounded lounge sofa with two hand-seamed cushions and a walnut plinth.
    a.box(p(0,.025,.225),(2.161,.982,.223),'ExecWalnut',.104,5)
    a.box(p(0,.016,.305),(2.173,.993,.072),'ExecBrass',.033,4)
    a.box(p(0,.004,.377),(2.205,1.026,.155),'ExecBlack',.072,5)
    for x in (-.845,.845):
        for y in (-.332,.351):
            a.cyl(p(x,y,.111),.065,.219,'ExecWalnut',n=28,b=.019,rt=.092)
            a.cyl(p(x,y,.050),.072,.084,'ExecBrass',n=26,b=.010,rt=.076)
    a.box(p(0,-.013,.649),(1.830,.907,.318),'ExecForest',.144,6)
    for s in (-1,1):
        a.box(p(s*.454,-.091,.765),(.906,.849,.238),'ExecLoungeHide',.111,6)
        a.box(p(s*.454,-.091,.822),(.884,.817,.124),'ExecLoungeStitch',.053,5)
        a.box(p(s*.454,-.110,.841),(.851,.738,.117),'ExecLoungeHide',.054,5)
        a.box(p(s*.966,.091,.824),(.300,.894,.386),'ExecLoungeHide',.141,6,rot('X',-8))
        a.tube([p(s*1.03,-.268,.767),p(s*1.041,-.16,.981),p(s*1.042,.16,1.004),p(s*1.006,.403,.963)],
               .020,'ExecLoungeStitch',10)
    seat_shell(a,base,[(.642,.91,.359,.116),(.739,1.024,.370,.146),(.956,1.018,.397,.161),
                       (1.143,.993,.412,.157),(1.297,.881,.421,.139),(1.405,.761,.414,.111),(1.422,.710,.410,.083)],
               ['ExecLeather','ExecLoungeHide'])
    for s in (-1,1):
        a.box(p(s*.424,.254,1.090),(.821,.287,.510),'ExecLoungeHide',.133,6,rot('X',-14))
        a.tube([p(s*.795,.099,.904),p(s*.819,.111,1.05),p(s*.780,.150,1.245)],.013,'ExecLoungeStitch',9)
    pillow=rot('Y',-15)@rot('X',11)@rot('Z',-16)
    a.box(p(-.619,.077,1.048),(.422,.201,.418),'ExecLoungeCushion',.096,6,pillow)
    a.tube([p(-.774,-.021,.938),p(-.755,-.033,1.059),p(-.715,-.021,1.158)],
           .008,'ExecCrema',7)
    return a.final()

def side_table():
    base=V((-2.87,2.13,0));a=Part('Office_Accent',base)
    def p(x,y,z):return base+V((x,y,z))
    a.revolve(base,[(.276,0),(.337,.023),(.341,.086),(.282,.117),(.124,.164),(.079,.176)],
              ['ExecBlack','ExecBrass','ExecBrass','ExecBlack','ExecBlack'],52)
    a.cyl(p(0,0,.360),.047,.438,'ExecBrass',n=28,b=.016)
    a.revolve(base,[(.223,.555),(.327,.583),(.357,.603),(.358,.632),(.342,.653),(.321,.657)],
              ['ExecBlack','ExecOakDark','ExecBrass','ExecGlint','ExecOak'],52)
    a.revolve(p(-.054,.012,.657),[(.089,0),(.110,.033),(.121,.160),(.101,.227),(.059,.267),
                 (.055,.302),(.044,.302),(.042,.267),(.072,.200),(.074,.042)],'ExecLoungeAmber',n=36)
    a.rod(p(-.061,.012,.922),p(-.093,.040,1.249),.013,'ExecBrass',9,rb=.008)
    a.ball(p(-.095,.041,1.238),(.029,.018,.052),'ExecCrema',n=22,k=9,R=rot('Y',-12))
    a.box(p(.163,-.015,.679),(.208,.319,.039),'ExecForest',.016,3,rot('Z',-14))
    a.box(p(.163,-.02,.703),(.177,.272,.017),'ExecPaper',.007,2,rot('Z',-14))
    return a.final()

def visitor():
    base=V((-.17,1.98,0));a=Part('Office_Chair',base)
    R=rot('Z',-11)
    def p(x,y,z):return base+R@V((x,y,z))
    # Sled chair: broad open silhouette and horizontal arms; no office casters.
    for s in (-1,1):
        a.tube([p(s*.407,-.339,.023),p(s*.451,-.328,.076),p(s*.461,-.252,.117),
                p(s*.479,.330,.167),p(s*.447,.333,.549),p(s*.421,.281,.771),p(s*.409,-.229,.813)],
               [.022,.033,.040,.045,.047,.046,.039],'ExecBrass',14)
        a.box(p(s*.433,-.025,.822),(.135,.543,.089),'ExecWalnut',.038,4,R)
        a.box(p(s*.424,-.202,.034),(.104,.163,.068),'ExecBlack',.018,3,R)
    a.box(p(0,-.018,.559),(.870,.836,.137),'ExecWalnut',.065,5,R)
    a.box(p(0,-.032,.658),(.884,.839,.197),'ExecLoungeHide',.090,5,R)
    seat_shell(a,base,[(.675,.384,.308,.064),(.78,.422,.334,.084),(1.00,.431,.365,.096),
                       (1.18,.426,.392,.089),(1.346,.369,.406,.078),(1.41,.295,.408,.051)],
               ['ExecLeather','ExecLoungeHide'],R)
    a.tube([p(-.318,.284,1.344),p(-.17,.302,1.381),p(.142,.302,1.381),p(.336,.285,1.337)],
           .014,'ExecLoungeStitch',10)
    return a.final()

def credenza():
    base=V((2.94,2.24,0));a=Part('Office_Cabinet',base)
    def p(x,y,z):return base+V((x,y,z))
    a.box(p(0,-.04,.163),(1.723,.551,.144),'ExecBlack',.038,4)
    a.box(p(0,-.044,.610),(1.778,.716,.888),'ExecWalnut',.067,5)
    a.box(p(0,-.052,1.068),(1.807,.763,.106),'ExecOakLight',.046,4)
    for i in range(3):
        x=(i-1)*.551
        a.box(p(x,-.409,.635),(.512,.074,.718),'ExecOakDark',.043,4)
        a.box(p(x,-.451,.631),(.433,.033,.588),'ExecSlate',.035,4)
        a.box(p(x,-.478,.790),(.277,.059,.054),'ExecBrass',.023,4)
        for j in range(4):
            a.box(p(x-.137+j*.089,-.475,.554),(.020,.025,.214),'ExecLeatherEdge',.007,2)
    for s in (-1,1):
        for y in (-.266,.188):
            a.cyl(p(s*.75,y,.103),.069,.206,'ExecBrass',n=28,b=.020,rt=.087)
    a.box(p(.502,-.062,1.171),(.379,.281,.103),'ExecWalnut',.029,3)
    a.box(p(.502,-.074,1.228),(.356,.269,.032),'ExecBrass',.012,3)
    return a.final()

def screen_plant():
    base=V((4.86,1.71,0));a=Part('Office_Plant',base)
    def p(x,y,z):return base+V((x,y,z))
    a.revolve(base,[(.286,0),(.309,.025),(.328,.212),(.361,.505),(.373,.544),
                    (.361,.569),(.331,.57),(.304,.552),(.28,.130)],'ExecLoungeAmber',n=48)
    a.revolve(base,[(.332,.412),(.355,.423),(.357,.452),(.347,.463),(.329,.442)],
              'ExecBrass',n=48,ring=True)
    a.cyl(p(0,0,.539),.303,.039,'ExecSoil',n=44,b=.008)
    # Upright folded leaves are deliberately unlike the larger rubber plant upstairs.
    for j,(phi,reach,length,width) in enumerate([(6,.44,1.25,.134),(51,.40,1.79,.139),(98,.37,1.48,.111),(140,.32,1.94,.138),
                                                  (193,.409,1.51,.138),(235,.302,1.17,.122),(278,.337,1.72,.158),
                                                  (325,.339,1.42,.13),(24,.09,2.04,.132),(169,.105,1.59,.094)]):
        t=math.radians(phi);fwd=V((cos(t),sin(t),0));side=V((-fwd.y,fwd.x,0))
        v=[]; f=[]; cm=[]
        for k in range(12):
            q=k/11
            pos=p(0,0,.522+length*q)+reach*(.17+.83*q**1.5)*fwd
            r=max(.008,width*sin(pi*q)**.62*(1.15-.27*q))
            d=r*.41
            v.extend([pos-side*r,pos+fwd*d,pos+side*r,pos+side*r-fwd*.012,pos+fwd*(d-.017),pos-side*r-fwd*.012])
            if k:
                for i in range(6):
                    a0=(k-1)*6+i;a1=(k-1)*6+(i+1)%6;f.append((a0,a1,a1+6,a0+6));cm.append(['ExecLeafLight','ExecLeaf','ExecLeafDark','ExecLeafDark','ExecLeafDark','ExecLeaf'][i])
        f.extend([tuple(reversed(range(6))),tuple(range(66,72))]);cm+=['ExecLeaf','ExecLeaf']
        a.add((0,0,0),v,f,cm)
    return a.final()

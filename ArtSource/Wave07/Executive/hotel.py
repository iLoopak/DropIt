"""One original boutique-room shell, plus four mirror-safe modular furnishings."""
def hotel_walls():
    a=Part('Hotel_Back')
    # Plaster reveals frame the salon. Layered edge detail shares the city cutaway silhouette.
    a.box((0,2.833,2.675),(11.94,.029,5.35),'HotelWood',.013,3)
    a.box((0,2.601,.726),(11.813,.396,1.457),'HotelPlaster',.031,4)
    a.box((0,2.388,.137),(11.74,.083,.237),'HotelWood',.021,3)
    a.box((0,2.365,.254),(11.695,.034,.04),'HotelGold',.006,2)
    a.box((0,2.515,5.091),(11.79,.587,.507),'HotelPeach',.038,4)
    a.box((0,2.224,4.866),(11.70,.127,.072),'HotelCream',.022,3)
    for s in (-1,1):
        a.box((s*5.842,.747,2.675),(.274,4.094,5.35),'HotelPeach',.038,4)
        a.box((s*5.807,-1.207,2.675),(.385,.285,5.35),'HotelCream',.043,4)
        a.box((s*5.815,-1.343,2.675),(.087,.014,5.248),'HotelRose',.005,2)
        a.box((s*5.711,.742,.138),(.112,3.892,.263),'HotelWood',.016,3)
        a.box((s*5.726,.709,5.11),(.173,4.073,.414),'HotelCream',.025,4)
        a.box((s*5.672,.674,4.889),(.071,3.939,.043),'HotelGlint',.013,3)
        x=s*3.395
        a.box((x,2.662,3.08),(3.72,.295,3.206),'HotelWood',.061,4)
        a.box((x,2.492,3.083),(3.64,.214,3.124),'HotelCream',.053,4)
        # Shallow opaque 3D horizon just behind art-deco muntins.
        a.box((x,2.363,3.091),(3.37,.092,2.94),'HotelSky',.028,3)
        hills=[(x-1.657,1.656),(x+1.655,1.656),(x+1.655,2.448),(x+1.207,2.669),
               (x+.574,2.53),(x+.206,2.848),(x-.310,2.682),(x-.791,2.736),(x-1.21,2.471),(x-1.657,2.488)]
        a.poly(hills,0,.013,'HotelHills',p=(0,2.307,0),R=rot('X',90))
        if s<0:a.cyl((x+.684,2.285,3.842),.292,.014,'HotelGlint',(0,-1,0),n=46,b=.006)
        a.box((x,2.249,1.651),(3.81,.249,.159),'HotelCream',.052,5)
        for z in (2.513,3.680):
            a.box((x,2.282,z),(3.39,.124,.038),'HotelGold',.013,3)
        a.box((x,2.274,3.085),(.060,.144,2.901),'HotelCream',.019,3)
        a.rod((x-1.97,2.131,4.767),(x+1.97,2.131,4.767),.034,'HotelGold',18,edge=.011)
        for side in (-1,1):
            # Real gathered fabric, tapered at a tieback, then hanging loose.
            anchor=x+side*1.697
            rings=[(4.745,0,.396,.061),(4.602,-.018,.448,.074),(4.044,-.040,.479,.085),
                   (3.349,side*.063,.313,.061),(2.974,side*.110,.188,.053),
                   (2.498,side*.077,.403,.076),(1.744,side*.008,.494,.066),(1.568,0,.491,.063)]
            n=24;v=[];f=[];cm=[]
            for j,(z,dx,w,amp) in enumerate(rings):
                for i in range(n+1):
                    q=i/n
                    y=2.058+amp*cos(2*pi*q*3.7+.22*j)
                    v.extend([(anchor+dx+(q-.5)*w*2,y,z),(anchor+dx+(q-.5)*w*2,y+.036,z)])
                if j:
                    stride=(n+1)*2
                    for i in range(n):
                        now=j*stride+i*2;prev=now-stride
                        f.extend([(prev,prev+2,now+2,now),(prev+1,now+1,now+3,prev+3)])
                        col='HotelRust' if i%7<4 else 'HotelRose';cm.extend([col,'HotelGarnet'])
                    f.extend([(j*stride,(j-1)*stride,(j-1)*stride+1,j*stride+1),
                              (j*stride+2*n,j*stride+2*n+1,(j-1)*stride+2*n+1,(j-1)*stride+2*n)])
                    cm.extend(['HotelRust','HotelRust'])
            top=(len(rings)-1)*(n+1)*2
            for i in range(n):
                b=i*2;c=b+top
                f.extend([(b,b+1,b+3,b+2),(c,c+2,c+3,c+1)]);cm.extend(['HotelGarnet','HotelGarnet'])
            a.add((0,0,0),v,f,cm)
            y=2.046
            a.tube([(anchor+side*.116+.209*cos(2*pi*k/16),y+.130*sin(2*pi*k/16),2.981) for k in range(17)],
                   .026,'HotelGold',10)
    # Hotel corridor entrance. Repeated layouts use the same symmetric shell.
    a.box((0,2.409,2.044),(2.181,.588,4.079),'HotelPlaster',.062,5)
    poly=[(-.931,.08),(.931,.08),(.931,3.253)]
    poly += [(.931*cos(i*pi/16),3.253+.629*sin(i*pi/16)) for i in range(1,17)]
    a.poly(poly,0,.179,'HotelWood',p=(0,2.193,0),R=rot('X',90))
    poly2=[(-.766,.142),(.766,.142),(.766,3.256)]
    poly2 += [(.766*cos(i*pi/16),3.256+.448*sin(i*pi/16)) for i in range(1,17)]
    a.poly(poly2,0,.039,'HotelGarnet',p=(0,2.009,0),R=rot('X',90))
    a.tube([(-.833,1.994,.131),(-.833,1.994,3.247)]+[(.833*cos(pi-pi*i/30),1.994,3.247+.550*sin(pi-pi*i/30)) for i in range(1,30)]
           +[(.833,1.994,3.247),(.833,1.994,.131)],.018,'HotelGlint',12)
    a.box((0,1.961,.385),(1.224,.038,.423),'HotelWood',.027,3)
    a.box((0,1.969,2.166),(1.234,.033,2.487),'HotelWood',.027,3)
    a.box((0,1.940,2.802),(.378,.044,.216),'HotelGold',.026,4)
    # Three inlaid art-deco cuts in lieu of generated text on the door plaque.
    for i,w in enumerate((.051,.039,.051)):
        a.box(((i-1)*.103,1.911,2.804),(w,.024,.131),'HotelGarnet',.011,3)
    a.cyl((.535,1.921,1.173),.125,.064,'HotelGold',(0,-1,0),n=28,b=.015)
    a.box((.422,1.882,1.188),(.297,.080,.058),'HotelGlint',.027,4)
    return a.final()

def hotel_bed():
    base=V((2.59,2.035,0));a=Part('Hotel_Bed',base)
    def p(x,y,z):return base+V((x,y,z))
    a.box(p(0,-.015,.204),(2.422,1.461,.256),'HotelWood',.092,5)
    for s in (-1,1):
        for y in (-.612,.532):
            a.cyl(p(s*1.072,y,.070),.074,.136,'HotelWood',n=22,b=.012,rt=.092)
            a.cyl(p(s*1.072,y,.026),.077,.050,'HotelGold',n=22,b=.009,rt=.083)
    a.box(p(0,-.023,.375),(2.465,1.490,.194),'HotelGarnet',.084,5)
    a.box(p(0,-.027,.548),(2.447,1.488,.266),'HotelLinen',.117,6)
    a.box(p(0,-.036,.646),(2.412,1.483,.117),'HotelBedWhite',.054,5)
    # Upholstered scalloped headboard. Changes the silhouette rather than just colour.
    a.box(p(0,.657,1.112),(2.715,.247,1.854),'HotelWood',.096,5)
    a.box(p(0,.498,1.154),(2.558,.223,1.649),'HotelRust',.103,5)
    for j in range(11):
        x=(j-5)*.216
        h=1.478-.04*abs(j-5)+.063*math.cos(j*.485)
        a.box(p(x,.358,.365+h*.5),(.194,.134,h),
              'HotelRose' if j in (0,10) else 'HotelRust',.061,5)
        a.rod(p(x+.099,.303,.552),p(x+.099,.303,.368+h-.12),.009,'HotelGarnet',8)
    a.box(p(0,.639,2.014),(2.612,.211,.101),'HotelGold',.047,4)
    # Sheet folds and soft overhang sit above the physical floor plane.
    a.box(p(0,-.282,.715),(2.411,1.041,.123),'HotelBedWhite',.058,5)
    a.box(p(0,-.754,.574),(2.41,.138,.255),'HotelBedWhite',.056,5)
    a.box(p(0,-.359,.772),(2.371,.783,.088),'HotelCream',.035,4)
    a.box(p(0,-.504,.821),(2.343,.388,.058),'HotelRust',.024,4)
    a.box(p(0,-.742,.688),(2.343,.138,.147),'HotelRust',.027,4)
    for j in range(5):
        y=-.670+.079*j
        a.box(p(0,y,.846),(2.276,.021,.012),'HotelRose' if j%2==0 else 'HotelGarnet',.005,2)
    for s in (-1,1):
        R=rot('Z',-s*5)@rot('X',19)
        a.box(p(s*.606,.297,.858),(1.118,.529,.233),'HotelBedWhite',.111,6,R)
        a.box(p(s*.609,.164,.895),(1.061,.132,.093),'HotelCream',.039,4,R)
        a.box(p(s*.685,.078,.953),(.486,.383,.172),'HotelRose',.079,6,rot('Z',s*12)@rot('X',18))
    a.box(p(.121,.101,.757),(.567,.395,.039),'HotelSand',.015,3,rot('Z',-11))
    return a.final()

def hotel_tv():
    base=V((-3.72,2.08,0));a=Part('Hotel_Console',base)
    def p(x,y,z):return base+V((x,y,z))
    a.box(p(0,-.009,.122),(1.499,.555,.244),'HotelWood',.052,5)
    a.box(p(0,-.012,.573),(1.648,.699,.787),'HotelWood',.061,5)
    a.box(p(0,-.035,1.007),(1.743,.768,.134),'HotelCream',.057,5)
    a.box(p(0,-.419,1.023),(1.641,.038,.046),'HotelGold',.018,3)
    for s in (-1,1):
        a.box(p(s*.388,-.374,.565),(.720,.091,.627),'HotelGarnet',.040,4)
        a.box(p(s*.377,-.436,.716),(.330,.073,.075),'HotelGold',.027,4)
        a.box(p(s*.752,.183,.095),(.13,.134,.18),'HotelGold',.024,4)
    # Recognisable small hotel television, power lamp and a little kettle.
    tv=len(a.v)
    a.box(p(-.238,.145,1.108),(.638,.248,.096),'HotelDark',.04,4)
    for s in (-1,1):
        a.rod(p(-.248+s*.270,.154,1.120),p(-.248+s*.211,.173,1.304),.030,'HotelDark',12,rb=.029)
    a.box(p(-.246,.155,1.588),(1.125,.126,.661),'HotelDark',.045,5,rot('X',-4))
    a.box(p(-.246,.082,1.606),(1.02,.024,.548),'HotelCarry',.024,4,rot('X',-4))
    a.box(p(-.24,.073,1.320),(.976,.020,.030),'HotelDark',.010,3)
    a.cyl(p(.207,.069,1.321),.014,.018,'HotelGlint',(0,-1,0),n=18,b=.004)
    # The TV sits in front of the projecting sill in both room placements.
    a.v[tv:]=[v+V((0,-.243,0)) for v in a.v[tv:]]
    a.box(p(-.268,-.261,1.089),(.260,.114,.032),'HotelDark',.015,3,rot('Z',11))
    a.cyl(p(.573,-.125,1.111),.159,.088,'HotelWood',n=32,b=.015)
    a.revolve(p(.573,-.125,1.157),[(.099,0),(.127,.030),(.134,.138),(.110,.215),(.062,.252),(.051,.269)],
              'HotelCream',n=38)
    a.tube([p(.660,-.13,1.371),p(.727,-.129,1.372),p(.782,-.129,1.322),p(.760,-.129,1.244),p(.688,-.129,1.218)],
           .018,'HotelGold',10)
    return a.final()

def luggage():
    base=V((-2.03,1.78,0));a=Part('Hotel_Luggage',base)
    R=rot('Z',11)
    def p(x,y,z):return base+R@V((x,y,z))
    # Ribbed luggage with visible wheels and a brass-edged raised handle.
    a.box(p(0,0,.506),(.746,.439,.844),'HotelDark',.087,6,R)
    a.box(p(0,-.065,.51),(.707,.38,.792),'HotelCarry',.079,5,R)
    for x in (-.22,-.11,0,.11,.22):
        a.rod(p(x,-.258,.196),p(x,-.258,.791),.022,'HotelHills',10,edge=.008)
    for s in (-1,1):
        for y in (-.127,.138):
            a.cyl(p(s*.252,y,.067),.066,.062,'HotelDark',R@V((1,0,0)),n=22,b=.012)
            a.cyl(p(s*.275,y,.067),.028,.018,'HotelGold',R@V((1,0,0)),n=16,b=.004)
        a.rod(p(s*.133,.124,.896),p(s*.133,.122,1.302),.018,'HotelGold',12,edge=.006)
    a.box(p(0,.125,1.307),(.307,.084,.057),'HotelWood',.026,4,R)
    a.tube([p(.21,-.254,.684),p(.268,-.265,.781),p(.281,-.264,.809)],.011,'HotelGold',10)
    a.box(p(.209,-.287,.678),(.120,.041,.201),'HotelRust',.022,3,R@rot('Y',17))
    a.box(p(.206,-.310,.682),(.061,.012,.098),'HotelCream',.009,2,R@rot('Y',17))
    return a.final()

def hotel_lamp():
    base=V((4.38,2.17,0));a=Part('Hotel_Lamp',base)
    def p(x,y,z):return base+V((x,y,z))
    a.revolve(base,[(.265,0),(.307,.018),(.316,.046),(.297,.079),(.208,.083)],
              ['HotelWood','HotelGold','HotelGold','HotelWood'],40)
    a.cyl(p(0,0,.944),.029,1.702,'HotelGold',n=22,b=.016)
    a.revolve(p(0,0,1.825),[(.161,.316),(.177,.306),(.310,-.047),(.312,-.076),(.297,-.091),
                            (.282,-.083),(.297,-.051),(.164,.300)],
              ['HotelGold','HotelCream','HotelCream','HotelGold','HotelGold','HotelBedWhite','HotelBedWhite','HotelGold'],
              n=52,ring=True)
    for j in range(28):
        t=j*2*pi/28
        a.rod(p(.306*cos(t),.306*sin(t),1.766),p(.183*cos(t),.183*sin(t),2.125),
              .007,'HotelLinen',8)
    a.ball(p(0,0,1.797),(.097,.097,.119),'HotelBedWhite',n=26,k=12)
    a.tube([p(.021,.017,1.817),p(.096,.028,1.701),p(.094,.028,1.573)],.010,'HotelGold',10)
    a.ball(p(.094,.028,1.574),(.022,.022,.037),'HotelCream',n=14,k=7)
    return a.final()

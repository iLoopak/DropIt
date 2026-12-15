"""Executive writing desk, made to replace the first room's Wave0 desk without retuning."""
def executive_desk():
    objs=[]
    def lathe_leaf(o,s):
        # Four softened outer corners on the leading edge. Inner x=0 cut replicates for both halves.
        edge=[(0,-.644),(.83,-.644),(1.059,-.633),(1.163,-.603),(1.221,-.543),(1.25,-.45),
              (1.25,.454),(1.228,.521),(1.176,.582),(1.095,.622),(.933,.635),(0,.635)]
        levels=[(.998,.967,.965), (1.013,.998,.993),(1.057,1.,1.),(1.121,1.,1.),
                (1.14,.992,.992),(1.15,.975,.967)]
        v=[];f=[];cols=[]
        n=len(edge)
        for k,(z,sx,sy) in enumerate(levels):
            v.extend((s*x*sx,y*sy,z) for x,y in edge)
            if k>0:
                for i in range(n):
                    t=(i+1)%n;f.append(((k-1)*n+i,(k-1)*n+t,k*n+t,k*n+i))
                    cols.append(['ExecWalnut','ExecOakDark','ExecOak','ExecOakLight','ExecOak'][k-1])
        f.extend([tuple(reversed(range(n))),tuple(range((len(levels)-1)*n,len(levels)*n))])
        cols.extend(['ExecWalnut','ExecOakDark'])
        o.add((0,0,0),v,f,cols)
    for s,side in [(-1,'Left'),(1,'Right')]:
        hinge=(s*1.022,0,1.005)
        a=Part('Desk_'+side,hinge)
        lathe_leaf(a,s)
        # Warm oak inlay follows the bevel rather than cutting across the rounded desk.
        a.tube([(s*.085,-.623,1.123),(s*.738,-.623,1.123),(s*.981,-.614,1.123),
                (s*1.099,-.591,1.123),(s*1.192,-.52,1.123),(s*1.228,-.409,1.123)],
               .010,'ExecGlint',8)
        a.box((s*.578,.453,.947),(1.04,.119,.167),'ExecWalnut',.033,4)
        a.box((s*.54,-.368,.969),(1.028,.138,.101),'ExecWalnut',.025,4)
        # Quiet contrasting writing blotter, split at the desk's real fracture line.
        a.box((s*.304,-.271,1.148),(.607,.546,.004),'ExecLeather',.004,2)
        a.box((s*.317,-.267,1.15),(.565,.506,.002),'ExecForest',.0009,2)
        if s>0:
            a.box((.622,-.142,.872),(.836,.843,.226),'ExecWalnut',.031,4)
            a.box((.622,-.564,.884),(.834,.115,.208),'ExecOakDark',.04,4)
            a.box((.622,-.601,.887),(.264,.037,.074),'ExecBlack',.019,3)
            a.box((.622,-.631,.915),(.258,.059,.044),'ExecBrass',.020,4)
            for x in [-.29,.29]:
                a.cyl((.622+x,-.620,.885),.017,.017,'ExecGlint',(0,-1,0),n=18,b=.004)
        objs.append(a.final())
        a=Part('Desk_Leg'+side,hinge)
        # Uncluttered bronze trestles, visible easel angles, dark padded shoes.
        q=[(s*1.022,-.411,.987),(s*1.097,-.482,.132),(s*1.099,-.409,.069),
           (s*1.10,.408,.069),(s*1.099,.482,.132),(s*1.022,.411,.987)]
        a.tube(q,[(.083,.062),(.058,.046),(.048,.044),(.048,.044),(.058,.046),(.083,.062)],
               ['ExecBrass','ExecGlint','ExecBrass','ExecGlint','ExecBrass'],16)
        a.rod((s*1.022,-.410,.982),(s*1.022,.410,.982),.061,'ExecWalnut',18,edge=.016)
        for y in (-.406,.406):
            a.box((s*1.10,y,.025),(.156,.203,.050),'ExecBlack',.022,4)
            a.cyl((s*1.023,y,.984),.08,.184,'ExecBrass',(0,1,0),n=26,b=.024)
            a.cyl((s*1.023,y+math.copysign(.099,y),.984),.042,.022,
                  'ExecBlack',(0,1,0),n=20,b=.007)
        a.box((s*1.022,0,.330),(.084,.882,.071),'ExecWalnut',.019,3)
        objs.append(a.final())
    # Boardroom banker lamp. Shade and porcelain reflector are fully modelled.
    base=V((-.923,.088,1.15));a=Part('Desk_Lamp',base)
    def p(x,y,z):return base+V((x,y,z))
    a.revolve(base,[(.206,0),(.233,.025),(.237,.053),(.225,.075),(.19,.084),(.118,.09)],
              ['ExecBlack','ExecBrass','ExecGlint','ExecBrass','ExecBlack'],44)
    a.cyl(p(0,0,.135),.078,.109,'ExecBrass',n=32,b=.012,rt=.054)
    a.tube([p(0,0,.166),p(0,.01,.244),p(.042,.039,.607),p(.032,-.005,.741),p(.007,-.084,.769)],
           [.034,.031,.029,.029,.034],'ExecBrass',18)
    C=p(.034,-.087,.777)
    # Extruded rounded shade cross-section with embedded white reflector under the lip.
    cross=[(-.236,-.03),(.182,-.03),(.221,.015),(.185,.085),(.122,.158),
           (.022,.179),(-.066,.165),(-.163,.111),(-.214,.050)]
    for x in (-.305,.31):
        a.cyl(C+V((x,0,0)),.068,.060,'ExecBrass',(1,0,0),n=28,b=.015)
        a.cyl(C+V((x+math.copysign(.035,x),0,0)),.031,.020,'ExecSlate',(1,0,0),n=20,b=.008)
    a.poly(cross,-.305,.305,'ExecForest',p=C,R=rot('Z',-4)@rot('X',90)@rot('Y',90),
           side='ExecLeather')
    # A shallow mint-and-cream opening is geometrically inset into the green shade.
    a.box(C+V((0,-.105,-.051)),(.581,.253,.050),'ExecBrass',.023,4,rot('X',-13))
    a.box(C+V((0,-.108,-.075)),(.530,.201,.031),'ExecPorcelain',.015,3,rot('X',-13))
    a.rod(p(.208,-.139,.334),p(.209,-.137,.698),.010,'ExecBrass',9)
    a.ball(p(.208,-.139,.32),(.022,.022,.035),'ExecBrass',n=14,k=7)
    objs.append(a.final())
    # Tiny espresso in an ivory cup, handle and all. Saucer rides with this prop.
    base=V((.854,-.308,1.15));a=Part('Desk_Mug',base)
    a.revolve(base,[(.152,0),(.192,.014),(.205,.024),(.20,.04),(.159,.038),(.108,.025)],
              ['ExecPorcelain','ExecBrass','ExecBrass','ExecCrema','ExecPorcelain'],44)
    z=base+V((0,0,.033))
    a.revolve(z,[(.092,0),(.099,.011),(.112,.034),(.139,.21),(.136,.225),
                 (.123,.225),(.114,.210),(.091,.062)],'ExecPorcelain',44)
    a.revolve(z,[(.123,.105),(.128,.118),(.131,.147),(.126,.145),(.121,.122)],
              'ExecForest',44,ring=True)
    a.cyl(z+V((0,0,.197)),.113,.016,'ExecEspresso',n=36,b=.004)
    a.tube([z+V((.095+.122*sin(j*pi/10),0,.122+.064*cos(j*pi/10))) for j in range(11)],
           .022,'ExecPorcelain',12)
    objs.append(a.final())
    # Three meeting papers and a small recessed bookplate; no text or bought materials.
    a=Part('Desk_Papers',(.088,-.142,1.15))
    for j,(x,y,z,w,h,ang,col) in enumerate([
        (.098,-.050,1.169,.629,.83,-9,'ExecWalnut'),(.100,-.057,1.200,.592,.798,-9,'ExecPaper'),
        (.110,-.047,1.232,.627,.82,-9,'ExecForest'),(.018,-.133,1.248,.433,.53,8,'ExecPaper')
    ]):
        a.box((x,y,z),(w,h,.035 if j==0 else .021),col,.009,3,rot('Z',ang))
    for j,w in enumerate((.276,.311,.212)):
        a.box((.009,-.092-.079*j,1.261),(w,.015,.006),'ExecCrema',.003,2,rot('Z',8))
    o=V((.234,-.254,1.277))
    a.tube([o+V((cos(t),sin(t),0))*.052 for t in (0,.25,.5,.75,1,1.25,1.5,1.75,2,2.25,2.5)],
           .009,'ExecBrass',7)
    objs.append(a.final())
    return group_export('ExecutiveDesk',objs)

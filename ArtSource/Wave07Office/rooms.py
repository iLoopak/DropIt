"""Four cutaway modules with different focal masses around the clear drop corridor."""
from geometry import V, rot, front, Part, Frame
from kit import room, window, chair, seat, plant, binders, filing, clock

def terminal(a,x,yaw,blue=False):
    # A beige CRT, curved brow, power button, segmented keyboard, scale thick enough to read in play.
    f=Frame(a,(x,1.975,1.093),yaw)
    f.box((0,0,.097),(1.316,.69,.194),'Oat',.035)
    f.box((.28,-.352,.126),(.521,.045,.045),'Ink',.012)
    f.box((-.458,-.354,.105),(.109,.041,.092),'Teal')
    f.cyl((0,0,.239),.302,.112,'Ash',n=20,b=.019)
    f.box((0,.086,.719),(1.026,.556,.79),'Ash',.106,3)
    f.box((0,-.139,.711),(1.156,.335,.909),'Milk',.102,4)
    f.box((0,-.281,.73),(.98,.145,.756),'Ink',.065,4)
    f.box((0,-.340,.73),(.876,.071,.65),'Ocean' if blue else 'Pine',.032,3)
    f.box((-.24,-.379,.931),(.229,.017,.024),'Mint',.006,1)
    f.cyl((.427,-.307,.319),.032,.053,'Teal',front,12)
    f.box((-.069,-.537,.043),(1.18,.297,.086),'Milk',.026)
    for i in range(3):
        f.box((-.16,-.452-i*.077,.09),(.812,.057,.032),'Ash',.008,1)
    f.box((.385,-.522,.091),(.181,.209,.029),'Ash',.009,1)

def workbench():
    a=room('Mint','Teal','Pine')
    # Three upper clerestories, blind heights stepped to break the repetition.
    for j in (-1,0,1):
        window(a,3.54*j,3.21,3.77,1.96,'Wash','Milk',2 if j==0 else 4-j)
    for x in (-2.902,2.902):
        # Felt cubicle dividers and half-round counter edge; no furniture in front of the washer.
        a.box((x,2.399,1.29),(2.817,.183,2.58),'Ocean',.059)
        a.box((x,2.302,1.735),(2.71,.077,1.506),'Blue',.033)
        a.box((x,2.301,2.532),(2.815,.171,.098),'Steel')
        for s in (-1,1):
            a.box((x+s*1.372,1.802,1.18),(.099,1.185,2.36),'Ocean',.039,3)
            a.box((x+s*1.372,1.798,2.36),(.114,1.184,.079),'Steel')
        a.box((x,1.739,1.014),(2.737,1.076,.158),'Ash',.041,3)
        a.box((x,1.227,1.019),(2.682,.047,.079),'Oat')
        a.box((x,2.256,.737),(2.57,.097,.526),'Teal')
        terminal(a,x+.067,-6 if x>0 else 4,x>0)
        binders(a,x-.993,1.908,1.093,['Pine','Clay'] if x>0 else ['Honey','Teal'])
        for j in range(2 if x>0 else 1):
            a.box((x+.827+.22*j,2.242,2.094-.093*j),(.189,.037,.239),'Honey' if not j else 'Wash',.009,1,rot(7-13*j,'Y'))
    # Desk chair rolls in the gap between benches. Side trolley lives beyond the booth.
    cabinet,h=filing(4.889,.282,1.221,3)
    binders(cabinet,4.493,.253,h,['Pine','Blue','Clay','Ocean'])
    return a,chair(-.303,1.878,-23),plant(-4.979,.442,.845,35),cabinet

def parcel(a,x,d,z,w=.887,depth=.601,h=.50,yaw=0,c='Kraft'):
    f=Frame(a,(x,d,z),yaw)
    f.box((0,0,h*.5),(w,depth,h),c,.021)
    f.box((0,0,h*.5),(.143,depth+.019,h+.003),'Oat',.009,1)
    f.box((w*.254,-depth*.5,h*.514),(w*.264,.029,h*.337),'Milk',.008,1,rot(-4,'Y'))
    f.box((w*.247,-depth*.5-.018,h*.52),(w*.155,.012,.038),'Ink',0,1)

def dispatch():
    # Parcel counter: grid on one side, frosted pass-through and yellow wall light on the other.
    a=room('Oat','Blue','Ocean')
    for s in (-1,1):
        a.box((s*5.48,2.411,2.624),(.112,.215,4.89),'Ocean')
    a.box((-3.174,2.48,3.051),(4.14,.278,3.321),'Ocean',.072,3)
    a.box((-3.174,2.329,3.051),(3.862,.093,3.019),'Ink')
    for i in range(5):
        a.box((-5.061+i*.9435,2.104,3.042),(.083,.454,3.023),'Ash',.012)
    for i in range(6):
        a.box((-3.174,2.073,1.551+i*.595),(3.873,.527,.064),'Oat',.014)
    for row,pattern in enumerate(('A--B','-M--','ML-M','-AMB','M-M-')):
        for col,kind in enumerate(pattern):
            if kind=='-': continue
            x=-4.583+col*.9435
            z=1.583+row*.595
            if kind=='M':
                # Envelopes with an embossed diagonal flap, no text.
                a.box((x,2.016,z+.184),(.721,.189,.368),'Milk',.014)
                for side in (-1,1):
                    a.rod((x,1.916,z+.16),(x+side*.326,1.916,z+.338),.012,'Ash',8)
            else:
                parcel(a,x,2.044,z,.733,.391,.397,0,'Kraft' if kind=='A' else 'Ash')
    a.box((-3.133,1.875,.648),(4.219,.959,1.296),'Ocean',.047)
    a.box((-3.133,1.841,1.331),(4.317,1.164,.13),'Ash',.039,3)
    for i in range(4):
        x=-4.674+i*1.027
        a.box((x,1.388,.696),(.96,.074,1.069),'Blue')
        a.box((x,1.344,.991),(.31,.114,.066),'Steel')
    parcel(a,-4.511,1.635,1.396,.96,.584,.534,-7)
    parcel(a,-4.374,1.624,1.933,.711,.509,.414,5,'Ash')
    parcel(a,-1.784,1.635,1.396,.754,.48,.425,5,'Ash')
    window(a,3.414,3.382,3.382,2.63,'Wash','Ocean',3)
    clock(a,.295,3.894,.603)
    a.box((3.381,1.906,.723),(3.77,.929,1.446),'Teal',.036)
    for i in range(12):
        a.box((1.688+i*.307,1.422,.712),(.058,.093,1.314),'Pine',.009,1)
    a.box((3.354,1.833,1.477),(3.878,1.247,.157),'Ash',.046,3)
    # Bell and receipt tray on the counter; merchandise, not a clickable object.
    a.cylinder((2.178,1.681,1.601),.226,.095,'Ink',b=.017)
    a.cylinder((2.178,1.681,1.729),.192,.166,'Honey',n=24,r2=.098,b=.041)
    a.cylinder((2.178,1.681,1.847),.059,.097,'Ink',b=.016)
    a.box((3.28,1.74,1.628),(.809,.601,.142),'Ocean')
    a.box((3.28,1.74,1.70),(.767,.572,.087),'Milk',.012,1,rot(-4))
    # A roll cart has its own floor pivot; stack with asymmetric packing tape.
    cart=Part('Office_Cabinet',(-4.89,.145,0))
    f=Frame(cart,cart.p,6)
    for s in (-1,1):
        for t in (-1,1):
            f.cyl((s*.44,t*.296,.12),.12,.112,'Ink',(0,1,0),n=16,b=.017)
            f.cyl((s*.44,t*.296,.12),.06,.124,'Steel',(0,1,0),n=16)
        f.rod((-.509,.321*s,.26),(-.535,.321*s,1.44),.045,'Steel')
    f.rod((-.535,-.321,1.44),(-.535,.321,1.44),.062,'Ocean')
    f.box((0,0,.273),(1.192,.852,.132),'Ocean',.039)
    parcel(cart,-4.797,.133,.339,.931,.652,.681,-7)
    parcel(cart,-4.922,.097,1.021,.703,.592,.51,5,'Ash')
    return a,chair(.413,1.863,21,'Pine','Teal'),plant(4.959,.18,.873,23,'Pine',True),cart

def meeting():
    # Presentation room: glazed acoustic panels, rolled projection screen, stepped pie slices.
    from math import cos,sin,pi
    a=room('Blue','Ocean','Ink')
    for s in (-1,1):
        x=s*4.381
        for i in range(9):
            c=x+(i-4)*.243
            a.box((c,2.45,3.063),(.189,.211,3.662),'Ocean' if i%3 else 'Ink',.031)
        a.box((x,2.309,4.326),(1.589,.332,.157),'Ink',.041)
        a.box((x,2.287,4.216),(1.491,.222,.101),'Wash',.037)
    a.box((-.724,2.331,3.401),(4.902,.156,2.60),'Wash',.062,3)
    a.box((-.724,2.379,4.756),(5.192,.371,.211),'Ocean',.066,3)
    a.cylinder((-.724,2.222,2.092),.073,5.04,'Ink',(1,0,0),16)
    a.rod((1.661,2.158,4.659),(1.661,2.158,2.008),.013,'Steel',8)
    a.cylinder((1.661,2.158,1.964),.042,.149,'Ink',n=12)
    # Projection at screen-left keeps the drop lane low contrast.
    x,z=-2.055,3.417
    for start,length,rad,col in ((.05,1.36,.887,'Ocean'),(1.47,2.78,.877,'Teal'),(4.31,1.94,.736,'Honey')):
        middle=start+length*.5
        dx=.121*cos(middle) if col=='Honey' else 0
        dz=.121*sin(middle) if col=='Honey' else 0
        outline=[(x+dx,z+dz)]+[(x+dx+rad*cos(start+i*length/18),z+dz+rad*sin(start+i*length/18)) for i in range(19)]
        n=len(outline)
        points=[(px,y,pz) for y in (2.219,2.267) for px,pz in outline]
        faces=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
        faces+=[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]
        a.shape((0,0,0),points,faces,col)
    for j in range(3):
        a.box((-.788,2.242,3.746-.299*j),(.169,.071,.168),('Ocean','Teal','Honey')[j])
    # Three audience chairs, one of them reactive. Shift bodies inward for clearance.
    for x in (-3.421,-2.16):
        seat(a,x,1.845,-7,'Ocean','Blue',False)
    # Side-mounted motorised whiteboard on a double-foot A frame.
    f=Frame(a,(3.59,1.866,0),-8)
    for s in (-1,1):
        f.box((.877*s,0,.059),(.124,.912,.118),'Ink',.033)
        f.rod((s*.877,0,.114),(s*.877,0,3.755),.036,'Steel')
    f.box((0,0,2.805),(2.09,.162,2.231),'Steel',.071,3)
    f.box((0,-.076,2.805),(1.945,.109,2.078),'Milk',.04)
    f.box((0,-.11,1.748),(1.932,.332,.076),'Ink')
    for j,h in enumerate((.438,.863,.696,1.127)):
        f.box((-.609+.366*j,-.141,2.234+h*.5),(.226,.038,h),('Blue','Teal','Blue','Teal')[j],.014)
    f.box((0,-.156,2.196),(1.642,.028,.05),'Ocean')
    f.rod((.174,-.213,1.83),(.628,-.213,1.83),.038,'Clay')
    cabinet,h=filing(-4.864,1.826,1.291,2)
    # A slide projector with concentric lens, projecting only illustratively.
    c=Frame(cabinet,(-4.864,1.826,h))
    c.box((0,0,.202),(1.104,.783,.404),'Milk',.064,3)
    c.box((0,-.375,.211),(.993,.090,.277),'Ink')
    c.cyl((.238,-.442,.225),.183,.147,'Ocean',front,24,b=.021)
    c.cyl((.238,-.505,.225),.139,.058,'Mist',front,24,b=.021)
    for j in range(5):
        c.box((-.392+j*.067,-.425,.212),(.026,.017,.155),'Blue',0)
    return a,chair(-.896,1.804,9,'Ocean','Blue',False),plant(4.884,.23,.927,4,'Clay',True),cabinet

def copyroom():
    a=room('Mist','Teal','Pine')
    # Cabinet of paper stock with translucent wall above. Broad format contrasts Dispatch drawers.
    for x in (-3.977,-1.33,1.33,3.977):
        window(a,x,2.331,4.283,1.21,'Mint','Teal')
    a.box((3.218,2.302,1.697),(4.20,.406,3.248),'Pine',.046,3)
    for j,x in enumerate((1.864,3.221,4.582)):
        a.box((x,2.086,1.718),(1.284,.111,3.029),'Teal',.029)
        for z in (.663,2.906):
            for i in range(3):
                a.box((x,2.017,z+.105*i),(.721,.045,.045),'Pine',.012,1)
        a.box((x-.453,1.993,1.649),(.107,.114,.452),'Steel')
        a.box((x,2.004,2.618),(.445,.062,.197),'Pine')
        a.box((x,1.968,2.618),(.345,.023,.121),'Oat')
    # Copier, ADF housing lifted on one end, paper feed wing and four drawers.
    a.box((-3.122,1.876,.109),(2.078,.992,.218),'Ink')
    a.box((-3.122,1.868,1.076),(2.252,1.114,1.925),'Wash',.074,3)
    for j in range(3):
        z=.431+j*.451
        a.box((-3.122,1.324,z),(2.077,.133,.409),'Milk',.043)
        a.box((-3.122,1.247,z+.059),(.727,.043,.125),'Ink',.014)
        a.box((-3.122,1.219,z+.095),(.662,.056,.063),'Steel',.018)
    a.box((-3.128,1.319,1.821),(1.996,.128,.449),'Ocean',.036)
    a.box((-3.429,1.255,1.824),(1.212,.061,.291),'Ink')
    a.box((-3.533,1.218,1.751),(.917,.073,.059),'Milk',.014)
    a.box((-3.122,1.828,2.193),(2.372,1.165,.304),'Milk',.064,3)
    a.box((-3.112,1.856,2.364),(2.267,1.104,.076),'Ink',.025)
    a.box((-3.112,1.876,2.458),(2.292,1.082,.14),'Steel',.033,3)
    a.box((-3.578,1.904,2.671),(1.297,.881,.338),'Wash',.092,4)
    a.box((-3.10,1.873,2.841),(2.043,.827,.14),'Milk',.043,3,rot(-10,'Y'))
    a.box((-2.483,1.879,3.006),(.844,.644,.081),'Wash',.019,2,rot(-10,'Y'))
    a.box((-2.361,1.3,1.824),(.391,.123,.259),'Ink')
    a.cylinder((-2.416,1.225,1.814),.065,.044,'Mint',front,16)
    a.cylinder((-2.251,1.225,1.814),.039,.044,'Honey',front,12)
    a.box((-1.624,1.76,1.856),(.953,.696,.114),'Ocean',.033,2,rot(-16,'Y'))
    a.box((-1.649,1.76,1.934),(.713,.61,.077),'Milk',.024,2,rot(-16,'Y'))
    # Paper cart: three batches of bright wrapper bands over a drawer unit.
    cabinet,h=filing(4.886,.449,1.221,2,'Pine')
    for j,c in enumerate(('Ocean','Honey','Teal','Ocean')):
        f=Frame(cabinet,(4.912-.014*j,.457,h+.19*j),(-2,5,-4,4)[j])
        f.box((0,0,.095),(.959,.632,.19),'Milk')
        f.box((.151,0,.095),(.234,.667,.192),c,.01,1)
    # Out-of-order pinned notes above the machine, grouped in a quiet corner.
    for j in range(3):
        x=-5.112+j*.651
        a.box((x,2.404,3.163-j*.051),(.433,.053,.541),'Oat' if j==1 else 'Wash',.012,2,rot(9*j-6,'Y'))
        a.cylinder((x,2.355,3.348-j*.051),.043,.061,'Clay',front,12)
    return a,chair(.338,1.897,-28,'Pine','Teal'),plant(-4.966,.288,.874,-5,'Ocean'),cabinet

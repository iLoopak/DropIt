"""Soft-cut domestic modules. Geometry coordinates are metres; up = +Z, front = -Y."""
from math import cos, sin, pi
from meshkit import Part, rot, V

# Colour names remain stable even if the player-facing palette changes.
cream='HomeCream'; oak='HomeOak'; nut='HomeWalnut'; wood='HomeBirch'
slate='HomeInk'; mist='HomeMint'; teal='HomeLake'; dark='HomeSpruce'
sun='HomeHoney'; peach='HomePeach'; berry='HomeBerry'; rose='HomeClay'
sky='HomeSky'; hill='HomeHill'; sage='HomeSage'
pal={
    cream:'#F2DEB9',oak:'#B87548',nut:'#634039',wood:'#DEAE72',
    slate:'#343143',mist:'#B0CEC0',teal:'#488D8D',dark:'#215B62',
    sun:'#EAB546',peach:'#E8BA9E',berry:'#9C4451',rose:'#C76A56',
    sky:'#A1C1D5',hill:'#668CA0',sage:'#689578'
}
palette=[dict(name=k,hex=h,smoothness=.3 if k in (nut,oak,wood) else .19,metallic=0)
         for k,h in pal.items()]

# X, Y, Z in the Unity room. Both recipes use exactly the same geometry.
layouts={
    'reader':{
        'Back':(0,0,0), 'Settee':(-1.40,0,1.90), 'Bookcase':(-4.59,0,1.98),
        'Tea':(1.82,0,1.83), 'Lamp':(4.09,0,1.79),
        'Window':(2.83,1.76,2.7), 'Gallery':(-1.91,2.37,2.70)
    },
    'lookout':{
        'Back':(0,0,0), 'Settee':(-3.16,0,1.90), 'Bookcase':(4.12,0,1.98),
        'Tea':(.72,0,1.83), 'Lamp':(2.66,0,1.79),
        'Window':(-3.12,1.76,2.7), 'Gallery':(.64,2.7,2.70)
    },
    'quiet':{
        'Back':(0,0,0), 'Settee':(2.65,0,1.90), 'Bookcase':(-4.61,0,1.98),
        'Tea':(-1.08,0,1.83), 'Lamp':(-2.87,0,1.79),
        'Window':(-1.46,1.76,2.7), 'Gallery':(2.55,2.37,2.70)
    }
}

def envelope():
    a=Part('Apartment_Back')
    # Wainscot and high-contrast cut posts, but no floor or ceiling: supplied by the slab.
    a.box((0,2.79,2.675),(11.95,.12,5.35),peach,.016,2)
    a.box((0,2.665,.66),(11.63,.18,1.29),mist,.01,2)
    for i in range(-10,11):
        a.box((i*.55,2.551,.64),(.056,.067,1.18),mist,.013,1)
    for z,b,t,c in ((.09,.18,.24,dark),(1.32,.109,.27,cream),(1.396,.061,.32,wood),
                    (5.16,.19,.26,cream),(5.295,.11,.41,wood)):
        a.box((0,2.64,z),(11.78,t,b),c,.021,2)
    for s in (-1,1):
        a.box((s*5.86,.75,2.675),(.28,4.2,5.35),peach,.036,3)
        a.box((s*5.72,.8,.708),(.061,3.98,1.4),mist,.02,2)
        for z,col in ((.09,dark),(1.351,cream),(5.238,cream)):
            a.box((s*5.698,.76,z),(.132,3.95,.12),col,.018,2)
        a.box((s*5.81,-1.19,2.675),(.36,.312,5.35),cream,.032,2)
        a.box((s*5.801,-1.34,2.67),(.069,.019,5.19),wood,.008,2)
        for z in (.094,5.256):
            a.box((s*5.808,-1.18,z),(.371,.316,.187),oak,.023,2)
    return a

def textile(a):
    # A swept woven strip rather than a painted stripe on the sofa. Width varies
    # as it spills over the front of the seat; the last few knots hang freely.
    rows=[(.227,.98),(.158,.926),(.021,.906),(-.21,.903),(-.405,.897),
          (-.498,.873),(-.548,.818),(-.569,.746),(-.578,.634),(-.583,.556),
          (-.584,.491),(-.593,.461),(-.594,.404),(-.599,.337),(-.605,.288)]
    colors=[sun,sun,sun,sun,sun,sun,sun,sun,sun,cream,berry,cream,sun,sun]
    width=18; verts=[]; faces=[]; cols=[]
    def add(f,c):faces.append(f);cols.append(c)
    for n,(y,z) in enumerate(rows):
        t=n/(len(rows)-1);ang=min(1,max(0,(n-4)*.25))*pi/2
        for sign in (-1,1):
            for j in range(width):
                u=j/(width-1)
                wave=.022*sin(7*pi*u+t)+.008*cos(13*pi*u-t)+.014*sign
                x=.67+(u-.5)*(.91+.034*sin(1.5*t*pi))+.082*t
                verts.append((x,y-wave*sin(ang),z+wave*cos(ang)+t*.017*sin(pi*(2*u+.4))))
        if n==0: continue
        b=n*width*2;r=b-width*2
        for j in range(width-1):
            for d in (0,width):
                u=r+d+j;v=b+d+j
                add((u,u+1,v+1,v),colors[n-1])
        for j in (0,width-1):
            u=r+j;v=b+j; add((u,v,v+width,u+width),colors[n-1])
    for n in (0,len(rows)-1):
        for j in range(width-1):
            u=n*width*2+j;add((u,u+width,u+width+1,u+1),sun)
    a.add((0,0,0),verts,faces,cols)
    for j in range(10):
        x=.348+j*.089
        a.rod((x,-.605,.317),(x+.013*sin(j),-.613,.196+.009*cos(j)),.016,cream,7,rb=.021)

def nap(a,x,y,z):
    # Cat as a silhouette at game scale: one pale muzzle, ears, wrapped tail and closed eyes.
    def p(i,j,k):return (x+i,y+j,z+k)
    a.ball(p(.12,.03,.175),(.43,.29,.206),slate,21,10)
    a.ball(p(-.185,-.053,.212),(.225,.205,.211),slate,20,10)
    for s in (-1,1):
        a.cyl(p(-.185+s*.133,-.061,.402),.104,.198,slate,(s*.21,.02,1),n=5,rt=.019)
        a.cyl(p(-.185+s*.133,-.127,.41),.047,.113,rose,(s*.21,.02,1),n=5,rt=.009)
        a.ball(p(-.179+s*.039,-.244,.153),(.068,.033,.055),cream,12,6)
        a.tube([p(-.18+s*.083+i*.017,-.236,.228+.002*i*i) for i in (-2,-1,0,1,2)],
               .009,cream,6)
    a.ball(p(-.182,-.283,.174),(.026,.015,.017),rose,8,4)
    a.ball(p(-.243,-.225,.06),(.123,.078,.052),cream,14,7)
    a.tube([p(.426,.148,.179),p(.502,.088,.183),p(.538,-.051,.15),p(.511,-.20,.12),
            p(.44,-.266,.091),p(.324,-.297,.071),p(.138,-.31,.064),p(.015,-.297,.067)],
           [.082,.086,.084,.085,.081,.076,.06,.045],[slate]*6+[cream],10)
    a.ball(p(.019,-.295,.066),(.065,.049,.043),cream,12,6)

def settee():
    a=Part('Apartment_Settee')
    for s in (-1,1):
        for d in (-1,1):
            a.rod((1.76*s,.384*d,.009),(1.70*s,.34*d,.351),.048,nut,10,rb=.081)
    for v in a.v:
        if v.z<.034: v.z=0  # flush soles on splayed legs
    a.box((0,0,.323),(3.94,1.01,.148),oak,.042,3)
    a.box((0,0,.473),(4.13,1.075,.283),dark,.118,4)
    a.box((0,.388,1.046),(4.00,.288,1.167),dark,.133,4)
    for s in (-1,1):
        a.box((s*1.894,-.015,.817),(.459,1.103,.864),teal,.194,5)
        a.box((s*.834,-.111,.735),(1.686,.824,.292),teal,.136,5)
        a.box((s*.831,.209,1.25),(1.669,.359,.876),teal,.165,5,rot('X',-9))
        # Piped seams on the fronts of the upholstered seat blocks.
        a.tube([(s*.834+u,-.521,.744-.029*(u/.815)**8) for u in (-.767,-.702,-.56,.54,.697,.759)],
               .011,dark,7)
    for x,z,w,h,ang,c in ((-1.355,1.27,.68,.682,-17,rose),(1.363,1.26,.684,.696,23,cream),
                          (1.059,1.111,.54,.462,6,berry)):
        R=rot('Y',ang)@rot('X',-13)
        p=V((x,-.256 if c==berry else -.132,z))
        a.box(p,(w,.34,h),c,.16,5,R)
        if c==cream:
            for i in (-1,1):
                a.box(p+R@V((i*.119,-.171,0)),(.057,.014,.446),sun,.006,2,R)
    textile(a)
    nap(a,-.685,-.129,.879)
    return a

def bookcase():
    a=Part('Apartment_Bookcase')
    # Open mid-century bookcase, glazed ceramics, hardbacks and stacked albums.
    for s in (-1,1):
        for z1,z2 in ((.215,1.0),(1.063,1.765),(1.845,2.517),(2.6,3.383)):
            a.box((s*.773,0,(z1+z2)/2),(.104,.76,z2-z1),oak,.016,2)
        for d in (-1,1):
            a.cyl((s*.65,d*.242,.101),.048,.202,nut,n=9,rt=.068)
    a.box((0,.325,1.83),(1.493,.1,3.17),nut,.014,2)
    for z in (.18,1.03,1.802,2.56,3.419):
        a.box((0,0,z),(1.69,.85,.111),wood,.019,2)
    for s in (-1,1):
        a.box((s*.353,-.347,.603),(.688,.142,.73),oak,.019,2)
        a.cyl((s*.168,-.433,.755),.038,.052,cream,(0,-1,0),n=12,b=.005)
    for row,(z,count,x) in enumerate(((1.087,6,-.605),(1.861,4,.016),(2.62,3,-.611))):
        for j in range(count):
            h=.487+.16*((j+row*2)%3)/2
            y=-.381+.027*sin(j)
            color=(teal,sun,cream,rose,berry,wood,sage)[(j+3*row)%7]
            a.box((x,y+.213,z+h/2),(.14,.43,h),color,.012,1)
            if j%2==0:
                a.box((x,y-.006,z+.133),(.118,.014,.041),cream,.006,1)
            x+=.155
        if row!=1:
            a.box((x+.067,-.133,z+.282),(.114,.466,.544),sage,.015,2,rot('Y',-16))
    for j,col in enumerate((cream,sage,rose)):
        a.box((-.385,-.083,1.922+j*.119),(.53,.48,.112),col,.012,1,rot('Z',j*5))
    a.revolve((.474,-.088,1.093),[(.12,0),(.177,.051),(.193,.227),(.103,.322),(.083,.437),
                (.112,.485)],[rose,cream,rose,rose,cream],15)
    a.revolve((.378,-.093,2.619),[(.142,0),(.195,.023),(.244,.183),(.174,.333),(.113,.364),
                (.112,.489),(.128,.509)],[sage,sage,teal,teal,sage,cream],17)
    # Potted pilea.
    a.revolve((-.174,-.103,3.475),[(.146,0),(.227,.304),(.249,.312),(.242,.372),(.195,.376),(.18,.33)],
              [rose,rose,cream,cream,nut],18)
    for j,(u,v,h) in enumerate(((-.417,.07,.35),(-.195,-.007,.61),(.076,.03,.55),(.381,.017,.399),
                                (.457,-.076,.164),(-.328,-.112,.206),(.162,-.20,.259))):
        p=(-.17+u,-.076+v,3.83+h)
        a.rod((-.171,-.114,3.79),p,.014,dark,7)
        a.ball(p,(.146,.035,.149),sage if j%2==0 else dark,13,6,rot('X',-26)@rot('Z',u*51))
    return a

def lamp():
    a=Part('Apartment_Lamp')
    a.cyl((0,0,.058),.384,.116,nut,n=24,b=.026)
    a.cyl((0,0,.125),.244,.032,wood,n=18,b=.008)
    a.cyl((0,0,1.354),.034,2.54,nut,n=12)
    a.cyl((0,0,.459),.082,.731,oak,n=14,b=.024,rt=.056)
    a.ball((0,0,2.502),(.17,.17,.19),cream,14,7)
    a.revolve((0,0,2.47),[(.487,0),(.51,.037),(.494,.082),(.327,.704),(.32,.731),(.296,.758)],
              [wood,wood,cream,wood,wood],29)
    for n in range(22):
        t=n*pi/11
        a.rod((.493*cos(t),.493*sin(t),2.529),(.323*cos(t),.323*sin(t),3.181),.012,wood,6)
    a.rod((.226,0,2.527),(.226,0,2.04),.01,nut,6)
    a.ball((.226,0,2.044),(.044,.044,.069),oak,10,6)
    return a

def tea():
    a=Part('Apartment_Tea')
    for d in (-1,1):
        for s in (-1,1):
            a.rod((s*.584,d*.328,.014),(s*.458,d*.249,.619),.044,nut,9,rb=.069)
    for v in a.v:
        if v.z<.034: v.z=0  # flush soles on splayed legs
    a.box((0,0,.312),(1.094,.613,.064),oak,.025,3)
    a.box((0,0,.64),(1.612,1.04,.132),wood,.064,4)
    for j,c in enumerate((teal,cream,berry)):
        a.box((-.244,.008,.754+.088*j),(.711,.545,.084),c,.016,2,rot('Z',13-12*j))
    a.revolve((.471,-.126,.709),[(.121,0),(.154,.041),(.172,.254),(.162,.272),
             (.145,.272),(.14,.238)],[rose,rose,cream,cream,nut],22)
    a.tube([(.599+.138*sin(j*pi/8),-.126,.84+.101*cos(j*pi/8)) for j in range(9)],.032,rose,8)
    return a

def window():
    a=Part('Apartment_Window')
    # Neighbouring pitched roofs in shallow relief instead of a texture card.
    a.box((0,-.013,1.447),(3.541,.038,2.833),sky,.016,2)
    a.cyl((.486,-.044,1.722),.323,.019,cream,(0,-1,0),n=36)
    for i,(x,h,w,c) in enumerate(((-1.16,.862,1.21,hill),(.14,.66,1.53,mist),(1.2,.762,1.06,cream))):
        y=-.053-i*.017
        a.box((x,y,(h+.053)/2),(w,.015,h-.053),c,.005,1)
        a.poly([(-w/2,0),(w/2,0),(.059,.355)],0,.013,rose,(x,y-.009,h-.008),rot('X',90))
        a.box((x+w*.204,y-.018,h+.308),(.093,.016,.234),rose,.006,1)
        for t in (-1,1):
            a.box((x+t*.219,y-.016,h-.19),(.113,.019,.182),cream if i==0 else hill,.006,1)
    for x in (-1.725,-.414,1.725):
        a.box((x,-.131,1.442),(.097,.107,2.79),cream,.016,2)
    for z in (.068,2.821,2.189):
        a.box((0,-.131,z),(3.5,.117,.102),cream,.021,2)
    a.box((0,-.121,.056),(3.848,.291,.11),wood,.023,3)
    a.rod((-2.082,-.204,2.962),(2.082,-.204,2.962),.036,nut,13)
    for s in (-1,1):
        a.ball((s*2.045,-.2,2.966),(.078,.078,.078),oak,12,6)
        # Drawn curtains tied near their lower third. Volumetric pleats keep their
        # shape even in flat Unity lighting; neither transparency nor texture needed.
        for j in range(5):
            u=(j-2)/2
            depths=[(.112,1.62,.287),(.20,1.615,.269),(.684,1.632,.151),(.799,1.63,.133),
                    (.974,1.594,.149),(1.347,1.511,.226),(2.031,1.41,.335),
                    (2.665,1.342,.395),(2.925,1.329,.396)]
            pts=[(s*(x+u*w),-.258+.037*cos(pi*j),z) for z,x,w in depths]
            a.tube(pts,[(w*.311,.061) for _,_,w in depths],mist if j%2==0 else sage,9)
            x=pts[-1][0]
            a.rod((x,-.243,2.905),(x,-.199,2.983),.022,cream,7)
        a.box((s*1.632,-.249,.778),(.433,.261,.111),sun,.046,3)
    return a

def gallery():
    a=Part('Apartment_Gallery')
    # Original graphic: dawn over a lake and two companion prints.
    def picture(x,z,w,h,bg):
        a.box((x,-.016,z),(w,.097,h),nut,.021,2)
        a.box((x,-.064,z),(w-.074,.03,h-.074),cream,.009,1)
        a.box((x,-.08,z),(w-.239,.018,h-.235),bg,.006,1)
    def disk(x,z,r,c,y=-.098):
        a.cyl((x,y,z),r,.013,c,(0,-1,0),n=27)
    picture(-.52,.98,2.1,1.96,mist)
    disk(-.858,1.294,.282,sun)
    a.poly([(-1.417,.136),(.383,.136),(.383,.991),(-.046,1.314),(-.903,.734),
            (-1.417,.967)],0,.013,hill,(0,-.108,0),rot('X',90))
    a.poly([(-1.417,.136),(.383,.136),(.383,.678),(-.139,.541),(-1.417,.775)],
           0,.013,dark,(0,-.126,0),rot('X',90))
    for j in range(3):
        a.box((-.742+.076*cos(3*j),-.149,.264+j*.084),(.403-.084*j,.015,.022),mist,.006,1)
    picture(1.158,1.473,.932,1.073,berry)
    disk(1.158,1.482,.245,peach)
    disk(1.158,1.482,.158,cream,-.115)
    disk(1.158,1.482,.091,sun,-.131)
    picture(1.142,.461,.897,.727,sun)
    a.poly([(.873,.247),(1.391,.247),(1.112,.654)],0,.015,rose,(0,-.096,0),rot('X',90))
    return a

def parts():
    return [envelope(),settee(),bookcase(),tea(),lamp(),window(),gallery()]

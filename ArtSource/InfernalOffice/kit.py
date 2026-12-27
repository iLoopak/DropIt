"""DropIt · tiny fictional hell administration, located behind the fall corridor."""
from random import Random
from math import sin
from meshkit import Part,rot

PAINT={'Soot':'#2B2C33','Pumice':'#44414A','Ledge':'#56525A','Stone':'#38353E','Edge':'#5A5056',
       'Iron':'#343A3F','Shadow':'#292730','Peach':'#BB665B','Signal':'#CE5956','Heat':'#E98577',
       'Ticket':'#D8BC7B','Paper':'#E4CB8B','Tawny':'#B89E62','Ink':'#3A3033',
       'Horn':'#73606A','HornTip':'#A77A76','Coal':'#302E3A','Suit':'#4B454A',
       'Shirt':'#D5C2A0','Mouth':'#29242D','Scarlet':'#AE5653','Eye':'#F3CC84'}


def B(o,p,s,c,b=.011,n=2,R=None):o.box(p,s,'IF'+c,b,n,R)
def C(o,p,r,l,c,d=(0,0,1),n=11,b=.008):o.cyl(p,r,l,'IF'+c,d,n,b)
def T(o,ps,rs,c,n=8):o.tube(ps,rs,'IF'+c,n)
def S(o,p,r,c,n=12,k=7,R=None):o.ball(p,r,'IF'+c,n,k,R)
def P(o,rim,z,c,d=.024):o.poly(rim,-z-d*.5,-z+d*.5,'IF'+c,R=rot('X',90))

GLYPHS={
 '6':['0111','1000','1110','1001','0110'],
 'P':['1110','1001','1110','1000','1000'],
 'E':['1111','1000','1110','1000','1111'],
 'K':['1001','1010','1100','1010','1001'],
 'L':['1000','1000','1000','1000','1111'],
 'O':['0110','1001','1001','1001','0110'],
}

def press(o,s,x,y,z,pixel,col):
    p=5*len(s)-1
    for n,key in enumerate(s):
        for row,line in enumerate(GLYPHS[key]):
            at=0
            while at<len(line):
                start=at
                if line[at]=='0':at+=1;continue
                while at<len(line) and line[at]=='1':at+=1
                dx=x+((n*5+start+(at-start-1)*.5)-(p-1)*.5)*pixel
                B(o,(dx,z,y+(2-row)*pixel),((at-start)*pixel,.006,pixel*.88),col,0)


def alcove():
    o=Part('IF_Alcove')
    # The window is a contained dark mount, not a portal collider or a recess in the live slab.
    B(o,(0,.158,.853),(3.36,.046,1.66),'Shadow',.044,3)
    B(o,(0,.023,.073),(3.30,.375,.140),'Iron',.023)
    B(o,(0,-.021,.151),(3.208,.401,.071),'Ledge',.017)
    B(o,(0,-.216,.066),(3.26,.085,.109),'Stone',.023)
    for i in range(10):B(o,((i-4.5)*.303,-.05,.182),(.007,.301,.009),'Shadow',0)
    rng=Random(666)
    for sign in (-1,1):
        x=sign*1.532
        for i in range(6):
            y=.249+i*.230
            dx=.013*sin(i*1.5+sign)
            p=('Pumice','Stone','Soot')[i%3]
            B(o,(x+dx,-.013+rng.uniform(-.012,.013),y),(.281+rng.uniform(-.021,.022),.423,.244),p,.051,2,rot('Y',sign*(i%3-1)*5))
        for j in range(3):
            y=.438+.294*j
            B(o,(x-sign*.167,.092,y),(.059,.102,.164),'Edge',.018)
            C(o,(x-sign*.167,.027,y),.020,.014,'Soot',(0,1,0),n=9,b=0)
    B(o,(0,-.091,1.622),(3.337,.319,.127),'Pumice',.035)
    B(o,(0,-.251,1.577),(2.848,.028,.100),'Edge',.012)
    B(o,(-.973,-.223,1.457),(.761,.064,.207),'Iron',.018,2,rot('Y',.7))
    press(o,'PEKLO',-.973,1.462,-.259,.023,'Ticket')
    for i in range(4):
        x=-.74+i*.46
        B(o,(x,.121,.865),(.012,.012,.961),'Edge',.003)
    # Yellowed regulation placards behind the window are inert background marks.
    for i,(x,y,a,w,h) in enumerate(((-1.06,1.136,5,.31,.397),(-.28,1.181,-4,.27,.325),(.697,1.015,6,.22,.262))):
        B(o,(x,.116,y),(w,.014,h),'Tawny' if i%2 else 'Ticket',.004,R=rot('Y',a))
        for j in range(3):B(o,(x+.006,.106,y+.051-j*.051),(w*(.57-.057*j),.006,.010),'Ink',.001,R=rot('Y',a))
        B(o,(x,.106,y+h/2),(.052,.006,.026),'Paper',.002,R=rot('Y',a))
    # Stay a little left of the original Fossil wall at world X=5.688.
    for v in o.v:v.x*=.966
    return o


def clerk():
    o=Part('IF_Clerk')
    B(o,(0,.004,.144),(.349,.241,.287),'Suit',.046,3)
    S(o,(0,.001,.270),(.276,.159,.178),'Coal',14,7)
    B(o,(0,-.122,.278),(.129,.033,.184),'Shirt',.016,2)
    P(o,[(-.037,.306),(.038,.306),(.023,.251),(.043,.203),(.012,.142),(-.041,.189),(-.026,.255)],-.146,'Scarlet',.017)
    for s in (-1,1):
        P(o,[(s*.04,.337),(s*.166,.328),(s*.192,.286),(s*.105,.192)],-.144,'Suit',.015)
        T(o,[(s*.183,.013,.247),(s*.266,-.021,.162),(s*.319,-.013,.111)],[.073,.066,.049],'Suit',9)
        S(o,(s*.33,-.011,.111),(.062,.066,.051),'Pumice',11,6)
    C(o,(0,.002,.371),.080,.126,'Pumice',n=11,b=.013)
    # A fictional clerk, not a monster weapon: quiet silhouette, two curved horns.
    S(o,(0,.010,.504),(.170,.133,.178),'Coal',18,10)
    S(o,(0,-.022,.447),(.117,.098,.099),'Pumice',14,7)
    for s in (-1,1):
        T(o,[(s*.121,.014,.595),(s*.158,-.005,.673),(s*.187,.010,.742),
             (s*.243,.025,.815),(s*.263,.016,.863)], [.072,.060,.044,.024,.004],'Horn',10)
        T(o,[(s*.247,.022,.820),(s*.265,.018,.868)],[.019,.005],'HornTip',8)
        S(o,(s*.168,-.003,.508),(.055,.058,.052),'Coal',10,5,R=rot('Y',s*32))
        B(o,(s*.066,-.117,.517),(.056,.016,.020),'Eye',.007,2,R=rot('Y',-s*12))
        B(o,(s*.064,-.127,.543),(.085,.016,.016),'Shadow',.005,R=rot('Y',-s*15))
    B(o,(.007,-.112,.442),(.071,.014,.016),'Mouth',.004,R=rot('Y',4))
    return o


def ticket():
    o=Part('IF_Ticket')
    B(o,(0,.026,.172),(.722,.038,.378),'Iron',.028,3,R=rot('Y',2))
    s=[(-.287,.017),(-.305,.047),(-.316,.099),(-.306,.326),(.276,.330),(.288,.299),
       (.299,.286),(.284,.261),(.301,.232),(.288,.207),(.298,.185),(.286,.162),(.300,.113),(.284,.098),
       (.295,.072),(.280,.031)]
    P(o,s,-.010,'Ticket',.035)
    press(o,'666',.015,.181,-.032,.043,'Ink')
    B(o,(-.009,-.032,.290),(.410,.006,.012),'Tawny',.002)
    for x in (-.232,.244):B(o,(x,-.035,.059),(.050,.009,.023),'Paper',.004,R=rot('Y',x*40))
    return o


def strip():
    o=Part('IF_Strip')
    B(o,(0,.04,0),(2.473,.177,.104),'Iron',.016)
    B(o,(0,-.048,-.007),(2.403,.086,.084),'Signal',.017)
    for x in (-.608,.608):
        C(o,(x,-.108,-.011),.029,1.098,'Heat',(1,0,0),n=13,b=.008)
        for k in (-1,1):C(o,(x+k*.51,-.092,-.008),.041,.064,'Ledge',(1,0,0),n=11,b=.006)
    for x in (-1.169,0,1.169):B(o,(x,-.135,-.005),(.045,.037,.092),'Stone',.011)
    return o


def all_parts():return [alcove(),clerk(),ticket(),strip()]

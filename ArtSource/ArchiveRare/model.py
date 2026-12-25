"""Original open evidence case, with a folded cloth sock and raised Czech label."""
from meshkit import Part, rot
from kit import FONT

F=(0,-1,0)

def B(o,p,s,c,b=.021,n=1,R=None):o.box(p,s,c,b,n,R)
def C(o,p,r,l,c,d=(0,0,1),n=14,b=.012):o.cyl(p,r,l,c,d,n,0 if r<=.06 and l<=.08 else b)
def tube(o,pts,rs,c,n=10):o.tube(pts,rs,c,n)
def relief(o,text,x,d,y,scale,paint='UGInk'):
    # Printed-letter shapes stamped in geometry. Merge identical vertical rows
    # instead of making a cube for every visual dot, keeping accents bespoke.
    aliases={'Á':'A','Ž':'Z'}
    templates=[FONT[aliases.get(c,c)] for c in text]
    left=x-.5*(sum(len(rows[0])+1 for rows in templates)-1)*scale
    for ch,rows in zip(text,templates):
        w=len(rows[0])
        occupied=set()
        for j,row in enumerate(rows):
            i=0
            while i<w:
                if row[i]=='0' or (j,i) in occupied:
                    i+=1;continue
                k=i+1
                while k<w and row[k]=='1' and (j,k) not in occupied:k+=1
                height=j+1
                while height<len(rows) and all(rows[height][q]=='1' and (height,q) not in occupied for q in range(i,k)):
                    height+=1
                occupied.update((a,b) for a in range(j,height) for b in range(i,k))
                u=left+scale*(i+k)*.5
                v=y+scale*(3.5-(j+height)*.5)
                B(o,(u,d,v),(scale*(k-i)*.977,.008,scale*(height-j)*.976),paint,0)
                i=k
        cx=left+.5*w*scale
        if ch=='Á':B(o,(cx+.29*scale,d,y+4.65*scale),(scale*2.35,.008,scale*.70),paint,0,R=rot('Y',-35))
        if ch=='Ž':
            for dx,a in ((-.62,-35),(.62,35)):
                B(o,(cx+dx*scale,d,y+4.60*scale),(scale*1.50,.008,scale*.57),paint,0,R=rot('Y',a))
        left+=(w+1)*scale

def evidence():
    o=Part("UG_Rare404")
    # Original footprint; entirely open rear glass compartment like a museum
    # tray, not a floating upgrade icon. Raised evidence pictogram-free label.
    B(o,(0,.02,.092),(1.51,.585,.184),'UGArchiveMetal',.046,3)
    B(o,(0,.03,.136),(1.56,.593,.073),'UGEgg',.027)
    B(o,(0,.283,.423),(1.56,.074,.645),'UGArchiveMetal',.031)
    B(o,(0,.238,.419),(1.329,.039,.452),'UGOlive',.026)
    for s in (-1,1):
        B(o,(s*.715,.004,.466),(.127,.632,.558),'UGEgg',.034,3)
        B(o,(s*.702,-.309,.440),(.093,.051,.451),'UGSteel',.027)
        B(o,(s*.696,-.342,.385),(.083,.047,.107),'UGArchiveMetal',.019)
        B(o,(s*.696,-.354,.405),(.044,.018,.042),'UGPaper',.006)
        B(o,(s*.58,.29,.492),(.144,.057,.169),'UGSteel',.017)
        C(o,(s*.622,.294,.437),.023,.053,'UGPaper',F,n=10,b=.004)
    B(o,(0,0,.733),(1.56,.641,.106),'UGEgg',.045,3)
    B(o,(0,-.153,.687),(1.401,.255,.111),'UGArchiveMetal',.034)
    B(o,(0,-.337,.674),(1.368,.051,.152),'UGPaper',.022)
    relief(o,'SPIS 404',0,-.369,.674,.021,'UGInk')
    B(o,(0,-.323,.159),(1.385,.062,.182),'UGPaper',.027)
    relief(o,'LEVÁ PONOŽKA',0,-.366,.155,.0189,'UGInk')
    for j in (-1,1):
        C(o,(j*.626,-.36,.674),.0175,.025,'UGArchiveMetal',F,n=9,b=.003)
        C(o,(j*.629,-.357,.155),.0154,.029,'UGArchiveMetal',F,n=9,b=.003)
    # Heavy fabric curves and two continuous cuff bands, no decal or glow.
    pts=[(-.432,.042,.552),(-.425,.033,.534),(-.423,.025,.516),
         (-.422,.018,.489),(-.422,.01,.467),(-.421,.001,.439),
         (-.42,-.01,.404),(-.407,-.025,.365),(-.38,-.049,.330),
         (-.309,-.09,.301),(-.22,-.117,.295),(-.088,-.13,.316),
         (.072,-.133,.343),(.213,-.113,.361),(.324,-.105,.368),
         (.417,-.096,.354),(.473,-.082,.332),(.489,-.071,.320)]
    radii=[(.083,.076),(.122,.091),(.122,.091),(.118,.089),(.117,.089),(.116,.088),
           (.114,.086),(.114,.085),(.127,.094),(.125,.099),(.113,.098),(.109,.092),
           (.111,.084),(.108,.079),(.100,.072),(.087,.057),(.059,.035),(.024,.017)]
    colors=['ARSockHeel','ARSockThread','ARSockRed','ARSockThread','ARSockRed','ARSockRed',
        'ARSockRed','ARSockHeel','ARSockHeel','ARSockRed','ARSockRed','ARSockRed','ARSockRed',
        'ARSockRed','ARSockHeel','ARSockHeel','ARSockHeel']
    sock_index=len(o.v)
    tube(o,pts,radii,colors,16)
    # Slight folded seam; heel pad is its own shaded faces and slender lip.
    tube(o,[(-.454,-.065,.462),(-.464,-.071,.432),(-.472,-.082,.395),(-.452,-.097,.364)],
        .009,'ARSockHeel',8)
    tube(o,[(.289,-.163,.422),(.3,-.178,.396),(.311,-.188,.364),(.312,-.182,.341)],
        .008,'ARSockThread',8)
    for q in o.v[sock_index:]:
        q.y-=.056
    B(o,(0,.068,.256),(1.191,.305,.076),'UGPaper',.041,3,R=rot('X',24))
    # No animation, fake glass or stash glow. The toe catches the ordinary archive key.
    return o

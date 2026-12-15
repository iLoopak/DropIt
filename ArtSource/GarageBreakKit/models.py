"""One future smashable prop: compact two-tier mechanic's parts cases."""
from math import cos,sin,pi
from geometry import Part,Frame,V,rot,front

NAMES=('GSB_CaseStack_Intact','GSB_CaseStack_Shard_Lower','GSB_CaseStack_Shard_UpperL',
       'GSB_CaseStack_Shard_UpperR','GSB_CaseStack_Shard_Lid')
PIVOTS=((0,0,0),(0,0,.24),(-.272,0,.758),(.272,0,.758),(0,0,1.083))
# Ring coordinates: right, depth, corner mitre, level, before clipping. Widths
# are half-widths here. Shared full case outline and authentic matching split.
UPPER=((.485,.298,.065,.492),(.515,.331,.056,.525),
       (.515,.331,.056,.963),(.492,.306,.054,1.014))
LOWER=((.458,.289,.067,.067),(.522,.352,.059,.112),
       (.526,.354,.058,.404),(.467,.287,.066,.491))

def ring(w,d,k,z):
    return [(-w+k,-d,z),(w-k,-d,z),(w,-d+k,z),(w,d-k,z),
            (w-k,d,z),(-w+k,d,z),(-w,d-k,z),(-w,-d+k,z)]

def seam(v):
    x,y,z=v
    return x-.213*y-.096*(z-.74)

def clip(poly,side):
    if not side:return poly
    out=[]
    for a,b in zip(poly,poly[1:]+poly[:1]):
        sa,sb=seam(a),seam(b)
        aa,bb=side*sa<=0,side*sb<=0
        if aa:out.append(a)
        if aa!=bb:
            t=sa/(sa-sb)
            out.append(tuple(a[i]+t*(b[i]-a[i]) for i in range(3)))
    return out

def extrusion(a,profile,paint,side=0):
    levels=[clip(ring(*row),side) for row in profile]
    n=len(levels[0]); k=len(levels)
    assert all(len(q)==n for q in levels)
    verts=[p for row in levels for p in row]
    faces=[tuple(range(n-1,-1,-1)),tuple(range((k-1)*n,k*n))]
    colors=[paint[0],paint[-1]]
    for j in range(k-1):
        for i in range(n):
            t=(i+1)%n
            q=(j*n+i,j*n+t,(j+1)*n+t,(j+1)*n+i)
            faces.append(q)
            colors.append('Fracture' if side and all(abs(seam(verts[v]))<1e-9 for v in q) else paint[j])
    p=len(a.paint)
    a.shape((0,0,0),verts,faces,paint[0])
    a.paint[p:]=colors

def lower(a):
    extrusion(a,LOWER,('PetrolShade','Petrol','Steel'))
    for s in (-1,1):
        for t in (-1,1):
            a.box((s*.394,t*.254,.043),(.172,.159,.086),'Oil',.025,3)
        a.box((s*.438,-.320,.282),(.089,.116,.199),'Steel',.026,3)
        a.box((s*.431,-.366,.301),(.050,.019,.131),'Ink',.010,2)
    a.box((-.042,-.344,.300),(.454,.061,.118),'PetrolShade',.026)
    a.box((-.044,-.366,.302),(.328,.024,.057),'Oil',.016)
    a.box((.005,-.366,.155),(.438,.028,.054),'PetrolShade',.013,1)
    for i in range(4):
        a.box((-.110+i*.077,-.372,.155),(.039,.015,.024),'Ash' if i in (0,1) else 'Oil',.005,1)

def upper_details(a,side=0):
    for s in (-1,1):
        # The front details are wholly within their matching upper fragment.
        if side and s!=-side:continue
        x=s*.298
        a.box((x,-.320,.723),(.289,.068,.343),'PetrolShade',.033,3)
        a.box((x,-.358,.831),(.186,.041,.066),'Steel',.021)
        a.box((x,-.369,.833),(.116,.018,.036),'Oil',.007,2)
        a.box((x,-.353,.658),(.166,.031,.083),'Ochre' if s>0 else 'Petrol',.020)
        for t in (-1,1):a.cylinder((x+.094*t,-.365,.914),.021,.021,'Steel',front,12,b=.005)
        # Beaded corner strips live on the moving skins, rather than a fifth loose prop.
        a.box((s*.469,-.269,.789),(.116,.121,.359),'Petrol',.024,3)
        a.box((s*.500,-.219,.797),(.058,.136,.212),'Steel',.018,2)

def upper(a,half=0):
    extrusion(a,UPPER,('PetrolShade','Petrol','Graphite'),half)
    upper_details(a,half)

def lid(a):
    a.box((0,0,1.063),(1.074,.710,.131),'PetrolShade',.043,4)
    a.box((0,0,1.103),(1.088,.731,.094),'Steel',.042,4)
    # The contact top is broad, matte and exactly 1.150m. No tall handle in the contact path.
    a.box((0,-.015,1.124),(.728,.441,.047),'Ash',.022,3)
    a.box((-.019,-.021,1.147),(.346,.164,.006),'PetrolShade',.002,1)
    a.box((-.027,-.022,1.148),(.269,.091,.004),'Steel',.001,1)
    for s in (-1,1):
        a.box((s*.407,-.328,1.103),(.094,.096,.073),'Ochre',.023)
        a.box((s*.402,.274,1.114),(.103,.082,.046),'Ochre',.016,2)
        a.cylinder((s*.444,-.205,1.133),.026,.028,'Steel',n=14,b=.006)
    a.box((.193,-.172,1.137),(.138,.049,.026),'Ochre',.007,2)

class LightPart(Part):
    # The breakable insert is near-camera but only a few dozen pixels high at
    # play zoom. Prefer one chamfer on small latches to invisible hi-poly fillets.
    def box(self,p,size,color,bevel=.022,steps=2,R=None):
        steps=min(steps,2 if bevel>=.029 else 1)
        super().box(p,size,color,bevel,steps,R)

def author():
    intact,base,left,right,top=[LightPart(n,p) for n,p in zip(NAMES,PIVOTS)]
    lower(intact);upper(intact);lid(intact)
    lower(base);upper(left,1);upper(right,-1);lid(top)
    return intact,base,left,right,top

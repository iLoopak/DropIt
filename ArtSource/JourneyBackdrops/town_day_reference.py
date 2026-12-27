"""Original shapes for a quiet Central European daytime skyline; no stock content."""
import math
import random

WIDTH = 5.12
HEIGHT = 3.36
SCALE = 200
SIZE = (1024, 672)
FLOOR = -1.70

# Order inside each list is back-to-front. Values are screen units, where the
# visible viewport has height 2, and sRGB hex. The alpha masks are implicit.
colors = {
    'Horizon': '#B4BDB5', 'FarHill': '#A1AFAA', 'FarWood': '#95A8A4', 'FarGrove': '#A0B2A7',
    'FarHouses': '#9DAEAD', 'FarRoof': '#90A1A3', 'FarFaceDark': '#92A4A7', 'FarCut': '#A5AFAC',
    'TownBase': '#7D9494', 'NearWood': '#788F8F', 'NearLightWood': '#879A96',
    'Clay': '#B8A99C', 'Sand': '#C1BAAA', 'Leaf': '#AAB6AB', 'Fog': '#BBC2BA',
    'WallShade': '#94A29E', 'Roof': '#8F8E8B', 'RoofDark': '#7F8788', 'Rust': '#A0938B',
    'Glass': '#8C9C9C', 'Bright': '#B7BCAD', 'Pine': '#859897'
}


def hill(pts, name):
    """Sample a soft cubic ridge, and fill beneath it at the texture boundary."""
    result = []
    for i, (x, y) in enumerate(pts[:-1]):
        nxt = pts[i + 1]
        left = pts[max(0, i - 1)]
        right = pts[min(len(pts) - 1, i + 2)]
        for j in range(10):
            t = j / 10
            a = 2 * t**3 - 3 * t**2 + 1
            b = t**3 - 2 * t**2 + t
            c = -2 * t**3 + 3 * t**2
            d = t**3 - t**2
            z = y * a + (nxt[1] - left[1]) * b / 2 + nxt[1] * c + (right[1] - y) * d / 2
            result.append((x + t * (nxt[0] - x), z))
    xa, xb = pts[0][0], pts[-1][0]
    return (name, [(xa, FLOOR), (xb, FLOOR), pts[-1]] + result[::-1])


def silhouette():
    far = [hill([(-2.60,.07),(-2.25,.04),(-1.83,.08),(-1.48,.19),(-1.24,.23),
                 (-.99,.19),(-.78,.09),(-.48,.02),(-.16,-.02),(.12,-.06),
                 (.44,.02),(.79,.12),(1.04,.13),(1.28,.21),(1.59,.26),
                 (1.84,.22),(2.05,.17),(2.6,.15)], 'FarHill')]
    far.append(hill([(-2.6,-.25),(-2.28,-.19),(-2.04,-.20),(-1.91,-.14),(-1.64,-.11),
                     (-1.36,-.12),(-1.14,-.16),(-.88,-.22),(-.55,-.25),
                     (-.10,-.31),(.16,-.34),(.47,-.28),(.78,-.22),(1.01,-.19),
                     (1.18,-.16),(1.55,-.19),(1.86,-.10),(2.2,-.08),(2.6,-.21)], 'FarWood'))
    rnd = random.Random(82831)
    for i, cx in enumerate((-1.77,-1.62,-1.49,-1.34,-1.20,-1.05,-.91,-.79,
                            .55,.65,.79,.91,1.05,1.16,1.30,1.45,1.61,1.73,2.1,2.27)):
        w = rnd.uniform(.075,.134)
        z = -.36 + .05 * math.cos(8 * cx) + rnd.uniform(-.046,.042)
        e = z + rnd.uniform(.077,.149)
        far.extend((
            ('FarHouses', [(cx-w*.5,FLOOR),(cx+w*.5,FLOOR),(cx+w*.5,e),(cx-w*.5,e)]),
            ('FarRoof', [(cx-w*.57,e),(cx+w*.54,e),(cx+w*.31,e+.05),(cx-w*.32,e+.05)]),
        ))
        if i % 4 == 0:
            far.append(('FarFaceDark',[(cx+w*.22,FLOOR),(cx+w*.5,FLOOR),(cx+w*.5,e),(cx+w*.22,e)]))
    far.append(hill([(-2.6,-.41),(-2.2,-.43),(-1.8,-.52),(-1.45,-.58),(-1.0,-.52),
                     (-.64,-.54),(-.22,-.56),(.22,-.57),(.49,-.54),(.87,-.51),(1.37,-.59),
                     (1.75,-.53),(2.10,-.42),(2.6,-.37)], 'FarGrove'))
    return far


def townhouse(x, w, base, eave, peak, wall, roof, d=.047, windows=True, chimney=False):
    """Quiet plaster/gable silhouettes; façades darken to the side."""
    a, b = x-w/2, x+w/2
    body = [(wall,[(a,FLOOR),(b,FLOOR),(b,eave),(a,eave)]),
            ('WallShade',[(b,FLOOR),(b+d,FLOOR),(b+d,eave+d*.28),(b,eave)])]
    gable = [(a-.011,eave),(b+.01,eave),(x+w*.06,peak)]
    body.append((roof,gable))
    body.append(('RoofDark',[(b+.01,eave),(b+d+.008,eave+d*.28),
                             (x+w*.06+d,peak+d*.28),(x+w*.06,peak)]))
    if chimney:
        cx = x+w*.24
        z = eave+(peak-eave)*.32
        body.append(('RoofDark',[(cx,z),(cx+.024,z),(cx+.024,peak-.015),(cx,peak-.015)]))
        body.append(('RoofDark',[(cx-.005,peak-.022),(cx+.03,peak-.022),(cx+.03,peak-.006),(cx-.005,peak-.006)]))
    if windows:
        for i in (-1,1):
            cx = x+w*.203*i
            for z in (eave-.103,eave-.238,eave-.372):
                if z<=base-.063:
                    continue
                q = min(.019,w*.092)
                body.append(('Glass',[(cx-q,z),(cx+q,z),(cx+q,z+.046),(cx-q,z+.046)]))
                body.append(('Bright',[(cx-q-.004,z-.006),(cx+q+.004,z-.006),(cx+q+.004,z),
                                       (cx-q-.004,z)]))
    return body


def block(x, w, roof, h, shade):
    a,b=x-w/2,x+w/2
    v=roof-h
    p=[(shade,[(a,FLOOR),(b,FLOOR),(b,roof),(a,roof)]),
       ('Roof',[(a,roof),(b,roof),(b+.051,roof+.022),(a+.051,roof+.022)]),
       ('WallShade',[(b,FLOOR),(b+.051,FLOOR),(b+.051,roof+.022),(b,roof)])]
    for r in range(5):
        z=roof-.080-r*(h-.10)/5
        for q in range(3):
            a1=a+w*.13+w*.27*q
            if (r+q)%4!=3:
                p.append(('Glass',[(a1,z),(a1+w*.127,z),(a1+w*.127,z+.040),(a1,z+.040)]))
    p.append(('TownBase',[(a,v-.12),(b,v-.12),(b,v),(a,v)]))
    return p


def dome(cx, e, span):
    w = span
    h = e+.365
    out=[
        ('Leaf',[(cx-w*.48,FLOOR),(cx+w*.49,FLOOR),(cx+w*.49,e),(cx-w*.48,e)]),
        ('WallShade',[(cx+w*.49,FLOOR),(cx+w*.79,FLOOR),(cx+w*.79,e+.018),(cx+w*.49,e)]),
        ('Glass',[(cx-w*.158,e-.218),(cx+w*.161,e-.218),(cx+w*.161,e-.09),
                 (cx+w*.115,e-.05),(cx,e-.027),(cx-w*.115,e-.05),(cx-w*.158,e-.09)]),
        ('Bright',[(cx-w*.536,e-.014),(cx+w*.546,e-.014),(cx+w*.546,e+.027),(cx-w*.536,e+.027)]),
    ]
    curve=[(0,.57),(.09,.77),(.17,.85),(.25,.78),(.36,.44),(.47,.25),(.61,.19),(.69,.14),
           (.76,.11),(.95,.06),(1,.015)]
    contour=[(cx-w*f,e+.03+t*(h-e)) for t,f in curve]+[(cx+w*f,e+.03+t*(h-e)) for t,f in curve[::-1]]
    out.extend([('RoofDark',contour),('RoofDark',[(cx-.014,h),(cx+.013,h),(cx+.013,h+.043),(cx-.014,h+.043)])])
    return out


def copse(x, z, w, h, tone):
    a=x-w*.5;b=x+w*.5
    rim=[]
    for i in range(24):
        t=i/23
        wiggle=.86+.112*math.cos(9*t)+.079*math.cos(23*t)+.052*math.sin(42*t)
        rim.append((a+w*t,z+h*(.12+.90*math.sin(t*math.pi)**.67)*wiggle))
    return [(tone,[(a,FLOOR),(b,FLOOR)]+rim[::-1])]


def roofs():
    front = [hill([(-2.6,-.47),(-2.13,-.45),(-1.58,-.59),(-1.22,-.64),(-.83,-.65),(-.55,-.74),
                   (-.2,-.83),(.25,-.85),(.56,-.8),(1.01,-.72),(1.37,-.62),(1.67,-.51),(2.15,-.47),
                   (2.6,-.44)],'NearLightWood')]
    front.extend(block(-1.82,.35,-.18,.53,'Fog'))
    front.extend(block(1.47,.40,-.13,.53,'Fog'))
    front.extend(block(1.93,.32,-.22,.55,'Leaf'))
    front.extend(block(2.42,.34,-.18,.52,'Sand'))
    # Taller shapes sit at the sides. The opening under the washer stays quiet.
    for x,w,base,e,p,wall,roof,ch in [
            (-2.59,.46,-.71,-.26,-.063,'Sand','Roof',False),
            (-2.26,.34,-.73,-.37,-.192,'Fog','Rust',True),
            (-1.97,.25,-.73,-.424,-.299,'Clay','Roof',False),
            (-1.61,.39,-.76,-.412,-.251,'Sand','Rust',True),
            (-1.25,.30,-.76,-.49,-.361,'Leaf','Roof',False),
            (-.97,.29,-.80,-.58,-.458,'Clay','Roof',False),
            (-.61,.36,-.87,-.65,-.506,'Fog','Rust',True),
            (-.19,.25,-.94,-.77,-.634,'Sand','Roof',False),
            (.11,.27,-.94,-.77,-.632,'Leaf','Roof',False),
            (.45,.33,-.90,-.68,-.54,'Sand','Rust',True),
            (.82,.32,-.81,-.56,-.44,'Fog','Roof',False),
            (1.13,.28,-.82,-.45,-.303,'Leaf','Roof',False),
            (1.43,.34,-.76,-.43,-.294,'Clay','Roof',False),
            (1.86,.42,-.75,-.36,-.190,'Sand','Roof',True),
            (2.18,.27,-.71,-.30,-.152,'Leaf','Roof',False),
            (2.47,.35,-.70,-.34,-.166,'Clay','Rust',True),
           ]:
        front.extend(townhouse(x,w,base,e,p,wall,roof,windows=abs(x)>.8,chimney=ch))
    front.extend(dome(-1.29,-.205,.145))
    front.extend(copse(-2.38,-.55,.52,.34,'NearLightWood'))
    front.extend(copse(-1.90,-.64,.36,.25,'NearWood'))
    front.extend(copse(-.80,-.79,.52,.24,'NearLightWood'))
    front.extend(copse(.70,-.82,.52,.24,'NearLightWood'))
    front.extend(copse(2.06,-.55,.57,.29,'NearWood'))
    front.append(hill([(-2.6,-.65),(-2.23,-.683),(-1.99,-.75),(-1.7,-.82),(-1.39,-.79),
                       (-.97,-.876),(-.74,-.90),(-.41,-.94),(-.13,-.94),(.16,-.885),
                       (.47,-.94),(.83,-.936),(1.18,-.865),(1.52,-.72),(1.86,-.68),
                       (2.09,-.645),(2.6,-.61)],'TownBase'))
    return front


sky_stops=[
    (0.0, '#9EAFAE'), (.30, '#B7C7BB'), (.47, '#C9D0BD'),
    (.56, '#C5D4CE'), (.78, '#A4C8D0'), (1.0, '#8BB8CB')
]
# Sky structure is restrained; broad cloud banks, not blobs of procedural noise.
clouds=[
    (-1.78,.62,.47,.105,.38),(-1.43,.65,.56,.11,.44),(-1.06,.61,.53,.084,.40),
    (-1.88,.59,.56,.064,.30),(.98,.83,.44,.066,.30),(1.33,.79,.52,.085,.38),
    (1.77,.76,.53,.073,.40),(2.24,.72,.44,.058,.28),
]

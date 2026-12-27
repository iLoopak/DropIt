"""Compare bare HUD with an opaque-core local stroke over the actual sRGB skyline PNG pixels."""
import hashlib
import itertools
import json
import math
import re
import struct
import zlib
from pathlib import Path

BASE=Path(__file__).resolve().parents[1]
SRC=BASE/'ArtSource/TowerSky'
ART=BASE/'Game/Assets/DropIt/Resources/DropItTowerSky'
RUNTIME=BASE/'Game/Assets/DropIt/Runtime'


def lin(c):
    return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4


TABLE=tuple(lin(c/255) for c in range(256))


def paeth(a,b,c):
    p=a+b-c
    distances=abs(p-a),abs(p-b),abs(p-c)
    return (a,b,c)[distances.index(min(distances))]


def png(path):
    data=path.read_bytes()
    assert data[:8]==b'\x89PNG\r\n\x1a\n'
    w,h,bpc,ctype,comp,filt,interlace=struct.unpack_from('>2I5B',data,16)
    assert (w,h,bpc,ctype,comp,filt,interlace)==(1024,672,8,6,0,0,0)
    pos=8; chunks=[]
    while pos<len(data):
        size,kind=struct.unpack_from('>I4s',data,pos)
        if kind==b'IDAT':chunks.append(data[pos+8:pos+8+size])
        pos+=12+size
    raw=zlib.decompress(b''.join(chunks))
    stride=w*4
    rows=[]
    for y in range(h):
        p=y*(stride+1)
        mode=raw[p]
        row=bytearray(raw[p+1:p+1+stride])
        prev=rows[-1] if rows else bytearray(stride)
        if mode:
            assert 0<mode<5
            for i in range(stride):
                a=row[i-4] if i>=4 else 0
                b=prev[i]
                c=prev[i-4] if i>=4 else 0
                row[i]=(row[i]+(a if mode==1 else b if mode==2 else (a+b)//2 if mode==3 else paeth(a,b,c)))&255
        rows.append(row)
    return rows,w,h


def blend(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))


def colour(img, u, v):
    rows,w,h=img
    a,b=w*u-.5,h*(1-v)-.5
    i,j=int(a),int(b)
    assert 0<=i<w-1 and 0<=j<h-1
    def read(x,y):
        r,g,b,al=rows[y][4*x:4*x+4]
        return TABLE[r],TABLE[g],TABLE[b],al/255
    return blend(blend(read(i,j),read(i+1,j),a-i),blend(read(i,j+1),read(i+1,j+1),a-i),b-j)


def luma(rgb):
    return sum(a*b for a,b in zip(rgb,(.2126,.7152,.0722)))


def contrast(a,b):
    return (max(a,b)+.05)/(min(a,b)+.05)


manifest=json.loads((SRC/'Backdrop.json').read_text())
proof=json.loads((SRC/'BackdropCheck.json').read_text())
motion=(RUNTIME/'TowerSkyMotion.cs').read_text()
stroke=tuple(int(re.search(r'Stroke'+key+r'=(\d+)',motion)[1]) for key in ('R','G','B','A'))
assert all(0<=ch<=255 for ch in stroke)
ink=luma([TABLE[ch] for ch in stroke[:3]])
opacity=stroke[3]/255
shader=(ART/'TowerSky.shader').read_text()
assert '_HudShade' not in shader, 'full-screen HUD darkening is still wired'
images={}
for label in manifest['passOrder']:
    f=ART/(label+'.png')
    assert hashlib.sha256(f.read_bytes()).hexdigest()==proof['layers'][label]['sha256']
    images[label]=png(f)
hud=(RUNTIME/'Hud.cs').read_text()
inks={}
for key in ('paper','dim','gold'):
    rgb=re.search(r'\b'+key+r'=new Color32\((\d+),(\d+),(\d+),255\)',hud)
    assert rgb,key
    inks[key]=luma([TABLE[int(c)] for c in rgb.groups()])

before={k:math.inf for k in inks}
after={k:math.inf for k in inks}
w,h=manifest['atlasUnits']
n=0
for aspect,t,pan,x,y in itertools.product((4/3,1.6,2.4),(0,.22,.52,.78,1),(-.4,0,.4),
                                            (.018,.077,.131,.217,.271,.729,.787,.877,.958),
                                            (.037,.081,.166,.291,.378,.445,.529,.655,.776,.863,.968)):
    v=2*y-1
    s=(2*x-1)*1.002
    rgb=None
    for label,img in images.items():
        low,high=manifest['phaseOffsetY'][label]
        sampled=colour(img,.5+(s*aspect-pan*manifest['cameraDragX'][label])/w,
                       .5+(v*1.002-(low+(high-low)*t))/h)
        rgb=sampled[:3] if rgb is None else blend(rgb,sampled[:3],sampled[3])
    # Other/background pixels are not sampled by the UI mesh effect at all.
    without=luma(rgb)
    with_shade=ink*opacity+without*(1-opacity)
    for k,i in inks.items():
        before[k]=min(before[k],contrast(i,without))
        after[k]=min(after[k],contrast(i,with_shade))
    n+=1
assert min(before.values())<4.5,'no proof that contrast treatment is necessary'
assert min(after.values())>=4.5,after
print(f'PASS TowerSky HUD: {n} actual-pixel samples; worst ratios against stroke core/bare bright sky')
for k in inks:
    print(f'  {k}: {after[k]:.2f}:1 / {before[k]:.2f}:1')

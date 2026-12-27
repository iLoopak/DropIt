"""Generate two original mask/coordinate data maps; no external textures.
RGBA: downstream distance, normalized lateral distance, local warmth, feathered basin.
"""
import hashlib
import json
import math
from pathlib import Path
import struct
import zlib

W,H=384,252
AW,AH=5.12,3.36
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/"FlowMasks"

PATHS={
 "Mantle":[
  [(-2.51,.965,.114),(-2.10,.91,.150),(-1.72,.72,.126),(-1.538,.438,.110),
    (-1.78,.129,.135),(-1.442,-.092,.173),(-1.156,-.24,.146),(-.78,-.29,.109),(-.52,-.30,.045)],
  [(2.525,-.135,.098),(2.20,-.217,.126),(1.89,-.375,.15),(1.633,-.46,.133),
    (1.552,-.63,.18),(1.263,-.837,.163),(.89,-.91,.132),(.59,-1.03,.044)]],
 "Core":[
  [(-2.52,.514,.139),(-2.1,.37,.183),(-1.705,.164,.125),(-1.49,-.091,.139),(-1.33,-.176,.127),
    (-1.12,-.266,.161),(-.914,-.394,.108),(-.44,-.51,.052)],
  [(2.51,.23,.112),(2.18,.387,.135),(1.86,.408,.132),(1.574,.247,.135),
    (1.36,-.032,.134),(1.29,-.39,.169),(1.03,-.594,.137),(.67,-.73,.060)]],
}

LINEAR=tuple((s/255)/12.92 if s/255<.04045 else ((s/255+.055)/1.055)**2.4 for s in range(256))
TAU=math.tau


def clamp(a):
    return min(1.,max(0.,a))


def smooth(lo,hi,n):
    t=clamp((n-lo)/(hi-lo))
    return t*t*(3-2*t)


def live_color(src,m,phase):
    # This math is mirrored literally in CampaignSky.shader.
    a,v,h,mask=(n/255 for n in m)
    side=abs(v*2-1)
    if mask<=0:return src
    slope=.28*side*side+.052*math.sin(TAU*(a*1.72+v*.63))
    primary=smooth(.20,.84,.5+.5*math.sin(TAU*(4*a-phase+slope)))
    film=smooth(.43,.88,.5+.5*math.sin(TAU*(9*a-2*phase+.61*v)))
    filament=1-smooth(.036,.131,abs(v*2-1-.095*math.sin(TAU*(3*a-.36+v*.45))))
    splinters=smooth(.41,.85,.5+.5*math.sin(TAU*(13*a-3*phase+.69*v)))
    heat=clamp(.148+.387*primary+.155*film+.11*h+.26*filament*splinters)
    palette=tuple(l+(q-l)*heat for l,q in zip((.102,.017,.007),(.484,.144,.035)))
    weight=mask*(.82-.35*smooth(.25,1,side))
    return tuple(c+(p-c)*weight for c,p in zip(src,palette))


def splines(centers):
    q=[]
    for i,(b,c) in enumerate(zip(centers,centers[1:])):
        a=centers[max(0,i-1)];d=centers[min(i+2,len(centers)-1)]
        for j in range(12):
            t=j/12;t2=t*t;t3=t2*t
            p=[]
            for x1,x2,x3,x4 in zip(a,b,c,d):
                p.append(.5*((2*x2)+(-x1+x3)*t+(2*x1-5*x2+4*x3-x4)*t2+
                             (-x1+3*x2-3*x3+x4)*t3))
            q.append(p)
    q.append(centers[-1])
    return q


def mesh(center,offset):
    raw=splines(center)
    lengths=[0.]
    for p,q in zip(raw,raw[1:]):
        lengths.append(lengths[-1]+math.hypot(q[0]-p[0],q[1]-p[1]))
    pairs=[]
    for i,(x,y,width) in enumerate(raw):
        left=raw[max(0,i-1)];right=raw[min(len(raw)-1,i+1)]
        vx=right[0]-left[0];vy=right[1]-left[1];l=math.hypot(vx,vy)
        nx=-vy/l;ny=vx/l
        a=lengths[i]/lengths[-1]
        # Data axial coordinate is distinct across adjacent branches.
        u=.085+.81*a+offset
        heat=.65+.23*math.sin(TAU*(1.5*a+2.7*offset))
        pairs.append(tuple(((x+nx*width*v)/AW*W+W/2,
                       H/2-(y+ny*width*v)/AH*H,a,u,(v+1)*.5,heat) for v in (-1,1)))
    return pairs


def stamp(target,a,b,c):
    x0,y0,*av=a;x1,y1,*bv=b;x2,y2,*cv=c
    den=(y1-y2)*(x0-x2)+(x2-x1)*(y0-y2)
    if abs(den)<1e-8:return
    sx=max(0,math.floor(min(x0,x1,x2)))
    sy=max(0,math.floor(min(y0,y1,y2)))
    ex=min(W,math.ceil(max(x0,x1,x2)))
    ey=min(H,math.ceil(max(y0,y1,y2)))
    for y in range(sy,ey):
        for x in range(sx,ex):
            xx=x+.5-x2;yy=y+.5-y2
            j=((y1-y2)*xx+(x2-x1)*yy)/den
            k=((y2-y0)*xx+(x0-x2)*yy)/den
            n=1-j-k
            if min(j,k,n)<-1e-5:continue
            along,arc,warm,heat=(s*j+t*k+u*n for s,t,u in zip(av,bv,cv))
            fade=smooth(0,.085,along)*smooth(0,.103,1-along)
            feather=smooth(0,.272,1-abs(warm*2-1))*fade
            opacity=round(255*feather)
            o=(x+y*W)*4
            if opacity>target[o+3]:
                target[o:o+4]=bytes((round(255*clamp(arc)),round(255*clamp(warm)),round(255*clamp(heat)),opacity))


def bake(paths):
    data=bytearray(W*H*4)
    for i,p in enumerate(paths):
        m=mesh(p,.051*i)
        for (a,b),(c,d) in zip(m,m[1:]):
            stamp(data,a,b,c)
            stamp(data,b,d,c)
    return bytes(data)


def png_bytes(data,w,h,c=4):
    assert len(data)==w*h*c
    def chunk(k,d):return struct.pack(">I",len(d))+k+d+struct.pack(">I",zlib.crc32(k+d)&0xffffffff)
    rows=b''.join(b'\x00'+data[i:i+w*c] for i in range(0,len(data),w*c))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6 if c==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(rows,9))+chunk(b'IEND',b'')


def check(name,data):
    blanks=active=moved=0;greatest_luma=0.;greatest_rgbdelta=0
    blank_shade=(.04,.037,.031)
    for i in range(0,len(data),4):
        rgba=data[i:i+4]
        p0=live_color(blank_shade,rgba,0)
        p1=live_color(blank_shade,rgba,1)
        p2=live_color(blank_shade,rgba,.184)
        assert all(abs(a-b)<1e-8 for a,b in zip(p0,p1)),(name,i,p0,p1)
        q=max(abs(a-b) for a,b in zip(p0,p2))
        if rgba[3]==0:
            blanks+=1;assert q==0 and p0==blank_shade
        else:
            active+=1
            if q>1/255:moved+=1
            greatest_rgbdelta=max(greatest_rgbdelta,q)
            greatest_luma=max(greatest_luma,sum(v*w for v,w in zip(p2,(.2126,.7152,.0722))))
    assert active/(W*H)<.13 and moved>active*.5
    assert greatest_luma<.18 and greatest_rgbdelta<.226
    return {"pixels":W*H,"outsideMaskIdentical":blanks,"active":active,"distinctMotion":moved,
            "maxLinearLuma":greatest_luma,"maxChannelDelta":greatest_rgbdelta}


if __name__=="__main__":
    OUT.mkdir(exist_ok=True)
    metadata={}
    for k,path in PATHS.items():
        data=bake(path); audit=check(k,data)
        p=OUT/f"{k}-Flow.png"
        payload=png_bytes(data,W,H);p.write_bytes(payload)
        audit["sha256"]=hashlib.sha256(payload).hexdigest()
        audit["size"]=[W,H]
        audit["pngBytes"]=len(payload)
        metadata[k]=audit
    (ROOT/"Proof/FlowMaskCheck.json").write_text(json.dumps(metadata,indent=2)+"\n")
    print(json.dumps(metadata,indent=2))

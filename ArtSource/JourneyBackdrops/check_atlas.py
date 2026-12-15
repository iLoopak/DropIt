"""Offline asset integrity, bounded parallax, contrast ordering. Requires FFmpeg."""
from __future__ import annotations

import hashlib
import json
from pathlib import Path
import statistics
import struct
import subprocess
import sys

HERE=Path(__file__).resolve().parent
WARM="--warm-study" in sys.argv
DEEP="--deep-study" in sys.argv
SOURCE=HERE/"DeepPlates" if DEEP else HERE/"Optional/WarmMidtown" if WARM else HERE
PLATES=SOURCE if WARM or DEEP else HERE/"Plates"
DATA=json.loads((SOURCE/"BackdropAtlas.json").read_text())
SIZE=tuple(DATA["atlas"]["pixels"]); W,H=SIZE
AW,AH=DATA["atlas"]["units"]
LAYERS=tuple(DATA["atlas"]["layers"])
DRAG=DATA["atlas"]["cameraDragXMax"]
OVER=DATA["atlas"]["ndcOverscan"]
LO,HI=DATA["atlas"]["aspectBounds"]
OUT=HERE.parents[1]/"Proof"
OUT.mkdir(exist_ok=True)
LINEAR=[(i/255)/12.92 if i/255<=.04045 else ((i/255+.055)/1.055)**2.4 for i in range(256)]


def luma(x):
    return sum(c*k for c,k in zip(x,(.2126,.7152,.0722)))


def pixel(data,x,y):
    # PNG is top-down; math and game shader are bottom-up.
    u=(x/AW+.5)*(W-1)
    v=(.5-y/AH)*(H-1)
    assert 2<=u<=W-3 and 2<=v<=H-3,(u,v,x,y)
    ux=int(u);vy=int(v)
    samples=[]
    for j in (0,1):
        for i in (0,1):
            o=4*((vy+j)*W+ux+i)
            weight=((u-ux) if i else (1-u+ux))*((v-vy) if j else (1-v+vy))
            f=data[o+3]/255
            samples.append((weight,f,[LINEAR[data[o+k]] for k in range(3)]))
    rgb=tuple(sum(w*c[k] for w,_,c in samples) for k in range(3))
    a=sum(w*a for w,a,_ in samples)
    return rgb,a,min(u,W-1-u,v,H-1-v)


def read_png(f,path_hash):
    raw=f.read_bytes()
    assert hashlib.sha256(raw).hexdigest()==path_hash
    sig=bytes((137,80,78,71,13,10,26,10))
    assert raw[:8]==sig and raw[12:16]==b'IHDR'
    w,h,depth,c=struct.unpack('>IIBB',raw[16:26])
    assert (w,h)==SIZE and depth==8 and c==6,(f.name,w,h,depth,c)
    pix=subprocess.check_output(["ffmpeg","-v","error","-nostdin","-threads","1",
        "-i",str(f),"-frames:v","1","-f","rawvideo","-pix_fmt","rgba","-"])
    assert len(pix)==4*W*H
    return pix


def rgbmix(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))


def coords(key,mood,asp,t,drag,x,y):
    m=mood["motion"]
    y0,y1=m["y"][key]
    return (asp*x*OVER-drag*m["x"][key],OVER*y-(y0+(y1-y0)*t))


def evaluate():
    samples={}
    atlas={}
    for name,mood in DATA["moods"].items():
        raw={k:read_png(PLATES/mood["layers"][k]["file"],mood["layers"][k]["sha256"]) for k in LAYERS}
        # Whole-atlas alpha checks supplement the moving viewport samples.
        assert min(raw["Base"][3::4])==255
        for k in ("Far","Near"):
            assert min(raw[k][3::4])==0 and max(raw[k][3::4])==255
        atlas[name]=raw
        n=0
        margin=10_000
        lumas=[]
        for asp in (LO,1.60,HI):
            for i in range(25):
                t=i/24
                for d in (-DRAG,-DRAG/2,0,DRAG/2,DRAG):
                    for y in (-1,-.815,-.52,-.088,.38,.76,1):
                        for x in (-1,-.91,-.76,-.55,-.24,0,.24,.55,.76,.91,1):
                            combined=(0.,0.,0.)
                            for key in LAYERS:
                                xx,yy=coords(key,mood,asp,t,d,x,y)
                                rgb,a,remaining=pixel(raw[key],xx,yy)
                                if key=="Base":assert a>.998
                                margin=min(margin,remaining)
                                combined=rgbmix(combined,rgb,a)
                                n+=1
                            lumas.append(luma(combined))
        samples[name]={"plateSamples":n,"minimumMarginPixels":round(margin,3),
            "sceneLinearLumaP05":round(sorted(lumas)[len(lumas)//20],5),
            "sceneLinearLumaMedian":round(statistics.median(lumas),5),
            "sceneLinearLumaP95":round(sorted(lumas)[len(lumas)*19//20],5),
            "sceneLinearLumaMax":round(max(lumas),5)}
        if DEEP or name in ("Garage","Archive"):
            # Don't let an isolated tunnel edge get brighter than quiet town.
            assert max(lumas)<.40 and statistics.median(lumas)<.18
        else:assert statistics.median(lumas)>.28
    # Match transition overlap on the same presentation coordinate: all layers
    # faded into each stage in linear light (nothing goes to black for a frame).
    blend_probes=0
    for a,b in zip(tuple(atlas),tuple(atlas)[1:]):
        if {a,b}=={"Garage","Archive"}:continue # alternative service palette, not a required stream
        for x in (-1,-.55,0,.55,1):
            for y in (-1,-.55,0,.55,1):
                ends=[]
                for name,phase in ((a,1),(b,0)):
                    rgb=(0,0,0)
                    for key in LAYERS:
                        sx,sy=coords(key,DATA["moods"][name],1.6,phase,0,x,y)
                        c,alpha,_=pixel(atlas[name][key],sx,sy)
                        rgb=rgbmix(rgb,c,alpha)
                    ends.append(luma(rgb))
                assert min(ends)>.01 and max(ends)<.95
                for j in range(1,10):
                    t=j/10
                    fade=t*t*(3-2*t)
                    Y=ends[0]+(ends[1]-ends[0])*fade
                    assert min(ends)-1e-8<=Y<=max(ends)+1e-8
                    blend_probes+=1
    return {"checkType":"offscreen image/pixels and analytic clamp; not a native Unity test",
            "source":DATA["baseCommit"],"bands":samples,"pureBlends":blend_probes,
            "plateSamples":sum(q["plateSamples"] for q in samples.values()),
            "pngBytes":DATA["bakePngBytes"]}


if __name__=="__main__":
    result=evaluate()
    (OUT/("BackdropDeepCheck.json" if DEEP else "BackdropWarmCheck.json" if WARM else "BackdropAtlasCheck.json")).write_text(json.dumps(result,indent=2)+"\n")
    print(json.dumps(result,indent=2))

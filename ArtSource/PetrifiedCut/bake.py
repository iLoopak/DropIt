"""Bake six tileable cut stones, from individual geological features rather than photo assets.
Run with Python, numpy, scipy and Pillow. No live shader noise and no external files."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

HERE=Path(__file__).resolve().parents[2]; OUT=HERE/'Game/Assets/DropIt/Resources/DropIt/PetrifiedCut'
OUT.mkdir(exist_ok=True,parents=True)
N=256
yy,xx=np.mgrid[:N,:N]/N
TAU=np.pi*2
names=('slate','marl','chlorite','sandstone','calcite','coquina')
low=np.array([[39,57,72],[73,95,108],[75,120,115],[148,100,67],[174,155,121],[136,81,73]])
high=np.array([[90,110,128],[139,151,154],[145,178,160],[216,175,124],[235,216,178],[206,149,130]])
wrap=lambda a:(a+.5)%1-.5
for i,name in enumerate(names):
    rng=np.random.default_rng(20261222+i*101)
    noise=rng.normal(size=(N,N))
    def n(s):
        x=gaussian_filter(noise,s,mode='wrap'); return np.clip(x/(x.std()*3.4),-1,1)
    macro,medium,grain=n(17),n(4),n(.72)
    warp=.16*np.sin(TAU*xx)+.054*np.cos(TAU*(xx+yy))+.044*macro
    fold=yy+.11*np.sin(TAU*xx)+.018*np.sin(TAU*(2*xx+yy))
    # Crystalline cells wrap across all four edges.
    seed=rng.random((58,2)); pts=np.stack([xx.ravel(),yy.ravel()],axis=-1)
    ds,ids=cKDTree(seed,boxsize=1).query(pts,k=2);cell=(ds[:,1]-ds[:,0]).reshape(N,N)
    val=rng.uniform(-1,1,len(seed))[ids[:,0]].reshape(N,N)
    tint=.50+.12*macro+.08*medium+.043*grain
    z=.20*macro+.13*medium+.075*grain
    flecks=np.zeros_like(xx)
    if i in (0,1,3):
        cycles=(19,12,8)[(0,1,3).index(i)]
        lam=TAU*(cycles*fold + .12*medium+.05*np.sin(TAU*2*xx))
        thin=np.exp(-(np.sin(lam*.5)/.245)**2)
        strands=(.5+.5*np.cos(lam+.6))*(.60+.40*macro)
        cut=np.clip((.3+np.sin(TAU*(3*xx-yy))+.44*medium)*2,0,1)
        tint+=.15*strands-.16*thin*cut; z+=.36*strands-.29*thin*cut
    if i in (2,4):
        veins=np.exp(-(cell/.006)**2);planes=np.clip(cell/.028,0,1)
        tint+=(.18 if i==4 else .10)*val+.16*veins
        z+=.32*planes+.12*val*planes-.18*veins
        cleavage=np.exp(-(np.sin(TAU*(4*xx+3*yy)+.11*medium)/.13)**2)
        tint+=.07*cleavage;z-=.12*cleavage
    if i in (0,1): # graphite plates or shallow rip-up clasts
        wav=xx+.25*np.sin(TAU*yy)
        for k in range(13 if i==0 else 21):
            x,y=rng.random(2);u=wrap(xx-x);v=wrap(yy-y);a=rng.uniform(-.3,.27)
            r=((u+a*v)/rng.uniform(.023,.081))**2+((v-a*u)/rng.uniform(.003,.012))**2
            m=np.clip(1-r,0,1);tint+=.11*m;z+=.23*m
    if i in (3,5): # lenticular bioclasts, some cut straight across their hollow stems
        for k in range(36 if i==5 else 27):
            x,y=rng.random(2);u,v=wrap(xx-x),wrap(yy-y);a=rng.uniform(-.52,.52)
            co,si=np.cos(a),np.sin(a);u,v=co*u+si*v,-si*u+co*v
            rx=rng.uniform(.016,.054);ry=rx*rng.uniform(.30,.86)
            r=np.sqrt((u/rx)**2+(v/ry)**2);angle=np.arctan2(v/ry,u/rx)
            hollow=np.exp(-(r/.63)**4);rim=np.exp(-((r-.78)/.18)**2)
            chip=(.44+.56*(.5+.5*np.cos(5*angle+.4))) if i==5 else 1
            tint+=.39*rim*chip-.15*hollow;z+=.37*rim-.28*hollow;flecks+=rim*.1
    tint=np.clip(tint,0,1);rgb=low[i]+(high[i]-low[i])*tint[...,None]
    rgb+=np.dstack((flecks*21,grain*2.7,-flecks*7))
    Image.fromarray(np.uint8(np.clip(rgb,0,255))).save(OUT/(name+'.png'),optimize=True)
    dx=np.roll(z,-1,1)-np.roll(z,1,1);dy=np.roll(z,1,0)-np.roll(z,-1,0)
    scale=(3.0,2.4,2.6,2.6,2.1,3.2)[i];v=np.stack((-dx*scale,-dy*scale,np.ones_like(z)),axis=-1)
    v/=np.linalg.norm(v,axis=-1,keepdims=True)
    Image.fromarray(np.uint8(np.round((v*.5+.5)*255))).save(OUT/(name+'-n.png'),optimize=True)

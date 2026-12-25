"""Read the actual Unity resource files; deterministic PNG/clock inputs, no GPU."""
from __future__ import annotations

import hashlib
from pathlib import Path
import re
import struct
import sys
import zlib

ROOT=Path(__file__).resolve().parents[1]
ASSET=ROOT/'Game/Assets/DropIt'
ART=ROOT/'ArtSource/JourneyBackdrops'
SKY=ASSET/'Resources/DropItJourneySky'
sys.path.insert(0,str(ART))
from lava_flow import H, PATHS, W, bake, check

STYLES=('Podium','Garage','Archive','Plant','Shallow','Cavern','Deep','Mantle','Core')
ROLES=('Base','Far','Near')


def paeth(a,b,c):
    p=a+b-c
    da,db,dc=abs(p-a),abs(p-b),abs(p-c)
    return a if da<=db and da<=dc else b if db<=dc else c


def png(path,raw=False):
    content=path.read_bytes()
    assert content[:8]==b'\x89PNG\r\n\x1a\n',path
    i=8;chunks=[];end=False
    w=h=0
    while i<len(content):
        n=struct.unpack_from('>I',content,i)[0]
        key,data=content[i+4:i+8],content[i+8:i+8+n]
        stored=struct.unpack_from('>I',content,i+8+n)[0]
        assert zlib.crc32(key+data)&0xffffffff==stored,path
        i+=12+n
        if key==b'IHDR':
            w,h,depth,t,algorithm,method,interlace=struct.unpack('>IIBBBBB',data)
            assert depth==8 and t==6 and (algorithm,method,interlace)==(0,0,0),path
        if key==b'IDAT' and raw:chunks.append(data)
        if key==b'IEND':end=True;break
    assert end and i==len(content) and w>0 and h>0,path
    if not raw:return (w,h),b''
    data=zlib.decompress(b''.join(chunks))
    width=w*4
    assert len(data)==(width+1)*h,path
    output=bytearray(width*h)
    for y in range(h):
        row=y*(width+1);out=y*width;mode=data[row]
        assert mode<=4
        for x in range(width):
            l=output[out+x-4] if x>=4 else 0
            u=output[out+x-width] if y else 0
            ul=output[out+x-width-4] if x>=4 and y else 0
            offset=(0,l,u,(l+u)//2,paeth(l,u,ul))[mode]
            output[out+x]=(data[row+x+1]+offset)&255
    return (w,h),bytes(output)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def export_settings(name,is_data):
    meta=(SKY/(name+'.png.meta')).read_text()
    assert 'enableMipMap: 0' in meta and 'isReadable: 0' in meta
    assert 'filterMode: 1' in meta and 'wrapU: 1' in meta and 'wrapV: 1' in meta
    assert f'sRGBTexture: {0 if is_data else 1}' in meta
    assert f'alphaIsTransparency: {0 if is_data else 1}' in meta
    return re.search(r'^guid: ([a-f0-9]{32})$',meta,re.M)[1]


def main():
    all_meta={}
    for path in ASSET.rglob('*.meta'):
        m=re.search(r'^guid: ([a-f0-9]{32})$',path.read_text(),re.M)
        if m:
            assert m[1] not in all_meta,(path,all_meta.get(m[1]))
            all_meta[m[1]]=path
    guides=set()
    for style in STYLES:
        for role in ROLES:
            name=f'{style}-{role}'
            packed=(name in ('Plant-Near','Cavern-Far','Deep-Far','Deep-Near'))
            size,image=png(SKY/(name+'.png'),packed)
            assert size==((1024,672) if style in STYLES[:3] else (768,504)),name
            if packed:
                alpha=image[3::4]
                assert min(alpha)==0 and max(alpha)==255
                if name=='Plant-Near':
                    # Solid matte shapes have fewer alpha levels than the
                    # separate recessed fossil glazes; soften only their edges.
                    assert len(set(alpha))>=16 and sum(0<a<255 for a in alpha)>2500
                    # Side atmosphere only: no ink through the clear central
                    # register behind the player and the next slab.
                    w,h=size
                    assert not any(alpha[y*w+x] for y in range(h) for x in range(268,500))
                else:
                    assert len(set(alpha))>64
            guides.add(export_settings(name,False))
    for name in PATHS:
        key=name+'-Flow'
        size,paint=png(SKY/(key+'.png'),True)
        assert size==(W,H) and paint==bake(PATHS[name]),'shipped channel mask not reproducible'
        guides.add(export_settings(key,True))
        result=check(name,paint)
        print(f'{name}: SHA {sha(SKY/(key+".png"))}, {result["outsideMaskIdentical"]} unaffected mask pixels')
    assert len(guides)==29
    # The lava's clock is a read of the attempt snapshot, Never Shader _Time.
    shader=(SKY/'CampaignSky.shader').read_text()
    runtime=(ASSET/'Runtime/CampaignBackdropAtlas.cs').read_text()
    assert '_FlowMotion.x' in shader and '_Time' not in shader
    assert 'motion.FlowPhase' in runtime and 'unscaledTime' not in runtime
    print('PASS 27 phase RGBA plates + 2 linear masks, unique GUIDs and correct alpha/clamp/filter; no wall-clock shader')

if __name__=='__main__':main()

"""Atlas preview PNG/data/registration only; no Unity or authoring dependencies."""
from __future__ import annotations
from hashlib import sha256
import re
from check_campaign_backdrop_assets import ASSET, SKY, export_settings, png

EXPECTED = {
    "Base": "0bad1bf1d9d7a1bc3ebc5160ad6f44bd5d8ab629e58b622de229d26d1d935bc7",
    "Far": "1d62ab41266e4fe4f61e86fde68cc0148657efa91a581562b3906b8715ba81f4",
    "Near": "96850ef0b2431db16ecea2ac9a28211ff5360879c80d076b39da751ba3811428",
    "Flow": "36d2a87e86aef545d71e4fe88e033f0ac838d636e3d106ef26edafaca70f594b",
}

def main():
    loc=SKY/'HellPreview'
    assert {p.stem for p in loc.glob("*.png")}=={'Hell-'+k for k in EXPECTED}
    guids=[]
    for role, expected in EXPECTED.items():
        name=f'HellPreview/Hell-{role}'
        path=SKY/(name+'.png')
        flow=role=='Flow'
        (w,h),data=png(path,raw=True)
        assert (w,h)==((384,252) if flow else (1024,672)),name
        assert sha256(path.read_bytes()).hexdigest()==expected,(role,'art differs from approved source')
        guids.append(export_settings(name,flow))
        alpha=data[3::4]
        if role=='Base':
            assert min(alpha)==max(alpha)==255, name
        elif flow:
            assert 0<max(alpha)<=133 and min(alpha)==0, name
            assert 4100<sum(a>0 for a in alpha)<4800
            assert not any(any(data[i:i+3]) for i in range(0,len(data),4) if not data[i+3]), name
        else:
            assert min(alpha)==0 and max(alpha)==255 and len(set(alpha))>=16, name
        if role=='Near':
            assert not any(v for y in range(h) for v in alpha[y*w+358:y*w+667]),'play lane lost transparent register'
        print(f'PASS {role:4s} {w}x{h} alpha {min(alpha)}-{max(alpha)}, SHA256 {expected}')
    assert len(set(guids))==4
    catalog={}
    for path in ASSET.rglob('*.meta'):
        m=re.search(r'^guid: ([a-f0-9]{32})$',path.read_text(),re.M)
        if m:
            assert m[1] not in catalog,(path,catalog.get(m[1]))
            catalog[m[1]]=path
    assert all(catalog[g].parent==loc for g in guids)
    print("PASS four original approved plates, straight sRGB except linear Flow; original room atlas untouched")

if __name__=="__main__":
    main()

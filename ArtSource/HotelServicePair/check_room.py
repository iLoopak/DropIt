"""Check both actual stock hotel foreclips and the authored optional fit."""
import hashlib
import json
import math
from pathlib import Path
import runpy

here=Path(__file__).resolve().parent
repo=here.parents[1]
art=repo/'Game/Assets/DropIt/Art'
runtime=art.parent/'Runtime'
reader=runpy.run_path(str(here.parent/'ArchiveReturnRack/check_roster.py'))
meshes,clip=reader['meshlists'],reader['clip']
hotel=art/'Wave07Executive/HotelRoom.fbx'
added=art/'HotelServicePair/HotelServicePair.fbx'
assert hashlib.sha256(hotel.read_bytes()).hexdigest()=='acad814dee30389796f0d1ac6a5ea1b8e0eb0d90c66edd33b7e21df17687a10a'
assert hashlib.sha256(added.read_bytes()).hexdigest()=='23fcf9cea01a84a3bdff68a1cd808a5632b0e884220c68061fe165aa723c942a'

proposed={r['name']:r for r in json.loads((here/'HotelServicePair-audit.json').read_text())}
exported=dict(meshes(added))
assert proposed.keys()==exported.keys() and len(exported)==6
for name,tris in exported.items():
    record=proposed[name]
    box=[[min_or_max(v[i] for t in tris for v in t) for i in range(3)] for min_or_max in (min,max)]
    assert len(tris)==record['tris'] and record['pivot']==[0,0,0]
    assert all(abs(a-b)<.00001 for a,b in zip(sum(box,[]),record['min']+record['max']))
rows={r['name']:r for r in json.loads((here.parent/'Wave07/Executive/HotelRoom-audit.json').read_text())}
geo=dict(meshes(hotel))
assert geo.keys()==rows.keys()
seen=0

def check(tris,pose,dressing):
    global seen
    dx,dy,dz,sx,sy,sz=pose
    # Covers runtime intact placement and every fragment pose including
    # the extra depth used to settle the garment away from the rack.
    for tri in tris:
        p=tuple((dx+sx*x,dy+sy*y,dz+sz*z) for x,y,z in tri)
        for k,l,r in ((0,-5.55,5.55),(1,.006,3.8),(2,-.92,.93)):
            p=clip(clip(p,k,l,1),k,r,-1)
            if not p:break
        assert not p,(dressing,p)
        seen+=1
    return min(dz+sz*z for tri in tris for _,_,z in tri)

def shifts(key):
    if key=='Hotel_Back':return 0,0,0
    return rows[key]['pivot']

stream=(runtime/'StreamedCutaway.cs').read_text()
assert 'OtherX={-2.59f,3.72f,2.03f,-4.38f};' in stream
for style in (0,1):
    for name,tris in geo.items():
        x,y,z=shifts(name)
        box=[[fn(v[i]+(x,y,z)[i] for t in tris for v in t) for i in range(3)] for fn in (min,max)]
        expected=rows[name]
        for a,b in zip(sum(box,[]),expected['min']+expected['max']):
            assert abs(a-b)<.00001
        if style:x=-x
        check(tris,(x,y,z,1,1,1),(style,name))

# Optional niche occupies its real stock substitution, not a second bed.
decor=(runtime/'CampaignDecor.cs').read_text()
assert 'new(Kind.Hotel,(layout==0?2.59f:-2.59f)+d,2.01f,.75f,.70f)' in decor
niche=dict(meshes(art/'JourneyDominants/JourneyDominants.fbx'))['DV_HotelNiche']
for base in (-2.59,2.59):
    for d in (-.035,.035):
        assert check(niche,(base+d,.014,2.01,.75,.75,.70),('niche',base,d))>1.58

# The existing washer is not being enlarged / given new physics. A mounted
# prop spans the same Z portion of the exact 2 m-wide solid drop player.
washer_data=json.loads((here.parent/'Wave0/Washer-audit.json').read_text())
washer=washer_data[0]
assert washer['name']=='Washer_Body' and washer['min']==[-1,-1.05,-.949] and washer['max']==[1,1.05,.79]
print(f'PASS {seen:,} stock triangles: both complete furnished hotel layouts and four rear niche poses clear the cutaway; exact verified HSP FBX.')

# Prove the projected width of the ACTUAL stock washer in the shallow
# prop corridor. On this fixed rail the last preceding slab is at least
# (6 - 2.56)/8 seconds away, so the short impact jolt has expired. The
# checked foreground interval includes a padded half-degree between samples.
mini=(runtime/'Miniature.cs').read_text()
assert 'Quaternion.Euler(1,17,tilt)' in mini and '*v*1.25f' in mini and 'age<.34f?' in mini
body={m['name']:m['pivot'] for m in washer_data}
points=[tuple(tuple(a+b for a,b in zip(pt,body[key])) for pt in t)
        for key,ts in meshes(art/'Wave0/Washer.fbx') for t in ts]
assert max(math.hypot(x,y) for t in points for x,y,z in t)<1.70
# Motion of each point along any projected axis between a sample and its
# nearest sampled roll is bounded by radius * arc length < 7.5 mm.
padding=.0075
angle=math.radians(.25)
assert 1.70*angle<padding
pitch,yaw=math.radians(1),math.radians(17)
cp,sp,cy,sy=math.cos(pitch),math.sin(pitch),math.cos(yaw),math.sin(yaw)
width=0
for steps in range(-20,21):
    r=math.radians(steps*.5)
    c,s=math.cos(r),math.sin(r)
    def pose(p):
        x,y,z=p
        u,v=c*x-s*y,s*x+c*y
        w=sp*v+cp*z
        return cy*u+sy*w,cp*v-sp*z,-sy*u+cy*w
    for tri in points:
        mask=tuple(pose(v) for v in tri)
        mask=clip(clip(mask,2,-.330-padding,1),2,.325+padding,-1)
        if mask:width=max(width,max(abs(v[0]) for v in mask))
assert width+padding<1.33
assert 'VisualHalfWidth=1.33;' in (runtime/'HotelSmashRoster.cs').read_text()
print(f'PASS stock rendered washer conservative half width {width+padding:.4f}m through the real hotel prop depth.')

"""Verify the two-hit source kit and template placements without mutating assets."""
from collections import Counter
import hashlib
import json
from math import cos, radians, sin
from pathlib import Path
import re
import runpy
import sys

if len(sys.argv) != 1 or not __debug__:
    raise SystemExit('Run python3 -B ArtSource/PlantServicePair/check.py without options')
here = Path(__file__).resolve().parent
repo = here.parents[1]
runtime = repo/'Game/Assets/DropIt/Runtime'
art = runtime.parent/'Art'
# Existing reader also verifies the shipping GarageBreakKit + stock case profile.
base = runpy.run_path(str(here.parent/'ArchiveReturnRack/check_roster.py'))
read, clip = base['meshlists'], base['clip']
garage = dict(read(art/'GarageBreakKit/GarageBreakKit.fbx'))
kit = dict(read(art/'PlantServicePair/PlantServicePair.fbx'))
plant = art/'PlantRooms/PlantRooms.fbx'
assert hashlib.sha256(plant.read_bytes()).hexdigest() == json.loads(
    (here.parent/'PlantRooms/PlantRoomsCheck.json').read_text())['sha256']
rooms = {**base['stock_geo'], **dict(read(plant))}
nodes = {obj['name']:obj for obj in json.loads((here/'PlantServicePair-audit.json').read_text())}
assert set(nodes) == set(kit) and len(kit) == 6
for name, tris in kit.items():
    record = nodes[name]
    assert len(tris) == record['tris']
    for d, pivot in enumerate(record['pivot']):
        vals = [p[d]+pivot for tri in tris for p in tri]
        assert abs(min(vals)-record['min'][d]) < 1e-6 and abs(max(vals)-record['max'][d]) < 1e-6

def points(tris, y=0):
    # Count distinct source coordinates and triangle references independently
    # of winding and per-mesh ordering, restoring authored pivot Y.
    return Counter((round(x,5),round(h+y,5),round(z,5)) for tri in tris for x,h,z in tri)

solid = kit['PSC_Filter_Intact']
assert points(solid) == points(kit['PSC_Filter_Shard_Head'])+points(kit['PSC_Filter_Shard_Cup'])
# Different Blender versions may choose another diagonal on a quad; compare
# unique case coordinates, then compare the total triangles on both sides.
a, b = garage['GSB_CaseStack_Shard_Lower'], kit['PSC_Case_Shard_Upper']
case = garage['GSB_CaseStack_Intact']
assert len(case) == len(a)+len(b) == 2588
assert set(points(case)) == set(points(a,.24)) | set(points(b,.82)), 'case parts no longer fit'
# A coplanar top covering the complete X envelope and Z=0 makes the filter's
# constant two-sample CampaignSmash.Outline exact, even on a grazing strike.
top = [v for tri in solid for v in tri if abs(v[1]-3.35)<1e-6 and abs(v[2])<1e-6]
assert min(x for x,_,_ in top)<-.449999 and max(x for x,_,_ in top)>.449999
for i in range(-449,450):
    x = i/1000
    assert any(clip(clip(t,0,x,1),0,x,-1) for t in solid if all(abs(v[1]-3.35)<1e-6 for v in t))

# Test only the real game selector, not the standalone PlantRooms gallery.
cs = (runtime/'CampaignArt.cs').read_text()
assert 'PiecesPerLiveBay=12;' in cs
assert 'var selected=SelectPlant(tower.Seed,ordinal,out _,out bool mirror);' in cs
selection = (runtime/'CampaignArt.PlantSelection.cs').read_text()
assert all(token in selection for token in ('0xa61ed439u','0x7feb352du','0x846ca68bu',
    'ordinal%PlantPlacements.Length','hash%(uint)variants.Length','(hash&8)!=0'))
data = (runtime/'CampaignArt.PlantData.cs').read_text()
assert re.findall(r'new Mount\[\] // (\w+)',data) == [
    'aisle','crossconnect','coolpower','console','pressure','workshop','thermal','repair']
audit = (runtime/'PlantSmashRoster.cs').read_text()
assert 'FilterX=2.20,CaseX=3.50,FilterTop=3.35,FilterRadius=.45' in audit
# Full foreground including mount support, not just the two impact envelopes.
for template in ('pressure','console'):
    body = data.split('new Mount[] // '+template+'\n')[1].split('},',1)[0]
    mounts = re.findall(r'new\("(\w+)"([^)]*)\)',body)
    assert len(mounts) + 1 + 2 + 2 == 12
    for side in (-1,1):
        for key, offset in mounts:
            x,y,z = [float(v.removesuffix('f')) for v in offset.split(',')[1:]] or (0,0,0)
            for tri in rooms[key]:
                poly = tri
                for d,(lo,hi,off) in enumerate(zip((-5.55,.005,-1.35),(5.55,3.8,1.22),(x*side,y,z))):
                    poly = clip(clip(poly,d,lo-off,1),d,hi-off,-1)
                    if not poly:break
                assert not poly,(template,side,key,'foreground occupied')

# Conservative body envelope for the current unmodified shell, not arbitrary
# cosmetics: Miniature.Draw uses Euler(1,17,tilt), |tilt| <= 8*1.25+9.
t, pitch, yaw = map(radians,(19,1,17))
sx = cos(t) + 1.05*sin(t)
sy = sin(t) + 1.05*cos(t)
depth = sin(yaw)*sx+cos(yaw)*(sin(pitch)*sy+cos(pitch)*.79)
width = cos(yaw)*sx+sin(yaw)*(sin(pitch)*sy+cos(pitch)*1.056)
assert depth < 1.19 and width < 1.60
assert 2.2-.45-.145 > width and 3.5-.544-1.2-.145 > width
for side, name in ((-1,'Left'),(1,'Right')):
    for tri in kit['PSC_Boom_'+name]:
        # Clip against the full fore/aft body sweep, even outside held aims.
        assert not clip(clip(tri,0,side*(3+width),-side),2,depth,-1), 'stationary arm obstructs washer'
    assert nodes['PSC_Boom_'+name]['min'][1] == 0
print('PASS Plant FBX: 2+2 matching pieces; 4 template/mirror fits; 1 support beyond stock sweep; 12/12 worst-case slots.')

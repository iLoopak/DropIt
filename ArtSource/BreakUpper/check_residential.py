"""Static clearances for the additional catalogued Apartment placements."""
import itertools,math
from pathlib import Path
import check_home as h

rt=h.game/'Runtime'
source=(rt/'CampaignSmash.Residential.cs').read_text()
assert 'ResidentialSpan=2.15,ResidentialPadEdge=5.54,ResidentialAimMargin=.145' in source
defs=(rt/'CampaignDecor.cs').read_text()
assert 'ApartmentSockets.Position(layout,0).x+d,2.02f,.76f,.67f)' in defs
rear=dict(h.meshes(h.art/'JourneyDominants/JourneyDominants.fbx'))['DV_HomeChaise']
near=min(2.02+.67*v[2] for tri in rear for v in tri)
assert near>=1.24 and near-1.22>=.02

# Worst transformed half span of each original authored fracture. This
# is the bounding box, not a few visible sample triangles. The home
# fragments rotate around their actual bounds centre.
peak=0.0
for data in h.source.values():
    for key,mesh in data['meshes'].items():
        if key.endswith('Intact'):
            assert max(abs(mesh['bounds'][i][0]) for i in (0,1))+1.353+.145+.10<2.15
            continue
        lo,hi=mesh['bounds']
        j=int(key.rsplit('Piece',1)[1])
        for frame in range(1025):
            out=1-(1-frame/1024)**2
            p,y,z=map(math.radians,((10 if j%2==0 else -10)*out,8*out,-(56+24*j)*out))
            cp,sp,cy,sy,cz,sz=math.cos(p),math.sin(p),math.cos(y),math.sin(y),math.cos(z),math.sin(z)
            row=(cy*cz+sy*sp*sz,-cy*sz+sy*sp*cz,sy*cp)
            peak=max(peak,sum(abs(v)*(b-a)*.5 for v,a,b in zip(row,lo,hi)))
assert peak+.002<.64

# Both mirror orders; all six preselected slot pairs; full physical X
# contact domain including extreme aim values, never just current seed.
worst=10
pads=0
for middle,sign,side in itertools.product((-1.2,0,1.2),(-1,1),(-1,1)):
    anchor=middle+2.15*sign*side;other=middle-2.15*sign*side
    half=.64
    lo=-5.54+half;hi=5.54-half
    if anchor<other:hi=min(hi,middle-half-.08)
    else:lo=max(lo,middle+half+.08)
    for mm in range(-3000,3001):
        gap=.001*mm
        if abs(gap-anchor)>1.541:continue
        L=min(hi,gap-1.25-half)-lo
        R=hi-max(lo,gap+1.25+half)
        assert max(L,R)>=.009,(middle,sign,side,gap,L,R)
        worst=min(worst,max(L,R));pads+=1
print(f'PASS {pads:,} fragment-landing gaps, pad margin {worst:.3f}m, arch half span {peak:.4f}m; trajectory stays ≥{near-1.22:.3f}m in front of chaise.')

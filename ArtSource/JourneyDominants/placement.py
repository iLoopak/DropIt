"""Catalogue for replacement pockets; not a normal-scene spawn table."""
from pathlib import Path
from itertools import product
import json,math
S=Path(__file__).resolve().parent
# The profile picks the actual material/shape intent first, not an arbitrary
# skin on the same form. Small seed jitter then selects a valid socket variant.
MODES={
 'office':('office','DV_OfficeIsland',.83,2.067,1.72,5.0),
 'hotel':('hotel','DV_HotelNiche',.79,2.077,1.75,4.0),
 'home':('residential','DV_HomeChaise',.78,2.071,1.78,5.5),
 'soil':('shallow','DV_RootUndercut',.88,2.085,1.84,5.0),
 'find':('fossil','DV_FossilSkull',.89,2.092,1.41,6.0),
 'geode':('cave','DV_GeodeFins',.87,2.074,1.95,6.0),
 'basalt':('mantle-columns','DV_BasaltFan',.87,2.101,1.70,6.0),
 'pumice':('mantle-clinker','DV_PumiceCliff',.87,2.101,1.63,5.0),
 'rift':('mantle-slot','DV_LavaSlot',.81,2.105,1.64,4.0),
}
GROUPS={'furnished':['office','hotel','home'],'geology':['soil','find','geode'],'mantle':['basalt','pumice','rift']}

def hash32(x):
    x&=0xffffffff;x=((x^(x>>16))*0x7feb352d)&0xffffffff;x=((x^(x>>15))*0x846ca68b)&0xffffffff
    return x^(x>>16)

def pose(seed,key,ordinal):
    phase,mesh,scale,z,x,a=MODES[key]
    h=hash32(seed^sum((i+89)*ord(k) for i,k in enumerate(key))^((ordinal+1)*0xf13671b3))
    s=1 if h&1 else -1
    p=(round(s*x+(-.065,0,.065)[(h>>3)%3],6),0,z)
    yaw=(0.0,a,-a)[(h>>7)%3]
    return mesh,p,scale,yaw

def encoded():
    return dict(schema=1,world='Unity X/Y/Z metres at the slab top; camera sees from -Z; 6m storey',
        use='Only propose as a single replacement rear display per chosen type. Check against the surrounding room, not blind additional clutter. These nine meshes are not colliders, zones, rewards or phase definitions.',
        art='Game/Assets/DropIt/Art/JourneyDominants/JourneyDominants.fbx',groups=GROUPS,
        allowed={key:dict(zone=phase,mesh=mesh,scale=scale,Z=z,socketAbsX=x,yawOption=a,criticalMinZ=1.24)
          for key,(phase,mesh,scale,z,x,a) in MODES.items()},
        formula='hash32(seed XOR nameScore(key) XOR ((ordinal+1)*0xf13671b3)), where nameScore is sum((index+89)*ASCII(character)). Sign h&1, shiftX (-.065,0,.065)[(h>>3)%3], Y=0, yaw(0,+a,-a)[(h>>7)%3], all positive scale.',
        rift='DV_LavaSlot contains two banks, with no supplied lava or hits. Local |X|<.39 preserved open in this asset; it is a separate purely visual emitter pocket, not the player hitbox.')

def transformed(row,p,s,theta):
    a=math.radians(theta);c=math.cos(a);t=math.sin(a); points=[]
    for x,y,z in product(*(zip(row['min'],row['max']))):
        points.append((p[0]+s*(x*c+z*t),p[1]+s*y,p[2]+s*(-x*t+z*c)))
    lo=[min(q[k] for q in points) for k in range(3)];hi=[max(q[k] for q in points) for k in range(3)]
    return lo,hi

def validate():
    rows={r['name']:r for r in json.loads((S/'JourneyDominants-audit.json').read_text())}
    assert len(rows)==len(MODES)==9 and all(r['pivot']==[0,0,0] for r in rows.values())
    pcount=0;zmin=4;zmax=0;opt={}
    for key in MODES:
        seen=set()
        for seed in range(512):
            for i in range(3):
                n,p,s,yaw=pose(seed,key,i);lo,hi=transformed(rows[n],p,s,yaw)
                assert -5.70<=lo[0]<=hi[0]<=5.70 and 0<=lo[1]<hi[1]<=5.15 and 1.24<=lo[2]<=hi[2]<=2.74,(key,lo,hi,p,yaw)
                seen.add((p,yaw));pcount+=1
                zmin=min(zmin,lo[2]);zmax=max(zmax,hi[2]);
        assert len(seen)==18,(key,len(seen))
        opt[key]=len(seen)
    return dict(meshes=9,groups=3,stageSamples=pcount,minPropZ=round(zmin,6),maxPropZ=round(zmax,6),
                distinctValidTransforms=opt,triangles=sum(p['tris'] for p in rows.values()),largestPartTris=max(p['tris'] for p in rows.values()))

if __name__=='__main__':
    assert json.loads((S/'JourneyDominants-sockets.json').read_text())==encoded(),'stale exported catalogue'
    print(json.dumps(validate(),ensure_ascii=False,indent=2))

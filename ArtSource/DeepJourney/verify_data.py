"""Portable modular assembly checks from actual authored mesh bounds."""
from pathlib import Path
import json,sys
S=Path(__file__).resolve().parent
FAMILIES={
 'ground':('Ground','Drain',0x116fe4d3,((3.41,0,1.814),(-4.23,0,1.824))),
 'roots':('Roots','RootFan',0x9de001a7,((3.61,0,1.937),(-4.18,0,1.928))),
 'cave':('Cave','CrystalClump',0x783c25b9,((1.91,0,1.967),(-1.88,0,1.919))),
 'fossil':('Fossil','FossilRib',0x6910cef5,((4.25,0,1.899),(-1.3,0,1.854))),
 'mantle':('Mantle','MantleVent',0x13ba9465,((.21,0,1.912),(-1.96,0,1.954))),
 'core':('Core','CoreCoil',0xd4410ba7,((2.83,0,1.887),(-2.87,0,1.861)))
}

def hash32(x):
    x&=0xffffffff;x=((x^(x>>16))*0x7feb352d)&0xffffffff;x=((x^(x>>15))*0x846ca68b)&0xffffffff
    return x^(x>>16)

def positions(seed,family,rank):
    shell,prop,salt,slots=FAMILIES[family]
    h=hash32(seed^salt^((rank+1)*0xf13671b3));pick=h&1
    p=list(slots[pick]);p[0]+=(-.072,0,.072)[(h>>7)%3]
    p[0]=round(p[0],6)
    return 'DY_'+shell,'DY_'+prop,p

def document():
    return dict(schema=1,world='Unity X/Y/Z metres; Y positive above physical slab; camera looks from −Z; 6m story slot',
        collisionContract='Art only; sides occupy |X|>5.5, central rear geometry Z>=1.24; no external logos, triggers, floors, lights, animations or resources; do not treat central scenery as a surface or weak seam.',
        families={name:{'shell':'DY_'+s,'prop':'DY_'+p,'salt':f'0x{q:08x}','propsAt':[list(slot) for slot in x]} for name,(s,p,q,x) in FAMILIES.items()},
        pick='h = hash32(seed XOR familySalt XOR ((rank+1)*0xf13671b3)); variant h&1, X offset [-.072,0,.072][(h>>7)%3], no negative scale.',
        hash32='(x^(x>>16))*0x7feb352d; (x^(x>>15))*0x846ca68b; x^x>>16 (uint32)')

def validate():
    bounds={r['name']:r for r in json.loads((S/'DeepJourney-audit.json').read_text())}
    assert len(bounds)==12 and all(row['pivot']==[0,0,0] for row in bounds.values())
    for fam,v in FAMILIES.items():
        r=bounds['DY_'+v[0]]
        assert -6.01<=r['min'][0]<=-5.98 and 5.98<=r['max'][0]<=6.01 and 0<=r['min'][1]<.002 and 5.30<=r['max'][1]<=5.351,(fam,r)
        assert -1.36<=r['min'][2]<=-1.30 and 2.78<=r['max'][2]<=2.861,(fam,r)
    seen={};layouts=set();count=0;least=3;worst=0
    for seed in range(512):
        plan=[]
        for rank,fam in enumerate(FAMILIES):
            shell,prop,pos=positions(seed,fam,rank)
            row=bounds[prop]
            lo=[a+b for a,b in zip(row['min'],pos)];hi=[a+b for a,b in zip(row['max'],pos)]
            assert -5.4<=lo[0]<=hi[0]<=5.4 and 0<=lo[1]<hi[1]<=2 and 1.24<=lo[2]<=hi[2]<=2.65,(fam,lo,hi)
            assert positions(seed,fam,rank)==(shell,prop,pos)
            least=min(least,lo[2]);worst=max(worst,row['tris']+bounds[shell]['tris']);count+=1
            seen.setdefault(fam,set()).add(tuple(pos));plan.append(tuple(pos))
        layouts.add(tuple(plan))
    assert all(len(val)==6 for val in seen.values()),seen
    assert worst<26000 and len(layouts)>480
    return dict(sampleSeeds=512,familyCount=6,uniquePoses={k:len(v) for k,v in seen.items()},
                propChecks=count,distinctJourneys=len(layouts),closestPropZ=round(least,5),
                worstRoomTriangles=worst,totalTriangles=sum(x['tris'] for x in bounds.values()))

if __name__=='__main__':
    assert json.loads((S/'DeepJourney-sockets.json').read_text())==document(),'authored catalog is stale'
    print(json.dumps(validate(),ensure_ascii=False,indent=2));print('PASS stage assets; not a playable terrain or runtime proof')

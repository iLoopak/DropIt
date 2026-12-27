"""Asset-only socket grammar and deterministic test sampler. No Unity runtime side effects."""
from pathlib import Path
import itertools,json

BASE=Path(__file__).resolve().parent
E=2**32-1
FIXTURE={'arrival':'GateArm','maintenance':'CrateCage','overflow':None,'service_run':'GateArm',
         'compactus':None,'intake':'ArchiveTrolley','conservation':None,'dispatch':'ArchiveTrolley'}

# Unity local (x across floor, y above current slab, z away from camera).
# Slot names are semantic, not mesh children and not current game collider IDs.
# Mirrors change X placement only: paint/sign legibility remains intact.

def group(*records):
    seen={};out=[]
    for tag,a,x,y,z in records:
        seen[tag]=seen.get(tag,0)+1
        out.append(dict(id=tag+str(seen[tag]),asset='UG_'+a,pose=[x,y,z],role=tag))
    return out

def fix(key,x):
    return None if FIXTURE[key] is None else dict(id='fixture1',asset='UG_'+FIXTURE[key],pose=[x,0,.03],role='fixtureCandidate')

KIT={
 'garage':{
    'arrival':group(('vehicle','ParkedCompact',-3.44,0,1.93),('frame','Column',-.35,0,2.14),
        ('service','ServiceDoor',3.53,0,2.42),('vent','Vent',-3.18,3.54,2.37),
        ('light','StripLight',-3.65,4.69,2.29),('light','StripLight',3.40,4.70,2.29),
        ('placard','Wayfinding',1.90,3.67,2.39)),
    'maintenance':group(('storage','CrateCage',-3.38,0,1.98),('service','ServiceDoor',.72,0,2.39),
        ('frame','Column',4.98,0,2.14),('overhead','Conduit',-2.42,4.066,2.36),
        ('vent','Vent',3.12,3.82,2.35),('curb','ParkingRail',3.05,0,2.20),
        ('light','StripLight',3.28,4.71,2.28)),
    'overflow':group(('vehicle','ParkedCompact',3.22,0,1.96),('service','ServiceDoor',-3.69,0,2.42),
        ('frame','Column',.31,0,2.21),('storage','CrateCage',-1.54,0,1.81),
        ('vent','Vent',3.14,3.42,2.37),('placard','Wayfinding',-3.37,3.87,2.39),
        ('light','StripLight',3.60,4.78,2.26),('light','StripLight',-3.7,4.77,2.25)),
    'service_run':group(('service','ServiceDoor',-3.31,0,2.44),('storage','CrateCage',3.74,0,2.071),
        ('curb','ParkingRail',0,0,2.15),('overhead','Conduit',0,4.09,2.37),
        ('light','StripLight',-2.65,5.08,2.32),('placard','Wayfinding',2.52,3.39,2.39)),
 },
 'archive':{
    'compactus':group(('shelving','ArchiveBank',-3.14,0,2.02),('service','ArchiveDoor',1.48,0,2.42),
        ('storage','ArchiveTrolley',3.86,0,2.10),('light','StripLight',-3.43,4.71,2.33),
        ('light','StripLight',3.42,4.41,2.28)),
    'intake':group(('service','ArchiveDoor',-4.02,0,2.44),('working','ArchiveDesk',2.49,0,1.95),
        ('storage','ArchiveTrolley',-1.89,0,2.04),('staging','ArchiveBundles',-.13,0,2.141),
        ('vent','Vent',-3.62,3.87,2.37),('light','StripLight',2.46,4.62,2.26)),
    'conservation':group(('working','ArchiveDesk',-3.30,0,1.95),('service','ArchiveDoor',.10,0,2.43),
        ('staging','ArchiveBundles',3.89,0,2.15),('light','StripLight',-3.21,4.39,2.29),
        ('light','StripLight',3.51,4.47,2.28),('vent','Vent',2.51,3.48,2.31)),
    'dispatch':group(('shelving','ArchiveBank',3.55,0,2.06),('service','ArchiveDoor',-3.81,0,2.43),
        ('storage','ArchiveTrolley',-.52,0,2.06),('light','StripLight',-3.41,4.42,2.33),
        ('light','StripLight',3.49,4.59,2.33),('vent','Vent',.0,3.89,2.31)),
 },
}
RARE={
 'compactus':[-.53,0,2.055], 'intake':[4.76,0,2.01],
 'conservation':[2.05,0,2.005], 'dispatch':[1.057,0,2.022],
}
FIX_X={'arrival':1.54,'maintenance':-1.62,'service_run':.84,'intake':-2.0,'dispatch':1.43}


def hash32(x):
    # Match exact unsigned 32-bit implementation in another language.
    x &= E
    x = ((x^(x>>16))*0x7feb352d)&E
    x = ((x^(x>>15))*0x846ca68b)&E
    return x^(x>>16)


def rare_rank(seed, archive_total):
    if archive_total<1 or hash32(seed^0xb4a710c3)%16:return -1
    return hash32(seed^0x40b4040b)%archive_total


def compose(seed, phase, ordinal, archive_total, *, fixture=False, true_weak_x=None):
    if phase not in KIT or ordinal<0 or (phase=='archive' and ordinal>=archive_total):raise ValueError((phase,ordinal,archive_total))
    salt=0x5bb1a11d if phase=='garage' else 0xa2cc4c15
    names=sorted(KIT[phase],key=lambda n:(hash32(seed^salt^sum((i+89)*ord(c) for i,c in enumerate(n))),n))
    key=names[ordinal%len(names)]
    mirror=bool(hash32(seed^salt^((ordinal+1)*0xf13671b3))&1)
    arr=KIT[phase][key]
    result=[dict(id='shell',asset='UG_'+('GarageShell' if phase=='garage' else 'ArchiveShell'),pose=[0,0,0],role='architecture')]
    if fixture and key in FIX_X:arr=[*arr,fix(key,FIX_X[key])]
    rare=phase=='archive' and ordinal==rare_rank(seed,archive_total)
    if rare:arr=[*arr,dict(id='joke',asset='UG_Rare404',pose=RARE[key],role='rareAmbient')]
    for a in arr:
        x,y,z=a['pose'];result.append({**a,'pose':[(-x if mirror else x),y,z]})
    if true_weak_x is not None:
        if abs(true_weak_x)>3:raise ValueError('Weak seam X must stay inside solver aim lane')
        # Never mirror, relocate, spawn on strength alone, or infer a seam from art.
        result.append(dict(id='slabSeam',asset='UG_WeakSeam',pose=[true_weak_x,0,-1.374],role='trueSeamCue'))
    return key,mirror,result


def schema():
    return dict(schema=1, purpose='Asset-only catalog; current Unity generator never instantiates it.',
        units='Unity metres; X across; Y from slab top; camera at -Z; 6 m floors and X +/-6 m outer frame',
        phaseRank='Garage phase ordinal or global archive-only ordinal starting at zero. Never hard-code depth boundary.',
        placement={'bodyLaneZ':'game at Z=0, rear sockets keep >=1.15 m',
            'rendererOnly':True,'nativePhysics':False,
            'mirror':'Multiply positions X by -1 only. Do not change transform scale, mesh winding, orientation or fixture local anchor.',
            'futureFixture':'Recorded candidate, not an actual collider. Instantiate only when the continuing physics plan explicitly owns matching type and X. Keep decorative and fixture stock independent.',
            'trueSeamCue':'Route owns X. Only attach to explicitly designated true weak opening, not merely cracked, solid or closed braced surface. Unbind on fractured slab with same slab slot. Never add force or reward.',
            'fixtureContact':'No physical collision claimed. Compare current Desk 1.15 m/fixture radius to the real model if a future runtime uses it; do not silently reuse the prototype BoxCollider.'},
        selector={'kind':'Sort 4 template names by hash32(seed XOR phaseSalt XOR nameSum); tie-break ordinal name. Choose phase ordinal modulo 4.',
            'decorMirror':'hash32(seed XOR phaseSalt XOR ((ordinal+1)*0xf13671b3)) & 1',
            'phaseSalt':{'garage':'0x5bb1a11d','archive':'0xa2cc4c15'},
            'nameSum':'sum((zeroBasedLetterIndex + 89) * ASCII(character)); wrap uint32',
            'hash32':'x=(x^x>>16)*0x7feb352d; x=(x^x>>15)*0x846ca68b; x^x>>16; all exact uint32'},
        rare={'asset':'UG_Rare404','truth':'art only; no hit reward/pickup/mass/Cr/impulse',
            'chance':'hash32(seed XOR 0xb4a710c3) mod 16 == 0',
            'absoluteArchiveOrdinal':'hash32(seed XOR 0x40b4040b) mod totalArchiveFloors',
            'limitPerRun':1,'socketPerTemplate':RARE},
        kits={tag:{k:{'modules':v,'futureFixture':fix(k,FIX_X.get(k,0)),'rareSocket':RARE.get(k)} for k,v in ms.items()}
            for tag,ms in KIT.items()})


def validate(audit):
    audited={r['name']:r for r in audit}
    assert len(audited)==19
    includes={r['asset'] for tr in KIT.values() for ars in tr.values() for r in ars}
    includes|={'UG_'+n for n in FIXTURE.values() if n}|{'UG_GarageShell','UG_ArchiveShell','UG_Rare404','UG_WeakSeam'}
    assert includes==set(audited),(includes^set(audited))
    def bounds(p):
        q=audited[p['asset']]
        return tuple(tuple(round(v+a-b,6) for v,a,b in zip(q[k],p['pose'],q['pivot'])) for k in ('min','max'))
    samples=pairs=rare_seeds=fixtures=cues=0; observed=set(); per_recipe={}
    proof_keys=set()
    for seed in range(768):
        rare_count=0
        for phase,n in (('garage',8),('archive',12)):
            last=None
            for i in range(n):
                cue=(i%3)==1
                key,mirror,placed=compose(seed,phase,i,12,fixture=(i%2)==0,true_weak_x=-1.87 if cue else None)
                assert key!=last and compose(seed,phase,i,12,fixture=(i%2)==0,true_weak_x=-1.87 if cue else None)==(key,mirror,placed)
                assert len(set(m['id'] for m in placed))==len(placed)
                last=key
                observed.add((phase,key,mirror)); samples+=1
                active=[]
                for r in placed:
                    assert r['asset'] in audited
                    b,c=bounds(r)
                    role=r['role']
                    if role=='architecture':
                        assert b[0]>=-6.005 and c[0]<=6.005 and (-.001<=b[1]<.002) and (5.349<=c[1]<=5.351)
                        assert b[2]>=-1.355 and c[2]<=2.851
                        continue
                    if role=='trueSeamCue':
                        assert cue and r['pose'][0]==-1.87 and -0.65<=b[1]<c[1]<0 and c[2]<-1.347
                        cues+=1
                    elif role=='fixtureCandidate':
                        assert i%2==0 and 1.02<c[1]<1.24 and b[2]<0<c[2] and -3.4<b[0]<c[0]<3.4
                        fixtures+=1
                    else:
                        assert -5.60<=b[0]<c[0]<=5.60 and 1.15<=b[2]<c[2]<=2.61, (phase,key,r['id'],b,c)
                        assert -.001<=b[1]<c[1]<=5.35, (key,r['id'], b,c)
                        if role=='rareAmbient':rare_count+=1
                        if role in {'vehicle','frame','service','storage','working','staging','shelving','curb','rareAmbient'}:
                            assert abs(b[1])<.001, (key,r['id'],b,c)
                    for prev,a,z in active:
                        if any(c[d]<=a[d]-.005 or b[d]>=z[d]+.005 for d in (0,1,2)):pass
                        else: raise AssertionError(('AABB overlap',phase,key,mirror,r['id'],prev,b,c,a,z))
                        pairs+=1
                    active.append((r['id'],b,c))
                per_recipe[phase+'/'+key]=max(per_recipe.get(phase+'/'+key,0),len(placed))
                proof_keys.add((phase,key,mirror,cue, i%2==0,any(a['role']=='rareAmbient' for a in placed)))
        assert rare_count== (1 if rare_rank(seed,12)>=0 else 0)
        rare_seeds+=rare_count
    assert len(observed)==16 and 25<rare_seeds<80
    return dict(seeds=768,layouts=samples,pairs=pairs,observableStylesAndMirrors=len(observed), fixtureCandidatePlans=fixtures,
        safeTrueCuePlans=cues,rareSingleCrates=rare_seeds,possibleCasesSeen=len(proof_keys),
        peakModulesIncludingShellCueAndFutureFixture=per_recipe)

if __name__=='__main__':
    recipe=BASE/'BelowDeck-sockets.json'; s=json.dumps(schema(),ensure_ascii=False,indent=2)+'\n'
    import sys
    if '--emit' in sys.argv:recipe.write_text(s)
    else:
        assert recipe.read_text()==s,'Generated placement data is stale'
        d=validate(json.loads((BASE/'BelowDeck-audit.json').read_text()))
        print(json.dumps(d,indent=2)); print('PASS BelowDeck: structural counts, exact deterministic pose, AABB separation, low-frequency single-run Easter egg. Art-only.')

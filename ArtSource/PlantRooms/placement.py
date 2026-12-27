"""Portable dry rig audit against real new FBX + shared BelowDeck bounds."""
from pathlib import Path
from itertools import combinations
import hashlib,json,sys
S=Path(__file__).resolve().parent
E=2**32-1
SHARED=('UG_ServiceDoor','UG_StripLight','UG_Vent')
PHASES={
 'server':(0xf171b43b,'PT_ServerShell',{
  'aisle':[
   ('rackL','PT_ServerCabinet',-3.89,0,2.025),('rackM','PT_ServerCabinet',-2.53,0,2.025),('rackR','PT_ServerCabinet',-1.11,0,2.025),
   ('door','UG_ServiceDoor',.97,0,2.43),('cooling','PT_Cooler',3.65,0,2.020),('tray','PT_CableTray',-2.43,4.27,2.245),
   ('lum1','UG_StripLight',3.39,4.56,2.28),('vent','UG_Vent',3.54,3.38,2.35)],
  'crossconnect':[
   ('patch','PT_PatchCabinet',-3.87,0,2.024),('rack','PT_ServerCabinet',-2.09,0,2.027),
   ('console','PT_OperationsDesk',1.45,0,2.02),('monitor','PT_ServicePanel',4.31,2.19,2.28),
   ('tray','PT_CableTray',-2.48,4.28,2.245),('lum','UG_StripLight',2.66,4.59,2.28),('duct','PT_ServiceDuct',3.61,3.29,2.245)],
  'coolpower':[
   ('coolL','PT_Cooler',-3.78,0,2.02),('coolR','PT_Cooler',-1.87,0,2.02),('rack','PT_PatchCabinet',1.82,0,2.026),
   ('door','UG_ServiceDoor',4.21,0,2.43),('vent','UG_Vent',-2.77,3.21,2.35),('tray','PT_CableTray',.02,4.49,2.22),
   ('lum','UG_StripLight',-3.64,5.035,2.27)],
  'console':[
   ('desk','PT_OperationsDesk',-2.67,0,2.02),('patch','PT_PatchCabinet',.21,0,2.022),('cooling','PT_Cooler',3.53,0,2.02),
   ('panel','PT_ServicePanel',-4.83,2.37,2.30),('duct','PT_ServiceDuct',2.49,3.95,2.245),('lum','UG_StripLight',-3.46,4.51,2.29)],
 }),
 'maintenance':(0x71aa273d,'PT_PlantShell',{
  'pressure':[
   ('pump','PT_PumpSkid',-3.31,0,2.015),('tank','PT_HeatTank',2.57,0,2.030),('cart','PT_ServiceCart',4.66,0,2.06),
   ('door','UG_ServiceDoor',.22,0,2.43),('plumbing','PT_ValveRail',-2.76,3.42,2.305),('lum','UG_StripLight',2.97,4.58,2.28)],
  'workshop':[
   ('bench','PT_ToolBench',-3.62,0,2.007),('locker','PT_ToolLocker',-1.69,0,2.047),('cart','PT_ServiceCart',1.21,0,2.06),
   ('panel','PT_ServicePanel',-3.45,2.36,2.28),('door','UG_ServiceDoor',3.83,0,2.43),
   ('plumbing','PT_ValveRail',1.54,4.09,2.305),('lum','UG_StripLight',-3.56,4.69,2.28)],
  'thermal':[
   ('tank','PT_HeatTank',-3.49,0,2.030),('pump','PT_PumpSkid',1.01,0,2.014),('locker','PT_ToolLocker',4.35,0,2.047),
   ('plumbing','PT_ValveRail',-2.68,3.50,2.305),('duct','PT_ServiceDuct',2.94,4.03,2.245),
   ('lumA','UG_StripLight',-3.38,4.67,2.28),('lumB','UG_StripLight',3.52,4.80,2.28)],
  'repair':[
   ('desk','PT_ToolBench',3.73,0,2.009),('cart','PT_ServiceCart',-1.24,0,2.045),('tank','PT_HeatTank',.84,0,2.022),
   ('door','UG_ServiceDoor',-3.62,0,2.43),('panel','PT_ServicePanel',3.37,2.58,2.28),
   ('duct','PT_ServiceDuct',-2.92,3.93,2.245),('lum','UG_StripLight',3.58,4.64,2.28)],
 })
}
ROLES={'door':'access','vent':'wall','duct':'wall','tray':'overhead','monitor':'wall','panel':'wall','plumbing':'wall'}
RESERVED={'aisle':-1.44,'crossconnect':1.32,'coolpower':-1.57,'console':1.40,
          'pressure':-1.31,'workshop':1.62,'thermal':-1.68,'repair':1.53}


def h32(x):
    x&=E; x=((x^(x>>16))*0x7feb352d)&E; x=((x^(x>>15))*0x846ca68b)&E
    return x^(x>>16)


def name_score(s):return sum((a+89)*ord(c) for a,c in enumerate(s))


def mount(key,mesh,x,y,z):
    role=ROLES.get(key,'light' if key.startswith('lum') else 'grounded')
    return dict(id=key,asset=mesh,xyz=[x,y,z],role=role)


def compose(seed,family,ordinal):
    salt,shell,slots=PHASES[family]
    if ordinal<0:raise ValueError(ordinal)
    styles=sorted(slots,key=lambda x:(h32(seed^salt^name_score(x)),x))
    style=styles[ordinal%len(styles)]
    mirror=bool(h32(seed^salt^((ordinal+1)*0xf13671b3))&1)
    dir=-1 if mirror else 1
    p=[mount(*[key,mesh,x*dir,y,z]) for key,mesh,x,y,z in slots[style]]
    p.insert(0,dict(id='shell',asset=shell,xyz=[0,0,0],role='architecture'))
    x=RESERVED[style]*dir
    # Pure data stand-off: no object, colour, marker, spawn, physics or role in the current Fall.
    sockets=[dict(id='future-clear-volume',centre=[x,1.90,0],half=[.47,.60,.78],
                  owner='future-physical-generator',enabled=False)]
    return style,mirror,p,sockets


def document():
    return dict(schema=1,world='Unity X/Y/Z metres; Y positive above slab; camera looks from −Z; six metre storeys',
        use='STUDY ONLY, no scene binding or current gameplay, no collision. The blank mechanic reserve is not a pickup.',
        sharedSource={'art':'Game/Assets/DropIt/Art/BelowDeck/BelowDeck.fbx','assets':list(SHARED),
                      'policy':'Bind these from existing original art, do not export cloned or forked assets'},
        selector={'sort':'hash32(seed XOR phaseSalt XOR ordinal char sum) with ordinal name tie-break; family storey modulo 4',
                  'key':'sum((zero-based index + 89) * ASCII(character)); wrap uint32',
                  'hash32':'(x^(x>>16))*0x7feb352d; (x^(x>>15))*0x846ca68b; x^x>>16 (uint32)',
                  'mirror':'hash32(seed XOR phaseSalt XOR (ordinal+1)*0xf13671b3) & 1; mirror X positions only'},
        families={name:{'salt':hex(salt),'shell':shell,'layouts':{key:{'placed':[mount(*v) for v in rows],
                   'reservedEmptyX':RESERVED[key]} for key,rows in slots.items()}} for name,(salt,shell,slots) in PHASES.items()})


def disjoint(a,b,epsilon=.004):return any(a[1][k]<=b[0][k]-epsilon or a[0][k]>=b[1][k]+epsilon for k in range(3))

def validate(new, shared):
    a={row['name']:row for row in new}
    assert len(a)==15 and all(row['pivot']==[0,0,0] for row in new)
    b={row['name']:row for row in shared if row['name'] in SHARED};assert len(b)==len(SHARED)
    assert not(set(a)&set(b))
    all_m={**a,**b}
    def bnd(p):
        r=all_m[p['asset']];o=p['xyz']
        return tuple(tuple(round(i+j,7) for i,j in zip(r[k],o)) for k in ('min','max'))
    count=poses=reservations=pairs=0; observed=set();seqs=set();peak=0; cheapest=10**8
    min_z=10
    for seed in range(512):
        replay=[]
        for phase in PHASES:
            last=None
            for i in range(12):
                k,m,placed,sockets=compose(seed,phase,i)
                assert compose(seed,phase,i)==(k,m,placed,sockets) and k!=last
                count+=1;poses+=len(placed);last=k;observed.add((phase,k,m));replay.append((phase,k,m))
                assert len(set(q['id'] for q in placed))==len(placed)<=9
                tri=sum(all_m[r['asset']]['tris'] for r in placed)
                peak=max(peak,tri);cheapest=min(cheapest,tri)
                valid=[]
                for r in placed:
                    lo,hi=bnd(r)
                    if r['role']=='architecture':
                        assert -.001<=lo[1]<.002 and 5.34<hi[1]<5.36 and abs(lo[0])<6.007 and abs(hi[0])<6.007,(k,r,lo,hi)
                        assert -1.356<=lo[2] and hi[2]<=2.851
                        continue
                    assert -5.69<=lo[0]<=hi[0]<=5.69 and 1.15<=lo[2]<=hi[2]<=2.61,(k,r['id'],lo,hi)
                    assert -.001<=lo[1]<hi[1]<=5.35,(k,r['id'],lo,hi)
                    if r['role'] in {'grounded','access'}:assert abs(lo[1])<.001,(k,r['id'],lo,hi)
                    min_z=min(min_z,lo[2]);valid.append((r['id'],(lo,hi)))
                for (n,x),(m1,y) in combinations(valid,2):
                    assert disjoint(x,y),('slot overlap',k,n,m1,x,y)
                    pairs+=1
                for item in sockets:
                    assert not item['enabled'] and item['centre'][2]==0
                    i0,i1=[tuple(u+d*v for u,v in zip(item['centre'],item['half'])) for d in (-1,1)]
                    assert -3<i0[0]<i1[0]<3 and .3<i0[1]<i1[1]<3.0 and abs(i0[2])<1.0 and .70<i1[2]<1.0
                    for n,t in valid:assert disjoint((i0,i1),t,.20),(k,n,i0,i1,t)
                    reservations+=1
        seqs.add(json.dumps(replay,separators=(',',':')))
    assert len(observed)==16 and len(seqs)>493 and min_z>=1.15
    assert peak<41750,peak
    return dict(sampleSeeds=512,layoutPlans=count,proofPoses=poses,disjointPairs=pairs,
        testedReservedVolumes=reservations,minimumDecorationDepthMetres=min_z,distinctTemplateAndMirror=len(observed),
        distinct24RoomSequences=len(seqs),minLayoutTriangles=cheapest,maxLayoutTriangles=peak)

if __name__=='__main__':
    out=S/'PlantRooms-sockets.json'; text=json.dumps(document(),ensure_ascii=False,indent=2)+'\n'
    if '--emit' in sys.argv:out.write_text(text)
    else:
        assert text==out.read_text(),'manifest is stale'
        d=validate(json.loads((S/'PlantRooms-audit.json').read_text()),json.loads((S.parent/'BelowDeck/BelowDeck-audit.json').read_text()))
        print(json.dumps(d,indent=2));print('PASS technical floors: exact mesh bounds, authored shared props and empty mechanic reserves; no runtime usage.')

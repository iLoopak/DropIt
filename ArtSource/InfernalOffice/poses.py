"""Exact stable transform data for the non-playable view through the late-Deep window."""
from pathlib import Path
import json
S=Path(__file__).resolve().parent
F=[
 ('IF_Alcove',(4.036,.608,1.674),(1,1,1)),
 ('UG_ArchiveBank',(2.986,.767,1.670),(.265,.316,.240)),
 ('UG_ArchiveDesk',(3.982,.767,1.527),(.405,.414,.223)),
 ('UG_ArchiveTrolley',(4.984,.767,1.647),(.480,.430,.257)),
 ('IF_Clerk',(4.106,1.216,1.775),(1,1,.350)),
 ('IF_Ticket',(4.934,1.673,1.654),(1,1,1)),
 ('IF_Strip',(4.078,2.250,1.520),(1,1,1)),
]
FREE=[2.27,.55,1.24,5.86,2.34,1.89]
SOURCE='Game/Assets/DropIt/Art/InfernalOffice/InfernalOffice.fbx'
OLD='Game/Assets/DropIt/Art/BelowDeck/BelowDeck.fbx'
DEEP='Game/Assets/DropIt/Art/DeepJourney/DeepJourney.fbx'

def document():
    return dict(schema=1,id='infernal-office-peek',mount='One late Deep bay immediately before Mantle; one local back office display per layout.',
        noCollision=True,playableBranch=False,layoutTool='Repeat exact same slot and coordinates per seed; no random hidden force or acquisition.',
        units='Unity scene-local X/Y/Z metres. Stage zero at top of real slab; stage does not open a route; use positive Sx/Sy/Sz, no reflection.',
        fixtureKind='inert side diorama; no door collider, no gear, no currency, no dialogue trigger',
        openingBounds=FREE,usesOriginalAssets=[SOURCE,OLD,DEEP],
        otherMounts={'DY_FossilRib':{'moveToVerifiedLeftAlternative':[-1.3,0,1.854]}},
        assets=[{'mesh':n,'xyz':list(pos),'scale':list(scale),'assetPack':'InfernalOffice' if n.startswith('IF_') else 'BelowDeck'} for n,pos,scale in F])

def model_bounds(audit):
    return {n['name']:n for n in json.loads(audit.read_text())}

def moved(lo,hi,p,s):
    return tuple(x+t*b for x,t,b in zip(p,s,lo)),tuple(x+t*b for x,t,b in zip(p,s,hi))

def disjoint(a,b,epsilon=0):
    return any(a[1][k]<=b[0][k]-epsilon or a[0][k]>=b[1][k]+epsilon for k in range(3))

def validate():
    original=model_bounds(S.parent/'BelowDeck/BelowDeck-audit.json')
    ours=model_bounds(S/'InfernalOffice-audit.json')
    assert len(ours)==4 and all(k['pivot']==[0,0,0] for k in ours.values())
    libs={**original,**ours}
    seen={};tri=0
    for n,p,s in F:
        m=libs[n];pair=moved(m['min'],m['max'],p,s);tri+=m['tris']
        lo,hi=pair
        assert all(q<=v+1e-6 for q,v in zip(FREE[:3],lo)) and all(q>=v-1e-6 for q,v in zip(FREE[3:],hi)),(n,lo,hi)
        seen[n]=pair
    # The window frame encloses the set by design. No two actual actors or backdrops have to go through each other.
    rest=list(seen)[1:]
    overlap=[]
    for i,n in enumerate(rest):
        for q in rest[i+1:]:
            if disjoint(seen[n],seen[q],.004):continue
            overlap.append((n,q,seen[n],seen[q]))
    assert not overlap,overlap
    return dict(originalParts=4,reusedBelowDeckParts=3,liveContactSurfaces=0,layerCeiling=2.34,
        mostForward=min(x[0][2] for x in seen.values()),trianglesWithOriginals=tri,poses=seen)

if __name__=='__main__':
    assert json.loads((S/'InfernalOffice-sockets.json').read_text())==document(),'authored catalog is stale'
    print(json.dumps(validate(),ensure_ascii=False,indent=2))

"""Local mounting policy and measurement constants, not runtime wiring."""
from pathlib import Path
import json
S=Path(__file__).resolve().parent
REPO=S.parent.parent
OPEN=(2.27,.55,1.24,5.86,2.34,1.89)
F=(
    ('IFR_AshGate',(3.987,.574,1.580)),
    ('IFR_ReturnBank',(3.113,.885,1.623)),
    ('IFR_Window666',(4.688,1.070,1.535)),
)
CLERK=('IF_Clerk',(4.106,1.216,1.775),(1,1,.350))
FOSSIL=('DY_FossilRib',(-1.3,0,1.854),(1,1,1))
SOURCE='20d1005bbec9b354d07fd39375361225e799e588'

def manifest():
    stock=json.loads((S.parent/'InfernalOffice/InfernalOffice-sockets.json').read_text())
    assert tuple(stock['openingBounds'])==OPEN
    assert any((s['mesh'],tuple(s['xyz']),tuple(s['scale']))==CLERK for s in stock['assets'])
    assert tuple(stock['otherMounts']['DY_FossilRib']['moveToVerifiedLeftAlternative'])==FOSSIL[1]
    return dict(schema=1,id='infernal-docket',witnessBase=SOURCE,state='art candidate; opt-in mount proposed, no beta switch implemented',
                mountRule='Replace only the last Deep chamber’s stock infernal alcove. Do not mount across other Deep floors.',
                originalFloor=dict(phase='Deep',position='Last',keepShell='DY_Fossil',keepLeftFossil='DY_FossilRib',
                    keepClerk='IF_Clerk',remove=[p['mesh'] for p in stock['assets'] if p['mesh']!='IF_Clerk']),
                axes='Unity scene-local X/Y/Z metres; Y=0 at real slab top; camera sees from negative Z; unit positive scale',
                openingBounds=OPEN,physics='none: decoration, no collider, pickup, surface, hazard, credit, branch, trigger or RNG',
                maxLiveMounts=12,retained=[dict(mesh=n,xyz=p,scale=s) for n,p,s in (CLERK,FOSSIL)],
                parts=[dict(mesh=n,xyz=p,scale=(1,1,1)) for n,p in F],
                cosmeticEmissions='See palette.json. Emission only on the small solid insert materials, not on the rock or route.')

if __name__=='__main__':print(json.dumps(manifest(),indent=2,ensure_ascii=False))

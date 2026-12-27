#!/usr/bin/env python3
"""Verify the display-only mass amendment against its actual public parent."""
import hashlib
import json
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parents[1]
tree = json.loads((root / 'Design/WorkshopTree.nodes.json').read_text())
manifest = json.loads((root / 'Design/WorkshopMass.scenario.json').read_text())
base = subprocess.check_output(['git', 'show', manifest['baseGit'] + ':Design/WorkshopTree.nodes.json'], cwd=root)
assert hashlib.sha256(base).hexdigest() == manifest['parentProjectionSha256'] == tree['designDelta']['parentProjectionSha256']
old = json.loads(base)
nodes = {n['id']:n for n in tree['nodes']}
before = {n['id']:n for n in old['nodes']}
old_ids = {n['id'] for n in manifest['parkedNotCancelled']['nodes']}
ids = manifest['inventory']['newIds']
assert set(before) - set(nodes) == old_ids and set(nodes) - set(before) == set(ids)
assert all(before[n['id']]==n for n in manifest['parkedNotCancelled']['nodes'])
assert len(set(nodes)&set(before)) == 47 and len(nodes) == 50
assert [n['id'] for k,n in nodes.items() if k in before and n != before[k]] == ['read.combo']
assert nodes['read.combo']['allOf']==['read.target','read.overlap'] and not nodes['read.combo']['anyOf']
assert all(nid not in old_ids for n in nodes.values() for nid in n['allOf']+n['anyOf'])
assert all(f['id']=='strike' or f==b for f,b in zip(tree['branches'],old['branches']))
branch = next(b for b in tree['branches'] if b['id']=='strike')
prior = next(b for b in old['branches'] if b['id']=='strike')
assert branch['label'] == 'Průraz' and branch['entry'] == prior['entry']
assert branch['subbranches'][0] == prior['subbranches'][0] and branch['subbranches'][2] == prior['subbranches'][2]
assert branch['subbranches'][1] == {'id':'mass','label':'Stálá hmotnost','nodes':ids}
assert [t['tierIndex'] for t in manifest['tiers']]==[1,2,3]
assert manifest['slot']['defaultStage']=='washer.mass.stock' and not manifest['slot']['stackTiersWithinSlot']
assert manifest['slot']['canReturnToStockWithoutRepaying'] and not manifest['slot']['abilityCharge']
assert all(t['priceCr'] is t['liveMassFactor'] is t['liveSideResponse'] is None for t in manifest['tiers'])
assert [t['stageId'] for t in manifest['tiers']]==['washer.mass.sock_load','washer.mass.cast_frame','washer.mass.side_ballast']
assert 'stříbrnou páskou' in manifest['tiers'][1]['artBrief'] and 'stříbrnou páskou' in manifest['tiers'][2]['artBrief']
for i,t in enumerate(manifest['tiers']):
    n=nodes[t['nodeId']]
    assert n['zone']==t['zone'] and t['previousNodeId']==(None if not i else ids[i-1])
    assert n['allOf']==([] if not i else [ids[i-1]]) and n['anyOf']==[]
assert [nodes[id]['zone'] for id in ids]==['bench','upper','ground']
print('PASS: b986e37 -> 50 entries; 47 stable IDs / one repaired edge; honest optional stages, reversible stock, no tuned live effect or price.')

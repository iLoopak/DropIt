"""Re-author the upper-floor breakaway art and verify material IDs at source."""
from pathlib import Path
import json,re,sys,uuid

import bpy

src=Path(__file__).resolve().parent
repo=src.parents[1]
art=repo/'Game/Assets/DropIt/Art'
out=art/'BreakUpper'
sys.path[:0]=[str(src),str(src.parent/'Wave07Apartment')]
sys.dont_write_bytecode=True
from meshkit import group_export,linear
from models import author

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
out.mkdir(parents=True,exist_ok=True)
mats={};swatches={}
for source in ('Wave07Bistro','Wave07Apartment'):
    for row in json.loads((art/source/'palette.json').read_text())['materials']:
        swatches[row['name']]=row
for row in swatches.values():
    name,h,s,m=(row[x] for x in ('name','hex','smoothness','metallic'))
    node=bpy.data.materials.new(name)
    node.use_nodes=True
    node.diffuse_color=linear(h)
    node.metallic=m
    node.roughness=1-s
    shader=node.node_tree.nodes.get('Principled BSDF').inputs
    shader['Base Color'].default_value=linear(h)
    shader['Roughness'].default_value=1-s
    shader['Metallic'].default_value=m
    mats[name]=node

used=set()
files=[]
for name,parts in author():
    # Keep every fragment's material list an ordered subset of the full
    # mesh's palette, while skipping unused slots that FBX would discard.
    order=list(dict.fromkeys(parts[0].m))
    def make(part):
        node=part.final(mats)
        mesh=node.data
        face_ids=[mesh.materials[f.material_index].name for f in mesh.polygons]
        names=[m for m in order if m in part.m]
        mesh.materials.clear()
        for m in names:
            mesh.materials.append(mats[m])
        idx={m:i for i,m in enumerate(names)}
        for f,m in zip(mesh.polygons,face_ids):f.material_index=idx[m]
        return node
    objects=[make(p) for p in parts]
    used.update(order)
    group_export(name,objects,out,src)
    for o in objects[1:]:
        o.hide_set(True)
        o.hide_render=True
    bpy.data.collections[name].hide_viewport=name!='BB_Bistro'
    bpy.data.collections[name].hide_render=name!='BB_Bistro'
    files.append(out/(name+'.fbx'))

# Reference palette documents the exact existing swatches; do not generate
# or separately remap new paints for those eight moving objects.
(out/'palette-reference.json').write_text(json.dumps({'materials':[row for name,row in swatches.items() if name in used]},indent=2)+'\n')
files.append(out/'palette-reference.json')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'BreakUpper.blend'),compress=True)

def write_meta(dest,template,key):
    s=template.read_text()
    uid=uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/iLoopak/DropIt/break-upper-v1/'+key).hex
    s,n=re.subn(r'^guid: [0-9a-f]{32}$','guid: '+uid,s,flags=re.M)
    assert n==1
    if key.endswith('.fbx'):
        s,n=re.subn(r'^(    preserveHierarchy:) 0$',r'\1 1',s,flags=re.M)
        assert n==1
    dest.write_text('\n'.join(q.rstrip() for q in s.splitlines())+'\n')
stock=art/'BelowDeck'
write_meta(out.with_suffix('.meta'),stock.with_suffix('.meta'),'BreakUpper')
for target in files:
    meta=stock/('BelowDeck.fbx.meta' if target.suffix=='.fbx' else 'palette.json.meta')
    write_meta(target.with_name(target.name+'.meta'),meta,target.name)

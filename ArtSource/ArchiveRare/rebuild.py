"""Re-author the rare skin from its local original mesh and the stock archive palette."""
import json, re, sys, uuid
from pathlib import Path

import bpy

src = Path(__file__).resolve().parent
repo = src.parents[1]
art = repo / 'Game/Assets/DropIt/Art'
out = art / 'ArchiveRare'
sys.dont_write_bytecode = True
sys.path[:0] = [str(src), str(src.parent / 'BelowDeck'), str(src.parent / 'Wave07Apartment')]
from meshkit import group_export, linear
from model import evidence

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system = 'METRIC'
bpy.context.scene.unit_settings.scale_length = 1
bpy.context.preferences.filepaths.save_version = 0
out.mkdir(parents=True, exist_ok=True)
new = [dict(name=name, hex=color, smoothness=s, metallic=0) for name, color, s in (
    ('ARSockHeel', '#9F3048', .22), ('ARSockThread', '#F0CDB5', .19), ('ARSockRed', '#CA3846', .22))]
part = evidence()
stock = json.loads((art / 'BelowDeck/palette.json').read_text())['materials']
mats = {}
for row in stock + new:
    name, color, s, m = (row[k] for k in ('name', 'hex', 'smoothness', 'metallic'))
    if name not in part.m:
        continue
    a = bpy.data.materials.new(name)
    a.use_nodes = True
    a.diffuse_color, a.metallic, a.roughness = linear(color), m, 1-s
    shader = a.node_tree.nodes.get('Principled BSDF').inputs
    shader['Base Color'].default_value = linear(color)
    shader['Roughness'].default_value = 1-s
    shader['Metallic'].default_value = m
    mats[name] = a
group_export('ArchiveRare', [part.final(mats)], out, src)
(out / 'palette.json').write_text(json.dumps({'materials':new}, indent=2) + '\n')
bpy.ops.wm.save_as_mainfile(filepath=str(src / 'ArchiveRare.blend'), compress=True)

# Keep the named renderer when Unity ingests a single-object FBX. Its axis,
# importer and material contract otherwise follow the stock module.
for dest, source in (
    (out.with_suffix('.meta'), art / 'BelowDeck.meta'),
    (out / 'ArchiveRare.fbx.meta', art / 'BelowDeck/BelowDeck.fbx.meta'),
    (out / 'palette.json.meta', art / 'BelowDeck/palette.json.meta'),
):
    contents = source.read_text()
    uid = uuid.uuid5(uuid.NAMESPACE_URL, 'https://github.com/iLoopak/DropIt/archive-rare-v1/' + dest.name).hex
    contents, n = re.subn(r'^guid: [0-9a-f]{32}$', 'guid: ' + uid, contents, flags=re.M)
    assert n == 1
    if dest.name.endswith('.fbx.meta'):
        contents, n = re.subn(r'^(    preserveHierarchy:) 0$', r'\1 1', contents, flags=re.M)
        assert n == 1
    dest.write_text('\n'.join(line.rstrip() for line in contents.splitlines()) + '\n')

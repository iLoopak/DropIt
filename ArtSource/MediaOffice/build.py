"""Generate Blender source and re-export the authored MediaOffice collections."""
from pathlib import Path
import sys
import bpy
import json
from uuid import uuid5,NAMESPACE_URL
import re
SRC=Path(__file__).resolve().parent
OLD=SRC.parent/'Wave07Office'
ROOT=SRC.parent.parent
ART=ROOT/'Game/Assets/DropIt/Art/MediaOffice'
NAMES=('BoardLink','MediaEdit','TelepresenceWall','ConferenceCart','EditConsole','ReelRack')
sys.dont_write_bytecode=True
sys.path[:0]=[str(SRC),str(OLD)]
import geometry
import components
import rooms

# Tailored but restrained; wall and arm materials don't compete with the washer orange.
geometry.prefix='AvRoom'
geometry.PALETTE={
    'Ink':('#202C3C',.24,.04), 'Ocean':('#314A60',.23,.02),
    'Blue':('#647D95',.27,.02), 'Steel':('#9CB3B2',.40,.26),
    'Mint':('#92BEAB',.22,.00), 'Wash':('#CEDBAE',.28,.00),
    'Pine':('#34675F',.26,.00), 'Teal':('#609C89',.26,.01),
    'Leaf':('#A5AA5B',.24,.02), 'Clay':('#AA6653',.31,.00),
    'Honey':('#C8A266',.34,.14), 'Ash':('#CC9D73',.24,.01),
    'OakTint':('#AD856C',.28,.00), 'Oat':('#DCCDB1',.24,.00),
    'Milk':('#F0E7CD',.29,.00), 'Mist':('#9EBCCE',.22,.01),
    'Walnut':('#75564D',.26,.02), 'Fog':('#9CA5B4',.24,.00),
    'Dusk':('#4B465A',.25,.04), 'Lime':('#CEC4AD',.20,.00),
    'Glass':('#293C4A',.41,.03),
}
from export import export

# A renderer costs a submesh per slot; merge quiet detail swatches by model.
DETAIL_GROUPS={
    'Media_Screen':{'Walnut':'Ink','Glass':'Ink','Fog':'Mist','Ash':'Oat',
                    'Leaf':'Mint','Blue':'Mist','Wash':'Mint'},
    'Media_Camera':{'Dusk':'Ink','Glass':'Ocean','Blue':'Mist'},
    'Media_Console':{'Glass':'Ink','Leaf':'Mint','Blue':'Ocean'},
    'Office_Cabinet':{'Wash':'Oat'},
}

def meta(path,source,preserve_root=False):
    slug='https://github.com/iLoopak/DropIt/blob/main/'+path.relative_to(ROOT).as_posix()
    contents=source.read_text()
    contents=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+uuid5(NAMESPACE_URL,slug).hex,contents,flags=re.M)
    # No automatic collision or camera/light/animation imports. Keep the approved axes and normals preset.
    for k in ('importAnimation','importCameras','importLights','importPhysicalCameras','importBlendShapes'):
        contents=re.sub(r'^(\s*'+k+r': )1$',r'\g<1>0',contents,flags=re.M)
    if preserve_root:
        contents=contents.replace('preserveHierarchy: 0','preserveHierarchy: 1')
    path.write_text(contents)

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.unit_settings.system='METRIC'
    s.unit_settings.scale_length=1
    bpy.context.preferences.filepaths.save_version=0
    ART.mkdir(parents=True,exist_ok=True)
    geometry.materials()
    catalog={
        'BoardLink':rooms.board_link, 'MediaEdit':rooms.media_edit,
        'TelepresenceWall':components.screen, 'ConferenceCart':components.camera,
        'EditConsole':components.editor, 'ReelRack':components.rack,
    }
    for name in NAMES:
        collection=bpy.data.collections.new(name)
        s.collection.children.link(collection)
        recipe=catalog[name]()
        parts=recipe if isinstance(recipe,list) else [recipe]
        for part in parts:
            merge=DETAIL_GROUPS.get(part.slot,{})
            part.paint=[merge.get(c,c) for c in part.paint]
            part.mesh(collection)
        bpy.context.view_layer.update()
        export(name,ART,src=SRC)
    used={m.name for o in s.objects if o.type=='MESH' for m in o.data.materials}
    (ART/'palette.json').write_text(json.dumps({'materials':[
        dict(name=geometry.prefix+k,hex=h,smoothness=sm,metallic=m)
        for k,(h,sm,m) in geometry.PALETTE.items() if geometry.prefix+k in used]},indent=2)+'\n')
    old_art=ART.parent/'Wave07Office'
    meta(ART.with_suffix('.meta'),old_art.with_suffix('.meta'))
    meta(ART/'palette.json.meta',old_art/'palette.json.meta')
    for name in NAMES:
        meta(ART/(name+'.fbx.meta'),old_art/'Workbench.fbx.meta',preserve_root=name not in NAMES[:2])
        for o in bpy.data.collections[name].objects:o.hide_set(name!='BoardLink')
    for area in bpy.context.screen.areas:
        if area.type!='VIEW_3D':continue
        sp=area.spaces.active
        sp.overlay.show_overlays=False
        sp.shading.type='SOLID'
        sp.shading.color_type='MATERIAL'
        sp.shading.show_cavity=True
        reg=sp.region_3d
        reg.view_perspective='ORTHO'
        reg.view_location=(0,.7,2.6)
        reg.view_distance=9.9
        reg.view_rotation=(geometry.rot(9)@geometry.rot(86,'X')).to_quaternion()
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'MediaOffice.blend'),compress=True)

if __name__=='__main__':
    main()

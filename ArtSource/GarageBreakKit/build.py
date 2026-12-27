"""Make the independent GarageBreakKit source scene and passive FBX objects."""
from pathlib import Path
import bpy
import sys
import re
import json
from uuid import uuid5,NAMESPACE_URL
SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
ART=BASE/'Game/Assets/DropIt/Art/GarageBreakKit'
sys.dont_write_bytecode=True
sys.path[:0]=[str(SRC),str(SRC.parent/'Wave07Office')]
import geometry
import models
from export import export

geometry.prefix='GSB'
geometry.PALETTE={
    'Petrol':('#46848B',.29,.04),'PetrolShade':('#355E65',.25,.04),
    'Graphite':('#34444B',.22,.04),'Oil':('#292F35',.14,.02),
    'Ink':('#1E2A2F',.26,.04),'Steel':('#A5B6B7',.38,.29),
    'Ochre':('#CB9D54',.31,.07),'Ash':('#D7BE8F',.32,.08),
    'Fracture':('#63767A',.28,.19),
}
def meta(path,source,model=False):
    contents=source.read_text()
    slug='https://github.com/iLoopak/DropIt/blob/main/'+path.relative_to(BASE).as_posix()
    contents=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+uuid5(NAMESPACE_URL,slug).hex,contents,flags=re.M)
    if model:
        for k in ('importAnimation','importCameras','importLights','importPhysicalCameras',
                  'importBlendShapes','addColliders','bakeAxisConversion'):
            contents=re.sub(r'^(\s*'+k+r': )1$',r'\g<1>0',contents,flags=re.M)
        contents=contents.replace('preserveHierarchy: 0','preserveHierarchy: 1')
    path.write_text(contents)

def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.unit_settings.system='METRIC';s.unit_settings.scale_length=1
    bpy.context.preferences.filepaths.save_version=0
    ART.mkdir(parents=True,exist_ok=True)
    geometry.materials()
    col=bpy.data.collections.new('GarageBreakKit');s.collection.children.link(col)
    for part in models.author():part.mesh(col)
    bpy.context.view_layer.update()
    export(col.name,ART,src=SRC)
    used={m.name for o in s.objects if o.type=='MESH' for m in o.data.materials}
    (ART/'palette.json').write_text(json.dumps({'materials':[
        dict(name=geometry.prefix+k,hex=h,smoothness=sm,metallic=m)
        for k,(h,sm,m) in geometry.PALETTE.items() if geometry.prefix+k in used]},indent=2)+'\n')
    old=ART.parent/'BelowDeck'
    meta(ART.with_suffix('.meta'),old.with_suffix('.meta'))
    meta(ART/'palette.json.meta',old/'palette.json.meta')
    meta(ART/'GarageBreakKit.fbx.meta',old/'BelowDeck.fbx.meta',True)
    for o in col.objects:o.hide_set(not o.name.endswith('Intact'))
    for area in bpy.context.screen.areas:
        if area.type!='VIEW_3D':continue
        sp=area.spaces.active
        sp.overlay.show_overlays=False
        sp.shading.type='SOLID';sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
        reg=sp.region_3d
        reg.view_perspective='ORTHO';reg.view_location=(0,0,.60);reg.view_distance=2.65
        reg.view_rotation=(geometry.rot(9)@geometry.rot(86,'X')).to_quaternion()
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'GarageBreakKit.blend'),compress=True)

if __name__=='__main__':main()

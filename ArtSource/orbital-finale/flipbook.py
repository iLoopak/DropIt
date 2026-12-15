"""Render the real, independently posed geometry into a compact transparent
flipbook for the safe 2.5-D URP UI layer. No render of a flat planet graphic."""
import argparse
import bpy
from mathutils import Vector
import importlib.util
import math
from pathlib import Path
import sys

p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,required=True)
opt=p.parse_args(sys.argv[sys.argv.index('--')+1:]);base=opt.stage.resolve()
spec=importlib.util.spec_from_file_location('orbital',Path(__file__).with_name('model.py'))
orb=importlib.util.module_from_spec(spec);spec.loader.exec_module(orb)
bpy.ops.wm.open_mainfile(filepath=str(base/'DropIt-Orbital.blend'))
A=next(c for c in bpy.data.collections if c.name.startswith('01 · Orbit'))
B=next(c for c in bpy.data.collections if c.name.startswith('02 · Fifteen'))
A.hide_render=True;B.hide_render=False;B.hide_viewport=False
bpy.context.view_layer.update()
plates=sorted((o for o in B.objects if o.type=='MESH'),key=lambda o:o.name)
assert len(plates)==15
anchors=[o.location.copy() for o in plates]
sc=bpy.context.scene
sc.render.resolution_x=sc.render.resolution_y=368;sc.cycles.samples=14
sc.camera.data.ortho_scale=3.75
sc.view_settings.look='AgX - Medium High Contrast'
orb.light('Amber response from exposed core','FF7640',156,(.0,.07,.00),.91)
orb.light('Red light from the far-side crack','FF8A65',79,(1.8,-1.7,-1.8),2.13)
# Six exposure anchors. Runtime locally blends adjacent views and has separate
# animated fire; these are all poses of the real, closed mesh pieces.
for frame,t in enumerate((.11,.30,.54,.79,1.02,1.28)):
    for i,(ob,anchor) in enumerate(zip(plates,anchors)):
        radial=anchor.normalized()
        stride=(.26+((i*19+73)%23)*.025)*t
        ob.location=anchor+radial*stride+Vector((0,.12*math.sin(i*1.94)*t,.065*math.sin(i*1.88)*t))
        ob.rotation_euler=(t*.55*math.sin(i*2.13+.7),t*.43*math.sin(i*2.71+.1),t*.38*math.cos(i*1.96))
    sc.render.filepath=str(base/f'Plate{frame:02}.png')
    bpy.ops.render.render(write_still=True)
print('PASS six transparent exposures from the original 15 independent objects')

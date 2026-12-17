"""Render the existing .blend. Does not rebuild/change FBX or source."""
from pathlib import Path
from math import radians,cos,sin
import bpy,sys
from mathutils import Vector as V
S=Path(__file__).resolve().parent
OUT=S.parent.parent/'Proof'/'InfernalDocket'
OUT.mkdir(parents=True,exist_ok=True)
sc=bpy.context.scene
before,after,optional=(sc.collection.children[n] for n in (
    'Proof A • Current rear office mounts','Proof B • Infernal Docket preview mounts',
    'Proof Close-up Warm Bounce / not for engine'))
cam=sc.camera
c=cam.data
def frame(after_state=True,crop=False,compact=False,close_bounce=False):
    before.hide_render=after_state;after.hide_render=not after_state
    bpy.context.view_layer.layer_collection.children[before.name].hide_viewport=after_state
    bpy.context.view_layer.layer_collection.children[after.name].hide_viewport=not after_state
    optional.hide_render=not close_bounce
    bpy.context.view_layer.layer_collection.children[optional.name].hide_viewport=not close_bounce
    if crop:
        a,e=(-7,12) if close_bounce else (9,4)
        width=4.60 if not close_bounce else 4.26
        focus=(3.945,1.535,1.422)
        w,h=(1260,790)
    else:
        a,e=9,4
        focus=(0,0,1.44)
        w,h=(640,480) if compact else (1280,720)
        width=2*7.44*w/h   # Miniature.Track on a deep fall before settle, 4/-9 camera
    a,e=radians(a),radians(e);u=V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
    cam.location=V(focus)+u*34;cam.rotation_euler=(-u).to_track_quat('-Z','Y').to_euler();c.ortho_scale=width
    sc.render.resolution_x=w;sc.render.resolution_y=h

def shot(path,**config):
    frame(**config)
    sc.render.filepath=str(OUT/path)
    bpy.ops.render.render(write_still=True)

selected=set(sys.argv[sys.argv.index('--')+1:]) if '--' in sys.argv else {'all'}
for key,config in [
 ('Compact',dict(compact=True)),
 ('Context',dict()),
 ('Detail',dict(crop=True)),
 ('Stock',dict(after_state=False)),
 ('Stock-Detail',dict(after_state=False,crop=True)),
 ('Gallery',dict(crop=True,close_bounce=True)),
]:
    if 'all' not in selected and key not in selected:continue
    sc.cycles.samples=60 if key=='Gallery' else 42
    shot('InfernalDocket-'+key+'.png',**config)

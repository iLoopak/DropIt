"""Near-front offline proof from the Blender source meshes. No Unity or alternate hero assets."""
import sys,bpy,math
from pathlib import Path
from math import cos,sin,pi
from mathutils import Vector as V, Matrix
sys.path.insert(0,str(Path(__file__).resolve().parent))
from publish import art,names,repo
from geometry import rot,linear

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
PROOF=repo/'Proof'
PROOF.mkdir(exist_ok=True)
exec(compile((repo/'ArtSource/Wave0/studio.py').read_text(),'studio.py','exec'))
shot=studio()
sc.cycles.samples=8
# Front bounce mimics the secondary light at floor level in a stacked cutaway.
bounce=bpy.data.lights.new('Soft front bounce','AREA')
bounce.shape='DISK';bounce.size=9;bounce.energy=680;bounce.color=(1,.936,.826)
o=bpy.data.objects.new('Front bounce source',bounce)
sc.collection.objects.link(o)
o.location=V((0,-8,-2))
o.rotation_euler=V((0,8,-.4)).to_track_quat('-Z','Y').to_euler()
# Materials in the original .blend avoid depending on the camera driver's FBX shader interpretation.
with bpy.data.libraries.load(str(repo/'ArtSource/Wave07Office/OfficePack.blend'), link=False) as (available,linked):
    linked.objects=list(available.objects)
source={o.name:o for o in linked.objects}
with bpy.data.libraries.load(str(repo/'ArtSource/Wave0/DropIt.blend'), link=False) as (available,linked):
    linked.objects=['Slab_Intact','Washer_Body','Washer_Door','Sock']
original={o.name:o for o in linked.objects}
def place(o,offset,R=None):
    k=o.copy(); k.name='Proof_'+o.name
    sc.collection.objects.link(k)
    if R is None: R=Matrix.Identity(3)
    k.location=V(offset)+R@o.location
    k.rotation_euler=R.to_euler()
    k.hide_set(False);k.hide_render=False;k.hide_viewport=False
    return k
def assembly(name,pos,fixture=0,hero=False):
    for o in source.values():
        if o.name.startswith(name+'__'):
            place(o,pos)
        if name=='Meeting' and o.name.startswith('ConferenceFixture__'):
            place(o,V(pos)+V((fixture,0,0)))
    for i in range(-2,3):
        place(original['Slab_Intact'], V(pos)+V((i*2.4,0,0)))
    if hero:
        for label in ('Washer_Body','Washer_Door','Sock'):
            place(original[label],V(pos)+V((.04,-.05,3.54)),rot(-9,'Y')@rot(-11))

def clear():
    for o in list(sc.objects):
        if o.type=='MESH':bpy.data.objects.remove(o,do_unlink=True)
if '--' in sys.argv:
    for label in sys.argv[sys.argv.index('--')+1:]:
        assert label in names
        assembly(label,(0,0,0))
        shot('Office07-'+label,(0,.4,2.28),9,4,13.84,1360,714)
        clear()
else:
    # Irradiance follows the same key orientation for each miniature.
    lightgroup=[o for o in sc.objects if o.type=='LIGHT']
    for light in lightgroup:
        light.location*=2.0
        light.data.size*=2.0
        light.data.energy*=4.0 if light.data==bounce else 3.42
    for i,label in enumerate(('Workbench','Dispatch','Meeting','CopyRoom')):
        x=6.66 if i%2 else -6.66
        dx=x*cos(pi/20);dy=x*sin(pi/20)
        assembly(label,(dx,dy,3.44 if i<2 else -3.44),1.2)
    shot('Office07-sheet',(0,.4,2.28),9,4,26.86,2048,1096)
    clear()
    for light in lightgroup:
        light.location*=.5
        light.data.size*=.5
        light.data.energy/=(4.0 if light.data==bounce else 3.42)
    assembly('Workbench',(0,0,0),hero=True)
    assembly('Meeting',(0,0,-6),-1.2)
    shot('Office07-washer',(0,.3,-.67),9,4,14.4,1210,1200)

"""Visual Blender review at the existing playtest angle, not a Unity capture."""
from pathlib import Path
import math
from math import sin,cos
import sys
import bpy
from mathutils import Vector as V, Matrix
SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
PROOF=BASE/'Proof'
PROOF.mkdir(exist_ok=True)
sys.dont_write_bytecode=True
sys.path.insert(0,str(SRC.parent/'Wave07Office'))
from geometry import linear, rot
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
exec(compile((SRC.parent/'Wave0'/'studio.py').read_text(),'studio.py','exec'))
shot=studio()
sc.cycles.samples=6

# Soft low light reaches the lower floor of a diorama without faking emissive game materials.
spill=bpy.data.lights.new('Soft front floor bounce','AREA')
spill.shape='DISK';spill.size=9;spill.energy=580;spill.color=(1,.936,.826)
o=bpy.data.objects.new(spill.name,spill)
sc.collection.objects.link(o)
o.location=V((0,-8,-2))
o.rotation_euler=V((0,8,-.4)).to_track_quat('-Z','Y').to_euler()
lights=[(o,o.location.copy(),o.data.energy,o.data.size) for o in sc.objects if o.type=='LIGHT']
def lighting(scale):
    for o,p,power,size in lights:
        o.location=p*scale
        o.data.energy=power*scale**2
        o.data.size=size*scale

def objects(path,selector):
    with bpy.data.libraries.load(str(path), link=False) as (available,load):
        load.objects=[name for name in available.objects if selector(name)]
    return dict(zip([n.name for n in load.objects],load.objects))
sets=objects(SRC/'MediaOffice.blend',lambda name:'__' in name)
original=objects(SRC.parent/'Wave0'/'DropIt.blend',lambda n:n in {'Slab_Intact','Washer_Body','Washer_Door','Sock'})
meeting=objects(SRC.parent/'Wave07Office'/'OfficePack.blend',lambda n:n.startswith('Meeting__') or n.startswith('ConferenceFixture__'))
def put(o,offset,rotation=None):
    if rotation is None:rotation=Matrix.Identity(3)
    p=o.copy();p.name='Proof_'+o.name
    sc.collection.objects.link(p);p.hide_set(False);p.hide_render=False;p.hide_viewport=False
    p.location=V(offset)+rotation@o.location
    p.rotation_euler=rotation.to_euler()
    return p
def add(label,offset,hero=False,fixture=False):
    for name,o in (meeting if label=='Meeting' else sets).items():
        if name.startswith(label+'__'):
            put(o,offset)
    for i in range(-2,3):
        put(original['Slab_Intact'],V(offset)+V((i*2.4,0,0)))
    if fixture:
        for name,obj in meeting.items():
            if name.startswith('ConferenceFixture__'):
                put(obj,V(offset)+V((1.20,0,0)))
    if hero:
        for name,o in original.items():
            if name!='Slab_Intact': put(o,V(offset)+V((.04,-.079,3.54)),rot(-9,'Y')@rot(-11))

def clear():
    for o in list(sc.objects):
        if o.type=='MESH':bpy.data.objects.remove(o,do_unlink=True)

def offset(x,y):
    # Horizontal gutters are measured in the plane of the camera.
    az=math.radians(9)
    return (x*math.cos(az),x*math.sin(az),y)

args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['rooms','stack','props']
if 'rooms' in args:
    lighting(1.54)
    add('BoardLink',offset(-6.54,0))
    add('MediaEdit',offset(6.54,0))
    shot('MediaOffice-Rooms',(0,.55,2.38),9,4,26.8,2180,570)
    clear()
if 'stack' in args:
    lighting(1.14)
    add('BoardLink',(0,0,0),hero=True,fixture=True)
    add('MediaEdit',(0,0,-6),fixture=False)
    shot('MediaOffice-Stack',(0,.45,-.58),9,4,14.18,1270,1240)
    clear()
if 'props' in args:
    lighting(1.40)
    for label,x,h in (('TelepresenceWall',-6.12,1.18),('ConferenceCart',-2.08,0),('EditConsole',1.33,0),('ReelRack',5.38,0)):
        for name,o in sets.items():
            if name.startswith(label+'__'): put(o,offset(x,h))
    shot('MediaOffice-Props',(-1.04,-.15,1.93),9,4,19.01,1910,510)
    clear()
if 'reference' in args:
    lighting(1)
    add('Meeting',(0,0,0),fixture=True)
    shot('MediaOffice-OriginalMeeting',(0,.45,2.37),9,4,13.8,1360,692)

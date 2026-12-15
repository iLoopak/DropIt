"""Model workbench and an actual tracking-scale cutaway, not a Unity capture."""
from pathlib import Path
import math
from math import sin,cos
import json
import sys
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector as V, Matrix

SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
PROOF=BASE/'Proof';PROOF.mkdir(exist_ok=True)
sys.dont_write_bytecode=True
sys.path.insert(0,str(SRC.parent/'Wave07Office'))
from geometry import linear,rot

spec=json.loads((SRC/'ContactCandidate.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
source=(SRC.parent/'Wave0/studio.py').read_text().replace('#0924EF','#203138')
exec(compile(source,'studio.py','exec'))
shot=studio();sc.cycles.samples=10

def material(name,color,roughness=.69):
    m=bpy.data.materials.new(name);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=linear(color)
    p.inputs['Roughness'].default_value=roughness
    return m

def key(name,location,aim,width,power,rgb):
    lamp=bpy.data.lights.new(name,'AREA');lamp.shape='DISK';lamp.size=width
    lamp.energy=power;lamp.color=rgb
    o=bpy.data.objects.new(name,lamp);sc.collection.objects.link(o)
    o.location=location;o.rotation_euler=(V(aim)-V(location)).to_track_quat('-Z','Y').to_euler()
    return o

def objects(path,selector):
    with bpy.data.libraries.load(str(path), link=False) as (available,batch):
        batch.objects=[n for n in available.objects if selector(n)]
    return {o.name:o for o in batch.objects}

kit={name.split('__',1)[1]:obj for name,obj in
     objects(SRC/'GarageBreakKit.blend',lambda name:name.startswith('GarageBreakKit__GSB_')).items()}
garage=objects(SRC.parent/'BelowDeck/BelowDeck.blend',lambda name:name.startswith('UG_'))
baseline=objects(SRC.parent/'Wave0/DropIt.blend',lambda n:n in {'Slab_Intact','Washer_Body','Washer_Door','Sock'})
modules=json.loads((SRC.parent/'BelowDeck/BelowDeck-sockets.json').read_text())['kits']['garage']['maintenance']['modules']

def put(o,offset,rest_basis=None,own_basis=None):
    if rest_basis is None:rest_basis=Matrix.Identity(3)
    if own_basis is None:own_basis=Matrix.Identity(3)
    p=o.copy();p.name='Proof_'+o.name
    sc.collection.objects.link(p);p.hide_set(False);p.hide_render=False;p.hide_viewport=False
    p.location=V(offset)+rest_basis@o.location
    p.rotation_euler=(rest_basis@own_basis).to_euler()
    return p

def stop_meshes():
    for o in list(sc.objects):
        if o.type=='MESH':bpy.data.objects.remove(o,do_unlink=True)

def screen_offset(x,y,z):
    a=math.radians(14)
    return (x*math.cos(a)-y*math.sin(a), x*math.sin(a)+y*math.cos(a),z)

# Gallery shaped as one studio composition, with separate authored poses. No
# VFX or physics; component offsets are purely editorial so each reads.
desk=material('Proof only · dark drafting desk','#263740')
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.071))
floor=bpy.context.active_object;floor.scale=(200,120,.122)
floor.data.materials.append(desk)
studio_light=key('Proof bench fill',(0,-3,3),(0,0,.7),4,115,(.9,.97,1))
pose=rot(-4)
left=screen_offset(-1.28,-.04,.0);right=screen_offset(1.02,.08,.0)
put(kit[spec['intact']],left,pose)
poses={
    'Lower':((-.05,-.10,.02),rot(-6)),
    'UpperL':((-.17,-.02,.12),rot(-15,'Y')@rot(-14)),
    'UpperR':((.30,.04,.17),rot(14,'Y')@rot(22)),
    'Lid':((.08,.14,.57),rot(-8,'X')@rot(8,'Y')@rot(12)),
}
for name in spec['authoredBreakPieces']:
    delta,spin=poses[name.split('_')[-1]]
    put(kit[name],V(right)+V(delta),pose,spin)
shot('GarageBreakKit-ArtStudy',(0,.03,.87),14,17,5.1,1500,790)
stop_meshes()
bpy.data.objects.remove(studio_light,do_unlink=True)

bounce=key('Raised floor bounce',(1,-8,-.4),(0,0,2.4),9,700,(.91,.956,1))
for o in sc.objects:
    if o.type=='LIGHT':
        o.location*=1.53; o.data.size*=1.53; o.data.energy*=1.53**2

deck=baseline['Slab_Intact'];deck.data=deck.data.copy()
stone=material('Proof only · neutral basement deck','#AAA69B')
for i in range(len(deck.data.materials)):deck.data.materials[i]=stone

def layout(mirror,w,h,view):
    put(garage['UG_GarageShell'],(0,0,0))
    for p in modules:
        x,y,z=p['pose'];put(garage[p['asset']],(mirror*x,z,y))
    for i in range(-2,3):put(deck,(i*2.4,0,0))
    x=mirror*1.8
    prop=put(kit[spec['intact']],(x,.03,0))
    for n in ('Washer_Body','Washer_Door','Sock'):
        # Centre example is straight with Y safely above the candidate. A local
        # floating pose is not a simulation of a hit or a claim that one exists.
        put(baseline[n],(0,.03,2.67))
    # Measured 9°/4° game orbit and actual tracking half-height of 7.44 m,
    # consistent with GarageServicePilot. This WIP is rendered in Blender.
    shot(view,(0,.42,2.28),9,4,14.88*w/h,w,h)
    bpy.context.view_layer.update()
    pts=[world_to_camera_view(sc,sc.camera,prop.matrix_world@v.co) for v in prop.data.vertices]
    xs=[p.x*w for p in pts]; ys=[p.y*h for p in pts]
    assert 0<min(xs)<max(xs)<w and 0<min(ys)<max(ys)<h
    proof={'projectedHeightPx':round(max(ys)-min(ys),2),'projectedWidthPx':round(max(xs)-min(xs),2)}
    stop_meshes()
    return proof

report={'projectionOnly':True,'nativeUnity':False,'orthoHalfHeightM':7.44,'azimuthDeg':9,'elevationDeg':4,
        '1280x720':layout(1,1280,720,'GarageBreakKit-Garage'),
        '640x360':layout(-1,640,360,'GarageBreakKit-Garage-small')}
(PROOF/'GarageBreakKitReadability.json').write_text(json.dumps(report,indent=2)+'\n')
print(report,flush=True)

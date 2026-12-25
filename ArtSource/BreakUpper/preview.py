"""Blender-only visual evidence: both objects before and separated after impact."""
from pathlib import Path
import sys
import bpy
from mathutils import Vector

src=Path(__file__).resolve().parent
repo=src.parents[1]
art=repo/'Game/Assets/DropIt/Art/BreakUpper'
out=Path(sys.argv[sys.argv.index('--')+1])
out.mkdir(parents=True,exist_ok=True)
def V(p):return Vector((p[0],p[2],p[1]))
def aim(obj,p):obj.rotation_euler=(V(p)-obj.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,p,look,energy,size,color):
 data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.shape='DISK';data.size=size;data.color=color
 node=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(node)
 node.location=V(p);aim(node,look)
def set_stage(key):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(art/(key+'.fbx')))
 sc=bpy.context.scene
 sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True
 sc.render.resolution_x=700;sc.render.resolution_y=480;sc.render.resolution_percentage=100
 sc.render.image_settings.file_format='PNG';sc.render.film_transparent=False
 sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
 sc.world=bpy.data.worlds.new('warm white')
 sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.19,.16,1)
 sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.45
 cam=bpy.data.cameras.new('A/B')
 cam.type='ORTHO';cam.ortho_scale=2.24
 node=bpy.data.objects.new('A/B',cam);sc.collection.objects.link(node)
 node.location=V((1.05,2.52,-5.80));aim(node,(0,.57,.03));sc.camera=node
 lamp('warm front',(-2.2,3.8,-3.3),(0,.55,0),590,3,(1,.86,.72))
 lamp('soft cool right',(2.5,2.1,-.28),(0,.58,0),410,2.6,(.72,.87,1))
 lamp('rim',(1.1,3.2,2.6),(0,.54,0),520,2,(1,.91,.74))
 bpy.ops.mesh.primitive_plane_add(size=200, location=V((0,-.004,0)))
 m=bpy.data.materials.new('Warm putty bench');m.use_nodes=True
 m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.275,.197,.167,1)
 m.roughness=.76;bpy.context.object.data.materials.append(m)
 return sc
for key in ('BB_Bistro','BB_Apartment'):
 sc=set_stage(key)
 pieces=[bpy.data.objects[f'{key}_Piece{k:02d}'] for k in range(1,5)]
 whole=bpy.data.objects[key+'_Intact']
 for node in pieces:node.hide_render=True
 sc.render.filepath=str(out/(key+'-Intact.png'))
 bpy.ops.render.render(write_still=True)
 whole.hide_render=True
 # Deliberately modest separation for a useful inspection frame, not a
 # temporal/physical claim. Every rigid piece remains in camera and visible.
 offsets=((-0.41,.016,.045),(0.39,.10,-.01),(-.23,.26,.23),(.25,.32,.11))
 if key=='BB_Apartment':offsets=((-0.41,.01,.055),(.40,.02,.055),(-.12,.33,.15),(.39,.19,-.25))
 for k,(node,delta) in enumerate(zip(pieces,offsets)):
  node.hide_render=False;node.location+=V(delta);node.rotation_euler.z+=(.15 if k%2 else -.15)
 sc.camera.data.ortho_scale=2.73
 aim(sc.camera,(0,.73,.03))
 sc.render.filepath=str(out/(key+'-Pieces.png'))
 bpy.ops.render.render(write_still=True)

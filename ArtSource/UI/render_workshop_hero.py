"""Render the existing DropIt washer as transparent poster art; no native scene edit.

  Blender --background --factory-startup --python render_workshop_hero.py -- PATH_TO_DropIt.blend OUTPUT.png
"""
import sys
import bpy
import math
from pathlib import Path
from mathutils import Matrix, Vector

path, output = sys.argv[sys.argv.index("--") + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 20
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "AgX"
sc.view_settings.look = "AgX - Medium High Contrast"
sc.render.film_transparent = True
sc.render.image_settings.file_format = "PNG"
sc.render.image_settings.color_mode = "RGBA"
sc.render.resolution_x = sc.render.resolution_y = 840
sc.render.resolution_percentage = 100

world = bpy.data.worlds.new("Neutral ambience")
sc.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (.61, .71, .98, 1)
bg.inputs[1].default_value = .38

names = ["Washer_Body", "Washer_Door", "Sock"]
with bpy.data.libraries.load(str(path), link=False) as (available, part):
    if not all(name in available.objects for name in names):
        raise RuntimeError("The Wave0 source is missing the exact game washer pieces")
    part.objects = names
rotation = Matrix.Rotation(math.radians(-18),3,"Y") @ Matrix.Rotation(math.radians(-3),3,"Z")
for ob in part.objects:
    sc.collection.objects.link(ob)
    ob.hide_render = False
    ob.hide_viewport = False
    ob.hide_set(False)
    ob.location = rotation @ ob.location
    ob.rotation_euler = rotation.to_euler()

def point(obj, target=(0,0,0)):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()
def source(name, position, watts, size, rgba):
    data = bpy.data.lights.new(name,"AREA")
    data.size = size
    data.energy = watts
    data.color = rgba
    obj = bpy.data.objects.new(name, data)
    sc.collection.objects.link(obj)
    obj.location = position
    point(obj)

source("Warm soft box",(-2.8,-4.2,5.1),770,4.0,(1,.84,.64))
source("Cold window",(4,-2.5,1.3),335,3.8,(.65,.78,1))
source("White edge",(3.4,1.5,4.0),870,3.1,(1,.92,.78))

data = bpy.data.cameras.new("Poster portrait")
data.type = "PERSP"
data.lens = 60
data.sensor_width = 36
camera = bpy.data.objects.new("Poster portrait", data)
sc.collection.objects.link(camera)
camera.location = (3.0,-5.7,2.1)
point(camera,(0,0,.03))
sc.camera = camera

sc.render.filepath = str(Path(output).resolve())
bpy.ops.render.render(write_still=True)

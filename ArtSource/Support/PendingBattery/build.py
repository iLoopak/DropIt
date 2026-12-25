"""Original, non-playable active-stock pickup study. Run in Blender 4.5 background."""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector

if "--" not in sys.argv:
    raise SystemExit("Pass an output folder after --.")
out = Path(sys.argv[sys.argv.index("--") + 1])
out.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
study = bpy.data.collections.new("Active-stock battery · concept, not a game binding")
scene.collection.children.link(study)
studio = bpy.data.collections.new("Proof only")
scene.collection.children.link(studio)

def collection(obj, target):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    target.objects.link(obj)
    return obj

def mat(name, rgba, rough=.35, metal=0, glow=0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = rgba
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = rgba
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if glow:
        b.inputs["Emission Color"].default_value = rgba
        b.inputs["Emission Strength"].default_value = glow
    return m

case = mat("Battery · sea-green enamel", (.017,.32,.32,1), .31,.18)
rib = mat("Battery · moulded corner sleeves", (.028,.054,.072,1), .58)
ceramic = mat("Battery · ivory ceramic", (.87,.78,.61,1), .37)
copper = mat("Battery · copper contacts", (.53,.206,.083,1), .31,.68)
mask = mat("Battery · ink", (.022,.036,.048,1), .51)
lit = mat("Battery · one charge", (.19,.88,.79,1), .33, .1, .27)

def cube(name, size, pos, material, bevel=.02, group=study):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = collection(bpy.context.object, group)
    o.name = name
    o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    if bevel:
        b = o.modifiers.new("Round casting edges", "BEVEL")
        b.width = bevel
        b.segments = 4
        b.affect = "EDGES"
        n = o.modifiers.new("Weighted faces", "WEIGHTED_NORMAL")
        n.keep_sharp = True
    return o

# X width, Y rear, Z up. Centre lies at the virtual token pivot.
cube("Cell_Enamel", (.79,.28,.52), (0,0,.0), case, .054)
cube("Cell_Base", (.83,.30,.113), (0,0,-.213), rib, .026)
cube("Cell_Top", (.82,.30,.105), (0,0,.222), rib, .024)
cube("Cell_MeterBezel", (.517,.037,.228), (0,-.144,.010), ceramic, .043)
cube("Cell_MeterInset", (.425,.019,.130), (0,-.166,.010), mask, .023)
cube("Cell_OneSegment", (.291,.012,.067), (-.03,-.179,.01), lit, .015)
for sx in (-1, 1):
    for y in (-.123,.123):
        cube("Cell_SideGrip", (.106,.047,.345), (sx*.344,y,-.002), rib, .018)
    cube("Cell_TerminalSeat", (.183,.152,.055), (sx*.214,0,.277), ceramic, .021)
    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=.052,depth=.056,location=(sx*.214,0,.329))
    terminal=collection(bpy.context.object,study)
    terminal.name="Cell_Terminal"
    terminal.data.materials.append(copper)
    b=terminal.modifiers.new("Terminal fillet","BEVEL")
    b.width=.014;b.segments=3
    cube("Cell_PolarityMark", (.074,.009,.021), (sx*.214,-.154,.218), ceramic, .006)
cube("Cell_PositiveStroke", (.021,.009,.069), (.214,-.160,.218), ceramic, .006)
for px in (-.202,.202):
    cube("Cell_FuseWarning", (.042,.012,.02), (px,-.151,-.143), copper, .004)

ground = mat("Studio · smoked slate", (.096,.126,.161,1), .79)
cube("Studio floor", (200,200,.035), (0,0,-.289), ground, 0, studio)
bpy.ops.object.camera_add(location=(1.15,-3.7,1.20))
cam=collection(bpy.context.object,studio)
cam.rotation_euler=(Vector((0,0,.035))-cam.location).to_track_quat("-Z","Y").to_euler()
cam.data.type="ORTHO";cam.data.ortho_scale=1.48
scene.camera=cam
for name,loc,power,colour,size in [
    ("Warm key",(-1.6,-2.5,2.4),218,(1,.85,.67),2.20),
    ("Neutral fill",(1.6,-2.5,1.4),114,(.77,.89,1),2.6),
    ("Cool edge",(1.1,1.1,2.0),175,(.52,.83,1),1.6),
]:
    data=bpy.data.lights.new(name,"AREA")
    data.energy=power;data.color=colour;data.shape="DISK";data.size=size
    o=bpy.data.objects.new(name,data);studio.objects.link(o);o.location=loc
    o.rotation_euler=(-o.location).to_track_quat("-Z","Y").to_euler()
scene.world.color=(.23,.23,.23)
scene.render.engine="CYCLES"
scene.cycles.samples=48;scene.cycles.use_denoising=True
scene.render.resolution_x=900;scene.render.resolution_y=650;scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"
scene.render.filepath="//PendingBattery.png"
bpy.ops.wm.save_as_mainfile(filepath=str(out/"PendingBattery.blend"))
scene.render.filepath=str(out/"PendingBattery.png")
bpy.ops.render.render(write_still=True)

"""Private static art witness. This deliberately does not pretend to be the Unity Player."""
import bpy,math,sys
from pathlib import Path
from mathutils import Vector
src=Path(__file__).with_name('GarageContactPair.blend')
out=Path(sys.argv[sys.argv.index('--')+1]);out.parent.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False)
s=bpy.context.scene
for name,x,y,rx,rz in [
  ('GCP_Jack_Intact',-2.45,.30,0,9),('GCP_Wheel_Intact',-.83,.27,0,-12),
  ('GCP_Jack_Deck',.86,.19,0,-13),('GCP_Jack_Lever',1.22,-.43,28,-27),
  ('GCP_Wheel_Bed',2.52,.23,0,12),('GCP_Wheel_Tyre',2.95,-.47,11,-18),
]:
    p=bpy.data.objects[name];p.hide_set(False);p.hide_render=False;p.location.x+=x;p.location.y+=y
    p.rotation_euler=(math.radians(rx),0,math.radians(rz))
    verts=[p.matrix_world@v.co for v in p.data.vertices]
    bpy.context.view_layer.update()
    p.location.z-=min((p.matrix_world@v.co).z for v in p.data.vertices)
def color(name,rgba):
    m=bpy.data.materials.new(name);m.diffuse_color=rgba;return m
bpy.ops.mesh.primitive_cube_add(size=1,location=(.31,.10,-.18));table=bpy.context.object
table.scale=(7.16,4.2,.33);table.data.materials.append(color('Warm concrete',(.23,.20,.16,1)))
bpy.ops.mesh.primitive_cube_add(size=1,location=(.15,.88,-.012));line=bpy.context.object
line.scale=(6.1,.07,.009);line.data.materials.append(color('Worn safety stripe',(.48,.27,.11,1)))
def track(ob,point):ob.rotation_euler=(Vector(point)-ob.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,loc,at,watts,sz,color):
    d=bpy.data.lights.new(name,'AREA');d.energy=watts;d.shape='DISK';d.size=sz;d.color=color
    obj=bpy.data.objects.new(name,d);obj.location=loc;s.collection.objects.link(obj);track(obj,at)
lamp('Soft window',(-3,-4.6,6),(0,0,0),690,5.1,(1.,.79,.58))
lamp('Cold rim',(3,3.8,5.2),(0,0,.4),805,4.1,(.54,.80,1.))
lamp('Front fill',(2.7,-4,2.1),(0,0,.4),125,3.0,(.72,.87,1.))
data=bpy.data.cameras.new('Two silhouettes and separate pieces')
c=bpy.data.objects.new('Art proof only',data);s.collection.objects.link(c);s.camera=c
c.location=(1.74,-11.2,5.05);track(c,(.23,.04,.48));data.type='ORTHO';data.ortho_scale=7.6
world=bpy.data.worlds.new('Workshop ambient');world.use_nodes=True;s.world=world
world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.31,.36,1)
world.node_tree.nodes.get('Background').inputs[1].default_value=.32
s.render.engine='CYCLES';s.cycles.samples=40;s.cycles.use_denoising=False
s.render.resolution_x=1140;s.render.resolution_y=480;s.render.resolution_percentage=100
s.render.filepath=str(out);s.render.image_settings.file_format='PNG'
bpy.ops.render.render(write_still=True)

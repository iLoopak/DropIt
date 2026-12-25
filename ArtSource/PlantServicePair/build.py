"""Plant floor contact art. Original articulated service cartridge and stock case top."""
from math import cos, sin, tau
from pathlib import Path
import json
import sys
import bpy
import bmesh

here = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(here.parent / x) for x in ('Wave07Office', 'GarageBreakKit')]
import geometry as g
import models as garage
from export import export

# A hot ceramic service filter and ivory gauge read separately from the
# deep blue stock toolbox. Blender coordinates use +Z up and +Y back.
palette = {
    'Enamel': ('#E46A3B', .36, .12), 'Rust': ('#963C30', .29, .15),
    'Brass': ('#F5B34A', .42, .20), 'Bone': ('#FFE9B7', .33, .05),
    'Ink': ('#202C38', .24, .10), 'Alloy': ('#9FB3BD', .45, .35),
    'Petrol': ('#2D5961', .25, .12)
}
kit = 'PlantServicePair'


def cartridge_head(p):
    # The outermost edge is also the first contact surface. Never fit a
    # trigger to the mounting arm, pressure gauge or rear release pin.
    p.cylinder((0, 0, 3.32), .45, .06, 'Brass', n=32)
    p.cylinder((0, 0, 3.227), .417, .135, 'Enamel', n=32, b=.018)
    p.cylinder((0, 0, 3.135), .408, .07, 'Ink', n=28, b=.009)
    p.cylinder((0, 0, 3.015), .355, .19, 'Rust', n=28)
    p.cylinder((0, 0, 2.916), .392, .048, 'Alloy', n=28, b=.008)
    # Pin disengages with the head; it touches the stationary beam's front.
    p.box((0, .745, 3.103), (.18, .90, .14), 'Petrol', .018, 1)
    p.cylinder((0, -.346, 3.09), .184, .126, 'Ink', g.front, 28, b=.014)
    p.cylinder((0, -.414, 3.09), .146, .025, 'Bone', g.front, 28)
    for k in range(-3, 4):
        theta = k * 31
        direction = g.rot(theta, 'Y')
        centre = direction @ g.V((0, 0, .113))
        p.box((centre.x, -.429, 3.09 + centre.z), (.016, .009, .034),
              'Rust' if k > 1 else 'Ink', .001, 1, direction)
    p.rod((0, -.442, 3.09), (.071, -.442, 3.162), .012, 'Rust')
    p.cylinder((0, -.443, 3.09), .030, .01, 'Ink', g.front, 14)
    for sign in (-1, 1):
        p.box((sign * .275, -.26, 3.176), (.074, .1, .155), 'Alloy', .012, 1)


def cartridge_cup(p):
    p.cylinder((0, 0, 2.861), .392, .062, 'Ink', n=28, b=.01)
    p.cylinder((0, 0, 2.65), .311, .379, 'Petrol', n=24)
    for k in range(12):
        t = k * tau / 12
        p.box((.311*sin(t), -.311*cos(t), 2.648), (.112, .078, .36),
              'Enamel' if k % 3 else 'Brass', .016, 1, g.rot(k * 30))
    p.cylinder((0, 0, 2.465), .368, .08, 'Alloy', n=24, b=.012)
    p.cylinder((0, 0, 2.398), .206, .073, 'Rust', n=24, r2=.31, b=.012)
    p.cylinder((0, 0, 2.343), .131, .053, 'Ink', n=16, b=.008)


def boom(p, s):
    # Mast stays outside the +/-3m aim range, 1.25m cutout and visual
    # silhouette. The fixed span is behind the washer, not above its path.
    p.box((4.92*s, .74, .068), (.64, .83, .136), 'Ink', .022, 1)
    p.box((4.92*s, .82, 1.598), (.245, .30, 3.04), 'Petrol', .019)
    p.box((4.92*s, .672, 1.64), (.085, .032, 2.81), 'Alloy', .008, 1)
    p.box((4.92*s, .902, 3.11), (.39, .62, .28), 'Ink', .032)
    p.box((3.57*s, 1.205, 3.1), (3.04, .020, .184), 'Brass', .004, 1)
    p.box((3.57*s, 1.195, 3.1), (3.04, .004, .076), 'Rust', .001, 1)
    p.rod((4.918*s, 1.204, 1.994), (3.84*s, 1.204, 3.05), .011, 'Ink')
    p.box((4.92*s, 1.006, 1.992), (.28, .42, .108), 'Alloy', .01, 1)
    for h in (.28, 1.05, 2.87):
        p.box((4.92*s, .824, h), (.311, .372, .109), 'Brass', .01, 1)
    p.cylinder((4.92*s, .588, 3.11), .084, .054, 'Brass', g.front, 18)
    p.cylinder((4.92*s, .549, 3.11), .045, .031, 'Ink', g.front, 6)


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    bpy.context.preferences.filepaths.save_version = 0
    col = bpy.data.collections.new(kit)
    scene.collection.children.link(col)
    g.prefix, g.PALETTE = 'PSC', palette
    g.materials()
    parts = [g.Part('PSC_Filter_'+name) for name in ('Intact', 'Shard_Head', 'Shard_Cup')]
    cartridge_head(parts[0])
    cartridge_cup(parts[0])
    cartridge_head(parts[1])
    cartridge_cup(parts[2])
    for s, name in ((-1, 'Left'), (1, 'Right')):
        p = g.Part('PSC_Boom_'+name)
        boom(p, s)
        parts.append(p)
    for part in parts:
        part.mesh(col)
    # Borrow the original intact and lower meshes directly from GarageBreakKit.
    # Only the single upper tier is new. No second stack, no extra runtime slot.
    art = here.parents[1] / 'Game/Assets/DropIt/Art'
    old = json.loads((art/'GarageBreakKit/palette.json').read_text())['materials']
    g.prefix = 'GSB'
    g.PALETTE = {m['name'][3:]:(m['hex'],m['smoothness'],m['metallic']) for m in old}
    g.materials()
    upper = garage.LightPart('PSC_Case_Shard_Upper', (0, 0, .82))
    garage.upper(upper)
    garage.lid(upper)
    upper.mesh(col)
    bpy.context.view_layer.update()
    for obj in col.objects:
        mesh = bmesh.new()
        mesh.from_mesh(obj.data)
        assert all(e.is_manifold and e.is_contiguous for e in mesh.edges), obj.name
        assert mesh.calc_volume(signed=True)>0, obj.name
        mesh.free()
    export(kit, art/'PlantServicePair', src=here)
    shades = [dict(name='PSC'+k,hex=h,smoothness=sm,metallic=m) for k,(h,sm,m) in palette.items()]
    (art/'PlantServicePair/palette.json').write_text(json.dumps({'materials':shades},indent=2)+'\n')


if __name__ == '__main__':
    build()

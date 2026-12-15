"""Standard 9° × 4° play framing. Original washer, slab and camera from Wave 0."""
from math import sin,cos,pi
import math,bpy
from mathutils import Vector as V, Matrix
from ceramic import linear,angle

def preview(assets,root,proof,render,ref):
    sc=bpy.context.scene
    # The same studio lights, camera and indigo sweep as Wave 0.
    env=dict(sc=sc,PROOF=proof,V=V,bpy=bpy,math=math,sin=sin,cos=cos,linear=linear)
    studio=ref/'studio.py'
    exec(compile(studio.read_text(),studio.name,'exec'),env)
    shot=env['studio']()
    sc.cycles.samples=6
    ref_group=bpy.data.collections.new('Preview only - Wave 0')
    sc.collection.children.link(ref_group)
    names=['Slab_Intact','Washer_Body','Washer_Door','Sock']
    with bpy.data.libraries.load(str(ref/'DropIt.blend'),link=False) as (_,library):
        library.objects=list(names)
    source=dict(zip(names,library.objects))
    def add(key,p,rot=None):
        o=source[key].copy()
        o.name='Sample_'+key;ref_group.objects.link(o)
        if rot is None:rot=Matrix.Identity(3)
        o.location=V(p)+rot@source[key].location
        o.rotation_euler=rot.to_euler()
        o.hide_render=False;o.hide_set(False);o.hide_viewport=False
        return o
    for i in range(-2,3):add('Slab_Intact',(i*2.4,0,0))
    washer=[add(name,(-.112,.033,3.34),angle('Y',-9)@angle('Z',-10)) for name in names[1:]]
    def variant(name,machine=True):
        for key,col in assets.items():
            hide=key not in (name,'BistroFixture')
            for o in col.objects:
                o.hide_render=hide;o.hide_set(hide)
        for o in washer:o.hide_render=not machine;o.hide_set(not machine)
    if render:
        for name in ('Bistro','Breakfast'):
            if name not in assets:continue
            variant(name)
            shot(name+'-assembled',(0,.4,2.28),9,4,13.84,1530,807)
            if render=='all':
                variant(name,False)
                shot(name+'-detail',(0,.4,2.13),14,13,14.48,1570,865)
    variant('Bistro')
    d=V((sin(pi/20)*cos(pi/45),-cos(pi/20)*cos(pi/45),sin(pi/45)))
    c=sc.camera;c.location=V((0,.4,2.28))+d*36
    c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
    c.data.ortho_scale=13.84
    sc.render.resolution_x=1530;sc.render.resolution_y=807;sc.render.filepath='//../../Proof/Bistro-assembled.png'
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.overlay.show_overlays=False
            space.shading.type='SOLID';space.shading.color_type='MATERIAL';space.shading.show_cavity=True
            space.region_3d.view_perspective='CAMERA';space.region_3d.view_camera_zoom=15
    bpy.ops.object.select_all(action='DESELECT')

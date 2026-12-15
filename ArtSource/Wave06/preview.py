"""Offline look-dev only: optionally link Wave0 floor and washer data into this .blend."""
def proof_views(assets):
    sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True
    sc.view_settings.view_transform='Standard';sc.render.resolution_percentage=100
    sc.render.image_settings.file_format='PNG'
    world=bpy.data.worlds.new('DROP IT! | indigo sweep');sc.world=world;world.use_nodes=True
    ns=world.node_tree.nodes; ls=world.node_tree.links
    fill=ns.get('Background');fill.inputs[0].default_value=(.85,.89,1,1);fill.inputs[1].default_value=.43
    bg=ns.new('ShaderNodeBackground');bg.inputs[0].default_value=linear('#0924EF');bg.inputs[1].default_value=1
    mix=ns.new('ShaderNodeMixShader')
    ls.new(ns.new('ShaderNodeLightPath').outputs['Is Camera Ray'],mix.inputs[0])
    ls.new(fill.outputs[0],mix.inputs[1]);ls.new(bg.outputs[0],mix.inputs[2])
    ls.new(mix.outputs[0],ns['World Output'].inputs[0])
    def light(name,pos,target,w,power,col):
        d=bpy.data.lights.new(name,'AREA');d.shape='DISK';d.size=w;d.energy=power;d.color=col
        o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=pos;o.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler()
    light('Warm studio key',(-6.3,-7.2,9.2),(0,.7,1.71),6.2,1220,(1,.89,.73))
    light('Indigo fill',(5.8,-7.7,4.2),(0,.0,1.2),6.6,680,(.74,.90,1))
    light('Sky spill',(4.2,2.5,7.4),(0,.3,1.9),4.4,495,(.72,.89,1))
    cam=bpy.data.cameras.new('Cutaway');cam.type='ORTHO'
    c=bpy.data.objects.new('Cutaway',cam);sc.collection.objects.link(c);sc.camera=c
    def shot(name,target,az,el,w,nx,ny):
        a=math.radians(az);e=math.radians(el);v=V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
        c.location=V(target)+v*36;c.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=w
        sc.render.resolution_x=nx;sc.render.resolution_y=ny
        sc.render.filepath=str(PROOF/(name+'.png'));bpy.ops.render.render(write_still=True)
    if 'Executive' in assets:
        if 'ExecutiveDesk' in assets:
            for o in assets['ExecutiveDesk']:o.hide_render=True
        shot('Executive-shell',(0,.55,2.63),9,4,13.8,1310,617)
    if 'ExecutiveDesk' in assets:
        if 'Executive' in assets:
            for o in assets['Executive']:o.hide_render=True
        for o in assets['ExecutiveDesk']:o.hide_render=False
        shot('Executive-desk',(0,0,1.07),22,17,3.55,940,742)
    if len(assets)==2:
        for parts in assets.values():
            for o in parts:o.hide_render=False
        # Both routes rely on Wave0 hit meshes. The comparison renders only, never joins export objects.
        # Pass an alternate archive path only when rendering out of a standalone staging folder.
        source=BASE/'ArtSource/Wave0/DropIt.blend'
        for arg in args:
            if arg.startswith('reference='):source=Path(arg.split('=',1)[1]).expanduser()

        if source.exists():
            col=bpy.data.collections.new('Proof only - baseline washer, floor and office')
            sc.collection.children.link(col)
            names=['Slab_Intact','Washer_Body','Washer_Door','Sock','Office_Chair','Office_Back','Office_Cabinet','Office_Plant',
                   'Desk_Left','Desk_Right','Desk_LegLeft','Desk_LegRight','Desk_Lamp','Desk_Mug','Desk_Papers']
            with bpy.data.libraries.load(str(source),link=False) as (available,load):
                load.objects=list(names)
            old=dict(zip(names,load.objects))
            def copy(name,delta,R=None):
                o=old[name].copy();o.name='Proof_'+name;col.objects.link(o)
                if R is None:R=Matrix.Identity(3)
                o.location=V(delta)+R@old[name].location;o.rotation_euler=R.to_euler();o.hide_set(False);o.hide_render=False;o.hide_viewport=False
                return o
            top=[]
            oldhome=[]
            for j in range(-2,3):
                top.append(copy('Slab_Intact',(2.4*j,0,0)))
                oldhome.append(copy('Slab_Intact',(2.4*j,0,-6)))
            for n in ('Office_Chair','Office_Back','Office_Cabinet','Office_Plant'):
                oldhome.append(copy(n,(0,0,-6)))
                keep=copy(n,(0,0,0));keep.hide_render=True;keep.hide_set(True);oldhome.append(keep)
            oldprops=[copy(n,(0,0,0)) for n in names if n.startswith('Desk_')]
            for o in oldprops:o.hide_render=True;o.hide_set(True)
            top += [copy(n,(-.03,.02,3.61), rot('Y',-9)@rot('Z',-12)) for n in ('Washer_Body','Washer_Door','Sock')]
            for o in oldhome:o.hide_render=True;o.hide_set(True)
            shot('Executive-assembled',(0,.40,2.28),9,4,13.84,1530,807)
            for o in oldhome[:9]:o.hide_render=False;o.hide_set(False)
            shot('Executive-to-office',(0,.30,-.60),9,4,14.4,1270,1240)
            for o in oldhome:o.hide_render=True;o.hide_set(True)
            for o in oldhome[9:]+oldprops:o.hide_render=False;o.hide_set(False)
            for o in assets['Executive']+assets['ExecutiveDesk']:o.hide_render=True;o.hide_set(True)
            shot('Ordinary-before-same-frame',(0,.4,2.28),9,4,13.84,1530,807)
            for o in oldhome+oldprops:o.hide_render=True;o.hide_set(True)
            for o in assets['Executive']+assets['ExecutiveDesk']:o.hide_render=False;o.hide_set(False)
    d=V((sin(pi/20)*cos(pi/45),-cos(pi/20)*cos(pi/45),sin(pi/45)))
    c.location=V((0,.4,2.28))+d*36;c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=13.84
    sc.render.resolution_x=1530;sc.render.resolution_y=807;sc.render.filepath='//../../Proof/Executive-assembled.png'
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.overlay.show_overlays=False
            space.shading.type='SOLID';space.shading.color_type='MATERIAL';space.shading.show_cavity=True
            space.region_3d.view_perspective='CAMERA';space.region_3d.view_camera_zoom=15
    bpy.ops.object.select_all(action='DESELECT')

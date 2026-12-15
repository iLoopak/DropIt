def studio():
    sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True
    sc.view_settings.view_transform='Standard'
    sc.render.resolution_percentage=100
    sc.render.image_settings.file_format='PNG'
    world=bpy.data.worlds.new('DROP IT! | indigo sweep');sc.world=world;world.use_nodes=True
    nodes=world.node_tree.nodes; links=world.node_tree.links
    bg=nodes['Background']; bg.inputs[0].default_value=(.85,.89,1,1);bg.inputs[1].default_value=.57
    blue=nodes.new('ShaderNodeBackground');blue.inputs[0].default_value=linear('#0924EF');blue.inputs[1].default_value=1.
    mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
    links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1]);links.new(blue.outputs[0],mix.inputs[2])
    links.new(mix.outputs[0],nodes['World Output'].inputs[0])
    def key(name,p,target,size,power,rgb):
        data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=rgb
        o=bpy.data.objects.new(name,data);sc.collection.objects.link(o)
        o.location=p;o.rotation_euler=(V(target)-V(p)).to_track_quat('-Z','Y').to_euler()
    key('Key',(-6,-6.8,11),(0,0,1),6.5,1180,(1,.848,.7))
    key('Fill',(6,-6,5),(0,0,.7),7,400,(.78,.9,1))
    key('Edge',(3,3,9),(0,0,.7),5,850,(1,.96,.8))
    cam=bpy.data.cameras.new('Cutaway');cam.type='ORTHO'
    c=bpy.data.objects.new('Cutaway',cam);sc.collection.objects.link(c);sc.camera=c
    def shot(name,target,az,el,w,nx,ny):
        a=math.radians(az);e=math.radians(el);v=V((sin(a)*cos(e),-cos(a)*cos(e),sin(e)))
        c.location=V(target)+v*36;c.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=w
        sc.render.resolution_x=nx;sc.render.resolution_y=ny
        sc.render.filepath=str(PROOF/(name+'.png'));bpy.ops.render.render(write_still=True)
    return shot

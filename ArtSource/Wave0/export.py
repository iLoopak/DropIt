for module in ['studio','office','fracture','fittings']:
    exec(compile((SRC/(module+'.py')).read_text(),module+'.py','exec'))
assets={}
for name,fn in [('Washer',washer),('Office',office),('Slab',slab),('Desk',desk)]:
    if name in args or 'all' in args: assets[name]=fn()
if 'all' in args or 'preview' in args:
    shot=studio()
    def visible(items,yes):
        for o in items:o.hide_render=not yes;o.hide_set(not yes)
    def show(*selection):
        for name,group in assets.items():
            visible(group,name in selection)
    def duplicate(orig,col,delta=(0,0,0),R=None):
        dup=orig.copy();dup.name='Preview_'+orig.name;col.objects.link(dup)
        if R is None: R=Matrix.Identity(3)
        dup.rotation_euler=R.to_euler();dup.location=V(delta)+R@orig.location
        visible([dup],True)
        return dup
    if 'preview' in args:
        if 'Washer' in assets:
            show('Washer');shot('Washer',(0,-.08,-.02),24,8,3.8,950,760)
        if 'Desk' in assets:
            show('Desk');shot('Desk',(0,-.08,1.08),21,13,3.51,960,730)
        if 'Slab' in assets:
            show()
            fragments=[o for o in assets['Slab'] if 'Shard_' in o.name]
            visible(fragments,True)
            shot('SlabTogether',(0,.75,-.316),23,48,5.75,840,780)
            store=[o.location.copy() for o in fragments]
            for j,o in enumerate(fragments):
                if j==0:o.location.z-=.62
                else:o.location+=(o.location-V((0,.75,-.325)))*.25
            shot('SlabApart',(0,.75,-.316),23,48,5.75,840,780)
            for o,loc in zip(fragments,store):o.location=loc
    if 'all' in args:
        show('Office','Desk')
        intact=assets['Slab'][0];visible([intact],True)
        col=bpy.data.collections.new('Preview - linked floor and washer data only')
        sc.collection.children.link(col)
        for i in [-2,-1,1,2]:duplicate(intact,col,(i*2.4,0,0))
        if 'preview' in args: shot('Office',(0,.55,2.38),9,4,13.8,1260,640)
        promoted=[]
        for o in assets['Washer']:
            promoted.append(duplicate(o,col,(.01,-.05,3.579),rot('Y',-11)@rot('Z',-10)))
        if 'preview' in args:
            shot('Cutaway',(0,.45,2.33),9,4,13.94,1570,820)
            shot('DeskContact',(0,.02,2.113),9,4,6.1,1000,853)
        # Set the shot up in Blender regardless of whether preview PNGs were requested.
        cam= sc.camera;az=math.radians(9);el=math.radians(4)
        delta=V((sin(az)*cos(el),-cos(az)*cos(el),sin(el)))
        cam.location=V((0,.45,2.33))+delta*36;cam.rotation_euler=(-delta).to_track_quat('-Z','Y').to_euler()
        cam.data.ortho_scale=13.94;sc.render.resolution_x=1570;sc.render.resolution_y=820;sc.render.filepath='//../../Proof/Cutaway.png'
        bpy.ops.object.select_all(action='DESELECT')
        for area in bpy.context.screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active;space.overlay.show_overlays=False
                space.shading.type='SOLID';space.shading.color_type='MATERIAL';space.shading.show_cavity=True
                space.region_3d.view_perspective='CAMERA';space.region_3d.view_camera_zoom=15
if 'all' in args:
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'DropIt.blend'),compress=True)

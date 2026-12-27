"""Bake three original elevated city plates with Blender 4.5; opt-in proof only."""
import bpy
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Vector as V, Matrix

SRC=Path(__file__).resolve().parent
BASE=SRC.parent.parent
OUT=BASE/'Game/Assets/DropIt/Resources/DropItTowerSky'
PROOF=BASE/'Proof'
OUT.mkdir(parents=True,exist_ok=True)
PROOF.mkdir(exist_ok=True)
sys.path.insert(0,str(SRC))
from high_city import WIDTH,HEIGHT,SIZE,colors,sky_stops,clouds,distant_city,nearer_roofs

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
sc.render.engine='CYCLES'
sc.cycles.samples=20
sc.cycles.transparent_max_bounces=32
sc.view_settings.view_transform='Standard'
sc.render.resolution_percentage=100
sc.render.resolution_x,sc.render.resolution_y=SIZE
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGBA'
sc.render.image_settings.color_depth='8'
sc.render.image_settings.compression=70
sc.render.film_transparent=True
sc.render.filter_size=1.6
sc.render.dither_intensity=.15
sc.unit_settings.system='METRIC'

def srgb(h):
    x=[int(h[i:i+2],16)/255 for i in [1,3,5]]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in x)+(1,)

linear=srgb  # reuse the existing Wave0 proof lighting unchanged

def collection(label,scene=None):
    c=bpy.data.collections.new(label)
    (scene or sc).collection.children.link(c)
    return c

def emitting(name,hex=None,alpha=1.,cam_only=False):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    if hex:m.diffuse_color=srgb(hex)
    ns=m.node_tree.nodes; ls=m.node_tree.links
    ns.clear()
    out=ns.new('ShaderNodeOutputMaterial')
    lit=ns.new('ShaderNodeEmission')
    if hex:lit.inputs['Color'].default_value=m.diffuse_color
    factor=None
    if cam_only:factor=ns.new('ShaderNodeLightPath').outputs['Is Camera Ray']
    if alpha<1 or factor:
        blend=ns.new('ShaderNodeMixShader')
        blend.inputs[0].default_value=alpha
        if factor:
            gate=ns.new('ShaderNodeMath');gate.operation='MULTIPLY'
            ls.new(factor,gate.inputs[0]);gate.inputs[1].default_value=alpha
            ls.new(gate.outputs[0],blend.inputs[0])
        ls.new(ns.new('ShaderNodeBsdfTransparent').outputs[0],blend.inputs[1])
        ls.new(lit.outputs[0],blend.inputs[2])
        ls.new(blend.outputs[0],out.inputs[0])
    else:ls.new(lit.outputs[0],out.inputs[0])
    return m,lit

def xzmesh(name,col,pts,depth,mat):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(x,depth,z) for x,z in pts],[],[list(range(len(pts)))])
    mesh.materials.append(mat);mesh.update()
    o=bpy.data.objects.new(name,mesh);col.objects.link(o)
    return o

def terrain(col,shapes):
    mats={name:emitting(name,hex)[0] for name,hex in colors.items()}
    for j,(pigment,pts) in enumerate(shapes):
        xzmesh(f'{j:03} · {pigment}',col,pts,-.006*j,mats[pigment])

def sky(col):
    mat,lit=emitting('Daylight ciel')
    ns,ls=mat.node_tree.nodes,mat.node_tree.links
    lut=ns.new('ShaderNodeValToRGB'); r=lut.color_ramp
    for i,(p,c) in enumerate(sky_stops):
        swatch=r.elements[i] if i<2 else r.elements.new(p)
        swatch.position=p;swatch.color=srgb(c)
    r.interpolation='LINEAR'
    sep=ns.new('ShaderNodeSeparateXYZ')
    ls.new(ns.new('ShaderNodeTexCoord').outputs['Generated'],sep.inputs[0])
    ls.new(sep.outputs['Z'],lut.inputs[0]);ls.new(lut.outputs['Color'],lit.inputs[0])
    sheet=[(-WIDTH/2,-HEIGHT/2),(WIDTH/2,-HEIGHT/2),(WIDTH/2,HEIGHT/2),(-WIDTH/2,HEIGHT/2)]
    xzmesh('Day gradient',col,sheet,0,mat)
    for i,(x,z,w,h,opacity) in enumerate(clouds):
        # Three very low-opacity silhouettes suggest soft haze at this scale.
        for j in range(3):
            s=1-j*.16
            shape=[]
            for n in range(42):
                a=n*2*math.pi/42
                wiggle=1+.088*math.sin(5*a+i)+.032*math.cos(9*a)
                shape.append((x+w*s*math.cos(a)*wiggle,z+h*s*math.sin(a)*wiggle+j*.026))
            xzmesh(f'Cloud {i}.{j}',col,shape,-.02-.003*(i*3+j),
                emitting('Cloud haze','#D7DAD1',opacity*(.18+.09*j))[0])

def camera(label,target,az,el,width,distance=11):
    if not sc.camera:
        d=bpy.data.cameras.new(label);d.type='ORTHO'
        o=bpy.data.objects.new(label,d);sc.collection.objects.link(o)
        sc.camera=o
    o=sc.camera
    a,e=map(math.radians,(az,el))
    delta=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    o.location=V(target)+delta*distance
    o.rotation_euler=(-delta).to_track_quat('-Z','Y').to_euler()
    o.data.ortho_scale=width
    o.data.clip_end=90
    bpy.context.view_layer.update()
    return o

def show(c,value):
    c.hide_render=not value
    c.hide_viewport=not value

layers={
    'DaySky':collection('01 · DaySky (baked plate)'),
    'FarHighrise':collection('02 · FarHighrise (baked plate)'),
    'NearHighrise':collection('03 · NearHighrise (baked plate)'),
}
sky(layers['DaySky'])
far=distant_city();front=nearer_roofs()
terrain(layers['FarHighrise'],far);terrain(layers['NearHighrise'],front)
c=camera('Plate camera',(0,0,0),0,0,WIDTH)
for key,col in layers.items():
    for other in layers.values():show(other,col==other)
    sc.render.filepath=str(OUT/(key+'.png'))
    bpy.ops.render.render(write_still=True)

# Validate crop margins and alpha, including the bottom edge at every end of
# the approved 4:3–~21:9 viewport / parallax range. No Unity used here.
params={
    'supportedAspect':[1.333333,2.4],
    'atlasUnits':[WIDTH,HEIGHT],
    'pixels':list(SIZE),
    'format':'sRGB straight alpha, clamp wrap, bilinear, no mipmaps',
    'passOrder':['DaySky','FarHighrise','NearHighrise'],
    'cameraDepth':[57,55,53],
    'phaseOffsetY':{'DaySky':[0,0], 'FarHighrise':[-.024,.09], 'NearHighrise':[-.057,.30]},
    'cameraDragX':{'DaySky':0,'FarHighrise':.09,'NearHighrise':.17},
    'maxNormalisedDrag':.40,
    'license':'Original DropIt authoring; no third-party art.',
    'renderOnly':True,
}
report={}
imgs={}
for col in layers.values():show(col,False)
for key in layers:
    f=OUT/(key+'.png')
    image=bpy.data.images.load(str(f),check_existing=True)
    imgs[key]=image
    ix,iy=map(int,image.size)
    assert (ix,iy)==SIZE
    assert image.channels==4 and image.alpha_mode=='STRAIGHT'
    pixels=image.pixels[:]
    def coverage(x,z):
        j=round((x/WIDTH+.5)*(ix-1))
        k=round((z/HEIGHT+.5)*(iy-1))
        assert 0<j<ix-1 and 0<k<iy-1, (key,x,z,j,k)
        return pixels[(k*ix+j)*4+3]
    bottom=1.;top=1.
    for i in range(21):
        t=i/20
        a,b=params['phaseOffsetY'][key]
        offset=a+(b-a)*t
        for aspect in params['supportedAspect']:
            for drag in (-params['maxNormalisedDrag'],0,params['maxNormalisedDrag']):
                x=drag*params['cameraDragX'][key]
                for sample in range(13):
                    pos=-aspect+2*aspect*sample/12-x
                    bottom=min(bottom,coverage(pos,-1-offset))
                    top=min(top,coverage(pos,1-offset))
    if key=='DaySky':assert bottom>.995 and top>.995, (key,bottom,top)
    else:assert coverage(-.5,1.2)<.01,(key,coverage(-.5,1.2))
    report[key]=dict(bytes=f.stat().st_size, sha256=hashlib.sha256(f.read_bytes()).hexdigest(),
        skyCoverageRequired=key=='DaySky', hasTransparentSky=key!='DaySky')
    if key=='DaySky':
        # No holes inside the sky, including where transparent cloud shapes overlap.
        inner_alpha=(pixels[(row*ix+column)*4+3] for row in range(3,iy-3) for column in range(3,ix-3))
        assert min(inner_alpha)>.995, 'sky is not fully opaque beneath the cloud bank'
    image.pack()
    image.filepath='//../../Game/Assets/DropIt/Resources/DropItTowerSky/'+f.name
(SRC/'Backdrop.json').write_text(json.dumps(params,indent=2)+'\n')
(SRC/'BackdropCheck.json').write_text(json.dumps({
    'format':bpy.app.version_string,'shapes':{'far':len(far),'near':len(front)},
    'layers':report,'phaseProbesPerLayer':21*2*3*13*2,
    'bytesRGBA8Uncompressed':len(layers)*SIZE[0]*SIZE[1]*4,
    'nativeUnity':False},indent=2)+'\n')

def proof_scene():
    # A matched multi-storey mock composed of the actual existing Blender
    # cutaways, washer and slab. Its setting is not a Unity screenshot.
    stage=collection('Proof only · reference rooms & washer')
    def load(library,names):
        with bpy.data.libraries.load(str(library),link=False) as (available,batch):
            for name in names:assert name in available.objects,(name,library.name)
            batch.objects=list(names)
        return dict(zip(names,batch.objects))
    def copy(o,x=0,z=0,mat=Matrix.Identity(3)):
        duplicate=o.copy();duplicate.name='Proof '+o.name
        stage.objects.link(duplicate);duplicate.location=V((x,0,z))+mat@o.location
        duplicate.rotation_euler=mat.to_euler();duplicate.hide_viewport=False
        duplicate.hide_render=False;duplicate.hide_set(False)
        return duplicate
    old=load(BASE/'ArtSource/Wave0/DropIt.blend',
             ['Washer_Body','Washer_Door','Sock','Slab_Intact','Office_Back','Office_Chair','Office_Cabinet','Office_Plant'])
    exec_names=['Office_Back','Office_Chair','Office_Cabinet','Office_Plant','Desk_Left','Desk_Right',
                'Desk_LegLeft','Desk_LegRight','Desk_Lamp','Desk_Mug','Desk_Papers']
    upper=load(BASE/'ArtSource/Wave06/ExecutiveSuite.blend',exec_names)
    apartment_names=['Apartment_Back','Apartment_Settee','Apartment_Bookcase','Apartment_Tea',
                      'Apartment_Lamp','Apartment_Window','Apartment_Gallery']
    home=load(BASE/'ArtSource/Wave07Apartment/Apartment.blend',apartment_names) if (BASE/'ArtSource/Wave07Apartment/Apartment.blend').is_file() else old
    for z in range(0,-37,-6):
        for j in range(-2,3):copy(old['Slab_Intact'],j*2.4,z)
        room=upper if z==0 else home if z in (-6,-24) else old
        for k,o in room.items():
            if k.startswith(('Apartment','Office','Desk')):copy(o,z=z)
    R=Matrix.Rotation(math.radians(-9),3,'Y')@Matrix.Rotation(math.radians(-12),3,'Z')
    washer=[copy(old[k],z=7.21,mat=R) for k in ('Washer_Body','Washer_Door','Sock')]
    washer_home=[o.location.copy() for o in washer]
    studio_src=SRC.parent/'Wave0/studio.py'
    exec(compile(studio_src.read_text(),str(studio_src),'exec'),globals())
    previous=sc.camera
    studio()
    bpy.data.objects.remove(previous,do_unlink=True)
    sc.render.film_transparent=False
    sc.render.image_settings.file_format='PNG'
    sc.cycles.samples=8
    fx=collection('Proof only · composited plates')
    quads={}
    for key in params['passOrder']:
        material,emissive=emitting(key+' opacity',cam_only=True)
        ns=material.node_tree.nodes; ls=material.node_tree.links
        image=ns.new('ShaderNodeTexImage');image.image=imgs[key];image.extension='EXTEND'
        ls.new(image.outputs['Color'],emissive.inputs['Color'])
        ls.new(image.outputs['Alpha'],next(n for n in ns if n.type=='MATH').inputs[1])
        name=key+' · camera plane'
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata([(-WIDTH/2,-HEIGHT/2,0),(WIDTH/2,-HEIGHT/2,0),(WIDTH/2,HEIGHT/2,0),(-WIDTH/2,HEIGHT/2,0)],
                         [],[[0,1,2,3]])
        uv=mesh.uv_layers.new()
        for v,(u,w) in zip(uv.data,[(0.,0.),(1.,0.),(1.,1.),(0.,1.)]):v.uv=(u,w)
        mesh.materials.append(material)
        o=bpy.data.objects.new(name,mesh);fx.objects.link(o);quads[key]=o

    def lighting(z):
        sc.objects['Key'].location.z=11+z
        sc.objects['Fill'].location.z=5+z
        sc.objects['Edge'].location.z=9+z

    def still(label,phase,z,aspect,w,half_height,drop,day):
        h=round(w/aspect)
        actual=w/h
        cam=camera('Upper tower',(0,.0,z),9,4,2*half_height*actual,34)
        for i,k in enumerate(params['passOrder']):
            a,b=params['phaseOffsetY'][k]
            d=a+(b-a)*phase
            o=quads[k]
            o.parent=cam
            o.location=(0,d*half_height,-params['cameraDepth'][i])
            o.scale=(half_height,half_height,1)
            o.hide_render=not day
        for i,o in enumerate(washer):o.location=washer_home[i]+V((0,0,drop))
        lighting(z)
        sc.render.resolution_x=w;sc.render.resolution_y=h
        sc.render.filepath=str(PROOF/(label+'.png'))
        bpy.ops.render.render(write_still=True)

    still('TowerSky-top-cobalt',0,-.62,1.6,1440,10.72,0,False)
    still('TowerSky-top-daytime',0,-.62,1.6,1440,10.72,0,True)
    if 'topOnly' not in sys.argv:
        still('TowerSky-bottom-daytime',.94,-19.8,1.6,1440,7.44,-24,True)
        still('TowerSky-ultrawide-daytime',.52,-10.0,2.4,1440,7.44,-16.6,True)
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
    sc.render.filepath='//../../Proof/TowerSky-top-daytime.png'

if 'proof' in sys.argv:proof_scene()
else:show(layers['NearHighrise'],True)
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'TowerSky.blend'),compress=True)
print('PASS: independent baked source planes and alpha coverage over the documented view range.',flush=True)

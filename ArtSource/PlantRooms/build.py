"""Author and export independent PlantRooms FBX plus optional gallery proof from sources."""
from pathlib import Path
import bpy,sys,json,uuid,math,itertools
S=Path(__file__).resolve().parent
B=S.parent.parent
O=B/'Game/Assets/DropIt/Art/PlantRooms'
P=B/'Proof/PlantRooms'
for p in (O,P):p.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S),str(S.parent/'Wave07Apartment')]
from meshkit import Part, V, linear, group_export, rot
from kit import all_parts,SWATCH,METAL,SMOOTH,B as box, C as cylinder
from placement import compose,validate,document,SHARED

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
mats={};pal=[]
for key,value in SWATCH.items():
    n='PT'+key;m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=linear(value)
    q=SMOOTH.get(key,.23);b=.09 if key in METAL else 0
    m.roughness=1-q;m.metallic=b
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=b;bs.inputs['Roughness'].default_value=1-q
    mats[n]=m
    pal.append(dict(name=n,hex=value,smoothness=q,metallic=b))
parts={p.name:p.final(mats) for p in all_parts()}
assert len(parts)==15
export=group_export('PlantRooms',list(parts.values()),O,S)
materials={m.name for o in parts.values() for m in o.data.materials}
(O/'palette.json').write_text(json.dumps({'materials':[m for m in pal if m['name'] in materials]},ensure_ascii=False,indent=2)+'\n')
(S/'PlantRooms-sockets.json').write_text(json.dumps(document(),ensure_ascii=False,indent=2)+'\n')

def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:plantrooms-v1/'+name).hex

orig=B/'Game/Assets/DropIt/Art/BelowDeck/BelowDeck.fbx.meta'
lines=orig.read_text().splitlines();lines[1]='guid: '+guid('PlantRooms.fbx')
(O/'PlantRooms.fbx.meta').write_text('\n'.join(lines)+'\n')
(O/'palette.json.meta').write_text('fileFormatVersion: 2\nguid: '+guid('palette.json')+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(O.parent/'PlantRooms.meta').write_text('fileFormatVersion: 2\nguid: '+guid('PlantRooms')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
ours=json.loads((S/'PlantRooms-audit.json').read_text());shared=json.loads((S.parent/'BelowDeck/BelowDeck-audit.json').read_text())
report=validate(ours,shared);(P/'Placement.json').write_text(json.dumps(report,indent=2)+'\n');print('PLANT ROOMS:',report,flush=True)

# Preview uses shared BelowDeck parts but never exports/clones them into PlantRooms.fbx.
source=sc.collection.children['PlantRooms'];source.hide_viewport=True;source.hide_render=True
stage=bpy.data.collections.new('Proof only - native-scale staging')
sc.collection.children.link(stage)
with bpy.data.libraries.load(str(S.parent/'BelowDeck/BelowDeck.blend'),link=False) as (available,load):
    assert set(SHARED)<=set(available.objects)
    load.objects=list(SHARED)
props={**parts,**{o.name:o for o in load.objects}}
with bpy.data.libraries.load(str(S.parent/'Wave0/DropIt.blend'),link=False) as (available,load):
    load.objects=['Washer_Body','Washer_Door','Sock']
washer=load.objects

def shell_place(poses,hero=False):
    for ob in list(stage.objects):bpy.data.objects.remove(ob,do_unlink=True)
    def add(o,n,p):
        c=o.copy();c.name=n;c.location=p;c.hide_render=False;c.hide_viewport=False
        stage.objects.link(c);return c
    for p in poses:
        x,y,z=p['xyz'];add(props[p['asset']],'Proof.'+p['id'],(x,z,y))
    deck=Part('Proof concrete deck only')
    box(deck,(0,.75,-.318),(12,4.2,.65),'Rock',.031)
    box(deck,(0,.752,-.052),(12,4.2,.102),'Warm',.009)
    box(deck,(0,-1.342,-.502),(11.94,.035,.025),'Drip',.005)
    for j in range(-4,5):cylinder(deck,(j*1.25,-1.366,-.309),.023,.020,'Dry',(0,1,0),n=10,b=.002)
    o=deck.final(mats);stage.objects.link(o);sc.collection.objects.unlink(o)
    if hero:
        R=rot('Y',7);shift=V((.15,0,2.52))
        for w in washer:
            h=add(w,'Proof.'+w.name,shift+R@w.location);h.rotation_euler=R.to_euler()

def pick(phase,key):
    for seed,ordinal in itertools.product(range(512),range(4)):
        style,mirror,placed,empty=compose(seed,phase,ordinal)
        if key==style and not mirror:return placed,(seed,ordinal)
    raise ValueError((phase,key))

sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=True
sc.render.image_settings.file_format='PNG';sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
world=bpy.data.worlds.new('Plant room proof only · slate sweep');sc.world=world;world.use_nodes=True
nodes=world.node_tree.nodes; links=world.node_tree.links
bg=nodes.get('Background');bg.inputs[0].default_value=(.51,.59,.65,1);bg.inputs[1].default_value=.49
view=nodes.new('ShaderNodeBackground');view.inputs[0].default_value=linear('#2F4248');view.inputs[1].default_value=.80
mix=nodes.new('ShaderNodeMixShader');rays=nodes.new('ShaderNodeLightPath')
links.new(rays.outputs['Is Camera Ray'],mix.inputs[0]);links.new(bg.outputs[0],mix.inputs[1]);links.new(view.outputs[0],mix.inputs[2])
links.new(mix.outputs[0],nodes['World Output'].inputs[0])
for n,p,t,size,power,rgb in (
 ('Soft utility key',(-4.3,-4.7,8.0),(0,1.3,1.9),6,1200,(1,.90,.76)),
 ('Cool grounded edge',(5.8,-1.8,5.6),(0,1.54,2.1),6.5,1020,(.72,.91,1.0)),
 ('Back room tarnish',(.6,3.8,10.2),(0,2.2,0),5.7,950,(1,.83,.62))):
    d=bpy.data.lights.new(n,'AREA');d.shape='DISK';d.size=size;d.energy=power;d.color=rgb
    o=bpy.data.objects.new(n,d);sc.collection.objects.link(o);o.location=p;o.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Native cutaway consultation');cam.type='ORTHO';co=bpy.data.objects.new(cam.name,cam);sc.collection.objects.link(co);sc.camera=co

def shot(name, target=(0,.7,2.36), w=13.86,x=1410,y=750,az=9,el=4,render=False):
    a=math.radians(az);e=math.radians(el);v=V((math.sin(a)*math.cos(e),-math.cos(a)*math.cos(e),math.sin(e)))
    co.location=V(target)+v*36;co.rotation_euler=(-v).to_track_quat('-Z','Y').to_euler();cam.ortho_scale=w
    sc.render.resolution_x=x;sc.render.resolution_y=y
    sc.render.filepath=str(P/(name+'.png'))
    if render:bpy.ops.render.render(write_still=True)

study=[(f,k,*pick(f,k)) for f,k in [('server','aisle'),('server','crossconnect'),('maintenance','pressure'),('maintenance','workshop')]]
(P/'CaptureSeeds.json').write_text(json.dumps({tag:dict(family=f,seed=pick[0],ordinal=pick[1]) for f,tag,_,pick in study},indent=2)+'\n')
if 'preview' in sys.argv:
    for i,(f,tag,p,_) in enumerate(study):
        shell_place(p,i in (0,2))
        shot(f'PlantRooms-{i+1:02d}-{tag}',render=True)
    shell_place(study[2][2]);shot('PlantRooms-05-patina',target=(-3.23,1.99,.74),w=4.07,x=1190,y=675,az=12,el=12,render=True)
    shell_place(study[0][2]);shot('PlantRooms-06-rack',target=(-2.97,1.96,1.86),w=3.60,x=1170,y=1070,az=12,el=1,render=True)

shell_place(study[0][2],True);shot('PlantRooms-01-aisle')
sc.render.filepath='//../../Proof/PlantRooms/PlantRooms-01-aisle.png'
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active;v.overlay.show_overlays=False;v.shading.type='MATERIAL'
            v.region_3d.view_perspective='CAMERA';v.region_3d.view_camera_zoom=15
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(S/'PlantRooms.blend'),compress=True)

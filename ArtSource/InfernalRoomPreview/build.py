"""Build the optional 381-storey campaign’s rear-only Deep.Last room art.

Two original façade modules plus the exact three already-certified docket
meshes. No physical shell, rig, light or 3D clerk duplicate is exported.
"""
from pathlib import Path
import bpy,sys,json,uuid,math
S=Path(__file__).resolve().parent
R=S.parent.parent
D=S.parent/'InfernalDocket'
G=R/'Game/Assets/DropIt/Art/InfernalRoomPreview'
G.mkdir(parents=True,exist_ok=True)
sys.path[:0]=[str(S.parent/'Wave07Apartment')]
from meshkit import Part,linear,rot,group_export
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC';sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
name='InfernalRoomPreview'
docket=json.loads((D/'InfernalDocket-sockets.json').read_text())
docket_names=[s['mesh'] for s in docket['parts']]
with bpy.data.libraries.load(str(D/'InfernalDocket.blend'),link=False) as (available,source):
    assert set(docket_names)<=set(available.objects)
    source.objects=list(docket_names)
old=list(source.objects)
for o in old:
    sc.collection.objects.link(o);o.hide_render=False;o.hide_viewport=False;o.hide_set(False)
assert {o.name for o in old}==set(docket_names)
shaders={
    'Char':('#251623',.82,0), 'Stone':('#422735',.77,0),
    'High':('#66414A',.69,0), 'Burnt':('#83444A',.75,0),
    'Steel':('#4B3645',.44,0), 'Rivet':('#8C5D5C',.49,0),
    'Shadow':('#241624',.91,0), 'Oxblood':('#532A37',.87,0),
    'Copper':('#AA6450',.62,0), 'Ash':('#4C2B3C',.69,0),
    'Ember':('#E97335',.66,.35), 'Gold':('#FFA14C',.50,.50),
}
mats={}
for k,(color,rough,em) in shaders.items():
    ma=bpy.data.materials.new('IFV'+k);ma.use_nodes=True;ma.roughness=rough;ma.diffuse_color=linear(color)
    bs=ma.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=ma.diffuse_color
    bs.inputs['Roughness'].default_value=rough
    if em:
        bs.inputs['Emission Color'].default_value=ma.diffuse_color;bs.inputs['Emission Strength'].default_value=em
    mats[k]=ma
deck=Part('IF_Vestibule')
def box(p,s,c,b=.026,R=None,n=2):deck.box(p,s,c,b,n,R)
def f(q,d0,d1,c,side=None):deck.poly(q,-d1,-d0,c,R=rot('X',90),side=side)
def tie(x,z,d,co='Rivet',r=.058):deck.cyl((x,d,z),r,.022,co,(0,1,0),9,.005)
def reinforcement(cx,w,base,top,depth):
    # A true cutout in the silhouette, not a cheap dark rectangle: projecting
    # divided iron reveal with stubby piers and a clearly beveled arch.
    x0=cx-w/2;x1=cx+w/2
    pts=[(x0,base),(x0,top-1.10),(x0+.38,top-.53),(x0+.98,top),(x1-.93,top),
         (x1-.34,top-.54),(x1,top-1.07),(x1,base)]
    q=.270
    inside=[(x0+q,base),(x0+q,top-1.18),(x0+.592,top-.739),(x0+1.052,top-.273),
            (x1-1.016,top-.273),(x1-.56,top-.733),(x1-q,top-1.15),(x1-q,base)]
    for i,((a,b),(c,d)) in enumerate(zip(pts[:-1],pts[1:])):
        (x,y),(u,v)=inside[i],inside[i+1]
        f([(a,b),(c,d),(u,v),(x,y)],depth-.18,depth+.20,
          'High' if i in (0,5) else 'Burnt' if i in (2,4) else 'Steel','Char')
        px=(a+c+x+u)*.25;pz=(b+d+y+v)*.25
        tie(px,pz,depth-.188)
    f(inside,depth+.196,depth+.228,'Shadow','Char')
    return inside
# Main rear wall breaks into tall deep piers. Keep the very dark center
# behind the gameplay silhouette, brighter concentrated at two side sockets.
box((0,2.651,2.64),(11.54,.158,5.24),'Char',.065)
for i in range(6):
    y=.435+i*.865
    shift=-.16 if i%2 else .16
    for j in range(6):
        x=(j-2.5)*1.76+shift
        box((x,2.539,y),(1.72,.122,.838),('Stone','Ash','Oxblood')[(2*j+i)%3],.1,R=rot('Y',((-1)**i)*.22))
# Basalt cheeks outside the transit aisle; prevent the gray-stock shadow from
# looking like a floating diorama.
for s in (-1,1):
    for k in range(6):
        z=.461+k*.868
        x=s*(5.546+.012*math.sin(1.43*k))
        f([(x-s*.258,z-.429),(x+s*.193,z-.424),(x+s*.219,z-.205),(x+s*.216,z+.408),
           (x-s*.182,z+.418),(x-s*.241,z+.331)],1.253,2.683,
          ('Stone','High','Ash')[(k+int(s+1))%3],'Char')
    # Straight embedded pipes frame the large back-office bay, not the lane.
    deck.tube([(s*5.332,2.30,.16),(s*5.372,2.25,1.66),(s*5.332,2.26,3.54),
               (s*5.373,2.29,4.87),(s*4.85,2.34,5.096),(s*4.47,2.36,5.186)],
              [.083,.136,.139,.136,.105,.085],'Copper',10)
    for k in (1.3,2.84,4.21):
        deck.cyl((s*5.336,2.237,k),.194,.118,'Steel',(0,0,1),12,.01)
# Second independent mounting key: cast freight gate in front of the shell.
wall=deck
deck=Part('IF_RecordsGate')
# Archive freight gate left: long narrow cast grille, heavy threshold and
# imagined hanging paper trays. No corresponding callable interaction.
reinforcement(-2.51,4.74,.387,5.07,2.223)
box((-2.49,2.123,.281),(4.34,.71,.265),'Char',.053)
box((-2.51,1.968,4.38),(3.668,.29,.097),'Copper',.020)
for j in range(7):
    x=-4.211+j*.554
    box((x,2.306,2.206),(.278,.107,3.388),'Stone' if j%2 else 'Ash',.038)
    box((x+.08,2.232,2.11),(.061,.098,2.91),'Shadow',.013)
    tie(x,3.82,2.235,'Steel',r=.049)
for z in (1.2,2.55,3.806):
    box((-2.52,2.164,z),(3.94,.118,.145),'Steel',.034)
# Small backlit seam just above the plinth, not glowing platforms.
box((-2.56,2.17,.537),(3.68,.083,.101),'Ember',.014)
for i in range(8):
    x=-4.224+i*.424
    box((x,2.11,.552),(.117,.136,.201),'Steel',.020,R=rot('Y',-22))
records=deck
deck=wall
# Second arch behind the actual little mounted room on the right, with
# deeply set lost-records rack/sparks above; all finished faces stay rear-only.
reinforcement(3.43,4.12,.390,4.92,2.437)
box((3.45,2.271,2.785),(3.03,.168,.52),'Ash',.043)
box((3.39,2.162,2.821),(2.80,.095,.102),'Copper',.020)
for i in range(6):
    x=2.24+i*.445
    box((x,2.163,3.284),(.142,.075,.687),'Steel' if i%2 else 'Burnt',.029,R=rot('Y',-9))
    tie(x,3.508,2.11,'Rivet',.042)
# Desaturate the middle buttress (behind playable silhouette); only two real
# fissured islands concentrate heat near room cabinetry.
box((.31,2.578,2.64),(.612,.292,5.160),'Stone',.09)
for x,z,s in [(-5.279,2.27,-1),(-4.83,1.14,-1),(5.134,3.25,1),(4.980,4.822,1)]:
    deck.tube([(x,2.275,z-.30),(x+s*.08,2.242,z-.11),
               (x-s*.086,2.241,z+.06),(x-s*.026,2.243,z+.26),
               (x+s*.093,2.273,z+.40)], [.009,.025,.023,.013,.003],'Ember',6)

for p in (deck,records):p.m=[mats[k].name for k in p.m]
palette={v.name:v for v in mats.values()}
produced=[deck.final(palette),records.final(palette)]
# Artist code uses compact palate names; the compiled palette namespaces
# leave existing Deep, InfernalOffice and other stock materials untouched.
group_export(name,produced+old,G,S)
used={m.name for o in produced+old for m in o.data.materials}
style=json.loads((D/'palette.json').read_text())['materials']
style += [dict(name='IFV'+k,hex=color,smoothness=round(1-rough,3),metallic=0,emissionMultiplier=em)
          for k,(color,rough,em) in shaders.items()]
(G/'palette.json').write_text(json.dumps({'materials':[s for s in style if s['name'] in used]},indent=2)+'\n')
assert used=={s['name'] for s in style if s['name'] in used}
render_index={
 'witnessBase':'0867d6f981024ab3950e87376ab273ea3170657d',
 'only':'CampaignPhase.Deep.Last, when complete and explicitly requested',
 'mounts': [dict(mesh=o.name,xyz=[0,0,0],scale=[1,1,1]) for o in produced]+docket['parts'],
 'stockFallback':'DY_Fossil + left rib + seven original infernal mounts',
 'dispatcher':'Tags IF_Vestibule and IF_RecordsGate; no duplicated clerk model in preview',
 'physics':'none; rear presentation only',
}
(S/'Mounts.json').write_text(json.dumps(render_index,ensure_ascii=False,indent=2)+'\n')
def guid(key):return uuid.uuid5(uuid.NAMESPACE_URL,'dropit-art:infernal-room-preview-v1/'+key).hex
lines=(R/'Game/Assets/DropIt/Art/InfernalOffice/InfernalOffice.fbx.meta').read_text().splitlines();lines[1]='guid: '+guid('room.fbx')
(G/(name+'.fbx.meta')).write_text('\n'.join(lines)+'\n')
(G/'palette.json.meta').write_text('fileFormatVersion: 2\nguid: '+guid('palette.json')+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(G.parent/(name+'.meta')).write_text('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(S/(name+'.blend')),compress=True)

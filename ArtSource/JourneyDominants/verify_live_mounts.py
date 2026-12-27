"""Prove the managed pilot's actual exported poses with cold Blender FBX triangles. No Unity launch."""
from itertools import product
import json,sys
from math import cos,radians,sin,sqrt
from pathlib import Path
import bpy
from mathutils.bvhtree import BVHTree
P=Path(__file__).resolve().parents[2]/'Game/Assets/DropIt/Art'
source=Path(sys.argv[sys.argv.index('--')+1]);export=json.loads(source.read_text())

def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(P/path));bpy.context.view_layer.update()
    def xyz(v):return (v.x,v.z,v.y)
    items={}
    for o in bpy.context.scene.objects:
        if o.type!='MESH':continue
        o.data.calc_loop_triangles()
        items[o.name]=([xyz(o.matrix_world@v.co) for v in o.data.vertices],
                       [tuple(reversed(t.vertices)) for t in o.data.loop_triangles],xyz(o.matrix_world.translation))
    return items

def move(g,x=0.,y=0.,z=0.,xy=1.,depth=1.,yaw=0.):
    c=cos(radians(yaw));s=sin(radians(yaw))
    return ([(x+a*xy*c+k*depth*s,y+b*xy,z-a*xy*s+k*depth*c) for a,b,k in g[0]],g[1])

def bvh(g):return BVHTree.FromPolygons(*g[:2],all_triangles=True,epsilon=.003)

def sb(g):return [tuple(f(q) for q in zip(*g[0])) for f in (min,max)]

def nudge(g,x,z,asked):
    a,b=sb(g)
    d=min(5.80-b[0]-x,max(-5.80-a[0]-x,asked))
    return 0 if a[2]+z<1.17 and a[0]+x+d<4.15 and b[0]+x+d>-4.15 else d

def relocate(g,new):return move(g,*(a-b for a,b in zip(new,g[2])))

prim=load('JourneyDominants/JourneyDominants.fbx')
deep=load('DeepJourney/DeepJourney.fbx');office=load('Wave0/Office.fbx');desk=load('Wave0/Desk.fbx')
hotel=load('Wave07Executive/HotelRoom.fbx');apt=load('Wave07Apartment/Apartment.fbx')
lower={'DV_RootUndercut':'DY_Roots','DV_GeodeFins':'DY_Cave','DV_FossilSkull':'DY_Fossil',
       'DV_BasaltFan':'DY_Mantle','DV_PumiceCliff':'DY_Mantle','DV_LavaSlot':'DY_Mantle'}
min_z=3.;max_z=0;min_gap=3.;pairs=0;poses=0

# A partial export must not report a green placement audit.
expected={(n,i,s) for n,layouts in [('DV_OfficeIsland',1),('DV_HotelNiche',2),('DV_HomeChaise',3)]
          for i in range(layouts) for s in (0,1)}
expected.update((n,-1,s) for n in lower for s in (0,1))
actual={(r['name'],r['pose'],r['side']) for r in export['poses']}
assert actual==expected and len(export['poses'])==len(expected)
assert set(prim)=={n for n,_,_ in expected}

for row in export['poses']:
    n=row['name'];original=row['original'];style=row['pose'];f=prim[n]
    actual=move(f,*(row[k] for k in ('x','y','z','xy','depth','yaw')))
    lo,hi=sb(actual);a=bvh(actual)
    assert 1.28<lo[2]<hi[2]<2.75 and -5.70<lo[0]<hi[0]<5.70 and 0.008<lo[1]<hi[1]<5.15,(n,lo,hi)
    if n=='DV_OfficeIsland':
        # OffsetA/B from true 5x5 range. Test the shelf without recreating the
        # old cabinet, current central art fixture at every allowed rail X.
        assert original=='Office_Cabinet'
        context=[('Office_Back',office['Office_Back'])]
        ch=office['Office_Chair'];x,y,z=ch[2];dz=2.01-z
        plant=office['Office_Plant']
        for i in range(-2,3):
            context.append((f'Office_Chair slot {i}',move(ch,3+nudge(ch,3,dz,i*.34),0,dz)))
            context.append((f'Office_Plant slot {i}',move(plant,nudge(plant,0,1.82,i*.27),0,1.82)))
        for dx in (-1.2,0,1.2):
            context.extend((f'{name} rail {dx}',move(src,x=dx)) for name,src in desk.items())
        # Entire animated chair stroke, conservatively including any yaw and
        # max shove; leaves are on the opposite side, and desk top is Z~0.
        max_radius=max(sqrt((v[0]-x)**2+(v[2]-z)**2) for v in ch[0]);
        assert max_radius+x+3+2*.34+1.88*.18*1.037<lo[0],(n,max_radius,x,lo[0])
    elif n=='DV_HotelNiche':
        assert original=='Hotel_Bed'
        alternates={'Hotel_Console':3.72,'Hotel_Lamp':-4.38,'Hotel_Luggage':2.03}
        context=[(name,move(src,x=alternates[name]-src[2][0]) if style==1 and name in alternates else src)
                 for name,src in hotel.items() if name!=original]
    elif n=='DV_HomeChaise':
        assert original=='Apartment_Settee'
        poses_by_name={r['name']:tuple(r[k] for k in ('x','y','z')) for r in export['apartment'][style]}
        context=[(name,relocate(src,poses_by_name[name]) if name in poses_by_name else src)
                 for name,src in apt.items() if name!=original]
    else:
        assert original is None
        # Exactly one unchanged wall shell; the previous decorative prop is
        # absent from this branch of CampaignArt.Plan, not stacked in front.
        context=[(lower[n],deep[lower[n]])]
    for key,other in context:
        cross=a.overlap(bvh(other))
        assert not cross,(n,style,row['side'],key,len(cross))
        # Check tiny motion/float tolerance too, not only exact grazing pose.
        for dx,dy,dz in ((.002,0,0),(-.002,0,0),(0,0,.002),(0,0,-.002),(0,-.002,0)):
            assert not bvh(move(actual,dx,dy,dz)).overlap(bvh(other)),(n,style,row['side'],key,dx,dy,dz)
        pairs+=1
    poses+=1
    min_z=min(min_z,lo[2]);max_z=max(max_z,hi[2]);min_gap=min(min_gap,lo[2]-1.24)
report={'mountedPoses':poses,'exactNonIntersectingPairs':pairs,'toleranceReruns':pairs*5,
        'rearDepthMin':round(min_z,6),'rearDepthMax':round(max_z,6),
        'rearReserveBeyond1Point24':round(min_gap,6),'nativePlayer':False}
print('PASS campaign static mount geometry and chair bound: '+json.dumps(report,sort_keys=True))

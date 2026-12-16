"""Projected native-camera clearances in the saved Blender proof scene.

Ray count is measured in Blender at the real composition/scale, not through
Unity. Counts are conservative first visible samples, not HUD or gameplay.
"""
import bpy,json,sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from bpy_extras.object_utils import world_to_camera_view

sc=bpy.context.scene
assert sc.camera.data.type=='ORTHO'
S=Path(__file__).resolve().parent
colls=sc.collection.children
art=colls['Proof B • Infernal Docket preview mounts']
stock=colls['Proof Context • Original Fossil, washer and slab']
claim={}
n=0
for width,height in ((640,480),(1280,720),(1600,900)):
    sc.render.resolution_x=width;sc.render.resolution_y=height;sc.camera.data.ortho_scale=2*7.44*width/height
    bpy.context.view_layer.update()
    camera=sc.camera
    fc=camera.data.view_frame(scene=sc)
    left,right=min(v.x for v in fc),max(v.x for v in fc)
    bottom,top=min(v.y for v in fc),max(v.y for v in fc)
    ray=camera.matrix_world.to_quaternion() @ Vector((0,0,-1))
    v=[];t=[];m=[]
    def add(o):
        base=len(v);v.extend(o.matrix_world @ x.co for x in o.data.vertices)
        o.data.calc_loop_triangles()
        for f in o.data.loop_triangles:
            t.append(tuple(base+i for i in f.vertices));m.append((o.name,o.data.materials[f.material_index].name))
    for o in art.objects:add(o)
    bare=BVHTree.FromPolygons(v,t,all_triangles=True)
    view=[world_to_camera_view(sc,camera,p) for p in v]
    for o in stock.objects:add(o)
    full=BVHTree.FromPolygons(v,t,all_triangles=True)
    lo=(max(0,int(min(p.x for p in view)*width)-1),max(0,int(min(p.y for p in view)*height)-1))
    hi=(min(width,int(max(p.x for p in view)*width)+2),min(height,int(max(p.y for p in view)*height)+2))
    match={};total={}
    for x in range(lo[0],hi[0],2):
        for y in range(lo[1],hi[1],2):
            pos=camera.matrix_world @ Vector((left+(right-left)*(x+.5)/width,bottom+(top-bottom)*(y+.5)/height,-.1))
            _,_,i,_=bare.ray_cast(pos,ray)
            if i is None:continue
            k,c=m[i]
            _,_,j,_=full.ray_cast(pos,ray)
            labels=[k.removeprefix('Proposed ')]
            if c in ('IFRSign','IFRLava','IFRSpark'):labels.append(c)
            for s in labels:
                total[s]=total.get(s,0)+1
                if i==j:match[s]=match.get(s,0)+1
    assert min(match.get(n,0) for n in ('IFR_AshGate','IFR_ReturnBank','IFR_Window666'))>70,(width,match)
    assert all(match.get(n,0)>=.96*total.get(n,0)>0 for n in ('IFRSign','IFRLava')),(width,match,total)
    claim[f'{width}x{height}']={k:{'visibleSamples':match.get(k,0),'unoccludedSamples':total[k]} for k in sorted(total)}
report=dict(camera='4/-9 stock cutaway recreation, 7.44m orthographic vertical half-height, 34m offset',
    frameStepPixels=2,visibilityOutOfGame=True,matteGlassOpaque=True,
    regards='first ray hit of actual projected model triangles, compared against identical stock context minus room props',
    viewports=claim)
out=Path(sys.argv[sys.argv.index('--')+1])
out.write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps(report,indent=2))

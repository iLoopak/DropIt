"""Conservative triangle/rotated-body clearance on exported production meshes.

Only generated exterior geometry is included (not stock Unity prefab meshes).
Shrink the washer box by 8–12 cm to ignore touching the real roof/slope and
screen-space detail. Actual model bounding dimensions are 2 x 2.10 x 1.846 m.
Checks all sampled route poses incl. launch, midpoint, slope joins and roof.
Usage: python3 Tests/check_excursion_clearance.py outside-scenes/*.json
Requires NumPy for fast broadphase. No physics, asset or source modification.
"""
import json,sys,math,pathlib
import numpy as np
HALF=np.array([.92,.94,.82])
BOX=np.eye(3)
def rotation(roll,yaw):
    z,y=np.radians([roll,yaw])
    cz,sz,cy,sy=np.cos(z),np.sin(z),np.cos(y),np.sin(y)
    return np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])
def intersects(tris):
    # Separating-axis theorem: box normals, triangle normal and all nine
    # edge crossed box axes. Compute the three points in body-local axes.
    e=np.roll(tris,-1,axis=1)-tris
    n=np.cross(e[:,0],e[:,1])[:,None,:]
    ax=np.concatenate([np.broadcast_to(BOX,(len(tris),3,3)),n,np.cross(e[:,:,None,:],BOX[None,None,:,:]).reshape(-1,9,3)],axis=1)
    proj=np.einsum('tav,tpv->tap',ax,tris)
    rad=np.sum(np.abs(ax)*HALF,axis=-1)
    tiny=1e-8*np.maximum(1,rad)
    sep=(proj.min(axis=-1)>rad+tiny)|(proj.max(axis=-1)<-rad-tiny)
    return ~sep.any(axis=-1)
def blocked(tris,lo,hi,start,end):
    delta=end-start;length=np.linalg.norm(delta);direction=delta/max(1e-10,length)
    cand=np.where(((hi>=np.minimum(start,end))&(lo<=np.maximum(start,end))).all(axis=1))[0]
    t=tris[cand]
    if not len(t):return False
    # Moller-Trumbore, two-sided. Ignore geometry at the destination itself
    # (the conservative body-volume test handles interior intersections).
    e1=t[:,1]-t[:,0];e2=t[:,2]-t[:,0]
    h=np.cross(np.broadcast_to(direction,e2.shape),e2);det=np.einsum('ij,ij->i',e1,h)
    good=np.abs(det)>1e-10
    inv=np.zeros_like(det);np.divide(1,det,out=inv,where=good)
    s=start-t[:,0];u=inv*np.einsum('ij,ij->i',s,h)
    q=np.cross(s,e1);v=inv*np.einsum('j,ij->i',direction,q)
    distance=inv*np.einsum('ij,ij->i',e2,q)
    return bool(np.any(good&(u>=0)&(v>=0)&(u+v<=1)&(distance>.2)&(distance<length-.30)))
def visibility(path,tris,lo,hi):
    table=path.with_suffix(".camera.tsv")
    if not table.exists():return (0,0,0)
    blocked_all=0;partly=0;n=0
    for line in table.read_text().splitlines()[1:]:
        time,*values=map(float,line.split("\t"));start=np.array(values[:3]);end=np.array(values[3:])
        rays=[blocked(tris,lo,hi,start,end+np.array([dx,0,0])) for dx in [-.63,0,.63]]
        n+=1;partly+=int(any(rays));blocked_all+=int(all(rays))
        if all(rays):print(f"  full-vista occlusion at t={time:.3f}: all three body-width rays blocked")
    return n,partly,blocked_all
def check(path):
    data=json.loads(path.read_text())
    alltris=[];labels=[]
    for m in data["world"]:
        vs=np.asarray(m["vertices"],dtype=np.float64);fs=np.asarray(m["triangles"]).reshape(-1,3)
        alltris.append(vs[fs]);labels.extend([m.get("group","")+"/"+m["name"]]*len(fs))
    tris=np.concatenate(alltris);lo=tris.min(axis=1);hi=tris.max(axis=1)
    collisions=[];candidates=0
    for i,pose in enumerate(data["bodyposes"]):
        x,y,z,roll,yaw=pose;center=np.array([x,y,z]);R=rotation(roll,yaw)
        extent=np.abs(R)@HALF
        possible=np.where(((hi>=center-extent)&(lo<=center+extent)).all(axis=1))[0]
        if len(possible)==0:continue
        candidates+=len(possible)
        local=(tris[possible]-center)@R
        hit=possible[intersects(local)]
        # A visual intrusion at the last true roof impact can be intentional
        # ONLY if it is the roof plane and the body core touched its upper face.
        for h in hit:collisions.append((i,labels[h],list(tris[h].mean(axis=0).round(3))))
    print(f"{path.name}: {len(tris)} triangles, {len(data['bodyposes'])} rotated body poses, {candidates} broadphase checks, {len(collisions)} interior intersections.")
    for item in collisions[:8]:print(' ',item)
    views,partial,all_blocked=visibility(path,tris,lo,hi)
    print(f"  Wide-vista visibility: {views} live camera frames, {partial} with a partially occluded sampled body width, {all_blocked} with all three rays blocked.")
    return len(collisions)+all_blocked
files=[pathlib.Path(p) for p in sys.argv[1:]]
assert files,"pass exported scene JSON files"
count=sum(check(p) for p in files)
if count:raise SystemExit(f"interior intersects exterior scenery: {count}")
print("PASS: no exported exterior triangle intersects the conservatively shrunken rotated body interior; no wholly occluded sampled wide camera pose.")

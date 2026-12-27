"""Compare untouched K traces and physical faces; witness the new valley in exported geometry.
Usage: python Tests/check_excursion_valley09.py 08-scenes 09-scenes
The JSON inputs are from the ordinary ExcursionWorldAudit on both versions.
"""
import json, pathlib, sys
import numpy as np
old,new=map(pathlib.Path,sys.argv[1:3])
def strip(world,roofEnd):
    out=[]
    for m in world:
        if not m.get('group','').startswith('Západ · terasové') or m.get('surface'): continue
        v=np.asarray(m['vertices']); tris=v[np.asarray(m['triangles']).reshape(-1,3)]
        xy=np.isclose(tris[:,:,0,None],[-12.,-46.,roofEnd],rtol=0,atol=.0002).any(axis=-1)
        zz=np.isclose(tris[:,:,2,None],[-2.10,-1.78,-1.77,1.77,1.78,2.10],rtol=0,atol=.0002).any(axis=-1)
        for t in tris[(xy&zz).all(axis=1)]:
            out.append((m['name'],tuple(tuple(float(a) for a in vert) for vert in t)))
    return sorted(out)
def terrain(world,x,z):
    m=next(m for m in world if m.get('surface'));v=np.asarray(m['vertices'])
    t=v[np.asarray(m['triangles']).reshape(-1,3)];t=t[((t[:,:,0].min(axis=1)-1e-5<=x)&(t[:,:,0].max(axis=1)+1e-5>=x)&
           (t[:,:,2].min(axis=1)-1e-5<=z)&(t[:,:,2].max(axis=1)+1e-5>=z))]
    for a,b,c in t:
        A=np.array([[b[0]-a[0],c[0]-a[0]],[b[2]-a[2],c[2]-a[2]]])
        if abs(np.linalg.det(A))<1e-8:continue
        u,w=np.linalg.solve(A,np.array([x-a[0],z-a[2]]))
        if min(u,w,1-u-w)>-1e-5: return a[1]+u*(b[1]-a[1])+w*(c[1]-a[1])
    raise ValueError(f'No ground at {x},{z}')
n=0;west=0;gaps=[]
keys=['seed','camera','position','size','aspect','fov','pitch','yaw','body','washer','trajectory','bodyposes','roofY','door','landing','ribbon']
for p in sorted(new.glob('*.json')):
    v=json.loads(p.read_text());a=json.loads((old/p.name).read_text());n+=1
    assert all(v[k]==a[k] for k in keys),(p.name,'camera, body trajectory or event changed')
    if not p.name.startswith('svah'):continue
    west+=1;end=v['trajectory'][-1][0];A=strip(a['world'],end);B=strip(v['world'],end)
    assert len(A)==60 and A==B,(p.name,len(A),len(B))
    # Middle span at x=-55.2. The two measured contact planes always join
    # at x=-46 with the public immutable DoorY-4.5 / stock receiver height.
    x=-55.2;deck=v['launchY']-4.5+(v['roofY']-(v['launchY']-4.5))*(x+46)/(end+46)
    gap=deck-terrain(v['world'],x,0.0);gaps.append(gap)
    assert gap>16,(p.name,'central span is filled by terrain',gap)
    print(f'{p.name}: physical channel/curbs 60/60 identical; open gorge clearance {gap:.2f} m.')
assert west>=1 and n>=2
print(f'PASS: {n} same-seed camera and solver paths, {west*60}/{west*60} immutable channel faces. Central span above ground {min(gaps):.2f}–{max(gaps):.2f} m.')

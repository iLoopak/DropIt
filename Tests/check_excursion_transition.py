"""Ray-test actual exterior mesh at every measured 60Hz transfer frame.
This tests geometric visibility, not native Unity rendering or stock props.
Perspective rays originate at the real camera; orthographic rays are parallel.
Actual decorative roof plane is excluded exactly after the receiver rebase.
"""
import ctypes,json,pathlib,subprocess,sys,collections,os
import numpy as np
ROOT=pathlib.Path(__file__).parent
LIB=pathlib.Path(os.environ.get('DROPIT_RAY_LIB','/tmp/dropit-excursion-rays.so'))
if not LIB.exists() or LIB.stat().st_mtime < (ROOT/'excursion_transition_rays.cpp').stat().st_mtime:
    subprocess.run(['g++','-O3','-std=c++17','-shared','-fPIC',str(ROOT/'excursion_transition_rays.cpp'),'-o',str(LIB)],check=True)
lib=ctypes.CDLL(str(LIB));cptr=ctypes.c_void_p
lib.excursion_rays.argtypes=[cptr,cptr,cptr,ctypes.c_int,cptr,cptr,cptr,ctypes.c_int,cptr,cptr]
def ptr(a):return a.ctypes.data
body_offsets=np.array([[0,0,0],[-.60,0,0],[.60,0,0],[0,-.52,0],[0,.52,0]],dtype=np.float64)
def audit(path):
    world=json.loads(path.read_text());labels=[];verts=[];groups=[];roof=[];roof_tri=[]
    for i,m in enumerate(world):
        name=m['group']+'/'+m['name'];labels.append(name)
        vs=np.asarray(m['vertices'],dtype=np.float64);tri=vs[np.asarray(m['triangles']).reshape(-1,3)]
        is_roof='skutečná dopadová deska' in m['group']
        verts.append(tri);groups.extend([i]*len(tri));roof.extend([is_roof]*len(tri))
        if is_roof:roof_tri.append(tri)
    t=np.ascontiguousarray(np.concatenate(verts));g=np.asarray(groups,dtype=np.int32);r=np.asarray(roof,dtype=np.uint8)
    roof_data=np.concatenate(roof_tri).reshape(-1,3);roof_centre=roof_data.mean(axis=0);roof_y=roof_data[:,1].max()
    # Roof target is the actual front rim, also visible after the roof rebase.
    roof_target=np.array([round(roof_centre[0]),roof_y+.14,-1.80])
    table=path.with_name(path.name.replace('.world.json','.frames.tsv'))
    F=np.genfromtxt(table,delimiter='\t',names=True);first=F['rank'][0]
    active=F['active']>0;f=F[active];air=f['rank']==first;post=~air;ages=f['age'];duration=np.min(ages[post]) if np.any(post) else max(ages)
    endpoints=np.stack([f['px'],f['py'],f['pz']],axis=-1)[:,None,:]+body_offsets[None,:,:]
    cameras=np.stack([f['cx'],f['cy'],f['cz']],axis=-1)[:,None,:];forward=np.stack([f['fx'],f['fy'],f['fz']],axis=-1)[:,None,:]
    depth=np.sum((endpoints-cameras)*forward,axis=2,keepdims=True)
    starts=np.where(f['perspective'][:,None,None]>0,cameras,endpoints-depth*forward)
    starts=np.ascontiguousarray(starts.reshape(-1,3));ends=np.ascontiguousarray(endpoints.reshape(-1,3));allow=np.ascontiguousarray(np.repeat(air,5).astype(np.uint8));hits=np.empty(len(starts),dtype=np.int32);distance=np.empty(len(starts),dtype=np.float64)
    lib.excursion_rays(ptr(t),ptr(g),ptr(r),len(t),ptr(starts),ptr(ends),ptr(allow),len(starts),ptr(hits),ptr(distance))
    H=hits.reshape(-1,5);block=H>=0;segments={'all':np.ones(len(f),bool),'exterior':air,'final-approach':air&(ages>=duration-1.10),'post-contact':post,'post-first-half-second':post&(f['post']<=.5)}
    summary={};details=[];partial={}
    for mode,mask in [('normal',f['quiet']==0),('reduced',f['quiet']==1)]:
        for seg,q in segments.items():
            v=mask&q
            summary[mode+'/'+seg]=[int(v.sum()),int((v&block[:,0]).sum()),int((v&block.all(axis=1)).sum()),int((v&block.any(axis=1)).sum())]
        v=mask&post
        partial[mode]={'distribution_0_to_5_blocked':np.bincount(block[v].sum(axis=1),minlength=6).astype(int).tolist(),'hitGroups':dict(collections.Counter(labels[i] for i in H[v].ravel() if i>=0))}
        v=mask&post&block[:,0]
        for i in np.flatnonzero(v)[::max(1,int(v.sum()/10))]:
            row=f[i];centre=H[i,0];details.append({'mode':mode,'after':round(float(row['post']),4),'aspect':float(row['aspect']),'body': [float(row[k]) for k in ('px','py','pz')],'hit':labels[centre],'distance':round(float(distance[5*i]),2),'rayHit':(starts[5*i]+(ends[5*i]-starts[5*i])/np.linalg.norm(ends[5*i]-starts[5*i])*distance[5*i]).round(2).tolist()})
    # A receiving roof is marked precisely at its real plane. Trace that
    # point during the final 1.10s approach and first .65s transition.
    target=(air&(ages>=duration-1.10))|(post&(f['post']<=.65));q=f[target];o=np.stack([q['cx'],q['cy'],q['cz']],axis=-1);d=np.stack([q['fx'],q['fy'],q['fz']],axis=-1);e=np.broadcast_to(roof_target,o.shape).copy();st=np.ascontiguousarray(np.where(q['perspective'][:,None]>0,o,e-np.sum((e-o)*d,axis=1,keepdims=True)*d));en=np.ascontiguousarray(e);a=np.ascontiguousarray((q['rank']==first).astype(np.uint8));hs=np.empty(len(q),np.int32);dd=np.empty(len(q),np.float64)
    lib.excursion_rays(ptr(t),ptr(g),ptr(r),len(t),ptr(st),ptr(en),ptr(a),len(q),ptr(hs),ptr(dd))
    for mode,mask in [('normal',q['quiet']==0),('reduced',q['quiet']==1)]:summary[mode+'/roof-point']=[int(mask.sum()),int((mask&(hs>=0)).sum()),0,0]
    return {'route':path.name.split('.')[0],'triangles':len(t),'frames':len(F),'active':int(active.sum()),'summary':summary,'postOcclusionExamples':details,'postPartial':partial}
def main():
    root=pathlib.Path(sys.argv[1]);out=[];summs=collections.defaultdict(lambda:[0,0,0,0]);
    for path in sorted(root.glob('*.world.json')):
        q=audit(path);out.append(q);d=q['route'].split('-')[-1]
        for k,v in q['summary'].items():summs[d+'/'+k]=[a+b for a,b in zip(summs[d+'/'+k],v)]
        print(q['route'],q['summary']['normal/post-contact'],q['summary']['normal/final-approach'],q['summary']['reduced/post-contact'],flush=True)
    for k,v in sorted(summs.items()):print(k,':',v,'[frames, centre blocked, all five blocked, any blocked]')
    dist=np.sum([q['postPartial']['normal']['distribution_0_to_5_blocked'] for q in out if q['route'].endswith('-west')],axis=0).tolist()
    print('WEST POST: distribution of blocked body rays (0 to 5):',dist)
    labels=collections.Counter();[labels.update(q['postPartial']['normal']['hitGroups']) for q in out if q['route'].endswith('-west')]
    print('WEST POST partial geometry:',dict(labels))
    (root/'rays.json').write_text(json.dumps({'routes':out,'aggregate':summs,'westPostDistribution':dist,'westPostHitGroups':labels},indent=2))
    if '--check' in sys.argv:
        for d in ('west','east'):
            for seg in ('normal/post-contact','normal/final-approach','normal/roof-point','reduced/final-approach','reduced/roof-point'):
                v=summs[d+'/'+seg];assert v[1]==v[2]==0,(d,seg,v)
        assert dist[4]==dist[5]==0,('West post had fewer than two clear rays',dist)
        print('PASS: every exterior final-approach/roof-point ray centre clear; no receiving body centre or all-width obstruction.')
if __name__=='__main__':main()

"""Offline geometry probe. Original and optional office FBXs, not a Unity simulation.
Run from a scratch checkout with -P <this-file> -- <managed --media-poses output>.
"""
import itertools
import json
import sys
import math
from pathlib import Path
import bpy
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree

BASE=Path(__file__).resolve().parents[2]/'Game/Assets/DropIt/Art'
STOCK=BASE/'Wave07Office'
poses=json.loads(Path(sys.argv[sys.argv.index('--')+1]).read_text())
assert poses['limit']==3 and len(poses['poses'])==50
transforms={}
costs={}
def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    bpy.context.view_layer.update()
    result={}
    transforms[path.stem]={}
    slots=0
    for o in bpy.context.scene.objects:
        o.data.calc_loop_triangles()
        transforms[path.stem][o.name]=o.matrix_world.to_3x3().copy()
        slots+=len(o.material_slots)
        def xyz(p):return V((p.x,p.z,p.y))
        result[o.name]=([xyz(o.matrix_world@v.co) for v in o.data.vertices],
                        [tuple(t.vertices) for t in o.data.loop_triangles],xyz(o.matrix_world.translation))
    costs[path.stem]=(sum(len(v[1]) for v in result.values()),slots)
    return result

def ends(points):
    return [V([f(p[i] for p in points) for i in range(3)]) for f in (min,max)]

def bvh(geo):
    return BVHTree.FromPolygons(*geo[:2],all_triangles=True,epsilon=1e-6)

def rot(degrees,axis):
    return Matrix.Rotation(math.radians(degrees),3,axis)

def ease(t):
    x=min(1.,t)
    return x*x*(3.-2*x)

# Candidate representation of StackFixture, ClearFloor and SafePad settlement
# at all five legal tile centres and with an unbroken rim.
def posed(name,data,x,side,t,gap):
    pts,tris,p=data
    u,w=ease(t/.21),ease(t/.42)
    if name=='Fixture_Top':
        d=V((x+side*.85*u,-.86*u,1.08*w))
        q=rot(18*side*u,'Y')@rot(-35*u,'X')@rot(-71*side*u,'Z')
    else:
        d=V((x+side*.42*u,-.33*u,.89*w))
        q=rot(13*side*u,'Y')@rot(-21*u,'X')@rot(23*side*u,'Z')
    corners=itertools.product(*zip(*ends(pts)))
    low,high=ends([p+d+q@(V(c)-p) for c in corners])
    if t>0:d.y+=max(0.,.008-low.y)
    if t>=.52 and gap!=None and low.x<gap+1.20 and high.x>gap-1.20:
        cx=(low.x+high.x)*.5
        r=min(.99,max(.02,(high.x-low.x)*.5))
        lo=-5.61+r; hi=5.61-r
        left=gap-1.25-r; right=gap+1.25+r
        want=left-.02 if (cx<gap and left>=lo) or right>hi else right+.02
        d.x+=max(lo,min(hi,want))-cx
        d.y+=.002
    return bvh(([p+d+q@(v-p) for v in pts],tris))

def conference():
    fixture=read(STOCK/'ConferenceFixture.fbx')
    for folder,label in [(STOCK,'Meeting'),(BASE/'MediaOffice','BoardLink')]:
        room=read(folder/(label+'.fbx'))
        room={n:bvh(part) for n,part in room.items()}
        for rail in (-1.2,0.,1.2):
            contacts={}
            samples=0
            poses=[(j/120,None) for j in range(62)]+[(.55,j) for j in (None,-4.8,-2.4,0.,2.4,4.8)]
            for side,(part,data),(t,gap) in itertools.product((-1,1),fixture.items(),poses):
                placed=posed(part,data,rail,side,t,gap)
                samples+=1
                for piece,hull in room.items():
                    if hull.overlap(placed):
                        assert t>0
                        contacts[piece]=contacts.get(piece,0)+1
            print(label,rail,samples,contacts,flush=True)
            assert samples==272
            if label=='BoardLink':
                # Counterexample is why rooms with a table are excluded.
                assert contacts.get('Office_Cabinet',0)>0
conference()

# Analytical extremum for A*cos(a)+B*sin(a) in [-limit,+limit].
def arc(A,B,limit):
    vals=[A*math.cos(limit)-abs(B)*math.sin(limit),A*math.cos(limit)+abs(B)*math.sin(limit)]
    if abs(math.atan2(B,A))<=limit:vals.append(math.hypot(A,B))
    if abs(math.atan2(-B,-A))<=limit:vals.append(-math.hypot(A,B))
    return min(vals),max(vals)

def sweep(part,pivot,slot,chair,depth):
    # SafeNudge after remount. Full range of ImpactChoreography.Pattern:
    # |j| <=1, |rattle|<=1, smooth in [0,1], age>=0, |hit.X|<=3.
    low,high=ends(part)
    slide=max(-5.8-low.x,min(5.8-high.x,(slot-2)*(.34 if chair else .27)))
    if low.z<1.17 and low.x+slide<4.15 and high.x+slide>-4.15:slide=0
    x=pivot.x+slide
    shove=max(0.,1.88-max(abs(x)-3.,0.))
    # Split the time axis to bound simultaneous spin + rattle. The
    # shortest smooth-step is .206s; thereafter u=1 and exp decreases.
    yaw=max(.26*(33*ease((j+1)*.01/.206)+30*shove*math.exp(-j*.06)*min(1.,(j+1)*.22))
            for j in range(22))
    angle=math.radians(yaw+.001 if chair else 1.8*1.27+.001)
    left=.18*shove*(1.037 if x<3 else .037) if chair else 0
    right=.18*shove*(1.037 if x>-3 else .037) if chair else 0
    lower=V((1e6,)*3);upper=-lower
    envelopes=[]
    for p in part:
        q=p-pivot
        component=q.z if chair else q.y
        x1,x2=arc(q.x,component,angle)
        c1,c2=arc(component,q.x,angle)
        a=V((x1+slide-left,q.y,c1) if chair else (x1+slide,c1,q.z))+pivot
        b=V((x2+slide+right,q.y,c2) if chair else (x2+slide,c2,q.z))+pivot
        if chair:a.z-=depth;b.z-=depth
        envelopes.append((a,b))
        for i in range(3):
            lower[i]=min(a[i],lower[i]); upper[i]=max(b[i],upper[i])
    return (lower,upper),envelopes

def collides(a,b):
    return all(a[0][i]<=b[1][i]+1e-4 and b[0][i]<=a[1][i]+1e-4 for i in range(3))

def probe():
    for label in ('BoardLink','MediaEdit'):
        room=read(BASE/'MediaOffice'/(label+'.fbx'))
        stock='Meeting' if label=='BoardLink' else 'Workbench'
        baseline=read(STOCK/(stock+'.fbx'))
        print('budget',stock,costs[stock],label,costs[label])
        assert costs[stock]==((14700,28) if stock=='Meeting' else (19228,34))
        assert costs[label]==((23308,43) if label=='BoardLink' else (28444,42))
        assert len(baseline)==4 and len(room)==6
        for n in baseline:
            before,after=transforms[stock][n],transforms[label][n]
            assert max(abs(v) for row in before-after for v in row)<1e-5, (label,n,'different mesh axes')
        rows=[r for r in poses['poses'] if r['name']==label]
        assert len(rows)==len({(r['a'],r['b']) for r in rows})==25
        for r in rows:
            assert 0<=r['a']<=4 and 0<=r['b']<=4
            assert abs(r['OffsetA']-(r['a']-2)*.34)<1e-6 and abs(r['OffsetB']-(r['b']-2)*.27)<1e-6
        advance,={r['advance'] for r in rows}
        accepted={(r['a'],r['b']) for r in rows if r['allowed']}
        assert len(accepted)==(16 if label=='BoardLink' else 12)
        moving=('Office_Chair','Office_Plant')
        statics={name:[ends([p[j] for j in tri]) for tri in f]
                 for name,(p,f,_) in room.items() if name not in moving}
        allowed={}
        for name in moving:
            allowed[name]={}
            points,faces,p=room[name]
            for slot in range(5):
                box,env=sweep(points,p,slot,name=='Office_Chair',advance)
                lo,hi=box
                clash=[]
                motion=[(ends([env[j][0] for j in face])[0],ends([env[j][1] for j in face])[1]) for face in faces]
                for n,triangles in statics.items():
                    candidates=[t for t in triangles if collides(box,t)]
                    if candidates:
                        near=ends([v for t in candidates for v in t])
                        crossed=any(collides(q,t) for q in motion if collides(q,near) for t in candidates)
                        if crossed:clash.append(n)
                if lo.x<-5.603 or hi.x>5.603 or lo.z<1.17 and hi.x>-4.15 and lo.x<4.15:clash.append('sweep')
                print(label,name,slot,tuple(round(q,3) for q in lo),tuple(round(q,3) for q in hi),clash,sorted({round(t[0].z,3) for t in statics['Office_Back'] if collides(box,t)})[:4])
                if not clash:allowed[name][slot]=box
        pairs=[(i,j) for i,a in allowed[moving[0]].items() for j,b in allowed[moving[1]].items() if not collides(a,b)]
        assert accepted.issubset(pairs),(label,'unverified pose',accepted.difference(pairs))
        print('PASS',label,len(accepted),'of',len(pairs),'bounded pairs accepted, chair advance',advance,flush=True)
probe()

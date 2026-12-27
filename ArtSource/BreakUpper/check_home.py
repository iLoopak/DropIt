"""Re-bake the two household outlines and check the cross-kit kitchen fit.
Only reads this project's reviewed, triangulated FBX 7400 files. No Unity,
Blender or untrusted runtime files are parsed by the game.
"""
from pathlib import Path
import hashlib, io, json, struct, sys, zlib

here=Path(__file__).resolve().parent
game=here.parents[1]/'Game/Assets/DropIt'
art=game/'Art'
source=json.loads((here/'BreakUpperCheck.json').read_text())['models']

def meshes(path):
    f=io.BytesIO(path.read_bytes())
    def get(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
    f.seek(23)
    assert get('I')[0]==7400
    def prop():
        code=f.read(1).decode()
        if code in 'YCLIFD':return get(dict(Y='h',C='?',L='q',I='i',F='f',D='d')[code])[0]
        if code in 'SR':return f.read(get('I')[0])
        n,enc,size=get('III');src=f.read(size)
        return struct.unpack(f'<{n}'+dict(i='i',f='f',d='d',l='q',b='B')[code],zlib.decompress(src) if enc else src)
    def walk():
        while True:
            end,n,_,length=get('IIIB')
            if not end:break
            tag=f.read(length).decode();args=[prop() for _ in range(n)]
            children=list(walk()) if end>f.tell() else []
            assert end==f.tell()
            yield tag,args,children
    for tag,_,nodes in walk():
        if tag!='Objects':continue
        for kind,name,values in nodes:
            if kind=='Model':
                for key,_,sub in values:
                    if key=='Properties70':
                        for _,args,_ in sub:
                            assert args[0] not in (b'Lcl Rotation',b'Lcl Scaling')
            if kind!='Geometry':continue
            data={a:b for a,b,_ in values}
            pts=data['Vertices'][0];indices=data['PolygonVertexIndex'][0]
            assert len(indices)%3==0 and all((i<0)==(n%3==2) for n,i in enumerate(indices))
            # Game +180 Y wrapper on this Blender export negates stored X.
            vs=[(-x,y,z) for x,y,z in zip(*[iter(pts)]*3)]
            tri=[tuple(vs[i if i>=0 else ~i] for i in indices[t:t+3]) for t in range(0,len(indices),3)]
            yield name[1].decode().partition('Mesh.')[0],tri

def clip(points,axis,pos,direction):
    out=[]
    for a,b in zip(points,points[1:]+points[:1]):
        p=(a[axis]-pos)*direction>=0;q=(b[axis]-pos)*direction>=0
        if p:out.append(a)
        if p!=q:
            t=(pos-a[axis])/(b[axis]-a[axis])
            out.append(tuple(x+(y-x)*t for x,y in zip(a,b)))
    return out

# Check the actual shell triangles plus all existing stock furniture at all
# three socket layouts. The swept fragment volume is deeper than either
# intact prop. Original floor contact plane and generated slab are separate.
layouts=json.loads((here.parent/'Wave07Apartment/Apartment-layouts.json').read_text())['layouts']
room=dict(meshes(art/'Wave07Apartment/Apartment.fbx'))
for theme,sockets in layouts.items():
    assert room.keys()==sockets.keys()
    for model,(x,y,z) in sockets.items():
        for tri in room[model]:
            poly=clip(clip(tri,0,-5.55-x,1),0,5.55-x,-1)
            poly=clip(clip(poly,1,.005-y,1),1,3.8-y,-1)
            poly=clip(clip(poly,2,-1.35-z,1),2,1.22-z,-1)
            assert not poly,(theme,model,'existing solid in foreground')

lines=['// Generated from the two reviewed FBX meshes by ArtSource/BreakUpper/check_home.py.',
       'namespace DropIt','{','    internal sealed partial class CampaignSmash','    {',
       '        static readonly Outline[] HomeShapes=', '        {']
for key in ('BB_Apartment','BB_Bistro'):
    record=source[key]
    file=art/'BreakUpper'/(key+'.fbx')
    assert hashlib.sha256(file.read_bytes()).hexdigest()==record['sha256']
    intact=key+'_Intact'
    geo=dict(meshes(file))
    assert geo.keys()==record['meshes'].keys() and len(geo)==5 and record['identityAssemblyExact']
    for label,mesh in geo.items():
        original=record['meshes'][label]
        assert len(mesh)==original['triangles']
        limits=[[round(fn(p[d] for tri in mesh for p in tri),6) for d in range(3)] for fn in (min,max)]
        assert all(abs(a-b)<.00001 for a,b in zip(sum(limits,[]),sum(original['bounds'],[])))
    lo,hi=record['meshes'][intact]['bounds']
    samples=[]
    for cm in range(-160,161,5):
        x=cm/100
        h=max((v[1] for tri in geo[intact] for v in clip(clip(tri,0,x-1,1),0,x+1,-1)),default=None)
        if h is not None:samples.append((cm,round(h,6)))
    assert abs(max(y for x,y in samples)-1.15)<1e-5
    assert all(x==samples[0][0]+5*n and y>0 for n,(x,y) in enumerate(samples))
    assert samples[0][0]/100-.05<lo[0]-1<=samples[0][0]/100
    assert samples[-1][0]/100+.05>hi[0]+1>=samples[-1][0]/100
    lines.append(f'            new Outline({lo[0]},{hi[0]},{samples[0][0]/100},new double[] // {intact}')
    lines.append('            {')
    for start in range(0,len(samples),8):
        lines.append('                '+','.join(str(v) for x,v in samples[start:start+8])+',')
    lines.append('            }),')
lines+=['        };','    }','}','']
output=game/'Runtime/CampaignSmash.HomeProfile.cs'
expected='\n'.join(lines)
if '--write' in sys.argv:output.write_text(expected)
if output.read_text()!=expected:raise SystemExit('domestic sensor profiles are stale')
print('PASS: 2 solids, 8 pieces; exact clipped triangles in 3 furnished layouts; 5cm physical profiles')

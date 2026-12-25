"""Re-bake the geometry gate, archive recipe and per-piece limits from exact source FBX.

No CAD read from the game, no random input and no Unity. The original signed
Blender audits are additional evidence for rest assemblies and foot seating.
"""
from pathlib import Path
import hashlib,io,json,math,re,struct,sys,zlib

here=Path(__file__).resolve().parent
game=here.parents[1]/'Game/Assets/DropIt'
art=game/'Art'
manifest=json.loads((here/'Roster.json').read_text())
assert manifest['phase']=='Archive' and manifest['schema']==1 and manifest['stockBay']==7
assert manifest['mountY']==0 and manifest['mountZ']==.03

def meshlists(path):
    blob=io.BytesIO(path.read_bytes())
    def get(fmt):return struct.unpack('<'+fmt,blob.read(struct.calcsize('<'+fmt)))
    blob.seek(23);assert get('I')[0]==7400
    def prop():
        code=blob.read(1).decode()
        if code in 'YCLIFD':return get(dict(Y='h',C='?',L='q',I='i',F='f',D='d')[code])[0]
        if code in 'SR':return blob.read(get('I')[0])
        n,compressed,size=get('III');src=blob.read(size)
        return struct.unpack(f'<{n}'+dict(i='i',f='f',d='d',l='q',b='B')[code],zlib.decompress(src) if compressed else src)
    def walk():
        while True:
            end,n,_,length=get('IIIB')
            if not end:break
            key=blob.read(length).decode();args=[prop() for _ in range(n)]
            children=list(walk()) if end>blob.tell() else []
            assert end==blob.tell()
            yield key,args,children
    defs={}
    for tag,_,nodes in walk():
        if tag in ('Objects','Connections'): defs[tag]=nodes
        if len(defs)==2: break
    links={args[1]:args[2] for key,args,_ in defs['Connections'] if args[0]==b'OO'}
    model={a[0]:a[1].decode().partition('\0')[0] for k,a,_ in defs['Objects'] if k=='Model'}
    for k,args,nodes in defs['Objects']:
        if k!='Geometry':continue
        data={a:b for a,b,_ in nodes}
        pts=data['Vertices'][0];ix=data['PolygonVertexIndex'][0]
        assert len(ix)%3==0 and all((v<0)==(i%3==2) for i,v in enumerate(ix))
        # Same +180 Y prefab wrapper as the shipped authored meshes.
        vs=[(-x,y,z) for x,y,z in zip(*[iter(pts)]*3)]
        yield model[links[args[0]]],[tuple(vs[i if i>=0 else ~i] for i in ix[t:t+3]) for t in range(0,len(ix),3)]

def clip(points,axis,pos,direction):
    out=[]
    for a,b in zip(points,points[1:]+points[:1]):
        p=(a[axis]-pos)*direction>=0;q=(b[axis]-pos)*direction>=0
        if p:out.append(a)
        if p!=q:
            t=(pos-a[axis])/(b[axis]-a[axis])
            out.append(tuple(x+(y-x)*t for x,y in zip(a,b)))
    return out

stock=game/'Runtime/BelowDeckCatalogData.cs'
stock_raw=stock.read_text().split('static readonly Template[] Archive=')[1]
stock_geo=dict(meshlists(art/'BelowDeck/BelowDeck.fbx'))
# Same bounded foreground prism contains all intact states and all shard
# poses. Every candidate backdrop template and its mirror are checked, not
# just the original artist's illustrated seed.
min_xyz=(-5.55,.005,-1.35);max_xyz=(5.55,3.8,1.22)
layouts={}
for row in manifest['templates']:
    block=stock_raw.split(f'new Template("{row}",')[1].split('},',1)[0]
    mounts=[('UG_ArchiveShell',('0','0','0'))]+[(key,p.strip().split(',')) for key,p in
        re.findall(r'new Mount\("[^"]+","(UG_\w+)","[^"]+",new Point\(([^)]+)\)\)',block)]
    assert len(mounts)==manifest['stockBay']
    for hand in (-1,1):
        for key,pos in mounts:
            x,y,z=[float(v.strip().removesuffix('f')) for v in pos];x*=hand
            for tri in stock_geo[key]:
                poly=tri
                for d,(mn,mx,off) in enumerate(zip(min_xyz,max_xyz,(x,y,z))):
                    poly=clip(clip(poly,d,mn-off,1),d,mx-off,-1)
                    if not poly:break
                assert not poly,(row,hand,key,'occupied foreground')
    layouts[row]=mounts

fmt=lambda f:f'{f:.7f}'.rstrip('0').rstrip('.') if f else '0'
literal=lambda v:'{'+','.join(json.dumps(a) for a in v)+'}'
profile=[];desc=[];radii=[]
limits=[.60,.60]
measured=[0.0,0.0]
for k,obj in enumerate(manifest['props']):
    file=art/obj['file']
    assert hashlib.sha256(file.read_bytes()).hexdigest()==obj['sha256']
    stock_basis=json.loads((here/'SourceFit.json').read_text())
    garage_basis=json.loads((here.parent/'GarageBreakKit/GarageBreakKitCheck.json').read_text())
    # These hashes pin the exact 1348T rack and the keeper case. Geometry
    # mismatches in a substitute kit fail closed even if file names match.
    assert obj['sha256']==(garage_basis['exportSha256'] if k==0 else stock_basis['assetSha256'])
    names=[obj['prefix']+'_Intact']+[obj['prefix']+'_Shard_'+s for s in obj['pieces']]
    raw=dict(meshlists(file))
    assert set(raw)==set(names)
    counts=[len(raw[name]) for name in names]
    expected=([2588,720,556,556,784] if k==0 else [1348,572,448,328])
    assert counts==expected
    desc.append((obj['matPrefix'],names,counts))
    def box(mesh):return [[fn(v[d] for tri in mesh for v in tri) for d in range(3)] for fn in (min,max)]
    def corner(dx,dy,dz,r,pinch,j):
        # Conservative enclosing mesh AABB under the archive-only
        # Quaternion.Euler(X,Y,Z) = RY * RX * RZ arc.
        p,y,z=map(math.radians,((10 if j%2==0 else -10)*r,pinch*8*r,-pinch*(56+24*j)*r))
        cp,sp,cy,sy,cz,sz=math.cos(p),math.sin(p),math.cos(y),math.sin(y),math.cos(z),math.sin(z)
        mx=(cy*cz+sy*sp*sz,-cy*sz+sy*sp*cz,sy*cp)
        return sum(abs(a)*b*.5 for a,b in zip(mx,(dx,dy,dz)))
    for j,key in enumerate(names[1:],1):
        lo,hi=box(raw[key]);span=tuple(b-a for a,b in zip(lo,hi))
        ext=max(corner(*span,1-(1-u/1024)**2,sign,j) for u in range(1025) for sign in (-1,1))
        assert ext+.002<limits[k],(key,ext)
        measured[k]=max(measured[k],ext)
    lo,hi=box(raw[names[0]])
    assert abs(lo[1])<1e-6 and 1.0<hi[1]<1.151 and lo[2]>-.40 and hi[2]<.40 and -lo[0]-hi[0]<1e-6
    half=round(max(abs(lo[0]),abs(hi[0])),6);radii.append(1+half)
    rows=[]
    for cm in range(-160,161,5):
        h=max((v[1] for tri in raw[names[0]] for v in clip(clip(tri,0,cm/100-1,1),0,cm/100+1,-1)),default=None)
        if h is not None:rows.append((cm,round(h,6)))
    assert rows[-1][0]==-rows[0][0] and abs(max(y for x,y in rows)-hi[1])<1e-6
    profile.append((half,rows))
print('PASS stock rendered foreground: '+', '.join(layouts)+'; 4 exact template mirrors; 2 intact FBX and 7 fracture meshes')

offsets=[d['offset'] for d in manifest['props']]
margin=manifest['aimMargin']
# An optical shiver can be wider than the existing physical contact.
# For the three legal nominal misses we keep at least 70 mm to the actual
# rotating washer's independently measured 1.353 visual half-width,
# including aim tolerance. Disjoint convex-X bands prove the 5-slot budget.
assert min(abs(v)-(r-1+1.353+margin) for r,v in zip(radii,offsets))>=.05
assert offsets[1]-offsets[0]>sum(radii)+.30
worst=10
pad_checks=0
for i in manifest['aimLanes']:
    for sign in [-1,1]:
        a,b=[i*1.2+sign*p for p in offsets]
        for prop,(anchor,other) in enumerate(((a,b),(b,a))):
            half=limits[prop]
            lower,upper=-5.50+half,5.50-half
            f=(anchor+other)*.5
            if anchor<other:upper=min(upper,f-half-.08)
            else:lower=max(lower,f+half+.08)
            for x in range(-3000,3001):
                x=x/1000
                if abs(x-anchor)>radii[prop]+.001:continue
                l=min(upper,x-1.25-half)-lower;r=upper-max(lower,x+1.25+half)
                worst=min(worst,max(l,r));pad_checks+=1
                assert max(l,r)>.04,(i,prop,sign,x,l,r)
print(f'PASS {pad_checks:,} tested landing apertures, >= {worst:.3f}m pad; max rotated half-spans {measured[0]:.4f}/{measured[1]:.4f} m')

out=['// Generated from Roster.json and exact reviewed FBX by ArtSource/ArchiveReturnRack/check_roster.py.',
     'namespace DropIt','{','    internal sealed partial class ArchiveSmashRoster','    {',
     '        internal const float MountZ='+fmt(manifest['mountZ'])+'f;',
     '        internal const double AimMargin='+fmt(margin)+';',
     '        internal const int StockBaySize='+str(manifest['stockBay'])+';',
     '        static readonly string[] Templates='+literal(manifest['templates'])+';',
     '        static readonly int[] MiddleLanes='+str(manifest['aimLanes']).replace('[','{').replace(']','}')+';',
     '        static readonly double[] Offsets={'+','.join(fmt(v) for v in offsets)+'};',
     '        static readonly double[] PhysicalRadius={'+','.join(fmt(v) for v in radii)+'};',
     '        internal static readonly string[] PaintPrefix='+literal([a for a,*_ in desc])+';',
     '        internal static readonly string[][] MeshName={']
for _,names,_ in desc:out.append('            new[]'+literal(names)+',')
out+=['        };','        internal static readonly int[][] TriangleCount={']
for _,_,counts in desc:out.append('            new[]'+str(counts).replace('[','{').replace(']','}')+',')
out+=['        };','        static readonly CampaignSmash.Outline[] Shapes=', '        {']
for half,rows in profile:
    out.append('            new CampaignSmash.Outline(-'+fmt(half)+','+fmt(half)+','+fmt(rows[0][0]/100)+',new double[]')
    out.append('            {')
    for s in range(0,len(rows),8):out.append('                '+','.join(fmt(h) for x,h in rows[s:s+8])+',')
    out.append('            }),')
out+=['        };','    }','}','']
path=game/'Runtime/ArchiveSmashRoster.Profile.cs'
content='\n'.join(out)
if '--write' in sys.argv:path.write_text(content)
if path.read_text()!=content:raise SystemExit('archive mesh envelope or manifest stale')

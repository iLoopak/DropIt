"""One panel in seven matching solids. Shared points and diagonals, not scattered facsimiles."""
def slab():
    # Physical cross section. Front and rear have rolled edges; touching panel ends stay flush.
    layers=[(-.650,.045,.30),(-.636,.014,.30),(-.605,0,.30),(-.552,0,.30),
            (-.334,0,-1),(-.149,0,.56),(-.091,0,.56),(-.041,0,.56),(-.012,.012,.56),(0,.041,.56)]
    ext=['Break','Break','Break','Custard','Custard','Custard','Oat','Oat','Oat']
    # Outline winds CCW, front first. Across the centre: a pentagonal knockout, not a perfect disc.
    pts=[(-1.2,-1.35),(.119,-1.35),(1.2,-1.35),(1.2,2.85),(-.433,2.85),(-1.2,2.85),
         (-.61,-.028),(.014,-.773),(.712,.168),(.417,1.458),(-.516,1.313)]
    # At exact ring levels the shared fault deviates; do not generate noise per individual piece.
    wiggle=[(0,0),(.081,0),(0,0),(0,0),(-.163,0),(0,0),
            (.072,.041),(-.056,.13),(.088,-.079),(-.13,-.057),(.079,-.04)]
    indices=[list(range(6)),[6,7,8,9,10],[0,1,7,6],[1,2,8,7],[2,3,9,8],[3,4,9],[4,5,10,9],[5,0,6,10]]
    def point(ix,layer):
        z,p,d=layers[layer];x,y=pts[ix];dx,dy=wiggle[ix]
        return V((x+dx*d,y+dy*d+(p if ix<3 else -p if ix<6 else 0),z))
    def piece(name,bound,whole=False):
        n=len(bound)
        v=[point(k,l) for l in range(len(layers)) for k in bound]
        # Split top and bottom in 2D with an explicit convex fan centre for the intact panel.
        f=[];cs=[]
        for l in (0,len(layers)-1):
            offset=l*n
            if whole:
                centre=len(v);v.append(V((0,.75,layers[l][0])))
                for i in range(n):
                    f.append((offset+i,offset+(i+1)%n,centre))
                    cs.append('Oat' if l else 'Break')
            else:
                f.append(tuple(range(offset,offset+n)))
                cs.append('Oat' if l else 'Break')
        for l in range(len(layers)-1):
            for i,ix in enumerate(bound):
                j=(i+1)%n;jx=bound[j]
                a=l*n+i;b=l*n+j
                if ix>jx:a,b=b,a
                f.extend([(a,b,b+n),(a,b+n,a+n)])
                c=ext[l] if (ix<6 and jx<6) else 'Break'
                cs.extend([c,c])
        pivot=(0,0,0) if whole else sum((V((*pts[k],-.325)) for k in bound),V())/n
        m=Part(name,pivot);m.add((0,0,0),v,f,cs)
        return m.final()
    body=piece('Slab_Intact',indices[0],True)
    bits=[piece('Slab_Shard_%02d'%j,bound) for j,bound in enumerate(indices[1:])]
    # Narrow exposed repair zigzag, visible across the leading arris. Only the marked middle-floor bays.
    a=Part('Slab_Seam')
    crack=[(-.101,0),(.037,-.176),(-.082,-.281),(.054,-.394),(.021,-.469),(.18,-.642)]
    def score(line,w,y,c):
        border=[(x+wi,z) for (x,z),wi in zip(line,w)]+[(x-wi,z) for (x,z),wi in zip(line[::-1],w[::-1])]
        a.poly(border,0,.022,c,p=(0,y,0),R=rot('X',90))
    score(crack,[.05,.076,.064,.071,.047,.034],-1.355,'SeamLight')
    score(crack,[.037,.053,.041,.045,.032,.018],-1.371,'SeamDark')
    score([(.039,-.367),(.182,-.287),(.322,-.312),(.428,-.22)],[.034,.029,.019,.005],-1.364,'SeamDark')
    score([(.018,-.179),(-.171,-.222),(-.294,-.142),(-.486,-.208)],[.036,.025,.014,.003],-1.364,'SeamDark')
    a.poly([(-.145,-1.366),(-.064,-1.366),(.076,-1.055),(.045,-.766),(.112,-.592),(-.015,-.736),(.002,-1.05)],.0005,.007,'SeamDark')
    return group_export('Slab',[body]+bits+[a.final()])

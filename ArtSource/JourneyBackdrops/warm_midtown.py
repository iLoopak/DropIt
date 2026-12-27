"""Alternate ochre and dusty rose grade over the authored Midtown geometry.
No image import and no foreground color or lighting changes.
"""
from plates import Shape, Plate, airmass, interpolate, midtown


def grade(src, steps):
    out=Plate()
    for shape in src:
        inks=[]
        for c in shape.inks:
            r,g,b=(int(c[i:i+2],16)/255 for i in (1,3,5))
            l=.2126*r+.7152*g+.0722*b
            w=max(0.,min(1.,(l-.42)/.39))
            for (p0,a),(p1,z) in zip(steps,steps[1:]):
                if w<=p1:
                    inks.append(interpolate(a,z,(w-p0)/(p1-p0)))
                    break
        assert len(inks)==len(shape.inks)
        out.append(Shape(shape.points,tuple(inks),shape.opacity))
    return out


def draw():
    _,far,near=midtown()
    base=airmass(("#cbb2a0","#e1bd98","#dcb186","#bd9169","#9a775e"),[])
    for i,(x,y,w,h,opacity) in enumerate((
        (-2.02,.66,.72,.084,.38),(-1.63,.69,.66,.073,.28),(-1.21,.651,.58,.051,.23),
        (.84,.746,.65,.065,.30),(1.49,.78,.62,.067,.35),(2.09,.726,.59,.049,.22))):
        for j in range(3):
            base.ellipse(x+.028*j,y+.012*j,w*(1-.18*j),h*(1-.13*j),"#f3dec0",
                         opacity*(.16+.105*j),phase=i*.83+j*.17,ripple=.058)
    far=grade(far,[(0,"#987e80"),(.44,"#b09a96"),(.75,"#c4a79a"),(1,"#d1b3a5")])
    near=grade(near,[(0,"#826872"),(.32,"#9d7982"),(.58,"#ba8d8e"),(.82,"#c6a09b"),(1,"#dbc1aa")])
    # Deliberately sparse peripheral glints; cooler than the washer and its
    # arm. Decorative only, far dimmer than actual control prompts.
    for x,y,w,h in [(-1.74,.347,.045,.009),(-1.78,.243,.034,.009),
                    (1.435,.041,.067,.008),(1.501,-.105,.050,.009),
                    (-2.377,-.200,.048,.009),(2.073,-.052,.049,.009)]:
        near.rect(x,y,w,h,"#80bfb3",.74)
    return base,far,near

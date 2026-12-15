"""One folding drafting table with independent hinges and three loose props."""
def desk():
    out=[]
    for s,side in [(-1,'Left'),(1,'Right')]:
        hinge=(s*1.022,0,1.005)
        top=Part('Desk_'+side,hinge)
        top.box((s*.625,0,1.074),(1.25,1.269,.152),'Toffee',.032,4)
        top.box((s*.627,0,1.026),(1.239,1.272,.052),'Caramel',.022,3)
        top.box((s*.63,-.634,1.119),(1.181,.013,.024),'Honey',.006,2)
        top.box((s*.538,.476,.912),(1.038,.106,.23),'Caramel',.026,3)
        top.box((s*.604,-.468,.94),(1.153,.117,.154),'Caramel',.02)
        if s>0:
            top.box((.52,-.168,.884),(.904,.853,.232),'Walnut',.033)
            top.box((.52,-.566,.886),(.89,.151,.22),'Toffee',.036)
            top.box((.52,-.647,.887),(.286,.048,.077),'Caramel',.023)
            top.box((.52,-.679,.904),(.28,.067,.053),'Honey',.025)
        out.append(top.final())
        legs=Part('Desk_Leg'+side,hinge)
        for t in (-1,1):
            foot=V((s*1.105,t*.509,.039))
            neck=V((s*1.022,t*.422,.97))
            legs.rod(foot,neck,.063,'Toffee',16,rb=.108,edge=.016)
            legs.cyl(foot,.069,.078,'Walnut',n=16,b=.012)
            legs.rod(foot.lerp(neck,.045),foot.lerp(neck,.115),.073,'Honey',16,rb=.084)
            legs.cyl(neck,.093,.239,'Caramel',(0,1,0),n=20,b=.017)
            legs.cyl(neck+V((0,t*.117,0)),.053,.046,'Honey',(0,1,0),n=16,b=.012)
            legs.cyl(neck+V((0,t*.141,0)),.021,.009,'Walnut',(0,1,0),n=12)
        legs.box((s*1.08,0,.367),(.087,.972,.091),'Caramel',.02)
        legs.box((s*1.023,0,.933),(.163,.956,.139),'Caramel',.028)
        out.append(legs.final())
    # Angle-poise lamp with a rolled metal shade, brass pivots and a warm ceramic bulb.
    base=V((-.923,.088,1.15))
    a=Part('Desk_Lamp',base)
    def p(x,y,z):return base+V((x,y,z))
    a.cyl(p(0,0,.028),.205,.056,'PineDeep',n=36,b=.013)
    a.cyl(p(0,0,.058),.208,.073,'Pine',n=36,b=.024,rt=.171)
    a.cyl(p(.082,-.103,.091),.028,.031,'Honey',n=16,b=.005)
    a.cyl(p(0,0,.125),.063,.119,'Teal',n=24,b=.012)
    q=[p(0,0,.15),p(-.277,.035,.555),p(.04,-.032,.904)]
    for i,pt in enumerate(q):
        a.cyl(pt,.064,.175,'PineDeep',(0,1,0),n=24,b=.015)
        a.cyl(pt,.036,.189,'Honey',(0,1,0),n=18,b=.008)
        if i:
            for t in (-1,1):
                off=V((0,t*.043,0));a.rod(q[i-1]+off,pt+off,.025,'Teal',12)
    d=V((.662,-.151,-.77)).normalized()
    lamp=q[-1]+V((.061,-.018,.034))
    a.rod(q[-1],lamp,.045,'PineDeep')
    a.cyl(lamp-d*.048,.075,.117,'Honey',d,n=24,b=.014)
    a.revolve(lamp,[(.098,-.027),(.134,-.016),(.148,.003),(.216,.211),(.218,.23),(.209,.24),(.188,.238),(.124,.063),(.102,.051)],
              ['Pine','Teal','PineLight','Honey','Honey','Honey','Ivory','Oat','Teal'],n=40,d=d,ring=True)
    a.ball(lamp+d*.191,(.115,.115,.132),'Ivory',n=20,k=10,R=aim(d))
    out.append(a.final())
    # A real open mug with coffee and a D-handle; coffee is not a visual collider.
    mug=V((.854,-.308,1.15));a=Part('Desk_Mug',mug)
    a.revolve(mug,[(.102,0),(.116,.011),(.146,.285),(.145,.3),(.137,.307),(.122,.307),(.118,.298),(.102,.059)],'Ivory',36)
    a.cyl(mug+V((0,0,.279)),.119,.021,'Soil',n=32,b=.004)
    a.revolve(mug,[(.126,.083),(.129,.106),(.132,.126),(.128,.128),(.119,.086)],'Teal',36,ring=True)
    a.tube([mug+V((.102+.151*sin(j*pi/10),0,.167+.088*cos(j*pi/10))) for j in range(11)],.025,'Ivory',10)
    out.append(a.final())
    # Split filing tray and card index. Its silhouettes read at play distance without printed text.
    a=Part('Desk_Papers',(.088,-.142,1.15))
    for j,(x,y,angle,c,w,h,d) in enumerate([(.054,-.082,-9,'Caramel',.71,.82,.039),(.051,-.089,-6,'Paper',.674,.774,.042),(.053,-.08,-7,'Sand',.665,.779,.014),(.116,-.09,4,'Paper',.637,.719,.023)]):
        a.box((x,y,1.15+[.0195,.06,.088,.1065][j]),(w,h,d),c,.008,2,rot('Z',angle))
    for j,wide in enumerate((.282,.423,.389,.297)):
        a.box((.037,-.016-.07*j,1.271),(wide,.025,.007),'Sand',.002,1,rot('Z',4))
    a.box((-.078,.143,1.273),(.161,.082,.01),'Teal',.004,2,rot('Z',4))
    out.append(a.final())
    return group_export('Desk',out)

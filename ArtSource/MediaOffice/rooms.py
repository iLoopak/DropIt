"""Upper Business section media family. Layout tuples are in Blender axes."""
from math import sin,pi
from geometry import Part, Frame, V, rot, front
from kit import room, window, chair, plant
from components import screen, camera, editor, rack

# Shared placements used in assembly and manifest; yaw means about Blender Z.
BOARD_MEDIA=(('Media_Screen',(-2.14,2.256,2.166),0),
             ('Media_Camera',(2.616,1.932,0),-8))
EDIT_MEDIA=(('Media_Console',(-2.704,1.939,0),0),
            ('Media_Rack',(3.619,2.006,0),-2))

def mount(part,spec):
    name,p,yaw=spec
    assert name==part.slot and part.p.length<1e-6
    m=rot(yaw)
    part.vertices=[m@v for v in part.vertices]
    part.p=V(p)
    return part

def credenza():
    x,y=-1.623,1.886
    a=Part('Office_Cabinet',(x,y,0)); f=Frame(a,(x,y,0))
    f.box((0,.027,.083),(2.661,.887,.166),'Ink',.037)
    f.box((0,.027,.626),(2.798,.952,1.128),'Walnut',.053,3)
    f.box((0,.011,1.195),(2.869,.991,.119),'Ash',.043,3)
    for j in range(3):
        q=-.902+.91*j
        f.box((q,-.465,.639),(.862,.073,.970),'Walnut' if j==1 else 'Dusk',.043,3)
        f.box((q,-.509,.94),(.386,.065,.044),'Honey',.016)
    for j in range(11):
        f.box((-.825+.159*j,-.514,.578),(.051,.042,.546),'Ink',.012,1)
    f.box((.722,-.041,1.276),(.597,.476,.048),'Oat',.012,2,rot(-8))
    f.box((.724,-.046,1.301),(.568,.453,.046),'Wash',.011,2,rot(-4))
    return a

def board_link():
    a=room('Lime','Walnut','Ash')
    # A segmented walnut backdrop with a diffused stone band framing the meeting wall.
    a.box((-2.169,2.496,3.124),(6.489,.117,3.284),'Walnut',.044,3)
    for i in range(15):
        x=-5.166+.427*i
        a.box((x,2.421,3.124),(.049,.065,3.151),'Ink',.008,1)
    a.box((-2.157,2.400,4.573),(6.489,.15,.142),'Ash',.033)
    a.box((-2.157,2.270,4.611),(6.314,.116,.061),'Honey',.018)
    # Right clearstory paired with the tall camera / soft practicals; split framing differs from prior lounge.
    window(a,3.599,3.423,3.815,1.535,'Wash','Walnut',half=4)
    for x in (4.414,4.958):
        a.box((x,2.389,2.758),(.145,.195,.938),'Walnut',.047,3)
        a.box((x,2.268,2.758),(.092,.161,.809),'Oat',.032,3)
    a.box((.997,2.439,1.448),(.197,.183,.405),'Walnut',.029)
    a.cylinder((.997,2.332,1.493),.039,.044,'Honey',front,14)
    mm=[mount(screen(),BOARD_MEDIA[0]),mount(camera(),BOARD_MEDIA[1])]
    return [a,*mm,chair(-4.363,1.910,-15,'Walnut','Ash',False),
            plant(4.48,1.863,.70,12,'Clay',True),credenza()]

def case():
    x,y=5.326,.483
    a=Part('Office_Cabinet',(x,y,0)); f=Frame(a,(x,y,0),-3)
    for j in range(3):
        h=.21+j*.352
        f.box((0,.045,h),(.508,.601,.341),'Ocean',.051,3)
        f.box((0,-.256,h),(.478,.050,.291),'Dusk',.032)
        f.box((0,-.277,h+.027),(.234,.063,.056),'Steel',.018)
        for s in (-1,1):
            f.box((s*.193,-.283,h-.079),(.102,.054,.072),'Ash',.022,3)
    f.box((0,0,.065),(.416,.497,.13),'Ink',.027)
    return a

def media_edit():
    a=room('Fog','Dusk','OakTint')
    # Acoustic surfaces read beyond the foreground desks, not a second prop farm.
    a.box((-2.649,2.486,3.244),(5.112,.141,3.421),'Dusk',.047,3)
    for group in range(3):
        for i in range(4):
            x=-4.836+1.706*group+.313*i
            a.box((x,2.38,3.721-.122*sin(pi*i/3+group)),(.234,.161,1.394),
                  'Ocean' if (group+i)%3 else 'Walnut',.046,3)
    a.box((-2.706,2.363,4.697),(5.011,.124,.198),'Walnut',.049)
    a.box((-2.706,2.286,4.664),(4.787,.076,.065),'Ash',.020)
    # Tall borrowed-light booth window around the reel cabinet.
    window(a,3.54,3.453,3.812,1.702,'Mint','OakTint')
    a.box((3.592,2.402,1.802),(3.322,.208,1.583),'Ocean',.029)
    for i in range(9):
        x=2.072+.382*i
        a.box((x,2.269,1.785),(.055,.122,1.472),'Dusk',.010,1)
    a.box((.768,2.409,3.361),(.461,.143,.599),'Walnut',.051,3)
    a.box((.768,2.315,3.393),(.354,.082,.376),'Oat',.041)
    a.box((.768,2.271,3.393),(.216,.074,.091),'Ash',.019)
    mm=[mount(editor(),EDIT_MEDIA[0]),mount(rack(),EDIT_MEDIA[1])]
    return [a,*mm,chair(.793,1.866,19,'Ocean','Blue',False),
            plant(-4.647,.617,.570,-9,'Fog'),case()]

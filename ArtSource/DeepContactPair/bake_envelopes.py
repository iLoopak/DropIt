"""Generate and validate the portable C# contact table from the reviewed FBX clipping pass."""
from pathlib import Path
import json
import hashlib
import sys
here=Path(__file__).resolve().parent
game=here.parents[1]/"Game/Assets/DropIt"
mesh=game/"Art/DeepContactPair/DeepContactPair.fbx"
audit=json.loads((here/"Exact-front-fit.json").read_text())
data=json.loads((here/"Envelope.json").read_text())
assert hashlib.sha256(mesh.read_bytes()).hexdigest()==audit["fbxSha256"]
assert data["sourceWasherHalfWidthMetres"]==1 and data["strideCm"]==5
anchors=json.loads((here/"Anchors.json").read_text())
assert len(anchors["cases"])==10 and anchors["all10StaticMountsClear"]
assert len({tuple(row["lanes"]) for row in anchors["cases"]})==10
for row in anchors["cases"]:
    a,b=row["lanes"]
    mid=(a+b)/2
    distance=2.25 if round((b-a)/1.2)==1 else max(2,(b-a)/2)
    assert row["left"]==[mid-distance,0,0] and row["right"]==[mid+distance,0,0]
    assert row["demonstratedGeometricHitOnly"] and not row["failures"]
lines=["// Generated from ArtSource/DeepContactPair/Envelope.json; metres, centre X every 5 cm.",
       "namespace DropIt", "{", "    internal sealed partial class CampaignSmash", "    {",
       "        internal static readonly Outline[] Shapes=", "        {"]
for name in ("DS_HollowStone_Intact","DS_FossilJaw_Intact"):
    shape=data["profiles"][name]
    lo,hi=audit["slots"][name]["hitBoundsLocal"]
    samples=sorted((int(x),y) for x,y in shape["maximumYInPhysicalBroadphaseAtXcm"].items() if y is not None)
    assert samples[0][0]/100-.05<lo[0]-1<=samples[0][0]/100
    assert samples[-1][0]/100+.05>hi[0]+1>=samples[-1][0]/100
    assert all(x==samples[0][0]+5*n and 0<y<=hi[1]+.00001 for n,(x,y) in enumerate(samples))
    assert abs(max(y for x,y in samples)-hi[1])<.00001
    lines.append(f'            new Outline({lo[0]},{hi[0]},{samples[0][0]/100},new double[] // {name}')
    lines.append("            {")
    for start in range(0,len(samples),8):
        lines.append('                '+','.join(str(v) for x,v in samples[start:start+8])+',')
    lines.append("            }),")
lines+=["        };","    }","}",""]
output=game/"Runtime/CampaignSmash.Profile.cs"
source="\n".join(lines)
if '--check' in sys.argv:
    if output.read_text()!=source:raise SystemExit('smash table does not match the reviewed FBX')
    print("PASS deep FBX sha256, real extents, stride and checked-in sensor tables")
else:
    output.write_text(source)

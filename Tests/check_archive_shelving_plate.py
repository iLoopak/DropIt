"""Archive far atmosphere only: preserve the empty play lane and one atlas tap."""
from pathlib import Path
from check_campaign_backdrop_assets import ART, SKY, export_settings, png
import sys

sys.path.insert(0,str(ART))
from plates import Plate, archive_stacks

stacks=Plate()
archive_stacks(stacks)
assert len(stacks)>70, 'missing tier dividers'
for shape in stacks:
    x=[p[0] for p in shape.points]
    assert max(x)<-.775 or min(x)>.775, 'new silhouette entered the center cutaway'
path=Path(SKY/'Archive-Far.png')
size,rgba=png(path,True)
a=rgba[3::4]
assert size==(1024,672) and min(a)==0 and max(a)==255
assert len(set(a))>=24 and 0.13<sum(x>192 for x in a)/len(a)<0.39, 'lost the matte tier shapes or fill limits'
assert export_settings('Archive-Far',False)=='c16bfdae60c551aca08a614d432abb59'
print(f'PASS Archive Far {size[0]}×{size[1]}, {len(stacks)} side-only shapes; compatible sRGB alpha and reusable importer')

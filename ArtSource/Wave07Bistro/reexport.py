"""Re-export native mesh collections; preview washer and slabs never leave Blender."""
from pathlib import Path
import bpy,sys
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src))
sys.dont_write_bytecode=True
from ceramic import export
out=Path(sys.argv[sys.argv.index('--')+1]).resolve()
out.mkdir(parents=True,exist_ok=True)
for name in ('Bistro','Breakfast','BistroFixture'):
    c=bpy.data.collections[name]
    assert len(c.objects)==2 and all(o.type=='MESH' for o in c.objects)
    export(c,out)

"""Regenerate hospitality art. Works independently of Unity."""
from pathlib import Path
import bpy,sys
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src))
sys.dont_write_bytecode=True
from ceramic import bake,paint
import bistro
root=src.parent.parent
out=root/'Game/Assets/DropIt/Art/Wave07Bistro'
proof=root/'Proof'
out.mkdir(parents=True,exist_ok=True)
proof.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
paint(out/'palette.json')
assets={'Bistro':bake('Bistro',bistro.bistro(),out,src)}
assets['Breakfast']=bake('Breakfast',bistro.breakfast(),out,src)
assets['BistroFixture']=bake('BistroFixture',bistro.trolley(),out,src)
from preview import preview
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
ref=next((Path(a[10:]).expanduser().resolve() for a in args if a.startswith('reference=')),src.parent/'Wave0')
if (ref/'DropIt.blend').exists():
    preview(assets,root,proof,'all' if 'all' in args else 'preview' in args,ref)
else:
    for o in assets['Breakfast'].objects:o.hide_render=True;o.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(src/'BistroSuite.blend'),compress=True)

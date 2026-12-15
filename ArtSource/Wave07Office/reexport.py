"""From edited OfficePack.blend: emit safe scratch FBXs in the requested folder."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from publish import names, export
folder=Path(sys.argv[sys.argv.index('--')+1]).resolve()
folder.mkdir(exist_ok=True,parents=True)
for name in names: export(name,folder)

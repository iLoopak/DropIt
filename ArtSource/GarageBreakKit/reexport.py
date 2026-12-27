"""Re-export without modifying game files: append '-- OUTPUT' outside Assets."""
from pathlib import Path
import sys
src=Path(__file__).resolve().parent
sys.dont_write_bytecode=True
sys.path.insert(0,str(src))
from export import export
out=Path(sys.argv[sys.argv.index('--')+1]).resolve();out.mkdir(parents=True,exist_ok=True)
export('GarageBreakKit',out)

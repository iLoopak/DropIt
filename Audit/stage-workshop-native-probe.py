#!/usr/bin/env python3
"""Install the headless driver only into a disposable, identity-stamped QA copy."""
from pathlib import Path
import re
import shutil
import sys

stage = Path(sys.argv[1]).resolve()
stamp = (stage / 'expected-identity').read_text().strip()
if not stage.name.startswith('dropit-skills.') or not re.fullmatch(r'cz\.dropit\.skillcheck\.qa[a-z0-9]+', stamp):
    sys.exit('Refusing to stage anything except an isolated native-skill-tryout project')
runtime = stage / 'Game/Assets/DropIt/Runtime'
if ('"' + stamp + '"') not in (runtime.parent / 'Editor/DropItBuild.cs').read_text() or (stage / '.git').exists():
    sys.exit('Not an isolated build with a unique bundle ID')
source = runtime / 'DropGame.cs'
code = source.read_text()
anchor = 'var relayIntent=CampaignRelayEntry.Select(args,desktop);'
if code.count(anchor) != 1 or 'WorkshopNativeProbe.DataRoot' in code:
    sys.exit('Source changed or stage already prepared; refusing not to test the expected player path')
# A headless invocation intentionally cannot open an ordinary player wallet in shipping builds.
# Map only this disposable QA binary to its args[0] (no gameplay flags) and a fresh scratch wallet.
# The production eligibility predicate, workshop input, physics and settlement code stay intact.
code = code.replace(anchor,
    'if(Application.isBatchMode && Application.identifier.StartsWith("' + stamp + '",StringComparison.Ordinal) && !string.IsNullOrEmpty(WorkshopNativeProbe.DataRoot)){args=new[]{args[0]};desktop=true;}\n            ' + anchor)
source.write_text(code.replace('Application.persistentDataPath','WorkshopNativeProbe.DataRoot'))
shutil.copyfile(Path(__file__).with_name('WorkshopNativeProbe.cs'), runtime / 'WorkshopNativeProbe.cs')
print('Staged QA-only test driver; production source, save and OS input untouched.')

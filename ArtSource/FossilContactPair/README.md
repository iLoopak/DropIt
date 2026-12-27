# Fossil contact pair | original DropIt models

- **Fossilised egg** on a mineralised nest. The pale cap separates along the shaped hairline and leaves a genuinely hollow-looking basal shell.
- **Ammonite** with a honey-coloured raised spiral, ribs and banded shale. Each actual shale half keeps its own segment of the same spiral after the fracture.
- Each intact is the native-metre assembly of its two separately exportable parts. The halves are wholly different by mesh and materials, not generic rubble toggles. All artwork is original; no external logos, fonts, textures or assets. No colliders or animation nodes.

The Blender file is editable, build.py is the deterministic art constructor; verify.py generates the exact compact collision envelope and preserves the original room shell and both stock or optional rear-fossil poses. From the repository root, offline:

    PROOF="$(mktemp -d)"
    blender -b --factory-startup --threads 4 --python-exit-code 1 -P ArtSource/FossilContactPair/reexport.py -- "$PROOF/FossilContactPair.fbx"
    blender -b --factory-startup --threads 4 --python-exit-code 1 -P ArtSource/FossilContactPair/verify.py -- "$PROOF/FossilContactPair.fbx"
    blender -b --factory-startup --threads 5 --python-exit-code 1 -P ArtSource/FossilContactPair/preview.py -- "$PROOF/Fossil-contact.png"

The first two commands use the original and a fresh FBX with no tracked changes. Only for a deliberate art revision, add --write in the final argument group before the fresh FBX path. Preview is a Blender contact sheet, not a Unity capture.

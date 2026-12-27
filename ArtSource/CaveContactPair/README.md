# Geode cavern contact pair | original DropIt models

- Amber calcite on a dark base, separately modelled upper flowstone and root of the formation. A visible seam joins them; both cleavage surfaces are solid material.
- Copper-orange cave survey transit, a wide three-legged stand and detachable optical head with a glass sight, brass gimbal, engraved angles and level bubble. Sculpted geometric details and authored URP material swatches only; no external logos, fonts, textures or licences.
- Each intact is the genuine assembly of that object’s two separately exportable Blender meshes. Fragments are not shared substitutes. Six meshes total; no colliders, particles, rigid bodies, procedural shape masks or animation nodes.
- CaveContactPair.blend is the editable source, build.py is the deterministic art constructor, and the run-time X envelopes are generated from the actual imported triangles. The Blender preview depicts the assets, not the game camera.

Without altering tracked work, reproduce the export-equivalence, profile and room foreground verification from repository root:

    PROOF="$(mktemp -d)"
    blender -b --factory-startup --threads 4 --python-exit-code 1 -P ArtSource/CaveContactPair/reexport.py -- "$PROOF/CaveContactPair.fbx"
    blender -b --factory-startup --threads 4 --python-exit-code 1 -P ArtSource/CaveContactPair/verify.py -- "$PROOF/CaveContactPair.fbx"
    blender -b --factory-startup --threads 5 --python-exit-code 1 -P ArtSource/CaveContactPair/preview.py -- "$PROOF/Cave-contact.png"

The verifier checks both stock rear cluster sockets and both optional JourneyDominants geode poses. Measured local X bounds incorporate the actual FBX axis and imported metre pitches. For a deliberate art revision, pass --write in the final argument group before the fresh FBX path to replace the bounds proof and C# profile. Native graphics/import still require the handoff guard.

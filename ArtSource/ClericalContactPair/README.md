# Clerical Contact Pair | original DropIt asset

A mint office shredder with slotted canopy and paper, and a kraft parcel on a yellow analog counter scale. Each prop's intact mesh is an assembly of two independently authored, closed mesh pieces, with the same visible triangles and materials. The built-in breakup replaces only the impacted intact mesh. The contact profile is sampled from the actual imported silhouette rather than a box spanning the prop's empty edges.

- Blender 4.3.2 source: ClericalContactPair.blend. Procedural source: build.py. Asset and palette in Game/Assets/DropIt/Art/ClericalContactPair.
- Palette colors, identification, and mesh pivots are in palette.json and ClericalContactPair-audit.json. All geometry and materials are original for this project; no externally sourced texture, typeface or geometry.
- The six exported mesh pivots are in native metres: exported Y is up, unity Z is room depth. FBX has no collider or animated model node. The .NET runtime controls the breakup only on a recorded hit. Three existing streamed display slots are used per room, not new rigid bodies.
- preview.py renders a static art contact sheet, not a Unity capture.

Re-export and prove the checked-in geometry without writing to tracked files from the repository root:

    PROOF="$(mktemp -d)"
    blender -b --factory-startup --threads 4 --python-exit-code 1 -P ArtSource/ClericalContactPair/reexport.py -- "$PROOF/ClericalContactPair.fbx"
    blender -b --factory-startup --threads 4 --python-exit-code 1 -P ArtSource/ClericalContactPair/verify.py -- "$PROOF/ClericalContactPair.fbx"

The second command checks the fresh exported mesh, manifold/positive-volume pieces, per-material matching after assembly, exact runtime collision profiles, and the original office foreground with conservative stock plant and chair motion. See ClericalContactPairCheck.json for the checked-in proof. When deliberately regenerating the proof/profile after an art change, pass --write in the final argument group before the fresh FBX path.

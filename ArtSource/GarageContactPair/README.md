# Garages: two optional foreground breakups

Two original Astra meshes: a vermilion garage jack (raised yellow saddle, steel lever) and a tyre on a blue-steel trolley. An intact assembly is a mesh distinct from its two pieces. Units are game metres. The frozen split reassembles to exactly the same material/triangle signature. No imported collider, rigidbody, animation or external textures.

- GarageContactPair.blend, build.py, reexport.py: shared closed primitives from the in-repository ArchiveReturnRack mesh kit.
- verify.py compares the original FBX and one fresh re-export, checks piece bounds and triangles, checks the unoccupied foreground against all four existing garage shells and both placements, and regenerates the exact two X-sweep silhouettes.
- Optional preview.py is a static Blender art study, not a Unity Player screenshot or performance evidence.

    blender -b --factory-startup --python-exit-code 1 -P ArtSource/GarageContactPair/reexport.py -- /tmp/dropit-garage-reexport.fbx
    blender -b --factory-startup --python-exit-code 1 -P ArtSource/GarageContactPair/verify.py -- /tmp/dropit-garage-reexport.fbx

Append --write before the path to refresh the profile and proof JSON after a deliberate FBX change. The two-part source duplicates the assembled pose for measurement; hide the assembled or split meshes to isolate a comparison. BuildCampaignDecor imports the optional prefab; plain builds remove it. Missing or altered art refuses the opt-in rather than substituting an invisible target.

Two crushable props means **per admitted room**, not every room in Garage or the campaign. Each has a separate real reaching route and there is a third clean one. No steering assist, room-template changes or forced double hit. The sensor uses existing 120 Hz position segments. No legacy impacts, pace, Cr, receipts, records or Core conditions change. At most an existing 12-slot frame mounts 9 original pieces plus two intact props; after a hit it shows two separate shards and the unhit original (12 total). No new renderer pool or runtime saved files.

See docs/garage-smash-pilot.md for exact coverage, witnesses and native handoff.

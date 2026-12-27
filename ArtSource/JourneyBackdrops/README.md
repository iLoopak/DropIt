# Original campaign fossil and flow art

The packaged Blender file preserves the far-stage fossils as editable shapes and
the masked channels are reproducible data. No third-party photos, font assets,
or geometry are added. The camera-study room references are DropIt's own Wave0.

From the repo root, a clean art-only export is deliberately non-deploying:

    "$HOME/Applications/Blender.app/Contents/MacOS/Blender"       -b --factory-startup --threads 2 --python-exit-code 1       -P ArtSource/JourneyBackdrops/bake_journey.py -- --deep-study
    python3 ArtSource/JourneyBackdrops/lava_flow.py
    python3 -B Tests/check_campaign_backdrop_assets.py

Run the authoring commands in a disposable copy because they replace the masks
under FlowMasks and the supporting DeepPlates and Proof files. The shader reads
the checked resources in Game/ only. If the style changes, replace exactly
Cavern-Far, Deep-Far, Deep-Near, Mantle-Flow and Core-Flow there and retain
generated Unity importer metadata. Re-check the PNG package before any native
build. Do not copy all intermediate plates or change the launch skyline.

## Technika: original cooling artwork

The Plant band's original near plate has two deliberate shapes: a large pair
of offset cooling elbows and a flanged pressure vessel. They avoid the repeated
rectangular cabinet silhouette in the adjacent Archive. It is matte outer
scenery, not a foreground room prop, filter or light. The middle of the plate
stays transparent, with the old Base and Far plates untouched.

To bake only this proposed layer in a disposable copy:

    "$HOME/Applications/Blender.app/Contents/MacOS/Blender" -b --factory-startup --threads 2 --python-exit-code 1 \
      -P ArtSource/JourneyBackdrops/bake_journey.py -- --plant-near

The review file is `ArtSource/JourneyBackdrops/Optional/PlantRead/Plant-Near.png`.
Compare the side shapes at 640×480 and 1440×900 before replacing the separate
installed `Game/Assets/DropIt/Resources/DropItJourneySky/Plant-Near.png`. Preserve
its importer GUID. `Tests/check_campaign_backdrop_assets.py` verifies asset
format, center clearance and compatible alpha. No play timings, foreground
props, floor seeds or reward rules are involved.

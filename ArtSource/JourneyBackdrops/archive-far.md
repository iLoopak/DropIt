# Archive: distant shelf silhouette

The adjacent Garage keeps its low rounded service tunnels. Archive gains
ranked tall shelving and warm horizontal shelf edges behind its existing
foreground props. This is one decorative far texture, not an interactive
cabinet, another collision or a guide. Existing Archive Base, Near,
registration, and importer remain unchanged. The shelves start outside the
central cutaway; the softer central structures retain their old registration.

In a disposable copy, bake only the proposed far layer:

    "$HOME/Applications/Blender.app/Contents/MacOS/Blender" -b --factory-startup --threads 2 --python-exit-code 1 \
      -P ArtSource/JourneyBackdrops/bake_journey.py -- --archive-far

Review `ArtSource/JourneyBackdrops/Optional/ArchiveRead/Archive-Far.png`, then
copy only that file over the corresponding 1024×672 RGBA resource and keep its
`.meta`. The generic backdrop asset audit and `Tests/check_archive_shelving_plate.py`
can run without Unity. Native review compares single-shot `JourneyPhase-02-Garage.png`
and `JourneyPhase-03-Archive.png` at the same seed, then the short dissolve at
640×480. Do not infer changes to the archive prefab or to the actual fall from a
flat plate render. The separate Plant source/dressing is not a dependency.

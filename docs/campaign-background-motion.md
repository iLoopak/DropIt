# Campaign backdrop motion

The opt-in campaign samples actual falling X/Y, not the camera. The distant layers move down more slowly than near layers. It never uses the Mixed24 catch as a phase boundary. A stopped washer holds its art position; an identical retry produces the same framing at the same physical time. The ordinary 24-storey renderer and the isolated Workshop lesson keep their existing view.

The palette begins to dissolve only **after** crossing a real physical band boundary. A washer caught on the slab sees no hint of the next phase. Only the current and adjacent phase enter one opaque transition; a bounded fade cannot leave an uncovered edge. The camera may change its framing without changing palette or parallax.

**Optional: -campaignPhasePop.** A compact Bangers stamp in the right margin (ground, below ground, cavern, mantle, core) and a single border accent, not a blocking notification. It listens to downward crossings and does not change action timing, solver contact, achievements, receipts, or the end cinematic. The detached core stamp waits for its real ceiling to be opened **and** for the washer to pass it while falling. On real core contact it is already hidden. Nothing carries over into Retry. With **-reducedMotion**, the stamp holds still, has no border pulse, and the foreground and backgrounds retain the unaccented physical-phase dissolve without parallax.

## Reproduce

    dotnet run --project Tests/CampaignBackdropDriftAudit.csproj -c Release -p:NuGetAudit=false

This checks physical runs at 30 and 60 Hz, fixed seven-bay streaming, no pre-cross fade, phase boundaries, Retry, reduced motion and four envelope coordinates at 640×480, 1440×900 and 1440×600. Unity and GPU surfaces are not part of this test.

In the real app, use **-campaignSlice -campaignPhasePop** (or **-campaignProof -campaignPhasePop** in an isolated QA directory) and repeat with **-reducedMotion**. Inspect first visible approach/stop, a real Ground-to-Garage crossing, an entrance to the cavern, and the cap-to-core gap. On both the normal and compact aspect, the right title must stay away from the moving washer and its next bracing decision. At the old Mixed24 catch you must still see the high skyline.

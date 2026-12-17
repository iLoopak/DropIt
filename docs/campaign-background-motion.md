# Campaign backdrop motion

The opt-in campaign samples actual falling X/Y, not the camera. The distant layers move down more slowly than near layers. It never uses the Mixed24 catch as a phase boundary. A stopped washer holds its art position; an identical retry produces the same framing at the same physical time. The ordinary 24-storey renderer and the isolated Workshop lesson keep their existing view.

The palette begins to dissolve only **after** crossing a real physical band boundary. A washer caught on the slab sees no hint of the next phase. Only the current and adjacent phase enter one opaque transition; a bounded fade cannot leave an uncovered edge. The camera may change its framing without changing palette or parallax.

**Optional: -campaignPhasePop.** A compact Bangers stamp in the right margin (ground, below ground, cavern, mantle, core) and a single border accent, not a blocking notification. It listens to downward crossings and does not change action timing, solver contact, achievements, receipts, or the end cinematic. The detached core stamp waits for its real ceiling to be opened **and** for the washer to pass it while falling. On real core contact it is already hidden. Nothing carries over into Retry. With **-reducedMotion**, the stamp holds still, has no border pulse, and the foreground and backgrounds retain the unaccented physical-phase dissolve without parallax.

## Reproduce

    dotnet run --project Tests/CampaignBackdropDriftAudit.csproj -c Release -p:NuGetAudit=false

This checks physical runs at 30 and 60 Hz, fixed seven-bay streaming, no pre-cross fade, phase boundaries, Retry, reduced motion and view envelopes at 640×480, 1440×900 and 1440×600. Unity and GPU surfaces are not part of this test.

In the real app, use **-campaignSlice -campaignPhasePop** (or **-campaignProof -campaignPhasePop** in an isolated QA directory) and repeat with **-reducedMotion**. Inspect first visible approach/stop, a real Ground-to-Garage crossing, an entrance to the cavern, and the cap-to-core gap. On both the normal and compact aspect, the right title must stay away from the moving washer and its next bracing decision. At the old Mixed24 catch you must still see the high skyline.

## Fossil plates and flowing seams

Cavern and Deep have original recessed ribs and ammonite casts on the distant
rock plane. They do not spawn room props, contacts or collectables. Mantle and
Core alone have a bounded 384×252 linear fluid map. Two narrow patterns move
along the authored channels under the near rock without changing the map's
alpha. No new render object or light, no broad bloom overlay.

Lava reads the same physical attempt snapshot as parallax, not wall time.
A stopped drop, receipt, landing pan or pause cannot move the pattern. Retry
seeds no new clock; it starts at zero as the washer goes back to the roof.
Reduced motion pins both layers and lava in place. Optional/malformed fluid
maps keep the ordinary phase art.

    python3 -B Tests/check_campaign_backdrop_assets.py

The checker opens the shipped texture files, checks the importer settings and
GUID map, regenerates each flow mask byte-for-byte, and tests outside-mask
identity and wrap. The lava preview and fossil images are offline illustrations,
not Unity/GPU or native player proof. The actual player should show a moving
highlight at Mantle/Core while falling, the same fixed pattern when the drop
stops, and a fresh start to the flow clock after Retry. Never present the Core stamp
as having won; that remains tied to actual contact and campaign gating.

**Stamp lettering regression.** The optional badges use their unchanged paper
rectangle and a common ink height; size is capped by the measured actual
Bangers glyph extents, so “DO PODZEMÍ!” no longer shrinks on its own. Bounds
reserve both accent and slanted border clearance (including the Czech
Space Mono fallback). The .NET audit checks 640×480, 1440×900, 1440×600,
including the longest “TADY TO ŽHNE!” line. A new native run with
`-campaignProof -campaignPhasePop` additionally writes `-compact.png` at the
same falling snapshot as each major caption. Check the Garage and Mantle
words at both sizes, then Core before and after the breakable cap. These PNGs
are only emitted by the automatic proof, not ordinary play.

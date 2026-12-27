# Fossil chamber crushable pair: private opt-in source review

Exact parent: geode cave pilot 276f8449f0ed831326e4945d00ba819ccf48b043. Underlying PR #9 baseline f9bfdd83946c4a30e9e08e99d9819ab4fb8a1dd1 remains unchanged. Cloud-only source and asset verification; no release, Unity/Mac test or account write.

## Scope and corridor

A fossilised egg with an open fractured shell, and an ammonite whose spiral continues across two shale halves. Independent foreground pieces in the stock fossil room DY_Fossil. Two distinct stock aim paths to the objects, with a genuine miss on the inside edge of one path. This is not a third lane. The robust aim windows are 29 cm, 18 cm and 18 cm (split hit and bypass windows do not overlap). Broad third stock corridor is not present after the Plant brace; after Deep, Mantle has only one. Neither region, trajectory nor unlocking rules were changed to add a target.

The new observer uses only genuine nominal-footprint substep sweeps. It triggers before the slab only at overlap with the actual FBX-derived solid, swaps the one impacted intact mesh for its own two pieces, and uses the existing display slots without registering a fixture, hit pause, impulse, Cr, milestone, persistence or scoring event. The path never snaps toward art. Rendering invalid/missing or disabling this flag leaves the original unchanged. The older lone HollowStone/FossilJaw room (one per seed) is kept intact by this wave regardless of its separate old flag. No Deep-end/Infernal portal, Mantle, DeveloperMass, short, fork or laterally moved path is certified. Native visible clearance of close grazes is still to be checked.

## Coverage in 1,024 seeded stock towers

| Actual phase | Fossil rooms | Earlier protected pairs | New verified pairs |
| --- | ---: | ---: | ---: |
| Cavern | 12,631 | 0 | 10,611 |
| Deep | 34,772 | 1,024 | 26,894 |
| **Total** | **47,403** | **1,024** | **37,505** |

All 37,505 additional structurally suitable rooms passed the exact route windows, across 1,024 / 1,024 seeds; max 48 new rooms in a tower. Other 8,874 fossil positions are protected, structurally excluded or phase transitions (not counting the 1,024 old pilot rooms). The 35,463 rooms with all three paths continuing at least five floors farther can be chosen for a retirement/camera proof. The new fossil, Garage, Clerical and Cave cohorts sum to 115,401 **disjoint opt-in** positions in 390,144 stock playable slab positions, not every playable floor. Base audit compared nearby untouched Roots (18,821 structurally reachable) and the remaining Plant (17,465); neither larger than the fossil increment.

## Cloud evidence

    dotnet run -c Release --project Tests/CampaignFossilPairAudit.csproj
    dotnet run -c Release --project Tests/CampaignCavePairAudit.csproj

- 1,237,665 geometry/aperture samples with actual route breakpoints and 40 socket arrangements. Across 908 independent A/B releases at 15/24/60/144-Hz delivery plus hitches and retry: 5,330 egg, 5,330 ammonite and 5,330 clean approaches, 13,025,192 identical time slices, 365,265 original impacts, 1,816 first/Retry receipts and 454 identical Core contacts. Old Garage, Clerical, Cave and first fossil observers ran alongside both halves.
- 696,080 tested fragment poses, 6,198,912 assertions, a tuned resting pose at extreme X without crossing the actual opening. The complete preceding Cave audit is byte-identical.
- Blender: six independently verified source parts, matching re-export and assembled material geometry within 1 μm; 645 direct clipped silhouette samples and 349 compact records. The stock shell, both rib mounts and both optional fossil-skull poses stay outside the foreclip envelope.
- The example below also passed an independent check of the before/impact/settle capture timing through the real Fall entry point. Rendered contrast, depth, Unity import and native graphics not verified.

## Native gate (not executed)

In a fresh isolated worktree restored at this exact bundle tip, coordinate any later Mac/editor run before touching it. It is not a playable release. Build the art version:

    bash Game/build-mac.command BuildCampaignDecor

Require DROPIT FOSSIL CONTACT IMPORT, not a fail-closed warning. Three actual-campaign proof runs with fresh processes:

    open -n Game/Build/DropIt.app --args -campaignProof -layoutSeed 1 -smashSample fossil-egg -campaignFossilRoster
    open -n Game/Build/DropIt.app --args -campaignProof -layoutSeed 1 -smashSample fossil-ammonite -campaignFossilRoster
    open -n Game/Build/DropIt.app --args -campaignProof -layoutSeed 1 -smashSample fossil-miss -campaignFossilRoster

Repeat all three omitting only -campaignFossilRoster. The proof places an ordinary starting X and applies Space to the actual stock campaign; it does not teleport or inject a contact. Genuine gameplay route to **storey 261** from the roof, about 3:31 simulated time, shortens in wall time under the proof harness. Require DROPIT PROOF PASS mode=fossil-smash. Witness data:

| Approach | X | Contact s | Slab s | Overall stop storey | Original impact signature |
| --- | ---: | --- | ---: | ---: | --- |
| Egg | +2.40 | 211.52813 | 211.65632 | 346 | a1ead2790cb84df9 |
| Ammonite | −0.14 | 211.80562 | 211.92535 | 382 | 444a25d28b85f9be |
| Bypass | +0.14 | no break | 211.92535 | 382 | 444a25d28b85f9be |

Photograph intact/impact/settled wide and compact; retained original shell/rear must match. Verify the true miss in the glancing view, existing open slab, separated fragments' finish, stream-slot recycling, and clean retry. Repeat under optional -campaignArtPilot on both sides and with the old -campaignSmashPilot in both halves before considering integration. Do not mix other private branches or user saves.

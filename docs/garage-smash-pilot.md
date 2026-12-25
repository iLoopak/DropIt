# Garage crushable pair: private opt-in source review

Parent: PR #9's exact f9bfdd83946c4a30e9e08e99d9819ab4fb8a1dd1. No published branch update, no Mac build. Garage was stock rear art only: the existing asset *named* GarageBreakKit is already the Archive case and Plant instrument case, not an installed Garage observer. This pair does not displace any of those.

## Coverage, not all floors

Same deterministic 1,024 seeded stock full-campaign towers (381 playable slab positions plus the separate physical target):

| Existing opt-in planner in parent | Rooms offered by the planner |
| --- | ---: |
| Early kitchen/Home pair | 674 |
| Additional residential roster | 11,203 |
| One fossil Deep room | 1,024 |
| Archive pair | 7,019 |
| Plant pair | 5,063 |
| Hotel roster | 4,367 |
| Garage new pairs in parent | 0 |

Counts represent planner admissions if the relevant art and flags are present, not proof of full-campaign completion or enabled defaults. Stock legacy fixtures occupy 62,292 upper positions and zero below these layouts and are not counted as new pairs. There are 390,144 playable slab positions in this seed sample.

The new pair is admitted to **14,076 / 22,528 Garage positions** (62.5%), across **828 / 1,024 seeds**, at most 17 / 22 on one seed. The 8,452 remaining Garage positions retain stock: 5,120 structural/edge exclusions and 3,332 lacking three independent reachable windows. All four original templates and mirrors are represented. Another 367,616 non-Garage positions are outside this wave, including the other existing pilots above. This is coverage with the flag enabled and the validated prefab available, not the stock launch.

## Independent tests in cloud

CampaignGaragePairAudit links actual Fall, game layouts, sensor, credits and Core verification. Reproduce (installed .NET 8 SDK):

    dotnet run -c Release --project Tests/CampaignGaragePairAudit.csproj

- 1,024 deterministic roster comparisons; 464,508 aim-window measurements. All four stock garage variants are represented among the accepted placements.
- 503 stock/opt-in A/B simulations across seeded representative templates, including usable aiming margins, 15/24/60/144-Hz outer updates, hitches and retry. In targeted rooms: 2,807 jack strikes, 2,807 tyre strikes, 2,807 clean crossings. 2,113,954 identical trajectory time slices; 179,755 identical original impacts, 1,006 identical first or repeat receipts, and 167 identical genuine Core contacts. No wallet access.
- 60,698 poses across legal hit-X paths and both mounting sides, including fragment bounds, floor openings and separate pad depths. An initial 116° final tyre roll could not rest clear of the gap at extreme aim; 90° final roll is validated. Blender checked 613 samples against direct imported-triangle clipping and 64 foreground geometry checks across shell/mirror combinations.

## Native handoff (not yet run)

Use an isolated worktree from the bundle at its exact tip before running anything on the user Mac. Clear active editor/game ownership with the root first. Build the art version from that worktree:

    bash Game/build-mac.command BuildCampaignDecor

Confirm DROPIT GARAGE CONTACT IMPORT, not the fail-closed missing/art mismatch warning. Build target stays Game/Build/DropIt.app in that isolated worktree. Candidate flag is -campaignGarageRoster, independent from old -campaignSmashPilot, and remains off without it. Mac Editor and the clean default launch must retain the original room without this flag. Do not mix with DeveloperMass, other scene proofs or any alternate campaign recipe. No user save should be opened for proofs.

Example with the stock footprint at seed 1, **storey 153** (rank 152, overflow, mirrored). The native proof runs real stock roof aim + Space and real streamed slots, without teleport, injection or layout replacement. Run separately, each with a fresh process and independent capture directory or log. Full 1440×900 and 640×480 images get captured by the established PlayerProof mechanism.

    open -n Game/Build/DropIt.app --args -campaignProof -layoutSeed 1 -smashSample garage-jack -campaignGarageRoster
    open -n Game/Build/DropIt.app --args -campaignProof -layoutSeed 1 -smashSample garage-wheel -campaignGarageRoster
    open -n Game/Build/DropIt.app --args -campaignProof -layoutSeed 1 -smashSample garage-miss -campaignGarageRoster

Compare each against the same command **omitting only** -campaignGarageRoster before combining with any other candidate. Require DROPIT PROOF PASS mode=garage-smash. .NET witness expectation:

| Input | X | Contact s | Slab s | Original impact signature |
| --- | ---: | ---: | ---: | --- |
| jack | 2.40 | 124.78916 | 124.94128 | a1ead2790cb84df9 |
| tyre | −1.20 | 125.15457 | 125.31241 | a37a4ff86a39d370 |
| bypass | 0.00 | no break | 125.07310 | d3363d3991f58176 |

Before crossing, there must be 9 unchanged rear/architectural meshes and 2 intact props; after a true strike, 9 + unhit original + 2 distinct shards, no shell or adjacent slot change. A bypass stays intact. The proof checks that the retired bay no longer shows those meshes. Independently try an actual player retry to see the intact visuals again. Existing archive A/B, foreground lighting in native Unity, rendered sidewalls, target body presentation calibration, and macOS full clean packaging remain native guards, not claimed by cloud evidence.

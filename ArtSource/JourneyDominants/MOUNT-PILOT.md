# JourneyDominants · visual pilot on the full campaign

The full route has **381 breakable slabs + 1 separate curved core target**. This optional rear art pass changes neither. A normal `Build` excludes the review prefab; a pilot build uses the same scene and only selects this art with **both** `-campaignSlice -campaignArtPilot`. The latter flag alone doesn't start a campaign or account. Missing, partial, duplicated, mispositioned or out-of-envelope imported art leaves base visuals in place.

## One existing slot, one occupant

- `Office_Cabinet`, `Hotel_Bed` and `Apartment_Settee` give up their renderer only in the matching stock shells. The contact furniture in front is unchanged. Pooled rooms restore their original renderer and cabinet contact shadow on parking. Resolve those references at warm-up, not during the fall. The replacement borrows slot zero of the existing inert campaign frame.
- The root, geode and skull are choices for the actual root, cave and fossil shells, including the original mineral crossovers. Basalt, clinker and lava-bank shapes replace the loose mantle vent. A replacement takes slot one **instead of** the existing loose piece; no new light, particle emitter, interactive object or collider. The gap in the lava-bank stays empty. No new per-floor GameObjects.
- A rank/seed hash draws no numbers from the campaign generator. Keep the introductory pair, each band's endpoints, marked previews, Infernal alcove, mantle cap and curved target intact. Isolated three-storey practice never borrows campaign art. The separate 38-row micro diagnostic may swap only upper furnishings; all its lower members are landmarks or endpoints.
- Extend this pilot conservatively: office authoring with an alternative cabinet/whole room is mutually exclusive with the OfficeIsland unless that new pair is measured. Dining back-wall replacements must retain the fixture and pendants; do not treat their whole wall as a small rear prop. New geology must compete for the same single loose slot by **resolved shell**, not just by phase. Test those combinations before including any.

## Reproduce the offline gates

Run at repository root; the Blender pass consumes the live C# selector poses, not the independent design-catalog sockets.

```sh
dotnet run --project Tests/CampaignDecorAudit.csproj -c Release -- ArtSource/JourneyDominants/JourneyDominants-audit.json
dotnet run --project Tests/CampaignDecorAudit.csproj -c Release --no-build -- --poses /tmp/DropItDecorSockets.json
blender -b --factory-startup --disable-autoexec --threads 1 --python-exit-code 1 \
  --python ArtSource/JourneyDominants/verify_live_mounts.py -- /tmp/DropItDecorSockets.json
```

Source checkpoint against `c41aa73`:

- 512 full maps, 512 unique decoration plans; mean 117.87/381 swaps (98–137). Another 512 micro layouts. Starter 41 first witnesses, **zero-based**: hotel 4, apartment 13, office 25, roots 225, geode 228, skull 260, lava slot 347, basalt 349, pumice 357.
- Real `Fall`/`CampaignRun` A/B: 1,536 matched pairs at 20/30/60 Hz and 238,302 identical contacts, including 320 matching #51 terminal witnesses, 1,152 matched in-memory first/repeat CR receipts, 128 actual lateral moves in the supported Mixed24 profile. No player saves or live pricing. Separate stock, practice, wallet and Core51 regression suites passed.
- Original FBX: 861,372 bytes, 30,090 stored raw triangles total. Measured replacement-only peak in these managed windows: 32,810 raw triangles and 54 raw material slots. At most seven active bays, still twelve available mounts per bay. These are **not** total-scene counts, GPU timings, measurements of shadow/debris or evidence of camera visibility.
- Blender: 24 exact poses, 128 non-intersecting static mesh pairs, 640 additional 2 mm tolerance checks; includes the office chair settling yaw bound. Nearest new depth Z=1.294307 m, against the 1.24 m rear-corridor reserve.

## Native gate (pending, not run by the offline suite)

In an isolated checkout with a reserved Unity / Player slot: `bash Audit/native-decor-pilot.sh --build`. This builds and ad-hoc signs the review app, renders seed 41 with and without the visual flag, and runs classic Mixed24 with the flag. The proof checks programmed vs actual mounted renderers at every rank, compares the full sweep hash and requires distinct native capture files for each of the nine hero poses. Inspect the A/B frames in the printed proof directory before promoting anything. Different image bytes alone do not prove readability or acceptable frame time.

# Archive logistics: foreground breakaway pilot

This is a roster for one campaign band, not a second solver and not a
two-props-per-floor claim. The scope is unprotected Dispatch and Intake
rooms. Archive shelving, work surfaces, parked trolley, the 404 case and
all other phases retain their original roles. Both props are ordinary
pass-through breakables with **no** added Cr, resistance, pickup, score,
persistence, or random draws.

- Original return rack: **1,348** solid tris, three original fracture
  meshes (stand/hopper/sign). The source FBX is SHA-256 `b4bab4e…bd8a`;
  `SourceFit.json` documents the author's exact import, paint, pivot and
  independent geometry checks. This is not the different 546T candidate.
- Garage parts case: **2,588** solid tris, four fracture meshes. Source FBX
  `5f465e5…003e`. Reused as an incoming shipment, not cloned twice in a
  room. This patch does not mount it in Garage or Plant.

## To regenerate / extend safely

`Roster.json` admits only two named stock templates with a verified 7-slot
back wall. It binds the exact asset pair, orientation, approach margins
and render parts. Generate/read the C# envelope table with:

```sh
python3 -B ArtSource/ArchiveReturnRack/check_roster.py      # verify, not write
python3 -B ArtSource/ArchiveReturnRack/check_roster.py --write
dotnet run --project Tests/CampaignArchiveRosterAudit.csproj -c Release
```

The check clips actual FBX faces, both mirrored template layouts, body
width and authored tops. One intact prop plus the largest actual breakup
uses at most five of the five spare slots in each existing 12-slot bay.
There are still only seven live bays and no new per-floor Unity objects.
A proved gap separates the physical contact bands; the roster requires
the real fixed-X campaign and does not claim both can break on the same
drop. Future lateral or same-lane profiles need a separate render budget.
Room/slot identity is stable within a seed, and Retry resets the state.
The original falling body's sweep is the only trigger. The idle plan is
assembled before falling, retains candidate positions through the
attempt, and never fills in unreachable X intervals.

On the exact baseline: **7,019 / 22,528** possible Archive sample rooms
(1,024 seeded towers; 828 have at least one, up to 9 per 22-room band).
All mounted pairs have actual independent witnesses, plus one actual
bypass, tested at the nominal approach and ±0.145m. Unproved rooms remain
as before. Across 7,460 paired launches, the ordinary engine had identical
physics, 2,669,895 ordinary contacts, 14,920 first/retry receipts, and
2,486 Core hits. This is a safe selective coverage step, not default
art distribution or the full target.

## Native checklist (not run)

Use a fresh guard before every Editor/Player invocation, no profile
writes, and preserve the original source during generated prefab export.
Run `BuildCampaignDecor` in an isolated checkout. The build must report
`DROPIT ARCHIVE CONTACT IMPORT two solids, seven authored pieces.`
On the signed Player:

- `-campaignProof -campaignArtPilot -layoutSeed 42 -smashSample archive-case`:
  control, no new models or hits; expect `6c6a40625f1171e4`.
- Repeat with `-campaignSmashPilot`: the actual rank 182 left case breaks
  into four pieces on the drop at X=0, right rack intact, before the slab.
- With all flags, change sample to `archive-rack`: X=+2.4, three pieces
  and untouched case; hash `b451f2fbd195803b`.
- With all flags, `archive-miss`: X=+1.2, both objects intact. Hash
  `5adffec9eb131793`.
- At both sizes check the intact/impact/settled frames, no clipping and no
  slot leak on room retirement. Recheck old Deep and Kitchen samples,
  whole journey hash and standard Mixed24.

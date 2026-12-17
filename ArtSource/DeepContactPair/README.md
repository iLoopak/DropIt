# Two real smashable props in one fossil room

This is a deliberately bounded **one-room pilot** in the full campaign. The
stone and fossil jaw sit in front at Z=0, independent of the rear display.
Each can be hit separately by the player's actual drop. Existing heavy
fixtures, 381 scored slabs, the detached target, Ráz practice, micro-38,
normal 24 and the wallet are unchanged.

Use **BuildCampaignDecor** and opt in with `-campaignSlice -campaignSmashPilot`.
`-campaignArtPilot` is compatible but independent. No extra prefab goes into
the normal build. Without the smash flag, or without a valid pack, no targets
or observer are installed. No developer mass, teleport or forced launch.
Use `-layoutSeed 41` for the starter layout, or `-layoutSeed 73104581`:

| seed | storey (1-based) | stone only | jaw only | bypass reaching both |
|---|---:|---:|---:|---:|
| 41 | 307 | +0.98 | +2.62 | +2.18 |
| 73104581 | 300 | −2.40 | +2.40 | not certified |

Signed X is the aim location in metres, not an angle. A fixed start at −2.40
on seed 41 stops at storey 3, **not** an example of a successful bypass.
The rig chooses only intact unreinforced fossil displays with no replacement,
heavy obstacle or final infernal diorama. It checks each canonical lane's
actual predicted reach individually; if fewer than two survive, it offers
nothing. It never assumes the interval between two surviving rails is clear.
The anchors are fixed when the tower is bound and never move to chase a shot.

## Contact and art contract

- One signed 120 Hz physical segment drives a one-way sensor. The first
  swept overlap is latched once per object per attempt. It cannot change
  energy, credits, aim, slab contacts or save data. No PhysX step or new
  colliders. Every hit replaces only its actual object with its 4 or 3
  authored pieces, using the existing streaming frame and rubble gap rule.
- The trigger is an upper profile through the game's 1.00 m washer half-width,
  sampled every 5 cm, interpolated and clipped at the true horizontal bounds.
  Both props are shorter than the washer. The shell's optical width varies
  with yaw/tilt: this is **not** arbitrary per-triangle contact or penetration
  through cavities. Authored BVH reports cover the ten anchor arrangements
  and selected actual poses; they are not native Unity screenshots.
- Source: this directory's `DeepContactPair.blend`, selection of nine meshes
  with original names, pivots and seven paints. Blender FBX: forward +Z, up Y,
  apply unit scale, FBX_SCALE_UNITS, bake space transform, geometric normals
  (mesh_smooth_type OFF), triangulate, no animation, no leaf bones. Do not
  add the archive or rear pack. `Exact-front-fit.json` records the source
  audit and asset hash. `Anchors.json` and `Starter-geometry.json` record
  separate BVH checks, not permission to move colliders. Re-exporting the FBX
  requires re-verifying the digest, poses and clipping data in `Envelope.json`;
  regenerate the C# table with `python3 ArtSource/DeepContactPair/bake_envelopes.py`.

## Reproduce from repository root

```sh
python3 -B ArtSource/DeepContactPair/bake_envelopes.py --check
dotnet run --project Tests/CampaignSmashAudit.csproj -c Release
# macOS: isolated, idle checkout with an available Unity license only
bash Audit/native-decor-pilot.sh --smash-build
```

The portable test pairs unmodified and observed falls, including retries,
at 5/20/60 Hz and checks actual terminal, receipt and first/repeat outputs in
memory. The native script verifies a signed player, cold flag-off and both
sides of two fixed seeds, a reachable clean miss, real pre-contact, breakup
and after frames at two sizes, then full and 24-floor regressions. All native
test drops use read-only proof mode. No claim of coverage on other floors.

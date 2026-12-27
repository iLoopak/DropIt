# Two upper-floor breakaway props

One bistro wash rack with green-trim porcelain and a separate wooden stand;
one wicker laundry hamper with a folded teal towel. Both use the stock
Bistro/Home paint IDs. The bistro stand is intentionally different from the
stock breakaway drinks trolley; do **not** disable or rescore that trolley.
This kit does not contain a collectible and does not touch the rare archive
case. The original source-only dossier below describes each individual
kit. A separate **opt-in kitchen pilot** uses both together: the plate rack
at the right side of a furnished apartment, laundry hamper on the left.

On a full campaign art build use `-campaignSlice -campaignArtPilot
-campaignSmashPilot -layoutSeed 9`. The second storey is a sampled
apartment: aim left at −2.4 m to break the hamper, right at +2.4 m for
the dishes, or straight down to leave both alone. No upgrades or extra
credits. Seed 41 offers a later example at storey 8, using −1.2 m,
+2.4 m and centre. This is not a two-props-per-floor rollout.

The planner chooses at most one suitable upper apartment among storeys
2–24 and skips existing fixtures, dressings, supports or blocked lanes.
The indivisible pair is armed only if both complete kits are present.
The original slab still resolves independently. No meshes, particles or
extra bays are created during a fall; the fragments occupy the same live
campaign render pool. No paid fixture, receipt or persistence hook.
Run `python3 ArtSource/BreakUpper/check_home.py` from the root to verify
the solids, clipped geometry profiles and all three existing furnished
layouts. `Tests/CampaignSmashAudit.csproj` compares complete falls,
including failed approaches and repeated receipts; the guarded native
`Audit/native-decor-pilot.sh --smash-build` checks actual mesh visibility,
settlement and pool retirement at two resolutions.


| FBX | Ordered moving pieces (_Piece01–04) | Intact / sum of pieces |
| --- | --- | ---: |
| `BB_Bistro.fbx` | stand, lift-out rack, plates, cups | 4,240 / 4,240 tris |
| `BB_Apartment.fbx` | left wicker, right wicker, rim, linen | 3,604 / 3,604 tris |

For each model keep the imported `*_Intact` visible at rest and all four
`*_Piece0n` hidden. On a confirmed contact hide the intact mesh and only
then show its pieces, all with the same ground pivot and original local
frame. At identity the material/triangle set is identical. If a trajectory
needs a centre of rotation, use the fragment's AABB midpoint from
`BreakUpperCheck.json` or the explicit centre in `BreakUpper-manifest.json`,
not the shared ground pivot. The latter is for asset placement, not spin.
Stock paint metadata in `palette-reference.json` is reference-only; bind
using the existing swatches by ID. There are no imported colliders,
Rigidbody, particles, scripts or external textures.

## Placement

Units are game metres. Game X/Y/Z correspond to Blender X/Z/Y, with the
already-used +180° Y wrapper for Unity. Y=0 is the visible floor plane;
each asset reaches Y=1.15, as does the stock Bistro fixture. The full
bounds are about X±.54, Z−.357…+.399. Do not equate the full-tall AABB
with the actual high contact surface: use the imported shape or validate
a narrower contact window from `localVisualBiasTop1_09` in the audit.
No bounce, resistance, collect or Cr value is defined here.

- 45 checks on nine X positions in both old dining shells and all three
  apartment dressings. These prove static resting clearance against real
  Blender room triangles, not arbitrary airborne poses.
- With X contact clearance expanded by a nominal 1 m washer half-width,
  a new same-height prop needs at least 3.52 m from the real trolley's
  centre to avoid ambiguous simultaneous contacts. For a trolley at −1.20
  use +2.40/+2.70/+3.64 and mirror for +1.20. With a central trolley,
  +/-2.40 or +/-2.70 are **not** disjoint; ±3.64 still has a reachable
  leading edge. Verify actual weak route before adding a prop.
- An offline audit of 31,959 real Bistro/Breakfast/Apartment records
  (768 seeds) found 14,859 layouts with room for two total and 1,198 with
  room for three under these conservative same-plane rules; 14,431 fit
  only one and 1,471 fit zero. The rest need a different height band or a
  properly proved nonblocking contact before counting as 2–3. Existing
  safe seam(s) and the certified route take precedence over count.
- Art only: do not infer native mesh import, contact, break animation,
  trigger, physics, payout or in-game visibility from this package.
  Preview images show an inspection separation only, not a game event.

## Regenerate and verify

Run from the root of a disposable checkout, with Blender 4.5:

```sh
blender -b --python-exit-code 1 --python ArtSource/BreakUpper/rebuild.py
blender -b --python-exit-code 1 --python ArtSource/BreakUpper/verify.py
blender -b --python-exit-code 1 --python ArtSource/BreakUpper/preview.py -- /tmp/dropit-preview
dotnet run --project ArtSource/BreakUpper/BracketAudit.csproj
```

The Blender check verifies actual FBX vertex/material assignment, closed and
outward-oriented solids, same-origin fragment rest assembly, source re-export,
and stock room clearances. The .NET project links the actual runtime recipe
sources but makes no changes. The model scripts overwrite the generated
Blender and FBX outputs when explicitly run.

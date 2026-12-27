# Spis 404: Levá ponožka

Optional, single-mesh campaign visual for the stock evidence case. The new
Blender original shows one folded red sock with a pale cuff. The raised Czech
labels and striped cloth are geometry, not emissive cues or a collectible.
Keep the existing `UG_Rare404` key, `joke` mount, `rareAmbient` role, per-seed
frequency, pose and every other archive piece unchanged. This kit is **not**
the full four-prop ArchiveProps set.

- Model: one static named renderer, 3,588 triangles, nine URP paint slots
  (six original BelowDeck swatches and three local fabric shades).
- Game axes X across, Y up, Z depth; original pivot (0,0,0), identity mount.
- Measured new bounds [−0.780, 0, −0.373] to [+0.780, 0.786, +0.3265] metres,
  contained in the original [−0.7915, 0, −0.377] to [+0.7915, 0.788, +0.328].
- No asset changes to the stock FBX, generated blueprints, fixture,
  surface/slab collider, receipts, rare selector, save or achievements.

Rebuild in Blender 4.5: `blender -b --python ArtSource/ArchiveRare/rebuild.py`.
Audit a fresh checkout without overwriting checked-in art:
`blender -b --python-exit-code 1 --python ArtSource/ArchiveRare/verify.py`.
The measured FBX hash, source Blender re-export and geometry are recorded in
`ArchiveRareCheck.json`; this verifies Blender data, not a Unity import.

Keep the existing `BuildCampaignDecor` build and `-campaignArtPilot` launch
switches for the separate optional hook. Only the full campaign can opt in.
Default build removes the generated optional Resources prefab and does not
reference this mesh. Missing, invalid or out-of-bounds art leaves the
original model. The staged import checks the three new material IDs before
creating any paint files and reuses the already-generated stock paints.
The standard 24 and micro profiles never load the substitution.

Suggested native A/B after integrating the minimal hooks: same full campaign
at seed 23, archive ordinal 15 (zero-based), with and without the art flag;
verify both the actual rendered slot and the same physical contacts. Seed
4881 is the negative control (no rare mount). Verify a clean standard build
does not include the optional prefab; do not treat an IMPORT line or a
catalog-ready log alone as evidence of a photographed/native mount.

# Infernal backdrop opt-in / 0867d6f

This is **only a presentation preview** of the existing last-Deep IF_ diorama.
It does not enable a whole infernal region, a different interior, a Guide, a
payout or a save migration. The old fossil shell and Mantle are stock. New
interior work has a separate owner, flag and pack; the backdrop works with
the original validated IF_ diorama and makes no demand on that work.

On desktop, after a native build is made, add **both** arguments to select
the physical campaign and the optional background:

    -campaignSlice -campaignInfernalBackdropPreview

For the existing 38-floor test route use **`-campaignMicro` instead of
`-campaignSlice`**. Do not mix in official wallet/end-state claims during art
testing. Neither command changes how a player reaches the chamber.

## Boundaries and compatibility

- Start and end are the two physical slabs of `layout.At(CampaignPhase.Deep).Last`,
  derived from existing `Fall.SlabY` and `Fall.Spacing`. This is not a new game
  phase. The pack cannot peek above the entry, after the lower slab, or in a
  previous phase transition. The fade around each edge stays inside the same
  bay. A one-Deep-chamber layout preserves its stock incoming blend first.
- Only a fully validated Base/Far/Near trio is assigned. These 1024×672 layers
  use the ordinary atlas aspect/viewport bound and single existing quad.
  Optional linear 384×252 Flow uses the real attempt's existing 14 s clock,
  not render time. In reduced motion, use static registrations and phase 0.
  Missing/wrong required art leaves normal Deep; missing/wrong Flow preserves
  valid static Hell. With the flag absent no mention of the optional pack is
  sent to the asset loader. No textures are loaded by a frame.
- Geometric matte clearance: the central Near columns 358–666 are
  transparent. Foreground states, hit surfaces, marker and wallet code are
  unchanged. The separate Ember layer authored in Blender is intentionally not
  imported in this preview.

Cloud / non-Unity validation from repository root:

    dotnet build -c Release Tests/InfernalBackdropPreviewAudit.csproj
    dotnet Tests/bin/Release/net8.0/InfernalBackdropPreviewAudit.dll
    dotnet Tests/bin/Release/net8.0/InfernalBackdropPreviewAudit.dll -campaignInfernalBackdropPreview
    python3 -B Tests/check_infernal_backdrop_preview_assets.py
    python3 -B Tests/check_campaign_backdrop_assets.py
    dotnet run -c Release --project Tests/CampaignBackdropDriftAudit.csproj

The audit compiles and observes the real atlas with test doubles for Unity
texture, material and resource bindings. It drives actual physical Fall
steps in both existing profiles at 30/60/144 FPS and compares contact traces.
It also verifies the UI camera UV range at 4:3 through 2.4:1. This is not
evidence of a native Unity playtest. Atmosphere/composition approval came
from the actual-scale joint Blender preview, not from either CLI audit.

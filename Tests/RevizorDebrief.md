# Revizor: opt-in campaign debrief illustration

On a standalone campaign with `-campaignSlice -campaignWalletPilot -debriefArtPilot`, Revizor can peek over the authentic **Účet za škodu** in the existing right rail. He is not a button. No second receipt, dialog, audio, wallet/storage, route, or input change. The existing transparent Blender art is unchanged; UVs take only the head and shoulders. The real jagged receipt mesh and its shadow draw in front of the bottom 9 UI units of art. That is above the first ink at 14 units, never on a number or other text.

The existing UI must have accepted a current real stopped campaign settlement. The intro/warm-up row, aiming, falling, rehearsals, aborts, saved history, and diagnostics don't cue it. A genuine ordinary **+0 Cr** receipt is still eligible. In reduced motion, there is no transition; normal motion is opacity only, and reopening the same case doesn't restart it.

Only the actual receipt and shadow may move: normally 122 UI units at 1440 × 900 and never more than 140 physical pixels. No resizing or new input surfaces. The active screen and safe area must accommodate the original footprint, the prospective receipt + shadow and the crop above it. The entire result stays inside the stock right rail, clear of the world, F1/F2, Dílna, spent-charge and bottom controls. If the stock cannot shift safely or the head becomes too small, try the old underneath layout without moving the stock. If that also doesn't fit (including 1280 × 720 and 640 × 480), show normal paper only.

## Offline check

```sh
dotnet run --project Tests/RevizorDebriefAudit.csproj
```

This tests real physics/settlement, art policy, safe placement/motion, HUD reservations, and the original fallback. It does not substitute for Unity UI/import verification.

## Next signed batch's native witness (not in the release build)

Use a fresh scratch profile, never a user's wallet. Build exactly the combined candidate with the current project version, separately from any scratch instrumentation. In a uniquely identifiable disposable standalone app and profile, replay the previous authenticated `PresentationBatchWitnessScratch` receipt scenario with `-campaignSlice -campaignWalletPilot -debriefArtPilot`, unchanged normal world controls and no seed/DEV flags. Assertion hooks stay in a private witness only.

1. At 1440 × 900 and 1920 × 1080: take the first ordinary 18 m +8 warm-up, then real same-aim retry for an authentic +0 Cr. Capture the full display, not a crop alone. Compare signed stock source a187059; all receipt labels, case number, depth, lines, and +0 Cr match. The character is above the translated paper, the physical jagged top hides the base, and the full head shows. Inspect earliest visible and settled frames. No art with the flag removed or during warm-up.
2. Assert source receipt rect, shadow and art in actual Unity screen coordinates; requested texture UVs match the scoped crop, and the art sibling index is earlier than the real shadow/paper. At 1440 × 900 expect ~122px stock shift versus the off control, ≤140px at Full HD. No changed shop toggles, R / P / space / Nový pokus hit areas, or tower/camera; no art raycast/interaction. Existing paper hit area follows its paper; the portrait center is not a wallet hit.
3. Exercise a genuine subsequent taller positive receipt that adds new depth and the brace/ground rows, using the active stack's real lane. If the natural ending covers it, capture only after the actual ending yields control back. Check the paper and its shadow don't cover the spent Ráz / Nový pokus rail, or see ordinary paper at its stock y when the new composition cannot fit. Do not construct a dummy receipt or alter campaign money to fill the window.
4. Open and close Dílna on the settled retry; the portrait clears with the paper and returns opaque, without replay or money/body changes. Retry/aim, abandon or rehearse: no stale portrait. Run `-reducedMotion` and check direct opaque first eligible frame; run `-screen-width 1280 -screen-height 720` and 640 × 480, and if available native resize back to desktop. The compact paper should be at the original rail location with unchanged figures and no cropped head. A true inset/offscreen rail should fail safe. Compare real depth, balance/revision, unique attempt and release build type against stock; no extra audio.

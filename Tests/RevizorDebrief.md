# Revizor: opt-in campaign debrief illustration

On a standalone campaign with `-campaignSlice -campaignWalletPilot -debriefArtPilot`, an original solo Revizor render can sit underneath the authentic **Účet za škodu** in the existing right rail. He is not a button. No second receipt, dialog, audio, wallet/storage, route, or input change. The art ships as a small transparent native Blender export (576 × 672); the editable source is retained separately.

The existing UI must have accepted a current real stopped campaign settlement. The intro/warm-up row, aiming, falling, rehearsals, aborts, saved history, and diagnostics don't cue it. A genuine ordinary **+0 Cr** receipt is still eligible. In reduced motion, there is no transition; normal motion is opacity only, and reopening the same case doesn't restart it.

The actual receipt pixel bounds supply the top and width. Art cannot occupy the tower corridor, overlaps no active sibling in the wallet rail, and leaves room for lower controls including a spent charge notice. Below 1120 × 680 available pixels, with an unsafe or very tall receipt, or with an unreadably short art slot, only the unchanged receipt is drawn. 1280 × 720 currently intentionally falls back to paper only.

## Offline check

```sh
dotnet run --project Tests/RevizorDebriefAudit.csproj
```

This tests the current wallet's real physics/settlement path as well as policy, layout, and fade math. It does not substitute for Unity UI/import verification.

## Native witness to capture before enabling by default

Use a fresh scratch profile, never a user's wallet. Build exactly the combined candidate with the current project version. Run a public standalone build as usual with the three flags above (not a proof or DEV build).

1. At 1440 × 900 or 1920 × 1080: use an ordinary launch that earns the +8 warm-up, then retry the same route at the same aim. Screenshot the authentic +0 Cr receipt and sole portrait underneath it. Capture the same seed/run without the art flag; receipt content, wallet state and HUD click targets must match.
2. Open and close Dílna on the settled retry; the portrait disappears with the receipt and returns fully opaque, without starting a second transition. Aim or release another attempt and verify it disappears. Run an abort/rehearsal and check no stale portrait.
3. At 1280 × 720 and 640 × 480, screenshot normal unoccluded receipt/controls with the portrait hidden. Use `-reducedMotion` and capture the first eligible settled frame: direct opaque art, no slide. If a separate runtime safety override isn't available, verify the bounds using the game's native resolution by relaunching with `-screen-width` and `-screen-height`.
4. Check portrait object has no raycast, button or event component; click-through equal to stock behavior at the same location. Tall/max line receipt or unsafe slot must win. No change to controls or final modal, and no new player state.

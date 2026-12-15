# Workshop entrance / animation prototype

Subsequent to the workshop poster. Only from the hanging, aiming play state:
move the actual scene camera toward the washer for 0.33 seconds, then reveal
the poster through a navy blueprint sheet's jagged punched hole. A handful of
drawn paper scraps briefly follow the screen motion. The camera's original
position and orthographic size are restored as the tear appears. No washer pose,
collision, currency, profile, simulation time, floor or audio changes.

The workshop captures input for the entire 0.61 seconds, including the last
frame. Escape or P during the entry skips to the intact workshop; the next
press exits. Enter, drop/retry or mouse clicks cannot act early. On landing
the shop opens instantly in place. The normal registered workshop view can
also be opened without any tween using `-reducedMotion`; the app's original
F1 camera-shake and F2 impact-freeze controls are unchanged. Existing economy
automated proof is intentionally instant so it continues testing the content
and focus path deterministically, not real-time rendering.

## Checks

```sh
dotnet run --project Tests/WorkshopEntry.csproj -c Release
```

The test covers camera and tear scheduling at 20–240 Hz; it is not a native
Unity capture. Run native custom probe or a real click/keyboard playtest before
shipping: aim off-center, open the workshop, check continuity, skip once,
close and retry. Open from a completed fall; compare recovery to the same
receipt, floor, camera and credit. Repeat with `-reducedMotion` and at compact
640×480. Do not copy real account data for the automated proof.

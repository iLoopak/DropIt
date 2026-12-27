#!/usr/bin/env bash
# Real, windowless native Player. Metal is required for the authored campaign.
# No input injection into the desktop; no production preferences, wallet or checkout.
set -euo pipefail
[[ $(uname -s) == Darwin ]] || { echo 'Requires macOS, Metal and Unity 6000.3.29f1.' >&2; exit 2; }
root=$(cd "$(dirname "$0")/.." && pwd)
idle_unity(){
  local commands
  commands=$(ps -axo comm) || { echo 'Cannot verify Unity/DropIt is idle; stopping safely.' >&2; return 3; }
  if grep -Eq '/(Unity|DropIt|DropItSkill-qa[[:alnum:]]+)$' <<<"$commands"; then echo 'Unity or DropIt is already running; leaving it alone.' >&2; return 3; fi
}
idle_unity
prep=$(bash "$root/Audit/native-skill-tryout.sh" --prepare); printf '%s\n' "$prep"
stage=$(printf '%s\n' "$prep" | sed -n 's/^Temporary project: //p'); [[ -n "$stage" && -d "$stage/Game" ]]
# Always stage the probe belonging to the very same commit as the archived Game sources.
git -C "$root" archive HEAD Tests/check_unity_asset_ids.py Audit/WorkshopNativeProbe.cs Audit/stage-workshop-native-probe.py | tar -xf - -C "$stage"
python3 "$stage/Tests/check_unity_asset_ids.py" "$stage/Game/Assets"
python3 "$stage/Audit/stage-workshop-native-probe.py" "$stage"
bash "$stage/Game/build-mac.command" Build
app="$stage/Game/Build/DropIt.app"; plist="$app/Contents/Info.plist"; actual=$(/usr/libexec/PlistBuddy -c 'Print CFBundleIdentifier' "$plist")
[[ "$actual" == "$(cat "$stage/expected-identity")" && "$actual" == cz.dropit.skillcheck.qa* ]]; codesign --verify --deep --strict "$app"
exe=$(/usr/libexec/PlistBuddy -c 'Print CFBundleExecutable' "$plist"); run=$(mktemp -d "$stage/test.XXXXXXXX")
idle_unity
printf 'Running offscreen. Output: %s\n' "$run"
DROPIT_PROBE_DATA="$run" "$app/Contents/MacOS/$exe" -batchmode -force-metal -noaudio -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$stage/Player.log"
grep '^DROPIT NATIVE BENCH' "$stage/Player.log"
grep -Fxq 'DROPIT NATIVE BENCH PASS' "$stage/Player.log"
for frame in early full pad cue; do test -s "$run/DropIt-14-$frame.png"; done

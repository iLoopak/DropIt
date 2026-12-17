#!/bin/bash
# Explicit opt-in; should run only in a dedicated isolated review checkout.
set -euo pipefail
cd "$(dirname "$0")"
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
unity="${UNITY_EDITOR:-$HOME/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$unity" && -z "${UNITY_EDITOR:-}" ]]; then unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"; fi
[[ -x "$unity" ]] || { echo "Unity $version not found. Set UNITY_EDITOR."; exit 1; }
check_idle() {
  local procs busy
  if ! procs=$(ps -axo comm=); then
    echo 'Cannot read the process guard; no build or Player started.' >&2
    exit 3
  fi
  busy=$(printf '%s\n' "$procs" | grep -E '/(Unity|DropIt)$' || :)
  [[ -z "$busy" ]] || { printf 'Unity or DropIt already running; leaving it alone.\n%s\n' "$busy"; exit 3; }
}
check_idle
mkdir -p Logs/PlantRoomsProof
run=$(mktemp -d "$PWD/Logs/PlantRoomsProof/run.XXXXXX")
printf 'PlantRooms proof logs: %s\n' "$run"
"$unity" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod DropItBuild.BuildPlantRoomsIsolationProof -logFile "$run/editor.log"
grep -F 'DROPIT PLANT ROOMS IMPORT PASS parts=15 inert=true' "$run/editor.log"
grep -F 'DROPIT PLANT ROOMS ISOLATION PASS' "$run/editor.log"
app=Build/PlantRoomsProof/DropIt.app
codesign --force --sign - "$app"
codesign --verify --deep --strict "$app"
check_idle
"$app/Contents/MacOS/DropIt" -batchmode -screen-width 1440 -screen-height 900 \
  -mixedProof -dropProofOut "$run/mixed" -logFile "$run/mixed.log"
grep -E 'DROPIT PROOF PASS mode=mixed .* floors=24 .* dev=False' "$run/mixed.log"
check_idle
"$app/Contents/MacOS/DropIt" -batchmode -screen-width 1440 -screen-height 900 \
  -belowDeckProof -dropProofOut "$run/belowdeck" -logFile "$run/belowdeck.log"
grep -E 'DROPIT BELOW DECK PASS modules=19 .* cards=8 .* inert=true' "$run/belowdeck.log"
grep -F 'DROPIT PROOF PASS mode=belowdeck-showroom' "$run/belowdeck.log"
printf 'PlantRooms Editor import and native regression checks passed: %s\n' "$run"

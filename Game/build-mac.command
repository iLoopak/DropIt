#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
unity="${UNITY_EDITOR:-$HOME/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$unity" ]]; then unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"; fi
[[ -x "$unity" ]] || { echo "Unity $version not found. Set UNITY_EDITOR.";exit 1; }
busy=$(ps -axo comm | grep -E '/(Unity|DropIt)$' || :)
[[ -z "$busy" ]] || { echo "Another Unity job is running: $busy";exit 3; }
mkdir -p Logs
target=${1:-Build}
case "$target" in
  Build|BuildCampaignDecor|Prepare|Warm|Reimport) ;;
  *) echo "Use Build, BuildCampaignDecor, Prepare, Warm or Reimport"; exit 1;;
esac
"$unity" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod "DropItBuild.$target" -logFile "$PWD/Logs/mac-$target.log"
if [[ "$target" = "Build" || "$target" = "BuildCampaignDecor" || "$target" = "Reimport" ]]; then
  grep -F 'DROPIT BUILD PASS' "Logs/mac-$target.log"
  codesign --force --sign - Build/DropIt.app
  codesign --verify --deep --strict Build/DropIt.app
fi

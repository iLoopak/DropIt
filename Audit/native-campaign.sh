#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../Game"
guard() {
  local jobs
  jobs=$(ps -axo pid=,comm= | awk '$0 ~ /\/(Unity|DropIt|MyWorld|Zlin|Zlin-Rain)$/ {print}')
  if [[ -n "$jobs" ]]; then printf '%s\n' "$jobs";exit 3;fi
}
runproof() {
  local place="$1"; shift; guard
  local out="$PWD/Logs/Campaign/$place"
  mkdir -p "$out"
  ./Build/DropIt.app/Contents/MacOS/DropIt -batchmode -screen-width 640 -screen-height 480 "$@" \
    -dropProofOut "$out" -logFile "$out/proof.log" > "$out/stdout.log" 2>&1 ||
    { tail -45 "$out/proof.log";exit 1; }
  grep -E 'DROPIT (PLAYER|CAMPAIGN|PROOF PASS)' "$out/proof.log"
  grep -q 'DROPIT PROOF PASS' "$out/proof.log"
}
if [[ "${1:-}" == --build ]]; then guard; bash build-mac.command Build; fi
codesign --verify --deep --strict Build/DropIt.app
runproof Full -campaignProof
runproof Quiet -campaignProof -reducedMotion
runproof Dev -campaignProof -devInfiniteMass
runproof Micro -campaignProof -campaignMicro -campaignPlainHud
runproof Mixed -mixedProof -inkHudPilot
runproof Economy -economy24Proof -economyBands24Pilot -inkHudPilot

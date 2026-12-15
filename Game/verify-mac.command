#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
busy=$(ps -axo comm | grep -E '/(Unity|DropIt)$' || :)
[[ -z "$busy" ]] || { echo "Another Unity job is running: $busy";exit 3; }
mkdir -p Logs
width=1440
height=900
for flag in "$@"; do
  if [[ "$flag" == "-compactProof" ]]; then width=640;height=480;fi
done
"./Build/DropIt.app/Contents/MacOS/DropIt" -batchmode -screen-width "$width" -screen-height "$height" -dropProof -dropProofOut "$PWD/Logs/Proof" -logFile "$PWD/Logs/proof.log" "$@"
grep -E 'DROPIT (ROUTE|PROOF PASS)' Logs/proof.log
grep -qF 'DROPIT PROOF PASS' Logs/proof.log

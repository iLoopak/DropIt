#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
busy=$(ps -axo comm | grep -E '/(Unity|DropIt)$' || :)
[[ -z "$busy" ]] || { echo "Another Unity job is running: $busy";exit 3; }
mkdir -p Logs
"./Build/DropIt.app/Contents/MacOS/DropIt" -batchmode -screen-width 1440 -screen-height 900 -dropProof -dropProofOut "$PWD/Logs/Proof" -logFile "$PWD/Logs/proof.log" "$@"
grep -E 'DROPIT (ROUTE|PROOF PASS)' Logs/proof.log
grep -qF 'DROPIT PROOF PASS' Logs/proof.log

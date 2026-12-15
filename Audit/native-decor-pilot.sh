#!/usr/bin/env bash
# Run only from an isolated checkout with a reserved Unity / Player slot.
set -euo pipefail
cd "$(dirname "$0")/../Game"
guard() {
  local all active
  all=$(ps -axo comm=) || { echo 'Cannot inspect native processes; stopping.' >&2; exit 3; }
  [[ -n "$all" ]] || { echo 'Process list empty; stopping.' >&2; exit 3; }
  active=$(printf '%s\n' "$all" | awk '$0 ~ /(^|\/|[[:blank:]])(Unity|DropIt|Zlin|Zlin-Rain|MyWorld)$/ {print}')
  [[ -z "$active" ]] || { printf 'Native process already active: %s\n' "$active" >&2; exit 3; }
}
runproof() {
  local work="$1"; shift
  guard
  local dest="$results/$work"
  mkdir "$dest"
  ./Build/DropIt.app/Contents/MacOS/DropIt -batchmode -screen-width 640 -screen-height 480 "$@" \
    -dropProofOut "$dest" -logFile "$dest/proof.log" > "$dest/stdout.log" 2>&1 || { tail -45 "$dest/proof.log"; exit 1; }
  grep -F 'DROPIT PROOF PASS' "$dest/proof.log"
}
case "${1:-}" in
  --build)
    guard
    ./build-mac.command BuildCampaignDecor
    grep -F 'DROPIT CAMPAIGN ARCHIVE RARE IMPORT: one inert evidence case.' Logs/mac-BuildCampaignDecor.log
    grep -F 'DROPIT CAMPAIGN DECOR IMPORT items=9' Logs/mac-BuildCampaignDecor.log
    for model in BoardLink MediaEdit; do
      grep -F "DROPIT CAMPAIGN MEDIA IMPORT $model" Logs/mac-BuildCampaignDecor.log
    done ;;
  '') ;;
  *) echo 'Usage: Audit/native-decor-pilot.sh [--build]' >&2; exit 2 ;;
esac
codesign --verify --deep --strict Build/DropIt.app
mkdir -p Logs/CampaignDecor
results=$(mktemp -d "$PWD/Logs/CampaignDecor/run.XXXXXX")
echo "Proof directory $results"
runproof Old -campaignProof -campaignDecorSamples -campaignPhasePop
runproof Pilot -campaignProof -campaignDecorSamples -campaignArtPilot -campaignPhasePop
old="$results/Old/proof.log"
pilot="$results/Pilot/proof.log"
for f in "$old" "$pilot"; do
  grep -E '^DROPIT CAMPAIGN DECOR CONTACTS [a-f0-9]{16} samples=3fe' "$f"
  grep -F 'DROPIT CAMPAIGN MEDIA samples=6 after=6' "$f"
  grep -E '^DROPIT CAMPAIGN metrics mode=organic .*hotBayPeak=7/7' "$f"
  grep -E '^DROPIT PROOF PASS mode=campaign .*rooms=382 .*persisted=no' "$f"
done
[[ "$(grep -F 'DROPIT CAMPAIGN DECOR CONTACTS' "$old")" == "$(grep -F 'DROPIT CAMPAIGN DECOR CONTACTS' "$pilot")" ]]
if grep -Eq 'DROPIT CAMPAIGN (DECOR|MEDIA) MOUNT' "$old"; then echo 'Flag-off mounted decor' >&2; exit 1; fi
[[ $(grep '^DROPIT CAMPAIGN DECOR MOUNT ' "$pilot" | grep -oE 'DV_[[:alnum:]_]+' | sort -u | wc -l | tr -d ' ') == 9 ]]
# Only newly rendered images count. Require a visible difference for each
# representative in addition to the correct mesh, slot and envelope.
for mesh in OfficeIsland HotelNiche HomeChaise RootUndercut GeodeFins FossilSkull BasaltFan PumiceCliff LavaSlot; do
  files=("$results/Pilot/Decor-DV_$mesh"-*.png)
  [[ ${#files[@]} == 1 && -s "${files[0]}" ]]
  stock="$results/Old/$(basename "${files[0]}")"
  [[ -s "$stock" ]]
  if cmp -s "$stock" "${files[0]}"; then echo "Unchanged A/B sample: $mesh" >&2; exit 1; fi
done
for media in BoardLink MediaEdit; do
  grep -F " $media fixture=None" "$pilot"
  for beat in Before After; do
    files=("$results/Pilot/Office$beat-$media"-*.png)
    [[ ${#files[@]} == 1 && -s "${files[0]}" ]]
    stock="$results/Old/$(basename "${files[0]}")"
    [[ -s "$stock" ]]
    if cmp -s "$stock" "${files[0]}"; then echo "Unchanged A/B sample: $media $beat" >&2; exit 1; fi
  done
done
# Keep a negative control (41) and exercise the real rare card (23).
# Both runs use the same release profile; only the second loads optional art.
if grep -q '^DROPIT CAMPAIGN ARCHIVE WITNESS' "$old" "$pilot"; then
  echo 'A normal archive received an invented extra card' >&2; exit 1
fi
runproof RareOld -campaignProof -campaignDecorSamples -campaignPhasePop -layoutSeed 23
runproof RarePilot -campaignProof -campaignDecorSamples -campaignPhasePop -layoutSeed 23 -campaignArtPilot
caseOld="$results/RareOld/proof.log"
casePilot="$results/RarePilot/proof.log"
for f in "$caseOld" "$casePilot"; do
  grep -E '^DROPIT CAMPAIGN DECOR CONTACTS [a-f0-9]{16} samples=' "$f"
  grep -E '^DROPIT CAMPAIGN metrics mode=organic .*hotBayPeak=7/7' "$f"
  grep -E '^DROPIT PROOF PASS mode=campaign .*rooms=382 .*persisted=no' "$f"
  [[ $(grep -c '^DROPIT CAMPAIGN ARCHIVE WITNESS ' "$f") == 1 ]]
done
[[ "$(grep -F 'DROPIT CAMPAIGN DECOR CONTACTS' "$caseOld")" == "$(grep -F 'DROPIT CAMPAIGN DECOR CONTACTS' "$casePilot")" ]]
grep -F 'DROPIT CAMPAIGN ARCHIVE WITNESS seed=23 storey=189 slot=7 tris=2928 paints=6 visible=1' "$caseOld"
grep -F 'DROPIT CAMPAIGN ARCHIVE WITNESS seed=23 storey=189 slot=7 tris=3588 paints=9 visible=1' "$casePilot"
for sample in Archive404-23-189{,-compact}.png; do
  [[ -s "$results/RareOld/$sample" && -s "$results/RarePilot/$sample" ]]
  if cmp -s "$results/RareOld/$sample" "$results/RarePilot/$sample"; then
    echo "Unchanged A/B sample: $sample" >&2; exit 1
  fi
done
runproof Ordinary -mixedProof -campaignArtPilot
grep -E '^DROPIT PROOF PASS mode=mixed .*floors=24 maxActive=7' "$results/Ordinary/proof.log"
if grep -q 'DROPIT CAMPAIGN ' "$results/Ordinary/proof.log"; then
  echo 'Ordinary profile activated campaign art' >&2; exit 1
fi
echo 'PASS signed A/B: same sweep hash, 9 real mounted meshes, 2 empty offices before/after, rare 404 skin at stock slot, changed frames, <=7 live bays, same classic profile.'

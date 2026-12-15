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
  --build|--smash-build)
    guard
    ./build-mac.command BuildCampaignDecor
    grep -F 'DROPIT CAMPAIGN ARCHIVE RARE IMPORT: one inert evidence case.' Logs/mac-BuildCampaignDecor.log
    grep -F 'DROPIT CAMPAIGN DECOR IMPORT items=9' Logs/mac-BuildCampaignDecor.log
    for model in BoardLink MediaEdit; do
      grep -F "DROPIT CAMPAIGN MEDIA IMPORT $model" Logs/mac-BuildCampaignDecor.log
    done ;;
  ''|--smash) ;;
  *) echo 'Usage: Audit/native-decor-pilot.sh [--build|--smash-build|--smash]' >&2; exit 2 ;;
esac
codesign --verify --deep --strict Build/DropIt.app
mkdir -p Logs/CampaignDecor
results=$(mktemp -d "$PWD/Logs/CampaignDecor/run.XXXXXX")
echo "Proof directory $results"
if [[ "${1:-}" == --smash* ]]; then
  grep -F 'DROPIT SMASH IMPORT two solids, seven authored pieces.' Logs/mac-BuildCampaignDecor.log
  grep -F 'DROPIT HOME IMPORT two solids, eight authored pieces.' Logs/mac-BuildCampaignDecor.log
  runproof HomeControl -campaignProof -campaignArtPilot -layoutSeed 9 -smashSample home-left
  grep -F 'pilot=False breaks=0 parts=0' "$results/HomeControl/proof.log"
  for seed in 9 41; do
    for sample in left right miss; do
      folder="$seed-home-$sample"
      runproof "$folder" -campaignProof -campaignArtPilot -campaignSmashPilot -layoutSeed "$seed" -smashSample "home-$sample"
      case "$sample" in
        left)  expected='breaks=1 parts=5'; grep -F 'DROPIT SMASH HIT Hamper ' "$results/$folder/proof.log" ;;
        right) expected='breaks=1 parts=5'; grep -F 'DROPIT SMASH HIT DishRack ' "$results/$folder/proof.log" ;;
        miss)  expected='breaks=0 parts=2' ;;
      esac
      grep -F "sample=home-$sample pilot=True $expected active=7/7" "$results/$folder/proof.log"
      for shot in {Intact,Impact,After}{,-compact}.png; do
        [[ -s "$results/$folder/Smash-$seed-home-$sample-$shot" ]]
      done
    done
  done
  runproof Control -campaignProof -campaignArtPilot -layoutSeed 41 -smashSample left
  grep -F 'pilot=False breaks=0 parts=0' "$results/Control/proof.log"
  for seed in 41 73104581; do
    for sample in left right miss; do
      if [[ $seed != 41 && $sample == miss ]]; then continue; fi
      folder="$seed-$sample"
      runproof "$folder" -campaignProof -campaignArtPilot -campaignSmashPilot -layoutSeed "$seed" -smashSample "$sample"
      case "$sample" in
        left) expected='breaks=1 parts=5' ;;
        right) expected='breaks=1 parts=4' ;;
        miss) expected='breaks=0 parts=2' ;;
      esac
      grep -F "sample=$sample pilot=True $expected active=7/7" "$results/$folder/proof.log"
      for shot in {Intact,Impact,After}{,-compact}.png; do
        [[ -s "$results/$folder/Smash-$seed-$sample-$shot" ]]
      done
    done
  done
  signature() { sed -nE 's/^DROPIT PROOF PASS mode=smash .*contacts=([a-f0-9]{16}).*/\1/p' "$results/$1/proof.log"; }
  [[ -n "$(signature HomeControl)" && "$(signature HomeControl)" == "$(signature 9-home-left)" ]]
  for shot in {Intact,Impact,After}.png; do
    if cmp -s "$results/HomeControl/Smash-9-home-left-$shot" "$results/9-home-left/Smash-9-home-left-$shot"; then
      echo "unchanged A/B home image $shot" >&2; exit 1
    fi
  done
  [[ -n "$(signature Control)" && "$(signature Control)" == "$(signature 41-left)" ]]
  for shot in {Intact,Impact,After}.png; do
    if cmp -s "$results/Control/Smash-41-left-$shot" "$results/41-left/Smash-41-left-$shot"; then
      echo "unchanged A/B smash image $shot" >&2; exit 1
    fi
  done
  runproof Full -campaignProof -campaignDecorSamples -campaignPhasePop -campaignArtPilot -campaignSmashPilot
  grep -F 'DROPIT CAMPAIGN DECOR CONTACTS b51500d8dadcce0f samples=3fe' "$results/Full/proof.log"
  grep -E '^DROPIT CAMPAIGN metrics mode=organic .*hotBayPeak=7/7' "$results/Full/proof.log"
  grep -E '^DROPIT PROOF PASS mode=campaign .*rooms=382 .*persisted=no' "$results/Full/proof.log"
  runproof Ordinary -mixedProof -campaignSmashPilot
  grep -E '^DROPIT PROOF PASS mode=mixed .*floors=24 maxActive=7' "$results/Ordinary/proof.log"
  if grep -Eq 'DROPIT (CAMPAIGN|SMASH) ' "$results/Ordinary/proof.log"; then
    echo 'Ordinary profile activated campaign or smash art' >&2; exit 1
  fi
  echo 'PASS signed smash: two household and two fossil contacts, clean bypasses, A/B contact hash, full and 24 regressions.'
  exit 0
fi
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

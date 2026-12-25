#!/usr/bin/env bash
# Run from repository root with .NET 8. No Unity install or network data needed.
set -eu
d=${DOTNET:-dotnet}
out=${1:-/tmp/dropit-timed-drive}
mkdir -p "$out" "$out/regression"
r="$out/regression"
"$d" build Tests/CampaignStrataAudit.csproj -c Release --nologo -v:q >"$r/build.log" 2>&1
exe=Tests/bin/Release/net8.0/CampaignStrataAudit.dll
"$d" "$exe" timed 128 "$out" >"$out/physics.log" 2>&1
"$d" "$exe" timed-pace 64 "$out/pace.csv" >"$out/pace.log" 2>&1
while read -r mode n; do
  [ -n "$mode" ] || continue
  if [ "$mode" = pad ] || [ "$mode" = outside ]; then
    mkdir -p "$r/$mode"
    "$d" "$exe" "$mode" "$n" "$r/$mode" >"$r/$mode.log" 2>&1
  else
    "$d" "$exe" "$mode" "$n" >"$r/$mode.log" 2>&1
  fi
done <<'MODES'
pad 64
pad-pace 64
anchor 64
rotor 64
outside 64
momentum 128
momentum-pace 64
turnout 64
turnout-pace 64
MODES
"$d" "$exe" 32 >"$r/strata.log" 2>&1
for n in CampaignWalletPilot CampaignBenchAudit CampaignGarageAudit CampaignSurveyAudit WorkshopSkillTreeAudit CampaignEndingAudit; do
  "$d" run --project "Tests/$n.csproj" -c Release >"$r/$n.log" 2>&1
done
printf 'PASS: new physical/economy pairs, complete K pacing and 16 adjacent suites.\n'

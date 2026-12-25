#!/usr/bin/env bash
# Offline .NET 8. The kinetic model and the real view code use different,
# isolated output folders. The view adapter is never part of the Unity build.
set -euo pipefail
cd "$(dirname "$0")/.."
d=${DOTNET:-dotnet}; out=${1:-/tmp/dropit-skill-tryout};mkdir -p "$out";out=$(cd "$out" && pwd)
"$d" build Tests/CampaignStrataAudit.csproj -c Release --nologo -v:q -p:NuGetAudit=false -p:BaseIntermediateOutputPath="$out/obj-model/" -o "$out/model" >"$out/model-build.log"
"$d" "$out/model/CampaignStrataAudit.dll" tryout "$out" | tee "$out/tryout.log"
"$d" build Tests/CampaignStrataAudit.csproj -c Release --nologo -v:q -p:NuGetAudit=false -p:TryoutUi=true -p:BaseIntermediateOutputPath="$out/obj-view/" -o "$out/view-bin" >"$out/view-build.log"
"$d" "$out/view-bin/CampaignStrataAudit.dll" tryout-ui "$out/view" | tee "$out/view.log"

#!/usr/bin/env bash
# Make an ordinary no-flags K Player from committed code, never touch an
# existing Unity checkout/Build or production save/PlayerPrefs namespace.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
mode=${1:---build};case "$mode" in --prepare|--build|--launch);;*) echo 'Use --prepare (no build), --build (no launch), or --launch (build + launch).' >&2; exit 2;;esac
if [[ "$mode" != --prepare && $(uname -s) != Darwin ]]; then echo 'The actual Player check needs macOS with Unity 6000.3.29f1.' >&2;exit 2;fi
stage=$(mktemp -d "${TMPDIR:-/tmp}/dropit-skills.XXXXXXXX"); export DROPIT_TRYOUT_STAGE="$stage";sha=$(git -C "$root" rev-parse HEAD)
git -C "$root" archive "$sha" Game ArtSource | tar -xf - -C "$stage"
python3 - <<'PY'
import os,re,pathlib
root=pathlib.Path(os.environ['DROPIT_TRYOUT_STAGE']); tag='qa'+re.sub('[^a-z0-9]','',root.name.split('.')[-1].lower()); company='DropIt Skill QA'; product='DropItSkill-'+tag; ident='cz.dropit.skillcheck.'+tag
p=root/'Game/Assets/DropIt/Editor/DropItBuild.cs';s=p.read_text()
for a,b in [('PlayerSettings.companyName="Drop It"','PlayerSettings.companyName="'+company+'"'),('PlayerSettings.productName="DropIt"','PlayerSettings.productName="'+product+'"'),('"cz.dropit.wavezero"','"'+ident+'"')]:
 if s.count(a)!=1: raise SystemExit('Unknown build identity; refusing to build.')
 s=s.replace(a,b)
p.write_text(s);(root/'expected-identity').write_text(ident+'\n');print('Isolated company/product/identifier:',company,product,ident)
PY
printf 'Source: %s\nTemporary project: %s\n' "$sha" "$stage"
if [[ "$mode" == --prepare ]]; then echo 'Prepared only. No Unity, Player, settings or save opened.';exit 0;fi
bash "$stage/Game/build-mac.command" Build
app="$stage/Game/Build/DropIt.app"; plist="$app/Contents/Info.plist"; actual=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$plist"); expected=$(cat "$stage/expected-identity")
[[ "$actual" = "$expected" ]] || { echo 'Unexpected app identity; refusing to launch.' >&2;exit 2; }
exe=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$plist"); player="$app/Contents/MacOS/$exe"; codesign --verify --deep --strict "$app";[[ -x "$player" ]]
printf 'Verified isolated Player. To open it:\n%q -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile %q\n' "$player" "$stage/Player.log"
if [[ "$mode" == --launch ]]; then "$player" -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "$stage/Player.log"; fi

# DropIt · Pekelná podatelna: jediná volitelná místnost

Za samostatným přepínačem `-campaignInfernalRoomPreview` nahrazuje **pouze dekorační** sestavu v existujícím `CampaignPhase.Deep.Last`: hluboký čedičový vestibul, vlevo brána svozu spisů a vpravo skutečně modelovaná podatelna s číslem 666 a žhavým žlabem. Démon v pop-upu a panorama se zapojují nezávisle. Tahle varianta nepřidává vedle případného dialogu druhou 3D postavu; `IF_` značení drží dva skutečné nově namontované díly.

- 5 skutečných meshů, 24 910 trojúhelníků; dva nové díly, tři převzaté beze změny geometrie, materiálů a soketů. Žádné kolidery, světla, částice, skripty v prefabu ani fyzické překážky. Lokální kamera je na −Z. Všechny díly zůstávají uvnitř X ±5,8, Y −0,003–5,30, Z +1,24–2,75 m od skutečného povrchu desky.
- Pouze `BuildCampaignDecor` připraví novou volitelnou resource kapsu. Běžný build vyřadí i zbylý vygenerovaný prefab. Nativní import kontroluje přesný počet a názvy dílů, komponenty, počet trianglů/nátěrů, původ a obálky po Y-up konverzi. Runtime odděleně vyhodnotí celý balík, teprve potom jej atomicky přidá do existujícího katalogu. Nepřítomný či neúplný balík v Playeru znamená celou původní sestavu.
- Off-state si ponechává úplný původní DY_Fossil, rib a sedm inventárních mountů. Pořadí, fyzické plochy, spáry, skutečné slabé body, pozice a řešení pádu, ceny, Cr ani počty pater beze změny. Bez nového RNG, fyziky, uložení nebo herního vstupu. Je to jediná existující místnost, ne nová pekelná zóna.
- `InfernalRoomPreviewCheck.json` potvrzuje nezávislý znovunačtený FBX a shodný reexport .blend, tři shodné předchozí modely a šest kontrol mezer stěna/kancelář. `CampaignInfernalRoomAudit` kontroluje konkrétní zveřejněný FBX, sokety, opt-in a fallback; 256 map každá právě jedna způsobilá místnost, 17 skutečných párových pádů s 2 858 shodnými zásahy, 8 stejnými Cr účtenkami a 9 stejnými dosaženími jádra.

## Ověření na cloudu

```sh
blender -b --factory-startup --threads 4 --python-exit-code 1 \
  -P ArtSource/InfernalRoomPreview/verify.py -- Proof/InfernalRoomPreview/Validation
dotnet run --project Tests/CampaignInfernalRoomAudit.csproj -- \
  ArtSource/InfernalRoomPreview Game/Assets/DropIt/Art/InfernalRoomPreview
```

Doručený .blend je editovatelných pět čistých dílů; `build.py` reprodukuje vydaný export. Netahat do katalogu proof soubor s kamerou, mock stěnami a panoramatem.

## Před zveřejněním: podepsaný nativní A/B test

Z přesného vybraného merge kandidáta izolovaně, pouze pokud nikdo nemá otevřenou Unity ani hru. Zaznamenat `git rev-parse HEAD`, zkontrolovat žádná nepovolená data, při importu očekávat `DROPIT INFERNAL ROOM IMPORT five inert rear modules verified`. Sestavit a ověřit ad-hoc podpis a hash skutečné binárky:

```sh
bash Game/build-mac.command BuildCampaignDecor
P="$PWD/Game/Build/DropIt.app"
codesign --verify --deep --strict --verbose=2 "$P"
shasum -a 256 "$P/Contents/MacOS/DropIt" "$P/Contents/Resources/Data/Managed/Assembly-CSharp.dll"
# Každý výstup nativního testu do samostatné dočasné složky, bez uživatelského save.
for mode in stock preview; do
  out="$(mktemp -d "/tmp/dropit-infernal-$mode.XXXXXXXX")"
  extra=()
  [[ "$mode" != preview ]] || extra=(-campaignInfernalRoomPreview)
  "$P/Contents/MacOS/DropIt" -batchmode -screen-width 640 -screen-height 480 \
    -campaignProof -layoutSeed 41 "${extra[@]}" -dropProofOut "$out" -logFile "$out/play.log" || exit 1
  grep -F "DROPIT INFERNAL ROOM MOUNT mode=$mode" "$out/play.log"
  grep -F 'DROPIT PROOF PASS mode=campaign' "$out/play.log"
done
```

Očekávám stejné pořadové číslo, v obou případech skutečně přidělený renderer (nikoli jen plán): stock 9 slotů a původní shell, preview 5 slotů a kontrolu všech meshů/mezí u první skutečné montáže na daném rozložení. Ověřit ještě fallback v čistém obyčejném `Build`, když přepínač odkazuje na záměrně nedostupný balík (musí zůstat stock). Poté skutečně prohlédnout **přímo Deep.Last**, ve dvou rozlišeních, s panoramatem i bez něj, při průletu od sousední fosilní vrstvy přes toto patro dolů. Při chybě blikání/occlusion stěny nevydávat; důkaz v Blenderu není důkaz z nativního Playeru. Dílna ani uložení v tomto průchodu netestují osobní účet.

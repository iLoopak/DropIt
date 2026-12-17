# Kontrolované nasazení: dva prázdné kancelářské řezy

Záměrně jiné než původní návrh v `PlacementRecipes.json`: vyklápěný
konferenční stůl se při průrazu protne se skříňkou ve **všech třech**
polohách. Žádný stůl tedy nikdy neubíráme ani nepřemisťujeme. Oba nové
vzhledy smějí nahradit pouze kanceláře v už vygenerovaných patrech bez
aktivního vybavení, bez výztuhy, náhledu či přechodového patra. Žádná
rekvizita z tohoto balíčku není nový cíl, odměna ani překážka.

- `BuildCampaignDecor`, v něm `-campaignSlice -campaignArtPilot`.
  Bez přepínače nebo bez kompletní dvojice prefabů zůstávají staré místnosti.
  Trial, Mixed24, krátké nácviky i krátká kampaň zůstávají mimo.
- `BoardLink` nahrazuje vzhled Meeting, `MediaEdit` vzhled Workbench.
  Tentýž seed používá stejné dvojice nudge z původního patra, bez dalšího losování.
  Čtyři původní renderery sdílejí velikost a osy, za běhu vymění jen
  mesh, materiály a autorské posuny. Židle a rostlina jsou dál animované.
  Dvě statické součásti používají existující volné sloty ve stejném řezu.
  Při vrácení do zásobníku se původní podoba obnoví. Loose FBX se nenačítají.
- 512 seedů: 2 179 zasedaček s videohovorem a 951 střižen, v průměru
  4,26 a 1,86 ze 150 nadzemních pater. Na referenčním seedu 41 jde o
  patra 28/44/142/148 a 22/63/138 (od jedničky). Odstup čtyř pater
  znamená v sedmi viditelných řezech nanejvýš dvě výměny (+4 renderery,
  v této sadě nejvýše +18 432 trojúhelníků a +30 materiálových slotů;
  nikoli počet draw callů či odhad GPU času).

V dočasné kopii z kořene repozitáře:

```sh
mkdir -p Proof
dotnet run --project Tests/CampaignDecorAudit.csproj -c Release -- ArtSource/JourneyDominants/JourneyDominants-audit.json
dotnet run --project Tests/CampaignDecorAudit.csproj -c Release -- --media-poses "$PWD/Proof/media-poses.json"
"$HOME/Applications/Blender.app/Contents/MacOS/Blender" -b --factory-startup --disable-autoexec --threads 1 --python-exit-code 1 -P ArtSource/MediaOffice/verify_live_mounts.py -- "$PWD/Proof/media-poses.json"
# Teprve s vyhrazeným nativním oknem:
bash Audit/native-decor-pilot.sh --build
```

První kontrola porovná původní a nasazený plán, průchod, kontakty,
nárok na odměnu i koncový stav. Blender ověří autorovy osy a měřítka,
vzorkuje 272 poloh dílů stolu na každé kolejnici a konzervativně ohraničí
pohyb židle a rostliny pro všech 50 dvojic posunu vůči statickým dílům
obou řezů. Použitelné jsou jen certifikované kombinace, 16 + 12.
Nejde o záruku vůči všem dynamickým úlomkům stropu. Nativní kontrola
proto pro obě scény zachycuje snímky před a po proražení, ověřuje
skutečný výběr meshů, uvolnění při recyklaci a shodu fyzické trasy A/B.

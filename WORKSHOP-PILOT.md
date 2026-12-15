# DropIt · Dílna a účtenka za škodu

Větve vycházejí ze středové pračky. Stavba má tři směry (Míření, Manévry a Ráz), ale ekonomiku ani fyziku tahle vlna nepřelaďuje.

- **Dílna [P]** je samostatná obrazovka, dostupná při míření a po dopadu. Uprostřed je výchozí pračka. Šipky/Tab vybírají uzel, Enter potvrzuje skutečně dostupnou úpravu. Stejné akce fungují myší.
- **Průsvit za 8 Cr** je jediný odemykatelný uzel. Koupě je možná až po výplatě a při dostatečném zůstatku. Při míření pak ukáže první dvě spáry, nezmění ale pohyb, hmotnost ani průraz.
- Boční impuls, přeskok věže a cílený odraz jsou označené „V plánu“. Nemají cenu ani účinek a nejdou koupit. Volitelné závaží během pádu funguje dál jako ve Wave 0.10.
- **Esc**, **P** nebo tlačítko **Zpět** vrátí stejný pohled bez puštění pračky nebo změny rozložení. **R** po dopadu ihned spouští opakovaný pád. Účtenka je souhrn, ne výzva k nákupu.
- Papírová účtenka rozlišuje prorážené desky, rozbité vybavení, jednorázové prémie a konečný přípis. V účtu není jiná sazba ani měna.
- Nadpisy a částky používají [Space Mono](ArtSource/UI/SpaceMono.md) se silnou českou sadou, delší popisy čitelný systémový řez. Licencované fonty jsou v buildu, nic se nestahuje při spuštění.

## Pilot na Macu

```sh
open -n "/cesta/DropIt.app" --args -economyPilot
```

Normální hra bez argumentu Dílna neukazuje. Pilot používá svůj stávající oddělený účet; tímto buildem se jeho formát nemění. DEV, pevný seed a editor živý pilot nespustí.

Čisté kontroly:
```sh
dotnet run --project Tests/WorkshopPilot.csproj -c Release
dotnet run --project Tests/EconomyPilot.csproj -c Release
```

Nativní izolovaný test spouští stejné akce vstupu jako hratelný klient, bez zásahu do hráčova účtu:
```sh
cd Game
./Build/DropIt.app/Contents/MacOS/DropIt -batchmode \
  -economyProof -screen-width 640 -screen-height 480 \
  -dropProofOut "$PWD/Logs/Workshop640" -logFile "$PWD/Logs/workshop640.log"
```
Používá zkušební účet v paměti. Test ukládání ověří pouze vlastní cestu pod složkou důkazu. Cílová ekonomika ani délka kampaně nejsou odvozené z jediného nativního seedu.

## Závěrečná kontrola

Unity 6000.3.29f1 na Apple M2, nativní 640×480: otevření z klávesy i účtenky,
myší i klávesou zpět, zamčení plánovaných uzlů, první nákup za 8 Cr, opakovaný
nákup bez výplaty či útraty, zákaz Dílny ve vzduchu a beze změny dráhy po
koupi. Samostatně prošly nastartování bez pilotu, DEV a pevný seed.
Široký snímek 1440×900 je z Unity renderu, ne další běh ovládání v tom rozlišení.

# DROP IT! Wave 0.7 · executive lounge a hotel

Původní Blender modely pro hratelný nadzemní slice. **Executive A** (Wave 0.6) zůstává beze změny. **Executive B / čítárna** má místo symetrického okna asymetrickou trojici oken, pravý knihovní vestavek, nízkou pohovku s malým stolkem vlevo a jiné křeslo za stávajícím mechanickým stolem. **Hotel** má nízké lože s čelem, závěsy, dveře do chodby, televizní konzoli, cestovní kufr a stojací lampu. Není to přebarvený office prefab.

| Export | Pojmenované díly ve vlastních pivotech | Trojúhelníky |
| --- | --- | ---: |
| `ExecutiveKit.fbx` | `Office_Back`, `Office_Chair`, `Office_Plant`, `Office_Cabinet`, `Office_Lounge`, `Office_Accent` | 61 156 |
| `HotelRoom.fbx` | `Hotel_Back`, `Hotel_Bed`, `Hotel_Console`, `Hotel_Luggage`, `Hotel_Lamp` | 45 256 |

`Game/Assets/DropIt/Art/Wave07Executive/palette.json` přidává pouze nové sloty `ExecLounge*` a `Hotel*`. Ostatní `Exec*` sloty ExecutiveKit už existují ve Wave 0.6. Barvy ze společné palety se vybírají podle jmen, ne podle čísla slotu z jiného modelu. Použitá geometrie/paleta jsou vlastní, bez načítání cizích fotek, modelů, fontů nebo materiálů.

## Sestava a průlet

Oba řezy jsou široké 12 m a vysoké 5,35 m, s prostorem Z od −1,35 do +2,85 m a stávajícím společným šestimetrovým rozestupem pater. Art kryty mají maximálně 3mm montážní přesah. Pevný nábytek leží za Z=1,18 m, lože až od Z=1,212 m. Hotel nemění hratelné kontakty. Executive nadále používá existující `ExecutiveDesk`; art kotvy neladí fyziku. `PlacementRecipes.json` obsahuje kontrolní osazení v herních osách a alternativní stranu téhož lože/konzole/kufru/lampy. Hotel B v tomto dokumentu je možné osazení originálních modulů, ne druhý model nebo slib, že se již zapojuje do hry.

## Reexport a ověření

Otevři `UpperFloorKits.blend` v Blenderu 4.5.17 LTS. Modely jsou v kolekcích **ExecutiveKit** a **HotelRoom** ve výchozích exportních souřadnicích. Ve viewportu je vidět náhled z kopií v kolekci `Proof only`; při editaci zobraz zdrojovou kolekci a skryj náhled, aby se nesčítaly dvě geometrie. `reexport.py` exportuje jen původní dvě pojmenované kolekce. Referenční vs. exportní role jsou nezávislé. Osová konvence je stejná jako Wave 0.6.

Z kořene projektu:

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/Wave07/Executive"
CHECK="$PWD/Proof/UpperFloorReexport"
"$BL" -b --factory-startup "$SRC/UpperFloorKits.blend" --python-exit-code 1 -P "$SRC/reexport.py" -- "$CHECK"
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/verify.py" -- "$CHECK"
```

Porovná se reimport do prázdné scény: identity objektů, pořadí slotů, metry, hranice, pivoty, normály, uzavřené orientované části a sémantické otisky geometrie. Test zároveň kontroluje nepřekrývající se X/Z obálky rekvizit v obou osazeních hotelu. Raw SHA-256 uložených binárek a sémantické otisky jsou v `UpperFloorCheck.json`; nový export může mít jiný raw hash kvůli hlavičce. Pouze lokální Blender report; nativní URP, limity kontaktů a výkon ověřuje samostatný herní build.

### Rekonstrukce z generátorů (pozor: přepisuje modely)

```sh
mkdir -p Proof/SourceChunks
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/build.py" -- Executive
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/build.py" -- Hotel
mv "$SRC/ExecutiveLounge.blend" "$SRC/HotelRoom.blend" Proof/SourceChunks/
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/assemble_proof.py" -- "$PWD/ArtSource"
```

Poslední povel používá původní desku, pračku a stůl pouze pro look-dev pohledy: `Reading-lounge-game-framing.png`, `Hotel-room-A-game-framing.png`, `Hotel-room-B-placement.png`, `Executive-over-hotel-comparison.png`. Jde o shodnou ortografickou kameru, nikoli screenshoty hratelného buildu. Žádné původní herní FBX se nepřegeneruje.

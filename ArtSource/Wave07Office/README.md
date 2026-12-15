# DROP IT! · Wave 0.7 · Kanceláře

Čtyři samostatné místnosti plus sklápěcí konferenční stolek pro generátor. Jednotný řez, jiné siluety z běžného pohledu. Vlastní geometrie a 16 materiálů `Bay07*`; bez textur, fontů, doplňků, externích modelů a závislosti na souborech z počítače autora.

| FBX | Rozpoznávací prvky | Trojúhelníků | Meshů |
| --- | --- | ---: | ---: |
| Workbench | Dvě přepážky, CRT terminály s klávesnicí, horní žaluzie | 19 228 | 4 |
| Dispatch | Přihrádky s obálkami, vozík se zásilkami, přepážka se zvonkem | 16 820 | 4 |
| Meeting | Plátno s výsečovým grafem, židle, projektor, tabule na stojanu | 14 700 | 4 |
| CopyRoom | Velká kopírka s podavačem, šatní skříňky a zásoba papíru | 17 544 | 4 |
| ConferenceFixture | Sklápěcí stůl s kovovou podnoží | 4 360 | 2 |

## Nasazení

- `Game/Assets/DropIt/Art/Wave07Office` obsahuje 5 FBX a `palette.json`. Paleta je samostatná: názvy slotů začínají `Bay07`, nepřepisuje se Wave0 ani Wave06. Pevné vybavení je sloučené se stěnou. Materiálové sloty se počítají po objektech, 28 až 34 na místnost, 9 na stolek; není to měření draw calls v Unity.
- Metry, pivot místnosti uprostřed na podlaze, kamera od −Z. V Unity X ±6, Y 0 až 5,35, Z −1,35 až +2,85. Souřadnice v Blenderu X/Z/Y odpovídají herním X/Y/Z. Export `+Z forward`, `Y up`, jednotkové měřítko. Stejná jednorázová korekce o 180° kolem Y jako u původního Office. Podlaha je samostatný herní modul, nikoli nová součást FBX.
- Zachovat polohy `Office_Back`, `Office_Chair`, `Office_Plant` a `Office_Cabinet`. Poslední tři části mají samostatný pivot u země pro reakci při nárazu; Cabinet je v Dispatch vozík. Každý trojúhelník těchto FBX je v klidové poloze buď za Z=1,17, nebo mimo X ±4,15. Volná dráha pračky je součástí ověření, nikoliv nový collider. Dynamické transformace a pokrytí v běžícím hráči musí ověřit runtime.
- `ConferenceFixture` je samostatný model, není součástí samotného Meeting. Vložit nejvýš jednou na aktivní herní pozici X=−1,2 / 0 / +1,2, Y=Z=0. Rozsah desky v X je ±1, v Z ±0,675, horní dopadová plocha Y=1,15; `Fixture_Top` má pivot (0,1,0), `Fixture_Base` (0,0,0). Nepřidávat druhý deskový trigger.
- Přesné lokální pivoty, hranice, sloty a počty jsou v `*-audit.json`. V `OfficeCheck.json` jsou SHA-256 zdrojového .blend, palety, FBX a geometrické otisky po importu v Blenderu 4.5.17 LTS.

## Ruční úprava a kontrola

Otevři `OfficePack.blend`. V Outlineru je každá sada vlastní kolekcí, viditelná je pouze Meeting. Ostatní lze zobrazit okem u objektu. Modely sdílejí lokální souřadnice, proto zapínej jen jednu místnost a případně jeden stůl. Předpona `Kolekce__` odlišuje stejnojmenné díly v Blenderu; pouze při exportu se odstraní. Zachovej objekty, názvy, jednotkové transformace, pivoty a pořadí přiřazených materiálů.

Z kořene repozitáře lze bez přepisu herních modelů udělat čerstvý export, načíst původní i nový soubor a porovnat sémantické otisky. Při záměrné změně geometrie nejdřív počítej s rozdílem a po revizi aktualizuj i audit. Exportéry mohou měnit binární datum souboru; pro porovnání slouží nejen SHA-256 souboru, ale i pořadí vrcholů, trojúhelníků a indexů materiálů.

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/Wave07Office"
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 "$SRC/OfficePack.blend" -P "$SRC/reexport.py" -- "$PWD/Proof/reexport"
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/verify.py"
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/preview.py"
```

Druhý krok zapisuje do `Proof/OfficeCheck.json`. U všech 18 meshů se kontroluje měřítko, názvy, sloty, pivoty, trojúhelníky, hranice a jednotlivé uzavřené kladně orientované díly (celkem 745). Výsledek porovnává také čerstvý reexport. Třetí krok využívá původní pračku, podlahu a studio Wave0 pro `Proof/Office07-sheet.png` a `Proof/Office07-washer.png`. Jde o kontrolní záběry z Blenderu při 9° zprava / 4° shora, ne o screenshoty z Unity. Přidáním `-- Workbench Dispatch Meeting CopyRoom` se renderují izolované místnosti.

Generativní zdroj místo ručních úprav: `"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/build.py"`. **Tento krok přepíše celý OfficePack.blend, paletu, audity i FBX**; nejprve zálohuj ruční změny a pak znovu spusť kontrolu výše. Unity GUID existujících souborů .meta ponech.

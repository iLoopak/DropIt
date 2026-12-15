# DROP IT! · Bistro a hotelová snídaně

Dvě jídelny ze stejné stavebnice pro Blender 4.5.17 LTS. V bistru je vlevo kuchyňský výdej s měděnými pánvemi a vpravo polstrovaná lavice pod závěsnými lampami. Ve snídaňovém sále jsou dvě okna k rannímu slunci, delší lavice, samoobslužný bufet se samovarem, mísa ovoce a dvoupatrový podnos pečiva. Pruhy markýz, šálky, ouška, pečivo i odlesky oken jsou geometrie, ne obrázky. Bez externích knihoven, fontů a textur.

| Model | Dva exportní objekty | Trojúhelníky |
| --- | --- | ---: |
| Bistro.fbx | Office_Back, Bistro_Pendants | 21 328 |
| Breakfast.fbx | Office_Back, Bistro_Pendants | 20 928 |
| BistroFixture.fbx | Fixture_Top, Fixture_Base | 3 868 |

Všechny tři FBX a společná paleta 15 materiálů s prefixem `Bistro` jsou v `Game/Assets/DropIt/Art/Wave07Bistro/`. Zdroj `BistroSuite.blend` má pro každou variantu samostatnou kolekci. Zobraz vždy jen jednu jídelnu a případně vozík. Objekty jsou pojmenované ve tvaru `kolekce__díl`; při exportu se předpona odstraní. Jednotlivé objemy spojené v meshi lze upravovat v Edit Mode přes L. Kontrolní sestava se základní pračkou a deskami z Wave 0 se neexportuje.

## Souřadnice a kontakt

- Stejné osy jako Wave 0: Blender XYZ → hra XZY, kamera od −Z, při vložení FBX stejná otočka obalu o 180° kolem Y. Řez 12 × 5,35 × 4,2 m, X ±6, Y 0 až 5,35, Z −1,35 až +2,85.
- V pásmu X ±4,15 m začínají pevné dekorace obou jídelen nejdřív na Z 1,209 m. Dvojice lamp má vlastní pivot na stropní ose, připravený pro výkyv **v rovině řezu** kolem herní osy Z. FBX neobsahuje animaci ani světelný zdroj.
- Třetí model je společný pojízdný servírovací stolek, ne dekorace napevno v místnosti. Volná horní plocha končí na Y 1,15 m; X ±1 m, Z ±0,675 m. Spodní police, kola, poklop a utěrky jsou v dílu s pivotem v nule. Horní deska má pivot (0; 1,075; 0). Kolize a reakce jsou věcí hry.

## Opakovaný export a kontrola

Z kořene projektu. První příkaz čte editovatelnou scénu a uloží FBX mimo hru. Druhý načte každý původní i nový FBX do prázdné scény. Ověří pivoty, sloty, jednotky, normály, uzavřené objemy, kontaktní výšku a volný prostor před nábytkem. Porovnává geometrii a přiřazení materiálů, ne časovou značku FBX.

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/Wave07Bistro"
CHECK="$PWD/Proof/BistroReexport"
"$BL" -b --factory-startup "$SRC/BistroSuite.blend" --python-exit-code 1 -P "$SRC/reexport.py" -- "$CHECK"
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/verify.py" -- "$CHECK"
```

Referenční výsledek je v `BistroCheck.json`; nový běh zapisuje `Proof/BistroCheck.json`. Test nenahrazuje ověření hry v Unity.

**Regenerace z parametrů přepíše ruční úpravy zdroje, FBX i paletu.** Volba `all` navíc uloží do Proof/ čelní záběry se stejnou kamerou jako Wave 0 (9° a 4°) a širší detaily bez pračky. Bez argumentu vznikne sestava bez renderu. Samotné modely nevyžadují Wave 0, pouze náhledy používají `ArtSource/Wave0/{DropIt.blend,studio.py}`.

```sh
"$BL" -b --factory-startup --threads 3 --python-exit-code 1 -P "$SRC/build.py" -- all
```

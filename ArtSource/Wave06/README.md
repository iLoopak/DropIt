# DROP IT! · horní kancelář

Vlastní výtvarný kit pro **Blender 4.5.17 LTS** a Unity. Přidává horní patro s prosklenou stěnou, stylizovanou městskou siluetou, ořechovým obložením a mosaznými detaily. Obyčejná kancelář, pračka, desky i úlomky z Wave 0 jsou beze změny. Vše jsou modely, bez stažených obrázků, textur, fontů nebo modelů. Klidný výhled vlevo i vpravo obsahuje ručně modelované objemy, ne průhledný shader, fotku ani herní pozadí. Osazené `Proof` objekty se neexportují; slouží pouze ke kontrole vzhledu.

| Soubor | Obsah | Rozsah |
| --- | --- | --- |
| `ExecutiveSuite.blend` | Editovatelná kancelář a stůl, pojmenované exportní kolekce i kontrolní záběr | Blender |
| `Executive.fbx` | `Office_Back`, `Office_Chair`, `Office_Plant`, `Office_Cabinet` | 56 110 trojúhelníků |
| `ExecutiveDesk.fbx` | Dvě poloviny, dva páry nohou, lampa, šálek s podšálkem a složky | 14 674 trojúhelníků |
| `palette.json` | Přídavná paleta `Exec*`: sRGB, hladkost, kovovost | Bez změny palety Wave 0 |

Obálka řezu v herních osách: X ±6 m, Y 0 až 5,35 m, Z −1,35 až +2,85 m. Kamera míří od −Z, stůl je přímo pod středem pádu. Ostatní rekvizity začínají za rovinou Z=1,15 m. Jejich kotvy jsou: židle (−0,24; 0; 1,96), rostlina (4,76; 0; 1,85), kredenc (−4,65; 0; 1,51). Nohy i desky využívají původní panty (±1,022; 1,005; 0), pracovní plocha je 1,15 m vysoko. Jména a pivoty pohyblivých dílů jsou shodné se starým stolem; jejich modely ani materiály nejsou přebarvené původní objekty.

## Opakovaný export

Z kořene projektu v terminálu. Tyto příkazy čtou editovatelnou scénu, do Unity přímo nezapisují. Případná přejmenování assetů při integraci do Unity se řeší mimo zdrojové kolekce.

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/Wave06"
CHECK="$PWD/Proof/ExecutiveReexport"
"$BL" -b --factory-startup "$SRC/ExecutiveSuite.blend" --python-exit-code 1 -P "$SRC/reexport.py" -- "$CHECK"
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/verify_wave06.py" -- "$CHECK"
```

Druhý krok porovná znovu načtenou geometrii, názvy, sloty, orientaci, pivoty a rozměry. Binární FBX může mít nový podpis díky času exportu; přiložené `ExecutiveCheck.json` proto obsahuje kontrolní součet doručených FBX i sémantické otisky meshů. Osy exportu jsou stejné jako Wave 0: Blender XYZ metr, FBX Z/Y, kompenzace modelové osy v Unity wrapperu. Do Unity nahrávej při zachování `.meta` a při změně geometrie nejprve aktualizuj audit.

**Regenerace ze skriptů** přepíše ruční úpravy v obou exportních kolekcích:

```sh
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/build_wave06.py" -- all preview
```

Volitelná přípona `preview` produkuje v `Proof/` kontrolní záběry. Pro sestavenou ukázku používá místní `ArtSource/Wave0/DropIt.blend` jen při renderu; lze zadat jinou cestu jako `reference=/cesta/k/DropIt.blend`. Originální FBX se vytvoří vždy bez této závislosti. Kontrolní záběr `Executive-assembled.png` a `Ordinary-before-same-frame.png` mají shodnou polohu kamery, světla a pračky. V otevřeném projektu nenahrazuj kolekce `Executive` a `ExecutiveDesk` kontrolními duplikáty.

Kontrola v Blenderu neznamená fyzikální ověření hry ani vizuální test v URP. Nativní build a jeho snímky mají vlastní ověření.

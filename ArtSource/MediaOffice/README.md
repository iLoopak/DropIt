# DROP IT! · Media Office

Dvě rozpoznatelné varianty nadzemní kancelářské zóny. Na základně `c41aa73` jsme měli klasické CRT kóje, poštu, kopírku, stávající projekční zasedačku a dva executive interiéry (panoramatický a knihovna). Tady je jiná silueta a jiný účel prostoru, ne přebarvený prefab.

| Export | Co se čte v řezu | Trojúhelníků | Renderery | Součet slotů |
| --- | --- | ---: | ---: | ---: |
| `BoardLink` | Telekonferenční stěna se třemi abstraktními účastníky; kamera na vozíku u protějšího okna | 23 308 | 6 | 43 |
| `MediaEdit` | Střižní pult pod akustickými lamelami, protější vysoký dvoucívkový rack | 28 444 | 6 | 42 |
| `TelepresenceWall` | Zapouzdřený displej s řadou ovladačů jako samostatný nástěnný model | 6 236 | 1 | 10 |
| `ConferenceCart` | Vozík s otočným uložením kamery, širokou optikou a ukotvenými kolečky | 6 572 | 1 | 8 |
| `EditConsole` | Pult se dvěma monitory, devíti tahovými ovladači, transportním kolečkem | 9 444 | 1 | 9 |
| `ReelRack` | Dvě skutečně prázdné kruhové klece s nosníky, páska, stavové kontrolky | 6 924 | 1 | 8 |

Počet slotů je součet materiálových slotů jednotlivých rendererů, nikoli výsledek měření draw callů v URP. Jen původní 3D geometrie a barvy; žádné fonty, fotografie, značky, cizí modely ani textury. Viditelné kresby na obrazovkách jsou součástí 3D meshů, tedy rovněž nezávislé na platbách, licencích a pluginu.

## Předání do Unity

- Převzít `ArtSource/MediaOffice` a `Game/Assets/DropIt/Art/MediaOffice{,.meta}`. Použít místní `palette.json` s unikátními klíči `AvRoom*`; není nutné přepisovat staré barvy ani GUID. Všech šest FBX má přiloženou `.meta` odvozenou od původního importu Workbench, s vypnutou animací, světly, kamerami a collidery.
- Existující `Bind` korekce o 180° kolem Y zůstává jedinou osovou úpravou. Obálka 12 × 5,35 × 4,2 m je shodná s běžnými patry. Blender X/Z/Y odpovídají herním X/Y/Z. Kompletní místnost nemá podlahu; ponechat stávající `Slab` a kotevní původ (0,0,0).
- Stávající reakční jména `Office_Back`, `Office_Chair`, `Office_Plant`, `Office_Cabinet` zůstávají. Další dva pojmenované objekty v každé místnosti jsou nepohyblivé. Vkládat **buď** hotový šestimeshový řez, **nebo** jednotlivé díly podle `PlacementRecipes.json`. Nepřidávat samostatné FBX ještě do hotového řezu.
- Doporučený první test: pouze Business, BoardLink jako vizuální alternativa Meeting, MediaEdit u Workplace jako alternativa Workbench. Míchat vzhled samostatným deterministickým hashem stávajícího seedu a indexu patra, neměnit simulaci ani pořadí tahů RNG. Stávající role, hmotnostní a podpěrné parametry, layout, trasa a aktivní nebezpečí zůstávají. Při nepřítomnosti artu normální fallback na původní shell. Na stejném patře zatím nekombinovat s přídavkem JourneyDominants pro Office.
- Vestavěné čtyři prvky mají klidový přední okraj Z ≥ 1,24 m. Skříňky/rostliny blíže ke kameře stojí stranou. Z importovaných trojúhelníků analyticky prověřeno, že žádný pevný model nezasahuje do svislého průletu pro X ±4,15 a Z < 1,17. Prověřených 25 kombinací posunu židle/rostliny na místnost včetně původních mezí `SafeNudge` bez klidového překryvu. Na pozicích stávajících mechanických stolů v klidu ověřeno 225 kombinací. **Po nárazu** a při streamovaném znovupoužití místnosti doladit v hráči očima: animace stolku, židle, rostliny a cesta fragmentů se tímto statickým auditem neprokazují.

## Editace, reexport, snímky

`MediaOffice.blend` je editovatelný Blender 4.5.17 LTS zdroj. Kolekce pro dva řezy a čtyři rekvizity jsou oddělené; zpočátku je vidět jen BoardLink. Zobraz jednu kolekci, jinak se překryjí všechny sady na stejném počátku. Předpona kolekce v názvu se odstraní při exportu. Vizuální úpravy v editoru exportuj nejdřív do nového adresáře:

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/MediaOffice"
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 "$SRC/MediaOffice.blend" -P "$SRC/reexport.py" -- "$PWD/Proof/reexport"
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/verify.py"
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/preview.py"
```

Audity uvádějí pivot, obálku, materiály a počty. Verifikace dvakrát importuje každé FBX, kontroluje geometrii, vodotěsnou orientaci všech skořepin, jednotkové normály, shodu po reexportu a shodu čtyř vestavěných a samostatných dílů po rigidní transformaci. Do `Proof/MediaOfficeCheck.json` zapíše raw SHA-256 a sémantické otisky. Při skutečné změně geometrie nejdřív aktualizovat audit; jiné raw SHA z reexportu nejsou samy o sobě rozdíl geometrie. Referenční baseline pro vizuální i souřadnicové kontroly je v existujících Wave0/Wave06/Wave07Office. Rekonstrukce z generativního zdroje `-P "$SRC/build.py"` **přepíše .blend, FBX a audity**, nezaměňovat s ručním reexportem.

Rendery v `Proof/MediaOffice-{Rooms,Stack,Props}.png` jsou Blender kontrolní pohledy z přibližně stejné strany jako hra (9° od fronty, 4° shora). **Žádný import, build ani výkon v Unity nebyl v této větvi ověřen.** Zbývá nativní URP, barevné materiály, výběr variant a návrat ke starému modelu, důkaz stejných herních zásahů při stejném vstupu a rychlý průlet s recyklací obou místností. Během toho ověřit i narážení do původního aktivního stolu a čitelnost na menší obrazovce.

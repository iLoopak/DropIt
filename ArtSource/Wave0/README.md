# DROP IT! · výtvarné podklady Wave 0

`DropIt.blend` je editovatelná scéna pro **Blender 4.5.17 LTS**. Vznikla přímo v Blenderu podle slovního zadání 09-Wave0 a výtvarného vedení 06-Rezie. Geometrie, barvy a procedurální zdroje jsou vlastní; žádná externí ilustrace, stažený model, textura, font, licence ani plugin. Záběr z Blenderu je kontrolní sestava, nikoli snímek běžící hry. Při hraní se používají jen čtyři FBX a materiály z palety v Unity.

**Chci upravit model.** Otevři `DropIt.blend`. Čtyři kolekce bez předpony obsahují exportní objekty v lokálních jednotkách. Pro prohlížení sestavy je pračka výš a natočená a podlaha obsahuje pět panelů. Objekty `Preview_*` odkazují na původní mesh data, jejich transformace se neexportují. Pro úpravu poloh skryj kolekci `Preview - linked floor and washer data only` a v Outlineru zobraz originály v požadované kolekci. U desky vždy pozoruj buď `Slab_Intact`, nebo sedm `Slab_Shard_*`, ne obojí současně. Pohyblivé díly se neslučují. Zachovej jména objektů, originy a názvy materiálů.

| Kolekce / FBX | Účel | Počet trojúhelníků v souboru |
| --- | --- | ---: |
| Washer | Skříň 2 × 2,1 m, samostatná dvířka s levým pantem, ponožka uchycená v lemu | 22 776 |
| Office | Šalvějový řez se žaluziemi, otočná židle, rostlina a kartotéka | 33 812 |
| Desk | Deska stolu ve výšce 1,15 m, dva páry nohou, lampa, hrnek a složky | 13 724 |
| Slab | Modul 2,4 × 0,65 × 4,2 m, alternativa sedmi klínů a samostatná prasklina | 820 |

V souborech `*-audit.json` jsou jména, originy, hranice, přiřazení materiálů a počty polygonů. Souřadnice jsou v metrech v cílové orientaci scény (Blender X/Z/Y → herní X/Y/Z). Sklo hledí k −Z, šipka je na +X. Export má `axis_forward='Z'`, `axis_up='Y'`, `FBX_SCALE_UNITS` a `bake_space_transform=True`. Unity při vkládání modelu kompenzuje 180° kolem Y; neměň osu v exportéru a nepřidávej druhou korekci. Paleta v `Game/Assets/DropIt/Art/Wave0/palette.json` používá sRGB, hladkost, kovovost; do herních materiálů se přenáší podle jmen, ne podle čísla slotu z jiného objektu.

## Opakovaný export po ruční úpravě

V Terminálu z kořene projektu. Nejdřív do oddělené složky bez změny prefabů. Pro jiné modely nahraď `Washer` názvem kolekce.

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/Wave0"
CHECK="$PWD/Proof/Reexport"
"$BL" -b --factory-startup "$SRC/DropIt.blend" --python-exit-code 1 -P "$SRC/reexport.py" -- Washer "$CHECK"
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/verify_wave0.py" -- "$CHECK"
```

Druhý příkaz porovná znovu exportovanou pračku s původními modely. Při záměrné změně geometrie očekávej rozdíl a aktualizuj i audit dané kolekce. Pro přímý opakovaný import zvol jako výstup prvního příkazu `"$PWD/Game/Assets/DropIt/Art/Wave0"`. Nepřejmenovávej soubory ani nemaž `.meta`, Unity tak zachová jejich GUID. Výsledek importu a fyziku ověř samostatně v Unity.

**Celková regenerace pouze ze zdrojového kódu.** Zálohuj ruční změny; následující příkaz znovu vytvoří všechny čtyři FBX, paletu, audity i `DropIt.blend` ze skriptů. Volitelné `preview` na konci uloží do `Proof/` také kontrolní snímky z Cycles. Žádné instalace balíčků.

```sh
"$BL" -b --factory-startup --threads 4 --python-exit-code 1 -P "$SRC/build_wave0.py" -- all preview
```

## Ověření v Blenderu

Výchozí export byl znovu načten do prázdné scény po jednom FBX. U všech 23 objektů prošly názvy, pořadí materiálů, polohy originů a hranice s tolerancí 0,01 mm. Každá souvislá skořepina má kladný orientovaný objem, uzavřené hrany a nenulové plochy. Pětiúhelníkový střed a šest obvodových klínů přesně skládají desku: 198 protilehlých párů styčných trojúhelníků, 108 shodných trojúhelníků na obvodu, stejná plocha obou vík. Objem desky 6,54661432 m³, součet klínů 6,54661428 m³. Opakovaný export pračky ze sestaveného .blend zachoval geometrii, názvy, pivoty i sloty. První výsledek je v `BlenderCheck.json`; nový běh zapisuje `Proof/BlenderCheck.json`.

Ve snímku celého řezu při 9° zprava a 4° shora je na pračce vidět šipka, lem dveří a ponožka mezi okny, lampa stojí mimo osu skla. Snáze rozpoznatelný je červený konec ponožky než oba proužky v malém měřítku. Kontrolní pohledy na složené a roztažené klíny používají stejné meshe, ne nafocenou desku. Tyto kontroly nejsou test kamery či animace v Unity ani slepý test s hráči.

# DROP IT! · obytné patro

**Byt s kočkou** je jedna sada sedmi prostorových modulů pro řez domu. Cílem je odlišit obývák od hotelu i při rychlém průletu: nízký zelený gauč, členěná deka s třásněmi, schoulená kočka, knížky s hrnkem, lampa, závěsy a pohled na šikmé střechy. Krajina i drobné tisky v rámech jsou modelované reliéfy. Žádné externí textury, obrázky, písma, pluginy ani cizí modely.

- `Apartment.blend`: editovatelná kolekce `Apartment` pro Blender 4.5.17 LTS. V kolekci `Proof only` je navíc pračka a pět dílů podlahy z Wave 0, pouze pro měřítko. Do FBX nevstupují.
- `Game/Assets/DropIt/Art/Wave07Apartment/Apartment.fbx`: 25 386 trojúhelníků. Přiřazení 15 materiálů `Home*` podle názvu z přilehlého `palette.json`.
- `Apartment-layouts.json`: tři sestavy stejných modulů, ne tři kopie geometrie. `reader` má knihovnu vlevo a průhled vpravo, `lookout` okno nad pohovkou a knihovnu napravo, `quiet` přesouvá posezení pod obraz vpravo. Hodnoty jsou **absolutní pozice pivotů** v metrech X/Y/Z v herním rámu patra, nikoliv posuvy proti FBX. Při použití `Part.Pose` odečti výchozí pozici `Part.p`. Natočení se nemění.
- `Apartment-audit.json`: výchozí transformace sestavy `reader`, hranice, počty a pořadí slotů. `ApartmentCheck.json`: kontrola dodaného FBX proti čerstvému exportu.

Obálka X ±6 m, Y 0 až 5,35 m, Z −1,35 až +2,85 m. Kamera od −Z, stejná konverze os jako u Wave 0. `Apartment_Back` je architektonický rám. `Settee`, `Bookcase`, `Tea` a `Lamp` mají vlastní pivot na podlaze. `Gallery` a `Window` jsou nástěnné díly. Všech šest modulů je ve všech sestavách za Z 1,25 m, mimo dráhu pádu. **Jde o kulisy**, ne překážky, fyzikální kontakty ani nové odměny. Nedávej jim kolidery ani reakce kancelářské židle. Používej celou ověřenou sestavu, ne nezávislé losování jednotlivých pozic.

## Ověření z kořene projektu

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
SRC="ArtSource/Wave07Apartment"
CHECK="$PWD/Proof/ReexportApartment"
"$BL" -b --factory-startup "$SRC/Apartment.blend" --python-exit-code 1 -P "$SRC/reexport.py" -- "$CHECK"
"$BL" -b --factory-startup --python-exit-code 1 -P "$SRC/verify.py" -- "$CHECK"
```

Druhý krok znovu načte oba FBX, kontroluje plochy, uzavřené orientované součásti, pivoty, obálku, materiály, shodu geometrie a vzájemně oddělené obalové kvádry všech šesti přestavitelných modulů ve všech třech sestavách. Výstup je v `Proof/ApartmentCheck.json`.

Regenerace **přepíše ruční úpravy modelu, palety i sestav**. Skript vyžaduje místní podklady `ArtSource/Wave0` pro světla a model pračky s podlahou. Parametr `preview` navíc uloží do `Proof/` tři stejně zarámované snímky z Cycles (9° zprava, 4° shora) a detail pohovky.

```sh
"$BL" -b --factory-startup --threads 2 --python-exit-code 1 -P "$SRC/build.py" -- preview
```

## Zapojení do generátoru pater

Jeden registrovaný `RoomShell.Apartment` odkazuje na jeden model. Spotřebovává stejnou architektonickou obálku jako kancelář a hotel, ale v obývacím patře generátor skládá šest samostatných dílů (pohovka, knihovna, stolek, lampa, okno a obraz). Žádný model celé zapečené varianty. Seed rozhoduje o volbě sestavy; změna dekorací nemění odolnost desky ani kontakty. Při dalším použití pohledu na patro se polohy načtou z absolutních souřadnic, nikdy se nepřičítají k poslednímu rozložení.

Po úpravě a ověření všech sestav aktualizuj vygenerovanou tabulku. Po každé změně zdroje spusť Blender kontrolu výše a přenosný audit:

```sh
python3 ArtSource/Wave07Apartment/emit_sockets.py
python3 ArtSource/Wave07Apartment/emit_sockets.py --check
dotnet run --project Tests/ApartmentAudit.csproj -- "$PWD"
```

Audit kontroluje hash FBX proti důkazu z Blenderu, obálku a paletu, shodu všech šesti umístění s JSON, 45 dvojic bez překryvu, soulad opakovaně použitého pomocníku s požadovaným rozložením a návrat ke stejnému stylu. Běží s jednoduchým záznamem pozic, nikoliv v Unity. Editor při sestavení samostatně kontroluje importované modely a jejich skutečné obalové kvádry; kontrolní rendery z Blenderu neprokazují průlet v přehrávači.

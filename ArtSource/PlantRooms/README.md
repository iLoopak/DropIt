# DropIt · Serverovna a strojovna

Výtvarná sada pro technická podlaží po skutečném přízemí. Navazuje rozměry a materiálovým jazykem na `ArtSource/BelowDeck`, ne na dnešní záchyt ve 24. patře. Do standardní hry, fyziky, ekonomiky ani současné posloupnosti podlaží nic nezapíná.

## Skládání pokojů

- **Serverovna** má modrošedé panely, banky racků, patch rozvaděče s barevnými svazky, viditelnou dvojici ventilátorů a dvě obrazovky. Čtyři rozklady: řada racků `aisle`, propojovna `crossconnect`, chladicí provoz `coolpower`, dohled `console`.
- **Strojovna** má teplý litý beton, matné tyrkysové čerpadlo, mosazné/koroze záseky a výrazné tvary ventilů, zásobníků a vozíku. Čtyři rozklady: čerpání `pressure`, dílna `workshop`, výměníky `thermal`, servis `repair`.
- 15 originálních samostatných meshů `PT_*`, z toho dvě skořepiny. Servisní dveře `UG_ServiceDoor`, svítidlo `UG_StripLight` a větrací mřížka `UG_Vent` přicházejí z původního `BelowDeck.fbx`; tato sada je nezdvojuje. Vše jsou nefunkční herní dekorace, bez značek, cizích textur, kolizí a animace.
- `PlantRooms-sockets.json` je čisté stavební schéma, ne hotová sekvence pater: seed per rodina obmění pořadí rozkladů bez bezprostředního opakování, seed a pořadí určí i levou či pravou polohu sestavy. Nikdy nezrcadlíme mesh/text. Stejný seed a pořadí mají stejný výsledek; různé seedy nemají slíbenou globální unikátnost.
- Rozměry jsou metry `X/Y/Z` v Unity; deska je `Y=0`, kamera hledí z −Z, podlaží mají rozestup 6 m. Moduly mají kladné měřítko, nulový referenční pivot a popsané lokální bounds. Zadní dekor začíná nejblíž `Z=+1.228`; před pračkou zůstává jedna bezpečná prázdná rezerva `future-clear-volume`. Je trvale `enabled:false`: nic se nevykresluje, neblokuje, nenabíjí ani neposouvá směrem k hráči. Mechanika ji smí později výslovně využít až po validačním průchodu nových kolizních pravidel.

`PlantRooms.blend` má samostatnou kolekci pouze pro vlastní export a zvlášť nepoužitou náhledovou scénu s nasvícením, existující pračkou a referenčním řezem. Základní FBX má 1 652 668 bajtů a 67 470 trojúhelníků ve všech patnácti kusech. Jedna skutečná sestava má 26 408–33 156 trojúhelníků včetně použitých zadních modulů, ne všech 15 najednou. Materiály používají malou paletu jmen, ne bitmapy; zapojení mnoha pater má nadále respektovat malé okno právě zobrazených pater.

## Reprodukce a ověření

Následující příkazy z kořene repozitáře používají Blender 4.5 LTS (`BLENDER` lze nastavit na celou cestu k binárce). Přidej `preview` na konec prvního příkazu jen pro vyrenderování galerie; v běžném exportu se žádný render nespouští.

```sh
BLENDER=${BLENDER:-blender}
"$BLENDER" -b --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/PlantRooms/build.py
python3 ArtSource/PlantRooms/placement.py
"$BLENDER" -b --factory-startup ArtSource/PlantRooms/PlantRooms.blend --threads 2 \
  --python-exit-code 1 -P ArtSource/PlantRooms/reexport.py -- /tmp/dropit-plantrooms-reexport
"$BLENDER" -b --factory-startup --threads 2 --python-exit-code 1 \
  -P ArtSource/PlantRooms/verify.py -- /tmp/dropit-plantrooms-reexport
```

`verify.py` importuje skutečný expedovaný FBX i čerstvý export, porovná rozměry, pivots, orientaci, samostatné uzavřené komponenty, počet trojúhelníků, materiály, rozlišení akcentů a původ sdílených dílů. Fyzickou průchodnost to netvrdí. Audit 512 seedů pokryl 12 288 plánů, 96 768 umístění a 250 368 párů dekorací bez překryvu. Každý plán ponechal volnou rezervu.

Unity recept je oddělený: `DropItBuild.PreparePlantRoomsArtwork` lze ručně zavolat z Editoru přes `-executeMethod` a vytvoří samostatný složený `Assets/DropIt/Generated/PlantRoomsReview/PlantRooms.prefab` mimo `Resources`. Zakládá materiály `PT*`, nemění scénu ani stávající herní palety. Ověří počet dílů, materiály, pivot, rozměry, trojúhelníky a absenci fyzikálních komponent. C# cesta je offline zkompilovaná proti Unity 6.3; nativní spuštění příkazu, prefab a gameplay zde nejsou ověřené. Vizuální důkaz jsou rendery v Blenderu, nikoli snímky z buildu.

### Nativní import a kontrola balení

V samostatném macOS checkoutu bez spuštěné hry nebo editoru: `./Game/verify-plantrooms-mac.command`.
Spustí jednu Unity dávku na stejném běžném `Wave0` scene a separátním app výstupu.
Ověří, že normální `Prepare` technický prefab nevygeneroval, že se po výslovném importu
u objektů uložily původní meshe i barvy a že skutečná inventura zabalených dat hráče technickou sadu neobsahuje.
Ve stejném podepsaném programu proběhne standardní čtyřiadvacetipatrový `-mixedProof` a původní osmistránkový
`-belowDeckProof`. Kontrolní režimy samy nejsou novými herními funkcemi ani technickým showroomem.

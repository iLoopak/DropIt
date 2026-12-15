# DROP IT! · Wave 0.6

Pusť pračku z penthousu do dvou kancelářských podlaží. Dům se skládá z malých ručně vymodelovaných částí; nový pád může vést jinou prasklinou. Hra funguje bez připojení k síti, bez Blenderu, bez skóre a odměn.

## Jak hrát

- Podrž levé tlačítko myši, táhni do strany a pusť. Nebo použij **A / D** a **mezerník**. Za letu už nesměruješ.
- Tlačítko **Nové rozložení** přesune slabou spáru a přeskupí kancelář. Patnáct kombinací skládá pět míst spáry a tři pozice stolu. V každém rozložení vede jedna čitelná dráha až na poslední hotové podlaží.
- **R** nebo **Znovu** ihned opakuje stejnou výchozí pozici i rozložení. **Zamířit** nebo **mezerník** vrací stejný závěs, můžeš pak mířit jinam.
- Po prvním dokončeném pádu se v řezu při přiblížení ukáže tvoje dosavadní největší hloubka. Krátká hláška při překročení staré rysky nic nezapisuje; osobák se potvrdí až zastavením.
- **F1** přepíná otřesy kamery a **F2** krátkou pauzu při průrazu. Obě volby fungují i kliknutím vpravo nahoře. **Esc** ukončí hru.

## Spuštění a sestavení

Unity **6000.3.29f1**, URP **17.3.0**, C#. V Unity Hub přidej adresář `Game`, otevři scénu `Assets/DropIt/Scenes/Wave0.unity` a stiskni Play. Modely se do scény vloží při startu. Po prvním otevření může chvíli trvat načtení balíčků.

Na Macu s nainstalovaným editorem a podporou Mac Standalone spusť z kořene projektu:

```sh
./Game/build-mac.command
open Game/Build/DropIt.app
```

Jestli je hra už sestavená, stačí druhý příkaz. Pro jinou instalaci nastav proměnnou `UNITY_EDITOR`. Jde o místní ad hoc sestavení, ne distribuční balíček pro App Store. Před sestavením i dávkovým testem zavři editor a běžící hru.

### Pouze pro vývoj

Průrazný test do nejnižšího hotového patra:

```sh
open -n Game/Build/DropIt.app --args -devInfiniteMass
```

Poznáš ho podle značky **DEV · PRŮRAZ**. Průraz ponechává krok simulace a rychlostní strop, jen nižší překážky neodeberou energii. Poslední podlaha zůstává dnem. V režimu DEV se osobák nečte ani neukládá. Po zkoušce aplikaci zavři; spuštění bez parametru vrátí běžné hraní.

Odrazová deska v běžné hře není. Pro starou izolovanou zkoušku ji otevře parametr `-devBoard`; osobák je v ní vypnutý. K reprodukci známého nadzemního rozložení použij `-layoutSeed <číslo>`, i to je zkouška bez uložení osobáku.

## Jak ověřit změnu

```sh
./Game/verify-mac.command
./Game/verify-mac.command -noShake -noFreeze
./Game/verify-mac.command -legacyProof
./Game/verify-mac.command -devInfiniteMass
```

Jde o skutečný přehrávač v režimu bez okna. Dostává simulované vstupy stejným ovladačem jako běžná hra. Nadzemní test drží rozložení při Retry a mění ho jen tlačítkem, kontroluje vypnuté ovládání desky, kontakty, otvor, dno a osobák. V každém z režimů zkouší stejné trasy opakovaně při simulovaném snímkování 30, 60 a 144 Hz. Testy neukládají uživatelský rekord. Výsledky: `Game/Logs/proof.log` a snímky v `Game/Logs/Proof` (každý příkaz přepíše log). Testy bez Unity jsou v [Tests](Tests/README.md).

Modely a přesný export popisuje [ArtSource/Wave0](ArtSource/Wave0/README.md) a složka `ArtSource/Wave06`. Po vyexportování testovací pračky do `Proof/Reexport/Washer.fbx` spusť ve **zkušební kopii**:

```sh
./Game/build-mac.command Reimport
./Game/verify-mac.command
```

Reimport přepíše FBX pračky, ale ne jeho `.meta`. Bez nové tvorby prefabů porovná odkazy scény, identifikátory sítí a materiálů i výsledek tras. Běžný build naproti tomu obnoví vygenerovanou scénu i prefaby. Ruční úpravy ukládej do zdrojů, nikoli do výstupů generátoru.

Simulace má pevný krok 1/120 s a ověřuje překážky uvnitř kroku v okamžiku skutečného průchodu. Viditelná prasklina, půdorys stolu a fyzické kontakty čtou shodné rozložení. Animace střepů, nábytku ani osobák výsledek nemění.

[Plán krátkého slepého testu](PLAYTEST.md) je oddělený od technických kontrol.

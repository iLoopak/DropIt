# DROP IT! · Wave 0

Dokáže samotný pád pračky přimět hráče, aby příště změnil místo vypuštění? Jediná hratelná scéna, tři podlaží, polohovatelný závěs, žádné skóre ani odměny. Hra funguje bez připojení k síti a bez Blenderu.

## Jak hrát

- Podrž levé tlačítko myši, táhni do strany a pusť. Nebo použij **A / D** a **mezerník**.
- Za letu už nesměruješ. Po zastavení **R** nebo **Znovu** ihned opakuje stejný pád. **Zamířit** nebo **mezerník** vrací závěs. Můžeš také rovnou začít táhnout myší.
- **F1** přepíná otřesy kamery a **F2** krátkou pauzu při průrazu. Obě volby fungují i kliknutím vpravo nahoře. **Esc** ukončí hru.

## Spuštění a sestavení

Unity **6000.3.29f1**, URP **17.3.0**, C#. V Unity Hub přidej adresář `Game`, otevři scénu `Assets/DropIt/Scenes/Wave0.unity` a stiskni Play. Modely se do scény vloží při startu. Po prvním otevření může chvíli trvat načtení balíčků.

Na Macu s nainstalovaným editorem a podporou Mac Standalone spusť z kořene projektu:

```sh
./Game/build-mac.command
open Game/Build/DropIt.app
```

Jestli už máš sestavenou aplikaci, stačí druhý příkaz. Pro jinou instalaci nastav proměnnou `UNITY_EDITOR` na cestu ke spustitelnému souboru v Unity.app. Jde o místní ad hoc sestavení, ne distribuční balíček pro App Store. Před sestavením i automatickým testem zavři editor a běžící hru.

## Jak ověřit změnu

```sh
./Game/verify-mac.command
```

Test používá tentýž přehrávač jako hra. V režimu bez okna předává simulované vstupy společnému ovladači, včetně myši, tlačítka Znovu a klávesy R. Testuje střed a oba okraje vždy 20× při simulačním kroku 1/30, 1/60 a 1/144 s. Kontroluje kontakty, chybějící části podlahy, čistý restart, polohu i energii. Měří čas mezi zpracováním vstupu a stavem uvolněného tělesa, ne fyzickou odezvu myši nebo displeje. Výsledky: `Game/Logs/proof.log` a šest snímků v `Game/Logs/Proof`. Pro kontrolu bez obou efektů použij `./Game/verify-mac.command -noShake -noFreeze`. Samostatný test fyziky bez Unity je v [Tests](Tests/README.md).

Modely a přesný export popisuje [ArtSource/Wave0](ArtSource/Wave0/README.md). Po vyexportování testovací pračky do `Proof/Reexport/Washer.fbx` spusť ve **zkušební kopii**:

```sh
./Game/build-mac.command Reimport
./Game/verify-mac.command
```

Reimport přepíše cílový FBX pračky, ale ne jeho `.meta`. Bez nové tvorby prefabů porovná odkazy scény, identifikátory sítí a materiálů i výsledek tras. Následně sestaví hru. Běžný build naproti tomu obnoví vygenerovanou scénu i prefaby. Ruční úpravy ukládej do zdrojů, nikoli do výstupů generátoru.

## Co rozhoduje o pádu

`Fall.cs` počítá jedno těleso s pevným krokem 1/120 s. Kontakty uvnitř kroku řeší v okamžiku skutečného průchodu, se zrychlením 3 m/s², stropem 8 m/s a energií v²/2. Po průrazu znovu vypočte rychlost ze zbylé energie. Animace nábytku ani klíny výsledek nemění.

- Střed sklopí stůl za 2, prorazí první desku za 12 a zastaví na druhé s energií 22 proti 24.
- Okraj mine stůl, prorazí první desku i oslabené místo na druhé za 18 a zastaví se na třetí s energií 24 proti 34.

[Plán krátkého slepého testu](PLAYTEST.md) je oddělený od technických kontrol.

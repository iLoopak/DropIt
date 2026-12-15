# DROP IT! · Wave 0.8

Pusť pračku do kancelářské věže nebo hotelu. Tohle je krátký nadzemní prototyp, ne celá výšková budova: podlaží se skládají z hotových modelů v logických blocích. Po vedení, jednání a práci následuje zázemí; pokojová část hotelu přechází do restaurace a přízemní záchytné vrstvy.

## Jak hrát

- Podrž levé tlačítko myši, táhni do strany a pusť. Nebo použij **A / D** a **mezerník**. Za letu už nesměruješ.
- První dvě desky prorazíš v celé šířce závěsu. Až níž rozhodují spáry a výztuhy. V řezu vedle závěsu jsou slabé pásy žluté a výztuhy tmavé; oranžová svislá ryska ukazuje místo vypuštění. Nábytek může pádu ubrat energii.
- Pokud je v řezu označené **závaží**, srovnej s ním střed pračky. Mineš-li ho, pád se nezmění. Po sebrání zvol **E** nebo klikni na nabídku. Další deska pak překonává o 30 % větší hmotnost; závaží se spotřebuje i na slabé desce nebo při neúspěšném průrazu. Neukládá se a během jednoho pádu ho sebereš nejvýš jednou.
- Závaží se objeví až po dvou úvodních průrazech a jen v rozloženích, kde může pomoct otevřít hlubší trasu. První spuštění ukáže jeden ze dvou ověřených příkladů; **Nové rozložení** dál vybírá různé věže.
- **R** nebo **Znovu** ihned opakuje stejnou výchozí pozici i rozložení. **Zamířit** nebo **mezerník** vrací stejný závěs, můžeš pak mířit jinam.
- **Nové rozložení** vybere jinou herní trasu a přeskupí skutečné spáry, výztuhy, nábytek i pokoje v rámci koherentního typu domu. Na stejném rozložení nemění kosmetika střepů výsledek pádu.
- Ryska osobáku ukazuje nejhlubší dokončený pád. Při překročení staré rysky se zapíše až dopadem. **F1** přepíná otřesy, **F2** krátkou pauzu při průrazu a **Esc** ukončí hru.

## Mac a Unity

Unity **6000.3.29f1**, URP **17.3.0**, C#. V Unity Hub přidej adresář `Game`, otevři scénu `Assets/DropIt/Scenes/Wave0.unity` a stiskni Play. Modely i rozložení se do scény vloží při startu.

```sh
./Game/build-mac.command
open Game/Build/DropIt.app
```

Jestli je hra už sestavená, stačí druhý příkaz. Pro jinou instalaci nastav proměnnou `UNITY_EDITOR`. Jde o místní ad hoc sestavení, ne distribuční balíček pro App Store. Před sestavením i dávkovým testem zavři editor a běžící hru.

```sh
open -n Game/Build/DropIt.app --args -devInfiniteMass
```

DEV je označený štítkem. Nepřidává rychlost nad strop a zastaví na poslední hotové desce. Nečte ani neukládá osobák a závaží se v něm nezobrazuje. V běžné hře odrazová deska není; `-devBoard` je izolovaná historická zkouška, také bez osobáku. Rozložení lze reprodukovat pomocí `-layoutSeed <číslo>`, i to je zkouška bez uložení osobáku.

## Co se skládá a co zatím ne

`TowerStack.cs` odděluje účel místnosti, společnou konstrukci, materiál desky, švy, výztuhy a skutečné nárazové prvky. Namísto míchání náhodných nesouvisejících pokojů používá kancelářský a hotelový recept. Rozložení židle a rostliny v kancelářích a vedení bere skutečné mesh skupiny ze sdílených kompatibilních assetů. U hotelu používá samostatné skupiny kufru/lampy, u bistra sklopný kus nábytku. Některé větší vestavby jsou stále pevnou částí svého shellu. Osazení nepřebírá ani nemění hodnoty fyzikálního rozložení.

Závaží nemění gravitaci ani strop rychlosti. Po aktivaci jednou sníží účinný odpor příští nefinální desky na její nominální hodnotu dělenou 1,30. Nábytek, poslední dno a pád bez aktivace zůstávají stejné. Znovu vrátí původní polohu závaží i výchozí stav.

Počet podlaží je z receptu, ne z pevného počtu v pravidlech hry. Veliké syntetické recepty používáme pouze pro test polí a propadu. Tohle sestavení neobsahuje stovku hotových pater, streaming velké věže, byty, přeskoky mezi věžemi, garáž, podzemí ani ekonomiku. Originální Blender zdroje a exporty jsou v `ArtSource/`.

## Ověření

```sh
./Game/verify-mac.command -pickupProof
./Game/verify-mac.command
./Game/verify-mac.command -noShake -noFreeze
./Game/verify-mac.command -devInfiniteMass
./Game/verify-mac.command -wave06Proof
./Game/verify-mac.command -legacyProof
```

Každý příkaz používá skutečný přehrávač a simulované vstupy stejným ovladačem jako běžná hra. Výsledky: `Game/Logs/proof.log` a snímky v `Game/Logs/Proof` (další příkaz výstup přepíše). `-pickupProof` porovnává spárované pády na stejném rozložení, včetně minutí, opakované aktivace, slabé a vyztužené desky. Ostatní režimy ověřují původní chování. Test nezapisuje osobák v uživatelském profilu. Pro audity determinismu, dlouhého pádu bez grafiky a starších mechanik viz [Tests](Tests/README.md).

[Plán krátkého slepého testu](PLAYTEST.md) je oddělený od technických kontrol.

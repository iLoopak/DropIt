# Drop It: pilot kampanového účtu
Plná kampaň má samostatný účet. V plném desktopovém sestavení ji lze bez přepínačů zvolit tlačítkem **Kampaň** nebo klávesou **K**. Otevírá se stejný řádný účet jako tímto příkazem; pouhé spuštění hry bez volby ho neotevře. Štafeta, Ráz a zkušební finále mají nadále své oddělené účty.

    open -n Game/Build/DropIt.app --args -campaignSlice -campaignWalletPilot

Tento pilot nejdřív ověřit ve skutečném desktopovém buildu. Dávej pozor na rozdíl mezi argumentem žádajícím kampaň a opravdu instalovanou dlouhou mapou. Vývojářské, neplatné i platné explicitní -layoutSeed, editor, batch/proof, micro, galerie a souběh s jinými ekonomikami pilot nikdy neotevřou. Argument bez -campaignSlice nemění vybranou věž ani nezačne psát běžný rekord.

## Účet
- Úvodní dvě skutečně proražené desky platí 8 Cr jednou. Od třetí fyzické desky: 1 Cr za každé čtyři nově otevřené desky, podle dosavadního maxima skutečně otevřených desek, ne času, rekordu nebo pozice kamery.
- První opravdové zničené velké vybavení z každé skupiny po osmi nadzemních pozicích platí 1 Cr. První proražená skutečná výztuha +6, skutečně otevřené přízemí +8. Trosek, dekorací, vybraného rozložení, závaží a zavřeného jádra se to netýká.
- Platí až po skutečném dokončení. Stejný dokončený Retry má nový doklad, ale za jednou proplacenou škodu znovu nedostane nic. Při změně rozložení může přibýt dosud neproplacené vybavení; stejný band nezaplatí dvakrát. Přerušený pád se nevyúčtuje.
- **Průsvit za 8 Cr** je první skutečný nákup a jediný odečet přímo ve starém souboru V1. Po dokončeném úvodu otevři **Dílnu** klávesou **P**. Vyber kartu Průsvit a potvrď její samostatné tlačítko **Koupit za 8 Cr**. Koupě a zůstatek se potvrzují spolu; při chybě zápisu se nepřidělí vlastnictví. Průsvit před prvním nárazem čte první dvě skutečné výztuhy. Po zastavení na výztuze v téže věži čte právě tuto výztuhu a následující. Ukáže spáru na tvé momentální svislici, ne slib průrazu.
- Boční impuls tímto commitem neprodáváme ani nedáváme do kampanového pádu. Opravdová třípatrová samostatná ukázka zůstává k dispozici jako předtím (-sideForkLesson); most z nové Dílny je další oddělená změna. #51, platba za konec a ceny 24/48 nejsou součástí tohoto V1 souboru. V běžné Kampani nyní na Průsvit navazují [dvě skutečné volby pro jeden držák](Tests/CampaignBenchPlaytest.md): Stíny nábytku (28 Cr) nebo Rázová spojka (16 Cr). Jejich permanentní nákupy mají samostatný soubor; Dílna ukazuje dostupný zůstatek po těchto nákupech. Starší explicitní zkušební režimy si své účty a pravidla ponechávají.

Účet má vlastní verzi a jméno v podadresáři dropit-campaign-new-work-pilot-v1. Ostatní Trial12/Mixed24 profily a záznamy se nemigrují, nepřebírají a neupravují. Případný poškozený pilotní soubor zůstane beze změny a Dílna nezobrazí neověřenou nabídku. Zámek + porovnání celé revize a atomická výměna souboru testovány také se dvěma procesy v dočasné složce. Skutečná odolnost zápisu při výpadku napájení není tímto testem doložená.

## Kontrola
    dotnet run --project Tests/CampaignWalletPilot.csproj -c Release -p:NuGetAudit=false

Volitelný jediný argument po oddělovači -- je zmrazený deep-vs-farm.csv z kampanového offline balíku. Ověří skutečnou kartu a nákup, doklad 8→0, hlubší stop, přerušení, společný účet při souběhu, nedostupný soubor a zachování ostatních profilů; se souborem navíc 512/512 přesných párových výplat B. Tento zdrojový krok byl přeložen proti existujícím Unity 6000.3.29f1 knihovnám pro Player i Editor; Unity spuštěna nebyla. Před publikováním binárky ověř nativní 640×480 s normálním startem, skutečnou krátkou účtenku, detail Průsvitu a odečet, shodné dráhy po koupi, slabé Retry, viditelnost v Ink/Plain, delší skutečný pád, odmítnutí kombinací flags a to, že default bez walletu nečte účet.

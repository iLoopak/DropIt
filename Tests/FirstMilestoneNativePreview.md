# První přechod · samostatný desktop playtest
Zkušební režim `-campaignFirstMilestonePreview` používá skutečný solver, první milník `58fad1c` a původní horní místnosti, rozpad i komiksový úvod DropIt. Nejde o nový výchozí režim, plnou kampaň nebo nové placené skilly. V průběhu nic neukládá.

```sh
open -n Game/Build/DropIt.app --args -campaignFirstMilestonePreview
```

Přepínač používej samostatně. Povolené jsou běžné volby okna/logu a `-reducedMotion` / `-noShake`. Kombinace s kampaní, Průsvitem/Rázem, Klapkou, #51, nácvikem, debugem nebo galerií se odmítnou bez spuštění jiného režimu. Při chybějících modelech se zobrazí důvod a volba zavřít. Neinteraktivní start skončí s kódem 2; v editoru nebo vývojářském buildu se hra neotevře.

## Jeden skutečný přechod

1. Projdi komiksový splash a pusť klávesu. Pád vyžaduje zvláštní stisk mezerníku nebo Enteru. První skutečný stop po dvou otevřených deskách zpřístupní bezplatnou možnost impulzu při dalším pádu.
2. **S** zarovná zavěšenou pračku nad vyznačenou kapsu, ale nepustí ji. **Mezerník** pustí; **A/D** mění míření na střeše. **R** opakuje poslední pád. Ze zastavení mezerník jen vrací do míření. **Esc** zavře celý náhled.
3. Opravdový průlet kroužkem po třech proražených stropech odhalí šipku. Použij ji do 1,44 s. Pohyb je původních 0,25 m za 0,28 s, bez hmotnosti navíc. V základním seedu 162 směřuje vstup vpravo. Nájezd je široký 21 cm a pruhy nechávají skutečnou spáru volnou. Bez zásahu nebo v opačném směru zůstane 36 m; správný stisk prodlouží pád na 48 m. Stejná cílová poloha předem ze střechy se zastaví v 18 m.
4. Dolní skutečný náraz uzavírá jen tento přechod. Nejde o konec kampaně ani výhru. Opačný směr, znovupokus nebo vypršení nejsou nákup, uložení ani připsaná odměna.

Spáry, zničené otvory a střed značky jsou pouze zobrazení skutečných desek a pozorovaných kontaktů. `FirstMilestoneProofReadout` vrací pro QA seed, otisk tvaru, stáří a šířku nabídky, skutečný okamžik zachycení a použití, kontakt, otevřené desky a stop. Je jen v paměti. Mod nemá `DepthMark`, nový účet, ukazatel Cr, vlastní data hráče ani odesílání telemetrie.

## Hotové ověření v cloudu

```sh
dotnet run -c Release --project Tests/FirstMilestoneAudit.csproj
dotnet run -c Release --project Tests/FirstMilestonePreviewInputAudit.csproj
dotnet run -c Release --project Tests/FirstMilestoneStockParityAudit.csproj
```

- 512 seedů, 38 728 studených pádů na hranicích a uvnitř intervalů, 2 560 fyzických průchodů v 21cm kapse. První dvě desky do 3,24 s ve vzorku, běžný první stop nejpozději 36 m, správný posun 48 m. Reakce po 1,20 s simulovaného uživatelského čekání při 15/24/60/144 Hz i po páru 183 ms. Není to empirická úspěšnost hráčů.
- 192 kontrol vstupu a opt-in. Nepřetržený stisk přes splash, sběr nebo změnu fokusu neaktivuje nic; nová šipka ano. Zastavení po úspěchu nezakáže retry a příští chybný pád se nevydává za další úspěch.
- Bez přepínače je stávající herní cesta přesně stejná. Samostatný pár sestavení proti `d4ea411` porovnal 486 pádů, 25 073 fyzických kontaktů i serializované kampanové účtenky byte po bytu (`b5b097b6…05a4c`). Definice cen ani standardní publikační cesty se nemění.

## Nativní důkaz před předáním hráči

- Postavit **čistý přesný commit** v izolované kopii přes `Game/build-mac.command BuildCampaignDecor`; provést `codesign --verify --deep --strict`, zapsat commit, `Assembly-CSharp.dll` a verzi Unity. Pro test nepoužít osobní aktivní Unity/DropIt proces. Pro zkoušky účtů a porovnání stock držet výhradně samostatnou dočasnou identitu aplikace a její jiný `Application.persistentDataPath`.
- Spustit bez přepínače a zkontrolovat, že není vidět panel/ring/milníkový režim a že se otevře běžný herní tok. Opakovat s legitimní původní kombinací Klapky nebo Rázu pouze v oddělené QA identitě, ne v hráčově profilu. Spustit kombinaci `-campaignFirstMilestonePreview -campaignWalletPilot`: vidět čitelný odmítací panel, funkční Esc i Zavřít, žádný vstup do skutečného účtu. Zkusit v opravdu neúplné lokální QA kopii chybějící prefaby a vidět obdobnou chybu bez fallbacku.
- V čistém release (nikoli `-batchmode`/editor) při 640×480 a 1440×900: podržet mezerník přes splash a ověřit, že pračka pořád visí; 01 původní střecha a výzva, 02 suchý první stop bez značky, 03 explicitní S bez uvolnění, 04 skutečné pruhy a kroužek v řezu při aktivní 1,44s výzvě, 05 skutečný stop 48 m po nové šipce uprostřed nebo po 1,20 s, 06 opakování bez vstupu 36 m. Ověřit čitelnost na vzdálené ploše, žádný clipping panelu, že žádný proužek nezakrývá spáru a že po nárazu mizí jen reálný vyražený otvor. Potvrdit `StopFloor`, `OpenedCount`, `CueModelSeconds` a `AcceptedDelay` z modelu i obsah přesných snímků.
- Opakovat opožděnou šipku a návrat fokusu s drženou šipkou. Ověřit žádný posun bez nového stisku. Během opt-in běhu se nesmí vytvořit soubor peněženky nebo rekordu, ani otevřít dílna, zvukové postavy či finále. Po ověření vyrobit obyčejný podepsaný build bez QA drivery, oznámit přesné rozlišení a co zůstává neověřené.

V cloudu se ověřuje zdroj, běžný solver, vstup a výstup modelu. Kompilace s Unity referencemi, nativní snímky a lidský RDP test mají vlastní stav; žádný z nich nesmí být nahrazen simulovaným screenshotem.

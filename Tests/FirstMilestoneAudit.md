# První přechod: skutečný strop místo neviditelné brzdy
Oddělený kandidát nad `ccb10aba75e9203dd4a0931734e499a1947cd1c9`. Předchozí audit tempa `f1719fd` a jeho konkrétní zasedačka/bistro zůstávají samostatně. Tato změna přidává izolovaný stav a geometrickou přechodovou sadu pro prvních deset horních modulů. **Unity ho zatím neotevírá; volitelný je zde jen samostatný .NET náhled.** DropGame, peklo, dílna, průvodce, hra na Macu ani stávající profily se nemění.

```sh
dotnet run -c Release --project Tests/FirstMilestoneAudit.csproj
dotnet run -c Release --project Tests/FirstMilestoneAudit.csproj -- --play 162
```

Náhled kreslí skutečné mezery ve stejné geometrii, do které pračka naráží, nikoli odhad vedle fyziky. **S** zarovná (samotné nic nepustí), **Enter** pustí. První dojetí do klidu po dvou opravdových průrazech dovolí při dalším pádu získat impuls. Prošel-li hráč přesně skutečným průřezem po otevření třetí desky, značka ukáže správný směr. Druhá šipka má fyzický účinek, jen nepomůže s touto výztuhou. Panel po průchodu říká „průchod hotov“, ne herní výhra nebo „Game over“. Lze hned znovu zkusit původní trasu, bez resetu této zkoušky.

## Geometrie, která to umožňuje

- První dvě desky, vybavení a vrchní místnosti se nemění. R34 u vstupu má spáru po levé nebo pravé straně podle seedu. Příčná R34 o tři desky níž má jinou fyzickou spáru. Při pádu bez posunu je mezi jejich intervaly mezera; odpor výztuhy je vyšší než největší energie obyčejného pádu (34 > 32). Nikde není skript „starý profil, zastav na 36 m“.
- Bez pomoci dojede první větev k první nebo druhé výztuze (18 nebo 36 m). Po skutečném dokončení výuky lze při dalším pádu získat zásobu jednoho posunu 0,25 m na konkrétní trase. Při správném stisku se skutečně otevřou dvě další desky a pád končí na viditelném prahu u 48 m. Obyčejné zamíření do pozdější spáry už ze střechy dojede jen na 18 m. Pračka se nezrychluje, nezastavuje podle výšky a nedostává vyšší hmotnost.
- `FirstMilestone.Open(explicitPreview, stock)` odmítá ostatní režimy. `FirstMilestoneTrial` není `CampaignSlice` a nemá plán kampaně. `CampaignWalletEntry` ho odmítne i s běžnými platnými argumenty; běžné účty nečte, neplatí ani nekopíruje. První práh je místní konec zkušebního řezu, nepřipojuje konec kampaně. Stavy a skutečné pozice spár pro další UI poskytuje `Session.View` a `EntryBarrier`, `TransitionBarrier`, `ReceivingBarrier`. Renderer nemusí rozhodovat o kolizích ani vlastnictví.
- Vzorek 512 seedů (256 malých + 256 xorshift), 38 728 studených pádů přes hranice spár, staré vybavení a středy intervalů; 2 560 oprávněných průletů přes 21cm vstupní pás. První pád v žádné testované poloze nepřesáhl 36 m; nejpomalejší první dvě desky 3,24 s; oprávněný směr podle seedu vždy 48 m. Čerstvá reakce po 1,20 s při 15/24/60/144 Hz i po páru 183ms záseků. Včasný držený vstup, minutá kapsa, pozdní vstup ani opačná šipka neotevřou přechod. Přerušení před skutečným zastavením neudělí podporu. V prostoru značky se používá 1,44 s okno, ne nový zpomalený solver.

## Otevřené před nativním zapojením

Žádné nové ceny, Cr ani měření lidské délky celé kampaně. Překontrolovat v nativním řezu, že materiál R34 a posunutá spára jsou čitelné ještě před nárazem, že první dokončení a tlačítko opakovat mají odlišné stavy, a obě zrcadlené verze zkusit přes vzdálenou plochu. Nepropojit s koncovým animovaným osudem #51 ani s původním režimem volného pádu.

Tohle je jediný odzkoušený přechod. Pozdější skutečná kampaň potřebuje stejně čitelné, vzájemně různé průchody po nových milnících, nikoli univerzální ubrání hmotnosti nebo kontrolu zůstatku u výztuhy. Nejdřív nativní čitelnost na 640×480 / 1440×900 a delší hráčský test prvního postupu; až potom verze samostatného úložiště, další kapitola a nový důkaz/opakovatelnost skutečné odměny. Odhad 1–2 h k přízemí se nesmí odvodit z pouhého pádu během minut.

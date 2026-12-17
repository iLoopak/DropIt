# DropIt · ověřovací vlna Dílna / Průsvit
Základ: Wave0.9 `4cbb6f5` (12 skutečných pater), pilot ve vlastní větvi.
Zvolená zkratka: **Cr** je herní měna, není nákup za skutečné peníze.
Tato stránka popisuje původní sazbu; viz také [samostatný pilot pásem](ECONOMY-BANDS-PILOT.md).

- Po fyzickém prolomení obou lehkých úvodních desek a dokončení pádu přijde jednorázově **+8 Cr**. Jedna deska nestačí. Části nábytku v prvních dvou patrech se nepočítají.
- Pod nimi **+4 za skutečně prolomenou desku**, **+2 za zničený velký kus nábytku**. Každý typ výnosu může zaplatit nanejvýš jednou na stejné hloubce v daném pokusu. Skutečná další destrukce při opakovaném pádu se počítá. Střepy, pouhé doteky, přeskočení ani DEV režim neplatí.
- **+6 první prolomená první vyztužená deska** (index 2 nebo 3 podle seedu), **+6 první dopad na záchyt** (72 m). Záchyt sám se neprolomí a neplatí jako deska. Prémie patří profilu, ne seedu ani rekordu.
- **Průsvit za 8 Cr** je jedna volitelná položka, ne nový strom schopností. Koupením měníš pouze informace při míření: u prvních dvou vyztužených desek ukáže, jestli dráha pračky míří do spáry. Není to automatické míření ani záruka průrazu. Nemění pád, hmotnost, nábytek ani volitelné závaží +30 %.
- Účtenka vpravo po dopadu; klávesou **R** okamžitě opakuješ, A/D posuneš pračku, mezerníkem ve fázi míření ji pustíš, **P** nebo tlačítkem otevřeš [Dílnu](WORKSHOP-PILOT.md), kde lze koupit dostupnou úpravu. Při pádu se účet schová.
- Prémie i zůstatek tvoří jednu atomickou transakci po běžném dopadu. Přerušení před dopadem nic nezapíše. Opakované zpracování téhož pádu nepřidá Cr. Pilot ukládá vlastní `dropit-economy-pilot-v1.dat`, rekord běžného buildu nečte ani nepřepisuje. Neznámý formát nepřepíše. Fixture/proof/forced seed, editor a DEV nemají přístup k živému účtu.

## Spuštění na macOS
Stejný build bez argumentu nemá ekonomiku. Samostatnou .app kopii spouštěj jen v novém procesu (`open -n`):
```sh
open -n "/cesta/DropIt.app" --args -economyPilot
```
`-layoutSeed`, `-devInfiniteMass`, `-devBoard`, `-sixFloorTower` a normální důkazové argumenty kombinaci vypnou. Běžná .app stávající Wave0.9 patch neobsahuje.

Izolovaná nativní zkouška v tomtéž Unity Playeru:
```sh
"./Build/DropIt.app/Contents/MacOS/DropIt" -batchmode \
  -economyProof -screen-width 640 -screen-height 480 \
  -dropProofOut "$PWD/Logs/Economy640" -logFile "$PWD/Logs/economy640.log"
```
Hraje s paměťovým profilem. Test ukládání používá pouze dočasný účet ve složce důkazu, nikoli soubor hráče. Záměrně nekombinovat s `-dropProof`.
Čistý test v .NET: `dotnet run --project Tests/EconomyPilot.csproj -c Release`
(Trial12) nebo `-p:Trial12=false` (šestipatrový kompatibilní profil). 256 seedů a 1280 pozic pro každý profil; deterministický model, ne rozložení lidských hráčů, čas pro 100+ pater ani funkční plná kampaň.

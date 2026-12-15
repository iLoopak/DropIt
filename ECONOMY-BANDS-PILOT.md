# DropIt · odměny podle hloubky

Normální hra má 24 pater bez pilotní měny. Obě ekonomické volby používají stejnou původní 12patrovou věž: vydaný `-economyPilot` s dosavadní sazbou a odlišný `-economyBandsPilot` se sazbami podle hloubky.

| Řady od střechy | Hloubky desek | Původní deska / velký kus | Nová deska / velký kus |
| --- | --- | --- | --- |
| 1–2 | 6–12 m | úvodní prémie jednou | stejně |
| 3–5 | 18–30 m | 4 / 2 Cr | 4 / 2 Cr |
| 6–9 | 36–54 m | 4 / 2 Cr | 6 / 2 Cr |
| 10–11 | 60–66 m | 4 / 2 Cr | 9 / 3 Cr |
| 12 | 72 m | neprolomitelný záchyt | stejně |

Platí skutečně otevřená deska nebo zničený velký kus, ne úlomek, přeskočené patro ani pouhý zásah. První dvojice průrazů zůstává jednou za 8 Cr. První prolomená výztuha a první záchyt dál dají každý jednou po 6 Cr; opakovaný záchyt další prémii nepřidává. Průsvit dál stojí 8 Cr a nemění fyziku. Částka na účtence vychází ze zúčtovaných nárazů, ne z předem připravené ceníkové tabulky.

### A/B na Macu

Spouštěj jen jeden přepínač. Nový účet je vždy oddělený, nevkládá staré Cr ani odemčený Průsvit. Při kombinaci obou se neotevře žádný účet. S pevným seedem, starou věží, DEV ani v běžném editoru pilot výplaty nepřidává.

```sh
# A: původní 4 / 2
open -n "/cesta/DropIt.app" --args -economyPilot
# B: sazby podle hloubky
open -n "/cesta/DropIt.app" --args -economyBandsPilot
```

Pilot B používá `dropit-economy-bands-pilot-v2.dat` a vlastní formát. A dál používá `dropit-economy-pilot-v1.dat`. Přepnutím se nic nepřepíše. Obě varianty schválně sdílejí stejnou věž, fyziku a vzhled, nikoli účet.

### Kontrolní příklad

Po vyčerpání jednorázových bonusů. Skutečné pády na stejném seedu 42:

| Dopad | Původní sazba A | Pásmová sazba B |
| --- | ---: | ---: |
| 60 m | 40 (28 desky + 12 vybavení) | 49 (36 + 13) |
| 72 m | 40 (36 + 4) | 58 (54 + 4) |

Pásma řeší konkrétní situaci, kdy o 12 m kratší trasa dřív dávala stejně Cr jako celý průlet. Nejsou ověřený ceník pro 24 nebo 100+ pater ani doklad k cílové délce hraní. V běžném pilotu se seedy losují; řízené A/B bez zásahu do hráčova účtu se spouští samostatnou nativní zkouškou.

```sh
dotnet run --project Tests/EconomyBandsPilot.csproj -c Release
cd Game
# A, oddělený testovací účet
./Build/DropIt.app/Contents/MacOS/DropIt -batchmode -economyProof -economyPilot \
  -dropProofOut "$PWD/Logs/BandsFlat" -logFile "$PWD/Logs/BandsFlat.log"
# B, oddělený testovací účet
./Build/DropIt.app/Contents/MacOS/DropIt -batchmode -economyProof -economyBandsPilot \
  -dropProofOut "$PWD/Logs/BandsV2" -logFile "$PWD/Logs/BandsV2.log"
```

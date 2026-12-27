# Podpůrné předměty v 24 patrech

Původní závaží bylo u třetího patra. U části seedů přišlo těsně před čtvrtou
deskou a pokyn „Po sebrání stiskni E“ tam spotřeboval náboj o patro dřív.
Teď je každé závaží ve skutečném patře s nejbližší výztuhou. Sebrání, výzva
`E teď, před výztuhou` a následující deska tak souhlasí. Hmotnost stále
naroste o 30 % pouze pro příští nefinální desku. Nábytek ji nespotřebuje,
Ráz negeneruje rychlost a konečný záchyt zůstává pevný.

- Seed dává na první výztuze jedno ověřené závaží po obou snadných průrazech.
  Někdy je navíc druhé na druhé nebo třetí výztuze, v jiném pásmu X. Jde o výběr
  trasy, ne dvě dávky pro tentýž pád. Při minutí prvního můžeš stále sebrat
  druhé. Vybraný náboj je nejvýš jeden, vydrží jen v daném pokusu a nikam se
  nezapisuje.
- Kroužek je nahoře v již dosaženém pokoji, mimo desku i nábytek. Levá a pravá
  značka tvoří pásmo středu pračky (půlšířka 0,26 m). Přehled obě místa
  označuje podle **skutečného** podlaží; při zamíření ukáže, co je na trase.
  Při práci s novými assety drž stejnou vazbu mezi fyzickou rovinou průletu a
  značkou v přehledu.
- Přijímáme jen polohu, ze které by pád bez aktivace skončil na této desce,
  ale při správném E skončí níž. Platí pro celé pásmo včetně všech hran spár,
  výztuh a nárazového nábytku. Dodatečná poloha nevede na koncový záchyt.
  Nevrtáme ani neposouváme žádnou bariéru jen kvůli předmětu.
- Sbírání není náraz ani odměna, nijak nemění fyziku bez ručního použití.
  `R` vrátí stejný seed a přesné pozice. DEV nemá předměty. 12patrová věž
  včetně obou ekonomických pilotů používá dosavadní plán přesně jako předtím.
- **Baterie není zapnutá.** Oddělený typ `ActiveBattery` vyžaduje schopnost s
  příznakem `RefillActiveStock`, který dnešní hra neposkytuje. Neobjeví se
  nepoužitelná dekorace ani předstírané „nabito“. Návrh je v
  [ArtSource/Support/PendingBattery](../ArtSource/Support/PendingBattery).

## Test bez Unity

```sh
dotnet run --project Tests/SupportAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/MixedTowerAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/Physics.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/EconomyBandsPilot.csproj -c Release -p:NuGetAudit=false
```

Skutečný solver na 389 seedech: hlubší alternativa 132× (33,9 %).
U 1 563 spárovaných drah přidal správně použitý Ráz 1–8 pater, nikdy nový
záchyt na 144 m. V mřížce po 5 cm bylo možné sebrat předmět z 11–22 různých
pozic ze 121. Baseline bez použití po stejném nákladu, přesných souřadnicích
a kontaktu zůstává identická. Audit porovnává přesný průběh před prvním
upraveným nárazem, nikoli odhad nasimulovaný jiným fyzikálním modelem.

| Prodleva od zaznamenání získaného závaží | Užitečné použití |
| --- | ---: |
| 0 s | 218 / 218 |
| 0,25 s | 218 / 218 |
| 0,33 s | 218 / 218 |
| 0,50 s | 201 / 218 |

Jde o simulované stisky po reálném průletu, ne o odhad lidské úspěšnosti.
Na pomalejší reakci stále potřebujeme lidský test. Bližší značka není závazný
signál, že se hráč dostane hlouběji, když tlačítko nestiskne včas.

## Zkouška v přehrávači (po build-mac)

```sh
./Game/verify-mac.command -mixedProof
./Game/verify-mac.command -mixedProof -compactProof
./Game/verify-mac.command -mixedProof -devInfiniteMass
open -n Game/Build/DropIt.app --args -layoutSeed 1013904242
```

Ve stejném seedu míří brzká dávka na třetí desku vlevo (X=-2,70 m), hlubší na
devátou (X=-0,10 m). Dvě značky představují dvě volby před vypuštěním, ne jednu
trasu se dvěma výplatami.

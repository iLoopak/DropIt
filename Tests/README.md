# Deterministický test pádu (volitelný, bez Unity)

Z kořenové složky DropIt spusť s .NET 8 SDK:

```sh
dotnet run --project Tests/Physics.csproj -c Release -p:NuGetAudit=false
```

Test používá skutečný soubor `Game/Assets/DropIt/Runtime/Fall.cs`. Zahrnuje
střed, obě strany, přesnou hranici stolu, náhodné snímkování, extrémní
zpomalení, zapnutí a vypnutí záseku i pokus o řízení uprostřed pádu.
Dále pro oba směry odrazu kontroluje oblouk, vnější spáru za hranou závěsu,
chybný odraz mimo spáru a přesnou shodu s původním pádem při minutí desky.
Kontroluje, že restart zachová závěs a desku, nikoli místo dopadu.

Tři varianty animace třísek a nábytku kontroluj samostatně:

```sh
dotnet run --project Tests/ImpactMotion.csproj -c Release -p:NuGetAudit=false
```

Test čte rozměry skutečných Blender modelů a ověřuje, že animace nezmění
fyzikální kontakty. Ani jeden příkaz nezapíná grafiku. Pro nativní kontrolu
viz `Game/verify-mac.command`.

Nadzemní generátor kontroluje 15 skutečně odlišných kombinací,
nedávná opakování, dosažitelnou spáru, průrazy i záchyty a pevnou
spodní mez v režimu DEV. Pro izolovaný test uložení osobáku:

```sh
dotnet run --project Tests/Record.csproj -c Release -p:NuGetAudit=false
```

Nezávislý hromadný audit nadzemních receptů a syntetických dlouhých stohů bez Unity:

```sh
dotnet run --project Tests/TowerRouteAudit.csproj -c Release -p:NuGetAudit=false
```

Delší stohy v tomto testu nemají grafiku ani vydané místnosti. Ověřují výpočet,
kapacitu zásahů, reset, mez DEV, obě úvodní desky a průchod skutečnou trasou.


`Physics.csproj` navíc testuje závaží: opakování, dočasný náboj,
okraje sběrného pásu, stejnou fyziku bez aktivace nebo mimo závaží,
spotřebu na obyčejné, slabé i vyztužené desce a ochranu dna.
Samostatný Unity test této varianty: `./Game/verify-mac.command -sixFloorTower -pickupProof`.

Wave 0.9 přidává dva nezávislé audity:

```sh
dotnet run --project Tests/UpperTowerAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/RubbleProof.csproj -c Release -- "$PWD"
```

První porovná dvanáctipatrový recept, ráz a datovou kapacitu 108 pater.
Druhý kontroluje skutečné rozměry úlomků a identické fyzikální kontakty
s animací i bez ní. Nativní test kombinuje obojí; viz `README.md`.


Smíšený 24patrový řez a skutečný bytový kit mají vlastní audity:

```sh
dotnet run --project Tests/MixedTowerAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/ApartmentAudit.csproj -c Release -p:NuGetAudit=false -- "$PWD"
```

Definice profilu, syntetický test 108 a nativní příkazy jsou v [MixedTower.md](MixedTower.md).

## Dvě sazby ve skutečném 24patrovém řezu

```sh
dotnet run --project Tests/MixedEconomyPilot.csproj -c Release -p:NuGetAudit=false
```

Ověří, že opakování, Dílna ani vyúčtování nemění dráhu pádu, a že fungují i
třímístné a liché částky bez čtení starého profilu. Přehrávač, vstupy a
příkazy pro A/B jsou v [ECONOMY-MIXED24-PILOT.md](../ECONOMY-MIXED24-PILOT.md).

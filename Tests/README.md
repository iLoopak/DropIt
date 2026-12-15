# Deterministický test pádu (volitelný, bez Unity)

Z kořenové složky DropIt spusť s .NET 8 SDK:

```sh
dotnet run --project Tests/Physics.csproj -c Release -p:NuGetAudit=false
```

Test používá skutečný soubor `Game/Assets/DropIt/Runtime/Fall.cs`. Zahrnuje
střed, obě strany, přesnou hranici stolu, náhodné snímkování, extrémní
zpomalení, zapnutí a vypnutí záseku i pokus o řízení uprostřed pádu.
Nejde o grafický test. Pro nativní kontrolu viz `Game/verify-mac.command`.

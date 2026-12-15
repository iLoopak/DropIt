# Vodič pračky · stálá zásuvka, výtvarná vrstva

Černá šňůra je při míření krátká. Při shozu se odjistí pouze samostatný
nosný jezdec; vidlice zůstává nahoře v zásuvce, zatímco vodič plynule
přibývá až dolů k pračce. Nad střechou ani u dna nevznikají nová kování,
živé vodiče, jiskry ani kolidery. Při Retry / novém rozložení se šňůra vrátí
ke krátké startovní pozici. `F1` i `-reducedMotion` uberou boční vlnění,
ale nemění stálé uchycení ani průběh pádu.

## Neřeže geometrii

Otvor si vodič nepůjčuje z dekorace ani cíle bočního pohybu. Použije původní
`Impact.X` skutečně otevřené desky, až po jejím viditelném rozevření, a vede
vodič po obou stranách tloušťky daného prvku. Při neověřené / zavřené desce
zůstává horní úsek před překážkou. Pod ní se nic nekreslí, dokud není skutečný
průchod. Stejná logika funguje při testovaném bočním impulsu.

Průběh po výšce se počítá od pevné zásuvky. Mesh obsahuje jen oříznutý souvislý
úsek v pásmu kamery, s okrajem mimo obraz. U hlubokého pádu tedy nevzniká celá
lano-věž plná rendererů: geometrie používá jeden opakovaně využívaný objekt
s pevným stropem 128 prstenců. Choreografie bubnu je nezávislá; opt-in stav
„BUBEN DOBÍHÁ“ už netvrdí, že byl kabel odpojen.

## Zadní průchodka

Vývod je na skutečné zadní stěně `Washer_Body` (lokální +Z, konec modelu
0,790 m), nikoli na pravém boku. Závěrečný oblouk má vlastní horní vedení nad
obálkou skutečně natočeného pláště a pak pokračuje za jeho zadní plochou.
Průchodka je připojená k témuž výtvarnému rámci jako skříň i při krátkém
kývnutí bubnu. Černý vodič je okludovaný skutečnou skříní: nepoužívá vždy
viditelnou vrstvu, stencil ani zásah do kamery. Jen vlastní úchyt se dotýká
modelu; zbytek včetně poloměru vodiče je od pláště oddělený.

## Ověření

```sh
dotnet run --project Tests/PowerCordAudit.csproj -c Release -p:NuGetAudit=false
./Game/verify-mac.command -mixedProof
./Game/verify-mac.command -mixedProof -compactProof -noShake -noFreeze
./Game/Build/DropIt.app/Contents/MacOS/DropIt -batchmode -sideImpulseProof
./Game/verify-mac.command -spinVisualProof
```

C# audit A/B na stejných skutečných pozicích: **204 Mixed24 pádů**, z toho 4
s funkčním levým/pravým impulsem, 40 starších/odrazových a 156 aktivních
vizuálně natočených snímků bubnu. Závěs ověřen vůči rozšířené 3D obálce
autorovaného pláště: nejmenší odstup povrchu u zadního konce **0,120 m**.
Původní boční trasa procházela konzervativní obálkou ve 3 491 vzorcích při
15. patře a 132 vzorcích během bočního pohybu. Nová ani jednou v testovaných
drahách. Z 147 521 vzorků bylo 146 831 plně připojeno až k pračce, 690 mělo
bezpečný viditelný horní úsek, ani jeden se neschoval celý; 244 z 244 dopadů
zůstalo spojených. Testovaný špičkový rozsah 29 viditelných prstenců.

Umělé dvě různé díry, záměrně nedostupný otvor a 121 umělých desek pro dlouhé
okno nemění hratelný rozsah. Nativní důkaz připravuje čelní záběr u skutečného
patra 15 na stejném seedu, čelní záběr během levého bočního impulsu a test
skříně při otočení bubnu. Starší již vyrobený build se zadním kabelem
nezaměňuj; do proběhnutí těchto zkoušek je toto jen ověření dat/geometrie.

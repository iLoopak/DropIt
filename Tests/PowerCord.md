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

## Ověření

```sh
dotnet run --project Tests/PowerCordAudit.csproj -c Release -p:NuGetAudit=false
./Game/verify-mac.command -mixedProof
./Game/verify-mac.command -mixedProof -compactProof -noShake -noFreeze
./Game/verify-mac.command -sideImpulseProof
./Game/verify-mac.command -spinVisualProof
```

C# audit: **196 skutečných Mixed24 pádů** (4 s levým/pravým impulsem),
40 starších/odrazových, umělé dvě různé díry, záměrně nedostupný otvor a
121 umělých desek pro dlouhé okno. 138 381 vzorků mělo viditelný průběh až
k pračce, maximum 28 viditelných prstenců. Proti zavřené desce byl testovaný
horní úsek zachován a spodní správně schován. 121 desek je zátěžová geometrie,
nikoli zvětšení hratelného rozsahu ani slib pro neověřené budoucí typy zdí.

# Cílený odraz: hledání druhého dopadu

V běžné kampani **K** si po otevření 12 skutečných stropů a získání Průsvitu otevři **P → 6**. Patka stojí **22 Cr**. Koupě a nasazení jsou dvě různé akce; patka zabírá běžný slot místo Bočního impulsu, Pevného bodu nebo Vnějšího letu.

- První použití se nabije dvěma skutečně proraženými stropy. Na odkryté výztuze s dostatkem místa se objeví **← / →** (funguje i kliknutí). Štítky ukazují, zda by druhý zásah šel do spáry, desky nebo podpěry. Nic neříkají o výsledné hloubce běhu.
- Šipka předem sklopí patku k jedné straně. Před dotykem se pračka nikam neposune. Bez šipky vše pokračuje jako před koupí. Při dotyku neporušené desky patka vrátí část dopadové energie do oblouku a přesune pračku až o 1,2 m. Desku musí skříň znovu trefit, tentokrát pomaleji a na jiném místě.
- Na horním okraji oblouku zůstane minimálně 0,14 m pro skříň; odraz se nenabízí u obsazených podest, zavřených geologických uzávěrů nebo finále. V už přerušené stopě nehrozí dvojí zaplacení: první dotyk patky není otevřený strop. Druhá pružina se dobije až po devíti dalších proražených stropech. Nejvýše dva odrazy za pád.
- Při zopakování stejného pádu se neproplatí dříve otevřená patra ani stejný nábytek. Nákup nepřidává měnu. Staré uložené výbavy si zachovají svůj původní jednoznakový zápis; další bit se zapisuje až při opravdu koupené patce.

### Příklad: věž 41, stejné šipky, jiný výsledek

Při startu z prostřední stopy a odrazu doleva skončí pračka ve 183. patře místo 78. Odraz doleva ze stopy −1,2 m ji na stejném stropě pošle na podpěru: zakončí pád už ve 3. patře místo 183. Skutečná patka se v obou případech opřela ve 4,0713 s; skříň znovu udeřila v 7,2378 s při 4,7497 m/s namísto původních 8,0 m/s. Nejde o přeskakování pater.

### Reprodukce

Z kořene repozitáře (.NET 8):

```sh
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- pad 128 ./pad-evidence
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- pad-pace 64 ./pad-evidence/pace.tsv
```

Herní věže i peníze vznikají v normální kampani (volba K → hráčský účet → Dílna → nasazení → uvolnění → ruční vstup → skutečná účtenka). První sada porovnává pět stejných startovních stop na každé věži a směry, které na nich opravdu šlo aktivovat, nikoliv jen úspěšné pokusy: z 1 206 párových pádů mělo 360 hlubší dopad, 625 kratší a 221 stejný. Na 640 párech bylo nenasazené vybavení a nasazená neaktivovaná patka shodné. Potvrzeno 1 680 fyzických oblouků (včetně dalších kontrol), 3 360 popisků a 256 identických opakování bez nového příjmu. Nejkratší naměřená doba mezi čitelnou nabídkou a opřením patky byla 0,860 sekundy.

Druhá sada začíná prázdným účtem, nebere si certifikovanou stopu a nechá hráče znovu použít dříve projetou trasu. Obě větve mají stejnou nákupní strategii, jedna odraz odmítne a druhá se řídí místním materiálem. Všech 64 párů došlo k fyzickému Jádru; medián činil 41,62 / 40,03 minuty (simulace, nikoli odehraný čas člověka). Všech 128 opakování Jádra vrátilo +0 Cr.

Nativní Unity Player nebyl k dispozici. Runtime se zkompiloval proti referencím Unity; model trasy a správa výbavy jsou ověřené, skutečný obraz, prst na fyzickém displeji a pocit z ovládání nikoli. Vizuální důkazy jsou označené technické rekonstrukce z těchto dat a z herního FBX.

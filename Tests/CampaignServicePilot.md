# Servisní klapka · uzavřený pokus v kampani

Nespojovat s veřejnou cenou ani s balancem celé hry. Zkouška v dílně a placený pilot jsou dvě různé věci. Nákup je v odděleném pravém záhlaví pilotní dílny, nikoli jedním z padesáti uzlů; zkouška zůstává samostatná.

- Pouze kombinace `-campaignSlice -campaignWalletPilot -campaignServicePilot` v release desktop buildu. Žádné prostředí jiného konta se nedoplňuje ani nekopíruje. Konflikty s Rázem, Core51, ručním seedem a diagnostikou neotevřou běžnou peněženku jako náhradu.
- Pilot použije nezměněný skutečný seed 42, otisk `59c6841ad01869c5`. Jedna kapsa kolem X −2,40 ±0,18 m; S jen zarovná nad dráhu a hráč sám pustí. Výztuha se nepřimalovává jako kolize, žádná skrytá stopka pod ní. V tomto účtu nelze náhodně přerolovat.
- Vlastnictví se zapisuje jednorázově za testovacích 8 Cr po skutečném výsledku. Nový účet se jmenuje `dropit-campaign-service-closed-v1`. Žádný import. Příjem ze stejné trasy: první normální 18 m +8 podle kampaně, po nákupu první asistovaný dojezd 120 m +12, opakování +0. Konkrétní cena nepředpovídá rozumnou cenu po nasazení.
- Na nárazu do skutečné R34 výztuhy začíná okno 1,44 s. Nové E uvolní klapku jednou v pokusu. Pozdní, držené nebo žádné E nechá původních 18 m. Obnovení pádu z klidu na stejném X, Y a čase; skutečný záznam neúspěšného nárazu zůstává, stejně jako skutečné pozdější zásahy.
- V auditu 257 původních seedů našlo hrubé hledání 36cm kapsu s přirozeným výsledkem 120 m u 167 seedů. U 90 taková kapsa na vzorkované mřížce nebyla. Seed 41 na X −0,480 by dal 354 m, nikoli malý posun. Proto není součástí tohoto pilotu. Žádné plošné odemykání dalších skillů.

## Smlouva pro dílnu

`EconomyFlow.ServiceOffer`: `Available`, `Owned`, `CanBuy`, `Cost`. Mimo vymezený pilot (včetně účetních chyb) je nabídka nedostupná, neukazuje cenu. `EconomyFlow.BuyService()` vrací `EconomyPurchase`. Vyžaduje validní skutečný úvod, dostatek testovacích Cr a žádný běžící pokus. Samostatná nácviková volba žádnou z těchto metod nepotřebuje. B nebo první klik pouze zobrazí aktuální potvrzení; až nový Enter nebo klik na „Potvrdit“ požádá účet o nákup. Odchod, jiná akce, změna ceny nebo revize účtu zneplatní původní potvrzení.

## Kontroly

```sh
dotnet run -c Release --project Tests/CampaignServicePilotAudit.csproj
```

Ověřeno proti skutečnému modelu pádu v .NET, včetně bodů na hranicích spár/nosníků/vybavení, CAS souběhu peněženek, vypnutí, vynechání, přerušení fokusu, restartu a opakování. Před nasazením:
1. Spusť samostatný testovací desktop účet: zkontroluj default bez příznaku, potom +8/−8, znovu spusť a ověř vlastnictví. Stávající V1/Ráz/Core51 se nemění.
2. S → mezerník. Jednou výzvu ignoruj, jednou čerstvé E. Po kontaktu správně 18/120 m; otvor, úlomky a kabel kontinuální, okno čitelné i na dálku. ESC/odchod nevyrobí rozpracovanou účtenku.
3. Zopakuj přesně stejnou trasu. Účtenka 0 Cr, klapka k dispozici jen jednou v pokusu. Zkus zásah mimo vymezený pruh, zamčený režim a normální levný Průsvit.

Omezení: statická syntaxe C# a offline model nejsou nativní obraz/vstup. Unity ani lokální Mac se kvůli této změně nespouštěly.

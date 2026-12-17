# Dvoufázové finále: oddělený playtest v1

Toto je **volitelný technický playtest**, ne výchozí režim, finální ekonomika
ani ceník celé hry. Je postavený nad skutečnou kampaní s 381 průraznými
podlažími. Běžných 24 pater, běžná výprava či existující peněženka bez
přepínače, režim náhledu bez peněženky, obě bezplatné lekce a DEV se nemění.

## Spuštění a oddělený postup

Použij jen explicitně určený playtestový build. První příkaz **výslovně**
povoluje jednorázově zkopírovat platná herní Cr a dosavadní odemčení
Průsvitu do nové zkušební větve; původní soubor se tím nikdy nepřepisuje.
Pokud původní účet skutečně ještě neexistuje, větví začínáš s 0 Cr a hra
to řekne. Není to migrace ani průběžné propojení obou postupů.

```sh
open -n "/cesta/k/DropIt-Core51Playtest.app" --args -campaignSlice -campaignWalletPilot -campaignCore51Pilot -campaignCore51CopyV1 -campaignRazPractice -campaignWorkshopPractice
```

Po prvním potvrzeném spuštění stačí oba běžné přepínače kampaně a
`-campaignCore51Pilot`. Naopak vypuštění `-campaignCore51Pilot` vrátí
původní režim se starým účtem. Větev zkoušky je trvale *oddělená*: příjmy
z playtestu nejdou do originálu, změny originálu se po první kopii nikdy
nepromítají zpět. Ani opakované uvedení `-campaignCore51CopyV1` nevrátí
vývojový účet do počátečního stavu. Start s novým pilotním přepínačem bez
potvrzení aktivaci nezačne; v rozhraní pouze říká, jak povolit zkušební kopii.
Uživatelský reset tu není.

Přidaný ceník je transparentní, verzovaný zdrojový asset `PublicPlaytest-v1.txt`,
vydání `playtest-1`, kompatibilní s fyzikální revizí kampaně 2. Cena tajného
dílu je v této zkoušce **48 herních Cr**. Karta říká, že cena je pouze pro
playtest. Cena se nenabízí před prvním skutečným dosažením jejího
požadavku; žádné kroky finále nejsou vyzrazeny při startu. Nečte se z příkazu,
z internetu ani z privátního QA configu. Chybějící či chybná verze ceníku
nevytvoří účet ani koupitelný díl. Změnu verze/ceníku nelze vydat záměnou
větve bez rozhodnutí, zda stávající konta zachovat nebo převést.

## Účet a audit

- Vlastní namespace `dropit-campaign-core51-pilot-v2/ledger.dat`, formát
  `DROPIT-CORE51-PLAYTEST-2.V1`. Privátní scénář s dočasnou složkou a jeho
  vlastním formátem je jiný režim; kombinace pilotů se odmítne.
- Pouze přirozeně dosažené události v normálním standalonu, žádné testovací
  šeky, přímé zapsání odměny, pose/rewind, debug, nucený seed nebo fake hit.
  Validní V2 se čte dřív než V1, bez opakované kopie. Nečitelný, se špatným
  kontrolním součtem nebo přesměrovaný soubor není „neexistující účet“. Stav i účet
  drží jeden atomický zápis stávajícího store, včetně účtenky/nákupu.
- Dva svědci používají skutečnou fyziku, stejné seedy a žádné doplněné
  peníze. Původní dormant opt-in má svůj nezávislý nativní PASS; toto
  veřejné zapojení potřebuje vlastní ověření dříve, než se doručí aplikace.

```sh
dotnet run --project Tests/Core51PublicPilotAudit.csproj -c Release -p:NuGetAudit=false
```

Předběžná dvojitá kontrola dostupnosti na 128 dalších seedech (pět pevných
svislých os na seed, skutečné kontakty): 128 reálných tras až k jádru,
po započtení 8 Cr za dříve koupený Průsvit 116–127 Cr. Cena 48 nikoho z
těchto **již došlých** nezastaví. To neověřuje, že hráč správnou osu najde,
nepředpovídá čas kampaně a není doporučením finální ceny. Zkouška má
prověřit srozumitelný návrat do Dílny a druhý průchod, ne motivovat farmení.

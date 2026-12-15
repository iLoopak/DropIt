# Vodič pračky · výtvarná vrstva

Oranžová a bílá stopa podle historie letu zmizela. Oddělený nosný jezdec
stále drží pračku pod lištou; tmavý ohebný vodič jde z průchodky na boku
pračky do zásuvky u jezdce. Při shozu se vyvlékne stylizovaná vidlice,
nosný jezdec se stáhne a prázdná zásuvka zůstane nahoře. Vidlice si drží
krátký odstup a po dopadu se položí vedle pláště. Nejde o napodobení
skutečného elektrického zařízení a nic v dráze není collider.

## Otvory v deskách

Vodič má nejvýš 2,48 m (běžně okolo 2,28 m), žádná z jeho částí se netvoří
z historie pohybu jako nekonečná stopa. Z běžící simulace čte jen polohu
pračky, skutečné kontakty a časy otevřených desek. Teprve po
ukončení prvního vizuálního průrazu vloží body na obě strany tloušťky
desky do mezery se středem z neměněného kontaktu. Slabá spára sama o sobě
nestačí. Koncovku plynule přitahuje ke skutečnému otvoru, ne k nové poloze pračky.
U zavřené desky drží celou koncovku na straně pračky; pokud se krátká smyčka
nevejde, schová konec i vodič, místo aby je protáhl skrz stěnu. Žádné jiskry
ani záblesky. `F1` i `-reducedMotion` vypínají jemné boční vlnění, pohyb kování zůstává jednoduchý.
Opakování i nové rozložení vždy znovu ukážou zapojenou vidlici, bez staré stopy.

Vodič nepřidává nový zásah, simulaci, měnu, časový limit, odezvu motoru,
sílu ani změnu polohy pračky. Výtvarný rozběh bubnu může běžet stejným
časem, ale engine z kabelu nebo motoru neodvozuje fyziku. Části se vytvoří
jednou a trubice vyměňuje body; v průletu se nevytvářejí nové objekty.

## Kontrola

```sh
dotnet run --project Tests/PowerCordAudit.csproj -c Release -p:NuGetAudit=false
./Game/verify-mac.command -mixedProof
./Game/verify-mac.command -mixedProof -compactProof -noShake -noFreeze
```

Audit dat: 192 skutečných 24patrových pádů a 40 starších/odrazových.
132 038 bezpečných zobrazených vzorků, 151 krátkých smyček místo rizikové
trasy, dva bezpečně schované extrémní vzorky. Modelová příčná změna přes dvě
různě posunuté desky ověřila obě hrany každé díry. Tentýž test s uzavřenou
deskou průchod zablokoval; příliš dlouhý zdroj se nevykreslil přes dvě patra.
Rozsah je skutečný test těchto drah, nikoli slib, že budoucí jiná trasa
nebo nové překážky nikdy nekolidují.

Na společném, podepsaném macOS buildu s rozběhem bubnu a novou panoramou
prošel skutečný Mixed24 při 1440 × 900 a 640 × 480. Testovaný pád po skutečné
středové trase do záchytu na 144 m ukázal zapojení, vytažení, omezený volný
vodič i znovuzapojení po Retry a novém rozložení. Ve 2 561 viditelných
kontrolách přirozeného pádu nebylo nutné vodič schovat. Boční vychýlení je
zatím pokryté samostatnou geometrickou zkouškou, není součástí tohoto buildu.

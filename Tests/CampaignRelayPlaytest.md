# Štafeta: úzká zkouška skutečné kampaně

Toto není změna výchozí hry ani migrace uloženého postupu. Bez přepínačů se stále skládá Mixed24. Samotné `-campaignSlice` zachovává původní geometrii včetně možnosti projet v jedné přímce. Nepřepínat běžné hráče na tuto větev pouze na základě výsledků simulace.

## Co ověřit v hráči

Použít nový **izolovaný** projekt a oddělený testovací profil. Nepřepisovat dostupný hratelný build, neotevírat aktivní editor ani uživatelovu běžící hru. V kořeni této pracovní kopie:

```sh
/bin/bash Game/build-mac.command BuildCampaignDecor
open -n Game/Build/DropIt.app --args -campaignSlice -campaignRelayPilot -campaignArtPilot
```

První dva přepínače jsou nutné. Třetí je jen pro výtvarnou sadu Decor. Použít desktopový release, nikoli Editor, development build ani batch. Kombinace s jiným účtem, náhledem, důkazem, testovacím seedem, vývojářskou hmotností nebo importem se má **odmítnout před otevřením běžného účtu**. Příklad záporné kontroly: `-campaignSlice -campaignRelayPilot -campaignWalletPilot`. Neodstranit žádná uživatelská data.

1. Na prázdném účtu zavřít úvod. Tato klávesa ještě nesmí pustit pračku. **Mezerník** ze středu otevře dva skutečné stropy, zastaví na 18 m a získá první impuls. Úvodních 8 Cr je jednorázových; případný příjem za poprvé rozbitý nábytek je zvlášť.
2. V **P** ověřit mapu 50 dílů, první **Enter** jen připne Průsvit, druhý ho skutečně koupí za stávajících 8 Cr. **P** zavře Dílnu. Průsvit přidává nápovědu, o pohybu nerozhoduje. Zkusit i hru bez něj.
3. **S** zarovná nad kroužek. **Mezerník** pustí pračku. Teprve na výzvu po sebrání stisknout vyznačenou šipku. V počátečním seedu 41 jde o šipku vlevo. Správný průlet končí v 54 m a otevře druhý impuls; bez stisknutí nebo při opačné šipce 36 m. Ověřit i myš a A/D.
4. **R** opakuje od střechy ručně. **T** letí rovněž ze střechy, ale zopakuje pouze zapamatované úspěšné pohyby na přesných fyzikálních krocích. Před novou volbou vrátí řízení. Po prvním úspěchu T bez další volby skončí ve stejných 54 m za 0 Cr. Šipka předčasně převezme řízení, ale držená šipka nesmí spotřebovat nový impuls.
5. Na rozcestí mají obě šipky skutečnou spáru. Dobití se slibuje jen tam, kde jedna větev zasáhne skutečný předmět. Platí jen pro tento pád. Trvalou kapacitu určuje počet již fyzicky proražených překážek potvrzený účtenkou, ne počet pokusů. Po změně rozložení nebo restartu kapacita a nákupy zůstanou, paměť T nikoliv.
6. Zkontrolovat 498×366, 640×480, 1440×900, `-reducedMotion`, `-noShake`, F2, přepnutí okna při výzvě i vzdálenou odezvu. Kroužek a výztuhy mají odpovídat skutečnému místu včetně posunu spár; výzva, klávesa, směr, účtenka a spodní tlačítka se nesmějí překrývat. Ztráta fokusu nesmí vyčerpat čas ani nakoupit díl. Změřit nejkratší dobu od **viditelného snímku** po přijatou šipku. Cíl je pohodlně přes 1,20 s.
7. První skutečný zásah zakřiveného jádra pouze zpřístupní díl 51. Až po nákupu a nasazení (**P**, **K**, **Enter**) může druhý skutečný zásah spustit finále. T nikdy neprovede poslední impuls za hráče. Ověřit i nedostupný soubor/kolizi dvou relací bez zápisu jinam.

## Izolace a měření

Samostatné schéma `DROPIT-RELAY-1` v `dropit-campaign-relay-v1/ledger.dat`. Žádný import, export či souběžná platba do V1, Rázu, Servisu nebo jiného účtu 51. Cena 51 je z existujícího zdroje pro playtest, ne nový produkční ceník. Pohybující se trasa je způsobilá k platbě až po přehrání přijatých impulsů na čisté simulaci a shodě celého záznamu kontaktů. Staré pravidlo konstantního X se pro staré účty nemění. Žádné rekordy ani úspěchy.

```sh
dotnet run -c Release --project Tests/CampaignRelayAudit.csproj -- --holdout
dotnet run -c Release --project Tests/CampaignRelayAccountAudit.csproj -- --holdout
dotnet run -c Release --project Tests/FirstMilestoneStockParityAudit.csproj
```

- Původní přímý pád: 145/256 na přízemí, 51/256 na jádro. Nová geometrie na jiné sadě 512 seedů: 32 006 startů včetně hran a intervalů, všechny do 36 m. První dvě desky do 3,177 s modelové fyziky. Při plné kapacitě 5 120 průletů k jádru, po 1 024 chybných a vynechaných akcích. Šířka sběru 21 cm, okno 1,55 s.
- Dalších 512 seedů od nulového účtu, 39 346 účtenek v kampaních. 1 024 přesných opakování a 5 241 vynechaných nových voleb při T bez jediného dalšího Cr. 1 223 dobití zásahem. 512 výher po druhém zásahu. Vedle toho 32 párových kontrol totožnosti přehrání při změně snímkové frekvence a F2.
- S vždy využitým T dovolují předpoklady simulace při 25% pravděpodobnosti minutí nové výzvy medián 161–174 minut **letu**, bez chyb 126–133. Nejde o délku hry člověka. Víc než dva tisíce automaticky opakovaných pohybů jsou rizikem pro tempo, ne důkazem zábavnosti. Neřešit to dalším čekáním ani skokovým zvýšením hmotnosti.

## Varianta B: rychlý návrat

V A (`777daa0`) i B krátké **T** zopakuje zvládnutou trasu v původním tempu. V B **držet T**: až po prvních dvou stropech se známý průlet rozběhne 2×. Pustit T vrací běžnou rychlost. Šipka kdykoli přebírá řízení. Po přepnutí okna je ke zrychlení třeba T pustit a znovu stisknout. **R** je pořád ruční.

Ověřit, že nápis **PŘIPRAV SE!** předchází první nové volbě při běžné rychlosti nejméně o 1,55 s. Dalších plných 1,55 s na samotnou šipku se počítá až po sebrání. Ani trvale držené T nesmí rozhodnout novou nebo poslední zatáčku. Při fyzickém testu porovnat s A čas do výzvy, přesnost a čitelnost zejména po šestatřicátém impulzu. Použít oddělené čisté testovací profily, obě verze úmyslně používají tentýž zkušební formát.

```sh
dotnet run -c Release --project Tests/CampaignRelayAccountAudit.csproj -- --tempo --holdout
```

512 dalších párů kampaní, 38 891 párů pádů: shodných 6 801 773 kontaktů, shodné účty a obě finále, 5 335 vynechaných výzev na známé trase za 0 Cr. Nejméně 2,067 s od konce zrychlení k ruční výzvě při 15/24/60/144 Hz. Jakmile hráč zvládl alespoň polovinu zatáček, u 19 150 návratů klesla doba od střechy k první ruční výzvě nejméně o 47,1 % (medián 48,3 %, požadavek 35 %). Medián samotné doby letu přes čtyři modelové strategie klesl ze 136,4 na 75,3 minuty. Neměříme lidskou herní dobu ani nedokládáme splnění cílové délky kampaně. Chybějící smysluplná rozhodnutí nenahrazovat delšími prostoji.

## Před případným převodem na výchozí kampaň

Změřit opakovanou a aktivní část zvlášť, zkontrolovat s lidmi srozumitelnost S/R/T a dobrovolných tras. Pro boční pohyb znovu ověřit volitelné výtvarné sady rozbíjení, které dosud předpokládají konstantní X. Zkontrolovat vývoj skutečných cen a užití schopností. Pro starou peněženku připravit výslovný plán přechodu: z hloubky starého přímého průletu nelze odvodit zvládnutou štafetu. Teprve po těchto kontrolách lze rozhodnout o výchozí trase pro nové hráče.

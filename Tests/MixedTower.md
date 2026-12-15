# Smíšená 24patrová věž

Dvě délky mají rozdílný účel: **Mixed24** je hratelný nadzemní řez do 144 m; **Capacity108** zůstává test dat a pádu bez modelů v Unity. Jde o první větší nadzemní výsek, ne celou kampaň nebo nové přízemí. Další bloky přidávej podle čitelnosti a tempa, ne kopírováním dnešní věže do 100 pater.

## Složení

- 6–7 kanceláří a 5–6 hotelových pater mají společný rozpočet 12. Hotel a kanceláře si podle seedu vymění horní a spodní blok. V kancelářích se mění pozice zasedačky, směr mezi pracovním boxem a kanceláří, nárazový psací stůl a zázemí.
- Rezidence má 4–5 pater: 3–4 obýváky ze sedmi sdílených modelů a společenský salonek. Moduly bytu včetně okna a gauče se sestavují do tří bezpečných kompozic, ne jako tři kopie FBX. U hotelové postele a konzole se střídají dvě skutečné sestavy `A/B`. Nábytek na pozadí nemá hitbox ani odměnu.
- 4–5 pater jednání, restaurace a jejich provozu, dvě provozní místnosti a poslední pevný záchyt uzavírají 24. Rozložení používá skutečné modely z jedenácti typů místností. Architektura používá původních 12×5,35 m a výšku podlaží 6 m.
- Další layout odmítne poslední čtyři profily průrazu a stejné bezprostřední pořadí typů pater. Opakování nemění seed, svislici ani rozmístění, jen obrací kosmetiku fragmentů. `-shortTower` zachovává dřívější dvanáctipatrové seedy; `-sixFloorTower` funguje beze změny. Bez ověřeného bytu se zůstane u dostupného krátkého receptu.
- Ekonomický pilot se záměrně drží na 12 patrech. Nový výsek nemění měnu, ceny, odměny, upgrade strom ani chování profilu pilotu.

## Rozhodnutí, ne jen délka

Po dvou snadných deskách následují čtyři brány přibližně na 3.–4., 8.–10., 14.–16. a 20.–22. desce. Každá zavře jednu zatím průchozí svislici. Za letu stále neřídíš. Silný úsek první brány má odpor 33, nad energií při rychlostním limitu. Ráz jej může na jednu desku snížit, ale nikdy nemění koncový záchyt (odpor 48). Mezi pozdějšími branami se mění pokoje, nábytek a výztuhy; pro úplně první dosažení 144 m v tomto testu **není povinný upgrade**. Až budou připravené boční impulsy a přeskočení mezi věžemi, vyžadují nový audit dosažitelných cest, nepřebírají certifikát svislého pádu.

Průřez ukazuje každou skutečnou výztužnou vrstvu, nadpisy mezi sekcemi a skutečný záchyt, ne 24 drobných řádků. Za letu zůstává patro a aktuální část věže. Osobák se odvozuje od fyzické polohy pračky vzhledem k závěsu. Deska se nevezme za otevřenou z toho, že pokoj zmizel z kamery.

## Počty a svět

`UpperPoolDemand` před uvolněním vypočítá per-typové maximum skutečně současných místností, nikoli součet všech pater. `StreamedCutaway` drží sedm strukturálních kotev v prstenci; čtyři nad následujícím povrchem a dvě pod ním. O jednu delší stopu nad pračkou potřebují úlomky, které zvládnou prolétnout dvěma dírami. Neaktivní záloha sdílí stejné instance. Je ohraničená na 23 shellů a 10 nárazových prvků napříč novými rozloženími; audit naměřil 22 a 6. Výztuha, slabé pásy, štěpiny a desky se recyklují spolu s kotvou; prostory a nárazové prvky jsou oddělené zásoby. Ve 24 patrech tak není 24 kopií místnosti s jejími deskami. Fyzika a suť používají původní absolutní index a výšku, ani rámová prodleva mezi více dopady je nesplete.

Velikost oken závisí na záběru a době průletu suti, ne na počtu dokončených podlaží. Při novém pokusu klíč okna zneplatní staré vazby, vyčistí všechny díry, nábytek a povrchový stav. Posunutí hran viditelnosti pouze přiděluje již zahřáté instance. Výkon mimo tento notebook, extrémně malá rozlišení a návrat o více pater nahoru nejsou tímto testem pokryté.

## Důkazy

```sh
dotnet run --project Tests/MixedTowerAudit.csproj -c Release -p:NuGetAudit=false
dotnet run --project Tests/ApartmentAudit.csproj -c Release -p:NuGetAudit=false -- "$PWD"
./Game/build-mac.command
./Game/verify-mac.command -mixedProof
./Game/verify-mac.command -mixedProof -compactProof
./Game/verify-mac.command -mixedProof -devInfiniteMass
./Game/verify-mac.command -mixedProof -noShake -noFreeze
```

Audit .NET: 4 099 seedů, 2 823 skutečných pořadí typů, 3 074 různých pětiosých profilů, 52 352 seskoků pro kontrolu solveru. Všechny seedy prošly bez upgradu na jedné z pěti svislic až k pevnému záchytu. Na 259 seedech aktivace prvního rázu na správném místě přidala 4–7 pater proti stejnému startu. 13 střídání nativního náhledu po pádu, čistý retry po vícenásobném přesunu okna a zátěž renderingového poolu se kontrolují ve skutečné hře příkazem `-mixedProof`. Úspěch Unity se oznamuje samostatně, až když projde build, import a testy; model z Blenderu nebo průchod čistým solverem je nenahrazuje.


Nativní ověření na Apple M2 v Unity 6000.3.29f1: standardní a kompaktní snímky
1440 × 900 / 640 × 480, DEV, bez záseku a otřesů, kompaktní Trial12 i izolovaný
test ekonomiky prošly. V každém normálním běhu se kontroluje 15 startů,
6 opakování s prodlevou a opětovné použití 7 kotev. V sérii skutečných scén
bylo nejvýš 20 prostorových a 6 nárazových prefabů v zahřáté zásobě, žádný
nevznikl za letu. V obrazcích průletu jsou vidět nejméně tři skutečná
obytná patra; Unity import ověřil všechny tři sestavy, sedm pivotů, souběh
bez koliderů a bezpečné alternativní pozice hotelu. Není to lidský playtest
a nebyl měřen výkon na Windows.

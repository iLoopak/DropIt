# Výhoz 10 · Přeskok hrany

## Zahraj si dvě skutečné možnosti

V Unity 6000.3.29f1 otevři `Game`, scénu `Assets/DropIt/Scenes/Wave0.unity` a normální dlouhou kampaň **K**. Projdi příslušný úsek a odemkni Průsvit, poté v Dílně **P → 5** kup a nasaď **Výhoz** (18 Cr, nezměněno). Začni ze střechy. Ve skutečném servisním otvoru vyber **← Svah** a pusť klávesu. Nové okno se otevře až na dalším úseku akvaduktu:

- **← Přeskok** (nebo klik na stejné tlačítko): pračka nejprve jede dál ve žlabu. Teprve na hraně se odlepí, přeskočí konec žlabu a dopadne na **vnější stopu** téže střechy (−1,2 m vůči středu přijímací věže). Vzduchem ji dál nese získaná rychlost a gravitace. Tímto rozhodnutím se vzdáváš zámku **E**.
- **Bez stisku:** nevznikne nová akce. Původní žlab tě doveze na **vnitřní stopu** (+1,2 m); před střechou lze jako dosud načasovat **E** a zachovat ráz. Výhybku nelze vzít dodatečně ani společně se zámkem. Původní východní varianta s korekcí stopy nebo pružinou je nedotčená.

Karta před volbou ukazuje první rozdíl mezi oběma svislicemi na přijímací střeše nebo do dvou skutečných pater pod ní. Číslo v titulku je vždy *stejné patro pro oba sloupce*. Není-li v tom úseku rozdíl, ukáže stav obou stop přímo na střeše. Překážka má přednost před povrchem: pračka ji na daném místě skutečně potká dřív než desku. **Žádný údaj neprozrazuje ani neslibuje konečnou hloubku.** Po přijetí vstupu se údaj přepne ze zvolené stopy na skutečný přeskok až při opuštění hrany. Průraz či odražení se hlásí teprve při fyzickém kontaktu. Minimální naměřené okno na 128 seedech je 1,267 s; klávesu stačí jednou stisknout, nikoliv držet.

## Proč to není automatický bonus

Stejný odhoz, stejný nájezd i patro přijímací střechy, odlišná stopa. Žádné čerpání zásob z garáže, nový nákup, změna výbavy, úprava cen ani bonus za stisk. Znovuprojetí už zúčtované trasy nepřidá Cr.

| Seed | Bez přeskoku | Přeskok | Co se skutečně stalo |
| --- | --- | --- | --- |
| `41` | 172. patro, +5 Cr | 183. patro, +9 Cr | U střechy ztratil přeskok část rychlosti (10,17 → 8,55 m/s), ale na 172. patře našla vnější stopa odpor **14** místo **52**, při stejné energii **32** na obou trasách. |
| `3833571526` | 169. patro, +6 Cr | 75. patro, +3 Cr | Tentokrát byla na 75. patře pevnější vnější stopa: odpor **34** místo **8** při stejné energii **32**. Přeskok pračku zastavil dřív. |

128 spárovaných K seedů: **49 hlubších, 47 mělčích, 32 shodných** proti žlabu bez E, rozpětí −171 až +171 pater; 128 přesně opakovaných přeskoků připsalo +0 Cr. 64 ze 64 párů úplných kampaní s totožnými nákupy dosáhlo skutečného jádra. Při záměrném přeskoku v každé zkoušce bylo 29 kampaní rychlejších a 35 pomalejších; medián modelovaného herního času 43,80 → 45,10 min. Nejde o čas živého hraní.

**Co karta dovede odhalit:** na 107 ze 128 zkoušených seedů ukázala v první trojici dostupných desek různý kontakt pro každou stopu; na 21 žádný rozdíl nehlásila. Obě trasy všechna takto ukázaná patra skutečně prošly. U seedu `3833571526` je například na zobrazeném 15. patře vnější spára lokálně slabší (odpor 8 místo 11), přesto se na 75. patře vnější stopa zastaví dřív. Karta je průzkum nejbližší překážky, nikoli návod na vítězný pokus.

**Co bylo ověřeno na obraze a geometrii:** čtyři páry skutečných herních běhů, 4 306 kontrol stavu UI a 34 064 projekcí karty proti tělu na čtyřech poměrech stran, žádné překrytí. Výhybku značí malá cedule přímo na okraji skutečného žlabu; mění se až po přijetí volby a zmizí po odlepení. Ve 32 porovnáních při totožném čase přijetí vstupu se kamera ani model neposunuly. Na seedu 41 bylo otestováno 365 různě natočených obálek pračky, včetně hrany: žádný průnik do městské geometrie. U dvou měřených seedů bylo všech 588 západních snímků po přeskoku po dopadu čistých ve všech pěti paprscích; původní žlab v 96 z 588 záběrů zakrýval jeden krajní paprsek, ale nikoli střed. Nejde o tvrzení, že každý záběr ve hře je bez zakrytí.

## Přehrání kontrol

Z kořene repozitáře s .NET 8 (pokud spouštíš víc kontrol paralelně, dej jim oddělené `--artifacts-path`):

```sh
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- turnout 128 ./turnout
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- turnout-pace 64 ./turnout/pace.tsv
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- momentum 128 ./turnout/original-lock.tsv
dotnet run -c Release --project Tests/CampaignStrataAudit.csproj -- outside 64 ./turnout/original-flight --trace
dotnet run -c Release --project Tests/ExcursionWorldAudit.csproj -- ./turnout/ui 4 --turnout-ui
```

Fyzikální stopa bez nové volby se shoduje s 09: **3 746 pádů a 732 734 kontaktů** (`6efb03a7d30f29d75872561fedb35ece336d8b175e8dcf3519f3037e27babfbe`). Výsledky starého zámku na 128 seedech se shodují na bajt, stejně i podrobná telemetrie původních tras. Testy rozlišují oprávněnou výbavu a aktivní pokus, kontrolují energii na hraně, pohyb mezi segmenty, přesnou kontaktní rovinu, časové hranice, důkaz vyúčtování a shodu vstupu při různých snímkových frekvencích. Překlad proti potřebným referencím Unity není spuštění nativního Playeru. Na cloudu nebyl proveden uživatelský playtest, měření FPS ani ověření písma a myši na zařízení.

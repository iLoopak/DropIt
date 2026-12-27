# Zkouška tras: rozbočovač a svod

Volitelná samostatná desktopová zkouška, ne nová výchozí kampaň. Původní `-campaignFirstMilestonePreview` (18/36/48 m) zůstává stejný. Zkouška nepoužívá záznam hloubky, cenu, nákup, Cr ani uložený profil. Nevytváří koncovou animaci, dílnu ani příběhové postavy.

## Spuštění Mac po nativním ověření

Sestav úplný build Decor (`/bin/bash Game/build-mac.command BuildCampaignDecor`) a spusť:

```sh
open -n Game/Build/DropIt.app --args -campaignUpperRoutesPreview
```

Funguje jen samostatný přepínač. Běžné volby rozlišení, `-noShake` a `-reducedMotion` zůstávají volitelné. Kombinace s původním náhledem nebo kampaňovými přepínači se bezpečně odmítne. Chybějící vozík z volitelného balíčku Decor nebo jiná chybějící scéna ukáže chybu místo načtení normální hry. Při neinteraktivním startu se režim neotevře a aplikace vrátí 2.

1. Na titulku stiskni klávesu a pusť ji. **Mezerník** pustí pračku; první dvě desky prorazí bez pomoci. Po reálném zastavení stiskni **S** (pouze zarovná), pak znovu **Mezerník**.
2. Proleť oranžovým kroužkem. Až ukáže **IMPULS!**, stiskni vyznačenou šipku. Tím si připravíš další dráhu. Když pokračuješ bez dalšího impulzu, fyzická deska tě zastaví v 54 m.
3. U druhého kroužku **ROZBOČOVAČ** zvol jednu ze dvou stran podle výzvy. V základním seedu 162 je vlevo čistá trasa, vpravo vozík, který se překlopí jen po skutečném zásahu. Bez poslední reakce obě větve zastaví strop v 78 m.
4. U třetí značky **ZPÁTKY DO SPÁRY** se jedním novým stiskem šipky vrať do středu. Po skutečném průletu svodem je další pevný strop v 90 m. **R** opakuje poslední pád; **S** znovu zarovná; **Esc** zavře náhled. Opakování nepřenáší starý zásah vozíku ani starý výsledek.

Vozík je existující Blender `ConferenceCart` (`Media_Camera` z balíčku BoardLink), s rozměry přizpůsobenými původní kolizní ploše. Renderovací adaptér odstraní pouze běžný stolek na tomto jediném místě. Šířka spár i mezery po průletu jsou načteny ze skutečné geometrie, ne z dekorativní předlohy. Záře kroužku se nepočítá jako samostatný předmět nebo zásah.

## Jak poznat sběr

Na kartě se při skutečném sběru ukáže **SEBRÁNO 1/3**, **2/3** nebo **3/3** spolu s volbou a jejím ubývajícím časem. Po stisku zůstane na běžném panelu přijatý směr až do další značky nebo zastavení, i při prvním možném stisku a při omezeném pohybu. Po vypršení panel naopak potvrdí, že se impuls nespustil. Nejde o potvrzení úspěšného průletu: ten určuje až fyzický náraz. Nevzniká další překryv, časovač, nákup ani prodloužení rozhodovacího okna.

## Ověřeno v cloudu

```sh
dotnet run -c Release --project Tests/UpperMilestoneRoutesAudit.csproj
dotnet run -c Release --project Tests/UpperRoutesControlsAudit.csproj
dotnet run -c Release --project Tests/UpperRoutesControlsAudit.csproj -- --play 162
```

- Společný solver pro hru i testy: všech 512 nezávislých seedů má obě funkční cesty bez nákupu. 5 120 fyzických aktivních pádů přes 21cm pás při 15/24/60/144 Hz i po páru 183ms záseků; 4 096 případů nesprávného nebo pozdního vstupu. 97 648 obyčejných prvních pádů nepřekonalo 36 m. Min. modelový čas od nových značek k nejbližším skutečným deskám je 2,291 / 2,002 s.
- Nový přepínač a klávesové řízení: titulková klávesa, nechtěná kombinace směrových šipek, ztráta fokusu, restart, skutečný zásah i čistý průlet, vrácení do středu a žádný přístup k účtence. Původní lekce a přesné sériové výstupy běžné kampaně jsou samostatně zelené.
- Samostatná kontrola textu přes `UpperRoutesControlsAudit`: 128 pádů (162/163 × obě větve × 15/24/60/144 Hz × první možný stisk nebo čekání 1,20 s × tři různá zmeškání nebo bez chyby). 192 přijatých směrů a 96 vypršení. Nejkratší interval modelu s potvrzením směru 1,000 s, po vypršení 0,667 s. Není to čas skutečného vykreslení. Další kontroly sledují fokus, současný stisk šipek, opakování i nulový přenos mezi pokusy.
- Interaktivní terminál používá stejné řídicí třídy a fyziku. Nepovažovat jej za Unity obrazovou zkoušku, měření hráčské úspěšnosti ani dobu kampaně.

## Nativní důkaz je samostatná další brána

- V izolované kopii po kontrole běžících uživatelských procesů sestavit přesný čistý commit, podepsat a ověřit univerzální `.app`; uložit SHA sestavy. Ke zkouškám s normálním startem použít náhodnou neprodukční identitu aplikace a ověřit oddělený datový adresář před načtením scény.
- Spustit bez přepínače, s původním `-campaignFirstMilestonePreview`, novým přepínačem a novým přepínačem v konfliktu s peněženkou. Potvrdit přesný režim, žádný omylem otevřený profil, žádné zápisy a čitelnou možnost vykročit nebo zavřít. Má-li se testovat chybějící prostředí, pouze v samostatné QA kopii bez příslušného assetu.
- Na 498×366, 640×480 a 1440×900 zachytit reálné rámy před kontaktem, při obou výzvách, při zásahu i čistém průletu a ve stopu v 90 m. U vozíku zkontrolovat přiměřený vizuální dotyk před převrácením; v protějším směru musí stát. Ve výzvě musí být kroužek vidět a text nesmí zakrývat potřebnou dráhu. Opakovat bez stisku na 54/78 m a s fyzickou klávesnicí zvlášť. Pokud se použije pouze QA automat řízení, nepřipisovat mu důkaz fyzického vstupu ani RDP.
- Čistá distribuční aplikace se sestavuje bez pomocného scénáře či QA identity. Nezveřejňovat náhled jako ceny nebo běžnou kampaň bez dalšího výslovného rozhodnutí.
### Od viditelné výzvy ke skutečnému výsledku

1. V oddělené QA kopii použít jeden monotónní čas (např. `Stopwatch.GetTimestamp()`) a číslo rámu. Časy ukládat jen pro daný pokus a index značky. `CueTime` je čas modelu; `MarkerVisible` pouze stav rendereru. Ani jedno nedokazuje viditelnou výzvu.
2. **T0**: první dokončený snímek po IMGUI Repaint, na kterém jsou současně čitelné odpovídající **SEBRÁNO n/3**, instrukce a časová lišta. Při `WaitForEndOfFrame` kontrolovat jen obraz vlastní hry. Zvlášť ověřit snímek značky před sběrem, kontrakci kroužku (běžný pohyb, nanejvýš 0,24 s; rychlý stisk ji může zkrátit) a statické potvrzení i při `-reducedMotion`. Čas nezačínat samotným otevřením nabídky nebo zvukem.
3. **T1**: nová hrana skutečné šipky ve vstupu hry po puštění předchozí klávesy. Spárovat s `Used(n-1)`, `Accepted(n-1)` a prvním posunem X v požadovaném směru. **T2**: první skutečný snímek s potvrzením směru, který odpovídá tomuto vstupu. **T3**: skutečný kontakt / otevření příslušné desky a snímek výsledku. Zapsat T1−T0 a T2−T1 i v počtu snímků; rozlišit chybějící vstup, nečitelný pokyn, opožděné přijetí a opožděnou odezvu. T2 nepotvrzuje výsledek T3.
4. V seedu 162: pustit úvodní pád na 18 m, S a nový mezerník. Samostatné stisky **→ ← →** mají skončit v 90 m bez převrácení vozíku, **→ → ←** v 90 m s pravým kontaktem. Bez prvního/druhého/třetího pokynu čekat 36/54/78 m, nepřijatý pokyn nesmí dostat potvrzení směru. Zkusit také rychlý stisk hned po T0, stisk po 1,20 s od T0 a opožděně po zmizení času. Při ztrátě fokusu přerušit časové měření; držená šipka nesmí po návratu sama vystřelit. Ve stopu a po R nesmí přežít předchozí hláška.
5. Oddělit řízený vstup do herní třídy od fyzické klávesnice. Pro skutečný vzdálený test určit první viditelný snímek, stisk a odezvu **na straně klienta** ve společné časové ose; nemíchat místní a vzdálené hodiny. Bez takového pozorování není vzdálená plocha ověřená. Samotné modelové okno 1,44 s to nenahrazuje.

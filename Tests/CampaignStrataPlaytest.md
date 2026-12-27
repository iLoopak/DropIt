# Nosné vrstvy plné Kampaně

Spusť normální desktopový Player bez argumentů a zvol **K**. Pro nativní zkoušku použij oddělenou testovací identitu a její vlastní save. Původní peněženku není potřeba mazat ani přepisovat. Štafety, nácviky ani specializovaný pilot finále nepoužívají nové vrstvy.

## Jak si ověřit, že přeskočení není jen cena v menu

1. Na výchozí věži (seed 41) spusť pád ze středu. **78. patro, +42 Cr** zůstává stejné. V Dílně můžeš koupit Průsvit za 8 Cr a Stíny nábytku za 28 Cr, pak je ručně nasaď. Nic se nekupuje automaticky.
2. Ze střechy miř za dosud neproplaceným nábytkem (X kolem **+1,00 m**). Tentokrát první nosný **zvedák zastaví pád ve 172. patře, +41 Cr**. Kdybys jeho čep minul, není to ztracené: víš, co je třeba zkusit příště. Teprve průchod stávajícím garážovým navijákem zpřístupní **B**.
3. Přesuň se do garáže v 156. patře. Hodnota **B** nevyplácí nic a nezačíná pohyb. Zkus zhruba **X +2,375 m**: pravý kraj skutečně odlomí samostatný čep ve 172. patře, ale deska ještě drží. Účtenka ukáže **+0 Cr**, ulomení přesto po řádném dopadu zůstane. Stejná stopa další úlomek ani další peníze nevyrobí. Při zkoušce na nové věži se mohou patro i poloha lišit.
4. Zvol na kartě nebo klávesou **Tab** jiný ještě dostupný cíl, pokud je na výběr; **Shift + A/D** dovolí jemné míření a funguje i přímé míření myší. Na tomto seedu kolem **X −1,172 m** povolí druhá opěra: pračka ještě ve stejném pokusu projde do posuvného archivu (183. patro). Tohle není menu pro připsání znaku: zásah až v reálném čase mění odpor při dalším kontaktu.
5. Ověř v pozdějším klínu dvě fyzicky rozdílné strategie na oddělených kopiích stejného testovacího profilu: **E / klik** těsně před nárazem do středové západky, nebo oba boční úchyty a střed bez načasování. Držené E z počátku běhu se nespotřebuje; ztráta focusu zruší pouze nepotvrzený povel. Překlápěcí válec a chladicí koruna mají jiné pořadí a stejnou možnost vyhnout se přesnému načasování.
6. Zkus start ze střechy i garáže, otevření Dílny, chvíli mimo hru a opětovné spuštění. Účtenka a čistě fyzická skladba se ukládají odděleně: zrušený/simulovaný pád nesmí posunout konstrukci, prvky však vydrží mezi řádně ukončenými pokusy a změnou seedu. Reroll sám neodemkne další pás. Části se neprodávají za Cr a nedávají žádné Cr navíc.

## Co měříme a co ne

Pro reprodukci: `dotnet run --project Tests/CampaignStrataAudit.csproj -c Release -- 128` (.NET 8). Projekt kompiluje **produkční C#** pro vstup K, kontakty, čtení trasy, odpory, nákupy, účtenky a studený účet. První příklad výše se vypíše včetně konkrétních X a plateb. Čas je součet času hraní padající pračky; **neobsahuje** čekání hráče v menu, míření nebo subjektivní vjem. Známá střešní cesta může použít běžné krátké zrychlení G; garážové nájezdy nic nepřeskakují.

| Strategie (128 různých seedů) | Medián do prvního skutečného kontaktu s Jádrem |
|---|---:|
| Před vrstvami: rovnou optimální, legální střešní stopa | 5:18, jeden pád |
| Nová hra: běžné odkrývání + garáž, aktivní západky | 40:32; 19 pádů; Q1 35:17, Q3 45:24 |
| Nová hra: garáž, bez jediného načasovaného zásahu | 48:11 |
| Nová hra: bez garáže, zrychlení G a načasovaných zásahů | 87:07 |
| Zkušený průlet s garáží a západkami | 33:43 |

V předchozí verzi na stejném vzorku nepotřeboval běžný postup ani deset minut (8:33 jen střecha, 8:28 s volitelnou garáží). Dříve se dalo při vhodné stopě trefit Jádro hned. V nové verzi to přes první neporušenou konstrukci nejde. **Není zde vynucená hodinová stopka ani tvrzení, že jde o definitivní hodinové vyvážení pro lidi.** Čím lépe hráč vybírá nájezd a kdy odemkne klín, tím více času mu skutečně ušetří.

Další pokrytí v téže zkoušce: 1 024 různých rozložení, 10 240 umístění do holých nenarušených pater; soulad viditelných čepů s kolizní výškou i v mezistavech; odemykání bez E v každé dosažitelné fázi; žádný přeskočený kontakt ani dvojí výplata; opakovaný konec +0 Cr na všech 128 kampaních u každé strategie; 963 nových fyzických úlomků na nulových účtenkách reprezentativní trasy. Reálné okno západky na seedu 41 bylo 2,27–2,41 s při 15/30/60/144 Hz. Verze V1, skutečné dočasné soubory, načtení po restartu, zamítnutí poškozeného i fyzicky nemožného stavu a nesouhlas dvou zápisů jsou testované zvlášť.

**Zbývá nativní Player:** při 640 × 480 a 1280 × 800 ověř, zda jde na reálné kameře odlišit neporušené, odlehčené a už prasklé úchyty; kam dopadá čitelný úlomek; že kartu lze přepnout klikem, Shift+klávesou se hra opravdu pohodlně zamíří a E je během zrychlené známé střešní trasy čitelné. Přeložení proti knihovnám Unity ani softwarový náhled sítě tohle nedokazují.

# DropIt · Barevnost a stavebnice prvního podzemí

**Výtvarný směr:** řezem viditelná maketa městské budovy, ne černá jeskyně. Garáž čtou zelenošedý beton, benzínově modré servisní prvky, opotřebená okrová a nízká závora. Archiv se od ní odliší papírem, olivovými kartotékami, pracovní lampou a tlumenou okrovou stěnou. Textury, nápisy a značky z internetu nejsou použité; označení jsou původní reliéfní geometrie. Blízké předměty drží kontury, vzdálené pozadí zůstává na samostatné vrstvě.

## Co je hotové

- **19 samostatných meshových dílů s vlastními pivoty:** dva architektonické rámy, dva rozdílné typy dveří, garážové auto, závora, klec s nákladem, sloup, ventilace, potrubí, svítidlo, směrovka, pryžový doraz, pojízdná kartotéka, badatelský stůl, vozík se spisy, balíky, spára a vzácný spis. Nejsou zapečené čtyři verze stejné místnosti.
- **Čtyři skladby každé zóny.** Garáž: vjezd, údržba, stání, zásobovací průchod. Archiv: kartotéka, příjem, konzervace a expedice. Seed pokládá jednotlivé moduly do stejné obálky, střídá skladby a mění strany bez zrcadlení textu.
- Ve vzácném běhu se v archivu může objevit **„Spis 404: Levá ponožka“**, v určeném jednoznačném slotu nejvýš jednou. Podmínka je 1/16 všech klíčů; při kontrole 768 seedů se objevil v 52. Ponožka není bod, pickup ani překážka a nesdílí slot s vodítkem průrazu.
- `BelowDeck.blend` je editovatelný zdroj, kolekce `BelowDeck` obsahuje jen export. Kolekce `Proof only` a světla tvoří Blender záběr (původní pračka je měřítko). `Game/Assets/DropIt/Art/BelowDeck/BelowDeck.fbx` má 1,59 MB / 66 104 trojúhelníků ve všech skladech; žádný extra FBX na layout.

## Smlouva pro pozdější zapojení

Měřítko jako ve hře: 6 m mezi deskami, X ±6 m vnější hrana, lokální Y od horní plochy desky, Z do hloubky, kamera z −Z. Všechny samostatné moduly sdílejí pivot v nule katalogního dílu. Nahazuj **absolutní lokální pozice** z `BelowDeck-sockets.json`, nikoliv dodatkové posuvy proti předchozímu slotu.

| Role | Co dovoluje teď | Co je potřeba pro hru |
| --- | --- | --- |
| `architecture` a ostatní zadní dekorace | Jedno vystrojení podle skutečného místa; zadní díly od Z +1,15 m. | Napojení dekorátoru na existující recyklovaný rám pro každé patro; **bez** koliderů. |
| `fixtureCandidate` | Výměnná závora, klec nebo archivní vozík, zkontrolované ve skutečných rozměrech. | Oddělené autorství dráhy, skutečná pozice X, horní hrana, síla, zásah a odměna od solveru. V současné hře se nepoužívá. |
| `trueSeamCue` | Dokresluje slabé místo, pokud budoucí plán explicitně dodá `true_weak_x`. | Zapnout výhradně podle skutečného odpovídajícího slabého slotu; při průrazu společně s deskou uvolnit, neposouvat účinnou spáru. |
| `rareAmbient` | Dekorativní vtip v pozadí. | Počítat globální archivní pořadí, nikoli nově losovat v každém okně; bez ekonomiky. |

První nasazení: dokončit registry materiálů a bezpečná čtyři zadní rozmístění v každé zóně, přidat obálky pod zem až po skutečném schváleném konci věže, změřit obsazení fondu nejvýš v 7 aktivních rámečcích a světla porovnat s odděleným parallaxem. Teprve samostatná vlna přidá děje a kontakty. **Tento balík nemění počet pater, herní generátor, váhu, ceny, kolize, úložiště ani výchozí build.** Žádné zkušební pořadové číslo tu není skutečný horizont podzemí.

## Ověření a změny

Blender 4.5.17 LTS znovu načetl dodaný i čerstvě exportovaný FBX a shodly se názvy, jednotkové transformace, pivoty, materiály, uzavřené orientované součásti, AABB a triangulace každého dílu. Přenosný audit aplikoval skutečné obalové kvádry na **15 360 sestav** nad 768 seedy: **322 183 oddělených dvojic**, 16 typů/stran, 5 376 skutečně vyžádaných zkoušek vodítka spáry a 4 644 plánů budoucí překážky. Nejde o kontrolu kolizí v Unity ani o celý herní průlet. Detail a čtyři řezy vznikly v Blenderu, nikoli ve hře.

Z kořene repozitáře:

```sh
BL="$HOME/Applications/Blender.app/Contents/MacOS/Blender"
ART="$PWD/ArtSource/BelowDeck"
CHECK="$PWD/Proof/BelowDeck/Reexport"
python3 "$ART/placement.py"
"$BL" -b --factory-startup "$ART/BelowDeck.blend" --python-exit-code 1 -P "$ART/reexport.py" -- "$CHECK"
"$BL" -b --factory-startup --python-exit-code 1 -P "$ART/verify.py" -- "$CHECK"
```

Úpravy .blend přenášej přes `reexport.py`; `build.py -- preview` přepíše ruční změny novým exportem z Python zdrojů a vytvoří čtyři kontrolní řezy + detail štítku. Při změně geometrie nejdřív aktualizuj audit skutečných rozměrů a spusť obě kontroly. Bez barevného registru a nativního testu neprohlašuj za integrované do buildu.

## Fronta dalších výtvarných balíků

| Zóna | Doplňovat jednotlivě, ne kopírovat patra |
| --- | --- |
| Penthouse / vedení | Alternovat úzký soukromý salonek, zasedací stůl a sekretariát; každému vlastní profil světla a drobný silný detail. |
| Kanceláře / zázemí | Vyměnitelné šanony, tiskový kout, cedule, sedačky a výměnná údržbová klec; prošlý papír nebo chybný kancelářský štítek jen vzácná dekorace. |
| Hotel | Ověřené různé pokojové klíče, prádlo, zavazadlo, vozík a odlišné siluety čel postele. |
| Byty | Knihy, rostliny, hrnky, rohožky, polštáře a typy oken, zachovat zalomené siluety charakteristické pro byt oproti hotelu. |
| Bistro / snídaně | Podnos, hrnky, stojan menu, dózy a přenosný bufet; ještě nekopírovat celé kuchyně. |
| Další podzemí | Sklad, serverovna a technika, každý motiv zvlášť. Podsvětí / horniny / jádro později, ne přebarvené kanceláře. |

Pro každý další pack: 1 rozpoznatelná silueta, alespoň 3 skutečně různé sestavy ze stejných částí, vlastní pozadí od příslušného agenta, drobná vzácná dekorace mimo cíle a samostatná prokazatelná fyzika, až ji hra skutečně používá.

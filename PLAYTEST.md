# Slepý test · pět minut na osobu

Cíl: zjistit, zda samotný rozdíl v dopadu vybízí k novému pokusu. Pozvi osm lidí, kteří hru neviděli. Každý hraje samostatně od prvního spuštění, bez předchozích ukázek, README a vysvětlení stolu, spár či cílů. Hodiny spusť až ve chvíli, kdy je scéna připravená.

1. **0:00–0:15** Řekni jen: „Zkus si to. Hraj, jak dlouho budeš chtít, nejvýš pět minut.“ Neupozorňuj na rozdílné dráhy.
2. **0:15–3:30** Pozoruj potichu. Zaznamenej první polohu, počet pádů, první úmyslnou změnu polohy, zda hráč zopakoval tentýž pád a zda chtěl pokračovat sám. Za změnu nepočítej drobný posun při kliknutí. Pokud chce skončit dřív, nech ho.
3. **3:30–4:30** Po ukončení volné hry ukaž na střed a místo nad boční spárou. Před dalším pádem se zeptej: „Co čekáš tady a co tady? Proč?“ Zapiš předpověď, teprve poté nech hráče ověřit obě polohy. Neprozrazuj řešení.
4. **4:30–5:00** Zeptej se: „Co tě přimělo zkusit to znovu, nebo přestat? Co nebylo jasné?“ Nech odpovídat vlastními slovy.

**Podmínka pro další krok:** alespoň 6 z 8 samostatně zvolí jinou polohu a alespoň 5 z 8 předem očekává hlubší pád na boku než ve středu. Pokud některá podmínka nevyjde, uprav nejprve čitelnost průrazu, záběr nebo návrat k pokusu. Nepřidávej odměny.

| Kód | Polohy a pokusy | Změna bez pobídky? | Předpověď před ověřením | Co pomohlo / překáželo |
| --- | --- | --- | --- | --- |
| A | | | | |
| B | | | | |
| C | | | | |
| D | | | | |
| E | | | | |
| F | | | | |
| G | | | | |
| H | | | | |

Toto je prázdný protokol, nikoli výsledek běhu s lidmi. Vyplněné záznamy neukládej do veřejného repozitáře.


## Krátký doplněk pro Wave 0.5

Až po základním slepém testu vrať závěs doprostřed. Bez návodu nech člověka
vyzkoušet obě polohy desky; sleduj, jestli si spojí vybraný směr, tečkovaný
náhled a skutečný odraz. Zeptej se, co se stane při minutí desky a co má
opakovat Znovu. Pak zopakujte odraz dvakrát: ověřte, že jiná animace rozbití
nepůsobí jako náhodný výsledek. Záznam není automatický test ani diskuse
o další ekonomice.

## Doplněk Wave 0.6

Nech člověka zopakovat dopad a potom zvolit **Nové rozložení**.
Zeptej se, co se změnilo a kde čeká hlubší průraz. Zaznamenej,
zda nové slabé místo našel bez vysvětlování a zda rozeznal opakování
stejného rozložení od nového.

Při prvním hlubším dopadu sleduj, jestli si všiml značky osobáku a
nechápe ji jako body nebo odměnu. DEV a historickou desku v tomto
slepém testu nespouštěj.

## Doplněk Wave 0.7

Nech hráče najít delší trasu v kancelářské věži a hotelu. Zeptej se, zda první
dva snadné průrazy pochopil bez vysvětlení, jestli použil nízké spáry v řezu
před vypuštěním a na které desce se rozhodl mířit jinam. Poznamenej si rozdíl
mezi opakováním stejného rozložení a skutečně novým vyskládáním místností.
Nevydávej automatický test za lidský dojem z tempa.


## Doplněk Wave 0.8

Nech hráče najít závaží podle značky v řezu. Sleduj, jestli chápe, že
musí srovnat **střed** pračky a že po sebrání má sám rozhodnout, kdy
stiskne E. Dva stejné starty porovnej bez použití a s použitím.
Zapiš, jestli hráč nečekal automatický průraz výztuhy nebo jiný
výsledek po minutí závaží. Ani jedna zkouška nic neukládá jako odměnu.


## Doplněk Wave 0.9

U seedu 41 nech člověka zkusit střed, pak si vybrat jinou svislici podle
dvanácti řádků v řezu. Sleduj, jestli si všimne rozdílu mezi už otevřenou
dírou, slabou spárou a novou překážkou. Po dalším pokusu se zeptej, zda rozlišil
usazené úlomky od nového nárazového prvku a našel poslední záchytnou desku.
Zkus i menší okno; technický snímek 640×480 nezaručuje stejný lidský dojem.


## Smíšená věž, 24 pater

Ve standardní hře se seedem 41 zkus se stejnou svislicí **Znovu**, potom
změň cíl podle mapy na jiný pruh. Zapiš, jestli je čitelné, že řez ukazuje jen
důležité vrstvy. Je při rychlém průletu poznat přechod z hotelu do rezidence
a z bydlení do restaurace i bez čtení popisku? Je na 144 m jasně vidět pevný
záchyt? Sleduj úlomky přenášené mezi podlažími a porovnej se starším
`-shortTower -layoutSeed 41`. Bez pilotu ekonomiky; nejde o měření času do
odemčení vylepšení.
